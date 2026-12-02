using System;
using System.Collections.Generic;

namespace LaCentral.Data.Models;

/// <summary>
/// Códigos de los proveedores para cada artículo propio. Es la vinculación con el catálogo: proveedor_articulo se cruza por (proveedor_id, codigo). Un artículo puede tener varios códigos del mismo proveedor; cada código de un proveedor apunta a un solo artículo (D2 revisada, D-S7-06, 25/11/2026).
/// </summary>
public partial class ArticuloCodigoAlternativo
{
    public int Id { get; set; }

    public int ArticuloId { get; set; }

    public int ProveedorId { get; set; }

    public string Codigo { get; set; } = null!;

    /// <summary>
    /// Quién vinculó este código del proveedor al artículo (054 CA1). NULL en los códigos de antes del 16 y en los cargados desde la ficha del artículo (D-S7-07, 25/11/2026).
    /// </summary>
    public int? UsuarioId { get; set; }

    /// <summary>
    /// Cuándo se vinculó. NULL si y solo si usuario_id es NULL (aca_vinculacion_coherente).
    /// </summary>
    public DateTime? FechaVinculacion { get; set; }

    /// <summary>
    /// Cuándo se retiró el código al desvincularlo porque figura en una factura de compra (054 CA8). NULL = vigente. Un código retirado no aparece en búsquedas, comparador, candidatos ni compras nuevas, y no se vuelve a vincular (PS-02, 29/11/2026).
    /// </summary>
    public DateTime? FechaRetiro { get; set; }

    /// <summary>
    /// Quién retiró el código. NULL si y solo si fecha_retiro es NULL (aca_retiro_coherente).
    /// </summary>
    public int? UsuarioRetiroId { get; set; }

    public virtual Articulo Articulo { get; set; } = null!;

    public virtual Proveedor Proveedor { get; set; } = null!;

    public virtual Usuario? Usuario { get; set; }

    public virtual Usuario? UsuarioRetiro { get; set; }
}
