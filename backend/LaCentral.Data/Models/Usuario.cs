using System;
using System.Collections.Generic;

namespace LaCentral.Data.Models;

/// <summary>
/// Un usuario representa un puesto de trabajo, no una persona. La trazabilidad alcanza a la terminal desde la que se operó.
/// </summary>
public partial class Usuario
{
    public int Id { get; set; }

    public string NombreUsuario { get; set; } = null!;

    public string HashContrasena { get; set; } = null!;

    public short RolId { get; set; }

    public short SucursalId { get; set; }

    public bool Activo { get; set; }

    public string? MotivoBaja { get; set; }

    public DateTime? FechaBaja { get; set; }

    public DateTime FechaAlta { get; set; }

    public virtual ICollection<ArticuloCodigoAlternativo> ArticuloCodigoAlternativoUsuario { get; set; } = new List<ArticuloCodigoAlternativo>();

    public virtual ICollection<ArticuloCodigoAlternativo> ArticuloCodigoAlternativoUsuarioRetiro { get; set; } = new List<ArticuloCodigoAlternativo>();

    public virtual ICollection<ArticuloHistorialBaja> ArticuloHistorialBajaUsuarioBaja { get; set; } = new List<ArticuloHistorialBaja>();

    public virtual ICollection<ArticuloHistorialBaja> ArticuloHistorialBajaUsuarioReactivacion { get; set; } = new List<ArticuloHistorialBaja>();

    public virtual ICollection<ArticuloPrecioModalidad> ArticuloPrecioModalidad { get; set; } = new List<ArticuloPrecioModalidad>();

    public virtual ICollection<ClienteHistorialBaja> ClienteHistorialBajaUsuarioBaja { get; set; } = new List<ClienteHistorialBaja>();

    public virtual ICollection<ClienteHistorialBaja> ClienteHistorialBajaUsuarioReactivacion { get; set; } = new List<ClienteHistorialBaja>();

    public virtual ICollection<FacturaCompra> FacturaCompraUsuario { get; set; } = new List<FacturaCompra>();

    public virtual ICollection<FacturaCompra> FacturaCompraUsuarioAnulacion { get; set; } = new List<FacturaCompra>();

    public virtual ICollection<FacturaCompra> FacturaCompraUsuarioAutorizacion { get; set; } = new List<FacturaCompra>();

    public virtual ICollection<FacturaVenta> FacturaVentaUsuario { get; set; } = new List<FacturaVenta>();

    public virtual ICollection<FacturaVenta> FacturaVentaUsuarioAnulacion { get; set; } = new List<FacturaVenta>();

    public virtual ICollection<FacturaVenta> FacturaVentaUsuarioAutorizacion { get; set; } = new List<FacturaVenta>();

    public virtual ICollection<NotaCreditoCompra> NotaCreditoCompraUsuario { get; set; } = new List<NotaCreditoCompra>();

    public virtual ICollection<NotaCreditoCompra> NotaCreditoCompraUsuarioAnulacion { get; set; } = new List<NotaCreditoCompra>();

    public virtual ICollection<NotaCreditoCompra> NotaCreditoCompraUsuarioAutorizacion { get; set; } = new List<NotaCreditoCompra>();

    public virtual ICollection<ProveedorHistorialBaja> ProveedorHistorialBajaUsuarioBaja { get; set; } = new List<ProveedorHistorialBaja>();

    public virtual ICollection<ProveedorHistorialBaja> ProveedorHistorialBajaUsuarioReactivacion { get; set; } = new List<ProveedorHistorialBaja>();

    public virtual Rol Rol { get; set; } = null!;

    public virtual Sucursal Sucursal { get; set; } = null!;

    public virtual ICollection<Transferencia> Transferencia { get; set; } = new List<Transferencia>();

    public virtual UsuarioHistorialBaja? UsuarioHistorialBajaUsuario { get; set; }

    public virtual ICollection<UsuarioHistorialBaja> UsuarioHistorialBajaUsuarioBaja { get; set; } = new List<UsuarioHistorialBaja>();

    public virtual ICollection<UsuarioHistorialBaja> UsuarioHistorialBajaUsuarioReactivacion { get; set; } = new List<UsuarioHistorialBaja>();
}
