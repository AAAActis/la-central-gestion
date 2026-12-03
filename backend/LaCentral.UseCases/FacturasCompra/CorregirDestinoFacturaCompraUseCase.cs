using LaCentral.UseCases.Comun;
using LaCentral.UseCases.FacturasCompra.Dtos;
using LaCentral.UseCases.Puertos;

using LaCentral.UseCases.Iva;
namespace LaCentral.UseCases.FacturasCompra;

/// <summary>
/// HU-FCO-03 (027) v1.1 · corregir la sucursal de destino de una factura de compra (D-S7-26,
/// Sergio, 29/11/2026): toda la factura a una sucursal (CA-001) o línea por línea (CA-005).
/// Mueve el stock, que puede quedar en negativo (CA-006). Solo ADMINISTRADOR (CA-007). No
/// toca artículos, cantidades, precios ni el proveedor (CA-002, CA-003): el pedido no los trae.
/// </summary>
public class CorregirDestinoFacturaCompraUseCase
{
    private readonly IFacturaCompraRepositorio _facturas;
    private readonly IArticuloRepositorio _articulos;
    private readonly IUnidadDeTrabajo _unidadDeTrabajo;
    private readonly IContextoUsuario _contexto;
    private readonly INotaCreditoCompraRepositorio _notas;

    public CorregirDestinoFacturaCompraUseCase(
        IFacturaCompraRepositorio facturas,
        IArticuloRepositorio articulos,
        IUnidadDeTrabajo unidadDeTrabajo,
        IContextoUsuario contexto,
        INotaCreditoCompraRepositorio notas)
    {
        _facturas = facturas;
        _articulos = articulos;
        _unidadDeTrabajo = unidadDeTrabajo;
        _contexto = contexto;
        _notas = notas;
    }

    public async Task<Result> EjecutarAsync(int facturaId, CorregirDestinoFacturaCompraRequest request, CancellationToken ct = default)
    {
        if (_contexto.UsuarioId <= 0)
            return Result.Failure(TipoError.NoAutorizado, "No se pudo determinar el usuario que ejecuta la operación.");
        if (!_contexto.EsAdministrador)
            return Result.Failure(TipoError.Prohibido, "Solo un ADMINISTRADOR puede corregir el destino de una factura de compra.");
        var porLinea = request.Lineas is { Count: > 0 };
        if (porLinea == request.SucursalId.HasValue)
            return Result.Failure(TipoError.Invalido,
                "Indicá una sucursal para toda la factura o las líneas a corregir, una de las dos.");

        var destinos = porLinea ? request.Lineas!.Select(c => c.NuevaSucursalId).Distinct().ToList() : [request.SucursalId!.Value];
        var sucursales = await _articulos.ObtenerSucursalesAsync(ct);
        if (destinos.FirstOrDefault(d => !sucursales.Contains(d)) is var inexistente && inexistente != 0)
            return Result.Failure(TipoError.Invalido, $"La sucursal {inexistente} no existe.");
        // HU-FCO-07 CA-008: a Reclamos se llega por transferencia o devolución, nunca por compra.
        var reclamos = await _facturas.ObtenerIdReclamosAsync(ct);
        if (destinos.Any(d => d == reclamos))
            return Result.Failure(TipoError.Invalido, "El depósito Reclamos no es destino de una compra: elegí una sucursal.");

        return await _unidadDeTrabajo.EjecutarAsync(async token =>
        {
            // D-S6-22: consultar las notas bloquea la factura; las líneas se leen después, ya bloqueadas.
            var notas = await _notas.ObtenerVigentesDeFacturaAsync(facturaId, token);
            var factura = await _facturas.ObtenerParaCorregirDestinoAsync(facturaId, token);
            if (factura is null)
                return Result.Failure(TipoError.NoEncontrado, "La factura de compra indicada no existe.");
            if (!factura.Activa)
                return Result.Failure(TipoError.Conflicto, $"La factura {factura.Numero} está anulada: no se puede modificar.");
            // Una devolución ya salió del destino de antes: como en la anulación, primero se anulan las notas.
            if (notas.Count > 0)
                return Result.Failure(TipoError.Conflicto,
                    $"La factura {factura.Numero} tiene notas de crédito vigentes ({string.Join(", ", notas)}): primero se anulan las notas y después se corrige el destino.");

            var cambios = porLinea
                ? request.Lineas!
                : factura.Lineas.Select(l => new CambioDestinoLinea(l.ArticuloId, l.SucursalId, request.SucursalId!.Value)).ToList();
            var movimientos = Planificar(factura, cambios);
            if (!movimientos.IsSuccess)
                return movimientos;
            if (movimientos.Value.Count == 0)
                return Result.Success();
            return await _facturas.CorregirDestinoAsync(facturaId, movimientos.Value, token);
        }, ct);
    }

    /// <summary>
    /// Aplica los cambios en orden sobre una copia de las líneas, que es lo que después hace el
    /// repositorio: así una línea que llega a una sucursal donde el artículo ya tiene otra se junta
    /// con ella (la clave de la línea es artículo y sucursal), y nunca hay dos con la misma clave.
    /// </summary>
    private static Result<IReadOnlyList<MovimientoDestino>> Planificar(
        FacturaCompraParaCorregirDestino factura, IReadOnlyList<CambioDestinoLinea> cambios)
    {
        var lineas = factura.Lineas.ToDictionary(l => (l.ArticuloId, l.SucursalId));
        var pedidas = new HashSet<(int, short)>();
        var llegadas = new HashSet<(int, short)>();
        var movimientos = new List<MovimientoDestino>();
        foreach (var cambio in cambios)
        {
            var origen = (cambio.ArticuloId, cambio.SucursalId);
            if (!pedidas.Add(origen))
                return Fallo($"La línea del artículo {cambio.ArticuloId} con destino {cambio.SucursalId} está dos veces en el pedido.");
            if (!factura.Lineas.Any(l => (l.ArticuloId, l.SucursalId) == origen))
                return Fallo($"La factura {factura.Numero} no tiene una línea del artículo {cambio.ArticuloId} con destino {cambio.SucursalId}.");
            if (cambio.NuevaSucursalId == cambio.SucursalId)
                continue;
            if (llegadas.Contains(origen))
                return Fallo($"El artículo {cambio.ArticuloId} no puede salir de la sucursal {cambio.SucursalId} y llegar a ella en el mismo pedido: no se intercambian destinos de un mismo artículo.");

            var linea = lineas[origen];
            var destino = (cambio.ArticuloId, cambio.NuevaSucursalId);
            var junta = lineas.TryGetValue(destino, out var existente);
            if (junta && !MismasCondiciones(linea, existente!))
                return Result<IReadOnlyList<MovimientoDestino>>.Failure(TipoError.Conflicto,
                    $"El artículo {cambio.ArticuloId} ya tiene una línea con destino {cambio.NuevaSucursalId} con otro precio, descuento, código del proveedor o alícuota: no se pueden juntar.");
            // factura_compra_detalle.cantidad es NUMERIC(12,3): cada línea entra, la suma puede no entrar.
            if (junta && existente!.Cantidad + linea.Cantidad > 999_999_999.999m)
                return Fallo($"Las líneas del artículo {cambio.ArticuloId} juntas en la sucursal {cambio.NuevaSucursalId} pasan de la cantidad máxima de una línea.");

            movimientos.Add(new MovimientoDestino(cambio.ArticuloId, cambio.SucursalId, cambio.NuevaSucursalId, linea.Cantidad, junta));
            lineas.Remove(origen);
            lineas[destino] = junta ? existente! with { Cantidad = existente!.Cantidad + linea.Cantidad } : linea with { SucursalId = cambio.NuevaSucursalId };
            llegadas.Add(destino);
        }
        return Result<IReadOnlyList<MovimientoDestino>>.Success(movimientos);
    }

    private static bool MismasCondiciones(LineaParaCorregirDestino a, LineaParaCorregirDestino b) =>
        a.PrecioUnitario == b.PrecioUnitario && a.DescuentoPorcentaje == b.DescuentoPorcentaje
        && a.Descuento2Porcentaje == b.Descuento2Porcentaje && a.Descuento3Porcentaje == b.Descuento3Porcentaje
        && a.Descuento4Porcentaje == b.Descuento4Porcentaje
        // 054b: la línea juntada se queda con un solo código del proveedor.
        && a.CodigoProveedor == b.CodigoProveedor
        // 058: juntar alícuotas distintas cambiaría el IVA de la factura. Sin dato, 21 % (D-S7-29).
        && (a.AlicuotaIva ?? AlicuotasIva.General) == (b.AlicuotaIva ?? AlicuotasIva.General);

    private static Result<IReadOnlyList<MovimientoDestino>> Fallo(string mensaje) =>
        Result<IReadOnlyList<MovimientoDestino>>.Failure(TipoError.Invalido, mensaje);
}
