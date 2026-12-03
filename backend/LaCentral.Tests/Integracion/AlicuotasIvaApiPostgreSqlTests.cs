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
/// 058 · HU-FCO-08 (D-S7-02, D-S7-29): alícuotas de IVA de punta a punta, HTTP real contra PostgreSQL
/// real. Requiere el script 15 en el esquema fuente. Lo escrito se relee con un contexto nuevo.
/// </summary>
[Trait("Api", "PostgreSQL")]
[Trait("Base", "PostgreSQL")]
public class AlicuotasIvaApiPostgreSqlTests : IClassFixture<WebApplicationFactory<Program>>
{
    private static readonly Dictionary<string, string?> Configuracion = new()
    {
        ["Jwt:Key"] = "ClaveSecretaDePruebaMuyLargaParaQueNoFalle123!", ["Jwt:Issuer"] = "LaCentralTests",
        ["Jwt:Audience"] = "LaCentralTestsAudience",
    };

    private readonly WebApplicationFactory<Program> _factory;
    private readonly ITestOutputHelper _salida;

    public AlicuotasIvaApiPostgreSqlTests(WebApplicationFactory<Program> factory, ITestOutputHelper salida)
        => (_factory, _salida) = (factory, salida);

    private HttpClient Cliente(PostgreSqlPruebas fixture, int usuarioId, Dictionary<string, string?>? extra = null)
    {
        var configuracion = new Dictionary<string, string?>(Configuracion);
        foreach (var (clave, valor) in extra ?? []) configuracion[clave] = valor;
        var cliente = fixture.Liberar(_factory.WithWebHostBuilder(builder =>
        {
            builder.ConfigureAppConfiguration((_, config) => config.AddInMemoryCollection(configuracion));
            builder.ConfigureTestServices(servicios =>
            {
                servicios.RemoveAll<DbContextOptions<LaCentralDbContext>>();
                servicios.RemoveAll<IDbContextOptionsConfiguration<LaCentralDbContext>>();
                servicios.AddDbContext<LaCentralDbContext>(o => o.UseNpgsql(fixture.ConexionAislada));
            });
        })).CreateClient();
        var token = new GeneradorToken(new ConfigurationBuilder().AddInMemoryCollection(Configuracion).Build())
            .GenerarToken(usuarioId, "test.iva", "OPERADOR", 1);
        cliente.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);
        return cliente;
    }

    private sealed record Sembrado(int Usuario, int Proveedor, int Articulo, int Otro, short Sucursal);

    private static async Task<Sembrado> SembrarAsync(PostgreSqlPruebas fixture)
    {
        var usuario = await fixture.CrearUsuarioAsync("test.iva");
        await using var contexto = fixture.CrearContexto();
        var sucursal = await contexto.Sucursal.Where(s => !s.EsReclamos).OrderBy(s => s.Id).Select(s => s.Id).FirstAsync();
        var proveedor = new Proveedor { Codigo = "PRV-IVA", RazonSocial = "Proveedor IVA", Activo = true };
        var articulo = new Articulo { CodigoInterno = "IVA-1", Nombre = "Lámpara H7", Activo = true };
        var otro = new Articulo { CodigoInterno = "IVA-2", Nombre = "Tornillo", Activo = true };
        contexto.AddRange(proveedor, articulo, otro);
        await contexto.SaveChangesAsync();
        return new(usuario, proveedor.Id, articulo.Id, otro.Id, sucursal);
    }

    private static object Factura(Sembrado s, string numero, params decimal?[] alicuotas) => new
    {
        proveedorId = s.Proveedor, numero, fechaEmision = "2026-11-30", tipoComprobante = "A",
        percepcionIva = 1m, percepcionIibb = 2m, percepcionMunicipal = 4m, percepcionGanancias = 8m,
        // Una línea por artículo y sucursal (clave del detalle): cada alícuota va en un artículo distinto.
        lineas = alicuotas.Select((a, i) => new { articuloId = i == 0 ? s.Articulo : s.Otro, sucursalId = s.Sucursal, cantidad = 1m, precioUnitario = 100m,
            descuentoPorcentaje = 0m, alicuotaIva = a }).ToArray(),
    };

    // CA-001: los desplegables salen de la configuración; una nueva aparece sin cambiar código.
    [PostgreSqlFact]
    public async Task CA001_LasAlicuotasSalenDeLaConfiguracion()
    {
        await using var fixture = await PostgreSqlPruebas.CrearAsync(_salida);
        var s = await SembrarAsync(fixture);
        using var porDefecto = Cliente(fixture, s.Usuario);
        using var conUnaNueva = Cliente(fixture, s.Usuario, new() { ["Iva:Alicuotas:0"] = "21", ["Iva:Alicuotas:1"] = "10.5", ["Iva:Alicuotas:2"] = "27" });

        var respuesta = await porDefecto.GetAsync("/api/iva/alicuotas");
        Assert.Equal(HttpStatusCode.OK, respuesta.StatusCode);
        Assert.Equal([21m, 10.5m], (await respuesta.Content.ReadFromJsonAsync<decimal[]>())!);
        Assert.Equal([27m, 21m, 10.5m], (await (await conUnaNueva.GetAsync("/api/iva/alicuotas")).Content.ReadFromJsonAsync<decimal[]>())!);

        porDefecto.DefaultRequestHeaders.Authorization = null;
        Assert.Equal(HttpStatusCode.Unauthorized, (await porDefecto.GetAsync("/api/iva/alicuotas")).StatusCode);
    }

    // CA-003 y CA-008: cada línea guarda la suya; cambiar después la del artículo no toca la factura.
    [PostgreSqlFact]
    public async Task CA003_CA008_LaLineaGuardaSuAlicuota_YCambiarLaDelArticuloNoLaToca()
    {
        await using var fixture = await PostgreSqlPruebas.CrearAsync(_salida);
        var s = await SembrarAsync(fixture);
        using var http = Cliente(fixture, s.Usuario);

        var respuesta = await http.PostAsJsonAsync("/api/facturas-compra", Factura(s, "A-0058-00000001", 10.5m, null));
        Assert.Equal(HttpStatusCode.Created, respuesta.StatusCode);
        var id = (await respuesta.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("id").GetInt32();
        Assert.Equal(HttpStatusCode.NoContent,
            (await http.PutAsJsonAsync($"/api/articulos/{s.Articulo}/alicuota-iva", new { alicuotaIva = 21m })).StatusCode);

        await using var relectura = fixture.CrearContexto();
        var alicuotas = await relectura.FacturaCompraDetalle.AsNoTracking().Where(d => d.FacturaCompraId == id)
            .OrderBy(d => d.AlicuotaIva).Select(d => d.AlicuotaIva).ToListAsync();
        Assert.Equal([10.5m, 21m], alicuotas);
    }

    // CA-002: la del artículo se cambia y la ficha la muestra; la que no está habilitada no entra.
    [PostgreSqlFact]
    public async Task CA002_LaDelArticuloSeCambia_YLaFichaLaMuestra_UnaNoHabilitadaEs400()
    {
        await using var fixture = await PostgreSqlPruebas.CrearAsync(_salida);
        var s = await SembrarAsync(fixture);
        using var http = Cliente(fixture, s.Usuario);

        Assert.Equal(HttpStatusCode.NoContent,
            (await http.PutAsJsonAsync($"/api/articulos/{s.Articulo}/alicuota-iva", new { alicuotaIva = 10.5m })).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest,
            (await http.PutAsJsonAsync($"/api/articulos/{s.Articulo}/alicuota-iva", new { alicuotaIva = 27m })).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound,
            (await http.PutAsJsonAsync("/api/articulos/999999/alicuota-iva", new { alicuotaIva = 21m })).StatusCode);

        await using (var relectura = fixture.CrearContexto())
            Assert.Equal(10.5m, await relectura.Articulo.Where(a => a.Id == s.Articulo).Select(a => a.AlicuotaIva).SingleAsync());
        var ficha = await (await http.GetAsync($"/api/articulos/{s.Articulo}")).Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal(10.5m, ficha.GetProperty("alicuotaIva").GetDecimal());
    }

    // CA-004: después de registrada, los totales salen de lo que guardó cada línea.
    [PostgreSqlFact]
    public async Task CA004_LaFacturaRegistrada_DiscriminaPorAlicuota()
    {
        await using var fixture = await PostgreSqlPruebas.CrearAsync(_salida);
        var s = await SembrarAsync(fixture);
        using var http = Cliente(fixture, s.Usuario);
        var respuesta = await http.PostAsJsonAsync("/api/facturas-compra", Factura(s, "A-0058-00000003", 10.5m, 21m));
        var id = (await respuesta.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("id").GetInt32();

        var consulta = await http.GetAsync($"/api/facturas-compra/{id}/totales");
        Assert.Equal(HttpStatusCode.OK, consulta.StatusCode);
        var totales = await consulta.Content.ReadFromJsonAsync<JsonElement>();

        // Percepciones 1 + 2 + 4 + 8: si una no se lee de la base, la suma cambia.
        Assert.Equal((200m, 31.5m, 15m, 246.5m), (totales.GetProperty("neto").GetDecimal(), totales.GetProperty("iva").GetDecimal(),
            totales.GetProperty("percepciones").GetDecimal(), totales.GetProperty("total").GetDecimal()));
        var alicuotas = totales.GetProperty("alicuotas").EnumerateArray()
            .Select(a => (a.GetProperty("alicuota").GetDecimal(), a.GetProperty("iva").GetDecimal())).ToArray();
        Assert.Equal([(21m, 21m), (10.5m, 10.5m)], alicuotas);
        Assert.Equal(HttpStatusCode.NotFound, (await http.GetAsync("/api/facturas-compra/999999/totales")).StatusCode);
    }

    // D-S7-29: una línea sin dato (NULL, p. ej. cargada antes del re-scaffold del 15) se lee al 21 %.
    [PostgreSqlFact]
    public async Task CA004_UnaLineaSinAlicuotaEnLaBase_SeLeeAl21()
    {
        await using var fixture = await PostgreSqlPruebas.CrearAsync(_salida);
        var s = await SembrarAsync(fixture);
        using var http = Cliente(fixture, s.Usuario);
        var respuesta = await http.PostAsJsonAsync("/api/facturas-compra", Factura(s, "A-0058-00000004", 10.5m));
        var id = (await respuesta.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("id").GetInt32();
        await using (var c = fixture.CrearContexto())
            Assert.Equal(1, await c.FacturaCompraDetalle.Where(d => d.FacturaCompraId == id)
                .ExecuteUpdateAsync(u => u.SetProperty(d => d.AlicuotaIva, (decimal?)null)));

        var totales = await (await http.GetAsync($"/api/facturas-compra/{id}/totales")).Content.ReadFromJsonAsync<JsonElement>();

        Assert.Equal(21m, totales.GetProperty("iva").GetDecimal());
        Assert.Equal(21m, totales.GetProperty("alicuotas")[0].GetProperty("alicuota").GetDecimal());
    }

    // CA-004: el cálculo antes de confirmar discrimina por alícuota.
    [PostgreSqlFact]
    public async Task CA004_ElCalculoDiscriminaPorAlicuota()
    {
        await using var fixture = await PostgreSqlPruebas.CrearAsync(_salida);
        var s = await SembrarAsync(fixture);
        using var http = Cliente(fixture, s.Usuario);

        var totales = await (await http.PostAsJsonAsync("/api/facturas-compra/calculo", Factura(s, "A-0058-00000002", 21m, 10.5m)))
            .Content.ReadFromJsonAsync<JsonElement>();

        Assert.Equal(31.5m, totales.GetProperty("iva").GetDecimal());
        var alicuotas = totales.GetProperty("alicuotas").EnumerateArray()
            .Select(a => (a.GetProperty("alicuota").GetDecimal(), a.GetProperty("neto").GetDecimal(), a.GetProperty("iva").GetDecimal())).ToArray();
        Assert.Equal([(21m, 100m, 21m), (10.5m, 100m, 10.5m)], alicuotas);
    }
}
