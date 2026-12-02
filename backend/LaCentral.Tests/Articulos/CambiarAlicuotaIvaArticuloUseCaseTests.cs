using LaCentral.Tests.Infraestructura;
using LaCentral.UseCases.Articulos;
using LaCentral.UseCases.Comun;
using LaCentral.UseCases.Iva;
using LaCentral.UseCases.Puertos;
using Moq;

namespace LaCentral.Tests.Articulos;

/// <summary>058 CA-002: la alícuota de IVA por defecto del artículo. Que la fila cambie se prueba contra PostgreSQL.</summary>
public class CambiarAlicuotaIvaArticuloUseCaseTests
{
    private readonly Mock<IArticuloRepositorio> _articulos = new();

    public CambiarAlicuotaIvaArticuloUseCaseTests()
        => _articulos.Setup(a => a.CambiarAlicuotaIvaAsync(7, It.IsAny<decimal>(), It.IsAny<CancellationToken>())).ReturnsAsync(true);

    private CambiarAlicuotaIvaArticuloUseCase Caso(int usuario = 1, AlicuotasIva? alicuotas = null)
        => new(_articulos.Object, DoblesBaja.Contexto(usuario).Object, alicuotas);

    [Fact]
    public async Task CA002_UnaHabilitada_SeGuarda()
    {
        var resultado = await Caso().EjecutarAsync(7, 10.5m);

        Assert.True(resultado.IsSuccess, resultado.Error);
        _articulos.Verify(a => a.CambiarAlicuotaIvaAsync(7, 10.5m, It.IsAny<CancellationToken>()), Times.Once);
    }

    [Theory]
    [InlineData(27)]
    [InlineData(null)]
    public async Task CA001_UnaQueNoEstaHabilitada_OSinDato_Invalido_YNoEscribe(int? alicuota)
    {
        var resultado = await Caso().EjecutarAsync(7, alicuota);

        Assert.Equal((false, TipoError.Invalido), (resultado.IsSuccess, resultado.Tipo));
        _articulos.Verify(a => a.CambiarAlicuotaIvaAsync(It.IsAny<int>(), It.IsAny<decimal>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task CA001_UnaNuevaEnLaConfiguracion_Entra()
        => Assert.True((await Caso(alicuotas: new AlicuotasIva([21m, 27m])).EjecutarAsync(7, 27m)).IsSuccess);

    [Fact]
    public async Task ArticuloInexistente_NoEncontrado()
    {
        var resultado = await Caso().EjecutarAsync(8, 21m);

        Assert.Equal((false, TipoError.NoEncontrado), (resultado.IsSuccess, resultado.Tipo));
    }

    [Fact]
    public async Task SinUsuarioEnLaSesion_NoAutorizado_YNoEscribe()
    {
        var resultado = await Caso(usuario: 0).EjecutarAsync(7, 21m);

        Assert.Equal((false, TipoError.NoAutorizado), (resultado.IsSuccess, resultado.Tipo));
        _articulos.Verify(a => a.CambiarAlicuotaIvaAsync(It.IsAny<int>(), It.IsAny<decimal>(), It.IsAny<CancellationToken>()), Times.Never);
    }
}
