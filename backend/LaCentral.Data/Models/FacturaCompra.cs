using System;
using System.Collections.Generic;

namespace LaCentral.Data.Models;

/// <summary>
/// Factura de compra de un proveedor. Importes en pesos argentinos: la empresa no opera en moneda extranjera (decisión D7, 07/10/2026). El sistema anterior admite moneda y cotización por comprobante y por línea (APS-005); acá queda excluido del alcance de forma deliberada. El destino de stock se carga por línea, no por comprobante (D9).
/// </summary>
public partial class FacturaCompra
{
    public int Id { get; set; }

    public int ProveedorId { get; set; }

    public string Numero { get; set; } = null!;

    public DateOnly FechaEmision { get; set; }

    public DateOnly? FechaVencimiento { get; set; }

    /// <summary>
    /// Percepción de IVA que el proveedor adiciona al comprobante. Dato transcripto del PDF: el sistema no calcula alícuotas ni liquida impuestos.
    /// </summary>
    public decimal? PercepcionIva { get; set; }

    /// <summary>
    /// Percepción de Ingresos Brutos. Dato transcripto, sin cálculo por jurisdicción.
    /// </summary>
    public decimal? PercepcionIibb { get; set; }

    /// <summary>
    /// Percepción municipal. Dato transcripto.
    /// </summary>
    public decimal? PercepcionMunicipal { get; set; }

    /// <summary>
    /// Percepción de Ganancias. Dato transcripto.
    /// </summary>
    public decimal? PercepcionGanancias { get; set; }

    public string Estado { get; set; } = null!;

    public string Origen { get; set; } = null!;

    public int UsuarioId { get; set; }

    public DateTime FechaRegistro { get; set; }

    public string? MotivoAnulacion { get; set; }

    public DateTime? FechaAnulacion { get; set; }

    public int? UsuarioAnulacionId { get; set; }

    /// <summary>
    /// Quién autorizó la anulación cuando se pedía doble certificación (hasta el 23/11/2026). Desde la D-S7-04 anula un ADMINISTRADOR solo y queda NULL. Alimenta R-08.
    /// </summary>
    public int? UsuarioAutorizacionId { get; set; }

    /// <summary>
    /// Indica si la operación se respaldó con comprobante fiscal. TRUE por defecto.
    /// </summary>
    public bool ConComprobanteFiscal { get; set; }

    /// <summary>
    /// Tipo de ESTA factura (A o B). El A suma 21 % de IVA y se copia su número tal cual; el B no suma IVA y lleva 99 en el primer tramo del número (Sergio, 13/11/2026). NULL solo en facturas anteriores al script 09.
    /// </summary>
    public char? TipoComprobante { get; set; }

    /// <summary>
    /// Fecha a la que se imputa la compra, aparte de la emisión y el vencimiento (HU-FCO-06). Dato del comprobante, sin lógica financiera.
    /// </summary>
    public DateOnly FechaImputacion { get; set; }

    /// <summary>
    /// Razón social del proveedor tal como estaba al registrar la compra (054 CA9, D-S7-25). La escribe el registro; las de antes del 17 se completaron con la del 29/11/2026.
    /// </summary>
    public string? ProveedorRazonSocial { get; set; }

    /// <summary>
    /// Código del proveedor tal como estaba al registrar la compra (054 CA9, D-S7-25). Lo escribe el registro.
    /// </summary>
    public string? ProveedorCodigo { get; set; }

    public virtual ICollection<ArticuloHistorialCompra> ArticuloHistorialCompraFacturaCompra { get; set; } = new List<ArticuloHistorialCompra>();

    public virtual ICollection<ArticuloHistorialCompra> ArticuloHistorialCompraFacturaCompraNavigation { get; set; } = new List<ArticuloHistorialCompra>();

    public virtual ICollection<FacturaCompraDetalle> FacturaCompraDetalle { get; set; } = new List<FacturaCompraDetalle>();

    public virtual ICollection<NotaCreditoCompraFactura> NotaCreditoCompraFactura { get; set; } = new List<NotaCreditoCompraFactura>();

    public virtual Proveedor Proveedor { get; set; } = null!;

    public virtual Usuario Usuario { get; set; } = null!;

    public virtual Usuario? UsuarioAnulacion { get; set; }

    public virtual Usuario? UsuarioAutorizacion { get; set; }
}
