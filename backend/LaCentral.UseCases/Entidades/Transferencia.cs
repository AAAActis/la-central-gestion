namespace LaCentral.UseCases.Entidades;

/// <summary>
/// HU-STK-04 · Traslado de mercadería entre dos ubicaciones. No se edita ni se borra (CA-005): un error se
/// corrige con una transferencia inversa.
/// </summary>
public class Transferencia
{
    public int Id { get; set; }
    public short SucursalOrigenId { get; set; }
    public short SucursalDestinoId { get; set; }
    public int UsuarioId { get; set; }
    public DateTime Fecha { get; set; }
    public string? Observaciones { get; set; }
    public List<TransferenciaDetalle> Lineas { get; set; } = new();
}

/// <summary>Un artículo (una sola vez por transferencia) y cuánto se mueve.</summary>
public class TransferenciaDetalle
{
    public int ArticuloId { get; set; }
    public decimal Cantidad { get; set; }
}
