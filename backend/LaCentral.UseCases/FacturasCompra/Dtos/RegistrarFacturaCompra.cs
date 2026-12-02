namespace LaCentral.UseCases.FacturasCompra.Dtos;

/// <summary>
/// Una línea del comprobante. D9: el destino de stock es de la línea. HU-FCO-06: hasta cuatro
/// descuentos, sucesivos (cada uno sobre el neto del anterior); el cuarto, los externos por
/// marca o por artículo (D-S6-15). 058 CA-003: AlicuotaIva, la de la línea (la pantalla propone la del
/// artículo); sin dato, 21 % (D-S7-29).
/// marca o por artículo (D-S6-15). 054b: <c>CodigoProveedor</c>, el código con que se compró (el del
/// PDF, o el elegido en la pantalla); null si no se sabe.
/// </summary>
public sealed record LineaFacturaCompraRequest(
    int ArticuloId, short SucursalId, decimal Cantidad, decimal PrecioUnitario, decimal DescuentoPorcentaje,
    decimal Descuento2Porcentaje = 0m, decimal Descuento3Porcentaje = 0m, decimal Descuento4Porcentaje = 0m,
    decimal? AlicuotaIva = null);
    string? CodigoProveedor = null);

/// <summary>
/// HU-FCO-01. Sin usuario: sale de la sesión. Las percepciones (D8) son datos del
/// comprobante; si no se informan, son cero, como el DEFAULT de la columna.
/// HU-FCO-06: el tipo de comprobante (A o B) es de esta factura; la imputación, si no se
/// informa, es la emisión.
/// HU-FCO-05 (029) CA-006: DesdePdf deja constancia de que se cargó desde el PDF del proveedor.
/// </summary>
public sealed record RegistrarFacturaCompraRequest(
    int ProveedorId,
    string Numero,
    DateOnly FechaEmision,
    DateOnly? FechaVencimiento,
    decimal PercepcionIva,
    decimal PercepcionIibb,
    decimal PercepcionMunicipal,
    decimal PercepcionGanancias,
    IReadOnlyList<LineaFacturaCompraRequest>? Lineas,
    string? TipoComprobante = null,
    DateOnly? FechaImputacion = null,
    bool DesdePdf = false);

public sealed record RegistrarFacturaCompraResponse(int Id);

/// <summary>La factura activa con la que choca un número repetido (CA2).</summary>
public sealed record FacturaCompraExistente(int Id, string Numero, DateOnly FechaEmision);

/// <summary>
/// HU-FCO-06 CA-014 y CA-015: lo que suma la factura antes de confirmarla. Neto: las líneas
/// con sus descuentos. IVA: 21 % del neto si el comprobante es A, cero si es B.
/// </summary>
/// <summary>058 CA-004: el IVA, discriminado por alícuota en <c>Alicuotas</c> (vacío en un B) y sumado en <c>Iva</c>.</summary>
public sealed record TotalesFacturaCompra(decimal Neto, decimal Iva, decimal Percepciones, decimal Total,
    IReadOnlyList<LaCentral.UseCases.Iva.IvaPorAlicuota>? Alicuotas = null);
