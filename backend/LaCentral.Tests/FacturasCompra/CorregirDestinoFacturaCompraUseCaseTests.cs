using LaCentral.Tests.Infraestructura;
using LaCentral.UseCases.Comun;
using LaCentral.UseCases.FacturasCompra;
using LaCentral.UseCases.FacturasCompra.Dtos;
using LaCentral.UseCases.Puertos;
using Moq;

namespace LaCentral.Tests.FacturasCompra;

/// <summary>
/// HU-FCO-03 (027) v1.1, D-S7-26 (Sergio, 29/11/2026): corregir la sucursal de destino de una
/// factura de compra, de toda la factura o línea por línea; mueve el stock; solo ADMINISTRADOR.
/// Lógica del caso de uso con Moq. Que la fila y el stock se escriban lo prueba
/// <c>CorregirDestinoFacturaCompraPostgreSqlTests</c>.
/// </summary>
public class CorregirDestinoFacturaCompraUseCaseTests
{
    private const int Activa = 40;
    private const int Anulada = 41;
    private const short Fragueiro = 1;
    private const short SanVicente = 2;
    private const short Reclamos = 3;

    private readonly Mock<IFacturaCompraRepositorio> _facturas = new();
    private readonly Mock<IArticuloRepositorio> _articulos = new();
    private readonly Mock<INotaCreditoCompraRepositorio> _notas = new();
    private readonly Mock<IUnidadDeTrabajo> _unidad = DoblesBaja.UnidadQueEjecuta();
    private readonly Mock<IContextoUsuario> _contexto = DoblesBaja.Contexto();
    private IReadOnlyList<MovimientoDestino>? _movimientos;
    private List<LineaParaCorregirDestino> _lineas =
    [
        Linea(100, Fragueiro, 5m),
        Linea(200, Fragueiro, 3m),
        Linea(300, SanVicente, 2m),
    ];

    public CorregirDestinoFacturaCompraUseCaseTests()
    {
        _contexto.SetupGet(c => c.EsAdministrador).Returns(true);
        _facturas.Setup(f => f.ObtenerParaCorregirDestinoAsync(Activa, It.IsAny<CancellationToken>()))
            .ReturnsAsync(() => new FacturaCompraParaCorregirDestino(Activa, "A-0001-00000001", true, _lineas));
        _facturas.Setup(f => f.ObtenerParaCorregirDestinoAsync(Anulada, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new FacturaCompraParaCorregirDestino(Anulada, "A-0001-00000002", false, [Linea(100, Fragueiro, 5m)]));
        _facturas.Setup(f => f.ObtenerIdReclamosAsync(It.IsAny<CancellationToken>())).ReturnsAsync(Reclamos);
        _facturas.Setup(f => f.CorregirDestinoAsync(It.IsAny<int>(), It.IsAny<IReadOnlyList<MovimientoDestino>>(), It.IsAny<CancellationToken>()))
            .Callback((int _, IReadOnlyList<MovimientoDestino> m, CancellationToken _) => _movimientos = m)
            .ReturnsAsync(Result.Success());
        _articulos.Setup(a => a.ObtenerSucursalesAsync(It.IsAny<CancellationToken>())).ReturnsAsync([Fragueiro, SanVicente, Reclamos]);
        _notas.Setup(n => n.ObtenerVigentesDeFacturaAsync(It.IsAny<int>(), It.IsAny<CancellationToken>())).ReturnsAsync([]);
    }

    private static LineaParaCorregirDestino Linea(int articulo, short sucursal, decimal cantidad, decimal precio = 100m, decimal descuento = 0m,
            decimal descuento2 = 0m, decimal descuento3 = 0m, decimal descuento4 = 0m, string? codigo = null, decimal? alicuota = null) =>
        new(articulo, sucursal, cantidad, precio, descuento, descuento2, descuento3, descuento4, codigo, alicuota);

    private CorregirDestinoFacturaCompraUseCase Caso() =>
        new(_facturas.Object, _articulos.Object, _unidad.Object, _contexto.Object, _notas.Object);

    private static CorregirDestinoFacturaCompraRequest Toda(short sucursal) => new(sucursal, null);

    private static CorregirDestinoFacturaCompraRequest Lineas(params CambioDestinoLinea[] cambios) => new(null, cambios);

    private void NoSeEscribio() =>
        _facturas.Verify(f => f.CorregirDestinoAsync(It.IsAny<int>(), It.IsAny<IReadOnlyList<MovimientoDestino>>(), It.IsAny<CancellationToken>()), Times.Never);

    private void AssertFallo(Result resultado, TipoError tipo)
    {
        Assert.False(resultado.IsSuccess);
        Assert.Equal(tipo, resultado.Tipo);
        Assert.False(string.IsNullOrWhiteSpace(resultado.Error));
        NoSeEscribio();
    }

    // ---- CA-001 · toda la factura ----

    [Fact]
    public async Task CA001_TodaLaFactura_MueveCadaLineaQueNoEstabaEnEsaSucursal_YDejaLaQueYaEstaba()
    {
        var resultado = await Caso().EjecutarAsync(Activa, Toda(SanVicente));

        Assert.True(resultado.IsSuccess, resultado.Error);
        Assert.Equal(
            [new MovimientoDestino(100, Fragueiro, SanVicente, 5m, false), new MovimientoDestino(200, Fragueiro, SanVicente, 3m, false)],
            _movimientos!);
        _facturas.Verify(f => f.CorregirDestinoAsync(Activa, It.IsAny<IReadOnlyList<MovimientoDestino>>(), It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task CA001_TodaLaFactura_ConElMismoArticuloYaEnLaSucursalNueva_YMismasCondiciones_LasJunta()
    {
        _lineas = [Linea(100, Fragueiro, 5m), Linea(100, SanVicente, 3m)];

        var resultado = await Caso().EjecutarAsync(Activa, Toda(SanVicente));

        Assert.True(resultado.IsSuccess, resultado.Error);
        Assert.Equal([new MovimientoDestino(100, Fragueiro, SanVicente, 5m, true)], _movimientos!);
    }

    [Fact]
    public async Task CA001_SiLaSumaDaJustoLaCantidadMaximaDeUnaLinea_LasJunta()
    {
        _lineas = [Linea(100, Fragueiro, 999_999_998.999m), Linea(100, SanVicente, 1m)];

        var resultado = await Caso().EjecutarAsync(Activa, Toda(SanVicente));

        Assert.True(resultado.IsSuccess, resultado.Error);
        Assert.Equal([new MovimientoDestino(100, Fragueiro, SanVicente, 999_999_998.999m, true)], _movimientos!);
    }

    [Fact]
    public async Task CA001_SiLaSumaPasaPorUnMilesimoLaCantidadMaximaDeUnaLinea_EsInvalido_YNoEscribe()
    {
        _lineas = [Linea(100, Fragueiro, 999_999_999.999m), Linea(100, SanVicente, 0.001m)];

        AssertFallo(await Caso().EjecutarAsync(Activa, Toda(SanVicente)), TipoError.Invalido);
    }

    [Fact]
    public async Task CA001_TodaLaFactura_ConElMismoArticuloDeDosSucursalesALaTercera_LaSegundaSeJuntaConLaPrimera()
    {
        _lineas = [Linea(100, Fragueiro, 5m), Linea(100, Reclamos, 1m)];
        _articulos.Setup(a => a.ObtenerSucursalesAsync(It.IsAny<CancellationToken>())).ReturnsAsync([Fragueiro, SanVicente, Reclamos, 4]);

        var resultado = await Caso().EjecutarAsync(Activa, Toda(4));

        Assert.True(resultado.IsSuccess, resultado.Error);
        Assert.Equal([new MovimientoDestino(100, Fragueiro, 4, 5m, false), new MovimientoDestino(100, Reclamos, 4, 1m, true)], _movimientos!);
    }

    [Theory]
    [InlineData(120, 0, 0, 0, 0)]   // otro precio
    [InlineData(100, 10, 0, 0, 0)]  // otro descuento
    [InlineData(100, 0, 5, 0, 0)]   // otro segundo descuento
    [InlineData(100, 0, 0, 5, 0)]   // otro tercer descuento
    [InlineData(100, 0, 0, 0, 5)]   // otro cuarto descuento
    public async Task CA001_ConElMismoArticuloEnLaSucursalNuevaConOtrasCondiciones_EsConflicto_YNoCambiaNada(
        int precio, int descuento, int descuento2, int descuento3, int descuento4)
    {
        _lineas = [Linea(100, Fragueiro, 5m), Linea(100, SanVicente, 3m, precio, descuento, descuento2, descuento3, descuento4)];

        AssertFallo(await Caso().EjecutarAsync(Activa, Toda(SanVicente)), TipoError.Conflicto);
    }

    // 054b: la línea guarda el código del proveedor; juntar dos con códigos distintos perdería uno.
    [Theory]
    [InlineData("C-1", "C-2")]
    [InlineData(null, "C-2")]
    [InlineData("C-1", null)]   // una línea de antes del 17 o cargada sin código: el de origen se perdería
    public async Task CA001_ConElMismoArticuloEnLaSucursalNuevaConOtroCodigoDeProveedor_EsConflicto_YNoCambiaNada(string? origen, string? destino)
    {
        _lineas = [Linea(100, Fragueiro, 5m, codigo: origen), Linea(100, SanVicente, 3m, codigo: destino)];

        AssertFallo(await Caso().EjecutarAsync(Activa, Toda(SanVicente)), TipoError.Conflicto);
    }

    // 058: cada línea lleva su alícuota; juntar dos con alícuotas distintas cambiaría el IVA de la factura.
    [Theory]
    [InlineData(10.5, 21.0)]
    [InlineData(10.5, null)]
    [InlineData(null, 10.5)]   // sin dato es 21 % (D-S7-29), no la alícuota de la otra línea
    public async Task CA001_ConElMismoArticuloEnLaSucursalNuevaConOtraAlicuota_EsConflicto_YNoCambiaNada(double? origen, double? destino)
    {
        _lineas = [Linea(100, Fragueiro, 5m, alicuota: (decimal?)origen), Linea(100, SanVicente, 3m, alicuota: (decimal?)destino)];

        AssertFallo(await Caso().EjecutarAsync(Activa, Toda(SanVicente)), TipoError.Conflicto);
    }

    // D-S7-29: una línea sin alícuota se lee al 21 %; es la misma que una al 21 %.
    [Fact]
    public async Task CA001_UnaLineaSinAlicuotaYOtraAl21_LasJunta()
    {
        _lineas = [Linea(100, Fragueiro, 5m, alicuota: null), Linea(100, SanVicente, 3m, alicuota: 21m)];

        var resultado = await Caso().EjecutarAsync(Activa, Toda(SanVicente));

        Assert.True(resultado.IsSuccess, resultado.Error);
        Assert.Equal([new MovimientoDestino(100, Fragueiro, SanVicente, 5m, true)], _movimientos!);
    }

    [Fact]
    public async Task CA001_ConElMismoCodigoDeProveedor_LasJunta()
    {
        _lineas = [Linea(100, Fragueiro, 5m, codigo: "C-1"), Linea(100, SanVicente, 3m, codigo: "C-1")];

        var resultado = await Caso().EjecutarAsync(Activa, Toda(SanVicente));

        Assert.True(resultado.IsSuccess, resultado.Error);
        Assert.Equal([new MovimientoDestino(100, Fragueiro, SanVicente, 5m, true)], _movimientos!);
    }

    [Fact]
    public async Task CA001_SiTodaLaFacturaYaEstaEnEsaSucursal_NoHayNadaQueMover_YNoEscribe()
    {
        _lineas = [Linea(100, SanVicente, 5m)];

        var resultado = await Caso().EjecutarAsync(Activa, Toda(SanVicente));

        Assert.True(resultado.IsSuccess, resultado.Error);
        NoSeEscribio();
    }

    // ---- CA-005 · línea por línea ----

    [Fact]
    public async Task CA005_UnaLinea_MueveSoloEsa()
    {
        var resultado = await Caso().EjecutarAsync(Activa, Lineas(new CambioDestinoLinea(200, Fragueiro, SanVicente)));

        Assert.True(resultado.IsSuccess, resultado.Error);
        Assert.Equal([new MovimientoDestino(200, Fragueiro, SanVicente, 3m, false)], _movimientos!);
    }

    [Fact]
    public async Task CA005_DosLineas_ADistintasSucursales_MueveLasDos_EnElOrdenPedido()
    {
        var resultado = await Caso().EjecutarAsync(Activa, Lineas(
            new CambioDestinoLinea(300, SanVicente, Fragueiro), new CambioDestinoLinea(100, Fragueiro, SanVicente)));

        Assert.True(resultado.IsSuccess, resultado.Error);
        Assert.Equal(
            [new MovimientoDestino(300, SanVicente, Fragueiro, 2m, false), new MovimientoDestino(100, Fragueiro, SanVicente, 5m, false)],
            _movimientos!);
    }

    [Fact]
    public async Task CA005_UnaLineaQueQuedaDondeEstaba_NoSeMueve()
    {
        var resultado = await Caso().EjecutarAsync(Activa, Lineas(
            new CambioDestinoLinea(100, Fragueiro, Fragueiro), new CambioDestinoLinea(200, Fragueiro, SanVicente)));

        Assert.True(resultado.IsSuccess, resultado.Error);
        Assert.Equal([new MovimientoDestino(200, Fragueiro, SanVicente, 3m, false)], _movimientos!);
    }

    [Fact]
    public async Task CA005_UnaLineaQueNoEstaEnLaFactura_EsInvalida_YNoCambiaNada()
    {
        AssertFallo(await Caso().EjecutarAsync(Activa, Lineas(new CambioDestinoLinea(100, SanVicente, Fragueiro))), TipoError.Invalido);
    }

    [Fact]
    public async Task CA005_LaMismaLineaDosVeces_EsInvalida_YNoCambiaNada()
    {
        AssertFallo(await Caso().EjecutarAsync(Activa, Lineas(
            new CambioDestinoLinea(100, Fragueiro, SanVicente), new CambioDestinoLinea(100, Fragueiro, SanVicente))), TipoError.Invalido);
    }

    [Fact]
    public async Task CA005_IntercambiarLosDestinosDeUnMismoArticulo_EsInvalido_YNoCambiaNada()
    {
        _lineas = [Linea(100, Fragueiro, 5m), Linea(100, SanVicente, 3m)];

        AssertFallo(await Caso().EjecutarAsync(Activa, Lineas(
            new CambioDestinoLinea(100, Fragueiro, SanVicente), new CambioDestinoLinea(100, SanVicente, Fragueiro))), TipoError.Invalido);
    }

    // ---- uno de los dos modos ----

    [Fact]
    public async Task SinSucursalNiLineas_EsInvalido()
    {
        AssertFallo(await Caso().EjecutarAsync(Activa, new CorregirDestinoFacturaCompraRequest(null, null)), TipoError.Invalido);
        AssertFallo(await Caso().EjecutarAsync(Activa, new CorregirDestinoFacturaCompraRequest(null, [])), TipoError.Invalido);
    }

    [Fact]
    public async Task ConSucursalYLineasALaVez_EsInvalido()
    {
        AssertFallo(await Caso().EjecutarAsync(Activa,
            new CorregirDestinoFacturaCompraRequest(SanVicente, [new CambioDestinoLinea(100, Fragueiro, SanVicente)])), TipoError.Invalido);
    }

    // ---- el destino nuevo ----

    [Fact]
    public async Task UnaSucursalQueNoExiste_EsInvalida()
    {
        AssertFallo(await Caso().EjecutarAsync(Activa, Toda(99)), TipoError.Invalido);
        AssertFallo(await Caso().EjecutarAsync(Activa, Lineas(new CambioDestinoLinea(100, Fragueiro, 99))), TipoError.Invalido);
    }

    [Fact]
    public async Task Reclamos_NoEsDestinoDeUnaCompra_HuFco07Ca008()
    {
        AssertFallo(await Caso().EjecutarAsync(Activa, Toda(Reclamos)), TipoError.Invalido);
        AssertFallo(await Caso().EjecutarAsync(Activa, Lineas(new CambioDestinoLinea(100, Fragueiro, Reclamos))), TipoError.Invalido);
    }

    // ---- CA-004, la factura y sus notas ----

    [Fact]
    public async Task CA004_UnaFacturaAnulada_EsConflicto_YNoCambiaNada()
    {
        AssertFallo(await Caso().EjecutarAsync(Anulada, Toda(SanVicente)), TipoError.Conflicto);
    }

    [Fact]
    public async Task UnaFacturaQueNoExiste_EsNoEncontrado()
    {
        AssertFallo(await Caso().EjecutarAsync(999, Toda(SanVicente)), TipoError.NoEncontrado);
    }

    // Una devolución salió del destino de antes: como en la anulación (D-S6-22), primero se anulan las notas.
    [Fact]
    public async Task ConNotasDeCreditoVigentes_EsConflicto_YNombraLasNotas()
    {
        _notas.Setup(n => n.ObtenerVigentesDeFacturaAsync(Activa, It.IsAny<CancellationToken>())).ReturnsAsync(["NC-0001-00000009"]);

        var resultado = await Caso().EjecutarAsync(Activa, Toda(SanVicente));

        AssertFallo(resultado, TipoError.Conflicto);
        Assert.Contains("NC-0001-00000009", resultado.Error);
    }

    [Fact]
    public async Task LasNotasSeConsultanDentroDeLaUnidadDeTrabajo_AntesDeLeerLasLineas()
    {
        var orden = new List<string>();
        _notas.Setup(n => n.ObtenerVigentesDeFacturaAsync(Activa, It.IsAny<CancellationToken>()))
            .Callback(() => orden.Add("notas")).ReturnsAsync([]);
        _facturas.Setup(f => f.ObtenerParaCorregirDestinoAsync(Activa, It.IsAny<CancellationToken>()))
            .Callback(() => orden.Add("lineas"))
            .ReturnsAsync(new FacturaCompraParaCorregirDestino(Activa, "A-0001-00000001", true, _lineas));

        await Caso().EjecutarAsync(Activa, Toda(SanVicente));

        Assert.Equal(["notas", "lineas"], orden);
        _unidad.Verify(u => u.EjecutarAsync(It.IsAny<Func<CancellationToken, Task<Result>>>(), It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task SiElRepositorioFalla_DevuelveSuError()
    {
        _facturas.Setup(f => f.CorregirDestinoAsync(It.IsAny<int>(), It.IsAny<IReadOnlyList<MovimientoDestino>>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(Result.Failure(TipoError.Invalido, "El stock no se puede mover."));

        var resultado = await Caso().EjecutarAsync(Activa, Toda(SanVicente));

        Assert.Equal(TipoError.Invalido, resultado.Tipo);
        Assert.Equal("El stock no se puede mover.", resultado.Error);
    }

    // ---- CA-007 · solo ADMINISTRADOR ----

    [Fact]
    public async Task CA007_UnOperador_RecibeProhibido_YNoCambiaNada()
    {
        _contexto.SetupGet(c => c.EsAdministrador).Returns(false);

        AssertFallo(await Caso().EjecutarAsync(Activa, Toda(SanVicente)), TipoError.Prohibido);
        _facturas.Verify(f => f.ObtenerParaCorregirDestinoAsync(It.IsAny<int>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task SinUsuarioEnLaSesion_EsNoAutorizado()
    {
        var sinUsuario = DoblesBaja.Contexto(usuarioId: 0);
        sinUsuario.SetupGet(c => c.EsAdministrador).Returns(true);

        var resultado = await new CorregirDestinoFacturaCompraUseCase(
            _facturas.Object, _articulos.Object, _unidad.Object, sinUsuario.Object, _notas.Object).EjecutarAsync(Activa, Toda(SanVicente));

        AssertFallo(resultado, TipoError.NoAutorizado);
    }
}
