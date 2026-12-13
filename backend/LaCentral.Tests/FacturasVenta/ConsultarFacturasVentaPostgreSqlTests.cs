using LaCentral.Data.Models;
using LaCentral.Data.Repositorios;
using LaCentral.Tests.Infraestructura;
using LaCentral.UseCases.Comun;
using LaCentral.UseCases.FacturasVenta;
using LaCentral.UseCases.FacturasVenta.Dtos;
using Microsoft.EntityFrameworkCore;
using Xunit.Abstractions;

namespace LaCentral.Tests.FacturasVenta;

/// <summary>
/// HU-FVE-02 (022) contra PostgreSQL real: filtros, orden, paginación, total y detalle, con el caso de uso y
/// el repositorio de producción sobre filas escritas por otro contexto.
/// </summary>
[Trait("Proveedor", "PostgreSQL")]
[Trait("Base", "PostgreSQL")]
public class ConsultarFacturasVentaPostgreSqlTests
{
    private readonly ITestOutputHelper _salida;
    public ConsultarFacturasVentaPostgreSqlTests(ITestOutputHelper salida) => _salida = salida;

    private sealed record Escenario(
        PostgreSqlPruebas Fixture, int ClienteA, int ClienteB, int Art1, int Art2, int Art3,
        short Fragueiro, string NombreFragueiro, short SanVicente, string NombreSanVicente,
        int F1, int F2, int F3, int F4, DateTime FechaAnulacion);

    /// <summary>
    /// F1: A, 30/11, Fragueiro, 3 × 1500 + 0,5 × 0,01 + 0,5 × 0,01 (cada subtotal redondea a 0,01: total 4500,02).
    /// F2: A, 01/12, San Vicente, ANULADA. F3: B, 01/12, Fragueiro. F4: A, 15/12, Fragueiro.
    /// </summary>
    private static async Task<Escenario> SembrarAsync(PostgreSqlPruebas fixture)
    {
        var usuarioId = await fixture.CrearUsuarioAsync();
        await using var contexto = fixture.CrearContexto();
        var sucursales = await contexto.Sucursal.Where(s => !s.EsReclamos).OrderBy(s => s.Id).Take(2).ToArrayAsync();
        var a = new Cliente { Codigo = "CLI-CFV-A", RazonSocial = "Cliente A", Activo = true };
        var b = new Cliente { Codigo = "CLI-CFV-B", RazonSocial = "Cliente B", Activo = true };
        contexto.Cliente.AddRange(a, b);
        var arts = Enumerable.Range(1, 3)
            .Select(i => new Articulo { CodigoInterno = $"CFV-{i}", Nombre = $"Artículo CFV {i}", Activo = true }).ToArray();
        contexto.Articulo.AddRange(arts);
        await contexto.SaveChangesAsync();

        var anulada = new DateTime(2026, 12, 2, 13, 0, 0, DateTimeKind.Utc);
        FacturaVenta Venta(Cliente cliente, string numero, DateOnly fecha, Sucursal sucursal, bool estaAnulada,
            params (Articulo Articulo, decimal Cantidad, decimal Precio)[] lineas) => new()
        {
            ClienteId = cliente.Id, Numero = numero, Fecha = fecha, SucursalId = sucursal.Id, MedioCobro = "TRANSFERENCIA",
            OrdenCompra = "OC-" + numero, Movil = null, ConComprobanteFiscal = !estaAnulada,
            Estado = estaAnulada ? "ANULADA" : "ACTIVA", UsuarioId = usuarioId, FechaRegistro = DateTime.UtcNow,
            MotivoAnulacion = estaAnulada ? "No retiró" : null, FechaAnulacion = estaAnulada ? anulada : null,
            UsuarioAnulacionId = estaAnulada ? usuarioId : null,
            FacturaVentaDetalle = lineas.Select(l => new FacturaVentaDetalle
            {
                ArticuloId = l.Articulo.Id, Cantidad = l.Cantidad, PrecioUnitario = l.Precio
            }).ToList()
        };
        // Se guardan de a una: el Id crece en el orden de alta.
        var f1 = Venta(a, "0003-00000001", new DateOnly(2026, 11, 30), sucursales[0], false,
            (arts[2], 0.5m, 0.01m), (arts[0], 3m, 1500m), (arts[1], 0.5m, 0.01m));
        var f2 = Venta(a, "0003-00000002", new DateOnly(2026, 12, 1), sucursales[1], true, (arts[0], 1m, 100m));
        var f3 = Venta(b, "0003-00000003", new DateOnly(2026, 12, 1), sucursales[0], false, (arts[0], 2m, 50m));
        var f4 = Venta(a, "0003-00000004", new DateOnly(2026, 12, 15), sucursales[0], false, (arts[0], 1m, 10m));
        foreach (var f in new[] { f1, f2, f3, f4 })
        {
            contexto.FacturaVenta.Add(f);
            await contexto.SaveChangesAsync();
        }

        return new(fixture, a.Id, b.Id, arts[0].Id, arts[1].Id, arts[2].Id,
            sucursales[0].Id, sucursales[0].Nombre, sucursales[1].Id, sucursales[1].Nombre,
            f1.Id, f2.Id, f3.Id, f4.Id, anulada);
    }

    private static async Task<PaginaDto<FacturaVentaResumen>> BuscarAsync(
        Escenario e, FiltroFacturasVenta filtro, int pagina = 1, int tamano = 20)
    {
        await using var contexto = e.Fixture.CrearContexto();
        var resultado = await new ConsultarFacturasVentaUseCase(new FacturaVentaRepositorio(contexto)).BuscarAsync(filtro, pagina, tamano);
        Assert.True(resultado.IsSuccess, resultado.Error);
        return resultado.Value;
    }

    // ---- CA-001: por número, exactamente una ----

    [PostgreSqlFact]
    public async Task CA001_PorNumero_ExactamenteUnaConTodosSusDatos()
    {
        await using var fixture = await PostgreSqlPruebas.CrearAsync(_salida);
        var e = await SembrarAsync(fixture);

        var pagina = await BuscarAsync(e, new FiltroFacturasVenta(Numero: " 0003-00000003 "));

        Assert.Equal(1, pagina.Total);
        Assert.Equal(new FacturaVentaResumen(e.F3, e.ClienteB, "Cliente B", "0003-00000003", new DateOnly(2026, 12, 1),
            e.Fragueiro, e.NombreFragueiro, "TRANSFERENCIA", 100m, false), Assert.Single(pagina.Items));
    }

    // ---- CA-002: por cliente, la lista completa ----

    [PostgreSqlFact]
    public async Task CA002_PorCliente_TodasLasSuyas_DeLaMasRecienteALaMasVieja()
    {
        await using var fixture = await PostgreSqlPruebas.CrearAsync(_salida);
        var e = await SembrarAsync(fixture);

        var pagina = await BuscarAsync(e, new FiltroFacturasVenta(ClienteId: e.ClienteA));

        Assert.Equal(3, pagina.Total);
        Assert.Equal(new[] { e.F4, e.F2, e.F1 }, pagina.Items.Select(f => f.Id));
        Assert.All(pagina.Items, f => Assert.Equal((e.ClienteA, "Cliente A"), (f.ClienteId, f.Cliente)));
    }

    // ---- CA-003: rango de fechas, inclusive ----

    [PostgreSqlFact]
    public async Task CA003_RangoDeUnDia_SoloEseDia_YEnElMismoDiaElIdMayorPrimero()
    {
        await using var fixture = await PostgreSqlPruebas.CrearAsync(_salida);
        var e = await SembrarAsync(fixture);
        var dia = new DateOnly(2026, 12, 1);

        var pagina = await BuscarAsync(e, new FiltroFacturasVenta(Desde: dia, Hasta: dia));

        Assert.Equal(new[] { e.F3, e.F2 }, pagina.Items.Select(f => f.Id));
    }

    [PostgreSqlFact]
    public async Task CA003_LosBordesDelRangoEntran()
    {
        await using var fixture = await PostgreSqlPruebas.CrearAsync(_salida);
        var e = await SembrarAsync(fixture);

        var pagina = await BuscarAsync(e, new FiltroFacturasVenta(Desde: new DateOnly(2026, 11, 30), Hasta: new DateOnly(2026, 12, 15)));

        Assert.Equal(new[] { e.F4, e.F3, e.F2, e.F1 }, pagina.Items.Select(f => f.Id));
    }

    [PostgreSqlFact]
    public async Task CA003_SoloDesde_YSoloHasta()
    {
        await using var fixture = await PostgreSqlPruebas.CrearAsync(_salida);
        var e = await SembrarAsync(fixture);

        var desde = await BuscarAsync(e, new FiltroFacturasVenta(Desde: new DateOnly(2026, 12, 2)));
        var hasta = await BuscarAsync(e, new FiltroFacturasVenta(Hasta: new DateOnly(2026, 11, 30)));

        Assert.Equal(new[] { e.F4 }, desde.Items.Select(f => f.Id));
        Assert.Equal(new[] { e.F1 }, hasta.Items.Select(f => f.Id));
    }

    [PostgreSqlFact]
    public async Task ClienteYRango_SeCombinan()
    {
        await using var fixture = await PostgreSqlPruebas.CrearAsync(_salida);
        var e = await SembrarAsync(fixture);

        var pagina = await BuscarAsync(e, new FiltroFacturasVenta(e.ClienteA, null, new DateOnly(2026, 12, 1), new DateOnly(2026, 12, 31)));

        Assert.Equal(new[] { e.F4, e.F2 }, pagina.Items.Select(f => f.Id));
    }

    // ---- CA-004: sin resultados ----

    [PostgreSqlFact]
    public async Task CA004_SinCoincidencias_PaginaVaciaConTotalCero()
    {
        await using var fixture = await PostgreSqlPruebas.CrearAsync(_salida);
        var e = await SembrarAsync(fixture);

        var pagina = await BuscarAsync(e, new FiltroFacturasVenta(e.ClienteB, "0003-00000001"));

        Assert.Equal(0, pagina.Total);
        Assert.Empty(pagina.Items);
    }

    // ---- CA-005: las anuladas vienen marcadas ----

    [PostgreSqlFact]
    public async Task CA005_LasAnuladasVienenMarcadas_YLasActivasNo()
    {
        await using var fixture = await PostgreSqlPruebas.CrearAsync(_salida);
        var e = await SembrarAsync(fixture);

        var pagina = await BuscarAsync(e, new FiltroFacturasVenta());

        Assert.Equal(new[] { (e.F4, false), (e.F3, false), (e.F2, true), (e.F1, false) },
            pagina.Items.Select(f => (f.Id, f.Anulada)));
        var f2 = pagina.Items.Single(f => f.Id == e.F2);
        Assert.Equal((e.SanVicente, e.NombreSanVicente, 100m), (f2.SucursalId, f2.Sucursal, f2.Total));
    }

    // ---- Total y paginación ----

    [PostgreSqlFact]
    public async Task Total_EsLaSumaDeLosSubtotalesRedondeados_ComoEnElRegistro()
    {
        await using var fixture = await PostgreSqlPruebas.CrearAsync(_salida);
        var e = await SembrarAsync(fixture);

        var pagina = await BuscarAsync(e, new FiltroFacturasVenta(Numero: "0003-00000001"));

        // 4500 + 0,005 → 0,01 + 0,005 → 0,01. Redondear la suma daría 4500,01.
        Assert.Equal(4500.02m, Assert.Single(pagina.Items).Total);
    }

    [PostgreSqlFact]
    public async Task Paginacion_SegundaPaginaDeDos_YElTotalEsElDeTodas()
    {
        await using var fixture = await PostgreSqlPruebas.CrearAsync(_salida);
        var e = await SembrarAsync(fixture);

        var pagina = await BuscarAsync(e, new FiltroFacturasVenta(), pagina: 2, tamano: 2);

        Assert.Equal((4, 2, 2), (pagina.Total, pagina.Pagina, pagina.TamanoPagina));
        Assert.Equal(new[] { e.F2, e.F1 }, pagina.Items.Select(f => f.Id));
    }

    // ---- Una factura ----

    [PostgreSqlFact]
    public async Task Detalle_DeUnaAnulada_ConMotivoFechaYLineas()
    {
        await using var fixture = await PostgreSqlPruebas.CrearAsync(_salida);
        var e = await SembrarAsync(fixture);

        await using var contexto = fixture.CrearContexto();
        var resultado = await new ConsultarFacturasVentaUseCase(new FacturaVentaRepositorio(contexto)).ObtenerAsync(e.F2);

        Assert.True(resultado.IsSuccess, resultado.Error);
        var d = resultado.Value;
        Assert.Equal((e.F2, e.ClienteA, "Cliente A", "0003-00000002", new DateOnly(2026, 12, 1), e.SanVicente, e.NombreSanVicente),
            (d.Id, d.ClienteId, d.Cliente, d.Numero, d.Fecha, d.SucursalId, d.Sucursal));
        Assert.Equal(("TRANSFERENCIA", "OC-0003-00000002", (string?)null, false, 100m),
            (d.MedioCobro, d.OrdenCompra, d.Movil, d.ConComprobanteFiscal, d.Total));
        Assert.Equal((true, "No retiró", (DateTime?)e.FechaAnulacion), (d.Anulada, d.MotivoAnulacion, d.FechaAnulacion));
        Assert.Equal(new LineaFacturaVentaDto(e.Art1, "CFV-1", "Artículo CFV 1", 1m, 100m, 100m), Assert.Single(d.Lineas));
    }

    [PostgreSqlFact]
    public async Task Detalle_DeUnaActiva_LineasEnOrdenDeArticuloConSubtotalRedondeado()
    {
        await using var fixture = await PostgreSqlPruebas.CrearAsync(_salida);
        var e = await SembrarAsync(fixture);

        await using var contexto = fixture.CrearContexto();
        var d = (await new ConsultarFacturasVentaUseCase(new FacturaVentaRepositorio(contexto)).ObtenerAsync(e.F1)).Value;

        Assert.Equal((false, (string?)null, (DateTime?)null, true, 4500.02m),
            (d.Anulada, d.MotivoAnulacion, d.FechaAnulacion, d.ConComprobanteFiscal, d.Total));
        Assert.Equal(new[]
        {
            new LineaFacturaVentaDto(e.Art1, "CFV-1", "Artículo CFV 1", 3m, 1500m, 4500m),
            new LineaFacturaVentaDto(e.Art2, "CFV-2", "Artículo CFV 2", 0.5m, 0.01m, 0.01m),
            new LineaFacturaVentaDto(e.Art3, "CFV-3", "Artículo CFV 3", 0.5m, 0.01m, 0.01m)
        }, d.Lineas);
    }

    [PostgreSqlFact]
    public async Task Detalle_Inexistente_NoEncontrado()
    {
        await using var fixture = await PostgreSqlPruebas.CrearAsync(_salida);
        var e = await SembrarAsync(fixture);

        await using var contexto = fixture.CrearContexto();
        var resultado = await new ConsultarFacturasVentaUseCase(new FacturaVentaRepositorio(contexto)).ObtenerAsync(e.F4 + 1000);

        Assert.Equal(TipoError.NoEncontrado, resultado.Tipo);
    }
}
