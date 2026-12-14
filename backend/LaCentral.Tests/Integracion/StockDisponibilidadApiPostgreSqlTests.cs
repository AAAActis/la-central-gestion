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

/// <summary>GET /api/stock/disponibilidad (HU-STK-03 CA-003) de punta a punta, contra el stock real.</summary>
[Trait("Proveedor", "PostgreSQL")]
[Trait("Base", "PostgreSQL")]
public class StockDisponibilidadApiPostgreSqlTests : IClassFixture<WebApplicationFactory<Program>>
{
    private static readonly Dictionary<string, string?> ConfiguracionJwt = new()
    {
        ["Jwt:Key"] = "ClaveSecretaDePruebaMuyLargaParaQueNoFalle123!", ["Jwt:Issuer"] = "LaCentralTests",
        ["Jwt:Audience"] = "LaCentralTestsAudience"
    };

    private readonly WebApplicationFactory<Program> _factory;
    private readonly ITestOutputHelper _salida;

    public StockDisponibilidadApiPostgreSqlTests(WebApplicationFactory<Program> factory, ITestOutputHelper salida)
        => (_factory, _salida) = (factory, salida);

    private HttpClient Cliente(PostgreSqlPruebas fixture, string? rol)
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
                .GenerarToken(1, "test.stock", rol, 1);
            cliente.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);
        }
        return cliente;
    }

    private static async Task<(int Articulo, short Salida, short Otra)> SembrarAsync(PostgreSqlPruebas fixture)
    {
        await using var contexto = fixture.CrearContexto();
        var sucursales = await contexto.Sucursal.Where(s => !s.EsReclamos).OrderBy(s => s.Id).Select(s => s.Id).Take(2).ToArrayAsync();
        var articulo = new Articulo
        {
            CodigoInterno = "API-STK-1", Nombre = "Artículo stock", Activo = true,
            Stock = { new Stock { SucursalId = sucursales[0], Cantidad = 2m }, new Stock { SucursalId = sucursales[1], Cantidad = 7m } }
        };
        contexto.Articulo.Add(articulo);
        await contexto.SaveChangesAsync();
        return (articulo.Id, sucursales[0], sucursales[1]);
    }

    [PostgreSqlFact]
    public async Task Get_LaSalidaNoCubre_200ConElFaltanteYLaOtraSucursal()
    {
        await using var fixture = await PostgreSqlPruebas.CrearAsync(_salida);
        var (articulo, salida, otra) = await SembrarAsync(fixture);
        using var cliente = Cliente(fixture, "OPERADOR");

        var respuesta = await cliente.GetAsync($"/api/stock/disponibilidad?articuloId={articulo}&sucursalId={salida}&cantidad=5");

        Assert.Equal(HttpStatusCode.OK, respuesta.StatusCode);
        var json = await respuesta.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal((2m, 3m, false), (json.GetProperty("existencia").GetDecimal(), json.GetProperty("faltante").GetDecimal(),
            json.GetProperty("cubre").GetBoolean()));
        var otras = json.GetProperty("otrasQueCubren").EnumerateArray().ToList();
        Assert.Equal((otra, 7m), (Assert.Single(otras).GetProperty("sucursalId").GetInt16(), otras[0].GetProperty("existencia").GetDecimal()));
    }

    [PostgreSqlFact]
    public async Task Get_ArticuloInexistente_404()
    {
        await using var fixture = await PostgreSqlPruebas.CrearAsync(_salida);
        var (_, salida, _) = await SembrarAsync(fixture);
        using var cliente = Cliente(fixture, "ADMINISTRADOR");

        var respuesta = await cliente.GetAsync($"/api/stock/disponibilidad?articuloId=999999&sucursalId={salida}&cantidad=1");

        Assert.Equal(HttpStatusCode.NotFound, respuesta.StatusCode);
    }

    [PostgreSqlFact]
    public async Task Get_SinSesion_401()
    {
        await using var fixture = await PostgreSqlPruebas.CrearAsync(_salida);
        var (articulo, salida, _) = await SembrarAsync(fixture);
        using var cliente = Cliente(fixture, rol: null);

        var respuesta = await cliente.GetAsync($"/api/stock/disponibilidad?articuloId={articulo}&sucursalId={salida}&cantidad=1");

        Assert.Equal(HttpStatusCode.Unauthorized, respuesta.StatusCode);
    }
}
