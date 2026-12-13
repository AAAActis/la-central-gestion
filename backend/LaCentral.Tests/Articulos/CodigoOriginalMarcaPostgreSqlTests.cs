using LaCentral.Data;
using LaCentral.Data.Models;
using LaCentral.Data.Repositorios;
using LaCentral.Tests.Infraestructura;
using LaCentral.UseCases.Articulos;
using LaCentral.UseCases.Articulos.Dtos;
using LaCentral.UseCases.Puertos;
using Microsoft.EntityFrameworkCore;
using Npgsql;
using Xunit.Abstractions;

namespace LaCentral.Tests.Articulos;

/// <summary>
/// C4 (D-S8-01, script 19) contra PostgreSQL real: el código original y la marca del artículo en el alta,
/// la modificación, la ficha y la búsqueda. Casos de uso y repositorios reales; todo se relee con un contexto nuevo.
/// </summary>
[Trait("Proveedor", "PostgreSQL")]
[Trait("Base", "PostgreSQL")]
public class CodigoOriginalMarcaPostgreSqlTests
{
    private readonly ITestOutputHelper _salida;
    public CodigoOriginalMarcaPostgreSqlTests(ITestOutputHelper salida) => _salida = salida;

    private static IContextoUsuario Operador()
    {
        var sesion = DoblesBaja.Contexto(1);
        sesion.SetupGet(s => s.EsAdministrador).Returns(false);
        return sesion.Object;
    }

    private static async Task<int> CrearAsync(PostgreSqlPruebas fixture, string nombre, string? original, string? marca)
    {
        await using var contexto = fixture.CrearContexto();
        var alta = await new CrearArticuloUseCase(new ArticuloRepositorio(contexto), new ArticuloRepositorio(contexto),
                new ProveedorRepositorio(contexto), new UnidadDeTrabajo(contexto))
            .EjecutarAsync(new CrearArticuloRequest(nombre, Array.Empty<CodigoProveedorRequest>(), original, marca));
        Assert.True(alta.IsSuccess, alta.Error);
        return alta.Value.Id;
    }

    private static async Task<(string? Original, string? Marca)> LeerAsync(PostgreSqlPruebas fixture, int id)
    {
        await using var contexto = fixture.CrearContexto();
        var fila = await contexto.Articulo.AsNoTracking().SingleAsync(a => a.Id == id);
        return (fila.CodigoOriginal, fila.Marca);
    }

    private static async Task<LaCentral.UseCases.Comun.Result> ModificarAsync(PostgreSqlPruebas fixture, int id,
        string? original, string? marca)
    {
        await using var contexto = fixture.CrearContexto();
        return await new ModificarArticuloUseCase(new ArticuloRepositorio(contexto), new ArticuloRepositorio(contexto),
                new ProveedorRepositorio(contexto), new UnidadDeTrabajo(contexto), Operador())
            .EjecutarAsync(id, new ModificarArticuloRequest("Filtro de aceite", null, null, original, marca));
    }

    [PostgreSqlFact]
    public async Task Alta_GuardaElOriginalNormalizadoYLaMarcaSinEspacios()
    {
        await using var fixture = await PostgreSqlPruebas.CrearAsync(_salida);
        var id = await CrearAsync(fixture, "Filtro de aceite", "  w 712/75 ", "  Mann Filter ");

        Assert.Equal(("W 712/75", "Mann Filter"), await LeerAsync(fixture, id));
    }

    [PostgreSqlFact]
    public async Task Alta_SinOriginalNiMarca_QuedanNull()
    {
        await using var fixture = await PostgreSqlPruebas.CrearAsync(_salida);
        var id = await CrearAsync(fixture, "Filtro de aceite", "   ", null);

        Assert.Equal(((string?)null, (string?)null), await LeerAsync(fixture, id));
    }

    [PostgreSqlFact]
    public async Task Modificacion_UnOperadorCambiaElOriginalYLaMarca()
    {
        await using var fixture = await PostgreSqlPruebas.CrearAsync(_salida);
        var id = await CrearAsync(fixture, "Filtro de aceite", "W712", "Mann");

        var resultado = await ModificarAsync(fixture, id, " oc 90 ", " Mahle ");

        Assert.True(resultado.IsSuccess, resultado.Error);
        Assert.Equal(("OC 90", "Mahle"), await LeerAsync(fixture, id));
    }

    [PostgreSqlFact]
    public async Task Modificacion_NullNoTocaLaColumna_VacioLaBorra()
    {
        await using var fixture = await PostgreSqlPruebas.CrearAsync(_salida);
        var id = await CrearAsync(fixture, "Filtro de aceite", "W712", "Mann");

        Assert.True((await ModificarAsync(fixture, id, null, "")).IsSuccess);

        Assert.Equal(("W712", (string?)null), await LeerAsync(fixture, id));
    }

    [PostgreSqlFact]
    public async Task Modificacion_NoPisaElOriginalQueOtraSesionCambio()
    {
        await using var fixture = await PostgreSqlPruebas.CrearAsync(_salida);
        var id = await CrearAsync(fixture, "Filtro de aceite", "W712", "Mann");
        // Otra sesión cambia el original después de que esta leyó el artículo.
        await using (var otra = fixture.CrearContexto())
            await otra.Articulo.Where(a => a.Id == id).ExecuteUpdateAsync(s => s.SetProperty(a => a.CodigoOriginal, "OTRO"));

        Assert.True((await ModificarAsync(fixture, id, null, "Mahle")).IsSuccess);

        Assert.Equal(("OTRO", "Mahle"), await LeerAsync(fixture, id));
    }

    [PostgreSqlFact]
    public async Task Ficha_DevuelveElOriginalYLaMarca()
    {
        await using var fixture = await PostgreSqlPruebas.CrearAsync(_salida);
        var id = await CrearAsync(fixture, "Filtro de aceite", "W712", "Mann");

        await using var contexto = fixture.CrearContexto();
        var ficha = await new ObtenerArticuloDetalleUseCase(new ArticuloRepositorio(contexto)).EjecutarAsync(id);

        Assert.True(ficha.IsSuccess, ficha.Error);
        Assert.Equal(("W712", "Mann"), (ficha.Value.CodigoOriginal, ficha.Value.Marca));
    }

    [PostgreSqlFact]
    public async Task Busqueda_PorElOriginalExacto_LoEncuentraConPrioridadDeCodigo()
    {
        await using var fixture = await PostgreSqlPruebas.CrearAsync(_salida);
        var buscado = await CrearAsync(fixture, "Filtro de aceite", "W712", "Mann");
        // Un artículo cuyo nombre contiene el texto: va después del que lo tiene como código.
        var porNombre = await CrearAsync(fixture, "Junta W712 de tapa", null, null);
        await CrearAsync(fixture, "Correa", "W7120", null);

        await using var contexto = fixture.CrearContexto();
        var pagina = await new ArticuloRepositorio(contexto).BuscarAsync(new ConsultaArticulos(" w712 "));

        Assert.Equal(new[] { buscado, porNombre }, pagina.Articulos.Select(a => a.Id).ToArray());
    }

    [PostgreSqlFact]
    public async Task Busqueda_CadaResultadoTraeSuOriginalYSuMarca()
    {
        await using var fixture = await PostgreSqlPruebas.CrearAsync(_salida);
        // El mismo original en dos artículos (sin unicidad, D-S8-01): la marca es lo que los distingue en la lista.
        var mann = await CrearAsync(fixture, "Filtro de aceite", "W712", "Mann");
        var fram = await CrearAsync(fixture, "Filtro de aceite", "W712", "Fram");

        await using var contexto = fixture.CrearContexto();
        var pagina = await new ArticuloRepositorio(contexto).BuscarAsync(new ConsultaArticulos("W712"));

        Assert.Equal(new[] { (mann, "W712", "Mann"), (fram, "W712", "Fram") }.OrderBy(t => t.Item1),
            pagina.Articulos.Select(a => (a.Id, a.CodigoOriginal, a.Marca)).OrderBy(t => t.Id));
    }

    [PostgreSqlFact]
    public async Task Busqueda_PorLaMarcaJuntoConElNombre()
    {
        await using var fixture = await PostgreSqlPruebas.CrearAsync(_salida);
        var mann = await CrearAsync(fixture, "Filtro de aceite", null, "Mann Filter");
        await CrearAsync(fixture, "Filtro de aceite", null, "Mahle");
        await CrearAsync(fixture, "Correa", null, "Mann Filter");

        await using var contexto = fixture.CrearContexto();
        var pagina = await new ArticuloRepositorio(contexto).BuscarAsync(new ConsultaArticulos("filtro mann"));

        Assert.Equal(new[] { mann }, pagina.Articulos.Select(a => a.Id).ToArray());
    }

    [PostgreSqlFact]
    public async Task Esquema_UnOriginalOUnaMarcaEnBlanco_LosRechazaElCheck()
    {
        await using var fixture = await PostgreSqlPruebas.CrearAsync(_salida);
        var id = await CrearAsync(fixture, "Filtro de aceite", null, null);

        foreach (var columna in new[] { "codigo_original", "marca" })
        {
            await using var contexto = fixture.CrearContexto();
            var error = await Assert.ThrowsAsync<PostgresException>(() =>
                contexto.Database.ExecuteSqlRawAsync($"UPDATE articulo SET {columna} = '   ' WHERE id = {id}"));
            Assert.Equal(PostgresErrorCodes.CheckViolation, error.SqlState);
        }
    }
}
