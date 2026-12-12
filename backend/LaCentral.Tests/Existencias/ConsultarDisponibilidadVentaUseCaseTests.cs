using LaCentral.UseCases.Articulos.Dtos;
using LaCentral.UseCases.Comun;
using LaCentral.UseCases.Puertos;
using LaCentral.UseCases.Existencias;
using Moq;

namespace LaCentral.Tests.Existencias;

/// <summary>HU-STK-03 CA-003 y CA-004: el aviso al cargar una línea de venta. Solo lee; con dobles.</summary>
public class ConsultarDisponibilidadVentaUseCaseTests
{
    private const short Fragueiro = 1;
    private const short SanVicente = 2;
    private const short Reclamos = 3;
    private readonly Mock<IConsultaArticulosRepositorio> _articulos = new();

    private void Articulo(int id, bool activo, decimal fragueiro, decimal sanVicente, decimal reclamos = 0m) =>
        _articulos.Setup(a => a.ObtenerDetallePorIdAsync(id, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new ArticuloDetalleConsultaDto(id, $"LC-{id}", $"Artículo {id}", activo, null, null, [],
                [
                    new StockSucursalConsultaDto(Fragueiro, "Fragueiro", fragueiro),
                    new StockSucursalConsultaDto(SanVicente, "San Vicente", sanVicente),
                    new StockSucursalConsultaDto(Reclamos, "Reclamos", reclamos, EsReclamos: true)
                ], []));

    private ConsultarDisponibilidadVentaUseCase Caso() => new(_articulos.Object);

    [Fact]
    public async Task LaSalidaCubre_SinFaltanteNiAviso()
    {
        Articulo(7, true, fragueiro: 5m, sanVicente: 0m);

        var r = await Caso().EjecutarAsync(7, Fragueiro, 5m);

        Assert.True(r.IsSuccess, r.Error);
        Assert.Equal((7, Fragueiro, "Fragueiro", 5m, 5m, 0m, true), (r.Value.ArticuloId, r.Value.SucursalId, r.Value.Sucursal,
            r.Value.Cantidad, r.Value.Existencia, r.Value.Faltante, r.Value.Cubre));
        Assert.Empty(r.Value.OtrasQueCubren);
        Assert.Null(r.Value.Aviso);
    }

    [Fact]
    public async Task CA003_LaSalidaNoCubreYLaOtraSi_InformaLaOtraConSuExistencia()
    {
        Articulo(7, true, fragueiro: 2m, sanVicente: 3m);

        var r = await Caso().EjecutarAsync(7, Fragueiro, 5m);

        Assert.True(r.IsSuccess, r.Error);
        Assert.Equal((3m, false), (r.Value.Faltante, r.Value.Cubre));
        var otra = Assert.Single(r.Value.OtrasQueCubren);
        Assert.Equal((SanVicente, "San Vicente", 3m), (otra.SucursalId, otra.Sucursal, otra.Existencia));
        Assert.Contains("San Vicente", r.Value.Aviso);
        Assert.Contains("faltan 3", r.Value.Aviso);
        Assert.Contains("pedilo", r.Value.Aviso);
    }

    [Fact]
    public async Task CA003_LaOtraTieneAlgoPeroNoElFaltanteEntero_NoLaOfrece()
    {
        Articulo(7, true, fragueiro: 2m, sanVicente: 2.999m);

        var r = await Caso().EjecutarAsync(7, Fragueiro, 5m);

        Assert.Empty(r.Value.OtrasQueCubren);
        Assert.Contains("Ninguna sucursal", r.Value.Aviso);
    }

    [Fact]
    public async Task CA004_NingunaCubre_AvisaQueSeRegistraIgualYQuedaNegativo()
    {
        Articulo(7, true, fragueiro: 1m, sanVicente: 0m);

        var r = await Caso().EjecutarAsync(7, Fragueiro, 4m);

        Assert.True(r.IsSuccess, r.Error);
        Assert.Equal(3m, r.Value.Faltante);
        Assert.Empty(r.Value.OtrasQueCubren);
        Assert.Contains("se registra igual", r.Value.Aviso);
        Assert.Contains("negativo", r.Value.Aviso);
    }

    [Fact]
    public async Task ExistenciaNegativaEnLaSalida_CuentaComoCero_YElFaltanteEsLaCantidad()
    {
        Articulo(7, true, fragueiro: -2m, sanVicente: 1m);

        var r = await Caso().EjecutarAsync(7, Fragueiro, 1m);

        Assert.Equal((-2m, 1m), (r.Value.Existencia, r.Value.Faltante));
        Assert.Equal(SanVicente, Assert.Single(r.Value.OtrasQueCubren).SucursalId);
    }

    [Fact]
    public async Task ReclamosNuncaSeOfreceComoOtraSucursal()
    {
        Articulo(7, true, fragueiro: 0m, sanVicente: 0m, reclamos: 50m);

        var r = await Caso().EjecutarAsync(7, Fragueiro, 1m);

        Assert.Empty(r.Value.OtrasQueCubren);
    }

    [Fact]
    public async Task DesdeSanVicente_LaOtraEsFragueiro()
    {
        Articulo(7, true, fragueiro: 10m, sanVicente: 0m);

        var r = await Caso().EjecutarAsync(7, SanVicente, 1m);

        Assert.Equal(Fragueiro, Assert.Single(r.Value.OtrasQueCubren).SucursalId);
    }

    [Fact]
    public async Task ArticuloInexistente_NoEncontrado()
    {
        var r = await Caso().EjecutarAsync(404, Fragueiro, 1m);

        Assert.Equal(TipoError.NoEncontrado, r.Tipo);
    }

    [Fact]
    public async Task ArticuloDeBaja_Invalido()
    {
        Articulo(7, false, 5m, 5m);

        var r = await Caso().EjecutarAsync(7, Fragueiro, 1m);

        Assert.Equal(TipoError.Invalido, r.Tipo);
        Assert.Contains("dado de baja", r.Error);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    public async Task CantidadNoPositiva_Invalido(int cantidad)
    {
        Articulo(7, true, 5m, 5m);

        var r = await Caso().EjecutarAsync(7, Fragueiro, cantidad);

        Assert.Equal(TipoError.Invalido, r.Tipo);
        Assert.Contains("cantidad", r.Error);
    }

    [Fact]
    public async Task SinSucursal_InvalidoQuePideLaUbicacionDeSalida()
    {
        Articulo(7, true, 5m, 5m);

        var r = await Caso().EjecutarAsync(7, null, 1m);

        Assert.Equal(TipoError.Invalido, r.Tipo);
        Assert.Contains("ubicación de salida", r.Error);
    }

    [Theory]
    [InlineData(Reclamos)]
    [InlineData((short)99)]
    public async Task SucursalQueNoEsDeSalida_Invalido(short sucursal)
    {
        Articulo(7, true, 5m, 5m);

        var r = await Caso().EjecutarAsync(7, sucursal, 1m);

        Assert.Equal(TipoError.Invalido, r.Tipo);
        Assert.Contains($"{sucursal}", r.Error);
    }
    [Theory]
    [InlineData("1.0004")]
    [InlineData("1000000000")]
    public async Task CantidadQueLaVentaNoAceptaria_Invalido(string cantidad)
    {
        Articulo(7, true, 1m, 0m);

        var r = await Caso().EjecutarAsync(7, Fragueiro, decimal.Parse(cantidad, System.Globalization.CultureInfo.InvariantCulture));

        Assert.Equal(TipoError.Invalido, r.Tipo);
        Assert.Contains("3 decimales", r.Error);
    }

    [Fact]
    public async Task ExistenciaNegativaEnLaSalida_ElAvisoDiceQueEstaEnNegativo()
    {
        Articulo(7, true, fragueiro: -2m, sanVicente: 0m);

        var r = await Caso().EjecutarAsync(7, Fragueiro, 1m);

        Assert.Contains("En Fragueiro la existencia está en negativo (-2): faltan 1.", r.Value.Aviso);
    }

    [Fact]
    public async Task SinArticuloNiCantidad_Invalido()
    {
        var sinArticulo = await Caso().EjecutarAsync(null, Fragueiro, 1m);
        var sinCantidad = await Caso().EjecutarAsync(7, Fragueiro, null);

        Assert.Equal((TipoError.Invalido, TipoError.Invalido), (sinArticulo.Tipo, sinCantidad.Tipo));
        Assert.Contains("artículo", sinArticulo.Error);
        Assert.Contains("cantidad", sinCantidad.Error);
    }
    /// <summary>La salida tiene algo (5) y le faltan 3: aunque 5 ≥ 3, la salida nunca es «la otra».</summary>
    [Fact]
    public async Task LaSalidaConExistenciaMayorQueElFaltante_NoSeOfreceASiMisma()
    {
        Articulo(7, true, fragueiro: 5m, sanVicente: 0m);

        var r = await Caso().EjecutarAsync(7, Fragueiro, 8m);

        Assert.Equal(3m, r.Value.Faltante);
        Assert.Empty(r.Value.OtrasQueCubren);
        Assert.DoesNotContain("Fragueiro tiene", r.Value.Aviso);
    }

    [Fact]
    public async Task ExistenciaCeroEnLaSalida_ElAvisoDiceHay0()
    {
        Articulo(7, true, fragueiro: 0m, sanVicente: 0m);

        var r = await Caso().EjecutarAsync(7, Fragueiro, 2m);

        Assert.StartsWith("En Fragueiro hay 0: faltan 2.", r.Value.Aviso);
    }

    [Fact]
    public async Task ConDecimales_ElAvisoUsaComaDecimal()
    {
        Articulo(7, true, fragueiro: 1.5m, sanVicente: 0m);

        var r = await Caso().EjecutarAsync(7, Fragueiro, 2.25m);

        Assert.StartsWith("En Fragueiro hay 1,5: faltan 0,75.", r.Value.Aviso);
    }

    [Fact]
    public async Task SinArticulo_InvalidoConCantidadValida()
    {
        var r = await Caso().EjecutarAsync(null, Fragueiro, 1m);

        Assert.Equal(TipoError.Invalido, r.Tipo);
        Assert.Equal("Falta el artículo.", r.Error);
    }
}
