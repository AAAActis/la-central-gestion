using System;
using System.Collections.Generic;

namespace LaCentral.Data.Models;

public partial class FacturaCompraDetalle
{
    public int FacturaCompraId { get; set; }

    public int ArticuloId { get; set; }

    public decimal Cantidad { get; set; }

    public decimal PrecioUnitario { get; set; }

    public decimal DescuentoPorcentaje { get; set; }

    /// <summary>
    /// Destino de la mercadería de ESTA línea. Una factura puede repartirse entre Fragueiro y San Vicente, y el sistema anterior lo carga por línea (APS-005, columna «Dep.»). El stock se incrementa contra esta sucursal, no contra una del comprobante.
    /// </summary>
    public short SucursalId { get; set; }

    /// <summary>
    /// Segundo descuento de la línea, sucesivo: se aplica sobre el neto del primero (HU-FCO-06; supuesto a confirmar con Sergio).
    /// </summary>
    public decimal Descuento2Porcentaje { get; set; }

    /// <summary>
    /// Tercer descuento de la línea, sucesivo: se aplica sobre el neto del segundo.
    /// </summary>
    public decimal Descuento3Porcentaje { get; set; }

    /// <summary>
    /// Cuarto descuento de la línea, sucesivo: se aplica sobre el neto del tercero. Para los descuentos externos por marca o por artículo, como el 5 % de pago contado de ETMAN, que no figura en la factura (Sergio, 17/11/2026, D-S6-15).
    /// </summary>
    public decimal Descuento4Porcentaje { get; set; }

    /// <summary>
    /// Costo del artículo justo antes de registrar esta línea. NULL = no tenía costo (desconocido, nunca cero). Al anular la factura, el costo vuelve a este valor si nadie lo cambió después (D-S7-03, 23/11/2026).
    /// </summary>
    public decimal? CostoPrevio { get; set; }

    /// <summary>
    /// TRUE si la línea se registró guardando costo_previo (desde el script 13). FALSE en las anteriores: su anulación usa el último registro válido de articulo_historial_compra.
    /// </summary>
    public bool CostoPrevioGuardado { get; set; }

    /// <summary>
    /// Alícuota de IVA de la línea, la elegida al registrar (058 CA-003). No cambia si después cambia la del artículo (CA-008). NULL = línea sin dato, se lee como 21 %.
    /// </summary>
    public decimal? AlicuotaIva { get; set; }
    /// Código del proveedor con que se compró la línea, normalizado como en articulo_codigo_alternativo (054 CA7/CA8, 29/11/2026). NULL en las líneas de antes del 17 y en las cargadas sin código.
    /// </summary>
    public string? CodigoProveedor { get; set; }

    public virtual Articulo Articulo { get; set; } = null!;

    public virtual FacturaCompra FacturaCompra { get; set; } = null!;

    public virtual Sucursal Sucursal { get; set; } = null!;
}
