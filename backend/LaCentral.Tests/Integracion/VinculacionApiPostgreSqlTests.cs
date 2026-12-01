using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using LaCentral.Api.Seguridad;
using LaCentral.Data.Models;
using LaCentral.Data.Repositorios;
using LaCentral.Tests.Infraestructura;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Npgsql;
using Xunit.Abstractions;

namespace LaCentral.Tests.Integracion;

/// <summary>
/// 054a · HU-CMP-07: vincular una fila de catálogo. HTTP real contra PostgreSQL real; la fila se
/// relee con un contexto nuevo. Requiere el script 16 en el esquema fuente.
/// </summary>
[Trait("Api", "PostgreSQL")]
[Trait("Base", "PostgreSQL")]
public class VinculacionApiPostgreSqlTests : IClassFixture<WebApplicationFactory<Program>>
{
    private const string JwtKey = "ClaveSecretaDePruebaMuyLargaParaQueNoFalle123!";
    private readonly WebApplicationFactory<Program> _factory;
    private readonly ITestOutputHelper _salida;

    public VinculacionApiPostgreSqlTests(WebApplicationFactory<Program> factory, ITestOutputHelper salida)
        => (_factory, _salida) = (factory, salida);

    private sealed record Sembrado(int Usuario, int Proveedor, int Articulo, int Otro, int DeBaja, Dictionary<string, int> Filas);

    private static async Task<Sembrado> SembrarAsync(PostgreSqlPruebas fixture)
    {
        await using var contexto = fixture.CrearContexto();
        var sucursal = await contexto.Sucursal.OrderBy(s => s.Id).Select(s => s.Id).FirstAsync();
        var usuario = new Usuario
        {
            NombreUsuario = "operador.vincula", HashContrasena = new ServicioHash().HashearClave("clave"),
            RolId = await contexto.Rol.Where(r => r.Nombre == "OPERADOR").Select(r => r.Id).SingleAsync(),
            SucursalId = sucursal, Activo = true,
        };
        var proveedor = new Proveedor { Codigo = "PRV-054", RazonSocial = "Distribuidora Sur", Activo = true };
        var articulo = new Articulo { CodigoInterno = "ART-054", Nombre = "Bomba de agua", Activo = true };
        var otro = new Articulo { CodigoInterno = "ART-054-B", Nombre = "Bomba de nafta", Activo = true };
        var deBaja = new Articulo
        {
            CodigoInterno = "ART-054-X", Nombre = "Discontinuado", Activo = false, MotivoBaja = "Sin uso", FechaBaja = DateTime.UtcNow,
        };
        contexto.AddRange(usuario, proveedor, articulo, otro, deBaja);
        await contexto.SaveChangesAsync();
        var corrida = new ScrapeCorrida
        {
            ProveedorId = proveedor.Id, Estado = "SUCCESS", Inicio = DateTime.UtcNow, Fin = DateTime.UtcNow, CantidadItems = 0,
        };
        contexto.Add(corrida);
        await contexto.SaveChangesAsync();

        ProveedorArticulo Fila(string codigo, string nombre, bool vencido = false) => new()
        {
            ProveedorId = proveedor.Id, Codigo = codigo, Nombre = nombre, UltimaLectura = DateTime.UtcNow,
            Activo = true, Vencido = vencido, UltimaCorridaId = corrida.Id,
        };
        var filas = new Dictionary<string, ProveedorArticulo>
        {
            ["marca a"] = Fila(" ba-7 ", "Bomba de agua marca A"),
            ["marca b"] = Fila("BA-8", "Bomba de agua marca B"),
            ["vencida"] = Fila("BA-9", "Bomba de agua vieja", vencido: true),
        };
        contexto.AddRange(filas.Values);
        await contexto.SaveChangesAsync();
        return new(usuario.Id, proveedor.Id, articulo.Id, otro.Id, deBaja.Id, filas.ToDictionary(f => f.Key, f => f.Value.Id));
    }

    private static Task<HttpResponseMessage> VincularAsync(HttpClient http, int fila, int articuloId)
        => http.PostAsJsonAsync($"/api/catalogo/filas/{fila}/vinculacion", new { articuloId });

    [PostgreSqlFact]
    public async Task CA1_CA10_ElOperadorVincula_YQuedaUnaFilaConElCodigoNormalizadoElUsuarioYLaFecha()
    {
        await using var fixture = await PostgreSqlPruebas.CrearAsync(_salida);
        var s = await SembrarAsync(fixture);
        using var http = Cliente(fixture, "OPERADOR", s.Usuario);
        // El reloj es el de la base (now()): el de la netbook va unos minutos atrás del de quien corre la prueba.
        var antes = await AhoraEnLaBaseAsync(fixture);

        var respuesta = await VincularAsync(http, s.Filas["marca a"], s.Articulo);
        var despues = await AhoraEnLaBaseAsync(fixture);

        Assert.Equal(HttpStatusCode.OK, respuesta.StatusCode);
        await using var nuevo = fixture.CrearContexto();
        var fila = await LeerAsync(nuevo, s.Proveedor, "BA-7");
        Assert.NotNull(fila);
        Assert.Equal(s.Articulo, fila.Value.ArticuloId);
        Assert.Equal(s.Usuario, fila.Value.UsuarioId);
        Assert.True(fila.Value.Fecha >= antes && fila.Value.Fecha <= despues,
            $"La fecha de vinculación tiene que ser la del momento de vincular: {fila.Value.Fecha:O}, entre {antes:O} y {despues:O}.");
    }

    [PostgreSqlFact]
    public async Task CA2_UnaVezVinculada_LaBusquedaDeEseCodigoLaDaExactaConSuArticulo()
    {
        await using var fixture = await PostgreSqlPruebas.CrearAsync(_salida);
        var s = await SembrarAsync(fixture);
        using var http = Cliente(fixture, "OPERADOR", s.Usuario);
        Assert.Equal(HttpStatusCode.OK, (await VincularAsync(http, s.Filas["marca a"], s.Articulo)).StatusCode);

        var cuerpo = await (await http.GetAsync("/api/catalogo/candidatos?texto=BA-7")).Content.ReadFromJsonAsync<JsonElement>();

        var exacta = Assert.Single(cuerpo.GetProperty("exactas").EnumerateArray());
        Assert.Equal(s.Filas["marca a"], exacta.GetProperty("id").GetInt32());
        Assert.Equal(s.Articulo, exacta.GetProperty("vinculado").GetProperty("id").GetInt32());
    }

    [PostgreSqlFact]
    public async Task CA3_DosCodigosDelMismoProveedorAlMismoArticulo_QuedanLosDos()
    {
        await using var fixture = await PostgreSqlPruebas.CrearAsync(_salida);
        var s = await SembrarAsync(fixture);
        using var http = Cliente(fixture, "OPERADOR", s.Usuario);

        Assert.Equal(HttpStatusCode.OK, (await VincularAsync(http, s.Filas["marca a"], s.Articulo)).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await VincularAsync(http, s.Filas["marca b"], s.Articulo)).StatusCode);

        await using var nuevo = fixture.CrearContexto();
        var codigos = await nuevo.ArticuloCodigoAlternativo.Where(c => c.ArticuloId == s.Articulo && c.ProveedorId == s.Proveedor)
            .OrderBy(c => c.Codigo).Select(c => c.Codigo).ToListAsync();
        Assert.Equal(["BA-7", "BA-8"], codigos);
    }

    [PostgreSqlFact]
    public async Task CA6_ElCodigoYaVinculadoAOtroArticulo_Es409ConCualEs_YNoCambiaNada()
    {
        await using var fixture = await PostgreSqlPruebas.CrearAsync(_salida);
        var s = await SembrarAsync(fixture);
        using var http = Cliente(fixture, "OPERADOR", s.Usuario);
        Assert.Equal(HttpStatusCode.OK, (await VincularAsync(http, s.Filas["marca a"], s.Otro)).StatusCode);

        var respuesta = await VincularAsync(http, s.Filas["marca a"], s.Articulo);

        Assert.Equal(HttpStatusCode.Conflict, respuesta.StatusCode);
        Assert.Contains("ART-054-B", await respuesta.Content.ReadAsStringAsync());
        await using var nuevo = fixture.CrearContexto();
        Assert.Equal(s.Otro, (await LeerAsync(nuevo, s.Proveedor, "BA-7"))!.Value.ArticuloId);
    }

    [PostgreSqlFact]
    public async Task FilaVencida_ArticuloDeBaja_YSinArticulo_Son400_YNoEscribenNada()
    {
        await using var fixture = await PostgreSqlPruebas.CrearAsync(_salida);
        var s = await SembrarAsync(fixture);
        using var http = Cliente(fixture, "OPERADOR", s.Usuario);

        Assert.Equal(HttpStatusCode.BadRequest, (await VincularAsync(http, s.Filas["vencida"], s.Articulo)).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await VincularAsync(http, s.Filas["marca a"], s.DeBaja)).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await VincularAsync(http, s.Filas["marca a"], 0)).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await VincularAsync(http, 999999, s.Articulo)).StatusCode);

        await using var nuevo = fixture.CrearContexto();
        Assert.False(await nuevo.ArticuloCodigoAlternativo.AnyAsync(c => c.ProveedorId == s.Proveedor));
    }

    /// <summary>Otro proveedor, activo o de baja, con una fila de código «BA-7» (el mismo que «marca a», normalizado).</summary>
    private static async Task<(int Proveedor, int Fila)> OtroProveedorConBa7Async(PostgreSqlPruebas fixture, bool activo)
    {
        await using var contexto = fixture.CrearContexto();
        var proveedor = activo
            ? new Proveedor { Codigo = "PRV-054-N", RazonSocial = "Distribuidora Norte", Activo = true }
            : new Proveedor { Codigo = "PRV-054-Z", RazonSocial = "Proveedor cerrado", Activo = false, MotivoBaja = "Cerró", FechaBaja = DateTime.UtcNow };
        contexto.Add(proveedor);
        await contexto.SaveChangesAsync();
        var corrida = new ScrapeCorrida { ProveedorId = proveedor.Id, Estado = "SUCCESS", Inicio = DateTime.UtcNow, Fin = DateTime.UtcNow, CantidadItems = 0 };
        contexto.Add(corrida);
        await contexto.SaveChangesAsync();
        var fila = new ProveedorArticulo
        {
            ProveedorId = proveedor.Id, Codigo = "BA-7", Nombre = "Bomba de agua", UltimaLectura = DateTime.UtcNow, Activo = true, UltimaCorridaId = corrida.Id,
        };
        contexto.Add(fila);
        await contexto.SaveChangesAsync();
        return (proveedor.Id, fila.Id);
    }

    [PostgreSqlFact]
    public async Task D2_ElMismoCodigoDeOtroProveedor_SeVinculaAOtroArticuloSinConflicto()
    {
        await using var fixture = await PostgreSqlPruebas.CrearAsync(_salida);
        var s = await SembrarAsync(fixture);
        var norte = await OtroProveedorConBa7Async(fixture, activo: true);
        using var http = Cliente(fixture, "OPERADOR", s.Usuario);
        Assert.Equal(HttpStatusCode.OK, (await VincularAsync(http, s.Filas["marca a"], s.Otro)).StatusCode);

        Assert.Equal(HttpStatusCode.OK, (await VincularAsync(http, norte.Fila, s.Articulo)).StatusCode);

        await using (var nuevo = fixture.CrearContexto())
            Assert.Equal(s.Otro, (await LeerAsync(nuevo, s.Proveedor, "BA-7"))!.Value.ArticuloId);
        await using (var nuevo = fixture.CrearContexto())
            Assert.Equal(s.Articulo, (await LeerAsync(nuevo, norte.Proveedor, "BA-7"))!.Value.ArticuloId);
    }

    [PostgreSqlFact]
    public async Task CA9_LaFilaDeUnProveedorDeBaja_Es400_YNoEscribeNada()
    {
        await using var fixture = await PostgreSqlPruebas.CrearAsync(_salida);
        var s = await SembrarAsync(fixture);
        var cerrado = await OtroProveedorConBa7Async(fixture, activo: false);
        using var http = Cliente(fixture, "OPERADOR", s.Usuario);

        Assert.Equal(HttpStatusCode.BadRequest, (await VincularAsync(http, cerrado.Fila, s.Articulo)).StatusCode);

        await using var nuevo = fixture.CrearContexto();
        Assert.False(await nuevo.ArticuloCodigoAlternativo.AnyAsync(c => c.ProveedorId == cerrado.Proveedor));
    }

    [PostgreSqlFact]
    public async Task CA6_Repositorio_SiOtroLoVinculoAntes_NoLanza_DevuelveFalse_YQuedaElPrimero()
    {
        await using var fixture = await PostgreSqlPruebas.CrearAsync(_salida);
        var s = await SembrarAsync(fixture);
        await using (var primero = fixture.CrearContexto())
            Assert.True(await new CatalogoVinculacionRepositorio(primero).VincularAsync(s.Otro, s.Proveedor, "BA-7", s.Usuario));

        // La carrera de CA6: la consulta no lo vio, pero la escritura choca con codigo_alt_proveedor_codigo_unico.
        bool? escribio = null;
        await using (var segundo = fixture.CrearContexto())
        {
            var error = await Record.ExceptionAsync(async () =>
                escribio = await new CatalogoVinculacionRepositorio(segundo).VincularAsync(s.Articulo, s.Proveedor, "BA-7", s.Usuario));
            Assert.Null(error);
        }
        Assert.False(escribio);

        await using var nuevo = fixture.CrearContexto();
        Assert.Equal(s.Otro, (await LeerAsync(nuevo, s.Proveedor, "BA-7"))!.Value.ArticuloId);
    }

    [PostgreSqlFact]
    public async Task CA5_DarDeAltaDesdeLaFila_CreaElArticuloYLoDejaVinculado()
    {
        await using var fixture = await PostgreSqlPruebas.CrearAsync(_salida);
        var s = await SembrarAsync(fixture);
        using var http = Cliente(fixture, "OPERADOR", s.Usuario);

        var respuesta = await http.PostAsJsonAsync($"/api/catalogo/filas/{s.Filas["marca b"]}/alta-vinculada", new { nombre = "Bomba de agua marca B" });

        Assert.Equal(HttpStatusCode.OK, respuesta.StatusCode);
        var id = (await respuesta.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("articuloId").GetInt32();
        await using var nuevo = fixture.CrearContexto();
        Assert.Equal("Bomba de agua marca B", (await nuevo.Articulo.SingleAsync(a => a.Id == id)).Nombre);
        var fila = await LeerAsync(nuevo, s.Proveedor, "BA-8");
        Assert.Equal(id, fila!.Value.ArticuloId);
        Assert.Equal(s.Usuario, fila.Value.UsuarioId);
    }

    [PostgreSqlFact]
    public async Task CA5_CA6_SiElCodigoYaEsDeOtroArticulo_Es409_YNoQuedaElArticuloNuevo()
    {
        await using var fixture = await PostgreSqlPruebas.CrearAsync(_salida);
        var s = await SembrarAsync(fixture);
        using var http = Cliente(fixture, "OPERADOR", s.Usuario);
        Assert.Equal(HttpStatusCode.OK, (await VincularAsync(http, s.Filas["marca a"], s.Otro)).StatusCode);

        var respuesta = await http.PostAsJsonAsync($"/api/catalogo/filas/{s.Filas["marca a"]}/alta-vinculada", new { nombre = "No tiene que quedar" });

        Assert.Equal(HttpStatusCode.Conflict, respuesta.StatusCode);
        await using var nuevo = fixture.CrearContexto();
        Assert.False(await nuevo.Articulo.AnyAsync(a => a.Nombre == "No tiene que quedar"));
    }

    /// <summary>usuario_id y fecha_vinculacion son del 16 y todavía no están en el modelo scaffoldeado.</summary>
    private static async Task<(int ArticuloId, int? UsuarioId, DateTime? Fecha)?> LeerAsync(LaCentralDbContext contexto, int proveedor, string codigo)
    {
        var conexion = (NpgsqlConnection)contexto.Database.GetDbConnection();
        await conexion.OpenAsync();
        await using var comando = new NpgsqlCommand("""
            SELECT articulo_id, usuario_id, fecha_vinculacion FROM articulo_codigo_alternativo
             WHERE proveedor_id = @proveedor AND codigo = @codigo
            """, conexion);
        comando.Parameters.AddWithValue("proveedor", proveedor);
        comando.Parameters.AddWithValue("codigo", codigo);
        await using var lector = await comando.ExecuteReaderAsync();
        if (!await lector.ReadAsync()) return null;
        return (lector.GetInt32(0), lector.IsDBNull(1) ? null : lector.GetInt32(1), lector.IsDBNull(2) ? null : lector.GetDateTime(2));
    }

    private HttpClient Cliente(PostgreSqlPruebas fixture, string rol, int usuarioId)
    {
        var configuracion = new Dictionary<string, string?>
        {
            ["Jwt:Key"] = JwtKey, ["Jwt:Issuer"] = "LaCentralTests", ["Jwt:Audience"] = "LaCentralTestsAudience",
        };
        var cliente = fixture.Liberar(_factory.WithWebHostBuilder(builder =>
        {
            builder.ConfigureAppConfiguration((_, config) => config.AddInMemoryCollection(configuracion));
            builder.ConfigureTestServices(servicios =>
            {
                servicios.RemoveAll<DbContextOptions<LaCentralDbContext>>();
                servicios.RemoveAll<IDbContextOptionsConfiguration<LaCentralDbContext>>();
                servicios.AddDbContext<LaCentralDbContext>(o => o.UseNpgsql(fixture.ConexionAislada));
            });
        })).CreateClient();

        var token = new GeneradorToken(new ConfigurationBuilder().AddInMemoryCollection(configuracion).Build())
            .GenerarToken(usuarioId, "operador.vincula", rol, 1);
        cliente.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);
        return cliente;
    }

    private static async Task<DateTime> AhoraEnLaBaseAsync(PostgreSqlPruebas fixture)
    {
        await using var contexto = fixture.CrearContexto();
        return await contexto.Database.SqlQueryRaw<DateTime>("SELECT now() AS \"Value\"").SingleAsync();
    }
}
