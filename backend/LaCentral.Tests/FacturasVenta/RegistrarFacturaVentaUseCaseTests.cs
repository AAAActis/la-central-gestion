using LaCentral.Tests.Infraestructura;
using LaCentral.UseCases.Comun;
using LaCentral.UseCases.Entidades;
using LaCentral.UseCases.FacturasVenta;
using LaCentral.UseCases.FacturasVenta.Dtos;
using LaCentral.UseCases.Puertos;
using Moq;

namespace LaCentral.Tests.FacturasVenta;

/// <summary>
/// HU-FVE-01 · lógica del caso de uso con dobles. Que la factura y el stock se escriban, y que no
/// quede nada si algo falla, se prueba contra PostgreSQL (<see cref="RegistrarFacturaVentaPostgreSqlTests"/>).
/// </summary>
public class RegistrarFacturaVentaUseCaseTests
{
    private const int ClienteActivo = 10;
    private const int ClienteDeBaja = 11;
    private const int IdGenerado = 701;
    private const short Fragueiro = 1;
    private const short SanVicente = 2;
    private const short Reclamos = 3;

    private readonly Mock<IFacturaVentaRepositorio> _facturas = new();
    private readonly Mock<IClienteRepositorio> _clientes = new();
    private readonly Mock<IUnidadDeTrabajo> _unidad = DoblesBaja.UnidadQueEjecuta();
    private Mock<IContextoUsuario> _contexto = DoblesBaja.Contexto();
    private FacturaVenta? _registrada;

    // 11/06/2030 01:00 UTC: en Argentina todavía es 10/06 a las 22.
    private readonly TimeProvider _reloj = new RelojFijo(new DateTimeOffset(2030, 6, 11, 1, 0, 0, TimeSpan.Zero));

    private sealed class RelojFijo(DateTimeOffset ahora) : TimeProvider
    {
        public override DateTimeOffset GetUtcNow() => ahora;
    }

    public RegistrarFacturaVentaUseCaseTests()
    {
        _clientes.Setup(c => c.ObtenerDetallePorIdAsync(ClienteActivo, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new Cliente { Id = ClienteActivo, RazonSocial = "Cliente activo", Activo = true });
        _clientes.Setup(c => c.ObtenerDetallePorIdAsync(ClienteDeBaja, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new Cliente
            {
                Id = ClienteDeBaja, RazonSocial = "Cliente de baja", Activo = false,
                MotivoBaja = "Cerró", FechaBaja = DateTime.UtcNow
            });
        _facturas.Setup(f => f.ObtenerEstadoArticulosAsync(It.IsAny<IReadOnlyCollection<int>>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new Dictionary<int, bool> { [100] = true, [200] = true, [300] = false });
        _facturas.Setup(f => f.ObtenerSucursalesDeSalidaAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(new[] { Fragueiro, SanVicente });
        _facturas.Setup(f => f.ObtenerNumeroActivoAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((FacturaVentaExistente?)null);
        _facturas.Setup(f => f.RegistrarConEfectosAsync(It.IsAny<FacturaVenta>(), It.IsAny<CancellationToken>()))
            .Callback((FacturaVenta f, CancellationToken _) => _registrada = f)
            .ReturnsAsync(Result<int>.Success(IdGenerado));
    }

    private RegistrarFacturaVentaUseCase Caso() =>
        new(_facturas.Object, _clientes.Object, _unidad.Object, _contexto.Object, _reloj);

    private static RegistrarFacturaVentaRequest Venta(params LineaFacturaVentaRequest[] lineas) => new(
        ClienteActivo, "0003-00001234", new DateOnly(2030, 6, 10), Fragueiro, "EFECTIVO",
        lineas.Length == 0 ? [new(100, 2m, 1500m), new(200, 1.5m, 99.99m)] : lineas);

    private void NoSeEscribio()
    {
        _facturas.Verify(f => f.RegistrarConEfectosAsync(It.IsAny<FacturaVenta>(), It.IsAny<CancellationToken>()), Times.Never);
        Assert.Null(_registrada);
    }

    // ---- CA-001 y CA-005 ----

    [Fact]
    public async Task CA001_Valida_RegistraConLosDatosDeLaPeticionElUsuarioDeLaSesionYDevuelveIdYTotal()
    {
        var resultado = await Caso().EjecutarAsync(Venta() with
        {
            Numero = "  0003-00001234 ", OrdenCompra = " OC-9 ", Movil = "Móvil 4", MedioCobro = " cuenta corriente ",
            ConComprobanteFiscal = false
        });

        Assert.True(resultado.IsSuccess, resultado.Error);
        Assert.Equal(IdGenerado, resultado.Value.Id);
        // CA-005: 2 × 1500 + 1,5 × 99,99 = 3000 + 149,985 → 149,99 (la línea se redondea a centavos).
        Assert.Equal(3149.99m, resultado.Value.Total);

        Assert.NotNull(_registrada);
        Assert.Equal((ClienteActivo, "0003-00001234", new DateOnly(2030, 6, 10), Fragueiro, "CUENTA CORRIENTE"),
            (_registrada!.ClienteId, _registrada.Numero, _registrada.Fecha, _registrada.SucursalId, _registrada.MedioCobro));
        Assert.Equal(("OC-9", "Móvil 4", false), (_registrada.OrdenCompra, _registrada.Movil, _registrada.ConComprobanteFiscal));
        Assert.Equal(DoblesBaja.UsuarioEnSesion, _registrada.UsuarioId);
        Assert.Equal(new[] { (100, 2m, 1500m), (200, 1.5m, 99.99m) },
            _registrada.Lineas.Select(l => (l.ArticuloId, l.Cantidad, l.PrecioUnitario)));
        _unidad.Verify(u => u.EjecutarAsync(It.IsAny<Func<CancellationToken, Task<Result>>>(), It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task CA001_OrdenDeCompraYMovilEnBlanco_SeGuardanNull()
    {
        var resultado = await Caso().EjecutarAsync(Venta() with { OrdenCompra = "   ", Movil = "" });

        Assert.True(resultado.IsSuccess, resultado.Error);
        Assert.Equal((null, null), (_registrada!.OrdenCompra, _registrada.Movil));
    }

    [Fact]
    public async Task CA005_UnaLineaDePrecioCero_SumaCero()
    {
        var resultado = await Caso().EjecutarAsync(Venta(new LineaFacturaVentaRequest(100, 3m, 0m)));

        Assert.True(resultado.IsSuccess, resultado.Error);
        Assert.Equal(0m, resultado.Value.Total);
    }

    [Fact]
    public async Task CA001_SiElRepositorioRechazaElStock_DevuelveSuFallo()
    {
        _facturas.Setup(f => f.RegistrarConEfectosAsync(It.IsAny<FacturaVenta>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(Result<int>.Failure(TipoError.Invalido, "El stock no entra."));

        var resultado = await Caso().EjecutarAsync(Venta());

        Assert.Equal((false, TipoError.Invalido, "El stock no entra."), (resultado.IsSuccess, resultado.Tipo, resultado.Error));
    }

    // ---- CA-002 ----

    [Fact]
    public async Task CA002_SinLineas_Invalido()
    {
        var resultado = await Caso().EjecutarAsync(Venta() with { Lineas = [] });

        Assert.Equal(TipoError.Invalido, resultado.Tipo);
        Assert.Contains("al menos un artículo", resultado.Error);
        NoSeEscribio();
    }

    [Fact]
    public async Task CA002_LineasNull_Invalido()
    {
        var resultado = await Caso().EjecutarAsync(Venta() with { Lineas = null });

        Assert.Equal(TipoError.Invalido, resultado.Tipo);
        NoSeEscribio();
    }

    // ---- CA-003 ----

    [Fact]
    public async Task CA003_NumeroActivoRepetido_ConflictoQueInformaLaFacturaConLaQueChoca()
    {
        _facturas.Setup(f => f.ObtenerNumeroActivoAsync("0003-00001234", It.IsAny<CancellationToken>()))
            .ReturnsAsync(new FacturaVentaExistente(55, "0003-00001234", new DateOnly(2030, 6, 1)));

        var resultado = await Caso().EjecutarAsync(Venta() with { Numero = " 0003-00001234 " });

        Assert.Equal(TipoError.Conflicto, resultado.Tipo);
        Assert.Contains("0003-00001234", resultado.Error);
        Assert.Contains("Id 55", resultado.Error);
        Assert.Contains("01/06/2030", resultado.Error);
        NoSeEscribio();
    }

    // ---- CA-004 ----

    [Fact]
    public async Task CA004_ArticuloDadoDeBaja_Invalido()
    {
        var resultado = await Caso().EjecutarAsync(Venta(new(100, 1m, 10m), new(300, 1m, 10m)));

        Assert.Equal(TipoError.Invalido, resultado.Tipo);
        Assert.Contains("300", resultado.Error);
        Assert.Contains("dado de baja", resultado.Error);
        NoSeEscribio();
    }

    [Fact]
    public async Task CA004_ArticuloInexistente_Invalido()
    {
        var resultado = await Caso().EjecutarAsync(Venta(new LineaFacturaVentaRequest(999, 1m, 10m)));

        Assert.Equal(TipoError.Invalido, resultado.Tipo);
        Assert.Contains("999", resultado.Error);
        Assert.Contains("no existe", resultado.Error);
        NoSeEscribio();
    }

    // ---- Precondición: el cliente ----

    [Fact]
    public async Task Cliente_Inexistente_Invalido()
    {
        var resultado = await Caso().EjecutarAsync(Venta() with { ClienteId = 404 });

        Assert.Equal(TipoError.Invalido, resultado.Tipo);
        Assert.Contains("404", resultado.Error);
        NoSeEscribio();
    }

    [Fact]
    public async Task Cliente_DeBaja_Invalido()
    {
        var resultado = await Caso().EjecutarAsync(Venta() with { ClienteId = ClienteDeBaja });

        Assert.Equal(TipoError.Invalido, resultado.Tipo);
        Assert.Contains("Cliente de baja", resultado.Error);
        NoSeEscribio();
    }

    // ---- Sesión ----

    [Fact]
    public async Task SinUsuarioEnLaSesion_NoAutorizado()
    {
        _contexto = DoblesBaja.Contexto(usuarioId: 0);

        var resultado = await Caso().EjecutarAsync(Venta());

        Assert.Equal(TipoError.NoAutorizado, resultado.Tipo);
        NoSeEscribio();
    }

    // ---- Ubicación de salida (HU-STK-03 CA-005) ----

    [Fact]
    public async Task SinSucursalDeSalida_Invalido()
    {
        var resultado = await Caso().EjecutarAsync(Venta() with { SucursalId = null });

        Assert.Equal(TipoError.Invalido, resultado.Tipo);
        Assert.Contains("ubicación de salida", resultado.Error);
        NoSeEscribio();
    }

    [Theory]
    [InlineData(Reclamos)]
    [InlineData((short)99)]
    public async Task SucursalQueNoEsDeSalida_Invalido(short sucursal)
    {
        var resultado = await Caso().EjecutarAsync(Venta() with { SucursalId = sucursal });

        Assert.Equal(TipoError.Invalido, resultado.Tipo);
        Assert.Contains($"{sucursal}", resultado.Error);
        NoSeEscribio();
    }

    [Fact]
    public async Task SalidaDesdeSanVicente_SeRegistraConEsaSucursal()
    {
        var resultado = await Caso().EjecutarAsync(Venta() with { SucursalId = SanVicente });

        Assert.True(resultado.IsSuccess, resultado.Error);
        Assert.Equal(SanVicente, _registrada!.SucursalId);
    }

    // ---- Medio de cobro (D-S5-01) ----

    [Theory]
    [InlineData(null)]
    [InlineData("  ")]
    [InlineData("CHEQUE")]
    public async Task MedioDeCobroFaltanteOFueraDelDominio_Invalido(string? medio)
    {
        var resultado = await Caso().EjecutarAsync(Venta() with { MedioCobro = medio });

        Assert.Equal(TipoError.Invalido, resultado.Tipo);
        Assert.Contains("medio de cobro", resultado.Error);
        NoSeEscribio();
    }

    [Theory]
    [InlineData("EFECTIVO")]
    [InlineData("TRANSFERENCIA")]
    [InlineData("TARJETA DE DEBITO")]
    [InlineData("TARJETA DE CREDITO")]
    [InlineData("CUENTA CORRIENTE")]
    public async Task MedioDeCobroDelDominio_SeRegistra(string medio)
    {
        var resultado = await Caso().EjecutarAsync(Venta() with { MedioCobro = medio.ToLowerInvariant() });

        Assert.True(resultado.IsSuccess, resultado.Error);
        Assert.Equal(medio, _registrada!.MedioCobro);
    }

    // ---- Número y fecha ----

    [Theory]
    [InlineData(null)]
    [InlineData("   ")]
    public async Task SinNumero_Invalido(string? numero)
    {
        var resultado = await Caso().EjecutarAsync(Venta() with { Numero = numero });

        Assert.Equal(TipoError.Invalido, resultado.Tipo);
        Assert.Contains("número", resultado.Error);
        NoSeEscribio();
    }

    [Fact]
    public async Task NumeroDeMasDe30_Invalido_Y30Entra()
    {
        var largo = await Caso().EjecutarAsync(Venta() with { Numero = new string('9', 31) });
        Assert.Equal(TipoError.Invalido, largo.Tipo);
        NoSeEscribio();

        var justo = await Caso().EjecutarAsync(Venta() with { Numero = new string('9', 30) });
        Assert.True(justo.IsSuccess, justo.Error);
    }

    [Fact]
    public async Task OrdenDeCompraOMovilDeMasDe40_Invalido()
    {
        var orden = await Caso().EjecutarAsync(Venta() with { OrdenCompra = new string('x', 41) });
        var movil = await Caso().EjecutarAsync(Venta() with { Movil = new string('x', 41) });

        Assert.Equal((TipoError.Invalido, TipoError.Invalido), (orden.Tipo, movil.Tipo));
        NoSeEscribio();
        var justo = await Caso().EjecutarAsync(Venta() with { OrdenCompra = new string('x', 40), Movil = new string('y', 40) });
        Assert.True(justo.IsSuccess, justo.Error);
    }

    [Fact]
    public async Task SinFecha_Invalido()
    {
        var resultado = await Caso().EjecutarAsync(Venta() with { Fecha = null });

        Assert.Equal(TipoError.Invalido, resultado.Tipo);
        Assert.Contains("fecha", resultado.Error);
        NoSeEscribio();
    }

    [Fact]
    public async Task FechaPosteriorAHoyEnArgentina_Invalido_YHoyEntra()
    {
        // El reloj marca 11/06 01:00 UTC: en Argentina es 10/06.
        var manana = await Caso().EjecutarAsync(Venta() with { Fecha = new DateOnly(2030, 6, 11) });
        Assert.Equal(TipoError.Invalido, manana.Tipo);
        Assert.Contains("11/06/2030", manana.Error);
        NoSeEscribio();

        var hoy = await Caso().EjecutarAsync(Venta() with { Fecha = new DateOnly(2030, 6, 10) });
        Assert.True(hoy.IsSuccess, hoy.Error);
    }

    // ---- Líneas ----

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    public async Task CantidadNoPositiva_Invalido(int cantidad)
    {
        var resultado = await Caso().EjecutarAsync(Venta(new LineaFacturaVentaRequest(100, cantidad, 10m)));

        Assert.Equal(TipoError.Invalido, resultado.Tipo);
        Assert.Contains("cantidad", resultado.Error);
        NoSeEscribio();
    }

    [Fact]
    public async Task PrecioNegativo_Invalido()
    {
        var resultado = await Caso().EjecutarAsync(Venta(new LineaFacturaVentaRequest(100, 1m, -0.01m)));

        Assert.Equal(TipoError.Invalido, resultado.Tipo);
        Assert.Contains("precio", resultado.Error);
        NoSeEscribio();
    }

    [Theory]
    [InlineData("1.0001", "10")]          // cuatro decimales de cantidad
    [InlineData("1000000000", "10")]      // diez dígitos enteros de cantidad
    [InlineData("1", "10.001")]           // tres decimales de precio
    [InlineData("1", "1000000000000")]    // trece dígitos enteros de precio
    public async Task ValoresQueNoEntranEnLaColumna_Invalido(string cantidad, string precio)
    {
        var resultado = await Caso().EjecutarAsync(Venta(new LineaFacturaVentaRequest(100,
            decimal.Parse(cantidad, System.Globalization.CultureInfo.InvariantCulture),
            decimal.Parse(precio, System.Globalization.CultureInfo.InvariantCulture))));

        Assert.Equal(TipoError.Invalido, resultado.Tipo);
        NoSeEscribio();
    }

    [Fact]
    public async Task ValoresEnElBordeDeLaColumna_SeRegistran()
    {
        var resultado = await Caso().EjecutarAsync(Venta(new LineaFacturaVentaRequest(100, 999999999.999m, 999999999999.99m)));

        Assert.True(resultado.IsSuccess, resultado.Error);
    }

    [Fact]
    public async Task UnaLineaNull_Invalido()
    {
        var resultado = await Caso().EjecutarAsync(Venta() with { Lineas = [new(100, 1m, 10m), null!] });

        Assert.Equal(TipoError.Invalido, resultado.Tipo);
        Assert.Contains("línea vacía", resultado.Error);
        NoSeEscribio();
    }

    [Fact]
    public async Task ElMismoArticuloEnDosLineas_InvalidoQueLoNombra()
    {
        var resultado = await Caso().EjecutarAsync(Venta(new(100, 1m, 10m), new(200, 1m, 10m), new(100, 2m, 10m)));

        Assert.Equal(TipoError.Invalido, resultado.Tipo);
        Assert.Contains("100", resultado.Error);
        Assert.Contains("más de una línea", resultado.Error);
        NoSeEscribio();
    }
}
