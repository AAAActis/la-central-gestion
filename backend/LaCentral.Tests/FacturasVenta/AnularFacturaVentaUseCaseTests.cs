using LaCentral.Tests.Infraestructura;
using LaCentral.UseCases.Comun;
using LaCentral.UseCases.FacturasVenta;
using LaCentral.UseCases.FacturasVenta.Dtos;
using LaCentral.UseCases.Puertos;
using Moq;

namespace LaCentral.Tests.FacturasVenta;

/// <summary>
/// HU-FVE-04 (024), lógica del caso de uso con Moq. Anula quien está en la sesión, si es ADMINISTRADOR
/// (P8-04, provisoria D-S8-03). Que la factura quede anulada y el stock vuelva, y que no quede nada si algo
/// falla, se prueba contra PostgreSQL (<see cref="AnularFacturaVentaPostgreSqlTests"/>).
/// </summary>
public class AnularFacturaVentaUseCaseTests
{
    private const int FacturaActiva = 50;
    private const int FacturaAnulada = 51;

    private readonly Mock<IFacturaVentaRepositorio> _facturas = new();
    private Mock<IUnidadDeTrabajo> _unidad = DoblesBaja.UnidadQueEjecuta();
    private Mock<IContextoUsuario> _contexto = DoblesBaja.Contexto();
    private AnulacionFacturaVenta? _anulacion;

    private static readonly DateTimeOffset Ahora = new(2026, 12, 13, 15, 30, 0, TimeSpan.Zero);

    private sealed class RelojFijo(DateTimeOffset ahora) : TimeProvider
    {
        public override DateTimeOffset GetUtcNow() => ahora;
    }

    public AnularFacturaVentaUseCaseTests()
    {
        _facturas.Setup(f => f.ObtenerParaAnularAsync(FacturaActiva, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new FacturaVentaParaAnular(FacturaActiva, "0003-00000001", true));
        _facturas.Setup(f => f.ObtenerParaAnularAsync(FacturaAnulada, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new FacturaVentaParaAnular(FacturaAnulada, "0003-00000002", false));
        _facturas.Setup(f => f.AnularConEfectosAsync(It.IsAny<AnulacionFacturaVenta>(), It.IsAny<CancellationToken>()))
            .Callback((AnulacionFacturaVenta a, CancellationToken _) => _anulacion = a)
            .ReturnsAsync(Result.Success());
        _contexto.SetupGet(c => c.EsAdministrador).Returns(true);
    }

    private AnularFacturaVentaUseCase Caso() =>
        new(_facturas.Object, _unidad.Object, _contexto.Object, new RelojFijo(Ahora));

    private static AnularFacturaVentaRequest Pedido(string? motivo = " El cliente no retiró ") => new(motivo);

    private void NoSeAnulo() =>
        _facturas.Verify(f => f.AnularConEfectosAsync(It.IsAny<AnulacionFacturaVenta>(), It.IsAny<CancellationToken>()), Times.Never);

    private void AssertFallo(Result resultado, TipoError tipo)
    {
        Assert.False(resultado.IsSuccess);
        Assert.Equal(tipo, resultado.Tipo);
        Assert.False(string.IsNullOrWhiteSpace(resultado.Error));
        NoSeAnulo();
    }

    // ---- CA-001 ----

    [Fact]
    public async Task CA001_AnulaConMotivoRecortadoQuienAnuloYLaHoraDelReloj()
    {
        var resultado = await Caso().EjecutarAsync(FacturaActiva, Pedido());

        Assert.True(resultado.IsSuccess, resultado.Error);
        Assert.Equal(new AnulacionFacturaVenta(FacturaActiva, "El cliente no retiró", DoblesBaja.UsuarioEnSesion, Ahora.UtcDateTime),
            _anulacion);
    }

    [Fact]
    public async Task CA001_LaEscrituraVaDentroDeLaUnidadDeTrabajo()
    {
        _unidad = DoblesBaja.UnidadQueNoEjecuta();

        await Caso().EjecutarAsync(FacturaActiva, Pedido());

        NoSeAnulo();
        _unidad.Verify(u => u.EjecutarAsync(It.IsAny<Func<CancellationToken, Task<Result>>>(), It.IsAny<CancellationToken>()), Times.Once);
    }

    // ---- CA-002: el motivo es obligatorio ----

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public async Task CA002_SinMotivo_Invalido(string? motivo)
    {
        var resultado = await Caso().EjecutarAsync(FacturaActiva, Pedido(motivo));

        AssertFallo(resultado, TipoError.Invalido);
        Assert.Contains("motivo", resultado.Error);
    }

    [Fact]
    public async Task CA002_PedidoNulo_Invalido()
        => AssertFallo(await Caso().EjecutarAsync(FacturaActiva, null!), TipoError.Invalido);

    // ---- CA-004: ya anulada ----

    [Fact]
    public async Task CA004_FacturaYaAnulada_ConflictoQueLaNombra()
    {
        var resultado = await Caso().EjecutarAsync(FacturaAnulada, Pedido());

        AssertFallo(resultado, TipoError.Conflicto);
        Assert.Contains("0003-00000002", resultado.Error);
    }

    // ---- Precondiciones ----

    [Fact]
    public async Task FacturaInexistente_NoEncontrado()
        => AssertFallo(await Caso().EjecutarAsync(999, Pedido()), TipoError.NoEncontrado);

    [Fact]
    public async Task SinUsuarioEnLaSesion_NoAutorizado()
    {
        _contexto = DoblesBaja.Contexto(0);
        AssertFallo(await Caso().EjecutarAsync(FacturaActiva, Pedido()), TipoError.NoAutorizado);
    }

    // P8-04 (provisoria): un OPERADOR recibe 403 y no cambia nada, aunque además falte el motivo.
    [Theory]
    [InlineData(" El cliente no retiró ")]
    [InlineData(null)]
    public async Task P804_UnOperador_Prohibido(string? motivo)
    {
        _contexto = DoblesBaja.Contexto();
        AssertFallo(await Caso().EjecutarAsync(FacturaActiva, Pedido(motivo)), TipoError.Prohibido);
    }

    // ---- CA-005: si el repositorio rechaza, el fallo sube tal cual ----

    [Fact]
    public async Task CA005_SiLaDevolucionFalla_DevuelveElFallo()
    {
        _facturas.Setup(f => f.AnularConEfectosAsync(It.IsAny<AnulacionFacturaVenta>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(Result.Failure(TipoError.Invalido, "El stock no entra en su columna."));

        var resultado = await Caso().EjecutarAsync(FacturaActiva, Pedido());

        Assert.Equal((TipoError.Invalido, "El stock no entra en su columna."), (resultado.Tipo, resultado.Error));
    }
}
