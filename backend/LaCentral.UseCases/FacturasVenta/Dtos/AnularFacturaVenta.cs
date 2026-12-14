namespace LaCentral.UseCases.FacturasVenta.Dtos;

/// <summary>
/// HU-FVE-04 (024). Quién anula sale de la sesión y tiene que ser ADMINISTRADOR (P8-04, provisoria
/// D-S8-03, como la compra D-S7-04). El motivo es obligatorio (CA-002).
/// </summary>
public sealed record AnularFacturaVentaRequest(string? Motivo);

/// <summary>Lo que el caso de uso necesita saber de la factura antes de anularla.</summary>
public sealed record FacturaVentaParaAnular(int Id, string Numero, bool Activa);

/// <summary>La anulación ya validada, como la escribe el repositorio.</summary>
public sealed record AnulacionFacturaVenta(int FacturaId, string Motivo, int UsuarioId, DateTime Fecha);
