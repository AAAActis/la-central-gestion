using System.Net;
using System.Net.Http.Headers;
using System.Text.Json;
using System.Net.Http.Json;
using LaCentral.Api.Seguridad;
using LaCentral.Data.Models;
using LaCentral.Tests.Infraestructura;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Xunit.Abstractions;

namespace LaCentral.Tests.Integracion;

/// <summary>POST /api/stock/transferencias (HU-STK-04) de punta a punta; el usuario sale del token.</summary>
[Trait("Proveedor", "PostgreSQL")]
[Trait("Base", "PostgreSQL")]
public class TransferenciasApiPostgreSqlTests : IClassFixture<WebApplicationFactory<Program>>
{
    private static readonly Dictionary<string, string?> ConfiguracionJwt = new()
    {
        ["Jwt:Key"] = "ClaveSecretaDePruebaMuyLargaParaQueNoFalle123!", ["Jwt:Issuer"] = "LaCentralTests",
        ["Jwt:Audience"] = "LaCentralTestsAudience"
    };

    private readonly WebApplicationFactory<Program> _factory;
    private readonly ITestOutputHelper _salida;

    public TransferenciasApiPostgreSqlTests(WebApplicationFactory<Program> factory, ITestOutputHelper salida)
        => (_factory, _salida) = (factory, salida);

    private HttpClient Cliente(PostgreSqlPruebas fixture, string? rol, int usuarioId = 1)
    {
        var cliente = fixture.Liberar(_factory.WithWebHostBuilder(builder =>
        {
            builder.ConfigureAppConfiguration((_, config) => config.AddInMemoryCollection(ConfiguracionJwt));
            builder.ConfigureTestServices(servicios =>
            {
                servicios.RemoveAll<DbContextOptions<LaCentralDbContext>>();
                servicios.RemoveAll<IDbContextOptionsConfiguration<LaCentralDbContext>>();
                servicios.AddDbContext<LaCentralDbContext>(o => o.UseNpgsql(fixture.ConexionAislada));
            });
        })).CreateClient();
        if (rol is not null)
        {
            var token = new GeneradorToken(new ConfigurationBuilder().AddInMemoryCollection(ConfiguracionJwt).Build())
                .GenerarToken(usuarioId, "test.stock", rol, 1);
            cliente.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);
        }
        return cliente;
    }

    private static async Task<(int Usuario, int Articulo, short Origen, short Destino)> SembrarAsync(PostgreSqlPruebas fixture)
    {
        var usuario = await fixture.CrearUsuarioAsync("test.stock");
        await using var contexto = fixture.CrearContexto();
        var s = await contexto.Sucursal.Where(x => !x.EsReclamos).OrderBy(x => x.Id).Select(x => x.Id).Take(2).ToArrayAsync();
        var articulo = new Articulo
        {
            CodigoInterno = "API-TRF-1", Nombre = "Artículo transferencia", Activo = true,
            Stock = { new Stock { SucursalId = s[0], Cantidad = 6m } }
        };
        contexto.Articulo.Add(articulo);
        await contexto.SaveChangesAsync();
        return (usuario, articulo.Id, s[0], s[1]);
    }

    [PostgreSqlFact]
    public async Task Post_Valida_201ConIdYElUsuarioDelToken()
    {
        await using var fixture = await PostgreSqlPruebas.CrearAsync(_salida);
        var (usuario, articulo, origen, destino) = await SembrarAsync(fixture);
        using var cliente = Cliente(fixture, "OPERADOR", usuario);

        var respuesta = await cliente.PostAsJsonAsync("/api/stock/transferencias",
            new { sucursalOrigenId = origen, sucursalDestinoId = destino, lineas = new[] { new { articuloId = articulo, cantidad = 2.5m } } });

        Assert.Equal(HttpStatusCode.Created, respuesta.StatusCode);
        var id = (await respuesta.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("id").GetInt32();
        await using var relectura = fixture.CrearContexto();
        Assert.Equal(usuario, await relectura.Transferencia.Where(t => t.Id == id).Select(t => t.UsuarioId).SingleAsync());
        Assert.Equal(2.5m, await relectura.Stock.Where(x => x.ArticuloId == articulo && x.SucursalId == destino).Select(x => x.Cantidad).SingleAsync());
    }

    [PostgreSqlFact]
    public async Task Post_OrigenIgualAlDestino_400()
    {
        await using var fixture = await PostgreSqlPruebas.CrearAsync(_salida);
        var (usuario, articulo, origen, _) = await SembrarAsync(fixture);
        using var cliente = Cliente(fixture, "ADMINISTRADOR", usuario);

        var respuesta = await cliente.PostAsJsonAsync("/api/stock/transferencias",
            new { sucursalOrigenId = origen, sucursalDestinoId = origen, lineas = new[] { new { articuloId = articulo, cantidad = 1m } } });

        Assert.Equal(HttpStatusCode.BadRequest, respuesta.StatusCode);
        Assert.Contains("distintos", (await respuesta.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("detail").GetString());
    }

    /// <summary>CA-005: no hay forma de editar ni de borrar una transferencia.</summary>
    [PostgreSqlFact]
    public async Task EditarOBorrar_NoExiste()
    {
        await using var fixture = await PostgreSqlPruebas.CrearAsync(_salida);
        var (usuario, _, _, _) = await SembrarAsync(fixture);
        using var cliente = Cliente(fixture, "ADMINISTRADOR", usuario);

        var put = await cliente.PutAsJsonAsync("/api/stock/transferencias/1", new { });
        var borrar = await cliente.DeleteAsync("/api/stock/transferencias/1");

        Assert.Contains(put.StatusCode, new[] { HttpStatusCode.NotFound, HttpStatusCode.MethodNotAllowed });
        Assert.Contains(borrar.StatusCode, new[] { HttpStatusCode.NotFound, HttpStatusCode.MethodNotAllowed });
    }

    [PostgreSqlFact]
    public async Task Post_SinSesion_401()
    {
        await using var fixture = await PostgreSqlPruebas.CrearAsync(_salida);
        var (_, articulo, origen, destino) = await SembrarAsync(fixture);
        using var cliente = Cliente(fixture, rol: null);

        var respuesta = await cliente.PostAsJsonAsync("/api/stock/transferencias",
            new { sucursalOrigenId = origen, sucursalDestinoId = destino, lineas = new[] { new { articuloId = articulo, cantidad = 1m } } });

        Assert.Equal(HttpStatusCode.Unauthorized, respuesta.StatusCode);
    }
}
