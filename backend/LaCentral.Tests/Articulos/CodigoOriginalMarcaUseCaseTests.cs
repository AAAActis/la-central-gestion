using LaCentral.Tests.Infraestructura;
using LaCentral.UseCases.Articulos;
using LaCentral.UseCases.Articulos.Dtos;
using LaCentral.UseCases.Comun;
using LaCentral.UseCases.Entidades;
using LaCentral.UseCases.Puertos;
using Moq;

namespace LaCentral.Tests.Articulos;

/// <summary>
/// C4 (D-S8-01) · lógica del código original y la marca con dobles: largos, normalización y qué se
/// manda a escribir. La persistencia está en CodigoOriginalMarcaPostgreSqlTests.
/// </summary>
public class CodigoOriginalMarcaUseCaseTests
{
    private const int Id = 42;

    private readonly Mock<IArticuloRepositorio> _articulos = new();
    private readonly Mock<IConsultaArticulosRepositorio> _consulta = new();
    private readonly Mock<IProveedorRepositorio> _proveedores = new();
    private readonly Mock<IUnidadDeTrabajo> _unidad = DoblesBaja.UnidadQueEjecuta();
    private readonly Mock<IContextoUsuario> _contexto = DoblesBaja.Contexto();
    private Articulo? _agregado;
    private (CambioTexto? Original, CambioTexto? Marca)? _cambio;

    public CodigoOriginalMarcaUseCaseTests()
    {
        _articulos.Setup(r => r.ObtenerSucursalesAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(new short[] { 1, 2 });
        _articulos.Setup(r => r.AgregarAsync(It.IsAny<Articulo>(), It.IsAny<CancellationToken>()))
            .Callback((Articulo a, CancellationToken _) => _agregado = a)
            .ReturnsAsync(Id);
        _articulos.Setup(r => r.AsignarCodigoInternoAsync(It.IsAny<int>(), It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(true);
        _articulos.Setup(r => r.ActualizarDatosAsync(It.IsAny<int>(), It.IsAny<string>(),
                It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(true);
        _articulos.Setup(r => r.ActualizarOriginalYMarcaAsync(It.IsAny<int>(), It.IsAny<CambioTexto?>(),
                It.IsAny<CambioTexto?>(), It.IsAny<CancellationToken>()))
            .Callback((int _, CambioTexto? o, CambioTexto? m, CancellationToken _) => _cambio = (o, m))
            .Returns(Task.CompletedTask);
        _consulta.Setup(c => c.ObtenerDetallePorIdAsync(Id, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new ArticuloDetalleConsultaDto(Id, "LC-000042", "Filtro", true, null, null,
                Array.Empty<CodigoProveedorConsultaDto>(), Array.Empty<StockSucursalConsultaDto>(),
                Array.Empty<PrecioModalidadConsultaDto>(), CodigoOriginal: "W712", Marca: "Mann"));
        _contexto.SetupGet(c => c.EsAdministrador).Returns(false);
    }

    private Task<Result<CrearArticuloResponse>> CrearAsync(string? original, string? marca) =>
        new CrearArticuloUseCase(_articulos.Object, _consulta.Object, _proveedores.Object, _unidad.Object)
            .EjecutarAsync(new CrearArticuloRequest("Filtro", Array.Empty<CodigoProveedorRequest>(), original, marca));

    private Task<Result> ModificarAsync(string? original, string? marca) =>
        new ModificarArticuloUseCase(_articulos.Object, _consulta.Object, _proveedores.Object, _unidad.Object,
                _contexto.Object)
            .EjecutarAsync(Id, new ModificarArticuloRequest("Filtro", null, null, original, marca));

    private void NoSeModifico()
    {
        _articulos.Verify(r => r.ActualizarDatosAsync(It.IsAny<int>(), It.IsAny<string>(),
            It.IsAny<string>(), It.IsAny<CancellationToken>()), Times.Never);
        _articulos.Verify(r => r.ActualizarOriginalYMarcaAsync(It.IsAny<int>(), It.IsAny<CambioTexto?>(),
            It.IsAny<CambioTexto?>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    // ---- Alta ----

    [Fact]
    public async Task Alta_OriginalDe61_EsInvalidoYNoSeEscribe()
    {
        var resultado = await CrearAsync(new string('A', 61), null);

        Assert.Equal(TipoError.Invalido, resultado.Tipo);
        _articulos.Verify(r => r.AgregarAsync(It.IsAny<Articulo>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task Alta_MarcaDe61_EsInvalidaYNoSeEscribe()
    {
        var resultado = await CrearAsync(null, new string('m', 61));

        Assert.Equal(TipoError.Invalido, resultado.Tipo);
        _articulos.Verify(r => r.AgregarAsync(It.IsAny<Articulo>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task Alta_ElLargoSeMideDespuesDeNormalizar()
    {
        var resultado = await CrearAsync("  " + new string('a', 60) + "  ", "  " + new string('m', 60) + "  ");

        Assert.True(resultado.IsSuccess, resultado.Error);
        Assert.Equal(new string('A', 60), _agregado!.CodigoOriginal);
        Assert.Equal(new string('m', 60), _agregado.Marca);
    }

    // ---- Modificación ----

    [Fact]
    public async Task Modificacion_OriginalDe61_EsInvalidoYNoSeEscribe()
    {
        var resultado = await ModificarAsync(new string('A', 61), null);

        Assert.Equal(TipoError.Invalido, resultado.Tipo);
        NoSeModifico();
    }

    [Fact]
    public async Task Modificacion_MarcaDe61_EsInvalidaYNoSeEscribe()
    {
        var resultado = await ModificarAsync(null, new string('m', 61));

        Assert.Equal(TipoError.Invalido, resultado.Tipo);
        NoSeModifico();
    }

    [Fact]
    public async Task Modificacion_SinOriginalNiMarca_NoLosEscribe()
    {
        Assert.True((await ModificarAsync(null, null)).IsSuccess);

        _articulos.Verify(r => r.ActualizarOriginalYMarcaAsync(It.IsAny<int>(), It.IsAny<CambioTexto?>(),
            It.IsAny<CambioTexto?>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task Modificacion_SoloLaMarca_MandaElOriginalSinCambio()
    {
        Assert.True((await ModificarAsync(null, " Mahle ")).IsSuccess);

        Assert.Equal(((CambioTexto?)null, new CambioTexto("Mahle")), _cambio);
    }

    [Fact]
    public async Task Modificacion_VacioOEspacios_BorraLaColumna()
    {
        Assert.True((await ModificarAsync("   ", "")).IsSuccess);

        Assert.Equal((new CambioTexto(null), new CambioTexto(null)), _cambio);
    }
}
