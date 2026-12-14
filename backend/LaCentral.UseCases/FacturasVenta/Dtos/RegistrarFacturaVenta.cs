namespace LaCentral.UseCases.FacturasVenta.Dtos;

/// <summary>Una línea: el precio llega de la pantalla, propuesto desde la modalidad y editable (D-S8-03, P8-01).</summary>
public sealed record LineaFacturaVentaRequest(int ArticuloId, decimal Cantidad, decimal PrecioUnitario);

/// <summary>
/// HU-FVE-01. Sin usuario: sale de la sesión. Sin total: se calcula de las líneas (CA-005).
/// <c>SucursalId</c> es la ubicación de salida (HU-STK-03).
/// </summary>
public sealed record RegistrarFacturaVentaRequest(
    int ClienteId,
    string? Numero,
    DateOnly? Fecha,
    short? SucursalId,
    string? MedioCobro,
    IReadOnlyList<LineaFacturaVentaRequest>? Lineas,
    string? OrdenCompra = null,
    string? Movil = null,
    bool ConComprobanteFiscal = true);

public sealed record RegistrarFacturaVentaResponse(int Id, decimal Total);

/// <summary>La factura activa con la que choca un número repetido (CA-003).</summary>
public sealed record FacturaVentaExistente(int Id, string Numero, DateOnly Fecha);
