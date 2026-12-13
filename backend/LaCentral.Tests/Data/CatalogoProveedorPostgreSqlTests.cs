using System.Globalization;
using System.Text.RegularExpressions;
using LaCentral.Data.Models;
using LaCentral.Tests.Infraestructura;
using Microsoft.EntityFrameworkCore;
using Npgsql;
using Xunit.Abstractions;

namespace LaCentral.Tests.Data;

/// <summary>
/// HU-CMP-08 (055 v2.0, D-S7-01): n8n escribe el catálogo de cada proveedor directo en la base, con las sentencias de
/// <c>docs/sprint07/CONTRATO-N8N.md</c>. Este test las lee de ahí, tal cual, y las corre como n8n: una sentencia por
/// nodo y los parámetros como texto. Cada resultado se relee con un contexto nuevo.
/// </summary>
[Trait("Base", "PostgreSQL")]
public class CatalogoProveedorPostgreSqlTests
{
    private readonly ITestOutputHelper _salida;
    public CatalogoProveedorPostgreSqlTests(ITestOutputHelper salida) => _salida = salida;

    [Fact]
    public void Contrato_TieneLasOchoSentencias_CadaUnaEnUnaSolaLinea()
    {
        var sentencias = N8n.Contrato();
        Assert.Equal(new[] { "a", "b", "c", "d", "e", "f", "g", "h" }, sentencias.Keys.Order().ToArray());
        Assert.All(sentencias.Values, sql => Assert.DoesNotContain('\n', sql));
    }

    [PostgreSqlFact]
    public async Task CA001_Reingestar_NoDuplica_ActualizaElRenglonYSuHistorial_YConservaLaVinculacion()
    {
        await using var fixture = await PostgreSqlPruebas.CrearAsync(_salida);
        var proveedorId = await CrearProveedorAsync(fixture, "SCR-1");
        int articuloId;
        await using (var setup = fixture.CrearContexto())
        {
            var articulo = new Articulo { CodigoInterno = "SCR-ART-1", Nombre = "Pastilla de freno", Activo = true };
            setup.Articulo.Add(articulo);
            setup.ArticuloCodigoAlternativo.Add(new ArticuloCodigoAlternativo { Articulo = articulo, ProveedorId = proveedorId, Codigo = "C 000100 14 E" });
            await setup.SaveChangesAsync();
            articuloId = articulo.Id;
        }

        await using var n8n = await N8n.ConectarAsync(fixture);
        var primera = await n8n.AbrirAsync(proveedorId);
        // La primera trae lo que Expoyer no informa (código de barras, cantidad, alícuota); la segunda no: tiene que quedar NULL.
        var conTodo = Producto.Expoyer(" C 000100 14 E ", 100m, "Pastilla delantera") with { CodigoBarras = "7790100", Stock = "3", AlicuotaIva = "10.5" };
        await n8n.ProductoAsync(primera, conTodo);
        await n8n.ProductoAsync(primera, Producto.Expoyer("C 000100 14 E", 101m, "Pastilla delantera")   // repetido en la corrida
            with { CodigoBarras = "7790100", Stock = "5", AlicuotaIva = "10.5", EstadoStock = "A_CONFIRMAR" });
        await n8n.CerrarAsync(primera, "SUCCESS");
        DateTime lecturaPrimera;
        await using (var intermedia = fixture.CrearContexto())
        {
            var leido = await intermedia.ProveedorArticulo.SingleAsync(p => p.ProveedorId == proveedorId);
            Assert.Equal(("7790100", (decimal?)5m, (decimal?)10.5m), (leido.CodigoBarras, leido.Stock, leido.AlicuotaIva));
            lecturaPrimera = leido.UltimaLectura;
        }
        var segunda = await n8n.AbrirAsync(proveedorId);
        var ultimo = Producto.Expoyer("C 000100 14 E", 120m, "  Pastilla delantera cerámica ") with { EstadoStock = "NO_HAY", Activo = "false" };
        await n8n.ProductoAsync(segunda, ultimo);
        await n8n.CerrarAsync(segunda, "SUCCESS");

        await using var lectura = fixture.CrearContexto();
        var r = Assert.Single(await lectura.ProveedorArticulo.Where(p => p.ProveedorId == proveedorId).ToListAsync());
        Assert.Equal(("C 000100 14 E", "ext-120", (string?)null, "N-120 / M-120", "Pastilla delantera cerámica", "Desc 120", "EJE: 120", "Marca 120", "Rubro 120"),
            (r.Codigo, r.IdExterno, r.CodigoBarras, r.NumeroOriginal, r.Nombre, r.Descripcion, r.DetalleTecnico, r.Marca, r.Rubro));
        Assert.Equal(((decimal?)300m, (decimal?)120m, (decimal?)114m, "NO_HAY", (decimal?)null, (decimal?)null),
            (r.PrecioLista, r.PrecioNeto, r.PrecioPagoAnticipado, r.EstadoStock, r.Stock, r.AlicuotaIva));
        Assert.Equal(("https://img/120.jpg", new DateTime(2026, 11, 9, 0, 0, 0, DateTimeKind.Utc), false, false, segunda),
            (r.UrlImagen, r.FechaOrigen!.Value, r.Activo, r.Vencido, r.UltimaCorridaId));
        Assert.True(r.UltimaLectura > lecturaPrimera, "La reingesta tiene que actualizar la última lectura.");
        var historial = await lectura.ProveedorArticuloHistorial.Where(h => h.ProveedorArticuloId == r.Id).OrderBy(h => h.CorridaId)
            .Select(h => new { h.CorridaId, h.PrecioLista, h.PrecioNeto, h.PrecioPagoAnticipado, h.EstadoStock, h.Stock }).ToListAsync();
        Assert.Equal(new (int, decimal?, decimal?, decimal?, string?, decimal?)[]
            { (primera, 252.5m, 101m, 95.95m, "A_CONFIRMAR", 5m), (segunda, 300m, 120m, 114m, "NO_HAY", null) },
            historial.Select(h => (h.CorridaId, h.PrecioLista, h.PrecioNeto, h.PrecioPagoAnticipado, h.EstadoStock, h.Stock)).ToArray());
        // La vinculación es por proveedor y código: sigue encontrando el artículo propio.
        Assert.Equal(articuloId, await lectura.ArticuloCodigoAlternativo
            .Where(v => v.ProveedorId == r.ProveedorId && v.Codigo == r.Codigo).Select(v => v.ArticuloId).SingleAsync());
    }

    [PostgreSqlFact]
    public async Task CA001_LoQueNoSeInforma_QuedaNull_YLaCantidadYLaAlicuotaSeGuardanCuandoVienen()
    {
        await using var fixture = await PostgreSqlPruebas.CrearAsync(_salida);
        var proveedorId = await CrearProveedorAsync(fixture, "SCR-1B");
        await using var n8n = await N8n.ConectarAsync(fixture);
        var corrida = await n8n.AbrirAsync(proveedorId);
        await n8n.ProductoAsync(corrida, new Producto("MIN-1", "Mínimo"));
        await n8n.ProductoAsync(corrida, new Producto("CON-1", "Con cantidad") { Stock = "7.5", AlicuotaIva = "10.5", CodigoBarras = "7790001" });
        await n8n.CerrarAsync(corrida, "SUCCESS");

        await using var lectura = fixture.CrearContexto();
        var filas = await lectura.ProveedorArticulo.Where(p => p.ProveedorId == proveedorId).OrderBy(p => p.Codigo).ToListAsync();
        Assert.Equal(new (string, decimal?, decimal?, string?, decimal?, string?, bool)[]
            { ("CON-1", 7.5m, 10.5m, "7790001", null, null, true), ("MIN-1", null, null, null, null, null, true) },
            filas.Select(f => (f.Codigo, f.Stock, f.AlicuotaIva, f.CodigoBarras, f.PrecioNeto, f.EstadoStock, f.Activo)).ToArray());
    }

    [PostgreSqlFact]
    public async Task CA002_CadaCorridaQuedaRegistrada_ConSuEstadoSuTotalYSusItems_YDosNoSePisan()
    {
        await using var fixture = await PostgreSqlPruebas.CrearAsync(_salida);
        var proveedorId = await CrearProveedorAsync(fixture, "SCR-2");
        await using var n8n = await N8n.ConectarAsync(fixture);

        var exitosa = await n8n.AbrirAsync(proveedorId, "ejec-41");
        var pisada = await Assert.ThrowsAsync<PostgresException>(() => n8n.AbrirAsync(proveedorId, "ejec-42"));
        Assert.Equal(("23505", "ux_scrape_corrida_en_curso"), (pisada.SqlState, pisada.ConstraintName));
        Assert.Equal(exitosa, await n8n.EscalarAsync("g", exitosa, 2));
        var a = await n8n.ProductoAsync(exitosa, Producto.Expoyer("A", 10m));
        await n8n.ProductoAsync(exitosa, Producto.Expoyer("B", 20m));
        Assert.Equal((exitosa, 2), await n8n.CerrarAsync(exitosa, "SUCCESS"));
        // Cerrada: no cambia ni recibe nada.
        Assert.Null(await n8n.FilaAsync("d", exitosa, "FAILED", "tarde"));
        Assert.Null(await n8n.EscalarAsync("g", exitosa, 99));
        Assert.Null(await n8n.EscalarAsync("b", Producto.Expoyer("C", 30m).Parametros(exitosa)));
        Assert.Null(await n8n.EscalarAsync("c", exitosa, a));

        var fallida = await n8n.AbrirAsync(proveedorId, "");            // sin id de ejecución: queda NULL
        await n8n.ProductoAsync(fallida, Producto.Expoyer("A", 11m));
        Assert.Equal((fallida, 1), await n8n.CerrarAsync(fallida, "FAILED", "login rechazado"));

        await using var lectura = fixture.CrearContexto();
        var corridas = await lectura.ScrapeCorrida.Where(c => c.ProveedorId == proveedorId).OrderBy(c => c.Id).ToListAsync();
        Assert.Equal(new (int, string, string?, int?, int?, string?)[] { (exitosa, "SUCCESS", "ejec-41", 2, 2, null), (fallida, "FAILED", null, null, 1, "login rechazado") },
            corridas.Select(c => (c.Id, c.Estado, c.EjecucionN8n, c.TotalInformado, c.CantidadItems, c.MensajeError)).ToArray());
        Assert.All(corridas, c => Assert.True(c.Fin >= c.Inicio));
        Assert.False(await lectura.ProveedorArticulo.AnyAsync(p => p.Codigo == "C"));
        Assert.Equal(new[] { 10m }, await lectura.ProveedorArticuloHistorial.Where(h => h.CorridaId == exitosa && h.ProveedorArticuloId == a)
            .Select(h => h.PrecioNeto!.Value).ToArrayAsync());
    }

    [PostgreSqlFact]
    public async Task CA002_ElHistorial_SoloSeEscribeParaUnRenglonQueLeyoEsaCorrida()
    {
        await using var fixture = await PostgreSqlPruebas.CrearAsync(_salida);
        var proveedorId = await CrearProveedorAsync(fixture, "SCR-2B");
        var otroId = await CrearProveedorAsync(fixture, "SCR-2C");
        await using var n8n = await N8n.ConectarAsync(fixture);
        var vieja = await n8n.AbrirAsync(proveedorId);
        var noLeido = await n8n.ProductoAsync(vieja, Producto.Expoyer("V", 10m));
        await n8n.CerrarAsync(vieja, "SUCCESS");
        var delOtro = await n8n.AbrirAsync(otroId);
        var ajeno = await n8n.ProductoAsync(delOtro, Producto.Expoyer("Z", 10m));
        var nueva = await n8n.AbrirAsync(proveedorId);
        var leido = await n8n.ProductoAsync(nueva, Producto.Expoyer("L", 20m)); // la corrida sí leyó otro renglón

        Assert.Null(await n8n.EscalarAsync("c", nueva, noLeido)); // no lo leyó esta corrida
        Assert.Null(await n8n.EscalarAsync("c", nueva, ajeno));   // es de otro proveedor

        await using var lectura = fixture.CrearContexto();
        Assert.Equal(new[] { leido }, await lectura.ProveedorArticuloHistorial.Where(h => h.CorridaId == nueva)
            .Select(h => h.ProveedorArticuloId).ToArrayAsync());
    }

    [PostgreSqlFact]
    public async Task CA003_LoQueNoVino_QuedaVencidoSinBorrarse_SoloTrasUnaCorridaExitosa_YVuelveSiReaparece()
    {
        await using var fixture = await PostgreSqlPruebas.CrearAsync(_salida);
        var proveedorId = await CrearProveedorAsync(fixture, "SCR-3");
        var otroId = await CrearProveedorAsync(fixture, "SCR-3B");
        await using var n8n = await N8n.ConectarAsync(fixture);

        var vencidos = new List<long>();
        async Task<int> Corrida(int proveedor, string estado, params string[] codigos)
        {
            var id = await n8n.AbrirAsync(proveedor);
            foreach (var codigo in codigos) await n8n.ProductoAsync(id, Producto.Expoyer(codigo, 50m));
            vencidos.Add(await n8n.VencerAsync(id)); // antes de cerrar: no vence nada
            await n8n.CerrarAsync(id, estado);
            vencidos.Add(await n8n.VencerAsync(id));
            return id;
        }
        async Task<Dictionary<string, bool>> Vencidos()
        {
            await using var lectura = fixture.CrearContexto();
            return await lectura.ProveedorArticulo.OrderBy(p => p.Codigo).ToDictionaryAsync(p => p.Codigo, p => p.Vencido);
        }

        await Corrida(proveedorId, "SUCCESS", "A", "B");
        await Corrida(otroId, "SUCCESS", "Z");
        await Corrida(proveedorId, "FAILED", "A");
        await Corrida(proveedorId, "SUCCESS");                         // sin ítems: no vence nada
        Assert.Equal(new Dictionary<string, bool> { ["A"] = false, ["B"] = false, ["Z"] = false }, await Vencidos());

        var sinB = await Corrida(proveedorId, "SUCCESS", "A");
        Assert.Equal(new Dictionary<string, bool> { ["A"] = false, ["B"] = true, ["Z"] = false }, await Vencidos());
        await using (var lectura = fixture.CrearContexto())
        {
            var b = await lectura.ProveedorArticulo.SingleAsync(p => p.Codigo == "B");
            Assert.Equal((1, true), (await lectura.ProveedorArticuloHistorial.CountAsync(h => h.ProveedorArticuloId == b.Id), b.Activo));
            Assert.NotEqual(sinB, b.UltimaCorridaId);
        }
        await Corrida(proveedorId, "SUCCESS", "A");                    // B ya estaba vencido: no se cuenta otra vez
        await Corrida(proveedorId, "SUCCESS", "A", "B");
        Assert.Equal(new Dictionary<string, bool> { ["A"] = false, ["B"] = false, ["Z"] = false }, await Vencidos());
        Assert.Equal(new long[] { 0, 0, 0, 0, 0, 0, 0, 0, 0, 1, 0, 0, 0, 0 }, vencidos.ToArray());
    }

    [PostgreSqlFact]
    public async Task CA003_ElVencimientoDeUnaCorridaVieja_NoVenceLoQueLeyoUnaMasNueva()
    {
        // auditor-persistencia: e) de la corrida N llega tarde (reintento tras un corte, o a mano) con la N+1 ya leyendo.
        await using var fixture = await PostgreSqlPruebas.CrearAsync(_salida);
        var proveedorId = await CrearProveedorAsync(fixture, "SCR-3C");
        await using var n8n = await N8n.ConectarAsync(fixture);
        var vieja = await n8n.AbrirAsync(proveedorId);
        await n8n.ProductoAsync(vieja, Producto.Expoyer("A", 50m));
        await n8n.CerrarAsync(vieja, "SUCCESS");
        var nueva = await n8n.AbrirAsync(proveedorId);
        await n8n.ProductoAsync(nueva, Producto.Expoyer("A", 60m));

        Assert.Equal(0L, await n8n.VencerAsync(vieja));

        await using var lectura = fixture.CrearContexto();
        var a = await lectura.ProveedorArticulo.SingleAsync(p => p.ProveedorId == proveedorId);
        Assert.Equal((false, nueva), (a.Vencido, a.UltimaCorridaId));
    }

    /// <summary>
    /// Una ejecución de n8n que se corta (error de un nodo, reinicio, cancelación) deja su corrida en RUNNING, y la
    /// siguiente no puede abrir otra (ux_scrape_corrida_en_curso, 23505). h), antes de a), cierra en FAILED la RUNNING
    /// de ese proveedor que lleva más de 6 horas, con lo que alcanzó a registrar. Una más nueva no la toca: puede seguir viva.
    /// </summary>
    [PostgreSqlFact]
    public async Task CorridaColgada_DeMasDeSeisHoras_SeCierraEnFailed_YDejaAbrirOtra_UnaRecienteNo()
    {
        await using var fixture = await PostgreSqlPruebas.CrearAsync(_salida);
        var colgadoId = await CrearProveedorAsync(fixture, "SCR-H1");
        var vivoId = await CrearProveedorAsync(fixture, "SCR-H2");
        var otroColgadoId = await CrearProveedorAsync(fixture, "SCR-H4");
        await using var n8n = await N8n.ConectarAsync(fixture);
        // Una corrida vieja ya cerrada del mismo proveedor: h) no la toca.
        var cerrada = await n8n.AbrirAsync(colgadoId, "ejec-vieja");
        await n8n.CerrarAsync(cerrada, "SUCCESS");
        await n8n.EjecutarAsync("UPDATE scrape_corrida SET inicio = now() - interval '2 days', fin = now() - interval '2 days' WHERE id = $1", cerrada);
        // Otro proveedor también colgado: h) de un proveedor no cierra la de otro.
        var otraColgada = await n8n.AbrirAsync(otroColgadoId, "ejec-otro");
        await n8n.EjecutarAsync("UPDATE scrape_corrida SET inicio = now() - interval '7 hours' WHERE id = $1", otraColgada);
        var colgada = await n8n.AbrirAsync(colgadoId, "ejec-cortada");
        await n8n.ProductoAsync(colgada, Producto.Expoyer("H-1", 10m));
        await n8n.EjecutarAsync("UPDATE scrape_corrida SET inicio = now() - interval '7 hours' WHERE id = $1", colgada);
        await n8n.EjecutarAsync("UPDATE proveedor_articulo_historial SET fecha_lectura = now() - interval '7 hours' WHERE corrida_id = $1", colgada);
        var viva = await n8n.AbrirAsync(vivoId, "ejec-viva");
        await n8n.EjecutarAsync("UPDATE scrape_corrida SET inicio = now() - interval '5 hours' WHERE id = $1", viva);

        Assert.Equal(1L, await n8n.EscalarAsync("h", colgadoId));
        Assert.Equal(0L, await n8n.EscalarAsync("h", vivoId));
        var nueva = await n8n.AbrirAsync(colgadoId, "ejec-nueva");
        var pg = await Assert.ThrowsAsync<PostgresException>(() => n8n.AbrirAsync(vivoId, "ejec-otra"));
        Assert.Equal(("23505", "ux_scrape_corrida_en_curso"), (pg.SqlState, pg.ConstraintName));

        await using var lectura = fixture.CrearContexto();
        var corridas = await lectura.ScrapeCorrida.Where(c => c.ProveedorId == colgadoId || c.ProveedorId == vivoId || c.ProveedorId == otroColgadoId)
            .OrderBy(c => c.Id).ToListAsync();
        Assert.Equal(new (int, string, bool, int?, string?)[]
            {
                (cerrada, "SUCCESS", true, 0, null), (otraColgada, "RUNNING", false, null, null),
                (colgada, "FAILED", true, 1, "Quedó en RUNNING más de 6 horas: la ejecución de n8n ejec-cortada se cortó sin cerrarla. La cerró la siguiente."),
                (viva, "RUNNING", false, null, null), (nueva, "RUNNING", false, null, null),
            },
            corridas.Select(c => (c.Id, c.Estado, c.Fin != null, c.CantidadItems, c.MensajeError)).ToArray());
        Assert.True(corridas[0].Fin < DateTime.UtcNow.AddDays(-1), "h) no puede reescribir el cierre de una corrida ya cerrada.");
    }

    /// <summary>
    /// Un catálogo grande o un portal lento pueden tener una corrida viva más de 6 horas. Si sigue registrando
    /// (historial de hace menos de 30 minutos), h) no la cierra: cerrarla dejaría a la ejecución viva escribiendo en el vacío.
    /// </summary>
    [PostgreSqlFact]
    public async Task CorridaDeMasDeSeisHoras_QueSigueRegistrando_NoSeCierra()
    {
        await using var fixture = await PostgreSqlPruebas.CrearAsync(_salida);
        var proveedorId = await CrearProveedorAsync(fixture, "SCR-H3");
        await using var n8n = await N8n.ConectarAsync(fixture);
        var larga = await n8n.AbrirAsync(proveedorId, "ejec-larga");
        await n8n.ProductoAsync(larga, Producto.Expoyer("H-3", 10m));
        await n8n.EjecutarAsync("UPDATE scrape_corrida SET inicio = now() - interval '7 hours' WHERE id = $1", larga);
        await n8n.EjecutarAsync("UPDATE proveedor_articulo_historial SET fecha_lectura = now() - interval '10 minutes' WHERE corrida_id = $1", larga);

        Assert.Equal(0L, await n8n.EscalarAsync("h", proveedorId));

        await n8n.EjecutarAsync("UPDATE proveedor_articulo_historial SET fecha_lectura = now() - interval '40 minutes' WHERE corrida_id = $1", larga);
        // Lo que registra otro proveedor ahora mismo no la mantiene viva: la ventana es de esa corrida.
        var otroId = await CrearProveedorAsync(fixture, "SCR-H5");
        await n8n.ProductoAsync(await n8n.AbrirAsync(otroId, "ejec-otro"), Producto.Expoyer("H-5", 10m));
        Assert.Equal(1L, await n8n.EscalarAsync("h", proveedorId));
        await using var lectura = fixture.CrearContexto();
        Assert.Equal("FAILED", (await lectura.ScrapeCorrida.SingleAsync(c => c.Id == larga)).Estado);
    }

    [PostgreSqlFact]
    public async Task CA004_ProveedorDadoDeBaja_SeRechaza_SinAbrirCorrida()
    {
        await using var fixture = await PostgreSqlPruebas.CrearAsync(_salida);
        var bajaId = await CrearProveedorAsync(fixture, "SCR-4", activo: false);
        var activoId = await CrearProveedorAsync(fixture, "SCR-4B");
        await using var n8n = await N8n.ConectarAsync(fixture);

        Assert.Null(await n8n.EscalarAsync("f", bajaId));
        Assert.Null(await n8n.EscalarAsync("a", bajaId, "ejec-1"));
        Assert.Equal(activoId, await n8n.EscalarAsync("f", activoId));
        Assert.NotNull(await n8n.EscalarAsync("a", activoId, "ejec-2"));

        await using var lectura = fixture.CrearContexto();
        Assert.False(await lectura.ScrapeCorrida.AnyAsync(c => c.ProveedorId == bajaId));
    }

    [PostgreSqlFact]
    public async Task LaBase_NoDejaMezclarUnRenglonConLaCorridaDeOtroProveedor()
    {
        await using var fixture = await PostgreSqlPruebas.CrearAsync(_salida);
        var proveedorId = await CrearProveedorAsync(fixture, "SCR-5");
        var otroId = await CrearProveedorAsync(fixture, "SCR-5B");
        await using var n8n = await N8n.ConectarAsync(fixture);
        var corridaDelOtro = await n8n.AbrirAsync(otroId);

        var error = await Assert.ThrowsAsync<PostgresException>(() => n8n.EjecutarAsync(
            "INSERT INTO proveedor_articulo (proveedor_id, codigo, nombre, ultima_corrida_id) VALUES ($1, 'M-1', 'Mezcla', $2)",
            proveedorId, corridaDelOtro));
        Assert.Equal(("23503", "proveedor_articulo_corrida_mismo_proveedor"), (error.SqlState, error.ConstraintName));
    }

    /// <summary>
    /// 034 v1.1 (D-S7-34): b) guarda la URL del artículo en el portal ($20). Una que no es http/https se guarda NULL
    /// y el renglón entra igual, con su precio: una URL rota no puede costar el dato de precio. Un upsert sin URL la vacía.
    /// </summary>
    [PostgreSqlFact]
    public async Task CA004_034_LaUrlDelArticulo_SeGuarda_LaInvalidaQuedaNull_YUnUpsertSinUrlLaVacia()
    {
        await using var fixture = await PostgreSqlPruebas.CrearAsync(_salida);
        var proveedorId = await CrearProveedorAsync(fixture, "SCR-URL");
        await using var n8n = await N8n.ConectarAsync(fixture);
        var primera = await n8n.AbrirAsync(proveedorId);
        await n8n.ProductoAsync(primera, Producto.Expoyer("A-1", 100m) with { UrlProducto = "  HTTPS://expoyer.example/p/100 " });
        await n8n.ProductoAsync(primera, Producto.Expoyer("B-1", 101m) with { UrlProducto = "/p/relativa" });
        await n8n.ProductoAsync(primera, Producto.Expoyer("C-1", 102m) with { UrlProducto = "javascript:alert(1)" });
        await n8n.ProductoAsync(primera, Producto.Expoyer("D-1", 103m) with { UrlProducto = "" });
        // Más larga que la columna (1000): sin el tope, el VARCHAR rechaza el renglón entero (22001) y se pierde el precio.
        await n8n.ProductoAsync(primera, Producto.Expoyer("E-1", 104m) with { UrlProducto = "https://expoyer.example/p?q=" + new string('x', 1000) });
        // Justo en el tope de la columna: entra.
        var mil = "https://expoyer.example/p?q=" + new string('y', 1000 - "https://expoyer.example/p?q=".Length);
        await n8n.ProductoAsync(primera, Producto.Expoyer("E-2", 108m) with { UrlProducto = mil });
        // Uno más que el tope: NULL, y el renglón entra igual.
        await n8n.ProductoAsync(primera, Producto.Expoyer("E-3", 109m) with { UrlProducto = mil + "y" });
        // Un salto de línea o un tab en los extremos se recortan; un espacio en el medio no es una URL.
        await n8n.ProductoAsync(primera, Producto.Expoyer("F-1", 105m) with { UrlProducto = "https://expoyer.example/p/105\r\n" });
        await n8n.ProductoAsync(primera, Producto.Expoyer("G-1", 106m) with { UrlProducto = "\n\thttps://expoyer.example/p/106" });
        await n8n.ProductoAsync(primera, Producto.Expoyer("H-1", 107m) with { UrlProducto = "https://expoyer.example/p 107" });
        await n8n.CerrarAsync(primera, "SUCCESS");

        Assert.Equal(new (string, string?, decimal?)[]
            {
                ("A-1", "HTTPS://expoyer.example/p/100", 100m), ("B-1", null, 101m), ("C-1", null, 102m), ("D-1", null, 103m),
                ("E-1", null, 104m), ("E-2", mil, 108m), ("E-3", null, 109m), ("F-1", "https://expoyer.example/p/105", 105m), ("G-1", "https://expoyer.example/p/106", 106m),
                ("H-1", null, 107m),
            }, await UrlsAsync(fixture, proveedorId));

        var segunda = await n8n.AbrirAsync(proveedorId);
        await n8n.ProductoAsync(segunda, Producto.Expoyer("A-1", 110m) with { UrlProducto = "" });
        await n8n.ProductoAsync(segunda, Producto.Expoyer("D-1", 113m));
        await n8n.CerrarAsync(segunda, "SUCCESS");

        var despues = await UrlsAsync(fixture, proveedorId);
        Assert.Equal(("A-1", (string?)null, (decimal?)110m), despues[0]);
        Assert.Equal(("D-1", "https://expoyer.example/p/113", (decimal?)113m), despues.Single(f => f.Item1 == "D-1"));
    }

    /// <summary>Relee con una conexión nueva, por SQL: la URL del artículo, por código.</summary>
    private static async Task<(string, string?, decimal?)[]> UrlsAsync(PostgreSqlPruebas fixture, int proveedorId)
    {
        await using var conexion = new NpgsqlConnection(fixture.ConexionAislada);
        await conexion.OpenAsync();
        await using var comando = new NpgsqlCommand(
            "SELECT codigo, url_producto, precio_neto FROM proveedor_articulo WHERE proveedor_id = $1 ORDER BY codigo", conexion);
        comando.Parameters.Add(new NpgsqlParameter { Value = proveedorId });
        await using var lector = await comando.ExecuteReaderAsync();
        var filas = new List<(string, string?, decimal?)>();
        while (await lector.ReadAsync())
            filas.Add((lector.GetString(0), lector.IsDBNull(1) ? null : lector.GetString(1), lector.IsDBNull(2) ? null : lector.GetDecimal(2)));
        return filas.ToArray();
    }

    private static async Task<int> CrearProveedorAsync(PostgreSqlPruebas fixture, string codigo, bool activo = true)
    {
        await using var setup = fixture.CrearContexto();
        var proveedor = new Proveedor { Codigo = codigo, RazonSocial = "Proveedor " + codigo, Activo = activo };
        if (!activo) { proveedor.MotivoBaja = "Dejó de vender"; proveedor.FechaBaja = DateTime.UtcNow; }
        setup.Proveedor.Add(proveedor);
        await setup.SaveChangesAsync();
        return proveedor.Id;
    }

    /// <summary>Un producto como lo arma el workflow: todo texto, vacío = desconocido.</summary>
    private sealed record Producto(string Codigo, string Nombre)
    {
        public string IdExterno { get; init; } = "";
        public string CodigoBarras { get; init; } = "";
        public string NumeroOriginal { get; init; } = "";
        public string Descripcion { get; init; } = "";
        public string DetalleTecnico { get; init; } = "";
        public string Marca { get; init; } = "";
        public string Rubro { get; init; } = "";
        public string PrecioLista { get; init; } = "";
        public string PrecioNeto { get; init; } = "";
        public string PrecioPagoAnticipado { get; init; } = "";
        public string EstadoStock { get; init; } = "";
        public string Stock { get; init; } = "";
        public string AlicuotaIva { get; init; } = "";
        public string UrlImagen { get; init; } = "";
        public string FechaOrigen { get; init; } = "";
        public string Activo { get; init; } = "";
        public string UrlProducto { get; init; } = "";

        /// <summary>Como viene de Expoyer: sin cantidad ni alícuota, y cada campo cambia con el neto (así se nota una columna que el upsert no actualice).</summary>
        public static Producto Expoyer(string codigo, decimal neto, string? nombre = null)
        {
            var v = ((int)neto).ToString(CultureInfo.InvariantCulture);
            static string N(decimal d) => d.ToString(CultureInfo.InvariantCulture);
            return new Producto(codigo, nombre ?? "Renglón " + codigo)
            {
                IdExterno = "ext-" + v, NumeroOriginal = $"N-{v} / M-{v}", Descripcion = "Desc " + v, DetalleTecnico = "EJE: " + v,
                Marca = "Marca " + v, Rubro = "Rubro " + v, PrecioLista = N(neto * 2.5m), PrecioNeto = N(neto),
                PrecioPagoAnticipado = N(neto * 0.95m), EstadoStock = "HAY", UrlImagen = $"https://img/{v}.jpg",
                UrlProducto = $"https://expoyer.example/p/{v}",
                FechaOrigen = new DateTime(2026, 11, 1, 0, 0, 0, DateTimeKind.Utc).AddDays((int)neto % 28).ToString("O"),
            };
        }

        public object?[] Parametros(int corrida) => new object?[] { corrida, Codigo, IdExterno, CodigoBarras, NumeroOriginal,
            Nombre, Descripcion, DetalleTecnico, Marca, Rubro, PrecioLista, PrecioNeto, PrecioPagoAnticipado, EstadoStock,
            Stock, AlicuotaIva, UrlImagen, FechaOrigen, Activo, UrlProducto };
    }

    /// <summary>Lo que hace un workflow de n8n: las sentencias del contrato, con parámetros posicionales en texto.</summary>
    private sealed class N8n : IAsyncDisposable
    {
        private static readonly Lazy<Dictionary<string, string>> Sentencias = new(LeerContrato);
        private readonly LaCentralDbContext _contexto;
        private readonly NpgsqlConnection _conexion;
        private N8n(LaCentralDbContext contexto) { _contexto = contexto; _conexion = (NpgsqlConnection)contexto.Database.GetDbConnection(); }

        public static Dictionary<string, string> Contrato() => Sentencias.Value;

        public static async Task<N8n> ConectarAsync(PostgreSqlPruebas fixture)
        {
            var n8n = new N8n(fixture.CrearContexto());
            await n8n._conexion.OpenAsync();
            return n8n;
        }

        public async Task<int> AbrirAsync(int proveedorId, string ejecucion = "ejec")
            => (int)(await EscalarAsync("a", proveedorId, ejecucion) ?? throw new Xunit.Sdk.XunitException("a) no devolvió la corrida."));

        /// <summary>b) y después c) con el id que devolvió b), como el workflow.</summary>
        public async Task<int> ProductoAsync(int corrida, Producto producto)
        {
            var id = (int)(await EscalarAsync("b", producto.Parametros(corrida)) ?? throw new Xunit.Sdk.XunitException("b) no devolvió el renglón."));
            if (await EscalarAsync("c", corrida, id) is null) throw new Xunit.Sdk.XunitException("c) no registró el historial.");
            return id;
        }

        public async Task<(int, int)> CerrarAsync(int corrida, string estado, string mensaje = "")
            => await FilaAsync("d", corrida, estado, mensaje) ?? throw new Xunit.Sdk.XunitException("d) no devolvió la corrida.");

        public async Task<long> VencerAsync(int corrida) => (long)(await EscalarAsync("e", corrida))!;

        public async Task<(int, int)?> FilaAsync(string sentencia, params object?[] valores)
        {
            await using var comando = Comando(Contrato()[sentencia], valores, comoTexto: true);
            await using var lector = await comando.ExecuteReaderAsync();
            return await lector.ReadAsync() && !lector.IsDBNull(0) ? (lector.GetInt32(0), lector.GetInt32(1)) : null;
        }

        public async Task<object?> EscalarAsync(string sentencia, params object?[] valores)
        {
            await using var comando = Comando(Contrato()[sentencia], valores, comoTexto: true);
            var resultado = await comando.ExecuteScalarAsync();
            return resultado is DBNull ? null : resultado;
        }

        public async Task EjecutarAsync(string sql, params object?[] valores)
        {
            await using var comando = Comando(sql, valores, comoTexto: false);
            await comando.ExecuteNonQueryAsync();
        }

        // n8n manda los parámetros como texto.
        private NpgsqlCommand Comando(string sql, object?[] valores, bool comoTexto)
        {
            var comando = new NpgsqlCommand(sql, _conexion);
            foreach (var valor in valores)
                comando.Parameters.Add(new NpgsqlParameter
                {
                    Value = valor is null ? DBNull.Value : comoTexto ? Convert.ToString(valor, CultureInfo.InvariantCulture)! : valor,
                });
            return comando;
        }

        private static Dictionary<string, string> LeerContrato()
        {
            for (var dir = new DirectoryInfo(AppContext.BaseDirectory); dir is not null; dir = dir.Parent)
            {
                var ruta = Path.Combine(dir.FullName, "docs", "sprint07", "CONTRATO-N8N.md");
                if (!File.Exists(ruta)) continue;
                var texto = File.ReadAllText(ruta).Replace("\r\n", "\n");
                return Regex.Matches(texto, @"^### (\w)\) [^\n]*\n\n```sql\n(.*?)\n```", RegexOptions.Multiline | RegexOptions.Singleline)
                    .ToDictionary(m => m.Groups[1].Value, m => m.Groups[2].Value);
            }
            throw new FileNotFoundException("No encontré docs/sprint07/CONTRATO-N8N.md.");
        }

        public async ValueTask DisposeAsync() => await _contexto.DisposeAsync();
    }
}
