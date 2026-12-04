using LaCentral.UseCases.Comun;

namespace LaCentral.Tests.Comun;

/// <summary>Auditoría 04/12 F2: los bordes de lo que la base acepta. El 400 por HTTP está en TercerosValidacionApiPostgreSqlTests.</summary>
public class ValidacionTercerosTests
{
    private static Result Contacto(int telefono = 10, int direccion = 10) =>
        ValidacionTerceros.Validar(null, [new string('1', telefono)], [new string('a', direccion)]);

    [Fact]
    public void TelefonoYDireccion_HastaElMaximoDeLaBase_SonValidos() => Assert.True(Contacto(60, 120).IsSuccess);

    [Theory]
    [InlineData(61, 10, "teléfono")]
    [InlineData(10, 121, "dirección")]
    public void TelefonoODireccion_UnoMasQueLaBase_SonInvalidos(int telefono, int direccion, string campo)
    {
        var r = Contacto(telefono, direccion);
        Assert.Equal(TipoError.Invalido, r.Tipo);
        Assert.Contains(campo, r.Error);
    }

    [Fact]
    public void SinTelefonosNiDirecciones_EsValido() => Assert.True(ValidacionTerceros.Validar(null, null, null).IsSuccess);

    [Theory]
    [InlineData("30-12345678-9", true)]
    [InlineData(null, true)]
    [InlineData("", true)]
    [InlineData("30123456789", false)]
    [InlineData("30-12345678-99", false)]
    [InlineData("3O-12345678-9", false)]
    [InlineData("٣٠-12345678-9", false)] // dígitos árabes: \d los aceptaría, el CHECK no
    public void Cuit_SoloConElFormatoDeLaBase(string? cuit, bool valido)
    {
        var r = ValidacionTerceros.Validar(cuit, null, null);
        Assert.Equal(valido, r.IsSuccess);
        if (!valido) Assert.Contains("CUIT", r.Error);
    }

    [Theory]
    [InlineData(120, 300, true)]
    [InlineData(121, 10, false)]
    [InlineData(10, 301, false)]
    public void Proveedor_RazonSocialYUrlHastaElMaximoDeLaBase(int razon, int url, bool valido)
    {
        var r = ValidacionTerceros.ValidarProveedor(new string('R', razon), "30-12345678-9", new string('u', url), null, null);
        Assert.Equal(valido, r.IsSuccess);
    }

    [Fact]
    public void Proveedor_TambienValidaCuitYContacto()
    {
        Assert.Contains("CUIT", ValidacionTerceros.ValidarProveedor("P", "30123456789", null, null, null).Error);
        Assert.Contains("teléfono", ValidacionTerceros.ValidarProveedor("P", null, null, [new string('1', 61)], null).Error);
    }
}
