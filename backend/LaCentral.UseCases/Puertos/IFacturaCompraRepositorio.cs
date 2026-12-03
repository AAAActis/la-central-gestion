using LaCentral.UseCases.Comun;
using LaCentral.UseCases.Entidades;
using LaCentral.UseCases.FacturasCompra.Dtos;

namespace LaCentral.UseCases.Puertos;

/// <summary>HU-FCO-01 · Registro de la factura de compra y de sus efectos.</summary>
public interface IFacturaCompraRepositorio
{
    /// <summary>
    /// La factura ACTIVA con ese número para ese proveedor, o null (CA2). Es la
    /// validación previa: ante concurrencia decide ux_factura_compra_numero_activa.
    /// </summary>
    Task<FacturaCompraExistente?> ObtenerNumeroActivoAsync(int proveedorId, string numero, CancellationToken ct = default);

    /// <summary>HU-FCO-07 CA-008: el Id del depósito Reclamos, que no es destino de una compra; null si no hay.</summary>
    Task<short?> ObtenerIdReclamosAsync(CancellationToken ct = default);

    /// <summary>Id → activo de los artículos pedidos. Los que no existen no aparecen.</summary>
    Task<IReadOnlyDictionary<int, bool>> ObtenerEstadoArticulosAsync(IReadOnlyCollection<int> ids, CancellationToken ct = default);

    /// <summary>
    /// Escribe la cabecera y el detalle, incrementa el stock del destino de cada línea
    /// (D9), actualiza costo y último proveedor y agrega el historial de compra, SOLO
    /// de los artículos comprados. Se llama dentro de IUnidadDeTrabajo: si algo falla,
    /// no queda nada. Devuelve el Id que generó la base, o Invalido si el stock de un
    /// destino no entra en su columna: el caso de uso lo devuelve y la unidad de trabajo
    /// descarta lo escrito.
    /// </summary>
    Task<Result<int>> RegistrarConEfectosAsync(FacturaCompra factura, CancellationToken ct = default);

    /// <summary>
    /// HU-FCO-02: las facturas que cumplen el filtro (activas y anuladas), de la emisión más
    /// reciente a la más antigua, una página.
    /// </summary>
    Task<(IReadOnlyList<FacturaCompraResumen> Items, int Total)> BuscarAsync(
        FiltroFacturasCompra filtro, int pagina, int tamanoPagina, CancellationToken ct = default);

    /// <summary>HU-FCO-04: la factura con su estado y los artículos de su detalle, o null.</summary>
    Task<FacturaCompraParaAnular?> ObtenerParaAnularAsync(int id, CancellationToken ct = default);

    /// <summary>
    /// HU-FCO-04: marca la factura ANULADA, resta del stock del destino de cada línea (puede
    /// quedar negativo, CA-003), anula sus registros de historial y devuelve a cada artículo
    /// el costo y el proveedor de su último registro válido; sin registro válido queda sin
    /// último proveedor y con el costo que tenía (CA-002). Se llama dentro de IUnidadDeTrabajo.
    /// </summary>
    Task<Result> AnularConEfectosAsync(AnulacionFacturaCompra anulacion, CancellationToken ct = default);

    /// <summary>HU-FCO-03 (027): la factura con su estado y sus líneas, o null. Se llama con la factura bloqueada.</summary>
    Task<FacturaCompraParaCorregirDestino?> ObtenerParaCorregirDestinoAsync(int id, CancellationToken ct = default);

    /// <summary>HU-FCO-03 (027): las líneas con su artículo y las sucursales que pueden ser destino (sin Reclamos), o null.</summary>
    Task<DestinoFacturaCompraLeido?> ObtenerDestinoAsync(int id, CancellationToken ct = default);

    /// <summary>
    /// HU-FCO-03 (027): ejecuta los movimientos en orden (cambia o junta la línea y mueve el
    /// stock, que puede quedar negativo, CA-006). Se llama dentro de IUnidadDeTrabajo.
    /// </summary>
    Task<Result> CorregirDestinoAsync(int facturaId, IReadOnlyList<MovimientoDestino> movimientos, CancellationToken ct = default);

    /// <summary>
    /// HU-FCO-05 (029) CA-004: código del proveedor → Id del artículo ACTIVO que lo tiene en
    /// `articulo_codigo_alternativo`. Los que no coinciden no aparecen.
    /// </summary>
    Task<IReadOnlyDictionary<string, int>> ObtenerArticulosPorCodigoProveedorAsync(
        int proveedorId, IReadOnlyCollection<string> codigos, CancellationToken ct = default);

    /// <summary>
    /// Fix E: el Id de la sucursal con ese <c>codigo</c> («FR», «SV»), o null si no existe o es el depósito
    /// Reclamos (no es destino de una factura de compra).
    /// </summary>
    Task<short?> ObtenerSucursalIdPorCodigoAsync(string codigo, CancellationToken ct = default);

    /// <summary>058 CA-004: la factura con sus líneas tal como se guardaron, para sus totales. null si no existe.</summary>
    Task<FacturaCompra?> ObtenerParaTotalesAsync(int id, CancellationToken ct = default);

    /// <summary>058 CA-007: la alícuota de IVA por defecto de cada artículo (sin dato, 21 %).</summary>
    Task<IReadOnlyDictionary<int, decimal>> ObtenerAlicuotasIvaAsync(IReadOnlyCollection<int> articuloIds, CancellationToken ct = default);
}
