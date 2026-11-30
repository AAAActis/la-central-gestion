using LaCentral.Data.Models;
using LaCentral.UseCases.Comun;
using LaCentral.UseCases.FacturasCompra.Dtos;
using LaCentral.UseCases.Puertos;
using Microsoft.EntityFrameworkCore;

namespace LaCentral.Data.Repositorios;

public class FacturaCompraRepositorio : IFacturaCompraRepositorio
{
    // Valores de los CHECK fc_estado_valido y fc_origen_valido.
    private const string EstadoActiva = "ACTIVA";
    private const string EstadoAnulada = "ANULADA";
    private const string OrigenManual = "MANUAL";
    private const string OrigenPdf = "PDF";
    // stock.cantidad es NUMERIC(12,3): la parte entera tiene a lo sumo 9 dígitos.
    private const decimal LimiteStock = 1_000_000_000m;

    private readonly LaCentralDbContext _context;

    public FacturaCompraRepositorio(LaCentralDbContext context) => _context = context;

    public async Task<FacturaCompraExistente?> ObtenerNumeroActivoAsync(int proveedorId, string numero, CancellationToken ct = default)
        => await _context.FacturaCompra.AsNoTracking()
            .Where(f => f.ProveedorId == proveedorId && f.Numero == numero && f.Estado == EstadoActiva)
            .Select(f => new FacturaCompraExistente(f.Id, f.Numero, f.FechaEmision))
            .FirstOrDefaultAsync(ct);

    public async Task<short?> ObtenerIdReclamosAsync(CancellationToken ct = default)
        => await _context.Sucursal.Where(s => s.EsReclamos).Select(s => (short?)s.Id).SingleOrDefaultAsync(ct);

    public async Task<IReadOnlyDictionary<int, bool>> ObtenerEstadoArticulosAsync(IReadOnlyCollection<int> ids, CancellationToken ct = default)
        => await _context.Articulo.AsNoTracking()
            .Where(a => ids.Contains(a.Id))
            .ToDictionaryAsync(a => a.Id, a => a.Activo, ct);

    /// <summary>
    /// Varias sentencias (SaveChanges, el upsert de stock, ExecuteUpdate): son atómicas
    /// solo porque el caso de uso las ejecuta dentro de IUnidadDeTrabajo, que abre UNA
    /// transacción sobre este mismo DbContext.
    /// </summary>
    public async Task<Result<int>> RegistrarConEfectosAsync(LaCentral.UseCases.Entidades.FacturaCompra factura, CancellationToken ct = default)
    {
        var fila = new FacturaCompra
        {
            ProveedorId = factura.ProveedorId,
            Numero = factura.Numero,
            FechaEmision = factura.FechaEmision,
            FechaVencimiento = factura.FechaVencimiento,
            FechaImputacion = factura.FechaImputacion,
            TipoComprobante = factura.TipoComprobante[0],
            PercepcionIva = factura.PercepcionIva,
            PercepcionIibb = factura.PercepcionIibb,
            PercepcionMunicipal = factura.PercepcionMunicipal,
            PercepcionGanancias = factura.PercepcionGanancias,
            Estado = EstadoActiva,
            Origen = factura.DesdePdf ? OrigenPdf : OrigenManual,
            UsuarioId = factura.UsuarioId,
            FechaRegistro = factura.FechaRegistro,
            FacturaCompraDetalle = factura.Lineas.Select(l => new FacturaCompraDetalle
            {
                ArticuloId = l.ArticuloId,
                SucursalId = l.SucursalId,
                Cantidad = l.Cantidad,
                PrecioUnitario = l.PrecioUnitario,
                DescuentoPorcentaje = l.DescuentoPorcentaje,
                Descuento2Porcentaje = l.Descuento2Porcentaje,
                Descuento3Porcentaje = l.Descuento3Porcentaje,
                Descuento4Porcentaje = l.Descuento4Porcentaje
            }).ToList()
        };
        _context.FacturaCompra.Add(fila);
        await _context.SaveChangesAsync(ct);

        foreach (var linea in factura.Lineas)
        {
            // D9: suma en el destino de la línea. El incremento lo hace el motor, así dos
            // compras simultáneas del mismo artículo no se pisan; si no había fila, se crea.
            // Si la suma no entra en stock.cantidad, el WHERE no actualiza (0 filas) en lugar
            // de desbordar (22003): es Invalido y la unidad de trabajo descarta todo.
            var filas = await _context.Database.ExecuteSqlInterpolatedAsync($"""
                INSERT INTO stock (articulo_id, sucursal_id, cantidad)
                VALUES ({linea.ArticuloId}, {linea.SucursalId}, {linea.Cantidad})
                ON CONFLICT (articulo_id, sucursal_id)
                DO UPDATE SET cantidad = stock.cantidad + EXCLUDED.cantidad
                WHERE stock.cantidad + EXCLUDED.cantidad < {LimiteStock}
                """, ct);
            if (filas == 0)
                return Result<int>.Failure(TipoError.Invalido,
                    $"El stock del artículo {linea.ArticuloId} en la sucursal {linea.SucursalId} superaría el máximo que se puede registrar.");

            // Por Id, nunca por código (Crítico 3).
            await _context.Articulo.Where(a => a.Id == linea.ArticuloId)
                .ExecuteUpdateAsync(s => s
                    .SetProperty(a => a.PrecioCosto, linea.CostoUnitario)
                    .SetProperty(a => a.UltimoProveedorId, factura.ProveedorId), ct);

            _context.ArticuloHistorialCompra.Add(new ArticuloHistorialCompra
            {
                ArticuloId = linea.ArticuloId,
                ProveedorId = factura.ProveedorId,
                FacturaCompraId = fila.Id,
                PrecioCosto = linea.CostoUnitario,
                Fecha = factura.FechaRegistro,
                Anulado = false
            });
        }
        await _context.SaveChangesAsync(ct);

        return Result<int>.Success(fila.Id);
    }

    public async Task<(IReadOnlyList<FacturaCompraResumen> Items, int Total)> BuscarAsync(
        FiltroFacturasCompra filtro, int pagina, int tamanoPagina, CancellationToken ct = default)
    {
        var consulta = _context.FacturaCompra.AsNoTracking();
        if (filtro.ProveedorId is { } proveedor) consulta = consulta.Where(f => f.ProveedorId == proveedor);
        if (filtro.Numero is { } numero) consulta = consulta.Where(f => f.Numero == numero);
        if (filtro.EmisionDesde is { } emisionDesde) consulta = consulta.Where(f => f.FechaEmision >= emisionDesde);
        if (filtro.EmisionHasta is { } emisionHasta) consulta = consulta.Where(f => f.FechaEmision <= emisionHasta);
        if (filtro.VencimientoDesde is { } vencimientoDesde) consulta = consulta.Where(f => f.FechaVencimiento >= vencimientoDesde);
        if (filtro.VencimientoHasta is { } vencimientoHasta) consulta = consulta.Where(f => f.FechaVencimiento <= vencimientoHasta);

        var total = await consulta.CountAsync(ct);
        var items = await consulta
            .OrderByDescending(f => f.FechaEmision).ThenByDescending(f => f.Id)
            .Skip((pagina - 1) * tamanoPagina).Take(tamanoPagina)
            .Select(f => new FacturaCompraResumen(f.Id, f.ProveedorId, f.Proveedor.RazonSocial, f.Numero,
                f.TipoComprobante.HasValue ? f.TipoComprobante.Value.ToString() : "", f.FechaEmision, f.FechaVencimiento,
                f.Estado != EstadoActiva))
            .ToListAsync(ct);
        return (items, total);
    }

    public async Task<FacturaCompraParaAnular?> ObtenerParaAnularAsync(int id, CancellationToken ct = default)
        => await _context.FacturaCompra.AsNoTracking()
            .Where(f => f.Id == id)
            .Select(f => new FacturaCompraParaAnular(f.Id, f.Numero, f.Estado == EstadoActiva,
                f.FacturaCompraDetalle.Select(d => d.ArticuloId).Distinct().ToList()))
            .FirstOrDefaultAsync(ct);

    /// <summary>
    /// Como el registro, varias sentencias que son atómicas solo porque el caso de uso las
    /// ejecuta dentro de IUnidadDeTrabajo.
    /// </summary>
    public async Task<FacturaCompraParaCorregirDestino?> ObtenerParaCorregirDestinoAsync(int id, CancellationToken ct = default)
        => await _context.FacturaCompra.AsNoTracking()
            .Where(f => f.Id == id)
            .Select(f => new FacturaCompraParaCorregirDestino(f.Id, f.Numero, f.Estado == EstadoActiva,
                f.FacturaCompraDetalle.OrderBy(d => d.ArticuloId).ThenBy(d => d.SucursalId)
                    .Select(d => new LineaParaCorregirDestino(d.ArticuloId, d.SucursalId, d.Cantidad, d.PrecioUnitario,
                        d.DescuentoPorcentaje, d.Descuento2Porcentaje, d.Descuento3Porcentaje, d.Descuento4Porcentaje))
                    .ToList()))
            .FirstOrDefaultAsync(ct);

    public async Task<DestinoFacturaCompraLeido?> ObtenerDestinoAsync(int id, CancellationToken ct = default)
    {
        var factura = await _context.FacturaCompra.AsNoTracking()
            .Where(f => f.Id == id)
            .Select(f => new
            {
                f.Id, f.Numero, Activa = f.Estado == EstadoActiva,
                Lineas = f.FacturaCompraDetalle.OrderBy(d => d.Articulo.CodigoInterno).ThenBy(d => d.SucursalId)
                    .Select(d => new LineaDestinoDto(d.ArticuloId, d.Articulo.CodigoInterno, d.Articulo.Nombre, d.SucursalId, d.Cantidad))
                    .ToList()
            })
            .FirstOrDefaultAsync(ct);
        if (factura is null)
            return null;
        // HU-FCO-07 CA-008: Reclamos no es destino de una compra.
        var sucursales = await _context.Sucursal.AsNoTracking().Where(s => !s.EsReclamos).OrderBy(s => s.Id)
            .Select(s => new SucursalDestinoDto(s.Id, s.Nombre)).ToListAsync(ct);
        return new DestinoFacturaCompraLeido(factura.Activa, new DestinoFacturaCompraDto(factura.Id, factura.Numero, factura.Lineas, sucursales));
    }

    /// <summary>
    /// 027: los movimientos vienen planificados en orden por el caso de uso, así que nunca dejan
    /// dos líneas con la misma clave. Atómicos solo dentro de IUnidadDeTrabajo, como el registro.
    /// </summary>
    public async Task<Result> CorregirDestinoAsync(int facturaId, IReadOnlyList<MovimientoDestino> movimientos, CancellationToken ct = default)
    {
        foreach (var m in movimientos)
        {
            var lineas = m.Junta
                ? await _context.Database.ExecuteSqlInterpolatedAsync($"""
                    UPDATE factura_compra_detalle SET cantidad = cantidad + {m.Cantidad}
                    WHERE factura_compra_id = {facturaId} AND articulo_id = {m.ArticuloId} AND sucursal_id = {m.Hacia}
                    """, ct)
                  + await _context.Database.ExecuteSqlInterpolatedAsync($"""
                    DELETE FROM factura_compra_detalle
                    WHERE factura_compra_id = {facturaId} AND articulo_id = {m.ArticuloId} AND sucursal_id = {m.Desde}
                    """, ct)
                : 2 * await _context.Database.ExecuteSqlInterpolatedAsync($"""
                    UPDATE factura_compra_detalle SET sucursal_id = {m.Hacia}
                    WHERE factura_compra_id = {facturaId} AND articulo_id = {m.ArticuloId} AND sucursal_id = {m.Desde}
                    """, ct);
            if (lineas != 2)
                return Result.Failure(TipoError.Conflicto, $"La línea del artículo {m.ArticuloId} con destino {m.Desde} cambió mientras se corregía.");

            // CA-006: resta aunque quede negativo, como la anulación (028 CA-003).
            var resta = await _context.Database.ExecuteSqlInterpolatedAsync($"""
                UPDATE stock SET cantidad = cantidad - {m.Cantidad}
                WHERE articulo_id = {m.ArticuloId} AND sucursal_id = {m.Desde}
                  AND cantidad - {m.Cantidad} > {-LimiteStock}
                """, ct);
            var suma = await _context.Database.ExecuteSqlInterpolatedAsync($"""
                INSERT INTO stock (articulo_id, sucursal_id, cantidad)
                VALUES ({m.ArticuloId}, {m.Hacia}, {m.Cantidad})
                ON CONFLICT (articulo_id, sucursal_id)
                DO UPDATE SET cantidad = stock.cantidad + EXCLUDED.cantidad
                WHERE stock.cantidad + EXCLUDED.cantidad < {LimiteStock}
                """, ct);
            if (resta == 0 || suma == 0)
                return Result.Failure(TipoError.Invalido,
                    $"El stock del artículo {m.ArticuloId} no se puede mover de la sucursal {m.Desde} a la {m.Hacia}.");
        }
        return Result.Success();
    }

    public async Task<Result> AnularConEfectosAsync(AnulacionFacturaCompra anulacion, CancellationToken ct = default)
    {
        // La cabecera primero y solo si sigue ACTIVA: dos anulaciones simultáneas no restan dos veces.
        var marcadas = await _context.FacturaCompra
            .Where(f => f.Id == anulacion.FacturaId && f.Estado == EstadoActiva)
            .ExecuteUpdateAsync(s => s
                .SetProperty(f => f.Estado, EstadoAnulada)
                .SetProperty(f => f.MotivoAnulacion, anulacion.Motivo)
                .SetProperty(f => f.FechaAnulacion, anulacion.Fecha)
                .SetProperty(f => f.UsuarioAnulacionId, anulacion.UsuarioId)
                .SetProperty(f => f.UsuarioAutorizacionId, anulacion.UsuarioAutorizacionId), ct);
        if (marcadas == 0)
            return Result.Failure(TipoError.Conflicto, "La factura ya no está activa.");

        var lineas = await _context.FacturaCompraDetalle.AsNoTracking()
            .Where(d => d.FacturaCompraId == anulacion.FacturaId)
            .OrderBy(d => d.ArticuloId).ThenBy(d => d.SucursalId)
            .Select(d => new { d.ArticuloId, d.SucursalId, d.Cantidad })
            .ToListAsync(ct);
        foreach (var linea in lineas)
        {
            // CA-003: resta aunque quede negativo. Si no entra en stock.cantidad, 0 filas: Invalido.
            var filas = await _context.Database.ExecuteSqlInterpolatedAsync($"""
                UPDATE stock SET cantidad = cantidad - {linea.Cantidad}
                WHERE articulo_id = {linea.ArticuloId} AND sucursal_id = {linea.SucursalId}
                  AND cantidad - {linea.Cantidad} > {-LimiteStock}
                """, ct);
            if (filas == 0)
                return Result.Failure(TipoError.Invalido,
                    $"El stock del artículo {linea.ArticuloId} en la sucursal {linea.SucursalId} no se puede revertir.");
        }

        await _context.ArticuloHistorialCompra
            .Where(h => h.FacturaCompraId == anulacion.FacturaId)
            .ExecuteUpdateAsync(s => s.SetProperty(h => h.Anulado, true), ct);

        // CA-001 y CA-002: cada artículo vuelve a su último registro válido. Sin ninguno, queda
        // sin último proveedor y conserva el costo que tiene.
        foreach (var articuloId in lineas.Select(l => l.ArticuloId).Distinct())
        {
            var anterior = await _context.ArticuloHistorialCompra.AsNoTracking()
                .Where(h => h.ArticuloId == articuloId && !h.Anulado)
                .OrderByDescending(h => h.Fecha).ThenByDescending(h => h.Id)
                .Select(h => new { h.PrecioCosto, h.ProveedorId })
                .FirstOrDefaultAsync(ct);
            var articulo = _context.Articulo.Where(a => a.Id == articuloId);
            if (anterior is null)
                await articulo.ExecuteUpdateAsync(s => s.SetProperty(a => a.UltimoProveedorId, (int?)null), ct);
            else
                await articulo.ExecuteUpdateAsync(s => s
                    .SetProperty(a => a.PrecioCosto, anterior.PrecioCosto)
                    .SetProperty(a => a.UltimoProveedorId, anterior.ProveedorId), ct);
        }

        return Result.Success();
    }

    public async Task<IReadOnlyDictionary<string, int>> ObtenerArticulosPorCodigoProveedorAsync(
        int proveedorId, IReadOnlyCollection<string> codigos, CancellationToken ct = default)
        => await _context.ArticuloCodigoAlternativo.AsNoTracking()
            .Where(c => c.ProveedorId == proveedorId && codigos.Contains(c.Codigo) && c.Articulo.Activo)
            .ToDictionaryAsync(c => c.Codigo, c => c.ArticuloId, ct);

    public async Task<short?> ObtenerSucursalIdPorCodigoAsync(string codigo, CancellationToken ct = default)
        => await _context.Sucursal.AsNoTracking()
            .Where(s => s.Codigo == codigo && !s.EsReclamos)
            .Select(s => (short?)s.Id)
            .FirstOrDefaultAsync(ct);
}
