namespace LaCentral.UseCases.FacturasVenta.Dtos;

/// <summary>
/// HU-FVE-03 (023). Los datos administrativos que se pueden corregir: la sucursal de salida (CA-001), la orden
/// de compra y el móvil. La salida es obligatoria. OC o móvil ausentes (null) quedan como están; vacíos ("")
/// se borran. <see cref="ClienteId"/> y <see cref="Lineas"/> están solo
/// para negar el cambio con un mensaje (CA-003 y CA-002): si vienen, no se aplican.
/// </summary>
public sealed record ModificarFacturaVentaRequest(
    short? SucursalId,
    string? OrdenCompra = null,
    string? Movil = null,
    int? ClienteId = null,
    IReadOnlyList<LineaFacturaVentaRequest>? Lineas = null);

/// <summary>Lo que el caso de uso necesita de la factura, leído con la fila bloqueada.</summary>
public sealed record FacturaVentaParaModificar(
    string Numero, bool Activa, int ClienteId, short SucursalId, string? OrdenCompra = null, string? Movil = null);

/// <summary>La modificación ya validada, como la escribe el repositorio.</summary>
public sealed record ModificacionFacturaVenta(
    int FacturaId, short SalidaAnterior, short SalidaNueva, string? OrdenCompra, string? Movil);
