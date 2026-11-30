namespace LaCentral.UseCases.Iva;

/// <summary>
/// 058 CA-001 (D-S7-29): las alícuotas de IVA que se ofrecen salen de la configuración
/// (<c>Iva:Alicuotas</c>), así que una nueva no cambia código. En porcentaje: 21, 10,5…
/// </summary>
public sealed class AlicuotasIva
{
    /// <summary>D-S7-29: una alícuota sin dato se lee como 21 %. D-S7-27: la bonificación va siempre al 21 %.</summary>
    public const decimal General = 21m;

    public static readonly AlicuotasIva PorDefecto = new([21m, 10.5m]);

    public AlicuotasIva(IEnumerable<decimal> porcentajes) => Porcentajes = porcentajes.Distinct().OrderDescending().ToArray();

    public IReadOnlyList<decimal> Porcentajes { get; }

    public bool Admite(decimal porcentaje) => Porcentajes.Contains(porcentaje);

    /// <summary>CA-004: el neto y su IVA de cada alícuota, redondeado a centavos por alícuota.</summary>
    public static IReadOnlyList<IvaPorAlicuota> Discriminar(IEnumerable<(decimal Alicuota, decimal Neto)> netos) =>
        // De mayor a menor alícuota, como el comprobante: el orden no depende de cómo vinieron las líneas.
        netos.GroupBy(n => n.Alicuota).OrderByDescending(g => g.Key)
            .Select(g => (Alicuota: g.Key, Neto: g.Sum(n => n.Neto)))
            .Select(g => new IvaPorAlicuota(g.Alicuota, g.Neto, Math.Round(g.Neto * g.Alicuota / 100m, 2, MidpointRounding.AwayFromZero)))
            .ToArray();
}

/// <summary>CA-004: el neto gravado a una alícuota y su IVA.</summary>
public sealed record IvaPorAlicuota(decimal Alicuota, decimal Neto, decimal Iva);
