using System.Text.Json.Serialization;

namespace LaCentral.Api.Dtos;

/// <summary>
/// HU-FCO-03 (027) v1.1. Solo el destino: un campo que no sea la sucursal (el proveedor, un
/// artículo, una cantidad, un precio) se rechaza con 400 en vez de ignorarse (CA-002, CA-003).
/// </summary>
[JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Disallow)]
public sealed record CorregirDestinoFacturaCompraRequest
{
    /// <summary>Toda la factura a esta sucursal (CA-001). Va esto o <c>Lineas</c>.</summary>
    public short? SucursalId { get; init; }
    /// <summary>Solo estas líneas (CA-005).</summary>
    public IReadOnlyList<CambioDestinoLineaRequest>? Lineas { get; init; }
}

[JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Disallow)]
public sealed record CambioDestinoLineaRequest
{
    /// <summary>Con <c>SucursalId</c>, identifica la línea; no cambia el artículo.</summary>
    public int ArticuloId { get; init; }
    /// <summary>El destino que tiene hoy la línea.</summary>
    public short SucursalId { get; init; }
    public short NuevaSucursalId { get; init; }
}
