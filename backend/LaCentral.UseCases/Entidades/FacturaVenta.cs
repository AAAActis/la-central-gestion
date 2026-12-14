namespace LaCentral.UseCases.Entidades;

/// <summary>
/// HU-FVE-01 · Factura de venta a un cliente, en pesos (D7). La venta no emite el comprobante fiscal
/// (Mandato v4): el número se copia del comprobante (D-S8-03, P8-03). Sale de UNA sucursal.
/// </summary>
public class FacturaVenta
{
    public int Id { get; set; }
    public int ClienteId { get; set; }
    public string Numero { get; set; } = string.Empty;
    public DateOnly Fecha { get; set; }
    /// <summary>La ubicación de salida: de ahí baja el stock (HU-STK-03).</summary>
    public short SucursalId { get; set; }
    /// <summary>Cómo se cobró ESTA venta (D-S5-01), uno de <see cref="MediosCobro.Validos"/>.</summary>
    public string MedioCobro { get; set; } = string.Empty;
    public string? OrdenCompra { get; set; }
    public string? Movil { get; set; }
    public bool ConComprobanteFiscal { get; set; } = true;
    public int UsuarioId { get; set; }
    public DateTime FechaRegistro { get; set; }
    public List<FacturaVentaDetalle> Lineas { get; set; } = new();

    /// <summary>HU-FVE-01 CA-005: la suma de las líneas, cada una redondeada a centavos.</summary>
    public decimal Total => Lineas.Sum(l => l.Subtotal);
}

/// <summary>Una línea: un artículo (una sola vez por factura), cuánto y a qué precio.</summary>
public class FacturaVentaDetalle
{
    public int ArticuloId { get; set; }
    public decimal Cantidad { get; set; }
    public decimal PrecioUnitario { get; set; }
    public decimal Subtotal => Math.Round(Cantidad * PrecioUnitario, 2, MidpointRounding.AwayFromZero);
}

/// <summary>Los valores del CHECK <c>factura_venta_medio_cobro_dominio</c> (script 07, B.3).</summary>
public static class MediosCobro
{
    public static readonly IReadOnlyList<string> Validos =
        ["EFECTIVO", "TRANSFERENCIA", "TARJETA DE DEBITO", "TARJETA DE CREDITO", "CUENTA CORRIENTE"];
}
