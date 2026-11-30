using System;
using System.Collections.Generic;

namespace LaCentral.Data.Models;

/// <summary>
/// Mercadería devuelta en una nota de crédito por devolución. Sin precio: la nota no cambia costos.
/// </summary>
public partial class NotaCreditoCompraDetalle
{
    public int NotaCreditoCompraId { get; set; }

    public int ArticuloId { get; set; }

    /// <summary>
    /// Origen de la mercadería de ESTA línea: la sucursal que la devuelve o el depósito Reclamos, elegido por línea como el destino de la factura (D9). El stock baja contra esta ubicación.
    /// </summary>
    public short SucursalId { get; set; }

    public decimal Cantidad { get; set; }

    /// <summary>
    /// En una devolución, la alícuota de la línea de la factura de ese artículo (058 CA-005, D-S7-27, Sergio 30/11/2026). NULL = sin dato, se lee como 21 %.
    /// </summary>
    public decimal? AlicuotaIva { get; set; }

    public virtual Articulo Articulo { get; set; } = null!;

    public virtual NotaCreditoCompra NotaCreditoCompra { get; set; } = null!;

    public virtual Sucursal Sucursal { get; set; } = null!;
}
