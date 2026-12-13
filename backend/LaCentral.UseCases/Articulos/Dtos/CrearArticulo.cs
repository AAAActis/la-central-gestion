namespace LaCentral.UseCases.Articulos.Dtos;

/// <summary>Un código de proveedor para el artículo. D2: uno por proveedor.</summary>
public sealed record CodigoProveedorRequest(int ProveedorId, string Codigo);

/// <summary>
/// HU-ART-01. El código interno NO viene en la petición: lo genera el sistema.
/// Costo y precios tampoco: nacen en null hasta la primera factura de compra.
/// </summary>
/// C4 (D-S8-01): CodigoOriginal y Marca son opcionales; vacíos, no se guardan.
public sealed record CrearArticuloRequest(
    string Nombre, IReadOnlyList<CodigoProveedorRequest> CodigosProveedor,
    string? CodigoOriginal = null, string? Marca = null);

public sealed record CrearArticuloResponse(int Id, string CodigoInterno);
