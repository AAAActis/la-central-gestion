using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;

namespace LaCentral.Api.Dtos;

/// <summary>
/// HU-ART-01. Sin código interno (lo genera el sistema), sin costo y sin precios
/// (nacen en null). Las reglas de negocio las valida el caso de uso.
/// </summary>
public record CrearArticuloRequest
{
    [Required(ErrorMessage = "El nombre es obligatorio.")]
    [MaxLength(200, ErrorMessage = "El nombre no puede superar los 200 caracteres.")]
    public string Nombre { get; init; } = string.Empty;


    public List<CodigoProveedorRequest>? CodigosProveedor { get; init; }

    /// <summary>C4 (D-S8-01): opcionales; el largo (60) lo valida el caso de uso sobre el valor normalizado.</summary>
    public string? CodigoOriginal { get; init; }
    public string? Marca { get; init; }
}

public record CodigoProveedorRequest
{
    public int ProveedorId { get; init; }

    [Required(ErrorMessage = "El código de proveedor es obligatorio.")]
    [MaxLength(60, ErrorMessage = "El código de proveedor no puede superar los 60 caracteres.")]
    public string Codigo { get; init; } = string.Empty;
}
