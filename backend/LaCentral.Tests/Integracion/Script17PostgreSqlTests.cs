using LaCentral.Data.Models;
using Microsoft.EntityFrameworkCore;
using LaCentral.Tests.Infraestructura;
using Npgsql;
using Xunit.Abstractions;

namespace LaCentral.Tests.Integracion;

/// <summary>
/// El script 17 (054b, D-S7-25: retiro del código y copia del proveedor en la factura) contra
/// PostgreSQL real. Cada prueba corre el archivo versionado tal cual sobre su esquema aislado:
/// es idempotente, así que vale igual antes y después de que esté en public. Lo que falla se
/// verifica por código SQL y nombre; lo que entra se relee con una conexión nueva.
/// </summary>
[Trait("Esquema", "PostgreSQL")]
[Trait("Base", "PostgreSQL")]
public class Script17PostgreSqlTests
{
    private readonly ITestOutputHelper _salida;
    public Script17PostgreSqlTests(ITestOutputHelper salida) => _salida = salida;

    private static string LeerScript()
    {
        for (var dir = new DirectoryInfo(AppContext.BaseDirectory); dir is not null; dir = dir.Parent)
        {
            var ruta = Path.Combine(dir.FullName, "backend", "db", "rescaffold", "17_Retiro_Codigo_Y_Copia_Proveedor.sql");
            if (File.Exists(ruta)) return File.ReadAllText(ruta);
        }
        throw new FileNotFoundException("No encontré backend/db/rescaffold/17_Retiro_Codigo_Y_Copia_Proveedor.sql.");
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

    private static async Task<string?> LeerAsync(PostgreSqlPruebas fixture, string sql)
    {
        await using var conexion = new NpgsqlConnection(fixture.ConexionAislada);
        await conexion.OpenAsync();
        await using var comando = new NpgsqlCommand(sql, conexion);
        return (await comando.ExecuteScalarAsync()) as string;
    }

    private static async Task EjecutarAsync(PostgreSqlPruebas fixture, string sql)
    {
        await using var conexion = new NpgsqlConnection(fixture.ConexionAislada);
        await conexion.OpenAsync();
        await using var comando = new NpgsqlCommand(sql, conexion);
        await comando.ExecuteNonQueryAsync();
    }

    private static async Task FallaConAsync(Func<Task> accion, string sqlState, string restriccion)
    {
        var pg = await Assert.ThrowsAsync<PostgresException>(accion);
        Assert.Equal((sqlState, restriccion), (pg.SqlState, pg.ConstraintName));
    }

    /// <summary>Usuario, dos proveedores y dos artículos. Los Ids los genera la base.</summary>
    private static async Task<(int Usuario, int Norte, int Sur, int Bomba, int Filtro)> SembrarAsync(PostgreSqlPruebas fixture)
    {
        var usuario = await fixture.CrearUsuarioAsync();
        await using var contexto = fixture.CrearContexto();
        var norte = new Proveedor { Codigo = "PRV-N", RazonSocial = "Norte", Activo = true };
        var sur = new Proveedor { Codigo = "PRV-S", RazonSocial = "Sur", Activo = true };
        var bomba = new Articulo { CodigoInterno = "ART-B", Nombre = "Bomba de agua", Activo = true };
        var filtro = new Articulo { CodigoInterno = "ART-F", Nombre = "Filtro de aceite", Activo = true };
        contexto.AddRange(norte, sur, bomba, filtro);
        await contexto.SaveChangesAsync();
        return (usuario, norte.Id, sur.Id, bomba.Id, filtro.Id);
    }

    private static string Codigo(int articulo, int proveedor, string codigo, string? retiro = null) => retiro is null
        ? $"INSERT INTO articulo_codigo_alternativo (articulo_id, proveedor_id, codigo) VALUES ({articulo}, {proveedor}, '{codigo}')"
        : "INSERT INTO articulo_codigo_alternativo (articulo_id, proveedor_id, codigo, usuario_retiro_id, fecha_retiro) " +
          $"VALUES ({articulo}, {proveedor}, '{codigo}', {retiro})";

    [PostgreSqlFact]
    public async Task Script_SeAplicaDosVeces_YLaSegundaNoCambiaNada()
    {
        await using var fixture = await PostgreSqlPruebas.CrearAsync(_salida);

        var primera = await AplicarAsync(fixture);
        var segunda = await AplicarAsync(fixture);

        Assert.Contains("17: TODO OK.", primera);
        Assert.Equal(["there is no transaction in progress", "17: TODO OK."], segunda);
    }

    [PostgreSqlFact]
    public async Task RetiroConQuienYCuando_Entra()
    {
        await using var fixture = await PostgreSqlPruebas.CrearAsync(_salida);
        await AplicarAsync(fixture);
        var s = await SembrarAsync(fixture);

        await EjecutarAsync(fixture, Codigo(s.Bomba, s.Norte, "1234", $"{s.Usuario}, TIMESTAMPTZ '2026-11-29 10:00:00+00'"));

        Assert.Equal($"{s.Usuario} 2026-11-29 10:00:00", await LeerAsync(fixture,
            "SELECT usuario_retiro_id || ' ' || to_char(fecha_retiro AT TIME ZONE 'UTC', 'YYYY-MM-DD HH24:MI:SS') FROM articulo_codigo_alternativo"));
    }

    [PostgreSqlFact]
    public async Task RetiroQuienSinCuando_LoRechazaLaBase()
    {
        await using var fixture = await PostgreSqlPruebas.CrearAsync(_salida);
        await AplicarAsync(fixture);
        var s = await SembrarAsync(fixture);

        await FallaConAsync(() => EjecutarAsync(fixture, Codigo(s.Bomba, s.Norte, "1234", $"{s.Usuario}, NULL")),
            "23514", "aca_retiro_coherente");
    }

    [PostgreSqlFact]
    public async Task RetiroCuandoSinQuien_LoRechazaLaBase()
    {
        await using var fixture = await PostgreSqlPruebas.CrearAsync(_salida);
        await AplicarAsync(fixture);
        var s = await SembrarAsync(fixture);

        await FallaConAsync(() => EjecutarAsync(fixture, Codigo(s.Bomba, s.Norte, "1234", "NULL, now()")),
            "23514", "aca_retiro_coherente");
    }

    // PS-02 (Santi, 29/11/2026): un código retirado no se vuelve a vincular a otro artículo.
    [PostgreSqlFact]
    public async Task CodigoRetirado_NoSeVinculaAOtroArticulo()
    {
        await using var fixture = await PostgreSqlPruebas.CrearAsync(_salida);
        await AplicarAsync(fixture);
        var s = await SembrarAsync(fixture);
        await EjecutarAsync(fixture, Codigo(s.Bomba, s.Norte, "1234", $"{s.Usuario}, now()"));

        await FallaConAsync(() => EjecutarAsync(fixture, Codigo(s.Filtro, s.Norte, "1234")), "23505", "codigo_alt_proveedor_codigo_unico");
    }

    // 054 CA9: una factura sin copia (las de antes del 17) queda con el proveedor de ese momento,
    // y un cambio posterior del proveedor no la toca.
    [PostgreSqlFact]
    public async Task FacturaSinCopia_SeCompletaConElProveedor_YDespuesNoCambia()
    {
        await using var fixture = await PostgreSqlPruebas.CrearAsync(_salida);
        var s = await SembrarAsync(fixture);
        await using (var contexto = fixture.CrearContexto())
        {
            contexto.FacturaCompra.Add(new FacturaCompra
            {
                ProveedorId = s.Norte, Numero = "A-17", FechaEmision = new DateOnly(2026, 11, 29),
                Estado = "ACTIVA", Origen = "MANUAL", UsuarioId = s.Usuario, FechaRegistro = DateTime.UtcNow
            });
            await contexto.SaveChangesAsync();
        }

        await AplicarAsync(fixture);
        await EjecutarAsync(fixture, $"UPDATE proveedor SET razon_social = 'Norte SRL', codigo = 'PRV-N2' WHERE id = {s.Norte}");
        await AplicarAsync(fixture);

        Assert.Equal("Norte|PRV-N", await LeerAsync(fixture,
            "SELECT proveedor_razon_social || '|' || proveedor_codigo FROM factura_compra WHERE numero = 'A-17'"));
    }

    // 054 CA7/CA8: la línea guarda el código del proveedor; NULL-able para las líneas de antes del 17.
    [PostgreSqlFact]
    public async Task LineaDeFactura_TieneElCodigoDelProveedor_ComoElDeLaVinculacion_YAdmiteNull()
    {
        await using var fixture = await PostgreSqlPruebas.CrearAsync(_salida);
        await AplicarAsync(fixture);

        Assert.Equal("character varying(60) NULL | character varying(60)", await LeerAsync(fixture,
            "SELECT (SELECT format_type(a.atttypid, a.atttypmod) || CASE WHEN a.attnotnull THEN ' NOT NULL' ELSE ' NULL' END " +
            "FROM pg_attribute a WHERE a.attrelid = 'factura_compra_detalle'::regclass AND a.attname = 'codigo_proveedor') || ' | ' || " +
            "(SELECT format_type(a.atttypid, a.atttypmod) FROM pg_attribute a WHERE a.attrelid = 'articulo_codigo_alternativo'::regclass AND a.attname = 'codigo')"));
    }
}
