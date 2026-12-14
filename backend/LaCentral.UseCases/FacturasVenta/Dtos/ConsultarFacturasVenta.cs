namespace LaCentral.UseCases.FacturasVenta.Dtos;

/// <summary>HU-FVE-02 (022): todos los criterios son opcionales y se combinan.</summary>
public sealed record FiltroFacturasVenta(
    int? ClienteId = null,
    string? Numero = null,
    DateOnly? Desde = null,
    DateOnly? Hasta = null);

/// <summary>Una fila del listado. CA-005: las anuladas vienen marcadas.</summary>
public sealed record FacturaVentaResumen(
    int Id, int ClienteId, string Cliente, string Numero, DateOnly Fecha, short SucursalId, string Sucursal,
    string MedioCobro, decimal Total, bool Anulada);

/// <summary>Una línea de la factura, con el subtotal redondeado como en el registro.</summary>
public sealed record LineaFacturaVentaDto(
    int ArticuloId, string Codigo, string Articulo, decimal Cantidad, decimal PrecioUnitario, decimal Subtotal);

/// <summary>La factura completa, con su anulación si la tiene.</summary>
public sealed record FacturaVentaDetalleDto(
    int Id, int ClienteId, string Cliente, string Numero, DateOnly Fecha, short SucursalId, string Sucursal,
    string MedioCobro, string? OrdenCompra, string? Movil, bool ConComprobanteFiscal, decimal Total,
    bool Anulada, string? MotivoAnulacion, DateTime? FechaAnulacion, IReadOnlyList<LineaFacturaVentaDto> Lineas);
