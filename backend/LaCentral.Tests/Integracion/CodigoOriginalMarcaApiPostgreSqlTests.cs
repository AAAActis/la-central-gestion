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
/// C4 (D-S8-01) de punta a punta: el código original y la marca viajan por POST, PUT y la ficha
/// con el pipeline HTTP real contra PostgreSQL real. Un OPERADOR los carga y los cambia.
/// </summary>
[Trait("Api", "PostgreSQL")]
[Trait("Base", "PostgreSQL")]
public class CodigoOriginalMarcaApiPostgreSqlTests : IClassFixture<WebApplicationFactory<Program>>
{
    private const string JwtKey = "ClaveSecretaDePruebaMuyLargaParaQueNoFalle123!";
    private const string JwtIssuer = "LaCentralTests";
    private const string JwtAudience = "LaCentralTestsAudience";

    private readonly WebApplicationFactory<Program> _factory;
    private readonly ITestOutputHelper _salida;

    public CodigoOriginalMarcaApiPostgreSqlTests(WebApplicationFactory<Program> factory, ITestOutputHelper salida)
        => (_factory, _salida) = (factory, salida);

    private static readonly Dictionary<string, string?> ConfiguracionJwt = new()
    {
        ["Jwt:Key"] = JwtKey, ["Jwt:Issuer"] = JwtIssuer, ["Jwt:Audience"] = JwtAudience
    };

    private HttpClient Cliente(PostgreSqlPruebas fixture, int usuarioId)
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

        var token = new GeneradorToken(new ConfigurationBuilder().AddInMemoryCollection(ConfiguracionJwt).Build())
            .GenerarToken(usuarioId, "test.articulos", "OPERADOR", 1);
        cliente.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);
        return cliente;
    }

    private static async Task<(string? Original, string? Marca)> LeerAsync(PostgreSqlPruebas fixture, int id)
    {
        await using var relectura = fixture.CrearContexto();
        var fila = await relectura.Articulo.AsNoTracking().SingleAsync(a => a.Id == id);
        return (fila.CodigoOriginal, fila.Marca);
    }

    [PostgreSqlFact]
    public async Task Post_Put_YFicha_LlevanElOriginalYLaMarca()
    {
        await using var fixture = await PostgreSqlPruebas.CrearAsync(_salida);
        var usuario = await fixture.CrearUsuarioAsync();
        using var cliente = Cliente(fixture, usuario);

        var alta = await cliente.PostAsJsonAsync("/api/articulos",
            new { nombre = "Filtro de aceite", codigoOriginal = " w712 ", marca = " Mann " });
        Assert.Equal(HttpStatusCode.Created, alta.StatusCode);
        var id = (await alta.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("id").GetInt32();
        Assert.Equal(("W712", "Mann"), await LeerAsync(fixture, id));

        var cambio = await cliente.PutAsJsonAsync($"/api/articulos/{id}",
            new { nombre = "Filtro de aceite", marca = "Mahle" });
        Assert.Equal(HttpStatusCode.NoContent, cambio.StatusCode);
        Assert.Equal(("W712", "Mahle"), await LeerAsync(fixture, id));

        var ficha = await cliente.GetFromJsonAsync<JsonElement>($"/api/articulos/{id}");
        Assert.Equal("W712", ficha.GetProperty("codigoOriginal").GetString());
        Assert.Equal("Mahle", ficha.GetProperty("marca").GetString());
    }

    [PostgreSqlFact]
    public async Task Put_ConOriginalVacio_LoBorra()
    {
        await using var fixture = await PostgreSqlPruebas.CrearAsync(_salida);
        var usuario = await fixture.CrearUsuarioAsync();
        using var cliente = Cliente(fixture, usuario);
        var alta = await cliente.PostAsJsonAsync("/api/articulos",
            new { nombre = "Filtro de aceite", codigoOriginal = "W712", marca = "Mann" });
        var id = (await alta.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("id").GetInt32();

        var cambio = await cliente.PutAsJsonAsync($"/api/articulos/{id}",
            new { nombre = "Filtro de aceite", codigoOriginal = "" });

        Assert.Equal(HttpStatusCode.NoContent, cambio.StatusCode);
        Assert.Equal(((string?)null, "Mann"), await LeerAsync(fixture, id));
    }
}
