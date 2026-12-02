namespace LaCentral.UseCases.Entidades;

/// <summary>
/// HU-FCO-01 · Factura de compra de un proveedor, en pesos (D7). Las percepciones (D8),
/// la emisión y el vencimiento son datos transcriptos del comprobante: el sistema no
/// liquida impuestos ni calcula nada con ellos.
/// </summary>
public class FacturaCompra
{
    public int Id { get; set; }
    public int ProveedorId { get; set; }
    public string Numero { get; set; } = string.Empty;
    public DateOnly FechaEmision { get; set; }
    public DateOnly? FechaVencimiento { get; set; }
    /// <summary>HU-FCO-06 CA-006: aparte de la emisión y el vencimiento.</summary>
    public DateOnly FechaImputacion { get; set; }
    /// <summary>HU-FCO-06: "A" o "B", de esta factura. De él salen el 99 y el IVA.</summary>
    public string TipoComprobante { get; set; } = string.Empty;
    public decimal PercepcionIva { get; set; }
    public decimal PercepcionIibb { get; set; }
    public decimal PercepcionMunicipal { get; set; }
    public decimal PercepcionGanancias { get; set; }
    public int UsuarioId { get; set; }
    public DateTime FechaRegistro { get; set; }
    /// <summary>HU-FCO-05 (029) CA-006: se cargó desde el PDF del proveedor (`origen = 'PDF'`).</summary>
    public bool DesdePdf { get; set; }
    public List<FacturaCompraDetalle> Lineas { get; set; } = new();
}

/// <summary>Una línea: un artículo, su destino de stock (D9) y lo que costó.</summary>
public class FacturaCompraDetalle
{
    public int ArticuloId { get; set; }
    public short SucursalId { get; set; }
    public decimal Cantidad { get; set; }
    public decimal PrecioUnitario { get; set; }
    public decimal DescuentoPorcentaje { get; set; }
    public decimal Descuento2Porcentaje { get; set; }
    public decimal Descuento3Porcentaje { get; set; }
    /// <summary>D-S6-15: el externo por marca o por artículo (el 5 % de pago contado de ETMAN).</summary>
    public decimal Descuento4Porcentaje { get; set; }
    /// <summary>058 CA-003: la alícuota de IVA de la línea, en porcentaje. Sin dato, 21 % (D-S7-29).</summary>
    public decimal AlicuotaIva { get; set; } = 21m;
    /// <summary>054b CA7/CA8: el código del proveedor con que se compró, normalizado como la ficha; null si no se sabe.</summary>
    public string? CodigoProveedor { get; set; }

    /// <summary>
    /// El costo unitario que pasa a ser el costo vigente del artículo y queda en su
    /// historial de compra: el precio neto del descuento de la línea, en centavos como
    /// articulo.precio_costo (NUMERIC(14,2)). El medio centavo se aleja del cero, como
    /// redondea PostgreSQL. Las percepciones son de la cabecera y no entran (D8).
    /// </summary>
    // HU-FCO-06: los cuatro descuentos (D-S6-15) son sucesivos y se redondea una sola vez, al final.
    public decimal CostoUnitario =>
        Math.Round(PrecioUnitario * (100m - DescuentoPorcentaje) / 100m * (100m - Descuento2Porcentaje) / 100m
            * (100m - Descuento3Porcentaje) / 100m * (100m - Descuento4Porcentaje) / 100m, 2, MidpointRounding.AwayFromZero);
}
