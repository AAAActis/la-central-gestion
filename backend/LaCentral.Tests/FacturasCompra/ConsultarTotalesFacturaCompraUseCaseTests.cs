using LaCentral.UseCases.Comun;
using LaCentral.UseCases.Entidades;
using LaCentral.UseCases.FacturasCompra;
using LaCentral.UseCases.Iva;
using LaCentral.UseCases.Puertos;
using Moq;

namespace LaCentral.Tests.FacturasCompra;

/// <summary>058 CA-004: los totales de una factura ya registrada, con el IVA discriminado por alícuota.</summary>
public class ConsultarTotalesFacturaCompraUseCaseTests
{
    private readonly Mock<IFacturaCompraRepositorio> _facturas = new();

    private static FacturaCompra Factura(string tipo) => new()
    {
        Id = 9, TipoComprobante = tipo, PercepcionIva = 3m, PercepcionIibb = 1m, PercepcionMunicipal = 0.5m, PercepcionGanancias = 0.25m,
        Lineas =
        [
            // 2 × (100 − 10 %) = 180 al 21 %; 1 × 50 = 50 al 10,5 %.
            new FacturaCompraDetalle { ArticuloId = 1, Cantidad = 2m, PrecioUnitario = 100m, DescuentoPorcentaje = 10m, AlicuotaIva = 21m },
            new FacturaCompraDetalle { ArticuloId = 2, Cantidad = 1m, PrecioUnitario = 50m, AlicuotaIva = 10.5m },
        ],
    };

    private ConsultarTotalesFacturaCompraUseCase Caso() => new(_facturas.Object);

    [Fact]
    public async Task CA004_UnaA_DiscriminaPorAlicuotaConLoQueGuardoCadaLinea()
    {
        _facturas.Setup(f => f.ObtenerParaTotalesAsync(9, It.IsAny<CancellationToken>())).ReturnsAsync(Factura("A"));

        var resultado = await Caso().EjecutarAsync(9);

        Assert.True(resultado.IsSuccess, resultado.Error);
        // IVA 37,80 + 5,25 = 43,05; percepciones 3 + 1 + 0,5 + 0,25 = 4,75; total 230 + 43,05 + 4,75.
        Assert.Equal((230m, 43.05m, 4.75m, 277.80m), (resultado.Value.Neto, resultado.Value.Iva, resultado.Value.Percepciones, resultado.Value.Total));
        Assert.Equal([new IvaPorAlicuota(21m, 180m, 37.80m), new IvaPorAlicuota(10.5m, 50m, 5.25m)], resultado.Value.Alicuotas!);
    }

    [Fact]
    public async Task CA004_UnaB_NoDiscriminaIva()
    {
        _facturas.Setup(f => f.ObtenerParaTotalesAsync(9, It.IsAny<CancellationToken>())).ReturnsAsync(Factura("B"));

        var resultado = await Caso().EjecutarAsync(9);

        Assert.True(resultado.IsSuccess, resultado.Error);
        Assert.Equal((0m, 234.75m), (resultado.Value.Iva, resultado.Value.Total));
        Assert.NotNull(resultado.Value.Alicuotas);
        Assert.Empty(resultado.Value.Alicuotas);
    }

    [Fact]
    public async Task FacturaInexistente_NoEncontrado()
    {
        var resultado = await Caso().EjecutarAsync(99);

        Assert.Equal((false, TipoError.NoEncontrado), (resultado.IsSuccess, resultado.Tipo));
    }
}
