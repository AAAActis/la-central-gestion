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
/// HU-FVE-04 (024) contra PostgreSQL real, con el caso de uso, el repositorio y la unidad de trabajo de
/// producción. Todo se relee con un contexto nuevo. La atomicidad (CA-005) se prueba haciendo fallar AL
/// MOTOR en la segunda línea (un trigger en el esquema aislado, que se borra con él).
/// </summary>
[Trait("Proveedor", "PostgreSQL")]
[Trait("Base", "PostgreSQL")]
public class AnularFacturaVentaPostgreSqlTests
{
    private readonly ITestOutputHelper _salida;
    public AnularFacturaVentaPostgreSqlTests(ITestOutputHelper salida) => _salida = salida;

    private sealed record Escenario(
        PostgreSqlPruebas Fixture, int UsuarioId, int Cliente, int Menor, int Mayor, short Fragueiro, short SanVicente,
        int Factura, int Otra);

    /// <summary>
    /// Una venta ACTIVA desde Fragueiro de 3 del artículo Menor y 2,5 del Mayor, con el stock ya descontado
    /// (Menor: 2 en Fragueiro; Mayor: −2,5). El detalle se escribe con el Mayor primero. Otra venta ACTIVA
    /// del Menor (1) que no se toca. San Vicente tiene 7 de cada uno.
    /// </summary>
    private static async Task<Escenario> SembrarAsync(PostgreSqlPruebas fixture)
    {
        var usuarioId = await fixture.CrearUsuarioAsync();
        await using var contexto = fixture.CrearContexto();
        var sucursales = await contexto.Sucursal.Where(s => !s.EsReclamos).OrderBy(s => s.Id).Select(s => s.Id).Take(2).ToArrayAsync();
        var cliente = new Cliente { Codigo = "CLI-ANV", RazonSocial = "Cliente anulación", Activo = true };
        contexto.Cliente.Add(cliente);
        Articulo Articulo(string codigo, decimal enFragueiro) => new()
        {
            CodigoInterno = codigo, Nombre = $"Artículo {codigo}", Activo = true,
            Stock =
            [
                new Stock { SucursalId = sucursales[0], Cantidad = enFragueiro },
                new Stock { SucursalId = sucursales[1], Cantidad = 7m }
            ]
        };
        var menor = Articulo("ANV-1", 2m);
        contexto.Articulo.Add(menor);
        await contexto.SaveChangesAsync();
        var mayor = Articulo("ANV-2", -2.5m);
        contexto.Articulo.Add(mayor);
        await contexto.SaveChangesAsync();

        FacturaVenta Venta(string numero, params (int Articulo, decimal Cantidad)[] lineas) => new()
        {
            ClienteId = cliente.Id, Numero = numero, Fecha = new DateOnly(2026, 12, 1), SucursalId = sucursales[0],
            MedioCobro = "EFECTIVO", Estado = "ACTIVA", UsuarioId = usuarioId, FechaRegistro = DateTime.UtcNow,
            ConComprobanteFiscal = true,
            FacturaVentaDetalle = lineas.Select(l => new FacturaVentaDetalle
            {
                ArticuloId = l.Articulo, Cantidad = l.Cantidad, PrecioUnitario = 100m
            }).ToList()
        };
        var factura = Venta("0003-00000010", (mayor.Id, 2.5m), (menor.Id, 3m));
        var otra = Venta("0003-00000011", (menor.Id, 1m));
        contexto.FacturaVenta.AddRange(factura, otra);
        await contexto.SaveChangesAsync();

        return new(fixture, usuarioId, cliente.Id, menor.Id, mayor.Id, sucursales[0], sucursales[1], factura.Id, otra.Id);
    }

    private static AnularFacturaVentaUseCase Caso(LaCentralDbContext contexto, Escenario e)
    {
        var sesion = new Mock<IContextoUsuario>();
        sesion.SetupGet(s => s.UsuarioId).Returns(e.UsuarioId);
        sesion.SetupGet(s => s.EsAdministrador).Returns(true);
        return new(new FacturaVentaRepositorio(contexto), new UnidadDeTrabajo(contexto), sesion.Object);
    }

    private static readonly AnularFacturaVentaRequest Pedido = new(" El cliente no retiró ");

    private static async Task<Dictionary<(int, short), decimal>> StockAsync(LaCentralDbContext contexto)
        => await contexto.Stock.AsNoTracking().ToDictionaryAsync(s => (s.ArticuloId, s.SucursalId), s => s.Cantidad);

    private static async Task<Result> AnularAsync(Escenario e, int? factura = null)
    {
        await using var contexto = e.Fixture.CrearContexto();
        return await Caso(contexto, e).EjecutarAsync(factura ?? e.Factura, Pedido);
    }

    private static async Task FijarStockAsync(Escenario e, int articulo, decimal cantidad)
    {
        await using var contexto = e.Fixture.CrearContexto();
        await contexto.Stock.Where(s => s.ArticuloId == articulo && s.SucursalId == e.Fragueiro)
            .ExecuteUpdateAsync(s => s.SetProperty(x => x.Cantidad, cantidad));
    }

    private static async Task AfirmarQueNoCambioNadaAsync(Escenario e, Dictionary<(int, short), decimal> stockAntes)
    {
        await using var relectura = e.Fixture.CrearContexto();
        var facturas = await relectura.FacturaVenta.AsNoTracking().OrderBy(f => f.Id)
            .Select(f => new { f.Estado, f.MotivoAnulacion, f.FechaAnulacion, f.UsuarioAnulacionId }).ToListAsync();
        Assert.All(facturas, f => Assert.Equal(("ACTIVA", null, null, null),
            (f.Estado, f.MotivoAnulacion, (DateTime?)f.FechaAnulacion, f.UsuarioAnulacionId)));
        Assert.Equal(stockAntes, await StockAsync(relectura));
    }

    // ---- CA-001 ----

    [PostgreSqlFact]
    public async Task CA001_Anular_MarcaAnuladaConMotivoYQuien_YDevuelveElStockSoloALaSalida()
    {
        await using var fixture = await PostgreSqlPruebas.CrearAsync(_salida);
        var e = await SembrarAsync(fixture);
        var antes = DateTime.UtcNow.AddMinutes(-1);

        var resultado = await AnularAsync(e);

        Assert.True(resultado.IsSuccess, resultado.Error);
        await using var relectura = fixture.CrearContexto();
        var factura = await relectura.FacturaVenta.AsNoTracking().SingleAsync(f => f.Id == e.Factura);
        Assert.Equal(("ANULADA", "El cliente no retiró", e.UsuarioId), (factura.Estado, factura.MotivoAnulacion, factura.UsuarioAnulacionId));
        Assert.InRange(factura.FechaAnulacion!.Value, antes, DateTime.UtcNow.AddMinutes(1));
        // El detalle no se borra: la anulada sigue mostrando qué se vendió.
        Assert.Equal(2, await relectura.FacturaVentaDetalle.CountAsync(d => d.FacturaVentaId == e.Factura));
        // La otra venta sigue activa.
        Assert.Equal("ACTIVA", await relectura.FacturaVenta.Where(f => f.Id == e.Otra).Select(f => f.Estado).SingleAsync());

        var stock = await StockAsync(relectura);
        Assert.Equal(5m, stock[(e.Menor, e.Fragueiro)]);
        // Estaba en negativo por la venta: vuelve a cero.
        Assert.Equal(0m, stock[(e.Mayor, e.Fragueiro)]);
        Assert.Equal((7m, 7m), (stock[(e.Menor, e.SanVicente)], stock[(e.Mayor, e.SanVicente)]));
    }

    /// <summary>
    /// Dos anulaciones simultáneas con artículos en común no se trancan (40P01): el stock se toca siempre en
    /// orden de artículo, aunque el detalle se haya escrito al revés. Un trigger anota el orden real.
    /// </summary>
    [PostgreSqlFact]
    public async Task CA001_ElStockSeTocaEnOrdenDeArticulo()
    {
        await using var fixture = await PostgreSqlPruebas.CrearAsync(_salida);
        var e = await SembrarAsync(fixture);
        await using (var preparar = fixture.CrearContexto())
            await preparar.Database.ExecuteSqlRawAsync("""
                CREATE TABLE orden_stock (n SERIAL, articulo_id INTEGER);
                CREATE FUNCTION anotar_stock() RETURNS trigger LANGUAGE plpgsql AS $cuerpo$
                BEGIN INSERT INTO orden_stock (articulo_id) VALUES (NEW.articulo_id); RETURN NEW; END $cuerpo$;
                CREATE TRIGGER anotar_stock BEFORE UPDATE ON stock FOR EACH ROW EXECUTE FUNCTION anotar_stock();
                """);

        Assert.True((await AnularAsync(e)).IsSuccess);

        await using var relectura = fixture.CrearContexto();
        var orden = await relectura.Database.SqlQueryRaw<int>("SELECT articulo_id AS \"Value\" FROM orden_stock ORDER BY n").ToListAsync();
        Assert.Equal(new[] { e.Menor, e.Mayor }, orden);
    }

    // ---- CA-003: el número queda liberado ----

    [PostgreSqlFact]
    public async Task CA003_DespuesDeAnular_SeRegistraOtraVentaConElMismoNumero()
    {
        await using var fixture = await PostgreSqlPruebas.CrearAsync(_salida);
        var e = await SembrarAsync(fixture);
        Assert.True((await AnularAsync(e)).IsSuccess);

        Result<RegistrarFacturaVentaResponse> nueva;
        await using (var contexto = fixture.CrearContexto())
        {
            var sesion = new Mock<IContextoUsuario>();
            sesion.SetupGet(s => s.UsuarioId).Returns(e.UsuarioId);
            nueva = await new RegistrarFacturaVentaUseCase(new FacturaVentaRepositorio(contexto), new ClienteRepositorio(contexto),
                    new UnidadDeTrabajo(contexto), sesion.Object)
                .EjecutarAsync(new RegistrarFacturaVentaRequest(e.Cliente, "0003-00000010", new DateOnly(2026, 12, 2), e.Fragueiro,
                    "EFECTIVO", [new(e.Menor, 1m, 100m)]));
        }

        Assert.True(nueva.IsSuccess, nueva.Error);
        await using var relectura = fixture.CrearContexto();
        Assert.Equal(new[] { "ANULADA", "ACTIVA" }, await relectura.FacturaVenta.Where(f => f.Numero == "0003-00000010")
            .OrderBy(f => f.Id).Select(f => f.Estado).ToArrayAsync());
    }

    // ---- CA-004: ya anulada ----

    [PostgreSqlFact]
    public async Task CA004_AnularDosVeces_ConflictoYElStockVuelveUnaSolaVez()
    {
        await using var fixture = await PostgreSqlPruebas.CrearAsync(_salida);
        var e = await SembrarAsync(fixture);
        Assert.True((await AnularAsync(e)).IsSuccess);
        Dictionary<(int, short), decimal> despuesDeLaPrimera;
        await using (var foto = fixture.CrearContexto())
            despuesDeLaPrimera = await StockAsync(foto);

        var segunda = await AnularAsync(e);

        Assert.Equal(TipoError.Conflicto, segunda.Tipo);
        Assert.Contains("0003-00000010", segunda.Error);
        await using var relectura = fixture.CrearContexto();
        Assert.Equal(despuesDeLaPrimera, await StockAsync(relectura));
        Assert.Equal("El cliente no retiró", await relectura.FacturaVenta.Where(f => f.Id == e.Factura)
            .Select(f => f.MotivoAnulacion).SingleAsync());
    }

    /// <summary>
    /// Las dos pasan la validación previa (la factura está ACTIVA para las dos); la segunda espera el bloqueo
    /// de la cabecera y, cuando la primera confirma, ya no la encuentra ACTIVA: Conflicto, sin devolver de nuevo.
    /// </summary>
    [PostgreSqlFact]
    public async Task CA004_DosAnulacionesSimultaneas_LaSegundaEsConflictoYElStockVuelveUnaSolaVez()
    {
        await using var fixture = await PostgreSqlPruebas.CrearAsync(_salida);
        var e = await SembrarAsync(fixture);

        await using var primera = fixture.CrearContexto();
        await using var transaccion = await primera.Database.BeginTransactionAsync();
        var r1 = await Caso(primera, e).EjecutarAsync(e.Factura, Pedido);
        Assert.True(r1.IsSuccess, r1.Error);

        await using var segunda = fixture.CrearContexto();
        var carrera = Caso(segunda, e).EjecutarAsync(e.Factura, Pedido);
        await Task.Delay(300);
        Assert.False(carrera.IsCompleted);
        await transaccion.CommitAsync();

        Assert.Equal(TipoError.Conflicto, (await carrera).Tipo);
        await using var relectura = fixture.CrearContexto();
        var stock = await StockAsync(relectura);
        Assert.Equal((5m, 0m), (stock[(e.Menor, e.Fragueiro)], stock[(e.Mayor, e.Fragueiro)]));
    }

    // ---- CA-005: si falla la devolución, no queda nada y la factura sigue activa ----

    [PostgreSqlFact]
    public async Task CA005_ElMotorFallaAlDevolverLaSegundaLinea_LaFacturaSigueActivaYElStockIntacto()
    {
        await using var fixture = await PostgreSqlPruebas.CrearAsync(_salida);
        var e = await SembrarAsync(fixture);
        await using (var preparar = fixture.CrearContexto())
            // DDL: no admite parámetros. El Id es un entero del escenario.
            await preparar.Database.ExecuteSqlRawAsync($"""
                CREATE FUNCTION falla_forzada() RETURNS trigger LANGUAGE plpgsql AS $cuerpo$
                BEGIN
                    IF NEW.articulo_id = {e.Mayor} THEN RAISE EXCEPTION 'falla forzada en stock'; END IF;
                    RETURN NEW;
                END $cuerpo$;
                CREATE TRIGGER falla_forzada BEFORE UPDATE ON stock FOR EACH ROW EXECUTE FUNCTION falla_forzada();
                """);
        Dictionary<(int, short), decimal> antes;
        await using (var foto = fixture.CrearContexto())
            antes = await StockAsync(foto);

        var error = await Assert.ThrowsAnyAsync<Exception>(() => AnularAsync(e));

        Assert.Contains("falla forzada en stock", error.ToString());
        await AfirmarQueNoCambioNadaAsync(e, antes);
    }

    /// <summary>
    /// stock.cantidad es NUMERIC(12,3): 999.999.999,999 es el máximo. La segunda línea (2,5 del Mayor) lo
    /// llevaría justo a 10^9: Invalido, y la unidad descarta también la devolución del Menor y la cabecera.
    /// </summary>
    [PostgreSqlFact]
    public async Task CA005_LaDevolucionNoEntraEnLaColumna_InvalidoYNoQuedaNada()
    {
        await using var fixture = await PostgreSqlPruebas.CrearAsync(_salida);
        var e = await SembrarAsync(fixture);
        await FijarStockAsync(e, e.Mayor, 999_999_997.5m);
        Dictionary<(int, short), decimal> antes;
        await using (var foto = fixture.CrearContexto())
            antes = await StockAsync(foto);

        var resultado = await AnularAsync(e);

        Assert.Equal(TipoError.Invalido, resultado.Tipo);
        Assert.Contains($"{e.Mayor}", resultado.Error);
        await AfirmarQueNoCambioNadaAsync(e, antes);
    }

    [PostgreSqlFact]
    public async Task CA005_LaDevolucionLlegaJustoAlMaximoDeLaColumna_Entra()
    {
        await using var fixture = await PostgreSqlPruebas.CrearAsync(_salida);
        var e = await SembrarAsync(fixture);
        await FijarStockAsync(e, e.Mayor, 999_999_997.499m);

        Assert.True((await AnularAsync(e)).IsSuccess);

        await using var relectura = fixture.CrearContexto();
        Assert.Equal(999_999_999.999m, (await StockAsync(relectura))[(e.Mayor, e.Fragueiro)]);
    }

    /// <summary>
    /// Ningún camino de la aplicación borra filas de stock, pero una corrección de datos a mano sí puede: la
    /// anulación no se traba, crea la fila con lo devuelto (CA-001).
    /// </summary>
    [PostgreSqlFact]
    public async Task CA001_SinFilaDeStockEnLaSalida_LaCreaConLoDevuelto()
    {
        await using var fixture = await PostgreSqlPruebas.CrearAsync(_salida);
        var e = await SembrarAsync(fixture);
        await using (var preparar = fixture.CrearContexto())
            await preparar.Stock.Where(s => s.ArticuloId == e.Mayor && s.SucursalId == e.Fragueiro).ExecuteDeleteAsync();

        var resultado = await AnularAsync(e);

        Assert.True(resultado.IsSuccess, resultado.Error);
        await using var relectura = fixture.CrearContexto();
        var stock = await StockAsync(relectura);
        Assert.Equal((5m, 2.5m), (stock[(e.Menor, e.Fragueiro)], stock[(e.Mayor, e.Fragueiro)]));
    }

    // ---- Lectura del repositorio ----

    [PostgreSqlFact]
    public async Task Repositorio_ParaAnular_NumeroYEstado_ONullSiNoExiste()
    {
        await using var fixture = await PostgreSqlPruebas.CrearAsync(_salida);
        var e = await SembrarAsync(fixture);
        Assert.True((await AnularAsync(e)).IsSuccess);

        await using var contexto = fixture.CrearContexto();
        var repositorio = new FacturaVentaRepositorio(contexto);
        Assert.Equal(new FacturaVentaParaAnular(e.Factura, "0003-00000010", false), await repositorio.ObtenerParaAnularAsync(e.Factura));
        Assert.Equal(new FacturaVentaParaAnular(e.Otra, "0003-00000011", true), await repositorio.ObtenerParaAnularAsync(e.Otra));
        Assert.Null(await repositorio.ObtenerParaAnularAsync(e.Otra + 1000));
    }
}
