using LaCentral.Data;
using LaCentral.Data.Models;
using LaCentral.Data.Repositorios;
using LaCentral.Tests.Infraestructura;
using LaCentral.UseCases.Comun;
using LaCentral.UseCases.FacturasVenta;
using LaCentral.UseCases.FacturasVenta.Dtos;
using LaCentral.UseCases.Puertos;
using Microsoft.EntityFrameworkCore;
using Moq;
using Xunit.Abstractions;

namespace LaCentral.Tests.FacturasVenta;

/// <summary>
/// HU-FVE-03 (023) contra PostgreSQL real, con el caso de uso, el repositorio y la unidad de trabajo de
/// producción. Todo se relee con un contexto nuevo. La atomicidad se prueba haciendo fallar AL MOTOR.
/// </summary>
[Trait("Proveedor", "PostgreSQL")]
[Trait("Base", "PostgreSQL")]
public class ModificarFacturaVentaPostgreSqlTests
{
    private readonly ITestOutputHelper _salida;
    public ModificarFacturaVentaPostgreSqlTests(ITestOutputHelper salida) => _salida = salida;

    private sealed record Escenario(
        PostgreSqlPruebas Fixture, int UsuarioId, int Cliente, int Menor, int Mayor, short Fragueiro, short SanVicente,
        int Factura, int Otra);

    /// <summary>
    /// Venta ACTIVA desde Fragueiro (la sucursal de Id menor) de 3 del Menor y 2,5 del Mayor (detalle escrito con
    /// el Mayor primero), con el stock ya descontado: Menor 2 y Mayor −2,5 en Fragueiro. En San Vicente, 7 del Menor
    /// y ninguna fila del Mayor. Otra venta ACTIVA del Menor que no se toca.
    /// </summary>
    private static async Task<Escenario> SembrarAsync(PostgreSqlPruebas fixture)
    {
        var usuarioId = await fixture.CrearUsuarioAsync();
        await using var contexto = fixture.CrearContexto();
        var sucursales = await contexto.Sucursal.Where(s => !s.EsReclamos).OrderBy(s => s.Id).Select(s => s.Id).Take(2).ToArrayAsync();
        var cliente = new Cliente { Codigo = "CLI-MFV", RazonSocial = "Cliente modificación", Activo = true };
        contexto.Cliente.Add(cliente);
        var menor = new Articulo
        {
            CodigoInterno = "MFV-1", Nombre = "Artículo MFV 1", Activo = true,
            Stock = [new Stock { SucursalId = sucursales[0], Cantidad = 2m }, new Stock { SucursalId = sucursales[1], Cantidad = 7m }]
        };
        contexto.Articulo.Add(menor);
        await contexto.SaveChangesAsync();
        var mayor = new Articulo
        {
            CodigoInterno = "MFV-2", Nombre = "Artículo MFV 2", Activo = true,
            Stock = [new Stock { SucursalId = sucursales[0], Cantidad = -2.5m }]
        };
        contexto.Articulo.Add(mayor);
        await contexto.SaveChangesAsync();

        FacturaVenta Venta(string numero, params (int Articulo, decimal Cantidad)[] lineas) => new()
        {
            ClienteId = cliente.Id, Numero = numero, Fecha = new DateOnly(2026, 12, 1), SucursalId = sucursales[0],
            MedioCobro = "EFECTIVO", OrdenCompra = "OC-1", Movil = "M-1", Estado = "ACTIVA", UsuarioId = usuarioId,
            FechaRegistro = DateTime.UtcNow, ConComprobanteFiscal = true,
            FacturaVentaDetalle = lineas.Select(l => new FacturaVentaDetalle
            {
                ArticuloId = l.Articulo, Cantidad = l.Cantidad, PrecioUnitario = 100m
            }).ToList()
        };
        var factura = Venta("0003-00000020", (mayor.Id, 2.5m), (menor.Id, 3m));
        var otra = Venta("0003-00000021", (menor.Id, 1m));
        contexto.FacturaVenta.AddRange(factura, otra);
        await contexto.SaveChangesAsync();
        return new(fixture, usuarioId, cliente.Id, menor.Id, mayor.Id, sucursales[0], sucursales[1], factura.Id, otra.Id);
    }

    private static Mock<IContextoUsuario> Sesion(Escenario e, bool administrador = false)
    {
        var sesion = new Mock<IContextoUsuario>();
        sesion.SetupGet(s => s.UsuarioId).Returns(e.UsuarioId);
        sesion.SetupGet(s => s.EsAdministrador).Returns(administrador);
        return sesion;
    }

    private static ModificarFacturaVentaUseCase Caso(LaCentralDbContext contexto, Escenario e)
        => new(new FacturaVentaRepositorio(contexto), new UnidadDeTrabajo(contexto), Sesion(e).Object);

    private static async Task<Result> ModificarAsync(Escenario e, ModificarFacturaVentaRequest pedido, int? factura = null)
    {
        await using var contexto = e.Fixture.CrearContexto();
        return await Caso(contexto, e).EjecutarAsync(factura ?? e.Factura, pedido);
    }

    private static ModificarFacturaVentaRequest ASanVicente(Escenario e) => new(e.SanVicente, "OC-2", "M-2");

    private static async Task<Dictionary<(int, short), decimal>> StockAsync(LaCentralDbContext contexto)
        => await contexto.Stock.AsNoTracking().ToDictionaryAsync(s => (s.ArticuloId, s.SucursalId), s => s.Cantidad);

    private static async Task<(short Salida, string? Oc, string? Movil, string Estado)> CabeceraAsync(Escenario e, int? factura = null)
    {
        await using var relectura = e.Fixture.CrearContexto();
        var f = await relectura.FacturaVenta.AsNoTracking().SingleAsync(x => x.Id == (factura ?? e.Factura));
        return (f.SucursalId, f.OrdenCompra, f.Movil, f.Estado);
    }

    private static async Task<Dictionary<(int, short), decimal>> FotoAsync(Escenario e)
    {
        await using var foto = e.Fixture.CrearContexto();
        return await StockAsync(foto);
    }

    private static async Task AfirmarQueNoCambioNadaAsync(Escenario e, Dictionary<(int, short), decimal> antes)
    {
        Assert.Equal((e.Fragueiro, "OC-1", "M-1", "ACTIVA"), await CabeceraAsync(e));
        Assert.Equal(antes, await FotoAsync(e));
    }

    private static async Task FijarStockAsync(Escenario e, int articulo, short sucursal, decimal cantidad)
    {
        await using var contexto = e.Fixture.CrearContexto();
        await contexto.Stock.Where(s => s.ArticuloId == articulo && s.SucursalId == sucursal)
            .ExecuteUpdateAsync(s => s.SetProperty(x => x.Cantidad, cantidad));
    }

    // ---- CA-001 (y P8-02: cambiar la salida mueve el stock) ----

    [PostgreSqlFact]
    public async Task CA001_CambiarLaSalida_GuardaYMueveElStockDeLaViejaALaNueva()
    {
        await using var fixture = await PostgreSqlPruebas.CrearAsync(_salida);
        var e = await SembrarAsync(fixture);

        var resultado = await ModificarAsync(e, ASanVicente(e));

        Assert.True(resultado.IsSuccess, resultado.Error);
        Assert.Equal((e.SanVicente, "OC-2", "M-2", "ACTIVA"), await CabeceraAsync(e));
        Assert.Equal((e.Fragueiro, "OC-1", "M-1", "ACTIVA"), await CabeceraAsync(e, e.Otra));
        await using var relectura = fixture.CrearContexto();
        var stock = await StockAsync(relectura);
        Assert.Equal((5m, 0m), (stock[(e.Menor, e.Fragueiro)], stock[(e.Mayor, e.Fragueiro)]));
        // San Vicente no tenía fila del Mayor: se crea en negativo (HU-STK-03), la modificación no se bloquea.
        Assert.Equal((4m, -2.5m), (stock[(e.Menor, e.SanVicente)], stock[(e.Mayor, e.SanVicente)]));
        // El detalle no cambia.
        var detalle = await relectura.FacturaVentaDetalle.AsNoTracking()
            .Where(d => d.FacturaVentaId == e.Factura).OrderBy(d => d.ArticuloId).ToListAsync();
        Assert.Equal(new[] { (e.Menor, 3m), (e.Mayor, 2.5m) }, detalle.Select(d => (d.ArticuloId, d.Cantidad)));
    }

    [PostgreSqlFact]
    public async Task CA001_LaMismaSalida_SoloLasReferencias_YElStockNoSeToca()
    {
        await using var fixture = await PostgreSqlPruebas.CrearAsync(_salida);
        var e = await SembrarAsync(fixture);
        var antes = await FotoAsync(e);

        var resultado = await ModificarAsync(e, new ModificarFacturaVentaRequest(e.Fragueiro, "", " M-9 "));

        Assert.True(resultado.IsSuccess, resultado.Error);
        Assert.Equal((e.Fragueiro, (string?)null, "M-9", "ACTIVA"), await CabeceraAsync(e));
        Assert.Equal(antes, await FotoAsync(e));
    }

    /// <summary>
    /// verificador-tdd ronda 1: con la misma salida el stock ni se lee ni se escribe. Con la fila en el tope de la
    /// columna, devolver y volver a descontar desbordaría en el medio: corregir solo la OC no puede fallar por eso.
    /// </summary>
    [PostgreSqlFact]
    public async Task CA001_LaMismaSalida_ConElStockEnElTope_IgualSeGuarda()
    {
        await using var fixture = await PostgreSqlPruebas.CrearAsync(_salida);
        var e = await SembrarAsync(fixture);
        await FijarStockAsync(e, e.Mayor, e.Fragueiro, 999_999_999.999m);
        var antes = await FotoAsync(e);

        var resultado = await ModificarAsync(e, new ModificarFacturaVentaRequest(e.Fragueiro, "OC-9"));

        Assert.True(resultado.IsSuccess, resultado.Error);
        Assert.Equal((e.Fragueiro, "OC-9", "M-1", "ACTIVA"), await CabeceraAsync(e));
        Assert.Equal(antes, await FotoAsync(e));
    }

    [PostgreSqlFact]
    public async Task CA001_SoloLaSalida_LaOcYElMovilQuedanComoEstaban()
    {
        await using var fixture = await PostgreSqlPruebas.CrearAsync(_salida);
        var e = await SembrarAsync(fixture);

        Assert.True((await ModificarAsync(e, new ModificarFacturaVentaRequest(e.SanVicente))).IsSuccess);

        Assert.Equal((e.SanVicente, "OC-1", "M-1", "ACTIVA"), await CabeceraAsync(e));
    }

    /// <summary>
    /// Dos modificaciones (u otra operación de stock) simultáneas no se trancan (40P01): las filas se toman en
    /// orden (artículo, sucursal), como la transferencia, en los dos sentidos. Un trigger anota el orden real.
    /// </summary>
    [PostgreSqlFact]
    public async Task CA001_ElStockSeTocaEnOrdenDeArticuloYSucursal_EnLosDosSentidos()
    {
        await using var fixture = await PostgreSqlPruebas.CrearAsync(_salida);
        var e = await SembrarAsync(fixture);
        await using (var c = fixture.CrearContexto())
            await c.Database.ExecuteSqlRawAsync("""
                CREATE TABLE orden_stock (n SERIAL, articulo_id INTEGER, sucursal_id SMALLINT);
                CREATE FUNCTION anotar_stock() RETURNS trigger LANGUAGE plpgsql AS $cuerpo$
                BEGIN INSERT INTO orden_stock (articulo_id, sucursal_id) VALUES (NEW.articulo_id, NEW.sucursal_id); RETURN NEW; END $cuerpo$;
                CREATE TRIGGER anotar_stock BEFORE INSERT OR UPDATE ON stock FOR EACH ROW EXECUTE FUNCTION anotar_stock();
                """);

        Assert.True((await ModificarAsync(e, ASanVicente(e))).IsSuccess);
        Assert.True((await ModificarAsync(e, new ModificarFacturaVentaRequest(e.Fragueiro))).IsSuccess);

        await using var relectura = fixture.CrearContexto();
        var anotado = await relectura.Database.SqlQueryRaw<string>(
            "SELECT articulo_id::text || '-' || sucursal_id::text AS \"Value\" FROM orden_stock ORDER BY n").ToListAsync();
        // Un upsert dispara BEFORE INSERT y BEFORE UPDATE sobre la misma fila: dos anotaciones seguidas cuentan una vez.
        var orden = new List<string>();
        foreach (var x in anotado) if (orden.LastOrDefault() != x) orden.Add(x);
        var (f, s) = (e.Fragueiro, e.SanVicente);
        Assert.Equal(new[]
        {
            $"{e.Menor}-{f}", $"{e.Menor}-{s}", $"{e.Mayor}-{f}", $"{e.Mayor}-{s}",
            $"{e.Menor}-{f}", $"{e.Menor}-{s}", $"{e.Mayor}-{f}", $"{e.Mayor}-{s}"
        }, orden);
        // Ida y vuelta: el stock queda como estaba.
        var stock = await StockAsync(relectura);
        Assert.Equal((2m, -2.5m, 7m, 0m),
            (stock[(e.Menor, f)], stock[(e.Mayor, f)], stock[(e.Menor, s)], stock[(e.Mayor, s)]));
    }

    // ---- CA-003 y CA-004 contra la base ----

    [PostgreSqlFact]
    public async Task CA003_OtroCliente_InvalidoYNoCambiaNada()
    {
        await using var fixture = await PostgreSqlPruebas.CrearAsync(_salida);
        var e = await SembrarAsync(fixture);
        var antes = await FotoAsync(e);

        var resultado = await ModificarAsync(e, ASanVicente(e) with { ClienteId = e.Cliente + 1 });

        Assert.Equal(TipoError.Invalido, resultado.Tipo);
        await AfirmarQueNoCambioNadaAsync(e, antes);
    }

    [PostgreSqlFact]
    public async Task CA004_Anulada_ConflictoYNoCambiaNada()
    {
        await using var fixture = await PostgreSqlPruebas.CrearAsync(_salida);
        var e = await SembrarAsync(fixture);
        await using (var anular = fixture.CrearContexto())
            Assert.True((await new AnularFacturaVentaUseCase(new FacturaVentaRepositorio(anular), new UnidadDeTrabajo(anular),
                Sesion(e, administrador: true).Object).EjecutarAsync(e.Factura, new("No retiró"))).IsSuccess);
        var antes = await FotoAsync(e);

        var resultado = await ModificarAsync(e, ASanVicente(e));

        Assert.Equal(TipoError.Conflicto, resultado.Tipo);
        Assert.Equal((e.Fragueiro, "OC-1", "M-1", "ANULADA"), await CabeceraAsync(e));
        Assert.Equal(antes, await FotoAsync(e));
    }

    /// <summary>
    /// La anulación toma la fila de la factura; la modificación espera en el SELECT … FOR UPDATE y, cuando la
    /// anulación confirma, la ve ANULADA: Conflicto. Sin el bloqueo, movería el stock de una factura anulada.
    /// </summary>
    [PostgreSqlFact]
    public async Task CA004_ModificarMientrasSeAnula_EsperaYDaConflicto_YElStockQuedaComoLoDejaLaAnulacion()
    {
        await using var fixture = await PostgreSqlPruebas.CrearAsync(_salida);
        var e = await SembrarAsync(fixture);

        await using var anular = fixture.CrearContexto();
        await using var transaccion = await anular.Database.BeginTransactionAsync();
        var anulada = await new AnularFacturaVentaUseCase(new FacturaVentaRepositorio(anular), new UnidadDeTrabajo(anular),
            Sesion(e, administrador: true).Object).EjecutarAsync(e.Factura, new("No retiró"));
        Assert.True(anulada.IsSuccess, anulada.Error);

        await using var modificar = fixture.CrearContexto();
        var carrera = Caso(modificar, e).EjecutarAsync(e.Factura, ASanVicente(e));
        await Task.Delay(300);
        Assert.False(carrera.IsCompleted);
        await transaccion.CommitAsync();

        Assert.Equal(TipoError.Conflicto, (await carrera).Tipo);
        Assert.Equal((e.Fragueiro, "OC-1", "M-1", "ANULADA"), await CabeceraAsync(e));
        var stock = await FotoAsync(e);
        Assert.Equal((5m, 0m, 7m), (stock[(e.Menor, e.Fragueiro)], stock[(e.Mayor, e.Fragueiro)], stock[(e.Menor, e.SanVicente)]));
        Assert.False(stock.ContainsKey((e.Mayor, e.SanVicente)));
    }

    // ---- Atomicidad y límites de la columna ----

    [PostgreSqlFact]
    public async Task Atomicidad_ElMotorFallaEnLaUltimaFila_NoQuedaNada()
    {
        await using var fixture = await PostgreSqlPruebas.CrearAsync(_salida);
        var e = await SembrarAsync(fixture);
        await using (var preparar = fixture.CrearContexto())
            // DDL: no admite parámetros. Los Ids son enteros del escenario.
            await preparar.Database.ExecuteSqlRawAsync($"""
                CREATE FUNCTION falla_forzada() RETURNS trigger LANGUAGE plpgsql AS $cuerpo$
                BEGIN
                    IF NEW.articulo_id = {e.Mayor} AND NEW.sucursal_id = {e.SanVicente} THEN RAISE EXCEPTION 'falla forzada en stock'; END IF;
                    RETURN NEW;
                END $cuerpo$;
                CREATE TRIGGER falla_forzada BEFORE INSERT OR UPDATE ON stock FOR EACH ROW EXECUTE FUNCTION falla_forzada();
                """);
        var antes = await FotoAsync(e);

        var error = await Assert.ThrowsAnyAsync<Exception>(() => ModificarAsync(e, ASanVicente(e)));

        Assert.Contains("falla forzada en stock", error.ToString());
        await AfirmarQueNoCambioNadaAsync(e, antes);
    }

    /// <summary>stock.cantidad es NUMERIC(12,3): devolver 2,5 a −… 999.999.997,5 daría justo 10^9.</summary>
    [PostgreSqlFact]
    public async Task Limite_LaDevolucionALaViejaNoEntra_InvalidoYNoQuedaNada()
    {
        await using var fixture = await PostgreSqlPruebas.CrearAsync(_salida);
        var e = await SembrarAsync(fixture);
        await FijarStockAsync(e, e.Mayor, e.Fragueiro, 999_999_997.5m);
        var antes = await FotoAsync(e);

        var resultado = await ModificarAsync(e, ASanVicente(e));

        Assert.Equal(TipoError.Invalido, resultado.Tipo);
        Assert.Contains($"{e.Mayor}", resultado.Error);
        await AfirmarQueNoCambioNadaAsync(e, antes);
    }

    [PostgreSqlFact]
    public async Task Limite_ElDescuentoEnLaNuevaNoEntra_InvalidoYNoQuedaNada()
    {
        await using var fixture = await PostgreSqlPruebas.CrearAsync(_salida);
        var e = await SembrarAsync(fixture);
        // 3 del Menor: −999.999.997 − 3 daría justo −10^9.
        await FijarStockAsync(e, e.Menor, e.SanVicente, -999_999_997m);
        var antes = await FotoAsync(e);

        var resultado = await ModificarAsync(e, ASanVicente(e));

        Assert.Equal(TipoError.Invalido, resultado.Tipo);
        Assert.Contains($"{e.Menor}", resultado.Error);
        await AfirmarQueNoCambioNadaAsync(e, antes);
    }

    [PostgreSqlFact]
    public async Task Limite_JustoEnLosBordesDeLaColumna_Entra()
    {
        await using var fixture = await PostgreSqlPruebas.CrearAsync(_salida);
        var e = await SembrarAsync(fixture);
        await FijarStockAsync(e, e.Mayor, e.Fragueiro, 999_999_997.499m);
        await FijarStockAsync(e, e.Menor, e.SanVicente, -999_999_996.999m);

        Assert.True((await ModificarAsync(e, ASanVicente(e))).IsSuccess);

        var stock = await FotoAsync(e);
        Assert.Equal((999_999_999.999m, -999_999_999.999m), (stock[(e.Mayor, e.Fragueiro)], stock[(e.Menor, e.SanVicente)]));
    }

    // ---- Lectura del repositorio ----

    [PostgreSqlFact]
    public async Task Repositorio_ParaModificar_DatosDeLaFactura_ONullSiNoExiste()
    {
        await using var fixture = await PostgreSqlPruebas.CrearAsync(_salida);
        var e = await SembrarAsync(fixture);

        await using var contexto = fixture.CrearContexto();
        await using var transaccion = await contexto.Database.BeginTransactionAsync();
        var repositorio = new FacturaVentaRepositorio(contexto);
        Assert.Equal(new FacturaVentaParaModificar("0003-00000020", true, e.Cliente, e.Fragueiro, "OC-1", "M-1"), await repositorio.ObtenerParaModificarAsync(e.Factura));
        Assert.Null(await repositorio.ObtenerParaModificarAsync(e.Otra + 1000));
    }
}
