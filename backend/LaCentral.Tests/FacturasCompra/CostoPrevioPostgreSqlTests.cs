using LaCentral.Api.Seguridad;
using LaCentral.Data;
using LaCentral.Data.Models;
using LaCentral.Data.Repositorios;
using LaCentral.Tests.Infraestructura;
using LaCentral.UseCases.Articulos;
using LaCentral.UseCases.FacturasCompra;
using LaCentral.UseCases.FacturasCompra.Dtos;
using LaCentral.UseCases.Puertos;
using Microsoft.EntityFrameworkCore;
using Moq;
using Xunit.Abstractions;

namespace LaCentral.Tests.FacturasCompra;

/// <summary>
/// 028 CA-002 (v1.2) y 016 CA-004 (v1.1) · D-S7-03 contra PostgreSQL real: el registro guarda el costo
/// previo en la línea y la anulación lo devuelve, con el caso de uso y los repositorios de producción.
/// La regla en sí está en CostoAlAnularTests.
/// </summary>
[Trait("Proveedor", "PostgreSQL")]
[Trait("Base", "PostgreSQL")]
public class CostoPrevioPostgreSqlTests
{
    private readonly ITestOutputHelper _salida;
    public CostoPrevioPostgreSqlTests(ITestOutputHelper salida) => _salida = salida;

    /// <summary>X con costo 50 y sin historial; F1 (P1) compra 2 de X a 100.</summary>
    private sealed record Escenario(PostgreSqlPruebas Fixture, int Operador, int Jefa, int P1, int X, short S1, int F1);

    private static async Task<Escenario> SembrarAsync(PostgreSqlPruebas fixture)
    {
        var operador = await fixture.CrearUsuarioAsync("operador.d-s7-03");
        int jefaId, p1, x; short s1;
        await using (var contexto = fixture.CrearContexto())
        {
            s1 = await contexto.Sucursal.OrderBy(s => s.Id).Select(s => s.Id).FirstAsync();
            var jefa = new Usuario
            {
                NombreUsuario = "jefa.d-s7-03", HashContrasena = new ServicioHash().HashearClave("clave"),
                RolId = await contexto.Rol.Where(r => r.Nombre == "ADMINISTRADOR").Select(r => r.Id).SingleAsync(),
                SucursalId = s1, Activo = true
            };
            var proveedor = new Proveedor { Codigo = "PRV-CP", RazonSocial = "Proveedor costo previo", Activo = true };
            var articulo = new Articulo { CodigoInterno = "CP-X", Nombre = "Artículo costo previo", Activo = true, PrecioCosto = 50m };
            contexto.AddRange(jefa, proveedor, articulo);
            await contexto.SaveChangesAsync();
            (jefaId, p1, x) = (jefa.Id, proveedor.Id, articulo.Id);
        }
        var e = new Escenario(fixture, operador, jefaId, p1, x, s1, 0);
        await using var c = fixture.CrearContexto();
        var registro = await new RegistrarFacturaCompraUseCase(new FacturaCompraRepositorio(c), new ProveedorRepositorio(c),
                new ArticuloRepositorio(c), new UnidadDeTrabajo(c), Sesion(e).Object, new CalcularPreciosArticuloUseCase(new ArticuloRepositorio(c)))
            .EjecutarAsync(new RegistrarFacturaCompraRequest(p1, "A-0001-00000077", new DateOnly(2026, 10, 1), null, 0m, 0m, 0m, 0m,
                [new LineaFacturaCompraRequest(x, s1, 2m, 100m, 0m)], TipoComprobante: "A"));
        Assert.True(registro.IsSuccess, registro.Error);
        return e with { F1 = registro.Value.Id };
    }

    private static Mock<IContextoUsuario> Sesion(Escenario e)
    {
        var sesion = new Mock<IContextoUsuario>();
        sesion.SetupGet(s => s.UsuarioId).Returns(e.Operador);
        sesion.SetupGet(s => s.SucursalId).Returns(e.S1);
        return sesion;
    }

    private static async Task AnularAsync(Escenario e, int? factura = null)
    {
        await using var c = e.Fixture.CrearContexto();
        // D-S7-04 (#195): anula un ADMINISTRADOR solo; la sesión es la de la jefa.
        var sesion = new Mock<IContextoUsuario>();
        sesion.SetupGet(s => s.UsuarioId).Returns(e.Jefa);
        sesion.SetupGet(s => s.EsAdministrador).Returns(true);
        var resultado = await new AnularFacturaCompraUseCase(new FacturaCompraRepositorio(c), new UnidadDeTrabajo(c), sesion.Object,
                new CalcularPreciosArticuloUseCase(new ArticuloRepositorio(c)), new NotaCreditoCompraRepositorio(c))
            .EjecutarAsync(factura ?? e.F1, new AnularFacturaCompraRequest("Cargada dos veces"));
        Assert.True(resultado.IsSuccess, resultado.Error);
    }

    private static async Task<decimal?> CostoAsync(Escenario e)
    {
        await using var c = e.Fixture.CrearContexto();
        return await c.Articulo.AsNoTracking().Where(a => a.Id == e.X).Select(a => a.PrecioCosto).SingleAsync();
    }

    [PostgreSqlFact]
    public async Task Registrar_GuardaEnLaLineaElCostoQueTeniaElArticuloJustoAntes()
    {
        await using var fixture = await PostgreSqlPruebas.CrearAsync(_salida);
        var e = await SembrarAsync(fixture);

        await using var c = fixture.CrearContexto();
        var linea = await c.Database.SqlQuery<LineaCostoPrevio>(
                $"SELECT costo_previo AS \"CostoPrevio\", costo_previo_guardado AS \"Guardado\" FROM factura_compra_detalle WHERE factura_compra_id = {e.F1}")
            .SingleAsync();
        Assert.Equal(new LineaCostoPrevio(50m, true), linea);
    }

    [PostgreSqlFact]
    public async Task CA002_Anular_SiNadieTocoElCosto_VuelveAlDeAntesDeLaFactura()
    {
        await using var fixture = await PostgreSqlPruebas.CrearAsync(_salida);
        var e = await SembrarAsync(fixture);
        Assert.Equal(100m, await CostoAsync(e));

        await AnularAsync(e);

        Assert.Equal(50m, await CostoAsync(e));
    }

    [PostgreSqlFact]
    public async Task CA002_Anular_SiDespuesSeCambioAMano_QuedaElDeAMano()
    {
        await using var fixture = await PostgreSqlPruebas.CrearAsync(_salida);
        var e = await SembrarAsync(fixture);
        await using (var c = fixture.CrearContexto())
            await c.Articulo.Where(a => a.Id == e.X).ExecuteUpdateAsync(s => s.SetProperty(a => a.PrecioCosto, 130m));

        await AnularAsync(e);

        Assert.Equal(130m, await CostoAsync(e));
    }

    [PostgreSqlFact]
    public async Task CA002_Anular_SiDespuesSeCambioAMano_ConservaElCostoYVuelveAlProveedorAnterior()
    {
        await using var fixture = await PostgreSqlPruebas.CrearAsync(_salida);
        var e = await SembrarAsync(fixture);
        int p2;
        await using (var c = fixture.CrearContexto())
        {
            var proveedor = new Proveedor { Codigo = "PRV-CP2", RazonSocial = "Segundo proveedor costo previo", Activo = true };
            c.Add(proveedor);
            await c.SaveChangesAsync();
            p2 = proveedor.Id;
        }
        int f2;
        await using (var c = fixture.CrearContexto())
        {
            var registro = await new RegistrarFacturaCompraUseCase(new FacturaCompraRepositorio(c), new ProveedorRepositorio(c),
                    new ArticuloRepositorio(c), new UnidadDeTrabajo(c), Sesion(e).Object, new CalcularPreciosArticuloUseCase(new ArticuloRepositorio(c)))
                .EjecutarAsync(new RegistrarFacturaCompraRequest(p2, "A-0001-00000078", new DateOnly(2026, 10, 2), null, 0m, 0m, 0m, 0m,
                    [new LineaFacturaCompraRequest(e.X, e.S1, 1m, 120m, 0m)], TipoComprobante: "A"));
            Assert.True(registro.IsSuccess, registro.Error);
            f2 = registro.Value.Id;
        }
        await using (var c = fixture.CrearContexto())
            await c.Articulo.Where(a => a.Id == e.X).ExecuteUpdateAsync(s => s.SetProperty(a => a.PrecioCosto, 130m));

        await AnularAsync(e, f2);

        await using var lectura = fixture.CrearContexto();
        var articulo = await lectura.Articulo.AsNoTracking().Where(a => a.Id == e.X)
            .Select(a => new { a.PrecioCosto, a.UltimoProveedorId }).SingleAsync();
        Assert.Equal(130m, articulo.PrecioCosto);
        Assert.Equal(e.P1, articulo.UltimoProveedorId);
    }

    /// <summary>
    /// Auditoría 04/12 F1 · 028 CA-002 v1.2: «si lo cambió otra compra, queda el actual». F2, posterior a F1,
    /// deja el mismo costo que F1; anular F1 no lo puede devolver al de antes de F1.
    /// </summary>
    [PostgreSqlFact]
    public async Task CA002_Anular_SiHayUnaCompraPosteriorValidaAlMismoCosto_QuedaElActualYElProveedorDeLaPosterior()
    {
        await using var fixture = await PostgreSqlPruebas.CrearAsync(_salida);
        var e = await SembrarAsync(fixture);
        int p2;
        await using (var c = fixture.CrearContexto())
        {
            var proveedor = new Proveedor { Codigo = "PRV-CP3", RazonSocial = "Compra posterior costo previo", Activo = true };
            c.Add(proveedor);
            await c.SaveChangesAsync();
            p2 = proveedor.Id;
        }
        await using (var c = fixture.CrearContexto())
        {
            var registro = await new RegistrarFacturaCompraUseCase(new FacturaCompraRepositorio(c), new ProveedorRepositorio(c),
                    new ArticuloRepositorio(c), new UnidadDeTrabajo(c), Sesion(e).Object, new CalcularPreciosArticuloUseCase(new ArticuloRepositorio(c)))
                .EjecutarAsync(new RegistrarFacturaCompraRequest(p2, "A-0001-00000079", new DateOnly(2026, 10, 2), null, 0m, 0m, 0m, 0m,
                    [new LineaFacturaCompraRequest(e.X, e.S1, 1m, 100m, 0m)], TipoComprobante: "A"));
            Assert.True(registro.IsSuccess, registro.Error);
        }

        await AnularAsync(e);

        await using var lectura = fixture.CrearContexto();
        var articulo = await lectura.Articulo.AsNoTracking().Where(a => a.Id == e.X)
            .Select(a => new { a.PrecioCosto, a.UltimoProveedorId }).SingleAsync();
        Assert.Equal(100m, articulo.PrecioCosto);
        Assert.Equal(p2, articulo.UltimoProveedorId);
    }

    private static async Task<int> CrearAsync<T>(PostgreSqlPruebas fixture, T entidad, Func<T, int> id) where T : class
    {
        await using var c = fixture.CrearContexto();
        c.Add(entidad);
        await c.SaveChangesAsync();
        return id(entidad);
    }

    private static async Task<int> RegistrarAsync(Escenario e, int proveedor, string numero, int articulo, decimal precio)
    {
        await using var c = e.Fixture.CrearContexto();
        var registro = await new RegistrarFacturaCompraUseCase(new FacturaCompraRepositorio(c), new ProveedorRepositorio(c),
                new ArticuloRepositorio(c), new UnidadDeTrabajo(c), Sesion(e).Object, new CalcularPreciosArticuloUseCase(new ArticuloRepositorio(c)))
            .EjecutarAsync(new RegistrarFacturaCompraRequest(proveedor, numero, new DateOnly(2026, 10, 2), null, 0m, 0m, 0m, 0m,
                [new LineaFacturaCompraRequest(articulo, e.S1, 1m, precio, 0m)], TipoComprobante: "A"));
        Assert.True(registro.IsSuccess, registro.Error);
        return registro.Value.Id;
    }

    // Verificador F1, ronda 1 (M5): una compra posterior que ya se anuló no cuenta como «la cambió otra compra».
    [PostgreSqlFact]
    public async Task CA002_Anular_SiLaCompraPosteriorYaSeAnulo_VuelveAlDeAntesDeLaFactura()
    {
        await using var fixture = await PostgreSqlPruebas.CrearAsync(_salida);
        var e = await SembrarAsync(fixture);
        var p2 = await CrearAsync(fixture, new Proveedor { Codigo = "PRV-CP4", RazonSocial = "Posterior anulada", Activo = true }, p => p.Id);
        var f2 = await RegistrarAsync(e, p2, "A-0001-00000080", e.X, 100m);

        await AnularAsync(e, f2);
        await AnularAsync(e);

        Assert.Equal(50m, await CostoAsync(e));
    }

    // Verificador F1, ronda 1 (M9): la compra posterior de OTRO artículo no cuenta.
    [PostgreSqlFact]
    public async Task CA002_Anular_SiLaCompraPosteriorEsDeOtroArticulo_VuelveAlDeAntesDeLaFactura()
    {
        await using var fixture = await PostgreSqlPruebas.CrearAsync(_salida);
        var e = await SembrarAsync(fixture);
        var y = await CrearAsync(fixture, new Articulo { CodigoInterno = "CP-Y", Nombre = "Otro artículo costo previo", Activo = true, PrecioCosto = 40m }, a => a.Id);
        await RegistrarAsync(e, e.P1, "A-0001-00000081", y, 100m);

        await AnularAsync(e);

        Assert.Equal(50m, await CostoAsync(e));
    }

    // Verificador F1, ronda 1 (M6, M11): con la misma fecha (sembrar_demo.cs reescribe fecha_registro y la del
    // historial a las 10 h del día de emisión), la posterior es la de id mayor, como en «el último registro válido».
    [PostgreSqlFact]
    public async Task CA002_Anular_ConLaMismaFechaDeRegistro_LaPosteriorEsLaDeIdMayor()
    {
        await using var fixture = await PostgreSqlPruebas.CrearAsync(_salida);
        var e = await SembrarAsync(fixture);
        var p2 = await CrearAsync(fixture, new Proveedor { Codigo = "PRV-CP5", RazonSocial = "Misma fecha", Activo = true }, p => p.Id);
        var f2 = await RegistrarAsync(e, p2, "A-0001-00000082", e.X, 100m);
        await using (var c = fixture.CrearContexto())
        {
            var fecha = new DateTime(2026, 10, 2, 13, 0, 0, DateTimeKind.Utc);
            await c.ArticuloHistorialCompra.Where(h => h.FacturaCompraId == e.F1 || h.FacturaCompraId == f2)
                .ExecuteUpdateAsync(s => s.SetProperty(h => h.Fecha, fecha));
        }

        await AnularAsync(e);

        Assert.Equal(100m, await CostoAsync(e));
    }

    // Verificador F1, ronda 1 (M11): manda la fecha; el id solo desempata. Una compra cargada después pero con fecha
    // de registro anterior (fechas reescritas, como hace sembrar_demo.cs) no es posterior.
    [PostgreSqlFact]
    public async Task CA002_Anular_SiLaOtraCompraTieneFechaAnterior_AunqueSuIdSeaMayor_NoEsPosterior()
    {
        await using var fixture = await PostgreSqlPruebas.CrearAsync(_salida);
        var e = await SembrarAsync(fixture);
        var p2 = await CrearAsync(fixture, new Proveedor { Codigo = "PRV-CP6", RazonSocial = "Fecha anterior", Activo = true }, p => p.Id);
        var f2 = await RegistrarAsync(e, p2, "A-0001-00000083", e.X, 100m);
        await using (var c = fixture.CrearContexto())
        {
            await c.ArticuloHistorialCompra.Where(h => h.FacturaCompraId == e.F1)
                .ExecuteUpdateAsync(s => s.SetProperty(h => h.Fecha, new DateTime(2026, 10, 2, 13, 0, 0, DateTimeKind.Utc)));
            await c.ArticuloHistorialCompra.Where(h => h.FacturaCompraId == f2)
                .ExecuteUpdateAsync(s => s.SetProperty(h => h.Fecha, new DateTime(2026, 10, 1, 13, 0, 0, DateTimeKind.Utc)));
        }

        await AnularAsync(e);

        Assert.Equal(50m, await CostoAsync(e));
    }

    // Verificador F1, ronda 2 (M12): con la misma fecha, la de id MENOR (cargada antes) no es posterior.
    [PostgreSqlFact]
    public async Task CA002_Anular_ConLaMismaFechaDeRegistro_LaDeIdMenorNoEsPosterior()
    {
        await using var fixture = await PostgreSqlPruebas.CrearAsync(_salida);
        var e = await SembrarAsync(fixture);
        var p2 = await CrearAsync(fixture, new Proveedor { Codigo = "PRV-CP7", RazonSocial = "Misma fecha, id menor", Activo = true }, p => p.Id);
        var f2 = await RegistrarAsync(e, p2, "A-0001-00000084", e.X, 120m);
        await using (var c = fixture.CrearContexto())
        {
            var fecha = new DateTime(2026, 10, 2, 13, 0, 0, DateTimeKind.Utc);
            await c.ArticuloHistorialCompra.Where(h => h.FacturaCompraId == e.F1 || h.FacturaCompraId == f2)
                .ExecuteUpdateAsync(s => s.SetProperty(h => h.Fecha, fecha));
        }

        await AnularAsync(e, f2);

        // F1 (id menor, misma fecha) no es posterior a F2: vuelve el costo previo de F2, el que había puesto F1.
        Assert.Equal(100m, await CostoAsync(e));
    }

    private sealed record LineaCostoPrevio(decimal? CostoPrevio, bool Guardado);
}
