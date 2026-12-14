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
using Npgsql;
using Xunit.Abstractions;

namespace LaCentral.Tests.FacturasVenta;

/// <summary>
/// HU-FVE-01 (y el descuento de HU-STK-03) contra PostgreSQL real, con el caso de uso, los repositorios y la
/// unidad de trabajo de producción. Todo se relee con un contexto nuevo. La atomicidad se prueba haciendo
/// fallar AL MOTOR en la segunda línea (un trigger en el esquema aislado, que se borra con él).
/// </summary>
[Trait("Proveedor", "PostgreSQL")]
[Trait("Base", "PostgreSQL")]
public class RegistrarFacturaVentaPostgreSqlTests
{
    private readonly ITestOutputHelper _salida;
    public RegistrarFacturaVentaPostgreSqlTests(ITestOutputHelper salida) => _salida = salida;

    private sealed record Escenario(
        PostgreSqlPruebas Fixture, int UsuarioId, int Cliente, int Vendido1, int Vendido2, int NoVendido, int DeBaja,
        short Fragueiro, short SanVicente);

    /// <summary>
    /// Vendido1: 5 en Fragueiro y 2 en San Vicente. Vendido2: solo fila en San Vicente (0), nada en Fragueiro.
    /// NoVendido: 4 y 4, no aparece en la factura. DeBaja: artículo inactivo.
    /// </summary>
    private static async Task<Escenario> SembrarAsync(PostgreSqlPruebas fixture)
    {
        var usuarioId = await fixture.CrearUsuarioAsync();
        await using var contexto = fixture.CrearContexto();
        var sucursales = await contexto.Sucursal.Where(s => !s.EsReclamos).OrderBy(s => s.Id).Select(s => s.Id).Take(2).ToArrayAsync();
        var cliente = new Cliente { Codigo = "CLI-FVE", RazonSocial = "Cliente FVE", Activo = true };
        contexto.Cliente.Add(cliente);

        Articulo Articulo(string codigo, bool activo, params (short Sucursal, decimal Cantidad)[] stock) => new()
        {
            CodigoInterno = codigo, Nombre = $"Artículo {codigo}", Activo = activo,
            MotivoBaja = activo ? null : "Discontinuado", FechaBaja = activo ? null : DateTime.UtcNow,
            Stock = stock.Select(s => new Stock { SucursalId = s.Sucursal, Cantidad = s.Cantidad }).ToList()
        };
        var vendido1 = Articulo("FVE-1", true, (sucursales[0], 5m), (sucursales[1], 2m));
        var vendido2 = Articulo("FVE-2", true, (sucursales[1], 0m));
        var noVendido = Articulo("FVE-3", true, (sucursales[0], 4m), (sucursales[1], 4m));
        var deBaja = Articulo("FVE-4", false, (sucursales[0], 1m));
        contexto.Articulo.AddRange(vendido1, vendido2, noVendido, deBaja);
        await contexto.SaveChangesAsync();

        return new(fixture, usuarioId, cliente.Id, vendido1.Id, vendido2.Id, noVendido.Id, deBaja.Id, sucursales[0], sucursales[1]);
    }

    private static RegistrarFacturaVentaUseCase Caso(LaCentralDbContext contexto, Escenario e)
    {
        var sesion = new Mock<IContextoUsuario>();
        sesion.SetupGet(s => s.UsuarioId).Returns(e.UsuarioId);
        return new(new FacturaVentaRepositorio(contexto), new ClienteRepositorio(contexto),
            new UnidadDeTrabajo(contexto), sesion.Object);
    }

    private static RegistrarFacturaVentaRequest Venta(Escenario e, string numero = "0003-00000001") => new(
        e.Cliente, numero, new DateOnly(2026, 12, 1), e.Fragueiro, "TRANSFERENCIA",
        [new(e.Vendido1, 3m, 1500m), new(e.Vendido2, 2.5m, 80.5m)], OrdenCompra: "OC-1", Movil: "M-2");

    private static async Task<Dictionary<(int, short), decimal>> StockAsync(LaCentralDbContext contexto)
        => await contexto.Stock.AsNoTracking().ToDictionaryAsync(s => (s.ArticuloId, s.SucursalId), s => s.Cantidad);

    // ---- CA-001 (y HU-STK-03 CA-001 y CA-002) ----

    [PostgreSqlFact]
    public async Task CA001_Registrar_EscribeFacturaActivaDetalleYDescuentaElStockSoloDeLaSalida()
    {
        await using var fixture = await PostgreSqlPruebas.CrearAsync(_salida);
        var e = await SembrarAsync(fixture);

        Result<RegistrarFacturaVentaResponse> resultado;
        await using (var contexto = fixture.CrearContexto())
            resultado = await Caso(contexto, e).EjecutarAsync(Venta(e));

        Assert.True(resultado.IsSuccess, resultado.Error);
        // 3 × 1500 + 2,5 × 80,5 = 4500 + 201,25.
        Assert.Equal(4701.25m, resultado.Value.Total);

        await using var relectura = fixture.CrearContexto();
        var factura = await relectura.FacturaVenta.AsNoTracking().SingleAsync();
        Assert.Equal(resultado.Value.Id, factura.Id);
        Assert.Equal((e.Cliente, "0003-00000001", new DateOnly(2026, 12, 1), e.Fragueiro, "TRANSFERENCIA"),
            (factura.ClienteId, factura.Numero, factura.Fecha, factura.SucursalId, factura.MedioCobro));
        Assert.Equal(("ACTIVA", e.UsuarioId, "OC-1", "M-2", true),
            (factura.Estado, factura.UsuarioId, factura.OrdenCompra, factura.Movil, factura.ConComprobanteFiscal));
        Assert.Equal((null, null, null), (factura.MotivoAnulacion, factura.FechaAnulacion, factura.UsuarioAnulacionId));

        var lineas = await relectura.FacturaVentaDetalle.AsNoTracking().OrderBy(d => d.ArticuloId).ToListAsync();
        Assert.Equal(new[] { (factura.Id, e.Vendido1, 3m, 1500m), (factura.Id, e.Vendido2, 2.5m, 80.5m) },
            lineas.Select(l => (l.FacturaVentaId, l.ArticuloId, l.Cantidad, l.PrecioUnitario)));

        var stock = await StockAsync(relectura);
        Assert.Equal(2m, stock[(e.Vendido1, e.Fragueiro)]);
        Assert.Equal(2m, stock[(e.Vendido1, e.SanVicente)]);
        // HU-STK-03 CA-002: no tenía fila en la salida; se crea en negativo, la venta no se bloquea.
        Assert.Equal(-2.5m, stock[(e.Vendido2, e.Fragueiro)]);
        Assert.Equal(0m, stock[(e.Vendido2, e.SanVicente)]);
        Assert.Equal((4m, 4m), (stock[(e.NoVendido, e.Fragueiro)], stock[(e.NoVendido, e.SanVicente)]));
    }

    [PostgreSqlFact]
    public async Task STK003_CA002_VenderMasDeLoQueHay_SeRegistraYLaExistenciaQuedaNegativa()
    {
        await using var fixture = await PostgreSqlPruebas.CrearAsync(_salida);
        var e = await SembrarAsync(fixture);

        Result<RegistrarFacturaVentaResponse> resultado;
        await using (var contexto = fixture.CrearContexto())
            resultado = await Caso(contexto, e).EjecutarAsync(Venta(e) with { Lineas = [new(e.Vendido1, 7.5m, 10m)] });

        Assert.True(resultado.IsSuccess, resultado.Error);
        await using var relectura = fixture.CrearContexto();
        Assert.Equal(-2.5m, (await StockAsync(relectura))[(e.Vendido1, e.Fragueiro)]);
    }

    /// <summary>
    /// La primera línea (el artículo de Id menor, que se toca primero) ya restó stock cuando la segunda no
    /// entra en la columna: el Invalido hace que la unidad de trabajo revierta también esa resta.
    /// </summary>
    [PostgreSqlFact]
    public async Task Repositorio_StockQueNoEntraEnLaColumna_InvalidoYLaUnidadDescartaTodo()
    {
        await using var fixture = await PostgreSqlPruebas.CrearAsync(_salida);
        var e = await SembrarAsync(fixture);
        var (primero, segundo) = e.Vendido1 < e.Vendido2 ? (e.Vendido1, e.Vendido2) : (e.Vendido2, e.Vendido1);
        // stock.cantidad es NUMERIC(12,3): -999.999.999,999 es el mínimo. Restar 1 lo desbordaría.
        await using (var preparar = fixture.CrearContexto())
        {
            await preparar.Stock.Where(s => s.SucursalId == e.Fragueiro && (s.ArticuloId == e.Vendido1 || s.ArticuloId == e.Vendido2))
                .ExecuteDeleteAsync();
            preparar.Stock.AddRange(
                new Stock { ArticuloId = primero, SucursalId = e.Fragueiro, Cantidad = 5m },
                new Stock { ArticuloId = segundo, SucursalId = e.Fragueiro, Cantidad = -999_999_999m });
            await preparar.SaveChangesAsync();
        }

        Result<RegistrarFacturaVentaResponse> resultado;
        await using (var contexto = fixture.CrearContexto())
            resultado = await Caso(contexto, e).EjecutarAsync(Venta(e) with
            {
                Lineas = [new(segundo, 1m, 10m), new(primero, 1m, 10m)]
            });

        Assert.Equal(TipoError.Invalido, resultado.Tipo);
        Assert.Contains($"{segundo}", resultado.Error);
        await using var relectura = fixture.CrearContexto();
        Assert.Equal((0, 0), (await relectura.FacturaVenta.CountAsync(), await relectura.FacturaVentaDetalle.CountAsync()));
        var stock = await StockAsync(relectura);
        Assert.Equal(5m, stock[(primero, e.Fragueiro)]);
        Assert.Equal(-999_999_999m, stock[(segundo, e.Fragueiro)]);
    }

    [PostgreSqlFact]
    public async Task Repositorio_StockEnElMinimoDeLaColumna_Entra()
    {
        await using var fixture = await PostgreSqlPruebas.CrearAsync(_salida);
        var e = await SembrarAsync(fixture);
        await using (var preparar = fixture.CrearContexto())
            await preparar.Stock.Where(s => s.ArticuloId == e.Vendido1 && s.SucursalId == e.Fragueiro)
                .ExecuteUpdateAsync(s => s.SetProperty(x => x.Cantidad, -999_999_998.999m));

        Result<RegistrarFacturaVentaResponse> resultado;
        await using (var contexto = fixture.CrearContexto())
            resultado = await Caso(contexto, e).EjecutarAsync(Venta(e) with { Lineas = [new(e.Vendido1, 1m, 10m)] });

        Assert.True(resultado.IsSuccess, resultado.Error);
        await using var relectura = fixture.CrearContexto();
        Assert.Equal(-999_999_999.999m, (await StockAsync(relectura))[(e.Vendido1, e.Fragueiro)]);
    }

    [PostgreSqlFact]
    public async Task CA001_VentaSinComprobanteFiscal_SeGuardaFalse()
    {
        await using var fixture = await PostgreSqlPruebas.CrearAsync(_salida);
        var e = await SembrarAsync(fixture);

        Result<RegistrarFacturaVentaResponse> resultado;
        await using (var contexto = fixture.CrearContexto())
            resultado = await Caso(contexto, e).EjecutarAsync(Venta(e) with { ConComprobanteFiscal = false });

        Assert.True(resultado.IsSuccess, resultado.Error);
        await using var relectura = fixture.CrearContexto();
        Assert.False(await relectura.FacturaVenta.Where(f => f.Id == resultado.Value.Id).Select(f => f.ConComprobanteFiscal).SingleAsync());
    }

    /// <summary>
    /// Dos ventas simultáneas con los mismos artículos en distinto orden no se trancan (40P01): el stock se
    /// toca siempre en orden de artículo, como la anulación de compra. Un trigger anota el orden real.
    /// </summary>
    [PostgreSqlFact]
    public async Task Stock_SeTocaEnOrdenDeArticulo_AunqueLasLineasVenganAlReves()
    {
        await using var fixture = await PostgreSqlPruebas.CrearAsync(_salida);
        var e = await SembrarAsync(fixture);
        await using (var preparar = fixture.CrearContexto())
            await preparar.Database.ExecuteSqlRawAsync("""
                CREATE TABLE orden_stock (n SERIAL, articulo_id INTEGER);
                CREATE FUNCTION anotar_stock() RETURNS trigger LANGUAGE plpgsql AS $cuerpo$
                BEGIN INSERT INTO orden_stock (articulo_id) VALUES (NEW.articulo_id); RETURN NEW; END $cuerpo$;
                CREATE TRIGGER anotar_stock BEFORE INSERT ON stock FOR EACH ROW EXECUTE FUNCTION anotar_stock();
                """);
        var (mayor, menor) = e.Vendido2 > e.Vendido1 ? (e.Vendido2, e.Vendido1) : (e.Vendido1, e.Vendido2);

        Result<RegistrarFacturaVentaResponse> resultado;
        await using (var contexto = fixture.CrearContexto())
            resultado = await Caso(contexto, e).EjecutarAsync(Venta(e) with { Lineas = [new(mayor, 1m, 10m), new(menor, 1m, 10m)] });

        Assert.True(resultado.IsSuccess, resultado.Error);
        await using var relectura = fixture.CrearContexto();
        var orden = await relectura.Database.SqlQueryRaw<int>("SELECT articulo_id AS \"Value\" FROM orden_stock ORDER BY n").ToListAsync();
        Assert.Equal(new[] { menor, mayor }, orden);
    }

    // ---- Atomicidad: si falla la segunda línea, no queda nada ----

    [PostgreSqlFact]
    public Task Atomicidad_FallaElDetalleDeLaSegundaLinea_NoQuedaNada() =>
        AfirmarQueNoQuedaNadaAsync("factura_venta_detalle", "INSERT", e => $"NEW.articulo_id = {e.Vendido2}");

    [PostgreSqlFact]
    public Task Atomicidad_FallaElStockDeLaSegundaLinea_NoQuedaNada() =>
        AfirmarQueNoQuedaNadaAsync("stock", "INSERT OR UPDATE", e => $"NEW.articulo_id = {e.Vendido2}");

    private async Task AfirmarQueNoQuedaNadaAsync(string tabla, string eventos, Func<Escenario, string> condicion)
    {
        await using var fixture = await PostgreSqlPruebas.CrearAsync(_salida);
        var e = await SembrarAsync(fixture);
        await InstalarFallaAsync(fixture, tabla, eventos, condicion(e));
        Dictionary<(int, short), decimal> antes;
        await using (var foto = fixture.CrearContexto())
            antes = await StockAsync(foto);

        await using (var contexto = fixture.CrearContexto())
        {
            var error = await Assert.ThrowsAnyAsync<Exception>(() => Caso(contexto, e).EjecutarAsync(Venta(e)));
            Assert.Contains($"falla forzada en {tabla}", error.ToString());
        }

        await using var relectura = fixture.CrearContexto();
        Assert.Equal((0, 0), (await relectura.FacturaVenta.CountAsync(), await relectura.FacturaVentaDetalle.CountAsync()));
        Assert.Equal(antes, await StockAsync(relectura));
    }

    // ---- CA-003: el número entre las activas ----

    [PostgreSqlFact]
    public async Task CA003_NumeroDeUnaActiva_ConflictoSinEscribir_YElDeUnaAnuladaEntra()
    {
        await using var fixture = await PostgreSqlPruebas.CrearAsync(_salida);
        var e = await SembrarAsync(fixture);
        var activa = await SembrarFacturaAsync(e, "0003-00000001", anulada: false);
        await SembrarFacturaAsync(e, "0003-00000002", anulada: true);

        Result<RegistrarFacturaVentaResponse> repetida, liberada;
        await using (var contexto = fixture.CrearContexto())
            repetida = await Caso(contexto, e).EjecutarAsync(Venta(e, "0003-00000001"));
        await using (var contexto = fixture.CrearContexto())
            liberada = await Caso(contexto, e).EjecutarAsync(Venta(e, "0003-00000002"));

        Assert.Equal(TipoError.Conflicto, repetida.Tipo);
        Assert.Contains($"Id {activa}", repetida.Error);
        Assert.True(liberada.IsSuccess, liberada.Error);
        await using var relectura = fixture.CrearContexto();
        Assert.Equal(3, await relectura.FacturaVenta.CountAsync());
        // Solo la que entró descontó: 5 − 3.
        Assert.Equal(2m, (await StockAsync(relectura))[(e.Vendido1, e.Fragueiro)]);
    }

    [PostgreSqlFact]
    public async Task CA003_DosAltasSimultaneasConElMismoNumero_DecideElIndice_YLaSegundaNoDescuentaStock()
    {
        await using var fixture = await PostgreSqlPruebas.CrearAsync(_salida);
        var e = await SembrarAsync(fixture);

        // La primera pasa la validación previa y queda en una transacción abierta; la segunda la pasa
        // también (todavía no ve la primera) y el índice la frena al escribir.
        await using var primera = fixture.CrearContexto();
        await using var transaccion = await primera.Database.BeginTransactionAsync();
        var r1 = await Caso(primera, e).EjecutarAsync(Venta(e));
        Assert.True(r1.IsSuccess, r1.Error);

        await using var segunda = fixture.CrearContexto();
        var carrera = Caso(segunda, e).EjecutarAsync(Venta(e));
        // Confirmar recién cuando la segunda está frenada por esta transacción: una pausa fija no alcanza
        // con la base remota. pg_blocking_pids se lee en vivo (pg_stat_activity queda fija en la transacción).
        var reloj = System.Diagnostics.Stopwatch.StartNew();
        while (!await primera.Database.SqlQueryRaw<bool>(
            "SELECT EXISTS (SELECT 1 FROM pg_locks l WHERE NOT l.granted AND pg_backend_pid() = ANY(pg_blocking_pids(l.pid))) AS \"Value\"")
            .SingleAsync())
        {
            Assert.False(carrera.IsCompleted, "La segunda alta terminó sin esperar a la primera.");
            Assert.True(reloj.Elapsed < TimeSpan.FromSeconds(15), "La segunda alta nunca quedó bloqueada.");
            await Task.Delay(50);
        }
        await transaccion.CommitAsync();

        var error = await Assert.ThrowsAnyAsync<Exception>(() => carrera);
        Assert.Equal("ux_factura_venta_numero_activa",
            (error as DbUpdateException)?.InnerException is PostgresException pg ? pg.ConstraintName : (error as PostgresException)?.ConstraintName);

        await using var relectura = fixture.CrearContexto();
        Assert.Equal(1, await relectura.FacturaVenta.CountAsync());
        Assert.Equal(2m, (await StockAsync(relectura))[(e.Vendido1, e.Fragueiro)]);
    }

    // ---- Lecturas del repositorio ----

    [PostgreSqlFact]
    public async Task Repositorio_EstadoDeArticulos_YSucursalesDeSalidaSinReclamos()
    {
        await using var fixture = await PostgreSqlPruebas.CrearAsync(_salida);
        var e = await SembrarAsync(fixture);

        await using var contexto = fixture.CrearContexto();
        var repositorio = new FacturaVentaRepositorio(contexto);
        var estados = await repositorio.ObtenerEstadoArticulosAsync([e.Vendido1, e.DeBaja, -1]);
        var salidas = await repositorio.ObtenerSucursalesDeSalidaAsync();

        Assert.Equal(new Dictionary<int, bool> { [e.Vendido1] = true, [e.DeBaja] = false }, estados);
        var todas = await contexto.Sucursal.AsNoTracking().ToListAsync();
        Assert.Equal(todas.Where(s => !s.EsReclamos).Select(s => s.Id).OrderBy(x => x), salidas.OrderBy(x => x));
        Assert.Contains(e.Fragueiro, salidas);
        Assert.Contains(e.SanVicente, salidas);
    }

    [PostgreSqlFact]
    public async Task Repositorio_ConReclamosEnLaBase_NoLaDevuelveComoSalida()
    {
        await using var fixture = await PostgreSqlPruebas.CrearAsync(_salida);
        await using var contexto = fixture.CrearContexto();
        if (!await contexto.Sucursal.AnyAsync(s => s.EsReclamos))
            await contexto.Database.ExecuteSqlRawAsync(
                "INSERT INTO sucursal (id, codigo, nombre, es_reclamos) VALUES (90, 'RC', 'Reclamos (depósito)', true)");
        var reclamos = await contexto.Sucursal.Where(s => s.EsReclamos).Select(s => s.Id).SingleAsync();

        var salidas = await new FacturaVentaRepositorio(contexto).ObtenerSucursalesDeSalidaAsync();

        Assert.DoesNotContain(reclamos, salidas);
        Assert.NotEmpty(salidas);
    }

    private static async Task<int> SembrarFacturaAsync(Escenario e, string numero, bool anulada)
    {
        await using var contexto = e.Fixture.CrearContexto();
        var factura = new FacturaVenta
        {
            ClienteId = e.Cliente, Numero = numero, Fecha = new DateOnly(2026, 11, 15), SucursalId = e.Fragueiro,
            MedioCobro = "EFECTIVO", Estado = anulada ? "ANULADA" : "ACTIVA", UsuarioId = e.UsuarioId,
            FechaRegistro = DateTime.UtcNow,
            MotivoAnulacion = anulada ? "Cargada por error" : null,
            FechaAnulacion = anulada ? DateTime.UtcNow : null,
            UsuarioAnulacionId = anulada ? e.UsuarioId : null,
            ConComprobanteFiscal = true
        };
        contexto.FacturaVenta.Add(factura);
        await contexto.SaveChangesAsync();
        return factura.Id;
    }

    /// <summary>El motor lanza la excepción: un trigger en el esquema aislado, que se borra con él.</summary>
    private static async Task InstalarFallaAsync(PostgreSqlPruebas fixture, string tabla, string eventos, string condicion)
    {
        // DDL: no admite parámetros. Tabla, eventos y condición son constantes del test.
        var ddl = $"""
            CREATE FUNCTION falla_forzada() RETURNS trigger LANGUAGE plpgsql AS $cuerpo$
            BEGIN
                IF {condicion} THEN RAISE EXCEPTION 'falla forzada en {tabla}'; END IF;
                RETURN NEW;
            END $cuerpo$;
            CREATE TRIGGER falla_forzada BEFORE {eventos} ON {tabla}
                FOR EACH ROW EXECUTE FUNCTION falla_forzada();
            """;
        await using var contexto = fixture.CrearContexto();
        await contexto.Database.ExecuteSqlRawAsync(ddl);
    }
}
