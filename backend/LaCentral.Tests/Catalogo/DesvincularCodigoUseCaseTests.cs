using LaCentral.UseCases.Catalogo;
using LaCentral.UseCases.Comun;
using LaCentral.UseCases.Puertos;
using Moq;

namespace LaCentral.Tests.Catalogo;

/// <summary>054b · La lógica de desvincular, con el repositorio simulado. Que la fila se borre o se retire se prueba contra PostgreSQL.</summary>
public class DesvincularCodigoUseCaseTests
{
    private readonly Mock<ICatalogoVinculacionRepositorio> _catalogo = new();
    private readonly Mock<IContextoUsuario> _contexto = new();

    public DesvincularCodigoUseCaseTests()
    {
        _contexto.SetupGet(c => c.UsuarioId).Returns(42);
        _catalogo.Setup(c => c.VinculadoAAsync(3, "GN-100", It.IsAny<CancellationToken>()))
            .ReturnsAsync(new ArticuloVinculadoDto(5, "ART-005", "Bomba"));
        _catalogo.Setup(c => c.BorrarVinculoAsync(3, "GN-100", It.IsAny<CancellationToken>())).ReturnsAsync(true);
        _catalogo.Setup(c => c.RetirarVinculoAsync(3, "GN-100", 42, It.IsAny<CancellationToken>())).ReturnsAsync(true);
    }

    private Task<Result<DesvinculacionDto>> Desvincular(string? codigo = " gn-100 ")
        => new DesvincularCodigoUseCase(_catalogo.Object, _contexto.Object).EjecutarAsync(3, codigo);

    private void NoToca()
    {
        _catalogo.Verify(c => c.BorrarVinculoAsync(It.IsAny<int>(), It.IsAny<string>(), It.IsAny<CancellationToken>()), Times.Never);
        _catalogo.Verify(c => c.RetirarVinculoAsync(It.IsAny<int>(), It.IsAny<string>(), It.IsAny<int>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task CA7_SinFacturas_BorraElCodigoNormalizado_YNoLoRetira()
    {
        var resultado = await Desvincular();

        Assert.True(resultado.IsSuccess, resultado.Error);
        Assert.Equal(new DesvinculacionDto(5, 3, "GN-100", false), resultado.Value);
        _catalogo.Verify(c => c.BorrarVinculoAsync(3, "GN-100", It.IsAny<CancellationToken>()), Times.Once);
        _catalogo.Verify(c => c.RetirarVinculoAsync(It.IsAny<int>(), It.IsAny<string>(), It.IsAny<int>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task CA8_ConFactura_LoRetiraConElUsuarioDeLaSesion_YNoLoBorra()
    {
        _catalogo.Setup(c => c.FiguraEnFacturaAsync(3, "GN-100", 5, It.IsAny<CancellationToken>())).ReturnsAsync(true);

        var resultado = await Desvincular();

        Assert.True(resultado.IsSuccess, resultado.Error);
        Assert.Equal(new DesvinculacionDto(5, 3, "GN-100", true), resultado.Value);
        _catalogo.Verify(c => c.RetirarVinculoAsync(3, "GN-100", 42, It.IsAny<CancellationToken>()), Times.Once);
        _catalogo.Verify(c => c.BorrarVinculoAsync(It.IsAny<int>(), It.IsAny<string>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("   ")]
    public async Task SinCodigo_EsInvalido_YNoToca(string? codigo)
    {
        var resultado = await Desvincular(codigo);
        Assert.Equal(TipoError.Invalido, resultado.Tipo);
        NoToca();
    }

    [Fact]
    public async Task CodigoNoVinculado_EsNoEncontrado_YNoToca()
    {
        var resultado = await Desvincular("OTRO");
        Assert.Equal(TipoError.NoEncontrado, resultado.Tipo);
        NoToca();
    }

    [Fact]
    public async Task CodigoYaRetirado_EsConflicto_YNoToca()
    {
        _catalogo.Setup(c => c.VinculadoAAsync(3, "GN-100", It.IsAny<CancellationToken>()))
            .ReturnsAsync(new ArticuloVinculadoDto(5, "ART-005", "Bomba", Retirado: true));

        var resultado = await Desvincular();

        Assert.Equal(TipoError.Conflicto, resultado.Tipo);
        NoToca();
    }

    // Otro lo desvinculó entre la consulta y la escritura.
    [Fact]
    public async Task SiYaNoEstabaAlBorrar_EsNoEncontrado()
    {
        _catalogo.Setup(c => c.BorrarVinculoAsync(3, "GN-100", It.IsAny<CancellationToken>())).ReturnsAsync(false);
        var resultado = await Desvincular();
        Assert.Equal(TipoError.NoEncontrado, resultado.Tipo);
    }

    [Fact]
    public async Task SiYaNoEstabaVigenteAlRetirar_EsNoEncontrado()
    {
        _catalogo.Setup(c => c.FiguraEnFacturaAsync(3, "GN-100", 5, It.IsAny<CancellationToken>())).ReturnsAsync(true);
        _catalogo.Setup(c => c.RetirarVinculoAsync(3, "GN-100", 42, It.IsAny<CancellationToken>())).ReturnsAsync(false);
        var resultado = await Desvincular();
        Assert.Equal(TipoError.NoEncontrado, resultado.Tipo);
    }
}
