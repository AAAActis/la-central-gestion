using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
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

/// <summary>
/// POST /api/facturas-venta (HU-FVE-01) de punta a punta: JWT real, controlador, caso de uso,
/// repositorio y PostgreSQL en un esquema aislado. El usuario sale del token.
/// </summary>
[Trait("Proveedor", "PostgreSQL")]
[Trait("Base", "PostgreSQL")]
public class FacturasVentaApiPostgreSqlTests : IClassFixture<WebApplicationFactory<Program>>
{
    private const string JwtKey = "ClaveSecretaDePruebaMuyLargaParaQueNoFalle123!";
    private const string JwtIssuer = "LaCentralTests";
    private const string JwtAudience = "LaCentralTestsAudience";

    private static readonly Dictionary<string, string?> ConfiguracionJwt = new()
    {
        ["Jwt:Key"] = JwtKey, ["Jwt:Issuer"] = JwtIssuer, ["Jwt:Audience"] = JwtAudience
    };

    private readonly WebApplicationFactory<Program> _factory;
    private readonly ITestOutputHelper _salida;

    public FacturasVentaApiPostgreSqlTests(WebApplicationFactory<Program> factory, ITestOutputHelper salida)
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
                .GenerarToken(usuarioId, "test.ventas", rol, 1);
            cliente.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);
        }
        return cliente;
    }

    private sealed record Sembrado(int UsuarioId, int ClienteId, int ArticuloId, short SucursalId);

    private static async Task<Sembrado> SembrarAsync(PostgreSqlPruebas fixture)
    {
        var usuarioId = await fixture.CrearUsuarioAsync("test.ventas");
        await using var contexto = fixture.CrearContexto();
        var sucursal = await contexto.Sucursal.Where(s => !s.EsReclamos).OrderBy(s => s.Id).Select(s => s.Id).FirstAsync();
        var cliente = new Cliente { Codigo = "CLI-API-FVE", RazonSocial = "Cliente API", Activo = true };
        contexto.Cliente.Add(cliente);
        var articulo = new Articulo
        {
            CodigoInterno = "API-FVE-1", Nombre = "Artículo API", Activo = true,
            Stock = { new Stock { SucursalId = sucursal, Cantidad = 10m } }
        };
        contexto.Articulo.Add(articulo);
        await contexto.SaveChangesAsync();
        return new(usuarioId, cliente.Id, articulo.Id, sucursal);
    }

    private static object Cuerpo(Sembrado s, string numero = "0003-00000045") => new
    {
        clienteId = s.ClienteId,
        numero,
        fecha = "2026-12-01",
        sucursalId = s.SucursalId,
        medioCobro = "EFECTIVO",
        lineas = new[] { new { articuloId = s.ArticuloId, cantidad = 4m, precioUnitario = 125.5m } }
    };

    [PostgreSqlFact]
    public async Task Post_Valida_201ConIdTotalYLocation_YLaVentaQuedaEscritaConElUsuarioDelTokenYElStockDescontado()
    {
        await using var fixture = await PostgreSqlPruebas.CrearAsync(_salida);
        var s = await SembrarAsync(fixture);
        using var cliente = Cliente(fixture, "OPERADOR", s.UsuarioId);

        var respuesta = await cliente.PostAsJsonAsync("/api/facturas-venta", Cuerpo(s));

        Assert.Equal(HttpStatusCode.Created, respuesta.StatusCode);
        var json = await respuesta.Content.ReadFromJsonAsync<JsonElement>();
        var id = json.GetProperty("id").GetInt32();
        Assert.Equal(502m, json.GetProperty("total").GetDecimal());
        Assert.Equal($"/api/facturas-venta/{id}", respuesta.Headers.Location?.OriginalString);

        await using var relectura = fixture.CrearContexto();
        var factura = await relectura.FacturaVenta.AsNoTracking().SingleAsync(f => f.Id == id);
        Assert.Equal((s.UsuarioId, "ACTIVA", "EFECTIVO"), (factura.UsuarioId, factura.Estado, factura.MedioCobro));
        Assert.Equal(6m, await relectura.Stock.Where(x => x.ArticuloId == s.ArticuloId && x.SucursalId == s.SucursalId)
            .Select(x => x.Cantidad).SingleAsync());
    }

    [PostgreSqlFact]
    public async Task Post_NumeroActivoRepetido_409QueNombraLaFacturaConLaQueChoca()
    {
        await using var fixture = await PostgreSqlPruebas.CrearAsync(_salida);
        var s = await SembrarAsync(fixture);
        using var cliente = Cliente(fixture, "ADMINISTRADOR", s.UsuarioId);
        var primera = await cliente.PostAsJsonAsync("/api/facturas-venta", Cuerpo(s));
        Assert.Equal(HttpStatusCode.Created, primera.StatusCode);
        var idPrimera = (await primera.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("id").GetInt32();

        var respuesta = await cliente.PostAsJsonAsync("/api/facturas-venta", Cuerpo(s));

        Assert.Equal(HttpStatusCode.Conflict, respuesta.StatusCode);
        var problema = await respuesta.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Contains($"Id {idPrimera}", problema.GetProperty("detail").GetString());
        await using var relectura = fixture.CrearContexto();
        Assert.Equal(1, await relectura.FacturaVenta.CountAsync());
    }

    [PostgreSqlFact]
    public async Task Post_SinLineas_400ConMensaje()
    {
        await using var fixture = await PostgreSqlPruebas.CrearAsync(_salida);
        var s = await SembrarAsync(fixture);
        using var cliente = Cliente(fixture, "OPERADOR", s.UsuarioId);

        var respuesta = await cliente.PostAsJsonAsync("/api/facturas-venta", new
        {
            clienteId = s.ClienteId, numero = "1", fecha = "2026-12-01", sucursalId = s.SucursalId,
            medioCobro = "EFECTIVO", lineas = Array.Empty<object>()
        });

        Assert.Equal(HttpStatusCode.BadRequest, respuesta.StatusCode);
        var problema = await respuesta.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Contains("al menos un artículo", problema.GetProperty("detail").GetString());
    }

    [PostgreSqlFact]
    public async Task Post_SinSesion_401YNoEscribe()
    {
        await using var fixture = await PostgreSqlPruebas.CrearAsync(_salida);
        var s = await SembrarAsync(fixture);
        using var cliente = Cliente(fixture, rol: null);

        var respuesta = await cliente.PostAsJsonAsync("/api/facturas-venta", Cuerpo(s));

        Assert.Equal(HttpStatusCode.Unauthorized, respuesta.StatusCode);
        await using var relectura = fixture.CrearContexto();
        Assert.Equal(0, await relectura.FacturaVenta.CountAsync());
    }
}
