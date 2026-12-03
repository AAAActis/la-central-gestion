using System.Net;
using System.Net.Http.Headers;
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

/// <summary>
/// HU-FCO-03 (027) v1.1, D-S7-26 · PUT /api/facturas-compra/{id}/destino de punta a punta: JWT
/// real, controlador, caso de uso, repositorio y PostgreSQL en un esquema aislado. La factura se
/// registra por la API, como en producción; cada resultado se relee con un contexto nuevo.
/// </summary>
[Trait("Proveedor", "PostgreSQL")]
[Trait("Base", "PostgreSQL")]
public class CorregirDestinoFacturaCompraApiPostgreSqlTests : IClassFixture<WebApplicationFactory<Program>>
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

    public CorregirDestinoFacturaCompraApiPostgreSqlTests(WebApplicationFactory<Program> factory, ITestOutputHelper salida)
        => (_factory, _salida) = (factory, salida);

    private HttpClient Cliente(PostgreSqlPruebas fixture, string rol, int usuarioId)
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
            .GenerarToken(usuarioId, "test.destino", rol, 1);
        cliente.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);
        return cliente;
    }

    private sealed record Escenario(PostgreSqlPruebas Fixture, HttpClient Admin, int Usuario, int Proveedor, int X, int Y, short A, short B, int Factura);

    /// <summary>
    /// Una factura registrada por la API con X (4) e Y (2) a la sucursal A, salvo que se pidan
    /// otras líneas. Antes de la compra, X tiene 1 en A.
    /// </summary>
    private async Task<Escenario> SembrarAsync(Func<int, int, short, short, object[]>? lineas = null)
    {
        var fixture = await PostgreSqlPruebas.CrearAsync(_salida);
        var usuario = await fixture.CrearUsuarioAsync("test.destino");
        int proveedor, x, y; short a, b;
        await using (var contexto = fixture.CrearContexto())
        {
            var sucursales = await contexto.Sucursal.Where(s => !s.EsReclamos).OrderBy(s => s.Id).Select(s => s.Id).Take(2).ToListAsync();
            (a, b) = (sucursales[0], sucursales[1]);
            var p = new Proveedor { Codigo = "PRV-027", RazonSocial = "Proveedor 027", Activo = true };
            var artX = new Articulo { CodigoInterno = "027-X", Nombre = "Artículo X", Activo = true, Stock = { new Stock { SucursalId = a, Cantidad = 1m } } };
            var artY = new Articulo { CodigoInterno = "027-Y", Nombre = "Artículo Y", Activo = true };
            contexto.AddRange(p, artX, artY);
            await contexto.SaveChangesAsync();
            (proveedor, x, y) = (p.Id, artX.Id, artY.Id);
        }
        var admin = Cliente(fixture, "ADMINISTRADOR", usuario);
        var registro = await admin.PostAsJsonAsync("/api/facturas-compra", new
        {
            proveedorId = proveedor, numero = "A-0027-00000001", tipoComprobante = "A",
            fechaEmision = "2026-11-01", fechaVencimiento = "2026-11-30",
            percepcionIva = 0m, percepcionIibb = 0m, percepcionMunicipal = 0m, percepcionGanancias = 0m,
            lineas = lineas?.Invoke(x, y, a, b) ?? new object[]
            {
                new { articuloId = x, sucursalId = a, cantidad = 4m, precioUnitario = 50m, descuentoPorcentaje = 0m },
                new { articuloId = y, sucursalId = a, cantidad = 2m, precioUnitario = 30m, descuentoPorcentaje = 0m },
            }
        });
        Assert.Equal(HttpStatusCode.Created, registro.StatusCode);
        var factura = (await registro.Content.ReadFromJsonAsync<Registrada>())!.Id;
        return new(fixture, admin, usuario, proveedor, x, y, a, b, factura);
    }

    private sealed record Registrada(int Id);

    private static async Task<List<(int Articulo, short Sucursal, decimal Cantidad)>> LineasAsync(Escenario e)
    {
        await using var c = e.Fixture.CrearContexto();
        return (await c.FacturaCompraDetalle.AsNoTracking().Where(d => d.FacturaCompraId == e.Factura)
                .OrderBy(d => d.ArticuloId).ThenBy(d => d.SucursalId).Select(d => new { d.ArticuloId, d.SucursalId, d.Cantidad }).ToListAsync())
            .Select(d => (d.ArticuloId, d.SucursalId, d.Cantidad)).ToList();
    }

    private static async Task<decimal?> StockAsync(Escenario e, int articulo, short sucursal)
    {
        await using var c = e.Fixture.CrearContexto();
        return await c.Stock.AsNoTracking().Where(s => s.ArticuloId == articulo && s.SucursalId == sucursal)
            .Select(s => (decimal?)s.Cantidad).SingleOrDefaultAsync();
    }

    private static Task<HttpResponseMessage> CorregirAsync(HttpClient cliente, Escenario e, object cuerpo) =>
        cliente.PutAsJsonAsync($"/api/facturas-compra/{e.Factura}/destino", cuerpo);

    private async Task AfirmarSinCambiosAsync(Escenario e)
    {
        Assert.Equal([(e.X, e.A, 4m), (e.Y, e.A, 2m)], await LineasAsync(e));
        Assert.Equal(5m, await StockAsync(e, e.X, e.A));
        Assert.Equal(2m, await StockAsync(e, e.Y, e.A));
        Assert.Null(await StockAsync(e, e.X, e.B));
    }

    [PostgreSqlFact]
    public async Task CA001_TodaLaFactura_204_LasLineasPasanALaSucursalNueva_YElStockSeMueve()
    {
        var e = await SembrarAsync();
        await using var _ = e.Fixture;

        var respuesta = await CorregirAsync(e.Admin, e, new { sucursalId = e.B });

        Assert.Equal(HttpStatusCode.NoContent, respuesta.StatusCode);
        Assert.Equal([(e.X, e.B, 4m), (e.Y, e.B, 2m)], await LineasAsync(e));
        Assert.Equal(1m, await StockAsync(e, e.X, e.A));
        Assert.Equal(4m, await StockAsync(e, e.X, e.B));
        Assert.Equal(0m, await StockAsync(e, e.Y, e.A));
        Assert.Equal(2m, await StockAsync(e, e.Y, e.B));
    }

    [PostgreSqlFact]
    public async Task CA005_UnaLinea_204_SoloEsaCambia_YSoloSuStockSeMueve()
    {
        var e = await SembrarAsync();
        await using var _ = e.Fixture;

        var respuesta = await CorregirAsync(e.Admin, e, new { lineas = new[] { new { articuloId = e.Y, sucursalId = e.A, nuevaSucursalId = e.B } } });

        Assert.Equal(HttpStatusCode.NoContent, respuesta.StatusCode);
        Assert.Equal([(e.X, e.A, 4m), (e.Y, e.B, 2m)], await LineasAsync(e));
        Assert.Equal(5m, await StockAsync(e, e.X, e.A));
        Assert.Equal(0m, await StockAsync(e, e.Y, e.A));
        Assert.Equal(2m, await StockAsync(e, e.Y, e.B));
    }

    [PostgreSqlFact]
    public async Task CA006_SiEnLaSucursalDeAntesYaSeVendio_ElStockQuedaEnNegativo()
    {
        var e = await SembrarAsync();
        await using var _ = e.Fixture;
        await using (var c = e.Fixture.CrearContexto())
            await c.Stock.Where(s => s.ArticuloId == e.X && s.SucursalId == e.A).ExecuteUpdateAsync(s => s.SetProperty(x => x.Cantidad, 0m));

        var respuesta = await CorregirAsync(e.Admin, e, new { sucursalId = e.B });

        Assert.Equal(HttpStatusCode.NoContent, respuesta.StatusCode);
        Assert.Equal(-4m, await StockAsync(e, e.X, e.A));
        Assert.Equal(4m, await StockAsync(e, e.X, e.B));
    }

    // D-S6-22: la corrección bloquea la factura antes de leer sus líneas. Dos correcciones a la vez se
    // hacen una después de la otra: la segunda ya ve las líneas movidas y no hay nada que mover.
    [PostgreSqlFact]
    public async Task DosCorreccionesALaVez_ElStockSeMueveUnaSolaVez()
    {
        var e = await SembrarAsync();
        await using var _ = e.Fixture;
        using var otro = Cliente(e.Fixture, "ADMINISTRADOR", e.Usuario);

        var respuestas = await Task.WhenAll(
            CorregirAsync(e.Admin, e, new { sucursalId = e.B }),
            CorregirAsync(otro, e, new { sucursalId = e.B }));

        Assert.All(respuestas, r => Assert.Equal(HttpStatusCode.NoContent, r.StatusCode));
        Assert.Equal([(e.X, e.B, 4m), (e.Y, e.B, 2m)], await LineasAsync(e));
        Assert.Equal(1m, await StockAsync(e, e.X, e.A));
        Assert.Equal(4m, await StockAsync(e, e.X, e.B));
        Assert.Equal(0m, await StockAsync(e, e.Y, e.A));
        Assert.Equal(2m, await StockAsync(e, e.Y, e.B));
    }

    // El stock tiene tope (NUMERIC(12,3)): si en la sucursal nueva no entra, no se mueve nada.
    [PostgreSqlFact]
    public async Task SiEnLaSucursalNuevaElStockPasaDelMaximo_400_YNoCambiaNada()
    {
        var e = await SembrarAsync();
        await using var _ = e.Fixture;
        await using (var c = e.Fixture.CrearContexto())
        {
            c.Stock.Add(new Stock { ArticuloId = e.X, SucursalId = e.B, Cantidad = 999_999_999m });
            await c.SaveChangesAsync();
        }

        var respuesta = await CorregirAsync(e.Admin, e, new { sucursalId = e.B });

        Assert.Equal(HttpStatusCode.BadRequest, respuesta.StatusCode);
        Assert.Equal([(e.X, e.A, 4m), (e.Y, e.A, 2m)], await LineasAsync(e));
        Assert.Equal(5m, await StockAsync(e, e.X, e.A));
        Assert.Equal(999_999_999m, await StockAsync(e, e.X, e.B));
        Assert.Null(await StockAsync(e, e.Y, e.B));
    }

    // CA-006 deja quedar en negativo, pero con tope: si en la sucursal de antes no entra la resta, no se mueve nada.
    [PostgreSqlFact]
    public async Task SiEnLaSucursalDeAntesLaRestaPasaDelMinimo_400_YNoCambiaNada()
    {
        var e = await SembrarAsync();
        await using var _ = e.Fixture;
        await using (var c = e.Fixture.CrearContexto())
            await c.Stock.Where(s => s.ArticuloId == e.X && s.SucursalId == e.A).ExecuteUpdateAsync(s => s.SetProperty(x => x.Cantidad, -999_999_999m));

        var respuesta = await CorregirAsync(e.Admin, e, new { sucursalId = e.B });

        Assert.Equal(HttpStatusCode.BadRequest, respuesta.StatusCode);
        Assert.Equal([(e.X, e.A, 4m), (e.Y, e.A, 2m)], await LineasAsync(e));
        Assert.Equal(-999_999_999m, await StockAsync(e, e.X, e.A));
        Assert.Null(await StockAsync(e, e.X, e.B));
    }

    // Cada línea entra en NUMERIC(12,3), pero juntas no: es un 400 y no se mueve nada, no un 22003.
    [PostgreSqlFact]
    public async Task CA001_SiAlJuntarLasLineasLaCantidadNoEntra_400_YNoCambiaNada()
    {
        var e = await SembrarAsync((x, _, a, b) => new object[]
        {
            new { articuloId = x, sucursalId = a, cantidad = 600_000_000m, precioUnitario = 50m, descuentoPorcentaje = 0m },
            new { articuloId = x, sucursalId = b, cantidad = 600_000_000m, precioUnitario = 50m, descuentoPorcentaje = 0m },
        });
        await using var _ = e.Fixture;

        var respuesta = await CorregirAsync(e.Admin, e, new { sucursalId = e.B });

        Assert.Equal(HttpStatusCode.BadRequest, respuesta.StatusCode);
        Assert.Equal([(e.X, e.A, 600_000_000m), (e.X, e.B, 600_000_000m)], await LineasAsync(e));
        Assert.Equal(600_000_001m, await StockAsync(e, e.X, e.A));
        Assert.Equal(600_000_000m, await StockAsync(e, e.X, e.B));
    }

    [PostgreSqlFact]
    public async Task CA001_ConElMismoArticuloEnLasDosSucursales_YElMismoPrecio_LasLineasSeJuntan()
    {
        var e = await SembrarAsync((x, _, a, b) =>
        [
            new { articuloId = x, sucursalId = a, cantidad = 4m, precioUnitario = 50m, descuentoPorcentaje = 0m },
            new { articuloId = x, sucursalId = b, cantidad = 3m, precioUnitario = 50m, descuentoPorcentaje = 0m },
        ]);
        await using var _ = e.Fixture;

        var respuesta = await CorregirAsync(e.Admin, e, new { sucursalId = e.B });

        Assert.Equal(HttpStatusCode.NoContent, respuesta.StatusCode);
        Assert.Equal([(e.X, e.B, 7m)], await LineasAsync(e));
        Assert.Equal(1m, await StockAsync(e, e.X, e.A));
        Assert.Equal(7m, await StockAsync(e, e.X, e.B));
    }

    [PostgreSqlFact]
    public async Task CA007_UnOperador_403_YNoCambiaNada()
    {
        var e = await SembrarAsync();
        await using var _ = e.Fixture;

        var respuesta = await CorregirAsync(Cliente(e.Fixture, "OPERADOR", e.Usuario), e, new { sucursalId = e.B });

        Assert.Equal(HttpStatusCode.Forbidden, respuesta.StatusCode);
        await AfirmarSinCambiosAsync(e);
    }

    // 054b: cada línea guarda el código del proveedor; al juntar se borra la de origen y su código se perdería.
    [PostgreSqlFact]
    public async Task CA001_ConElMismoArticuloEnLaSucursalNuevaConOtroCodigoDeProveedor_409_YNoCambiaNada()
    {
        var e = await SembrarAsync((x, _, a, b) =>
        [
            new { articuloId = x, sucursalId = a, cantidad = 4m, precioUnitario = 50m, descuentoPorcentaje = 0m, codigoProveedor = "C-1" },
            new { articuloId = x, sucursalId = b, cantidad = 2m, precioUnitario = 50m, descuentoPorcentaje = 0m, codigoProveedor = "C-2" },
        ]);
        await using var _ = e.Fixture;

        var respuesta = await CorregirAsync(e.Admin, e, new { sucursalId = e.B });

        Assert.Equal(HttpStatusCode.Conflict, respuesta.StatusCode);
        await using var c = e.Fixture.CrearContexto();
        var lineas = await c.FacturaCompraDetalle.AsNoTracking().Where(d => d.FacturaCompraId == e.Factura)
            .OrderBy(d => d.SucursalId).Select(d => new { d.SucursalId, d.Cantidad, d.CodigoProveedor }).ToListAsync();
        Assert.Equal([(e.A, 4m, "C-1"), (e.B, 2m, "C-2")], lineas.Select(l => (l.SucursalId, l.Cantidad, l.CodigoProveedor)));
    }

    // 058: cada línea guarda su alícuota; juntar dos distintas cambiaría el IVA de la factura.
    [PostgreSqlFact]
    public async Task CA001_ConElMismoArticuloEnLaSucursalNuevaConOtraAlicuota_409_YNoCambiaNada()
    {
        var e = await SembrarAsync((x, _, a, b) =>
        [
            new { articuloId = x, sucursalId = a, cantidad = 4m, precioUnitario = 50m, descuentoPorcentaje = 0m, alicuotaIva = 10.5m },
            new { articuloId = x, sucursalId = b, cantidad = 2m, precioUnitario = 50m, descuentoPorcentaje = 0m, alicuotaIva = 21m },
        ]);
        await using var _ = e.Fixture;

        var respuesta = await CorregirAsync(e.Admin, e, new { sucursalId = e.B });

        Assert.Equal(HttpStatusCode.Conflict, respuesta.StatusCode);
        await using var c = e.Fixture.CrearContexto();
        var lineas = await c.FacturaCompraDetalle.AsNoTracking().Where(d => d.FacturaCompraId == e.Factura)
            .OrderBy(d => d.SucursalId).Select(d => new { d.SucursalId, d.Cantidad, d.AlicuotaIva }).ToListAsync();
        Assert.Equal([(e.A, 4m, (decimal?)10.5m), (e.B, 2m, 21m)], lineas.Select(l => (l.SucursalId, l.Cantidad, l.AlicuotaIva)));
    }

    [PostgreSqlFact]
    public async Task CA004_UnaFacturaAnulada_409_YNoCambiaNada()
    {
        var e = await SembrarAsync();
        await using var _ = e.Fixture;
        await using (var c = e.Fixture.CrearContexto())
            await c.FacturaCompra.Where(f => f.Id == e.Factura).ExecuteUpdateAsync(s => s
                .SetProperty(f => f.Estado, "ANULADA").SetProperty(f => f.MotivoAnulacion, "Cargada dos veces")
                .SetProperty(f => f.FechaAnulacion, DateTime.UtcNow).SetProperty(f => f.UsuarioAnulacionId, e.Usuario));

        var respuesta = await CorregirAsync(e.Admin, e, new { sucursalId = e.B });

        Assert.Equal(HttpStatusCode.Conflict, respuesta.StatusCode);
        await AfirmarSinCambiosAsync(e);
    }

    [PostgreSqlFact]
    public async Task CA003_ElCuerpoConOtroProveedor_400_YLaFacturaConservaElSuyo()
    {
        var e = await SembrarAsync();
        await using var _ = e.Fixture;

        var respuesta = await CorregirAsync(e.Admin, e, new { sucursalId = e.B, proveedorId = e.Proveedor + 1 });

        Assert.Equal(HttpStatusCode.BadRequest, respuesta.StatusCode);
        await using var c = e.Fixture.CrearContexto();
        Assert.Equal(e.Proveedor, await c.FacturaCompra.AsNoTracking().Where(f => f.Id == e.Factura).Select(f => f.ProveedorId).SingleAsync());
        await AfirmarSinCambiosAsync(e);
    }

    [PostgreSqlFact]
    public async Task CA002_UnaLineaQueTraeOtraCantidad_400_YElDetalleNoCambia()
    {
        var e = await SembrarAsync();
        await using var _ = e.Fixture;

        var respuesta = await CorregirAsync(e.Admin, e,
            new { lineas = new[] { new { articuloId = e.X, sucursalId = e.A, nuevaSucursalId = e.B, cantidad = 10m } } });

        Assert.Equal(HttpStatusCode.BadRequest, respuesta.StatusCode);
        await AfirmarSinCambiosAsync(e);
    }

    [PostgreSqlFact]
    public async Task UnaFacturaQueNoExiste_404()
    {
        var e = await SembrarAsync();
        await using var _ = e.Fixture;

        var respuesta = await e.Admin.PutAsJsonAsync("/api/facturas-compra/999999/destino", new { sucursalId = e.B });

        Assert.Equal(HttpStatusCode.NotFound, respuesta.StatusCode);
    }

    private sealed record DestinoLeido(int Id, string Numero, List<LineaLeida> Lineas, List<SucursalLeida> Sucursales);
    private sealed record LineaLeida(int ArticuloId, string CodigoInterno, string Nombre, short SucursalId, decimal Cantidad);
    private sealed record SucursalLeida(short Id, string Nombre);

    [PostgreSqlFact]
    public async Task GetDestino_DevuelveLasLineasConSuSucursal_YLasSucursalesDestinoSinReclamos()
    {
        var e = await SembrarAsync();
        await using var _ = e.Fixture;

        var leido = await e.Admin.GetFromJsonAsync<DestinoLeido>($"/api/facturas-compra/{e.Factura}/destino");

        Assert.Equal("A-0027-00000001", leido!.Numero);
        Assert.Equal([(e.X, "027-X", e.A, 4m), (e.Y, "027-Y", e.A, 2m)],
            leido.Lineas.Select(l => (l.ArticuloId, l.CodigoInterno, l.SucursalId, l.Cantidad)).ToList());
        await using var c = e.Fixture.CrearContexto();
        var reclamos = await c.Sucursal.Where(s => s.EsReclamos).Select(s => s.Id).SingleAsync();
        Assert.Contains(leido.Sucursales, s => s.Id == e.B);
        Assert.DoesNotContain(leido.Sucursales, s => s.Id == reclamos);
    }

    [PostgreSqlFact]
    public async Task GetDestino_UnOperador_403()
    {
        var e = await SembrarAsync();
        await using var _ = e.Fixture;

        var respuesta = await Cliente(e.Fixture, "OPERADOR", e.Usuario).GetAsync($"/api/facturas-compra/{e.Factura}/destino");

        Assert.Equal(HttpStatusCode.Forbidden, respuesta.StatusCode);
    }
}
