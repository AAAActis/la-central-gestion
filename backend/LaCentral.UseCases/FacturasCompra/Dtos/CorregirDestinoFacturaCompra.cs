namespace LaCentral.UseCases.FacturasCompra.Dtos;

/// <summary>
/// HU-FCO-03 (027) v1.1, D-S7-26: corregir la sucursal de destino de una factura de compra
/// ya registrada. Una de dos: <c>SucursalId</c> lleva toda la factura a esa sucursal (CA-001);
/// <c>Lineas</c> corrige solo esas líneas (CA-005). Quién corrige sale de la sesión.
/// </summary>
public sealed record CorregirDestinoFacturaCompraRequest(short? SucursalId, IReadOnlyList<CambioDestinoLinea>? Lineas);

/// <summary>Una línea se identifica por su artículo y su destino actual (la clave de factura_compra_detalle).</summary>
public sealed record CambioDestinoLinea(int ArticuloId, short SucursalId, short NuevaSucursalId);

/// <summary>Una línea de la factura tal como está, con lo que decide si dos líneas se pueden juntar.</summary>
public sealed record LineaParaCorregirDestino(
    int ArticuloId, short SucursalId, decimal Cantidad, decimal PrecioUnitario, decimal DescuentoPorcentaje,
    decimal Descuento2Porcentaje, decimal Descuento3Porcentaje, decimal Descuento4Porcentaje, string? CodigoProveedor = null, decimal? AlicuotaIva = null);

public sealed record FacturaCompraParaCorregirDestino(int Id, string Numero, bool Activa, IReadOnlyList<LineaParaCorregirDestino> Lineas);

/// <summary>
/// Lo que el repositorio ejecuta, en orden. <c>Junta</c>: el artículo ya tiene una línea en la
/// sucursal nueva, con el mismo precio y los mismos descuentos; se le suma la cantidad y la
/// línea de antes se borra. Sin <c>Junta</c>, la línea cambia de sucursal. En los dos casos el
/// stock resta <c>Cantidad</c> en <c>Desde</c> (puede quedar negativo, CA-006) y la suma en <c>Hacia</c>.
/// </summary>
public sealed record MovimientoDestino(int ArticuloId, short Desde, short Hacia, decimal Cantidad, bool Junta);

/// <summary>027 · lo que la pantalla necesita para corregir el destino: las líneas y las sucursales que pueden ser destino.</summary>
public sealed record DestinoFacturaCompraDto(int Id, string Numero, IReadOnlyList<LineaDestinoDto> Lineas, IReadOnlyList<SucursalDestinoDto> Sucursales);

public sealed record LineaDestinoDto(int ArticuloId, string CodigoInterno, string Nombre, short SucursalId, decimal Cantidad);

public sealed record SucursalDestinoDto(short Id, string Nombre);

/// <summary>Lo que lee el repositorio: el DTO y si la factura sigue activa.</summary>
public sealed record DestinoFacturaCompraLeido(bool Activa, DestinoFacturaCompraDto Destino);
