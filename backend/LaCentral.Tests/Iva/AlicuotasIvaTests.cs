using LaCentral.UseCases.Iva;

namespace LaCentral.Tests.Iva;

/// <summary>058 CA-001 y CA-004 (D-S7-29): las alícuotas de la configuración y el IVA discriminado.</summary>
public class AlicuotasIvaTests
{
    [Fact]
    public void CA001_LasDeLaConfiguracion_SinRepetir_DeMayorAMenor_YAdmiteUnaNueva()
    {
        var alicuotas = new AlicuotasIva([10.5m, 21m, 27m, 21m]);

        Assert.Equal([27m, 21m, 10.5m], alicuotas.Porcentajes);
        Assert.True(alicuotas.Admite(27m));
        Assert.True(alicuotas.Admite(10.50m));
        Assert.False(alicuotas.Admite(5m));
    }

    [Fact]
    public void PorDefecto_SonVeintiunoYDiezComaCinco()
        => Assert.Equal([21m, 10.5m], AlicuotasIva.PorDefecto.Porcentajes);

    [Fact]
    public void CA004_AgrupaPorAlicuota_YRedondeaElIvaDeCadaUnaACentavos()
    {
        // 21 %: 100 + 0,15 = 100,15 → 21,0315 → 21,03. 10,5 %: 0,15 → 0,01575 → 0,02.
        var ivas = AlicuotasIva.Discriminar([(21m, 100m), (10.5m, 0.15m), (21m, 0.15m)]);

        Assert.Equal([new IvaPorAlicuota(21m, 100.15m, 21.03m), new IvaPorAlicuota(10.5m, 0.15m, 0.02m)], ivas);
    }

    [Fact]
    public void CA004_CeroEsExento_YVaConSuNeto()
        => Assert.Equal([new IvaPorAlicuota(0m, 50m, 0m)], AlicuotasIva.Discriminar([(0m, 50m)]));
}
