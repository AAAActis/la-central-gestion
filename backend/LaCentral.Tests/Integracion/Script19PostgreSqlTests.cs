using LaCentral.Tests.Infraestructura;
using Npgsql;
using Xunit.Abstractions;

namespace LaCentral.Tests.Integracion;

/// <summary>
/// El script 19 (C4, D-S8-01: código original y marca del artículo) contra PostgreSQL real. Cada prueba corre
/// el archivo versionado tal cual sobre su esquema aislado: es idempotente, así que vale antes y después de que
/// esté en public. Lo que falla se verifica por el mensaje del script.
/// </summary>
[Trait("Esquema", "PostgreSQL")]
[Trait("Base", "PostgreSQL")]
public class Script19PostgreSqlTests
{
    private readonly ITestOutputHelper _salida;
    public Script19PostgreSqlTests(ITestOutputHelper salida) => _salida = salida;

    private static string LeerScript()
    {
        for (var dir = new DirectoryInfo(AppContext.BaseDirectory); dir is not null; dir = dir.Parent)
        {
            var ruta = Path.Combine(dir.FullName, "backend", "db", "rescaffold", "19_Codigo_Original_Marca.sql");
            if (File.Exists(ruta)) return File.ReadAllText(ruta);
        }
        throw new FileNotFoundException("No encontré backend/db/rescaffold/19_Codigo_Original_Marca.sql.");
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

    private static async Task<object?> EscalarAsync(PostgreSqlPruebas fixture, string sql)
    {
        await using var conexion = new NpgsqlConnection(fixture.ConexionAislada);
        await conexion.OpenAsync();
        await using var comando = new NpgsqlCommand(sql, conexion);
        return await comando.ExecuteScalarAsync();
    }

    /// <summary>El esquema aislado se clona de public, que ya tiene el 19: para correr los ALTER, primero se saca.</summary>
    private static async Task<List<string>> AplicarDesdeCeroAsync(PostgreSqlPruebas fixture)
    {
        await EscalarAsync(fixture,
            "ALTER TABLE articulo DROP CONSTRAINT IF EXISTS articulo_codigo_original_no_vacio, " +
            "DROP CONSTRAINT IF EXISTS articulo_marca_no_vacia, DROP COLUMN IF EXISTS codigo_original, DROP COLUMN IF EXISTS marca");
        return await AplicarAsync(fixture);
    }

    [PostgreSqlFact]
    public async Task Script_SeAplicaDosVeces_YLaSegundaNoCambiaNada()
    {
        await using var fixture = await PostgreSqlPruebas.CrearAsync(_salida);

        var primera = await AplicarDesdeCeroAsync(fixture);
        var segunda = await AplicarAsync(fixture);

        Assert.Equal(["19: articulo.codigo_original agregada.", "19: articulo.marca agregada.",
                "19: CHECK articulo_codigo_original_no_vacio agregado.", "19: CHECK articulo_marca_no_vacia agregado.",
                "19: TODO OK."],
            primera.Where(a => a.StartsWith("19: ")));
        Assert.Equal(["19: TODO OK."], segunda.Where(a => a.StartsWith("19: ")));
    }

    [Theory]
    [InlineData("articulo_codigo_original_no_vacio", "true")]
    [InlineData("articulo_codigo_original_no_vacio", "codigo_original IS NOT NULL")]
    [InlineData("articulo_marca_no_vacia", "marca IS NULL OR marca <> ''")]
    public async Task UnCheckConElMismoNombrePeroOtraRegla_NoPasaLaVerificacion(string nombre, string regla)
    {
        await using var fixture = await PostgreSqlPruebas.CrearAsync(_salida);
        await EscalarAsync(fixture,
            $"ALTER TABLE articulo DROP CONSTRAINT IF EXISTS {nombre}, ADD CONSTRAINT {nombre} CHECK ({regla}) NOT VALID");

        var pg = await Assert.ThrowsAsync<PostgresException>(() => AplicarAsync(fixture));

        Assert.Equal("19: faltan los CHECK de texto no vacío.", pg.MessageText);
    }
}
