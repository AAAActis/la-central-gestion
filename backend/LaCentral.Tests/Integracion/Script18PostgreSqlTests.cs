using LaCentral.Data.Models;
using LaCentral.Tests.Infraestructura;
using Npgsql;
using Xunit.Abstractions;

namespace LaCentral.Tests.Integracion;

/// <summary>
/// El script 18 (034 v1.1, D-S7-34: la URL del artículo en el sitio del proveedor) contra PostgreSQL real.
/// Cada prueba corre el archivo versionado tal cual sobre su esquema aislado: es idempotente, así que vale
/// igual antes y después de que esté en public. Lo que falla se verifica por código SQL y nombre.
/// </summary>
[Trait("Esquema", "PostgreSQL")]
[Trait("Base", "PostgreSQL")]
public class Script18PostgreSqlTests
{
    private readonly ITestOutputHelper _salida;
    public Script18PostgreSqlTests(ITestOutputHelper salida) => _salida = salida;

    private static string LeerScript()
    {
        for (var dir = new DirectoryInfo(AppContext.BaseDirectory); dir is not null; dir = dir.Parent)
        {
            var ruta = Path.Combine(dir.FullName, "backend", "db", "rescaffold", "18_Url_Producto_Catalogo.sql");
            if (File.Exists(ruta)) return File.ReadAllText(ruta);
        }
        throw new FileNotFoundException("No encontré backend/db/rescaffold/18_Url_Producto_Catalogo.sql.");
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

    private static async Task<object?> EscalarAsync(PostgreSqlPruebas fixture, string sql, params object[] valores)
    {
        await using var conexion = new NpgsqlConnection(fixture.ConexionAislada);
        await conexion.OpenAsync();
        await using var comando = new NpgsqlCommand(sql, conexion);
        foreach (var v in valores) comando.Parameters.Add(new NpgsqlParameter { Value = v });
        return await comando.ExecuteScalarAsync();
    }

    /// <summary>Un proveedor y su corrida abierta. Los Ids los genera la base.</summary>
    private static async Task<(int Proveedor, int Corrida)> SembrarAsync(PostgreSqlPruebas fixture)
    {
        await using var contexto = fixture.CrearContexto();
        var proveedor = new Proveedor { Codigo = "PRV-18", RazonSocial = "Expoyer (prueba)", Activo = true };
        contexto.Proveedor.Add(proveedor);
        await contexto.SaveChangesAsync();
        var corrida = (int)(await EscalarAsync(fixture,
            "INSERT INTO scrape_corrida (proveedor_id, estado, ejecucion_n8n) VALUES ($1, 'RUNNING', 'prueba-18') RETURNING id", proveedor.Id))!;
        return (proveedor.Id, corrida);
    }

    private static Task<object?> InsertarAsync(PostgreSqlPruebas fixture, (int Proveedor, int Corrida) s, string codigo, string? url)
        => EscalarAsync(fixture,
            "INSERT INTO proveedor_articulo (proveedor_id, codigo, nombre, ultima_corrida_id, url_producto) " +
            "VALUES ($1, $2, 'Renglón', $3, $4) RETURNING url_producto",
            s.Proveedor, codigo, s.Corrida, (object?)url ?? DBNull.Value);

    [PostgreSqlFact]
    public async Task Script_SeAplicaDosVeces_YLaSegundaNoCambiaNada()
    {
        await using var fixture = await PostgreSqlPruebas.CrearAsync(_salida);

        var primera = await AplicarAsync(fixture);
        var segunda = await AplicarAsync(fixture);

        Assert.Contains("18: TODO OK.", primera);
        Assert.Equal(["there is no transaction in progress", "18: TODO OK."], segunda);
    }

    [PostgreSqlFact]
    public async Task UrlHttpHttpsONula_Entra_YSeReleeTalCual()
    {
        await using var fixture = await PostgreSqlPruebas.CrearAsync(_salida);
        await AplicarAsync(fixture);
        var s = await SembrarAsync(fixture);

        Assert.Equal("http://expoyer.example/p/1", await InsertarAsync(fixture, s, "C-1", "http://expoyer.example/p/1"));
        Assert.Equal("HTTPS://expoyer.example/p/2", await InsertarAsync(fixture, s, "C-2", "HTTPS://expoyer.example/p/2"));
        Assert.Equal(DBNull.Value, await InsertarAsync(fixture, s, "C-3", null));
    }

    [Theory]
    [InlineData("javascript:alert(1)")]
    [InlineData("ftp://expoyer.example/p/1")]
    [InlineData("expoyer.example/p/1")]
    public async Task UrlQueNoEsHttpNiHttps_LaRechazaLaBase(string url)
    {
        await using var fixture = await PostgreSqlPruebas.CrearAsync(_salida);
        await AplicarAsync(fixture);
        var s = await SembrarAsync(fixture);

        var pg = await Assert.ThrowsAsync<PostgresException>(() => InsertarAsync(fixture, s, "C-1", url));
        Assert.Equal(("23514", "proveedor_articulo_url_producto_http"), (pg.SqlState, pg.ConstraintName));
    }
}
