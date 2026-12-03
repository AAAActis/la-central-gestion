using LaCentral.Data.Models;
using LaCentral.Tests.Infraestructura;
using Microsoft.EntityFrameworkCore;
using Npgsql;
using Xunit.Abstractions;

namespace LaCentral.Tests.Integracion;

/// <summary>
/// El script 15 (058, IVA por alícuota: D-S7-02, D-S7-27, D-S7-29) contra PostgreSQL real.
/// Cada prueba corre el archivo versionado tal cual sobre su esquema aislado: es idempotente,
/// así que vale antes y después de que esté en public. Lo que falla se verifica por código SQL
/// y nombre de restricción; lo que entra se relee con una conexión nueva.
/// </summary>
[Trait("Esquema", "PostgreSQL")]
[Trait("Base", "PostgreSQL")]
public class Script15PostgreSqlTests
{
    private readonly ITestOutputHelper _salida;
    public Script15PostgreSqlTests(ITestOutputHelper salida) => _salida = salida;

    private static string LeerScript()
    {
        for (var dir = new DirectoryInfo(AppContext.BaseDirectory); dir is not null; dir = dir.Parent)
        {
            var ruta = Path.Combine(dir.FullName, "backend", "db", "rescaffold", "15_Alicuota_Iva.sql");
            if (File.Exists(ruta)) return File.ReadAllText(ruta);
        }
        throw new FileNotFoundException("No encontré backend/db/rescaffold/15_Alicuota_Iva.sql.");
    }

    private static async Task<List<string>> AplicarAsync(PostgreSqlPruebas fixture)
    {
        var avisos = new List<string>();
        await using var conexion = new NpgsqlConnection(fixture.ConexionAislada);
        conexion.Notice += (_, e) => avisos.Add(e.Notice.MessageText);
        await conexion.OpenAsync();
        await using var comando = new NpgsqlCommand(LeerScript(), conexion) { CommandTimeout = 120 };
        await comando.ExecuteNonQueryAsync();
        return avisos;
    }

    private static async Task<object?> LeerAsync(PostgreSqlPruebas fixture, string sql)
    {
        await using var conexion = new NpgsqlConnection(fixture.ConexionAislada);
        await conexion.OpenAsync();
        await using var comando = new NpgsqlCommand(sql, conexion);
        return await comando.ExecuteScalarAsync();
    }

    private static async Task EjecutarAsync(PostgreSqlPruebas fixture, string sql)
    {
        await using var conexion = new NpgsqlConnection(fixture.ConexionAislada);
        await conexion.OpenAsync();
        await using var comando = new NpgsqlCommand(sql, conexion);
        await comando.ExecuteNonQueryAsync();
    }

    private sealed record Sembrado(int Usuario, int Proveedor, int Articulo, int Factura, int Nota, short Sucursal);

    /// <summary>Un artículo, una factura con una línea y una nota de devolución con una línea, de antes del 15.</summary>
    private static async Task<Sembrado> SembrarAsync(PostgreSqlPruebas fixture)
    {
        var usuario = await fixture.CrearUsuarioAsync();
        await using var contexto = fixture.CrearContexto();
        var sucursal = await contexto.Sucursal.Where(s => !s.EsReclamos).OrderBy(s => s.Id).Select(s => s.Id).FirstAsync();
        var proveedor = new Proveedor { Codigo = "PRV-15", RazonSocial = "Proveedor 15", Activo = true };
        var articulo = new Articulo { CodigoInterno = "ART-15", Nombre = "Cable bipolar", Activo = true };
        contexto.AddRange(proveedor, articulo);
        await contexto.SaveChangesAsync();
        var factura = new FacturaCompra
        {
            ProveedorId = proveedor.Id, Numero = "A-15", FechaEmision = new DateOnly(2026, 11, 30),
            Estado = "ACTIVA", Origen = "MANUAL", UsuarioId = usuario, FechaRegistro = DateTime.UtcNow,
            FacturaCompraDetalle = { new FacturaCompraDetalle { ArticuloId = articulo.Id, SucursalId = sucursal, Cantidad = 2m, PrecioUnitario = 100m } }
        };
        var nota = new NotaCreditoCompra
        {
            ProveedorId = proveedor.Id, Numero = "NC-15", FechaEmision = new DateOnly(2026, 11, 30), Clase = "DEVOLUCION",
            ImporteNeto = 100m, Origen = "MANUAL", UsuarioId = usuario, FechaRegistro = DateTime.UtcNow, Estado = "ACTIVA",
            NotaCreditoCompraDetalle = { new NotaCreditoCompraDetalle { ArticuloId = articulo.Id, SucursalId = sucursal, Cantidad = 1m } }
        };
        contexto.AddRange(factura, nota);
        await contexto.SaveChangesAsync();
        return new(usuario, proveedor.Id, articulo.Id, factura.Id, nota.Id, sucursal);
    }

    [PostgreSqlFact]
    public async Task Script_SeAplicaDosVeces_YLaSegundaNoCambiaNada()
    {
        await using var fixture = await PostgreSqlPruebas.CrearAsync(_salida);

        var primera = await AplicarAsync(fixture);
        var segunda = await AplicarAsync(fixture);

        // El ROLLBACK inicial avisa «no hay transacción»: cuentan solo los avisos del 15.
        Assert.Contains("15: TODO OK.", primera);
        Assert.Equal(["15: TODO OK."], segunda.Where(a => a.StartsWith("15: ")));
    }

    // CA-002 y la tasa única anterior: lo que existía antes del 15 queda en 21 %.
    [PostgreSqlFact]
    public async Task LoQueYaExistia_QuedaEn21()
    {
        await using var fixture = await PostgreSqlPruebas.CrearAsync(_salida);
        var s = await SembrarAsync(fixture);

        await AplicarAsync(fixture);

        Assert.Equal(21.00m, await LeerAsync(fixture, $"SELECT alicuota_iva FROM articulo WHERE id = {s.Articulo}"));
        Assert.Equal(21.00m, await LeerAsync(fixture, $"SELECT alicuota_iva FROM factura_compra_detalle WHERE factura_compra_id = {s.Factura}"));
        Assert.Equal(21.00m, await LeerAsync(fixture, $"SELECT alicuota_iva FROM nota_credito_compra_detalle WHERE nota_credito_compra_id = {s.Nota}"));
    }

    // CA-001: el diseño no supone solo dos; y 0 es una alícuota real (exento), distinta de «sin dato».
    [PostgreSqlFact]
    public async Task OtraAlicuotaYCeroEntran_YVolverAAplicarNoLasPisa()
    {
        await using var fixture = await PostgreSqlPruebas.CrearAsync(_salida);
        var s = await SembrarAsync(fixture);
        await AplicarAsync(fixture);

        await EjecutarAsync(fixture, $"UPDATE articulo SET alicuota_iva = 0 WHERE id = {s.Articulo}");
        await EjecutarAsync(fixture, $"UPDATE factura_compra_detalle SET alicuota_iva = 27.00 WHERE factura_compra_id = {s.Factura}");
        await AplicarAsync(fixture);

        Assert.Equal(0.00m, await LeerAsync(fixture, $"SELECT alicuota_iva FROM articulo WHERE id = {s.Articulo}"));
        Assert.Equal(27.00m, await LeerAsync(fixture, $"SELECT alicuota_iva FROM factura_compra_detalle WHERE factura_compra_id = {s.Factura}"));
    }

    [PostgreSqlFact] public Task ArticuloEn101_LaRechazaLaBase() => FueraDeRangoAsync("articulo", "articulo_alicuota_iva_rango", "id = {0}", "101");
    [PostgreSqlFact] public Task ArticuloNegativo_LaRechazaLaBase() => FueraDeRangoAsync("articulo", "articulo_alicuota_iva_rango", "id = {0}", "-1");
    [PostgreSqlFact] public Task LineaDeFacturaSobre100_LaRechazaLaBase() => FueraDeRangoAsync("factura_compra_detalle", "fcd_alicuota_iva_rango", "factura_compra_id = {1}", "100.01");
    [PostgreSqlFact] public Task LineaDeNotaNegativa_LaRechazaLaBase() => FueraDeRangoAsync("nota_credito_compra_detalle", "nccd_alicuota_iva_rango", "nota_credito_compra_id = {2}", "-0.5");

    private async Task FueraDeRangoAsync(string tabla, string restriccion, string donde, string valor)
    {
        await using var fixture = await PostgreSqlPruebas.CrearAsync(_salida);
        var s = await SembrarAsync(fixture);
        // El esquema aislado se clona de una base que ya tiene el 15: sin la columna, el CHECK que se prueba es el del script.
        await EjecutarAsync(fixture, $"ALTER TABLE {tabla} DROP COLUMN alicuota_iva");
        Assert.Contains($"15: {tabla}.alicuota_iva agregada.", await AplicarAsync(fixture));

        var pg = await Assert.ThrowsAsync<PostgresException>(() =>
            EjecutarAsync(fixture, $"UPDATE {tabla} SET alicuota_iva = {valor} WHERE {string.Format(donde, s.Articulo, s.Factura, s.Nota)}"));

        Assert.Equal(("23514", restriccion), (pg.SqlState, pg.ConstraintName));
    }

    // CA-008: la línea guarda la suya; cambiar la del artículo no la toca.
    [PostgreSqlFact]
    public async Task CambiarLaDelArticulo_NoCambiaLaDeLaLinea()
    {
        await using var fixture = await PostgreSqlPruebas.CrearAsync(_salida);
        var s = await SembrarAsync(fixture);
        await AplicarAsync(fixture);

        await EjecutarAsync(fixture, $"UPDATE articulo SET alicuota_iva = 10.50 WHERE id = {s.Articulo}");

        Assert.Equal(21.00m, await LeerAsync(fixture, $"SELECT alicuota_iva FROM factura_compra_detalle WHERE factura_compra_id = {s.Factura}"));
    }

    // Una fila nueva que una rama sin el re-scaffold del 15 no llena queda en NULL (sin dato), no en 0.
    [PostgreSqlFact]
    public async Task UnaFilaNuevaSinAlicuota_QuedaEnNull_YElScriptLaCompleta()
    {
        await using var fixture = await PostgreSqlPruebas.CrearAsync(_salida);
        await AplicarAsync(fixture);
        var s = await SembrarAsync(fixture);

        Assert.Equal(DBNull.Value, await LeerAsync(fixture, $"SELECT alicuota_iva FROM articulo WHERE id = {s.Articulo}"));
        await AplicarAsync(fixture);
        Assert.Equal(21.00m, await LeerAsync(fixture, $"SELECT alicuota_iva FROM articulo WHERE id = {s.Articulo}"));
    }
}
