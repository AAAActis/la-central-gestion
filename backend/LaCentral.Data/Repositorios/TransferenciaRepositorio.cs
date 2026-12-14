using LaCentral.Data.Models;
using LaCentral.UseCases.Comun;
using LaCentral.UseCases.Puertos;
using Microsoft.EntityFrameworkCore;

namespace LaCentral.Data.Repositorios;

public class TransferenciaRepositorio : ITransferenciaRepositorio
{
    // stock.cantidad es NUMERIC(12,3): la parte entera tiene a lo sumo 9 dígitos.
    private const decimal LimiteStock = 1_000_000_000m;

    private readonly LaCentralDbContext _context;

    public TransferenciaRepositorio(LaCentralDbContext context) => _context = context;

    public async Task<IReadOnlyDictionary<short, string>> ObtenerSucursalesAsync(CancellationToken ct = default)
        => await _context.Sucursal.AsNoTracking().ToDictionaryAsync(s => s.Id, s => s.Nombre, ct);

    public async Task<IReadOnlyDictionary<int, (string Codigo, bool Activo)>> ObtenerArticulosAsync(IReadOnlyCollection<int> ids, CancellationToken ct = default)
        => (await _context.Articulo.AsNoTracking().Where(a => ids.Contains(a.Id))
                .Select(a => new { a.Id, a.CodigoInterno, a.Activo }).ToListAsync(ct))
            .ToDictionary(a => a.Id, a => (a.CodigoInterno, a.Activo));

    public async Task<IReadOnlyDictionary<int, decimal>> ObtenerExistenciasAsync(short sucursalId, IReadOnlyCollection<int> articuloIds, CancellationToken ct = default)
        => await _context.Stock.AsNoTracking()
            .Where(s => s.SucursalId == sucursalId && articuloIds.Contains(s.ArticuloId))
            .ToDictionaryAsync(s => s.ArticuloId, s => s.Cantidad, ct);

    /// <summary>
    /// SaveChanges y dos sentencias de stock por línea: atómicas solo porque el caso de uso las ejecuta dentro de
    /// IUnidadDeTrabajo. Las filas de stock se toman en orden (artículo, sucursal): dos transferencias opuestas del
    /// mismo artículo bloquean en el mismo orden y no se traban (40P01).
    /// </summary>
    public async Task<Result<int>> RegistrarConEfectosAsync(LaCentral.UseCases.Entidades.Transferencia transferencia, CancellationToken ct = default)
    {
        var fila = new Transferencia
        {
            SucursalOrigenId = transferencia.SucursalOrigenId,
            SucursalDestinoId = transferencia.SucursalDestinoId,
            UsuarioId = transferencia.UsuarioId,
            Fecha = transferencia.Fecha,
            Observaciones = transferencia.Observaciones,
            TransferenciaDetalle = transferencia.Lineas
                .Select(l => new TransferenciaDetalle { ArticuloId = l.ArticuloId, Cantidad = l.Cantidad }).ToList()
        };
        _context.Transferencia.Add(fila);
        await _context.SaveChangesAsync(ct);

        var origenPrimero = transferencia.SucursalOrigenId < transferencia.SucursalDestinoId;
        foreach (var linea in transferencia.Lineas.OrderBy(l => l.ArticuloId))
        {
            Func<Task<Result>> restar = () => RestarAsync(linea, transferencia.SucursalOrigenId, ct);
            Func<Task<Result>> sumar = () => SumarAsync(linea, transferencia.SucursalDestinoId, ct);
            var (primero, segundo) = origenPrimero ? (restar, sumar) : (sumar, restar);
            var resultado = await primero();
            if (resultado.IsSuccess)
                resultado = await segundo();
            if (!resultado.IsSuccess)
                return Result<int>.Failure(resultado.Tipo, resultado.Error);
        }

        return Result<int>.Success(fila.Id);
    }

    /// <summary>CA-004 al escribir: el motor resta solo si alcanza; si no, 0 filas e Invalido.</summary>
    private async Task<Result> RestarAsync(LaCentral.UseCases.Entidades.TransferenciaDetalle linea, short sucursalId, CancellationToken ct)
    {
        var filas = await _context.Database.ExecuteSqlInterpolatedAsync($"""
            UPDATE stock SET cantidad = cantidad - {linea.Cantidad}
            WHERE articulo_id = {linea.ArticuloId} AND sucursal_id = {sucursalId} AND cantidad >= {linea.Cantidad}
            """, ct);
        return filas == 1
            ? Result.Success()
            : Result.Failure(TipoError.Invalido,
                $"El origen ya no tiene la cantidad del artículo {linea.ArticuloId}: otra operación lo cambió. Revisá la existencia y volvé a intentar.");
    }

    /// <summary>Suma en el destino; si no había fila, se crea. Si no entra en NUMERIC(12,3), 0 filas e Invalido.</summary>
    private async Task<Result> SumarAsync(LaCentral.UseCases.Entidades.TransferenciaDetalle linea, short sucursalId, CancellationToken ct)
    {
        var filas = await _context.Database.ExecuteSqlInterpolatedAsync($"""
            INSERT INTO stock (articulo_id, sucursal_id, cantidad)
            VALUES ({linea.ArticuloId}, {sucursalId}, {linea.Cantidad})
            ON CONFLICT (articulo_id, sucursal_id)
            DO UPDATE SET cantidad = stock.cantidad + EXCLUDED.cantidad
            WHERE stock.cantidad + EXCLUDED.cantidad < {LimiteStock}
            """, ct);
        return filas == 1
            ? Result.Success()
            : Result.Failure(TipoError.Invalido,
                $"El stock del artículo {linea.ArticuloId} en la sucursal {sucursalId} superaría el máximo que se puede registrar.");
    }
}
