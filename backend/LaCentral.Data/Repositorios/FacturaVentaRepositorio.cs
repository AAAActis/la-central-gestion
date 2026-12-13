using LaCentral.Data.Models;
using LaCentral.UseCases.Comun;
using LaCentral.UseCases.FacturasVenta.Dtos;
using LaCentral.UseCases.Puertos;
using Microsoft.EntityFrameworkCore;

namespace LaCentral.Data.Repositorios;

public class FacturaVentaRepositorio : IFacturaVentaRepositorio
{
    // Valor del CHECK fv_estado_valido.
    private const string EstadoActiva = "ACTIVA";
    private const string EstadoAnulada = "ANULADA";
    // stock.cantidad es NUMERIC(12,3): la parte entera tiene a lo sumo 9 dígitos.
    private const decimal LimiteStock = 1_000_000_000m;

    private readonly LaCentralDbContext _context;

    public FacturaVentaRepositorio(LaCentralDbContext context) => _context = context;

    public async Task<FacturaVentaExistente?> ObtenerNumeroActivoAsync(string numero, CancellationToken ct = default)
        => await _context.FacturaVenta.AsNoTracking()
            .Where(f => f.Numero == numero && f.Estado == EstadoActiva)
            .Select(f => new FacturaVentaExistente(f.Id, f.Numero, f.Fecha))
            .FirstOrDefaultAsync(ct);

    public async Task<IReadOnlyDictionary<int, bool>> ObtenerEstadoArticulosAsync(IReadOnlyCollection<int> ids, CancellationToken ct = default)
        => await _context.Articulo.AsNoTracking()
            .Where(a => ids.Contains(a.Id))
            .ToDictionaryAsync(a => a.Id, a => a.Activo, ct);

    public async Task<IReadOnlyCollection<short>> ObtenerSucursalesDeSalidaAsync(CancellationToken ct = default)
        => await _context.Sucursal.AsNoTracking().Where(s => !s.EsReclamos).Select(s => s.Id).ToListAsync(ct);

    /// <summary>
    /// Varias sentencias (SaveChanges y un upsert de stock por línea): son atómicas solo porque el caso
    /// de uso las ejecuta dentro de IUnidadDeTrabajo, que abre UNA transacción sobre este mismo DbContext.
    /// </summary>
    public async Task<Result<int>> RegistrarConEfectosAsync(LaCentral.UseCases.Entidades.FacturaVenta factura, CancellationToken ct = default)
    {
        var fila = new FacturaVenta
        {
            ClienteId = factura.ClienteId,
            Numero = factura.Numero,
            Fecha = factura.Fecha,
            SucursalId = factura.SucursalId,
            MedioCobro = factura.MedioCobro,
            OrdenCompra = factura.OrdenCompra,
            Movil = factura.Movil,
            ConComprobanteFiscal = factura.ConComprobanteFiscal,
            Estado = EstadoActiva,
            UsuarioId = factura.UsuarioId,
            FechaRegistro = factura.FechaRegistro,
            FacturaVentaDetalle = factura.Lineas.Select(l => new FacturaVentaDetalle
            {
                ArticuloId = l.ArticuloId,
                Cantidad = l.Cantidad,
                PrecioUnitario = l.PrecioUnitario
            }).ToList()
        };
        _context.FacturaVenta.Add(fila);
        await _context.SaveChangesAsync(ct);

        // En orden de artículo, como la anulación de compra: dos ventas simultáneas con los mismos artículos
        // en distinto orden toman los bloqueos de stock en el mismo orden y no se trancan (40P01).
        foreach (var linea in factura.Lineas.OrderBy(l => l.ArticuloId))
        {
            // HU-STK-03: resta en la salida, y puede quedar negativo (CA-002). La resta la hace el motor,
            // así dos ventas simultáneas del mismo artículo no se pisan; si no había fila, se crea en
            // negativo. Si el resultado no entra en stock.cantidad, el WHERE no actualiza (0 filas) en
            // lugar de desbordar (22003): es Invalido y la unidad de trabajo descarta todo.
            var filas = await _context.Database.ExecuteSqlInterpolatedAsync($"""
                INSERT INTO stock (articulo_id, sucursal_id, cantidad)
                VALUES ({linea.ArticuloId}, {factura.SucursalId}, {-linea.Cantidad})
                ON CONFLICT (articulo_id, sucursal_id)
                DO UPDATE SET cantidad = stock.cantidad + EXCLUDED.cantidad
                WHERE stock.cantidad + EXCLUDED.cantidad > {-LimiteStock}
                """, ct);
            if (filas == 0)
                return Result<int>.Failure(TipoError.Invalido,
                    $"El stock del artículo {linea.ArticuloId} en la sucursal {factura.SucursalId} quedaría por debajo del mínimo que se puede registrar.");
        }

        return Result<int>.Success(fila.Id);
    }

    public async Task<FacturaVentaParaAnular?> ObtenerParaAnularAsync(int id, CancellationToken ct = default)
        => await _context.FacturaVenta.AsNoTracking()
            .Where(f => f.Id == id)
            .Select(f => new FacturaVentaParaAnular(f.Id, f.Numero, f.Estado == EstadoActiva))
            .FirstOrDefaultAsync(ct);

    /// <summary>
    /// Como el registro, varias sentencias que son atómicas solo porque el caso de uso las ejecuta dentro de
    /// IUnidadDeTrabajo.
    /// </summary>
    public async Task<Result> AnularConEfectosAsync(AnulacionFacturaVenta anulacion, CancellationToken ct = default)
    {
        // La cabecera primero y solo si sigue ACTIVA: la fila queda bloqueada, y una segunda anulación
        // simultánea espera y después no la encuentra ACTIVA (CA-004): el stock no vuelve dos veces.
        var marcadas = await _context.FacturaVenta
            .Where(f => f.Id == anulacion.FacturaId && f.Estado == EstadoActiva)
            .ExecuteUpdateAsync(s => s
                .SetProperty(f => f.Estado, EstadoAnulada)
                .SetProperty(f => f.MotivoAnulacion, anulacion.Motivo)
                .SetProperty(f => f.FechaAnulacion, anulacion.Fecha)
                .SetProperty(f => f.UsuarioAnulacionId, anulacion.UsuarioId), ct);
        if (marcadas == 0)
            return Result.Failure(TipoError.Conflicto, "La factura ya no está activa.");

        var salida = await _context.FacturaVenta.AsNoTracking()
            .Where(f => f.Id == anulacion.FacturaId).Select(f => f.SucursalId).SingleAsync(ct);
        // En orden de artículo, como el registro: dos operaciones simultáneas sobre los mismos artículos
        // toman los bloqueos de stock en el mismo orden y no se trancan (40P01).
        var lineas = await _context.FacturaVentaDetalle.AsNoTracking()
            .Where(d => d.FacturaVentaId == anulacion.FacturaId)
            .OrderBy(d => d.ArticuloId)
            .Select(d => new { d.ArticuloId, d.Cantidad })
            .ToListAsync(ct);
        foreach (var linea in lineas)
        {
            // CA-001: vuelve a la sucursal de salida, la misma de la que salió. Upsert, como el registro: si
            // la fila no está (una corrección de datos a mano), se crea con lo devuelto y la anulación no se
            // traba. Si la suma no entra en stock.cantidad, 0 filas: Invalido y la unidad de trabajo descarta
            // también la marca (CA-005).
            var filas = await _context.Database.ExecuteSqlInterpolatedAsync($"""
                INSERT INTO stock (articulo_id, sucursal_id, cantidad)
                VALUES ({linea.ArticuloId}, {salida}, {linea.Cantidad})
                ON CONFLICT (articulo_id, sucursal_id)
                DO UPDATE SET cantidad = stock.cantidad + EXCLUDED.cantidad
                WHERE stock.cantidad + EXCLUDED.cantidad < {LimiteStock}
                """, ct);
            if (filas == 0)
                return Result.Failure(TipoError.Invalido,
                    $"El stock del artículo {linea.ArticuloId} en la sucursal {salida} no se puede devolver.");
        }
        return Result.Success();
    }

    public async Task<(IReadOnlyList<FacturaVentaResumen> Items, int Total)> BuscarAsync(
        FiltroFacturasVenta filtro, int pagina, int tamanoPagina, CancellationToken ct = default)
    {
        var consulta = _context.FacturaVenta.AsNoTracking();
        if (filtro.ClienteId is { } cliente) consulta = consulta.Where(f => f.ClienteId == cliente);
        if (filtro.Numero is { } numero) consulta = consulta.Where(f => f.Numero == numero);
        if (filtro.Desde is { } desde) consulta = consulta.Where(f => f.Fecha >= desde);
        if (filtro.Hasta is { } hasta) consulta = consulta.Where(f => f.Fecha <= hasta);

        var total = await consulta.CountAsync(ct);
        // El total es la suma de los subtotales redondeados a 2, como lo calcula la entidad al registrar.
        // round(numeric, 2) de PostgreSQL redondea alejándose del cero, igual que MidpointRounding.AwayFromZero.
        var items = await consulta
            .OrderByDescending(f => f.Fecha).ThenByDescending(f => f.Id)
            .Skip((pagina - 1) * tamanoPagina).Take(tamanoPagina)
            .Select(f => new FacturaVentaResumen(f.Id, f.ClienteId, f.Cliente.RazonSocial, f.Numero, f.Fecha,
                f.SucursalId, f.Sucursal.Nombre, f.MedioCobro,
                f.FacturaVentaDetalle.Sum(d => Math.Round(d.Cantidad * d.PrecioUnitario, 2)),
                f.Estado != EstadoActiva))
            .ToListAsync(ct);
        return (items, total);
    }

    public async Task<FacturaVentaDetalleDto?> ObtenerDetalleAsync(int id, CancellationToken ct = default)
    {
        var factura = await _context.FacturaVenta.AsNoTracking()
            .Where(f => f.Id == id)
            .Select(f => new
            {
                f.Id, f.ClienteId, Cliente = f.Cliente.RazonSocial, f.Numero, f.Fecha, f.SucursalId, Sucursal = f.Sucursal.Nombre,
                f.MedioCobro, f.OrdenCompra, f.Movil, f.ConComprobanteFiscal, Anulada = f.Estado != EstadoActiva,
                f.MotivoAnulacion, f.FechaAnulacion,
                Lineas = f.FacturaVentaDetalle.OrderBy(d => d.ArticuloId)
                    .Select(d => new { d.ArticuloId, d.Articulo.CodigoInterno, d.Articulo.Nombre, d.Cantidad, d.PrecioUnitario })
                    .ToList()
            })
            .FirstOrDefaultAsync(ct);
        if (factura is null)
            return null;

        // El subtotal con la misma regla que la entidad del registro (FacturaVentaDetalle.Subtotal).
        var lineas = factura.Lineas.Select(l => new LineaFacturaVentaDto(l.ArticuloId, l.CodigoInterno, l.Nombre, l.Cantidad,
            l.PrecioUnitario, Math.Round(l.Cantidad * l.PrecioUnitario, 2, MidpointRounding.AwayFromZero))).ToList();
        return new FacturaVentaDetalleDto(factura.Id, factura.ClienteId, factura.Cliente, factura.Numero, factura.Fecha,
            factura.SucursalId, factura.Sucursal, factura.MedioCobro, factura.OrdenCompra, factura.Movil,
            factura.ConComprobanteFiscal, lineas.Sum(l => l.Subtotal), factura.Anulada, factura.MotivoAnulacion,
            factura.FechaAnulacion, lineas);
    }

    public async Task<FacturaVentaParaModificar?> ObtenerParaModificarAsync(int id, CancellationToken ct = default)
    {
        // FOR UPDATE: la fila queda tomada hasta el fin de la transacción de la unidad de trabajo.
        var filas = await _context.Database.SqlQuery<FilaParaModificar>($"""
            SELECT numero AS "Numero", estado = {EstadoActiva} AS "Activa", cliente_id AS "ClienteId", sucursal_id AS "SucursalId",
                   orden_compra AS "OrdenCompra", movil AS "Movil"
            FROM factura_venta WHERE id = {id}
            FOR UPDATE
            """).ToListAsync(ct);
        if (filas.Count == 0)
            return null;
        var f = filas[0];
        return new FacturaVentaParaModificar(f.Numero, f.Activa, f.ClienteId, f.SucursalId, f.OrdenCompra, f.Movil);
    }

    private sealed class FilaParaModificar
    {
        public string Numero { get; set; } = "";
        public bool Activa { get; set; }
        public int ClienteId { get; set; }
        public short SucursalId { get; set; }
        public string? OrdenCompra { get; set; }
        public string? Movil { get; set; }
    }

    /// <summary>
    /// Varias sentencias, atómicas solo porque el caso de uso las ejecuta dentro de IUnidadDeTrabajo, con la
    /// factura ya bloqueada por <see cref="ObtenerParaModificarAsync"/>.
    /// </summary>
    public async Task<Result> ModificarConEfectosAsync(ModificacionFacturaVenta modificacion, CancellationToken ct = default)
    {
        await _context.FacturaVenta
            .Where(f => f.Id == modificacion.FacturaId)
            .ExecuteUpdateAsync(s => s
                .SetProperty(f => f.SucursalId, modificacion.SalidaNueva)
                .SetProperty(f => f.OrdenCompra, modificacion.OrdenCompra)
                .SetProperty(f => f.Movil, modificacion.Movil), ct);
        if (modificacion.SalidaNueva == modificacion.SalidaAnterior)
            return Result.Success();

        var lineas = await _context.FacturaVentaDetalle.AsNoTracking()
            .Where(d => d.FacturaVentaId == modificacion.FacturaId)
            .OrderBy(d => d.ArticuloId)
            .Select(d => new { d.ArticuloId, d.Cantidad })
            .ToListAsync(ct);
        foreach (var linea in lineas)
        {
            // P8-02: vuelve a la salida anterior (+) y sale de la nueva (−; puede quedar negativa, HU-STK-03).
            // Dentro de cada artículo, la sucursal de Id menor primero, como la transferencia: dos operaciones
            // opuestas toman las filas en el mismo orden y no se trancan (40P01).
            var movimientos = new[]
            {
                (Sucursal: modificacion.SalidaAnterior, Cantidad: linea.Cantidad),
                (Sucursal: modificacion.SalidaNueva, Cantidad: -linea.Cantidad)
            }.OrderBy(m => m.Sucursal);
            foreach (var (sucursal, cantidad) in movimientos)
            {
                // Upsert con tope de la columna NUMERIC(12,3) en los dos sentidos: si no entra, 0 filas.
                var filas = await _context.Database.ExecuteSqlInterpolatedAsync($"""
                    INSERT INTO stock (articulo_id, sucursal_id, cantidad)
                    VALUES ({linea.ArticuloId}, {sucursal}, {cantidad})
                    ON CONFLICT (articulo_id, sucursal_id)
                    DO UPDATE SET cantidad = stock.cantidad + EXCLUDED.cantidad
                    WHERE stock.cantidad + EXCLUDED.cantidad < {LimiteStock}
                      AND stock.cantidad + EXCLUDED.cantidad > {-LimiteStock}
                    """, ct);
                if (filas == 0)
                    return Result.Failure(TipoError.Invalido,
                        $"El stock del artículo {linea.ArticuloId} en la sucursal {sucursal} no entra en lo que se puede registrar.");
            }
        }
        return Result.Success();
    }
}
