using LaCentral.Tests.Infraestructura;
using LaCentral.UseCases.Comun;
using LaCentral.UseCases.FacturasCompra;
using LaCentral.UseCases.FacturasCompra.Dtos;
using LaCentral.UseCases.Puertos;
using Moq;

namespace LaCentral.Tests.FacturasCompra;

/// <summary>HU-FCO-03 (027) · leer el destino de cada línea para corregirlo: solo ADMINISTRADOR, solo facturas activas.</summary>
public class ConsultarDestinoFacturaCompraUseCaseTests
{
    private static readonly DestinoFacturaCompraDto Destino = new(40, "A-0001-00000001",
        [new LineaDestinoDto(100, "ART-100", "Arandela", 1, 5m)], [new SucursalDestinoDto(1, "Fragueiro"), new SucursalDestinoDto(2, "San Vicente")]);

    private readonly Mock<IFacturaCompraRepositorio> _facturas = new();
    private readonly Mock<IContextoUsuario> _contexto = DoblesBaja.Contexto();

    public ConsultarDestinoFacturaCompraUseCaseTests()
    {
        _contexto.SetupGet(c => c.EsAdministrador).Returns(true);
        _facturas.Setup(f => f.ObtenerDestinoAsync(40, It.IsAny<CancellationToken>())).ReturnsAsync(new DestinoFacturaCompraLeido(true, Destino));
        _facturas.Setup(f => f.ObtenerDestinoAsync(41, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new DestinoFacturaCompraLeido(false, Destino with { Id = 41, Numero = "A-0001-00000002" }));
    }

    private ConsultarDestinoFacturaCompraUseCase Caso() => new(_facturas.Object, _contexto.Object);

    [Fact]
    public async Task UnaFacturaActiva_DevuelveSusLineasYLasSucursalesDestino()
    {
        var resultado = await Caso().EjecutarAsync(40);

        Assert.True(resultado.IsSuccess, resultado.Error);
        Assert.Same(Destino, resultado.Value);
    }

    [Fact]
    public async Task CA004_UnaFacturaAnulada_EsConflicto()
    {
        var resultado = await Caso().EjecutarAsync(41);

        Assert.Equal(TipoError.Conflicto, resultado.Tipo);
        Assert.Contains("A-0001-00000002", resultado.Error);
    }

    [Fact]
    public async Task UnaFacturaQueNoExiste_EsNoEncontrado()
    {
        Assert.Equal(TipoError.NoEncontrado, (await Caso().EjecutarAsync(999)).Tipo);
    }

    [Fact]
    public async Task CA007_UnOperador_EsProhibido_YNoLee()
    {
        _contexto.SetupGet(c => c.EsAdministrador).Returns(false);

        Assert.Equal(TipoError.Prohibido, (await Caso().EjecutarAsync(40)).Tipo);
        _facturas.Verify(f => f.ObtenerDestinoAsync(It.IsAny<int>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task SinUsuarioEnLaSesion_EsNoAutorizado()
    {
        var sinUsuario = DoblesBaja.Contexto(usuarioId: 0);
        sinUsuario.SetupGet(c => c.EsAdministrador).Returns(true);

        Assert.Equal(TipoError.NoAutorizado, (await new ConsultarDestinoFacturaCompraUseCase(_facturas.Object, sinUsuario.Object).EjecutarAsync(40)).Tipo);
    }
}
