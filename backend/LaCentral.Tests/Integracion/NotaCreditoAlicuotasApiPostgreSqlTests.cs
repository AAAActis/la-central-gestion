using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using LaCentral.Api.Seguridad;
using LaCentral.Data.Models;
using LaCentral.Data.Repositorios;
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
/// 058 · CA-005, CA-006 y CA-007 (D-S7-27): la nota de crédito y la lectura del PDF con alícuotas,
/// HTTP real contra PostgreSQL real. Requiere el script 15. Lo escrito se relee con un contexto nuevo.
/// </summary>
[Trait("Api", "PostgreSQL")]
[Trait("Base", "PostgreSQL")]
public class NotaCreditoAlicuotasApiPostgreSqlTests : IClassFixture<WebApplicationFactory<Program>>
{
    private static readonly Dictionary<string, string?> Configuracion = new()
    {
        ["Jwt:Key"] = "ClaveSecretaDePruebaMuyLargaParaQueNoFalle123!", ["Jwt:Issuer"] = "LaCentralTests",
        ["Jwt:Audience"] = "LaCentralTestsAudience",
    };

    private readonly WebApplicationFactory<Program> _factory;
    private readonly ITestOutputHelper _salida;

    public NotaCreditoAlicuotasApiPostgreSqlTests(WebApplicationFactory<Program> factory, ITestOutputHelper salida)
        => (_factory, _salida) = (factory, salida);

    private HttpClient Cliente(PostgreSqlPruebas fixture, int usuarioId)
    {
        var cliente = fixture.Liberar(_factory.WithWebHostBuilder(builder =>
        {
            builder.ConfigureAppConfiguration((_, config) => config.AddInMemoryCollection(Configuracion));
            builder.ConfigureTestServices(servicios =>
            {
                servicios.RemoveAll<DbContextOptions<LaCentralDbContext>>();
                servicios.RemoveAll<IDbContextOptionsConfiguration<LaCentralDbContext>>();
                servicios.AddDbContext<LaCentralDbContext>(o => o.UseNpgsql(fixture.ConexionAislada));
            });
        })).CreateClient();
        var token = new GeneradorToken(new ConfigurationBuilder().AddInMemoryCollection(Configuracion).Build())
            .GenerarToken(usuarioId, "test.nc.iva", "OPERADOR", 1);
        cliente.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);
        return cliente;
    }

    private sealed record Sembrado(int Usuario, int Proveedor, int Reducido, int General, short Sucursal, int Factura);

    /// <summary>Una factura A con una línea al 10,5 % (1 × 100) y otra al 21 % (1 × 300), registrada por la API.</summary>
    private async Task<(Sembrado S, HttpClient Http)> SembrarAsync(PostgreSqlPruebas fixture)
    {
        var usuario = await fixture.CrearUsuarioAsync("test.nc.iva");
        short sucursal;
        Proveedor proveedor;
        Articulo reducido, general;
        await using (var contexto = fixture.CrearContexto())
        {
            sucursal = await contexto.Sucursal.Where(s => !s.EsReclamos).OrderBy(s => s.Id).Select(s => s.Id).FirstAsync();
            proveedor = new Proveedor { Codigo = "PRV-NCI", RazonSocial = "Proveedor NC IVA", Activo = true };
            reducido = new Articulo { CodigoInterno = "NCI-1", Nombre = "Pan rallado", Activo = true, AlicuotaIva = 10.5m };
            general = new Articulo { CodigoInterno = "NCI-2", Nombre = "Filtro de aire", Activo = true };
            contexto.AddRange(proveedor, reducido, general);
            await contexto.SaveChangesAsync();
        }
        var http = Cliente(fixture, usuario);
        var respuesta = await http.PostAsJsonAsync("/api/facturas-compra", new
        {
            proveedorId = proveedor.Id, numero = "A-0058-00000101", fechaEmision = "2026-11-30", tipoComprobante = "A",
            lineas = new[]
            {
                new { articuloId = reducido.Id, sucursalId = sucursal, cantidad = 1m, precioUnitario = 100m, descuentoPorcentaje = 0m, alicuotaIva = 10.5m },
                new { articuloId = general.Id, sucursalId = sucursal, cantidad = 1m, precioUnitario = 300m, descuentoPorcentaje = 0m, alicuotaIva = 21m },
            },
        });
        Assert.Equal(HttpStatusCode.Created, respuesta.StatusCode);
        var factura = (await respuesta.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("id").GetInt32();
        return (new(usuario, proveedor.Id, reducido.Id, general.Id, sucursal, factura), http);
    }

    private static object Devolucion(Sembrado s, decimal importe) => new
    {
        proveedorId = s.Proveedor, numero = "0010-00000101", fechaEmision = "2026-11-30", clase = "DEVOLUCION", importeNeto = importe,
        facturaIds = new[] { s.Factura },
        lineas = new[] { new { articuloId = s.Reducido, sucursalId = s.Sucursal, cantidad = 1m }, new { articuloId = s.General, sucursalId = s.Sucursal, cantidad = 1m } },
    };

    [PostgreSqlFact]
    public async Task CA005_LaDevolucionGuardaEnCadaLineaLaAlicuotaDeLaFactura()
    {
        await using var fixture = await PostgreSqlPruebas.CrearAsync(_salida);
        var (s, http) = await SembrarAsync(fixture);
        using var _ = http;

        var respuesta = await http.PostAsJsonAsync("/api/notas-credito-compra", Devolucion(s, 400m));

        Assert.Equal(HttpStatusCode.Created, respuesta.StatusCode);
        var id = (await respuesta.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("id").GetInt32();
        await using var relectura = fixture.CrearContexto();
        var alicuotas = await relectura.NotaCreditoCompraDetalle.AsNoTracking().Where(d => d.NotaCreditoCompraId == id)
            .ToDictionaryAsync(d => d.ArticuloId, d => d.AlicuotaIva);
        Assert.Equal((10.5m, 21m), (alicuotas.GetValueOrDefault(s.Reducido), alicuotas.GetValueOrDefault(s.General)));
    }

    // Sobre dos facturas, el artículo toma la alícuota de la más reciente; una línea sin dato (D-S7-29) va al 21 %.
    [PostgreSqlFact]
    public async Task CA005_ConDosFacturas_TomaLaDeLaMasReciente_YUnaLineaSinAlicuotaVaAl21()
    {
        await using var fixture = await PostgreSqlPruebas.CrearAsync(_salida);
        var (s, http) = await SembrarAsync(fixture);
        using var _ = http;
        var segunda = await http.PostAsJsonAsync("/api/facturas-compra", new
        {
            proveedorId = s.Proveedor, numero = "A-0058-00000102", fechaEmision = "2026-12-01", tipoComprobante = "A",
            lineas = new[] { new { articuloId = s.Reducido, sucursalId = s.Sucursal, cantidad = 1m, precioUnitario = 100m, descuentoPorcentaje = 0m, alicuotaIva = 21m } },
        });
        Assert.Equal(HttpStatusCode.Created, segunda.StatusCode);
        var factura2 = (await segunda.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("id").GetInt32();
        await using (var c = fixture.CrearContexto())
            Assert.Equal(1, await c.FacturaCompraDetalle.Where(d => d.FacturaCompraId == s.Factura && d.ArticuloId == s.General)
                .ExecuteUpdateAsync(u => u.SetProperty(d => d.AlicuotaIva, (decimal?)null)));

        var respuesta = await http.PostAsJsonAsync("/api/notas-credito-compra", new
        {
            proveedorId = s.Proveedor, numero = "0010-00000103", fechaEmision = "2026-12-01", clase = "DEVOLUCION", importeNeto = 400m,
            facturaIds = new[] { s.Factura, factura2 },
            lineas = new[] { new { articuloId = s.Reducido, sucursalId = s.Sucursal, cantidad = 1m }, new { articuloId = s.General, sucursalId = s.Sucursal, cantidad = 1m } },
        });

        Assert.Equal(HttpStatusCode.Created, respuesta.StatusCode);
        var id = (await respuesta.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("id").GetInt32();
        await using var relectura = fixture.CrearContexto();
        var alicuotas = await relectura.NotaCreditoCompraDetalle.AsNoTracking().Where(d => d.NotaCreditoCompraId == id)
            .ToDictionaryAsync(d => d.ArticuloId, d => d.AlicuotaIva);
        Assert.Equal((21m, 21m), (alicuotas.GetValueOrDefault(s.Reducido), alicuotas.GetValueOrDefault(s.General)));
    }

    // D-S7-33 (02/12/2026): «el mismo IVA que tenía en la factura». Si el artículo está en varias
    // facturas de la nota, manda la de fecha de emisión más reciente, no la última cargada.
    [PostgreSqlFact]
    public async Task CA005_ConDosFacturas_TomaLaDeEmisionMasReciente_AunqueSeHayaCargadoAntes()
    {
        await using var fixture = await PostgreSqlPruebas.CrearAsync(_salida);
        var (s, http) = await SembrarAsync(fixture);
        using var _ = http;
        var anterior = await http.PostAsJsonAsync("/api/facturas-compra", new
        {
            proveedorId = s.Proveedor, numero = "A-0058-00000099", fechaEmision = "2026-11-01", tipoComprobante = "A",
            lineas = new[] { new { articuloId = s.Reducido, sucursalId = s.Sucursal, cantidad = 1m, precioUnitario = 100m, descuentoPorcentaje = 0m, alicuotaIva = 21m } },
        });
        Assert.Equal(HttpStatusCode.Created, anterior.StatusCode);
        var facturaAnterior = (await anterior.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("id").GetInt32();
        Assert.True(facturaAnterior > s.Factura);

        var respuesta = await http.PostAsJsonAsync("/api/notas-credito-compra", new
        {
            proveedorId = s.Proveedor, numero = "0010-00000104", fechaEmision = "2026-12-01", clase = "DEVOLUCION", importeNeto = 100m,
            facturaIds = new[] { facturaAnterior, s.Factura },
            lineas = new[] { new { articuloId = s.Reducido, sucursalId = s.Sucursal, cantidad = 1m } },
        });

        Assert.Equal(HttpStatusCode.Created, respuesta.StatusCode);
        var id = (await respuesta.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("id").GetInt32();
        await using var relectura = fixture.CrearContexto();
        Assert.Equal(10.5m, await relectura.NotaCreditoCompraDetalle.AsNoTracking()
            .Where(d => d.NotaCreditoCompraId == id).Select(d => d.AlicuotaIva).SingleAsync());
    }

    // D-S7-33: con la misma fecha de emisión, manda la última cargada.
    [PostgreSqlFact]
    public async Task CA005_ConDosFacturasDelMismoDia_TomaLaUltimaCargada()
    {
        await using var fixture = await PostgreSqlPruebas.CrearAsync(_salida);
        var (s, http) = await SembrarAsync(fixture);
        using var _ = http;
        var mismoDia = await http.PostAsJsonAsync("/api/facturas-compra", new
        {
            proveedorId = s.Proveedor, numero = "A-0058-00000098", fechaEmision = "2026-11-30", tipoComprobante = "A",
            lineas = new[] { new { articuloId = s.Reducido, sucursalId = s.Sucursal, cantidad = 1m, precioUnitario = 100m, descuentoPorcentaje = 0m, alicuotaIva = 21m } },
        });
        Assert.Equal(HttpStatusCode.Created, mismoDia.StatusCode);
        var ultima = (await mismoDia.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("id").GetInt32();
        Assert.True(ultima > s.Factura);

        var respuesta = await http.PostAsJsonAsync("/api/notas-credito-compra", new
        {
            proveedorId = s.Proveedor, numero = "0010-00000105", fechaEmision = "2026-12-01", clase = "DEVOLUCION", importeNeto = 100m,
            facturaIds = new[] { s.Factura, ultima },
            lineas = new[] { new { articuloId = s.Reducido, sucursalId = s.Sucursal, cantidad = 1m } },
        });

        Assert.Equal(HttpStatusCode.Created, respuesta.StatusCode);
        var id = (await respuesta.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("id").GetInt32();
        await using var relectura = fixture.CrearContexto();
        Assert.Equal(21m, await relectura.NotaCreditoCompraDetalle.AsNoTracking()
            .Where(d => d.NotaCreditoCompraId == id).Select(d => d.AlicuotaIva).SingleAsync());
    }

    [PostgreSqlFact]
    public async Task CA005_CA006_ElCalculo_DevolucionPorAlicuotaDeLaFactura_BonificacionAl21()
    {
        await using var fixture = await PostgreSqlPruebas.CrearAsync(_salida);
        var (s, http) = await SembrarAsync(fixture);
        using var _ = http;

        var devolucion = await http.PostAsJsonAsync("/api/notas-credito-compra/calculo", Devolucion(s, 400m));
        var bonificacion = await http.PostAsJsonAsync("/api/notas-credito-compra/calculo", new
        {
            proveedorId = s.Proveedor, numero = "0010-00000102", fechaEmision = "2026-11-30", clase = "BONIFICACION", importeNeto = 400m,
            facturaIds = new[] { s.Factura },
        });

        Assert.Equal((HttpStatusCode.OK, HttpStatusCode.OK), (devolucion.StatusCode, bonificacion.StatusCode));
        static (decimal, decimal, decimal)[] Alicuotas(JsonElement t)
        {
            Assert.Equal(JsonValueKind.Array, t.GetProperty("alicuotas").ValueKind);
            return t.GetProperty("alicuotas").EnumerateArray()
                .Select(a => (a.GetProperty("alicuota").GetDecimal(), a.GetProperty("neto").GetDecimal(), a.GetProperty("iva").GetDecimal())).ToArray();
        }
        Assert.Equal([(21m, 300m, 63m), (10.5m, 100m, 10.5m)], Alicuotas(await devolucion.Content.ReadFromJsonAsync<JsonElement>()));
        Assert.Equal([(21m, 400m, 84m)], Alicuotas(await bonificacion.Content.ReadFromJsonAsync<JsonElement>()));
    }

    // CA-007: la alícuota que la lectura del PDF propone sale del artículo; sin dato, 21 %.
    [PostgreSqlFact]
    public async Task CA007_LasAlicuotasDeLosArticulos_SinDatoEs21()
    {
        await using var fixture = await PostgreSqlPruebas.CrearAsync(_salida);
        var (s, http) = await SembrarAsync(fixture);
        http.Dispose();
        await using (var contexto = fixture.CrearContexto())
            await contexto.Articulo.Where(a => a.Id == s.General).ExecuteUpdateAsync(u => u.SetProperty(a => a.AlicuotaIva, (decimal?)null));

        await using var relectura = fixture.CrearContexto();
        var alicuotas = await new FacturaCompraRepositorio(relectura).ObtenerAlicuotasIvaAsync([s.Reducido, s.General]);

        Assert.Equal((10.5m, 21m), (alicuotas.GetValueOrDefault(s.Reducido), alicuotas.GetValueOrDefault(s.General)));
    }
}
