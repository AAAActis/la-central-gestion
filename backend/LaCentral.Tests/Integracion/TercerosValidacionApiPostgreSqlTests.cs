using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using LaCentral.Api.Seguridad;
using LaCentral.Data.Models;
using LaCentral.Tests.Infraestructura;
using Microsoft.AspNetCore.Mvc;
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
/// Auditoría 04/12 F2 · entradas de clientes y proveedores que la base rechaza (largo, CHECK de formato
/// del CUIT y de condición fiscal) tienen que volver 400 con el campo en el mensaje, no 500. Contra
/// PostgreSQL real: el 500 sale de la base. Se relee la fila con un contexto nuevo: no cambió.
/// </summary>
[Trait("Api", "PostgreSQL")]
[Trait("Base", "PostgreSQL")]
public class TercerosValidacionApiPostgreSqlTests : IClassFixture<WebApplicationFactory<Program>>
{
    private const string JwtKey = "ClaveSecretaDePruebaMuyLargaParaQueNoFalle123!";
    private const string JwtIssuer = "LaCentralTests";
    private const string JwtAudience = "LaCentralTestsAudience";
    private const string CuitValido = "30-12345678-9";

    private readonly WebApplicationFactory<Program> _factory;
    private readonly ITestOutputHelper _salida;

    public TercerosValidacionApiPostgreSqlTests(WebApplicationFactory<Program> factory, ITestOutputHelper salida)
        => (_factory, _salida) = (factory, salida);

    private static object ClienteBody(string? cuit = null, string? condicion = null, string? telefono = null, string? direccion = null) => new
    {
        codigo = "CLI-F2", razonSocial = "Cliente F2", cuit, condicionFiscal = condicion, condicionPago = "Contado",
        telefonos = new[] { telefono ?? "351 000-0000" }, direcciones = direccion is null ? Array.Empty<string>() : new[] { direccion },
    };

    private static object ProveedorBody(string razonSocial = "Proveedor F2", string cuit = CuitValido, string? url = null,
        string? telefono = null, string? direccion = null) => new
    {
        razonSocial, cuit, urlReferencia = url, tipoComprobanteHabitual = (string?)null,
        telefonos = new[] { telefono ?? "351 000-0000" }, direcciones = direccion is null ? Array.Empty<string>() : new[] { direccion },
    };

    // ── Fila 1 · teléfono > 60 o dirección > 120 (alcanzable desde la pantalla) ─────────────────────────

    [Theory]
    [InlineData("telefono")]
    [InlineData("direccion")]
    public async Task AltaCliente_ConTelefonoODireccionMuyLargos_Es400YNoLoGuarda(string campo)
    {
        await using var fixture = await PostgreSqlPruebas.CrearAsync(_salida);
        using var http = Http(fixture, await fixture.CrearUsuarioAsync());

        var respuesta = await http.PostAsJsonAsync("/api/clientes", campo == "telefono"
            ? ClienteBody(telefono: new string('1', 61)) : ClienteBody(direccion: new string('a', 121)));

        await Afirmar400Async(respuesta, campo == "telefono" ? "teléfono" : "dirección");
        await using var lectura = fixture.CrearContexto();
        Assert.False(await lectura.Cliente.AnyAsync(c => c.Codigo == "CLI-F2"));
    }

    [Theory]
    [InlineData("telefono")]
    [InlineData("direccion")]
    public async Task ModificarCliente_ConTelefonoODireccionMuyLargos_Es400YNoCambia(string campo)
    {
        await using var fixture = await PostgreSqlPruebas.CrearAsync(_salida);
        using var http = Http(fixture, await fixture.CrearUsuarioAsync());
        var id = await AltaClienteAsync(http, fixture);

        var respuesta = await http.PutAsJsonAsync($"/api/clientes/{id}", campo == "telefono"
            ? ClienteBody(telefono: new string('1', 61)) : ClienteBody(direccion: new string('a', 121)));

        await Afirmar400Async(respuesta, campo == "telefono" ? "teléfono" : "dirección");
        await using var lectura = fixture.CrearContexto();
        Assert.Equal(["351 000-0000"], await lectura.ClienteTelefono.Where(t => t.ClienteId == id).Select(t => t.Numero).ToListAsync());
        Assert.False(await lectura.ClienteDireccion.AnyAsync(d => d.ClienteId == id));
    }

    [Theory]
    [InlineData("alta", "telefono")]
    [InlineData("alta", "direccion")]
    [InlineData("modificacion", "telefono")]
    [InlineData("modificacion", "direccion")]
    public async Task Proveedor_ConTelefonoODireccionMuyLargos_Es400(string operacion, string campo)
    {
        await using var fixture = await PostgreSqlPruebas.CrearAsync(_salida);
        using var http = Http(fixture, await fixture.CrearUsuarioAsync());
        var telefono = campo == "telefono" ? new string('1', 61) : null;
        var direccion = campo == "direccion" ? new string('a', 121) : null;

        HttpResponseMessage respuesta;
        if (operacion == "alta")
            respuesta = await http.PostAsJsonAsync("/api/proveedores", new
            {
                codigo = "PRV-F2", razonSocial = "Proveedor F2", telefonos = new[] { telefono ?? "351" },
                direcciones = direccion is null ? Array.Empty<string>() : new[] { direccion },
            });
        else
            respuesta = await http.PutAsJsonAsync($"/api/proveedores/{await AltaProveedorAsync(http, fixture)}",
                ProveedorBody(telefono: telefono, direccion: direccion));

        await Afirmar400Async(respuesta, campo == "telefono" ? "teléfono" : "dirección");
        // Auditor F2: releer con un contexto nuevo. En el alta no quedó el proveedor; en la modificación, el contacto no cambió.
        await using var lectura = fixture.CrearContexto();
        var proveedor = await lectura.Proveedor.AsNoTracking().SingleOrDefaultAsync(p => p.Codigo == "PRV-F2");
        if (operacion == "alta")
            Assert.Null(proveedor);
        else
        {
            Assert.Equal(["351 000-0000"], await lectura.ProveedorTelefono.Where(t => t.ProveedorId == proveedor!.Id).Select(t => t.Numero).ToListAsync());
            Assert.False(await lectura.ProveedorDireccion.AnyAsync(d => d.ProveedorId == proveedor!.Id));
        }
    }

    // ── Fila 2 · PUT /api/proveedores sin límites (solo por API) ────────────────────────────────────────

    [Theory]
    [InlineData("razon", "razón social")]
    [InlineData("cuit", "CUIT")]
    [InlineData("url", "URL")]
    public async Task ModificarProveedor_ConCampoMuyLargo_Es400YNoCambia(string campo, string enElMensaje)
    {
        await using var fixture = await PostgreSqlPruebas.CrearAsync(_salida);
        using var http = Http(fixture, await fixture.CrearUsuarioAsync());
        var id = await AltaProveedorAsync(http, fixture);

        var respuesta = await http.PutAsJsonAsync($"/api/proveedores/{id}", campo switch
        {
            "razon" => ProveedorBody(razonSocial: new string('R', 121)),
            "cuit" => ProveedorBody(cuit: "30-12345678-99"),
            _ => ProveedorBody(url: "https://example.com/" + new string('a', 290)),
        });

        await Afirmar400Async(respuesta, enElMensaje);
        await using var lectura = fixture.CrearContexto();
        var fila = await lectura.Proveedor.AsNoTracking().SingleAsync(p => p.Id == id);
        Assert.Equal(("Proveedor F2", CuitValido, (string?)null), (fila.RazonSocial, fila.Cuit, fila.UrlReferencia));
    }

    // ── Fila 3 · CUIT con otro formato (CHECK *_cuit_formato, solo por API) ─────────────────────────────

    [Theory]
    [InlineData("alta cliente")]
    [InlineData("modificacion cliente")]
    [InlineData("alta proveedor")]
    [InlineData("modificacion proveedor")]
    public async Task CuitConOtroFormato_Es400(string operacion)
    {
        await using var fixture = await PostgreSqlPruebas.CrearAsync(_salida);
        using var http = Http(fixture, await fixture.CrearUsuarioAsync());
        const string sinGuiones = "30123456789";

        var respuesta = operacion switch
        {
            "alta cliente" => await http.PostAsJsonAsync("/api/clientes", ClienteBody(cuit: sinGuiones)),
            "modificacion cliente" => await http.PutAsJsonAsync($"/api/clientes/{await AltaClienteAsync(http, fixture)}", ClienteBody(cuit: sinGuiones)),
            "alta proveedor" => await http.PostAsJsonAsync("/api/proveedores", new { codigo = "PRV-F2", razonSocial = "Proveedor F2", cuit = sinGuiones }),
            _ => await http.PutAsJsonAsync($"/api/proveedores/{await AltaProveedorAsync(http, fixture)}", ProveedorBody(cuit: sinGuiones)),
        };

        await Afirmar400Async(respuesta, "CUIT");
        await using var lectura = fixture.CrearContexto();
        Assert.False(await lectura.Cliente.AnyAsync(c => c.CuitCuil == sinGuiones));
        Assert.False(await lectura.Proveedor.AnyAsync(p => p.Cuit == sinGuiones));
    }

    // Verificador F2, ronda 1: en .NET «$» acepta un salto de línea final y el CHECK no, pero el caso no llega a la base:
    // el alta lo corta el DTO y la modificación el largo de ClienteValidaciones (14 > 13); proveedor recorta el CUIT.
    [PostgreSqlFact]
    public async Task ModificarCliente_ConCuitYSaltoDeLineaFinal_Es400YNoCambia()
    {
        await using var fixture = await PostgreSqlPruebas.CrearAsync(_salida);
        using var http = Http(fixture, await fixture.CrearUsuarioAsync());
        var id = await AltaClienteAsync(http, fixture);

        var respuesta = await http.PutAsJsonAsync($"/api/clientes/{id}", ClienteBody(cuit: CuitValido + "\n"));

        await Afirmar400Async(respuesta, "CUIT");
        await using var lectura = fixture.CrearContexto();
        Assert.Null((await lectura.Cliente.AsNoTracking().SingleAsync(c => c.Id == id)).CuitCuil);
    }

    // Auditor F2: un CUIT de cliente vacío o en blanco es «sin CUIT» (NULL), como en el alta de proveedor; guardar ""
    // lo rechaza cliente_cuit_formato (23514) y daba 500.
    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public async Task Cliente_ConCuitVacioOEnBlanco_SeGuardaSinCuit(string vacio)
    {
        await using var fixture = await PostgreSqlPruebas.CrearAsync(_salida);
        using var http = Http(fixture, await fixture.CrearUsuarioAsync());

        var alta = await http.PostAsJsonAsync("/api/clientes", ClienteBody(cuit: vacio));
        Assert.Equal(HttpStatusCode.OK, alta.StatusCode);
        int id;
        await using (var lectura = fixture.CrearContexto())
        {
            var fila = await lectura.Cliente.AsNoTracking().SingleAsync(c => c.Codigo == "CLI-F2");
            Assert.Null(fila.CuitCuil);
            id = fila.Id;
        }

        var modificacion = await http.PutAsJsonAsync($"/api/clientes/{id}", ClienteBody(cuit: vacio));
        Assert.Equal(HttpStatusCode.NoContent, modificacion.StatusCode);
        await using var relectura = fixture.CrearContexto();
        Assert.Null((await relectura.Cliente.AsNoTracking().SingleAsync(c => c.Id == id)).CuitCuil);
    }

    // Verificador F2, ronda 3 (C5, M5): un CUIT válido llega tal cual a cuit_cuil en el alta y en la modificación.
    [PostgreSqlFact]
    public async Task Cliente_ConCuitValido_LoGuardaEnElAltaYEnLaModificacion()
    {
        await using var fixture = await PostgreSqlPruebas.CrearAsync(_salida);
        using var http = Http(fixture, await fixture.CrearUsuarioAsync());

        Assert.Equal(HttpStatusCode.OK, (await http.PostAsJsonAsync("/api/clientes", ClienteBody(cuit: CuitValido))).StatusCode);
        int id;
        await using (var lectura = fixture.CrearContexto())
        {
            var fila = await lectura.Cliente.AsNoTracking().SingleAsync(c => c.Codigo == "CLI-F2");
            Assert.Equal(CuitValido, fila.CuitCuil);
            id = fila.Id;
        }

        Assert.Equal(HttpStatusCode.NoContent, (await http.PutAsJsonAsync($"/api/clientes/{id}", ClienteBody(cuit: "27-31415926-5"))).StatusCode);
        await using var relectura = fixture.CrearContexto();
        Assert.Equal("27-31415926-5", (await relectura.Cliente.AsNoTracking().SingleAsync(c => c.Id == id)).CuitCuil);
    }

    // ── Fila 4 · condición fiscal fuera de la lista (CHECK cliente_condicion_fiscal_valida, solo por API) ─

    [Theory]
    [InlineData("alta")]
    [InlineData("modificacion")]
    public async Task Cliente_ConCondicionFiscalFueraDeLaLista_Es400(string operacion)
    {
        await using var fixture = await PostgreSqlPruebas.CrearAsync(_salida);
        using var http = Http(fixture, await fixture.CrearUsuarioAsync());

        var respuesta = operacion == "alta"
            ? await http.PostAsJsonAsync("/api/clientes", ClienteBody(condicion: "INVENTADA"))
            : await http.PutAsJsonAsync($"/api/clientes/{await AltaClienteAsync(http, fixture)}", ClienteBody(condicion: "INVENTADA"));

        await Afirmar400Async(respuesta, "condición fiscal");
        await using var lectura = fixture.CrearContexto();
        Assert.False(await lectura.Cliente.AnyAsync(c => c.CondicionFiscal == "INVENTADA"));
    }

    private static async Task Afirmar400Async(HttpResponseMessage respuesta, string campo)
    {
        Assert.Equal(HttpStatusCode.BadRequest, respuesta.StatusCode);
        var problema = await respuesta.Content.ReadFromJsonAsync<ProblemDetails>();
        Assert.Contains(campo, problema?.Detail ?? "", StringComparison.OrdinalIgnoreCase);
    }

    private static async Task<int> AltaClienteAsync(HttpClient http, PostgreSqlPruebas fixture)
    {
        Assert.Equal(HttpStatusCode.OK, (await http.PostAsJsonAsync("/api/clientes", ClienteBody())).StatusCode);
        await using var lectura = fixture.CrearContexto();
        return await lectura.Cliente.Where(c => c.Codigo == "CLI-F2").Select(c => c.Id).SingleAsync();
    }

    private static async Task<int> AltaProveedorAsync(HttpClient http, PostgreSqlPruebas fixture)
    {
        var alta = await http.PostAsJsonAsync("/api/proveedores", new
        {
            codigo = "PRV-F2", razonSocial = "Proveedor F2", cuit = CuitValido, telefonos = new[] { "351 000-0000" },
        });
        Assert.True(alta.IsSuccessStatusCode, await alta.Content.ReadAsStringAsync());
        await using var lectura = fixture.CrearContexto();
        return await lectura.Proveedor.Where(p => p.Codigo == "PRV-F2").Select(p => p.Id).SingleAsync();
    }

    private static readonly Dictionary<string, string?> ConfiguracionJwt = new()
    {
        ["Jwt:Key"] = JwtKey, ["Jwt:Issuer"] = JwtIssuer, ["Jwt:Audience"] = JwtAudience
    };

    private HttpClient Http(PostgreSqlPruebas fixture, int usuarioId)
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
            .GenerarToken(usuarioId, "test.terceros", "OPERADOR", 1);
        cliente.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);
        return cliente;
    }
}
