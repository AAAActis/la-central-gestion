using LaCentral.UseCases.Comun;
using LaCentral.UseCases.Entidades;
using LaCentral.UseCases.FacturasVenta.Dtos;

namespace LaCentral.UseCases.Puertos;

/// <summary>HU-FVE-01 · Registro de la factura de venta y de su descuento de stock.</summary>
public interface IFacturaVentaRepositorio
{
    /// <summary>
    /// La factura de venta ACTIVA con ese número, o null (CA-003). Es la validación previa: ante
    /// concurrencia decide <c>ux_factura_venta_numero_activa</c>.
    /// </summary>
    Task<FacturaVentaExistente?> ObtenerNumeroActivoAsync(string numero, CancellationToken ct = default);

    /// <summary>Id → activo de los artículos pedidos. Los que no existen no aparecen.</summary>
    Task<IReadOnlyDictionary<int, bool>> ObtenerEstadoArticulosAsync(IReadOnlyCollection<int> ids, CancellationToken ct = default);

    /// <summary>Las sucursales que pueden ser ubicación de salida: todas menos el depósito Reclamos.</summary>
    Task<IReadOnlyCollection<short>> ObtenerSucursalesDeSalidaAsync(CancellationToken ct = default);

    /// <summary>
    /// Escribe la cabecera ACTIVA y el detalle y resta del stock de la sucursal de salida la cantidad
    /// de cada línea; puede quedar negativo (HU-STK-03 CA-002) y, si no había fila, se crea en negativo.
    /// Se llama dentro de IUnidadDeTrabajo. Devuelve el Id que generó la base, o Invalido si el stock
    /// no entra en su columna: la unidad de trabajo descarta lo escrito.
    /// </summary>
    Task<Result<int>> RegistrarConEfectosAsync(FacturaVenta factura, CancellationToken ct = default);

    /// <summary>HU-FVE-04 (024): número y estado de la factura, o null si no existe.</summary>
    Task<FacturaVentaParaAnular?> ObtenerParaAnularAsync(int id, CancellationToken ct = default);

    /// <summary>
    /// HU-FVE-04 (024): marca la factura ANULADA (solo si sigue ACTIVA; si no, Conflicto) y devuelve a la
    /// sucursal de salida la cantidad de cada línea (CA-001). Se llama dentro de IUnidadDeTrabajo: si la
    /// devolución no entra en el stock, Invalido y la unidad descarta todo (CA-005).
    /// </summary>
    Task<Result> AnularConEfectosAsync(AnulacionFacturaVenta anulacion, CancellationToken ct = default);

    /// <summary>
    /// HU-FVE-02 (022): las facturas que cumplen el filtro (activas y anuladas), de la fecha más reciente a la
    /// más antigua, una página.
    /// </summary>
    Task<(IReadOnlyList<FacturaVentaResumen> Items, int Total)> BuscarAsync(
        FiltroFacturasVenta filtro, int pagina, int tamanoPagina, CancellationToken ct = default);

    /// <summary>HU-FVE-02 (022): la factura con sus líneas en orden de artículo, o null si no existe.</summary>
    Task<FacturaVentaDetalleDto?> ObtenerDetalleAsync(int id, CancellationToken ct = default);

    /// <summary>
    /// HU-FVE-03 (023): la factura con la fila BLOQUEADA hasta el fin de la transacción (SELECT … FOR UPDATE),
    /// o null si no existe. Se llama dentro de IUnidadDeTrabajo.
    /// </summary>
    Task<FacturaVentaParaModificar?> ObtenerParaModificarAsync(int id, CancellationToken ct = default);

    /// <summary>
    /// HU-FVE-03 (023): escribe salida, OC y móvil y, si la salida cambió, devuelve cada línea a la anterior y la
    /// descuenta de la nueva (P8-02; puede quedar negativa). Se llama dentro de IUnidadDeTrabajo, con la factura
    /// ya bloqueada. Invalido si el stock no entra en su columna: la unidad descarta todo.
    /// </summary>
    Task<Result> ModificarConEfectosAsync(ModificacionFacturaVenta modificacion, CancellationToken ct = default);
}
