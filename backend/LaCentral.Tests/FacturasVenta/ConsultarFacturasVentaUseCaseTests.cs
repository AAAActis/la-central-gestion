using LaCentral.UseCases.Comun;
using LaCentral.UseCases.FacturasVenta;
using LaCentral.UseCases.FacturasVenta.Dtos;
using LaCentral.UseCases.Puertos;
using Moq;

namespace LaCentral.Tests.FacturasVenta;

/// <summary>
/// HU-FVE-02 (022), lógica del caso de uso con Moq. El filtrado, el orden y el total los prueba PostgreSQL
/// (<see cref="ConsultarFacturasVentaPostgreSqlTests"/>).
/// </summary>
public class ConsultarFacturasVentaUseCaseTests
{
    private readonly Mock<IFacturaVentaRepositorio> _facturas = new();
    private FiltroFacturasVenta? _pedido;

    private static readonly FacturaVentaResumen Una =
        new(5, 7, "Cliente", "0003-00000001", new DateOnly(2026, 12, 1), 1, "Fragueiro", "EFECTIVO", 100m, false);

    private static readonly FacturaVentaDetalleDto Detalle =
        new(5, 7, "Cliente", "0003-00000001", new DateOnly(2026, 12, 1), 1, "Fragueiro", "EFECTIVO", null, null, true, 100m,
            false, null, null, [new(9, "LC-000009", "Artículo", 1m, 100m, 100m)]);

    public ConsultarFacturasVentaUseCaseTests()
    {
        _facturas.Setup(f => f.BuscarAsync(It.IsAny<FiltroFacturasVenta>(), It.IsAny<int>(), It.IsAny<int>(), It.IsAny<CancellationToken>()))
            .Callback((FiltroFacturasVenta f, int _, int _, CancellationToken _) => _pedido = f)
            .ReturnsAsync((new[] { Una }, 31));
        _facturas.Setup(f => f.ObtenerDetalleAsync(5, It.IsAny<CancellationToken>())).ReturnsAsync(Detalle);
    }

    private ConsultarFacturasVentaUseCase Caso() => new(_facturas.Object);

    private void NoBusco() => _facturas.Verify(f => f.BuscarAsync(It.IsAny<FiltroFacturasVenta>(), It.IsAny<int>(),
        It.IsAny<int>(), It.IsAny<CancellationToken>()), Times.Never);

    // ---- Listado ----

    [Fact]
    public async Task DevuelveLaPaginaDelRepositorio_ConElNumeroSinEspacios()
    {
        var desde = new DateOnly(2026, 12, 1);
        var hasta = new DateOnly(2026, 12, 31);
        var resultado = await Caso().BuscarAsync(new FiltroFacturasVenta(7, "  0003-00000001 ", desde, hasta), 2, 10);

        Assert.True(resultado.IsSuccess, resultado.Error);
        Assert.Equal((31, 2, 10), (resultado.Value.Total, resultado.Value.Pagina, resultado.Value.TamanoPagina));
        Assert.Equal(Una, Assert.Single(resultado.Value.Items));
        Assert.Equal(new FiltroFacturasVenta(7, "0003-00000001", desde, hasta), _pedido);
        _facturas.Verify(f => f.BuscarAsync(It.IsAny<FiltroFacturasVenta>(), 2, 10, It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task SinParametros_PrimeraPaginaDe20()
    {
        Assert.True((await Caso().BuscarAsync(new FiltroFacturasVenta())).IsSuccess);

        _facturas.Verify(f => f.BuscarAsync(new FiltroFacturasVenta(), 1, 20, It.IsAny<CancellationToken>()), Times.Once);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public async Task UnNumeroEnBlanco_NoFiltraPorNumero(string? numero)
    {
        await Caso().BuscarAsync(new FiltroFacturasVenta(Numero: numero));

        Assert.Null(_pedido!.Numero);
    }

    [Theory]
    [InlineData(0, 20)]
    [InlineData(1, 0)]
    [InlineData(1, 101)]
    // (pagina - 1) × tamaño desbordaría el int del Skip.
    [InlineData(30_000_000, 100)]
    public async Task PaginaInvalida_Invalido(int pagina, int tamano)
    {
        var resultado = await Caso().BuscarAsync(new FiltroFacturasVenta(), pagina, tamano);

        Assert.Equal(TipoError.Invalido, resultado.Tipo);
        NoBusco();
    }

    [Theory]
    [InlineData(1, 1)]
    [InlineData(1, 100)]
    // El último Skip que entra en un int: (21.474.837 − 1) × 100 = 2.147.483.600.
    [InlineData(21_474_837, 100)]
    public async Task PaginaEnLosBordes_EsValida(int pagina, int tamano)
        => Assert.True((await Caso().BuscarAsync(new FiltroFacturasVenta(), pagina, tamano)).IsSuccess);

    // CA-003: un rango con el desde después del hasta no devuelve nada útil: se avisa.
    [Fact]
    public async Task RangoInvertido_Invalido()
    {
        var resultado = await Caso().BuscarAsync(new FiltroFacturasVenta(Desde: new DateOnly(2026, 12, 31), Hasta: new DateOnly(2026, 12, 1)));

        Assert.Equal(TipoError.Invalido, resultado.Tipo);
        Assert.Contains("fechas", resultado.Error);
        NoBusco();
    }

    [Fact]
    public async Task UnRangoDeUnSoloDia_EsValido()
    {
        var dia = new DateOnly(2026, 12, 1);
        Assert.True((await Caso().BuscarAsync(new FiltroFacturasVenta(Desde: dia, Hasta: dia))).IsSuccess);
    }

    // ---- Una factura ----

    [Fact]
    public async Task Obtener_Existente_LaDevuelve()
    {
        var resultado = await Caso().ObtenerAsync(5);

        Assert.True(resultado.IsSuccess, resultado.Error);
        Assert.Same(Detalle, resultado.Value);
    }

    [Fact]
    public async Task Obtener_Inexistente_NoEncontrado()
    {
        var resultado = await Caso().ObtenerAsync(6);

        Assert.Equal(TipoError.NoEncontrado, resultado.Tipo);
        Assert.False(string.IsNullOrWhiteSpace(resultado.Error));
    }
}
