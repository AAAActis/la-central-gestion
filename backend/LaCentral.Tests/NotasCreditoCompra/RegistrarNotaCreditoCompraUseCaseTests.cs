using LaCentral.Tests.Infraestructura;
using LaCentral.UseCases.Comun;
using LaCentral.UseCases.Entidades;
using LaCentral.UseCases.NotasCreditoCompra;
using LaCentral.UseCases.NotasCreditoCompra.Dtos;
using LaCentral.UseCases.Iva;
using LaCentral.UseCases.Puertos;
using Moq;

namespace LaCentral.Tests.NotasCreditoCompra;

/// <summary>
/// HU-FCO-07 (057) · lógica del caso de uso con dobles. Que la nota, su relación con las
/// facturas y el stock se escriban, y que el costo no cambie, se prueba contra PostgreSQL.
/// </summary>
public class RegistrarNotaCreditoCompraUseCaseTests
{
    private const int ProveedorActivo = 10;
    private const int ProveedorInactivo = 11;
    private const int OtroProveedor = 99;
    private const int IdGenerado = 701;
    private const short Reclamos = 3;

    private readonly Mock<INotaCreditoCompraRepositorio> _notas = new();
    private readonly Mock<IProveedorRepositorio> _proveedores = new();
    private readonly Mock<IFacturaCompraRepositorio> _facturas = new();
    private readonly Mock<IArticuloRepositorio> _articulos = new();
    private readonly Mock<IUnidadDeTrabajo> _unidad = DoblesBaja.UnidadQueEjecuta();
    private Mock<IContextoUsuario> _contexto = DoblesBaja.Contexto();
    private NotaCreditoCompra? _registrada;

    private static readonly FacturaParaNotaCredito[] Facturas =
    [
        new(501, ProveedorActivo, true),
        new(502, ProveedorActivo, true),
        new(503, OtroProveedor, true),
        new(504, ProveedorActivo, false),
        new(505, ProveedorInactivo, true)
    ];

    public RegistrarNotaCreditoCompraUseCaseTests()
    {
        _proveedores.Setup(p => p.ObtenerDetallePorIdAsync(ProveedorActivo, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new Proveedor { Id = ProveedorActivo, RazonSocial = "Proveedor activo", Activo = true });
        _proveedores.Setup(p => p.ObtenerDetallePorIdAsync(ProveedorInactivo, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new Proveedor
            {
                Id = ProveedorInactivo, RazonSocial = "Proveedor inactivo", Activo = false,
                MotivoBaja = "Cerró", FechaBaja = DateTime.UtcNow
            });
        _notas.Setup(n => n.ObtenerFacturasAsync(It.IsAny<IReadOnlyCollection<int>>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((IReadOnlyCollection<int> ids, CancellationToken _) => Facturas.Where(f => ids.Contains(f.Id)).ToList());
        _notas.Setup(n => n.ExisteNumeroAsync(It.IsAny<int>(), It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(false);
        _notas.Setup(n => n.RegistrarConEfectosAsync(It.IsAny<NotaCreditoCompra>(), It.IsAny<CancellationToken>()))
            .Callback((NotaCreditoCompra n, CancellationToken _) => _registrada = n)
            .ReturnsAsync(Result<int>.Success(IdGenerado));
        _facturas.Setup(f => f.ObtenerEstadoArticulosAsync(It.IsAny<IReadOnlyCollection<int>>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new Dictionary<int, bool> { [100] = true, [200] = true, [300] = false });
        LoCompradoYDevueltoEs(new(100, 10m, 0m), new(200, 10m, 0m), new(300, 5m, 0m));
        _articulos.Setup(a => a.ObtenerSucursalesAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(new short[] { 1, 2, Reclamos });
    }

    private void LoCompradoYDevueltoEs(params CompradoYDevuelto[] filas) =>
        _notas.Setup(n => n.ObtenerCompradoYDevueltoAsync(It.IsAny<IReadOnlyCollection<int>>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(filas);

    private RegistrarNotaCreditoCompraUseCase Caso() =>
        new(_notas.Object, _proveedores.Object, _facturas.Object, _articulos.Object, _unidad.Object, _contexto.Object);

    private static LineaNotaCreditoCompraRequest Linea(int articuloId = 100, short origen = 1, decimal cantidad = 2m) =>
        new(articuloId, origen, cantidad);

    private static RegistrarNotaCreditoCompraRequest Bonificacion(
        int proveedorId = ProveedorActivo, string numero = " 0010-00021495 ", decimal importe = 115040m,
        decimal? iva = null, decimal? iibb = null, IReadOnlyList<int>? facturas = null,
        IReadOnlyList<LineaNotaCreditoCompraRequest>? lineas = null, string? clase = "BONIFICACION") =>
        new(proveedorId, numero, new DateOnly(2026, 11, 5), clase, importe, iva, iibb, null, null,
            facturas ?? [501], lineas);

    private static RegistrarNotaCreditoCompraRequest Devolucion(IReadOnlyList<LineaNotaCreditoCompraRequest>? lineas) =>
        Bonificacion(clase: "DEVOLUCION", lineas: lineas);

    private void NoSeEscribioNada() =>
        _notas.Verify(n => n.RegistrarConEfectosAsync(It.IsAny<NotaCreditoCompra>(), It.IsAny<CancellationToken>()), Times.Never);

    private async Task Rechaza(RegistrarNotaCreditoCompraRequest request, TipoError tipo)
    {
        var resultado = await Caso().EjecutarAsync(request);

        Assert.False(resultado.IsSuccess);
        Assert.Equal(tipo, resultado.Tipo);
        Assert.False(string.IsNullOrWhiteSpace(resultado.Error));
        NoSeEscribioNada();
    }

    // ---- CA-003 y CA-004 · bonificación ----

    [Fact]
    public async Task Bonificacion_SeRegistraConElNumeroExacto_SinLineas_YConSusFacturas()
    {
        var resultado = await Caso().EjecutarAsync(Bonificacion(iva: 1.5m, facturas: [501, 502]));

        Assert.True(resultado.IsSuccess, resultado.Error);
        Assert.Equal(IdGenerado, resultado.Value.Id);
        Assert.NotNull(_registrada);
        Assert.Equal((ProveedorActivo, "0010-00021495", NotaCreditoCompra.Bonificacion, 115040m, (decimal?)1.5m),
            (_registrada.ProveedorId, _registrada.Numero, _registrada.Clase, _registrada.ImporteNeto, _registrada.PercepcionIva));
        Assert.Equal(new DateOnly(2026, 11, 5), _registrada.FechaEmision);
        Assert.Equal([501, 502], _registrada.FacturaIds);
        Assert.Empty(_registrada.Lineas);
        Assert.Equal(DoblesBaja.UsuarioEnSesion, _registrada.UsuarioId);
        Assert.False(_registrada.DesdePdf);
    }

    [Fact]
    public async Task LaClaseSeNormaliza_MinusculasYEspacios()
    {
        var resultado = await Caso().EjecutarAsync(Bonificacion(clase: " bonificacion "));

        Assert.True(resultado.IsSuccess, resultado.Error);
        Assert.Equal(NotaCreditoCompra.Bonificacion, _registrada?.Clase);
    }

    [Fact]
    public async Task Bonificacion_ConLineas_Invalido_PorqueNoMueveStock()
        => await Rechaza(Bonificacion(lineas: [Linea()]), TipoError.Invalido);

    // ---- CA-005 · devolución ----

    [Fact]
    public async Task Devolucion_RegistraCadaLineaConSuOrigen_ElMismoArticuloPuedeSalirDeDosOrigenes()
    {
        var resultado = await Caso().EjecutarAsync(Devolucion([Linea(100, 1, 2m), Linea(100, Reclamos, 1.5m), Linea(200, 2, 1m)]));

        Assert.True(resultado.IsSuccess, resultado.Error);
        Assert.Equal(NotaCreditoCompra.Devolucion, _registrada?.Clase);
        Assert.Equal([(100, (short)1, 2m), (100, Reclamos, 1.5m), (200, (short)2, 1m)],
            _registrada!.Lineas.Select(l => (l.ArticuloId, l.SucursalId, l.Cantidad)));
    }

    [Fact]
    public async Task Devolucion_DeUnArticuloDadoDeBaja_SeRegistra()
    {
        // Se devuelve lo que se compró, aunque después se haya dado de baja.
        var resultado = await Caso().EjecutarAsync(Devolucion([Linea(300)]));

        Assert.True(resultado.IsSuccess, resultado.Error);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task Devolucion_SinLineas_Invalido(bool vacia)
        => await Rechaza(Devolucion(vacia ? [] : null), TipoError.Invalido);

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    [InlineData(0.0001)]   // NUMERIC(12,3)
    [InlineData(1000000000)]
    public async Task Devolucion_CantidadQueNoEntra_Invalido(decimal cantidad)
        => await Rechaza(Devolucion([Linea(cantidad: cantidad)]), TipoError.Invalido);

    [Fact]
    public async Task Devolucion_ArticuloInexistente_Invalido()
        => await Rechaza(Devolucion([Linea(articuloId: 999)]), TipoError.Invalido);

    [Fact]
    public async Task Devolucion_OrigenInexistente_Invalido()
        => await Rechaza(Devolucion([Linea(origen: 9)]), TipoError.Invalido);

    [Fact]
    public async Task Devolucion_ElMismoArticuloDosVecesDelMismoOrigen_Invalido()
        => await Rechaza(Devolucion([Linea(100, 1, 1m), Linea(100, 1, 2m)]), TipoError.Invalido);

    // ---- CA-014 · cantidades (D-S6-25) ----

    [Fact]
    public async Task Devolucion_DeUnArticuloQueNoFiguraEnLasFacturas_Invalido()
    {
        LoCompradoYDevueltoEs(new CompradoYDevuelto(100, 10m, 0m));

        var resultado = await Caso().EjecutarAsync(Devolucion([Linea(100), Linea(200)]));

        Assert.Equal((false, TipoError.Invalido), (resultado.IsSuccess, resultado.Tipo));
        Assert.Contains("200", resultado.Error);
        NoSeEscribioNada();
    }

    [Fact]
    public async Task Devolucion_QuePasaLoComprado_ContandoLoYaDevuelto_Invalido_YDiceCuantoQueda()
    {
        LoCompradoYDevueltoEs(new CompradoYDevuelto(100, 10m, 7m));

        var resultado = await Caso().EjecutarAsync(Devolucion([Linea(100, cantidad: 3.001m)]));

        Assert.Equal((false, TipoError.Invalido), (resultado.IsSuccess, resultado.Tipo));
        Assert.Contains("hasta 3", resultado.Error);
        NoSeEscribioNada();
    }

    [Fact]
    public async Task Devolucion_JustoHastaLoQueQueda_SeRegistra()
    {
        LoCompradoYDevueltoEs(new CompradoYDevuelto(100, 10m, 7m));

        var resultado = await Caso().EjecutarAsync(Devolucion([Linea(100, cantidad: 3m)]));

        Assert.True(resultado.IsSuccess, resultado.Error);
    }

    [Fact]
    public async Task Devolucion_LaCantidadSeSumaPorArticulo_AunqueSalgaDeDosOrigenes()
    {
        LoCompradoYDevueltoEs(new CompradoYDevuelto(100, 10m, 0m));

        await Rechaza(Devolucion([Linea(100, 1, 6m), Linea(100, Reclamos, 5m)]), TipoError.Invalido);
    }

    [Fact]
    public async Task Devolucion_LoCompradoSeConsultaConLasFacturasDeLaNota_DentroDeLaUnidadDeTrabajo()
    {
        IReadOnlyCollection<int>? consultadas = null;
        _notas.Setup(n => n.ObtenerCompradoYDevueltoAsync(It.IsAny<IReadOnlyCollection<int>>(), It.IsAny<CancellationToken>()))
            .Callback((IReadOnlyCollection<int> ids, CancellationToken _) => consultadas = ids)
            .ReturnsAsync([new CompradoYDevuelto(100, 10m, 0m)]);
        var request = Bonificacion(clase: "DEVOLUCION", facturas: [501, 502], lineas: [Linea()]);

        Assert.True((await Caso().EjecutarAsync(request)).IsSuccess);
        Assert.Equal([501, 502], consultadas);

        // Con una unidad de trabajo que no ejecuta, no se consulta: el bloqueo vive en la transacción.
        _notas.Invocations.Clear();
        var unidadQueNoEjecuta = new Mock<IUnidadDeTrabajo>();
        unidadQueNoEjecuta.Setup(u => u.EjecutarAsync(It.IsAny<Func<CancellationToken, Task<Result>>>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(Result.Failure(TipoError.Conflicto, "no corrió"));
        await new RegistrarNotaCreditoCompraUseCase(_notas.Object, _proveedores.Object, _facturas.Object, _articulos.Object,
            unidadQueNoEjecuta.Object, _contexto.Object).EjecutarAsync(request);
        _notas.Verify(n => n.ObtenerCompradoYDevueltoAsync(It.IsAny<IReadOnlyCollection<int>>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task Bonificacion_NoConsultaLoDevuelto()
    {
        Assert.True((await Caso().EjecutarAsync(Bonificacion())).IsSuccess);
        _notas.Verify(n => n.ObtenerCompradoYDevueltoAsync(It.IsAny<IReadOnlyCollection<int>>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    // ---- CA-001 y CA-002 · facturas del mismo proveedor ----

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task SinFacturas_Invalido(bool vacia)
        => await Rechaza(Bonificacion() with { FacturaIds = vacia ? [] : null }, TipoError.Invalido);

    [Theory]
    [InlineData(503)]   // de otro proveedor
    [InlineData(504)]   // anulada
    [InlineData(999)]   // no existe
    public async Task UnaFacturaQueNoSirve_Invalido_AunqueLasOtrasSirvan(int factura)
        => await Rechaza(Bonificacion(facturas: [501, factura]), TipoError.Invalido);

    [Fact]
    public async Task LaMismaFacturaDosVeces_Invalido()
        => await Rechaza(Bonificacion(facturas: [501, 501]), TipoError.Invalido);

    // ---- CA-003 · número ----

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("0010-000214950000000000000000001")]   // 31: numero es VARCHAR(30)
    public async Task NumeroVacioOLargo_Invalido(string numero)
        => await Rechaza(Bonificacion(numero: numero), TipoError.Invalido);

    [Fact]
    public async Task NumeroRepetidoDelMismoProveedor_Conflicto()
    {
        _notas.Setup(n => n.ExisteNumeroAsync(ProveedorActivo, "0010-00021495", It.IsAny<CancellationToken>())).ReturnsAsync(true);

        await Rechaza(Bonificacion(), TipoError.Conflicto);
    }

    // ---- Cabecera ----

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("A")]
    [InlineData("DEVOLUCIONES")]
    public async Task ClaseQueNoEs_BonificacionNiDevolucion_Invalido(string? clase)
        => await Rechaza(Bonificacion(clase: clase), TipoError.Invalido);

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    [InlineData(10.001)]                  // NUMERIC(14,2)
    [InlineData(1000000000000)]
    public async Task ImporteQueNoEntra_Invalido(decimal importe)
        => await Rechaza(Bonificacion(importe: importe), TipoError.Invalido);

    [Theory]
    [InlineData(-0.01)]
    [InlineData(1.001)]
    public async Task PercepcionQueNoEntra_Invalido(decimal percepcion)
    {
        await Rechaza(Bonificacion(iva: percepcion), TipoError.Invalido);
        await Rechaza(Bonificacion(iibb: percepcion), TipoError.Invalido);
        await Rechaza(Bonificacion() with { PercepcionMunicipal = percepcion }, TipoError.Invalido);
        await Rechaza(Bonificacion() with { PercepcionGanancias = percepcion }, TipoError.Invalido);
    }

    [Fact]
    public async Task ProveedorInexistente_Invalido()
        => await Rechaza(Bonificacion(proveedorId: 12345), TipoError.Invalido);

    [Fact]
    public async Task ProveedorInactivo_Invalido_AunqueLaFacturaSeaSuya()
        => await Rechaza(Bonificacion(proveedorId: ProveedorInactivo, facturas: [505]), TipoError.Invalido);

    [Fact]
    public async Task LasCuatroPercepcionesYElOrigenPdf_LleganALaNota()
    {
        var resultado = await Caso().EjecutarAsync(Bonificacion(iva: 1m, iibb: 2m) with
        {
            PercepcionMunicipal = 3m, PercepcionGanancias = 4m, DesdePdf = true
        });

        Assert.True(resultado.IsSuccess, resultado.Error);
        Assert.Equal(((decimal?)1m, (decimal?)2m, (decimal?)3m, (decimal?)4m, true),
            (_registrada?.PercepcionIva, _registrada?.PercepcionIibb, _registrada?.PercepcionMunicipal,
             _registrada?.PercepcionGanancias, _registrada?.DesdePdf ?? false));
    }

    [Fact]
    public async Task SinUsuarioEnLaSesion_NoAutorizado()
    {
        _contexto = DoblesBaja.Contexto(0);

        await Rechaza(Bonificacion(), TipoError.NoAutorizado);
    }

    [Fact]
    public async Task SiElRepositorioRechaza_DevuelveSuError()
    {
        _notas.Setup(n => n.RegistrarConEfectosAsync(It.IsAny<NotaCreditoCompra>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(Result<int>.Failure(TipoError.Conflicto, "ncc_numero_unico"));

        var resultado = await Caso().EjecutarAsync(Bonificacion());

        Assert.Equal((false, TipoError.Conflicto), (resultado.IsSuccess, resultado.Tipo));
    }

    // ---- CA-007 · totales antes de confirmar ----

    [Fact]
    public async Task Totales_ElDeLaNotaRealDeExpoyer_NetoMasVeintiunoPorCientoDeIva()
    {
        var totales = await Caso().CalcularTotalesAsync(Bonificacion(importe: 115040m));

        Assert.True(totales.IsSuccess, totales.Error);
        Assert.Equal((115040m, 24158.40m, 0m, 139198.40m), (totales.Value.Neto, totales.Value.Iva, totales.Value.Percepciones, totales.Value.Total));
    }

    [Fact]
    public async Task Totales_SumaLasPercepciones_YRedondeaElIvaACentavos()
    {
        var totales = await Caso().CalcularTotalesAsync(Bonificacion(importe: 10.50m, iva: 1m, iibb: 0.5m) with
        {
            PercepcionMunicipal = 0.25m, PercepcionGanancias = 0.1m
        });

        // 10,50 × 0,21 = 2,205: el medio centavo va hacia arriba, 2,21 (como el IVA de la factura).
        Assert.Equal((10.50m, 2.21m, 1.85m, 14.56m), (totales.Value.Neto, totales.Value.Iva, totales.Value.Percepciones, totales.Value.Total));
    }

    [Fact]
    public async Task Totales_DeUnaNotaInvalida_Invalido()
    {
        var totales = await Caso().CalcularTotalesAsync(Bonificacion(importe: 0m));

        Assert.Equal((false, TipoError.Invalido), (totales.IsSuccess, totales.Tipo));
    }

    // ---- 058 · alícuotas (D-S7-27: devolución con las de la factura; bonificación, 21 %) ----

    [Fact]
    public async Task Alicuotas_CA005_LaDevolucionHeredaLaAlicuotaDeLaLineaDeLaFactura()
    {
        LoCompradoYDevueltoEs(new(100, 10m, 0m, 10.5m, 100m), new(200, 10m, 0m, 21m, 300m));

        var resultado = await Caso().EjecutarAsync(Devolucion([Linea(100, cantidad: 1m), Linea(200, cantidad: 1m)]));

        Assert.True(resultado.IsSuccess, resultado.Error);
        Assert.Equal([10.5m, 21m], _registrada!.Lineas.Select(l => l.AlicuotaIva));
    }

    [Fact]
    public async Task Alicuotas_CA006_LaBonificacionVaSiempreAl21()
    {
        var totales = await Caso().CalcularTotalesAsync(Bonificacion(importe: 1000m));

        Assert.True(totales.IsSuccess, totales.Error);
        Assert.Equal([new IvaPorAlicuota(21m, 1000m, 210m)], totales.Value.Alicuotas!);
    }

    // El neto de la nota se reparte entre las alícuotas según lo que costó cada línea en la factura.
    [Fact]
    public async Task Alicuotas_CA005_LaDevolucionDiscriminaElNetoPorAlicuota()
    {
        // Costos 1 × 100 al 10,5 % y 1 × 300 al 21 %: el neto de 200 va 50 y 150.
        LoCompradoYDevueltoEs(new(100, 10m, 0m, 10.5m, 100m), new(200, 10m, 0m, 21m, 300m));

        var totales = await Caso().CalcularTotalesAsync(Devolucion([Linea(100, cantidad: 1m), Linea(200, cantidad: 1m)]) with { ImporteNeto = 200m });

        Assert.True(totales.IsSuccess, totales.Error);
        Assert.Equal([new IvaPorAlicuota(21m, 150m, 31.5m), new IvaPorAlicuota(10.5m, 50m, 5.25m)], totales.Value.Alicuotas!);
        Assert.Equal((200m, 36.75m), (totales.Value.Neto, totales.Value.Iva));
    }

    // El reparto cierra exacto: la suma de los netos por alícuota es el neto de la nota.
    [Fact]
    public async Task Alicuotas_CA005_ElRepartoCierraAlCentavo()
    {
        LoCompradoYDevueltoEs(new(100, 10m, 0m, 10.5m, 1m), new(200, 10m, 0m, 21m, 2m));

        var totales = await Caso().CalcularTotalesAsync(Devolucion([Linea(100, cantidad: 1m), Linea(200, cantidad: 1m)]) with { ImporteNeto = 100m });

        Assert.True(totales.IsSuccess, totales.Error);
        Assert.NotNull(totales.Value.Alicuotas);
        Assert.Equal(100m, totales.Value.Alicuotas.Sum(a => a.Neto));
    }

    // Tres tercios de 100 redondeados suman 99,99: la última alícuota se lleva el centavo que falta.
    [Fact]
    public async Task Alicuotas_CA005_EnTresTercios_LaUltimaAlicuotaSeLlevaElCentavo()
    {
        LoCompradoYDevueltoEs(new(100, 10m, 0m, 0m, 1m), new(200, 10m, 0m, 10.5m, 1m), new(300, 10m, 0m, 21m, 1m));

        var totales = await Caso().CalcularTotalesAsync(Devolucion([Linea(100, cantidad: 1m), Linea(200, cantidad: 1m), Linea(300, cantidad: 1m)])
            with { ImporteNeto = 100m });

        Assert.True(totales.IsSuccess, totales.Error);
        Assert.Equal([(21m, 33.34m), (10.5m, 33.33m), (0m, 33.33m)], totales.Value.Alicuotas!.Select(a => (a.Alicuota, a.Neto)));
    }

    // Si lo devuelto no costó nada (precio 0 o descuento del 100 %), no hay en qué proporción repartir: todo al 21 %.
    [Fact]
    public async Task Alicuotas_CA005_SiLoDevueltoNoCostoNada_TodoVaAl21()
    {
        LoCompradoYDevueltoEs(new CompradoYDevuelto(100, 10m, 0m, 10.5m, 0m));

        var totales = await Caso().CalcularTotalesAsync(Devolucion([Linea(100, cantidad: 1m)]) with { ImporteNeto = 100m });

        Assert.True(totales.IsSuccess, totales.Error);
        Assert.Equal([new IvaPorAlicuota(21m, 100m, 21m)], totales.Value.Alicuotas!);
    }
}
