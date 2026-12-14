using LaCentral.Tests.Infraestructura;
using LaCentral.UseCases.Comun;
using LaCentral.UseCases.Entidades;
using LaCentral.UseCases.Existencias;
using LaCentral.UseCases.Puertos;
using Moq;

namespace LaCentral.Tests.Existencias;

/// <summary>HU-STK-04 · lógica del caso de uso con dobles. Lo que se escribe se prueba contra PostgreSQL.</summary>
public class RegistrarTransferenciaUseCaseTests
{
    private const short Fragueiro = 1;
    private const short SanVicente = 2;
    private const short Reclamos = 3;
    private readonly Mock<ITransferenciaRepositorio> _repo = new();
    private readonly Mock<IUnidadDeTrabajo> _unidad = DoblesBaja.UnidadQueEjecuta();
    private Mock<IContextoUsuario> _contexto = DoblesBaja.Contexto();
    private Transferencia? _registrada;
    private static readonly DateTimeOffset Ahora = new(2030, 6, 11, 1, 0, 0, TimeSpan.Zero);

    private sealed class RelojFijo(DateTimeOffset ahora) : TimeProvider
    {
        public override DateTimeOffset GetUtcNow() => ahora;
    }

    public RegistrarTransferenciaUseCaseTests()
    {
        _repo.Setup(r => r.ObtenerSucursalesAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(new Dictionary<short, string> { [Fragueiro] = "Fragueiro", [SanVicente] = "San Vicente", [Reclamos] = "Reclamos" });
        _repo.Setup(r => r.ObtenerArticulosAsync(It.IsAny<IReadOnlyCollection<int>>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new Dictionary<int, (string, bool)> { [100] = ("LC-100", true), [200] = ("LC-200", true), [300] = ("LC-300", false) });
        _repo.Setup(r => r.ObtenerExistenciasAsync(Fragueiro, It.IsAny<IReadOnlyCollection<int>>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new Dictionary<int, decimal> { [100] = 10m, [200] = 2.5m });
        _repo.Setup(r => r.RegistrarConEfectosAsync(It.IsAny<Transferencia>(), It.IsAny<CancellationToken>()))
            .Callback((Transferencia t, CancellationToken _) => _registrada = t)
            .ReturnsAsync(Result<int>.Success(91));
    }

    private RegistrarTransferenciaUseCase Caso() => new(_repo.Object, _unidad.Object, _contexto.Object, new RelojFijo(Ahora));

    private static RegistrarTransferenciaRequest Pedido(params LineaTransferenciaRequest[] lineas) =>
        new(Fragueiro, SanVicente, lineas.Length == 0 ? [new(100, 4m), new(200, 2.5m)] : lineas, " Reposición ");

    private void NoSeEscribio()
    {
        _repo.Verify(r => r.RegistrarConEfectosAsync(It.IsAny<Transferencia>(), It.IsAny<CancellationToken>()), Times.Never);
        Assert.Null(_registrada);
    }

    [Fact]
    public async Task CA001_Valida_RegistraConOrigenDestinoLineasUsuarioYFecha()
    {
        var r = await Caso().EjecutarAsync(Pedido());

        Assert.True(r.IsSuccess, r.Error);
        Assert.Equal(91, r.Value.Id);
        Assert.Equal((Fragueiro, SanVicente, DoblesBaja.UsuarioEnSesion, Ahora.UtcDateTime, "Reposición"),
            (_registrada!.SucursalOrigenId, _registrada.SucursalDestinoId, _registrada.UsuarioId, _registrada.Fecha, _registrada.Observaciones));
        Assert.Equal(new[] { (100, 4m), (200, 2.5m) }, _registrada.Lineas.Select(l => (l.ArticuloId, l.Cantidad)));
        _unidad.Verify(u => u.EjecutarAsync(It.IsAny<Func<CancellationToken, Task<Result>>>(), It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task ObservacionesEnBlanco_Null()
    {
        var r = await Caso().EjecutarAsync(Pedido() with { Observaciones = "  " });

        Assert.True(r.IsSuccess, r.Error);
        Assert.Null(_registrada!.Observaciones);
    }

    [Fact]
    public async Task CA003_OrigenIgualAlDestino_InvalidoQueDiceQueDebenSerDistintas()
    {
        var r = await Caso().EjecutarAsync(Pedido() with { SucursalDestinoId = Fragueiro });

        Assert.Equal(TipoError.Invalido, r.Tipo);
        Assert.Contains("distintos", r.Error);
        NoSeEscribio();
    }

    [Fact]
    public async Task CA004_ElOrigenNoTieneLaCantidad_InvalidoQueInformaLaDiferencia()
    {
        var r = await Caso().EjecutarAsync(Pedido(new(100, 4m), new(200, 3m)));

        Assert.Equal(TipoError.Invalido, r.Tipo);
        Assert.Contains("LC-200", r.Error);
        Assert.Contains("hay 2,5", r.Error);
        Assert.Contains("faltan 0,5", r.Error);
        NoSeEscribio();
    }

    [Fact]
    public async Task CA004_ExactamenteLoQueHay_Entra()
    {
        var r = await Caso().EjecutarAsync(Pedido(new LineaTransferenciaRequest(100, 10m)));

        Assert.True(r.IsSuccess, r.Error);
    }

    [Fact]
    public async Task CA004_SinFilaDeStockEnElOrigen_CuentaComoCero()
    {
        _repo.Setup(r => r.ObtenerExistenciasAsync(Fragueiro, It.IsAny<IReadOnlyCollection<int>>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new Dictionary<int, decimal>());

        var r = await Caso().EjecutarAsync(Pedido(new LineaTransferenciaRequest(100, 1m)));

        Assert.Equal(TipoError.Invalido, r.Tipo);
        Assert.Contains("hay 0", r.Error);
        NoSeEscribio();
    }

    [Fact]
    public async Task ElRepositorioRechaza_DevuelveSuFallo()
    {
        _repo.Setup(r => r.RegistrarConEfectosAsync(It.IsAny<Transferencia>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(Result<int>.Failure(TipoError.Invalido, "Ya no alcanza."));

        var r = await Caso().EjecutarAsync(Pedido());

        Assert.Equal((TipoError.Invalido, "Ya no alcanza."), (r.Tipo, r.Error));
    }

    [Fact]
    public async Task HaciaReclamos_SePuede()
    {
        var r = await Caso().EjecutarAsync(Pedido() with { SucursalDestinoId = Reclamos });

        Assert.True(r.IsSuccess, r.Error);
        Assert.Equal(Reclamos, _registrada!.SucursalDestinoId);
    }

    [Theory]
    [InlineData(null, SanVicente)]
    [InlineData(Fragueiro, null)]
    public async Task SinOrigenODestino_Invalido(short? origen, short? destino)
    {
        var r = await Caso().EjecutarAsync(Pedido() with { SucursalOrigenId = origen, SucursalDestinoId = destino });

        Assert.Equal(TipoError.Invalido, r.Tipo);
        NoSeEscribio();
    }

    [Theory]
    [InlineData((short)99, SanVicente)]
    [InlineData(Fragueiro, (short)99)]
    public async Task SucursalInexistente_Invalido(short origen, short destino)
    {
        var r = await Caso().EjecutarAsync(Pedido() with { SucursalOrigenId = origen, SucursalDestinoId = destino });

        Assert.Equal(TipoError.Invalido, r.Tipo);
        Assert.Contains("99", r.Error);
        NoSeEscribio();
    }

    [Fact]
    public async Task SinLineas_Invalido()
    {
        var vacia = await Caso().EjecutarAsync(Pedido() with { Lineas = [] });
        var nula = await Caso().EjecutarAsync(Pedido() with { Lineas = null });
        var conNull = await Caso().EjecutarAsync(Pedido() with { Lineas = [null!] });

        Assert.Equal((TipoError.Invalido, TipoError.Invalido, TipoError.Invalido), (vacia.Tipo, nula.Tipo, conNull.Tipo));
        Assert.Contains("al menos un artículo", vacia.Error);
        NoSeEscribio();
    }

    [Fact]
    public async Task ArticuloInexistenteODeBaja_Invalido()
    {
        var inexistente = await Caso().EjecutarAsync(Pedido(new LineaTransferenciaRequest(999, 1m)));
        var deBaja = await Caso().EjecutarAsync(Pedido(new LineaTransferenciaRequest(300, 1m)));

        Assert.Equal(TipoError.Invalido, inexistente.Tipo);
        Assert.Contains("999", inexistente.Error);
        Assert.Equal(TipoError.Invalido, deBaja.Tipo);
        Assert.Contains("dado de baja", deBaja.Error);
        NoSeEscribio();
    }

    [Theory]
    [InlineData("0")]
    [InlineData("-1")]
    [InlineData("1.0001")]
    [InlineData("1000000000")]
    public async Task CantidadInvalida_Invalido(string cantidad)
    {
        var r = await Caso().EjecutarAsync(Pedido(new LineaTransferenciaRequest(100,
            decimal.Parse(cantidad, System.Globalization.CultureInfo.InvariantCulture))));

        Assert.Equal(TipoError.Invalido, r.Tipo);
        Assert.Contains("cantidad", r.Error);
        NoSeEscribio();
    }

    [Fact]
    public async Task ElMismoArticuloDosVeces_Invalido()
    {
        var r = await Caso().EjecutarAsync(Pedido(new(100, 1m), new(100, 2m)));

        Assert.Equal(TipoError.Invalido, r.Tipo);
        Assert.Contains("más de una línea", r.Error);
        NoSeEscribio();
    }

    [Fact]
    public async Task SinUsuario_NoAutorizado()
    {
        _contexto = DoblesBaja.Contexto(usuarioId: 0);

        var r = await Caso().EjecutarAsync(Pedido());

        Assert.Equal(TipoError.NoAutorizado, r.Tipo);
        NoSeEscribio();
    }
}
