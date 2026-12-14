using LaCentral.Data;
using LaCentral.Data.Models;
using LaCentral.Data.Repositorios;
using LaCentral.Tests.Infraestructura;
using LaCentral.UseCases.Comun;
using LaCentral.UseCases.Existencias;
using LaCentral.UseCases.Puertos;
using Microsoft.EntityFrameworkCore;
using Moq;
using Xunit.Abstractions;

namespace LaCentral.Tests.Existencias;

/// <summary>
/// HU-STK-04 contra PostgreSQL real, con el caso de uso, el repositorio y la unidad de trabajo de producción. Todo
/// se relee con un contexto nuevo.
/// </summary>
[Trait("Proveedor", "PostgreSQL")]
[Trait("Base", "PostgreSQL")]
public class RegistrarTransferenciaPostgreSqlTests
{
    private readonly ITestOutputHelper _salida;
    public RegistrarTransferenciaPostgreSqlTests(ITestOutputHelper salida) => _salida = salida;

    private sealed record Escenario(PostgreSqlPruebas Fixture, int UsuarioId, int A1, int A2, int Otro, short Origen, short Destino);

    /// <summary>A1: 10 en el origen, 1 en el destino. A2: 3 en el origen, sin fila en el destino. Otro: 5 y 5, no se mueve.</summary>
    private static async Task<Escenario> SembrarAsync(PostgreSqlPruebas fixture)
    {
        var usuarioId = await fixture.CrearUsuarioAsync();
        await using var contexto = fixture.CrearContexto();
        var s = await contexto.Sucursal.Where(x => !x.EsReclamos).OrderBy(x => x.Id).Select(x => x.Id).Take(2).ToArrayAsync();
        Articulo Articulo(string codigo, params (short Sucursal, decimal Cantidad)[] stock) => new()
        {
            CodigoInterno = codigo, Nombre = $"Artículo {codigo}", Activo = true,
            Stock = stock.Select(x => new Stock { SucursalId = x.Sucursal, Cantidad = x.Cantidad }).ToList()
        };
        var a1 = Articulo("TRF-1", (s[0], 10m), (s[1], 1m));
        var a2 = Articulo("TRF-2", (s[0], 3m));
        var otro = Articulo("TRF-3", (s[0], 5m), (s[1], 5m));
        contexto.Articulo.AddRange(a1, a2, otro);
        await contexto.SaveChangesAsync();
        return new(fixture, usuarioId, a1.Id, a2.Id, otro.Id, s[0], s[1]);
    }

    private static RegistrarTransferenciaUseCase Caso(LaCentralDbContext contexto, Escenario e)
    {
        var sesion = new Mock<IContextoUsuario>();
        sesion.SetupGet(s => s.UsuarioId).Returns(e.UsuarioId);
        return new(new TransferenciaRepositorio(contexto), new UnidadDeTrabajo(contexto), sesion.Object);
    }

    private static RegistrarTransferenciaRequest Pedido(Escenario e) =>
        new(e.Origen, e.Destino, [new(e.A1, 4m), new(e.A2, 3m)], "Reposición");

    private static async Task<Dictionary<(int, short), decimal>> StockAsync(LaCentralDbContext c)
        => await c.Stock.AsNoTracking().ToDictionaryAsync(s => (s.ArticuloId, s.SucursalId), s => s.Cantidad);

    [PostgreSqlFact]
    public async Task CA001_CA002_MueveDelOrigenAlDestino_YElTotalNoCambia()
    {
        await using var fixture = await PostgreSqlPruebas.CrearAsync(_salida);
        var e = await SembrarAsync(fixture);
        Dictionary<(int, short), decimal> antes;
        await using (var foto = fixture.CrearContexto())
            antes = await StockAsync(foto);

        Result<RegistrarTransferenciaResponse> r;
        await using (var contexto = fixture.CrearContexto())
            r = await Caso(contexto, e).EjecutarAsync(Pedido(e));

        Assert.True(r.IsSuccess, r.Error);
        await using var relectura = fixture.CrearContexto();
        var t = await relectura.Transferencia.AsNoTracking().SingleAsync();
        Assert.Equal((r.Value.Id, e.Origen, e.Destino, e.UsuarioId, "Reposición"),
            (t.Id, t.SucursalOrigenId, t.SucursalDestinoId, t.UsuarioId, t.Observaciones));
        Assert.Equal(new[] { (e.A1, 4m), (e.A2, 3m) },
            (await relectura.TransferenciaDetalle.AsNoTracking().OrderBy(d => d.ArticuloId).ToListAsync()).Select(d => (d.ArticuloId, d.Cantidad)));

        var stock = await StockAsync(relectura);
        Assert.Equal((6m, 5m), (stock[(e.A1, e.Origen)], stock[(e.A1, e.Destino)]));
        // El destino no tenía fila: se crea.
        Assert.Equal((0m, 3m), (stock[(e.A2, e.Origen)], stock[(e.A2, e.Destino)]));
        Assert.Equal((5m, 5m), (stock[(e.Otro, e.Origen)], stock[(e.Otro, e.Destino)]));
        // CA-002: el total de cada artículo es el mismo.
        foreach (var articulo in new[] { e.A1, e.A2, e.Otro })
            Assert.Equal(antes.Where(x => x.Key.Item1 == articulo).Sum(x => x.Value), stock.Where(x => x.Key.Item1 == articulo).Sum(x => x.Value));
    }

    [PostgreSqlFact]
    public async Task CA004_ElOrigenNoAlcanza_NoEscribeNada()
    {
        await using var fixture = await PostgreSqlPruebas.CrearAsync(_salida);
        var e = await SembrarAsync(fixture);

        Result<RegistrarTransferenciaResponse> r;
        await using (var contexto = fixture.CrearContexto())
            r = await Caso(contexto, e).EjecutarAsync(Pedido(e) with { Lineas = [new(e.A1, 4m), new(e.A2, 3.5m)] });

        Assert.Equal(TipoError.Invalido, r.Tipo);
        Assert.Contains("faltan 0,5", r.Error);
        await using var relectura = fixture.CrearContexto();
        Assert.Equal(0, await relectura.Transferencia.CountAsync());
        Assert.Equal(10m, (await StockAsync(relectura))[(e.A1, e.Origen)]);
    }

    /// <summary>
    /// Entre la validación y la escritura otra operación bajó el origen: el UPDATE condicionado no resta, devuelve
    /// Invalido y la unidad de trabajo descarta también lo que ya había escrito (la primera línea).
    /// </summary>
    [PostgreSqlFact]
    public async Task Repositorio_ElOrigenBajoEntretanto_InvalidoYNoQuedaNada()
    {
        await using var fixture = await PostgreSqlPruebas.CrearAsync(_salida);
        var e = await SembrarAsync(fixture);
        var (menor, mayor) = e.A1 < e.A2 ? (e.A1, e.A2) : (e.A2, e.A1);

        Result<int> r;
        await using (var contexto = fixture.CrearContexto())
        {
            var repo = new TransferenciaRepositorio(contexto);
            var resultado = await new UnidadDeTrabajo(contexto).EjecutarAsync(async ct =>
            {
                var escrita = await repo.RegistrarConEfectosAsync(new LaCentral.UseCases.Entidades.Transferencia
                {
                    SucursalOrigenId = e.Origen, SucursalDestinoId = e.Destino, UsuarioId = e.UsuarioId, Fecha = DateTime.UtcNow,
                    // La de Id mayor pide más de lo que hay (3 en A2 o 10 en A1): la de Id menor ya se movió.
                    Lineas = [new() { ArticuloId = menor, Cantidad = 1m }, new() { ArticuloId = mayor, Cantidad = 50m }]
                }, ct);
                return escrita.IsSuccess ? Result.Success() : Result.Failure(escrita.Tipo, escrita.Error);
            });
            r = resultado.IsSuccess ? Result<int>.Success(0) : Result<int>.Failure(resultado.Tipo, resultado.Error);
        }

        Assert.Equal(TipoError.Invalido, r.Tipo);
        await using var relectura = fixture.CrearContexto();
        Assert.Equal((0, 0), (await relectura.Transferencia.CountAsync(), await relectura.TransferenciaDetalle.CountAsync()));
        var stock = await StockAsync(relectura);
        Assert.Equal((10m, 1m, 3m), (stock[(e.A1, e.Origen)], stock[(e.A1, e.Destino)], stock[(e.A2, e.Origen)]));
        Assert.False(stock.ContainsKey((e.A2, e.Destino)));
    }

    /// <summary>El destino tiene 999.999.999: sumar 1 da justo 10^9, que no entra en NUMERIC(12,3) (22003). Es 400, no 500, y no queda nada.</summary>
    [PostgreSqlFact]
    public async Task ElDestinoNoEntraEnLaColumna_InvalidoYNoQuedaNada()
    {
        await using var fixture = await PostgreSqlPruebas.CrearAsync(_salida);
        var e = await SembrarAsync(fixture);
        await using (var preparar = fixture.CrearContexto())
            await preparar.Stock.Where(s => s.ArticuloId == e.A1 && s.SucursalId == e.Destino)
                .ExecuteUpdateAsync(s => s.SetProperty(x => x.Cantidad, 999_999_999m));

        Result<RegistrarTransferenciaResponse> r;
        await using (var contexto = fixture.CrearContexto())
            r = await Caso(contexto, e).EjecutarAsync(Pedido(e) with { Lineas = [new(e.A1, 1m)] });

        Assert.Equal(TipoError.Invalido, r.Tipo);
        Assert.Contains("máximo", r.Error);
        await using var relectura = fixture.CrearContexto();
        Assert.Equal(0, await relectura.Transferencia.CountAsync());
        var stock = await StockAsync(relectura);
        Assert.Equal((10m, 999_999_999m), (stock[(e.A1, e.Origen)], stock[(e.A1, e.Destino)]));
    }

    [PostgreSqlFact]
    public async Task Atomicidad_FallaElMotorEnElDestinoDeLaSegundaLinea_NoQuedaNada()
    {
        await using var fixture = await PostgreSqlPruebas.CrearAsync(_salida);
        var e = await SembrarAsync(fixture);
        var segunda = Math.Max(e.A1, e.A2);
        await using (var c = fixture.CrearContexto())
            await c.Database.ExecuteSqlRawAsync($"""
                CREATE FUNCTION falla_forzada() RETURNS trigger LANGUAGE plpgsql AS $cuerpo$
                BEGIN
                    IF NEW.articulo_id = {segunda} AND NEW.sucursal_id = {e.Destino} THEN RAISE EXCEPTION 'falla forzada en stock'; END IF;
                    RETURN NEW;
                END $cuerpo$;
                CREATE TRIGGER falla_forzada BEFORE INSERT OR UPDATE ON stock FOR EACH ROW EXECUTE FUNCTION falla_forzada();
                """);
        Dictionary<(int, short), decimal> antes;
        await using (var foto = fixture.CrearContexto())
            antes = await StockAsync(foto);

        await using (var contexto = fixture.CrearContexto())
        {
            var error = await Assert.ThrowsAnyAsync<Exception>(() => Caso(contexto, e).EjecutarAsync(Pedido(e)));
            Assert.Contains("falla forzada en stock", error.ToString());
        }

        await using var relectura = fixture.CrearContexto();
        Assert.Equal(0, await relectura.Transferencia.CountAsync());
        Assert.Equal(antes, await StockAsync(relectura));
    }

    /// <summary>
    /// Dos transferencias opuestas (A→B y B→A) del mismo artículo no se trancan (40P01): las filas de stock se toman
    /// siempre en orden (artículo, sucursal). Un trigger anota el orden real.
    /// </summary>
    [PostgreSqlFact]
    public async Task Stock_SeTocaEnOrdenDeArticuloYSucursal_EnLosDosSentidos()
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
        var (bajo, alto) = e.Origen < e.Destino ? (e.Origen, e.Destino) : (e.Destino, e.Origen);

        await using (var contexto = fixture.CrearContexto())
            Assert.True((await Caso(contexto, e).EjecutarAsync(new(alto, bajo, [new(e.A1, 1m)]))).IsSuccess);
        // Dos artículos, pedidos al revés y desde la sucursal baja a la alta: el orden sigue siendo (artículo, sucursal).
        await using (var contexto = fixture.CrearContexto())
            Assert.True((await Caso(contexto, e).EjecutarAsync(new(bajo, alto, [new(Math.Max(e.A1, e.A2), 1m), new(Math.Min(e.A1, e.A2), 1m)]))).IsSuccess);

        await using var relectura = fixture.CrearContexto();
        var anotado = await relectura.Database.SqlQueryRaw<string>(
            "SELECT articulo_id::text || '-' || sucursal_id::text AS \"Value\" FROM orden_stock ORDER BY n").ToListAsync();
        // Un upsert dispara BEFORE INSERT y BEFORE UPDATE sobre la misma fila: dos anotaciones seguidas cuentan una vez.
        var orden = new List<string>();
        foreach (var x in anotado) if (orden.LastOrDefault() != x) orden.Add(x);
        var (menor, mayor) = (Math.Min(e.A1, e.A2), Math.Max(e.A1, e.A2));
        Assert.Equal(new[]
        {
            $"{e.A1}-{bajo}", $"{e.A1}-{alto}",
            $"{menor}-{bajo}", $"{menor}-{alto}", $"{mayor}-{bajo}", $"{mayor}-{alto}"
        }, orden);
    }

    [PostgreSqlFact]
    public async Task Repositorio_Lecturas()
    {
        await using var fixture = await PostgreSqlPruebas.CrearAsync(_salida);
        var e = await SembrarAsync(fixture);
        await using var contexto = fixture.CrearContexto();
        await contexto.Articulo.Where(a => a.Id == e.Otro).ExecuteUpdateAsync(s => s
            .SetProperty(a => a.Activo, false).SetProperty(a => a.MotivoBaja, "x").SetProperty(a => a.FechaBaja, DateTime.UtcNow));
        var repo = new TransferenciaRepositorio(contexto);

        var sucursales = await repo.ObtenerSucursalesAsync();
        var articulos = await repo.ObtenerArticulosAsync([e.A1, e.Otro, -1]);
        var existencias = await repo.ObtenerExistenciasAsync(e.Destino, [e.A1, e.A2]);

        Assert.Equal(await contexto.Sucursal.CountAsync(), sucursales.Count);
        Assert.Equal(await contexto.Sucursal.Where(s => s.Id == e.Origen).Select(s => s.Nombre).SingleAsync(), sucursales[e.Origen]);
        Assert.Equal(new Dictionary<int, (string, bool)> { [e.A1] = ("TRF-1", true), [e.Otro] = ("TRF-3", false) }, articulos);
        Assert.Equal(new Dictionary<int, decimal> { [e.A1] = 1m }, existencias);
    }
}
