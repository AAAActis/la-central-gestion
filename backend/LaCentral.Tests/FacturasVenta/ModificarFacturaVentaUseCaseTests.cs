using LaCentral.Tests.Infraestructura;
using LaCentral.UseCases.Comun;
using LaCentral.UseCases.FacturasVenta;
using LaCentral.UseCases.FacturasVenta.Dtos;
using LaCentral.UseCases.Puertos;
using Moq;

namespace LaCentral.Tests.FacturasVenta;

/// <summary>
/// HU-FVE-03 (023), lógica del caso de uso con Moq. Que la factura y el stock se escriban, el bloqueo y que no
/// quede nada si algo falla, se prueba contra PostgreSQL (<see cref="ModificarFacturaVentaPostgreSqlTests"/>).
/// </summary>
public class ModificarFacturaVentaUseCaseTests
{
    private const int FacturaActiva = 60;
    private const int FacturaAnulada = 61;
    private const int Cliente = 10;
    private const short Fragueiro = 1;
    private const short SanVicente = 2;
    private const short Reclamos = 3;

    private readonly Mock<IFacturaVentaRepositorio> _facturas = new();
    private Mock<IUnidadDeTrabajo> _unidad = DoblesBaja.UnidadQueEjecuta();
    private Mock<IContextoUsuario> _contexto = DoblesBaja.Contexto();
    private ModificacionFacturaVenta? _modificacion;

    public ModificarFacturaVentaUseCaseTests()
    {
        _facturas.Setup(f => f.ObtenerSucursalesDeSalidaAsync(It.IsAny<CancellationToken>())).ReturnsAsync(new[] { Fragueiro, SanVicente });
        _facturas.Setup(f => f.ObtenerParaModificarAsync(FacturaActiva, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new FacturaVentaParaModificar("0003-00000001", true, Cliente, Fragueiro, "OC-1", "M-1"));
        _facturas.Setup(f => f.ObtenerParaModificarAsync(FacturaAnulada, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new FacturaVentaParaModificar("0003-00000002", false, Cliente, Fragueiro));
        _facturas.Setup(f => f.ModificarConEfectosAsync(It.IsAny<ModificacionFacturaVenta>(), It.IsAny<CancellationToken>()))
            .Callback((ModificacionFacturaVenta m, CancellationToken _) => _modificacion = m)
            .ReturnsAsync(Result.Success());
    }

    private ModificarFacturaVentaUseCase Caso() => new(_facturas.Object, _unidad.Object, _contexto.Object);

    private static ModificarFacturaVentaRequest Pedido(short? salida = SanVicente) => new(salida, " OC-9 ", " M-3 ");

    private void NoSeModifico() =>
        _facturas.Verify(f => f.ModificarConEfectosAsync(It.IsAny<ModificacionFacturaVenta>(), It.IsAny<CancellationToken>()), Times.Never);

    private void AssertFallo(Result resultado, TipoError tipo, string? contiene = null)
    {
        Assert.False(resultado.IsSuccess);
        Assert.Equal(tipo, resultado.Tipo);
        Assert.False(string.IsNullOrWhiteSpace(resultado.Error));
        if (contiene is not null)
            Assert.Contains(contiene, resultado.Error);
        NoSeModifico();
    }

    // ---- CA-001 ----

    [Fact]
    public async Task CA001_CambiaLaSalida_ConLaAnteriorYReferenciasRecortadas()
    {
        var resultado = await Caso().EjecutarAsync(FacturaActiva, Pedido());

        Assert.True(resultado.IsSuccess, resultado.Error);
        Assert.Equal(new ModificacionFacturaVenta(FacturaActiva, Fragueiro, SanVicente, "OC-9", "M-3"), _modificacion);
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public async Task CA001_ReferenciasVacias_SeBorran(string? valor)
    {
        var resultado = await Caso().EjecutarAsync(FacturaActiva, new ModificarFacturaVentaRequest(Fragueiro, valor, valor));

        Assert.True(resultado.IsSuccess, resultado.Error);
        Assert.Equal(new ModificacionFacturaVenta(FacturaActiva, Fragueiro, Fragueiro, null, null), _modificacion);
    }

    // /code-review: un pedido que solo trae la salida no puede borrar en silencio la OC y el móvil.
    [Fact]
    public async Task CA001_ReferenciasAusentes_QuedanComoEstaban()
    {
        var resultado = await Caso().EjecutarAsync(FacturaActiva, new ModificarFacturaVentaRequest(SanVicente));

        Assert.True(resultado.IsSuccess, resultado.Error);
        Assert.Equal(new ModificacionFacturaVenta(FacturaActiva, Fragueiro, SanVicente, "OC-1", "M-1"), _modificacion);
    }

    [Fact]
    public async Task CA001_SoloUnaReferencia_LaOtraQuedaComoEstaba()
    {
        Assert.True((await Caso().EjecutarAsync(FacturaActiva, new ModificarFacturaVentaRequest(Fragueiro, Movil: "M-2"))).IsSuccess);
        Assert.Equal(new ModificacionFacturaVenta(FacturaActiva, Fragueiro, Fragueiro, "OC-1", "M-2"), _modificacion);

        Assert.True((await Caso().EjecutarAsync(FacturaActiva, new ModificarFacturaVentaRequest(Fragueiro, OrdenCompra: "OC-2"))).IsSuccess);
        Assert.Equal(new ModificacionFacturaVenta(FacturaActiva, Fragueiro, Fragueiro, "OC-2", "M-1"), _modificacion);
    }

    [Fact]
    public async Task CA001_LaLecturaYLaEscrituraVanDentroDeLaUnidadDeTrabajo()
    {
        _unidad = DoblesBaja.UnidadQueNoEjecuta();

        await Caso().EjecutarAsync(FacturaActiva, Pedido());

        _facturas.Verify(f => f.ObtenerParaModificarAsync(It.IsAny<int>(), It.IsAny<CancellationToken>()), Times.Never);
        NoSeModifico();
    }

    [Fact]
    public async Task CA001_SinSalida_Invalido()
        => AssertFallo(await Caso().EjecutarAsync(FacturaActiva, Pedido(salida: null)), TipoError.Invalido, "salida");

    [Fact]
    public async Task CA001_SalidaQueNoPuedeSerlo_Invalido()
        => AssertFallo(await Caso().EjecutarAsync(FacturaActiva, Pedido(salida: Reclamos)), TipoError.Invalido, "salida");

    [Fact]
    public async Task ReferenciaDe41_Invalido_YDe40_Entra()
    {
        var de40 = new string('x', 40);
        AssertFallo(await Caso().EjecutarAsync(FacturaActiva, new ModificarFacturaVentaRequest(Fragueiro, de40 + "x")),
            TipoError.Invalido, "orden de compra");
        AssertFallo(await Caso().EjecutarAsync(FacturaActiva, new ModificarFacturaVentaRequest(Fragueiro, Movil: de40 + "x")),
            TipoError.Invalido, "móvil");

        Assert.True((await Caso().EjecutarAsync(FacturaActiva, new ModificarFacturaVentaRequest(Fragueiro, de40, de40))).IsSuccess);
    }

    // ---- CA-002: el detalle no se modifica ----

    [Fact]
    public async Task CA002_ConLineas_Invalido()
        => AssertFallo(await Caso().EjecutarAsync(FacturaActiva, Pedido() with { Lineas = [new(100, 1m, 10m)] }),
            TipoError.Invalido, "anul");

    [Fact]
    public async Task CA002_ConLineasVacias_TambienInvalido()
        => AssertFallo(await Caso().EjecutarAsync(FacturaActiva, Pedido() with { Lineas = [] }), TipoError.Invalido, "anul");

    // ---- CA-003: el cliente no se cambia ----

    [Fact]
    public async Task CA003_OtroCliente_Invalido()
        => AssertFallo(await Caso().EjecutarAsync(FacturaActiva, Pedido() with { ClienteId = Cliente + 1 }), TipoError.Invalido, "cliente");

    [Fact]
    public async Task CA003_ElMismoCliente_NoEsCambio()
        => Assert.True((await Caso().EjecutarAsync(FacturaActiva, Pedido() with { ClienteId = Cliente })).IsSuccess);

    // ---- CA-004: anulada ----

    [Fact]
    public async Task CA004_Anulada_ConflictoQueLaNombra()
        => AssertFallo(await Caso().EjecutarAsync(FacturaAnulada, Pedido()), TipoError.Conflicto, "0003-00000002");

    // ---- Precondiciones ----

    [Fact]
    public async Task Inexistente_NoEncontrado()
        => AssertFallo(await Caso().EjecutarAsync(999, Pedido()), TipoError.NoEncontrado);

    [Fact]
    public async Task SinUsuarioEnLaSesion_NoAutorizado()
    {
        _contexto = DoblesBaja.Contexto(0);
        AssertFallo(await Caso().EjecutarAsync(FacturaActiva, Pedido()), TipoError.NoAutorizado);
    }

    [Fact]
    public async Task SiElRepositorioRechaza_DevuelveElFallo()
    {
        _facturas.Setup(f => f.ModificarConEfectosAsync(It.IsAny<ModificacionFacturaVenta>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(Result.Failure(TipoError.Invalido, "El stock no entra en su columna."));

        var resultado = await Caso().EjecutarAsync(FacturaActiva, Pedido());

        Assert.Equal((TipoError.Invalido, "El stock no entra en su columna."), (resultado.Tipo, resultado.Error));
    }
}
