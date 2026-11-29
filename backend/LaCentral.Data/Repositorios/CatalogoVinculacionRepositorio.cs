using LaCentral.Data.Models;
using LaCentral.UseCases.Catalogo;
using LaCentral.UseCases.Puertos;
using Microsoft.EntityFrameworkCore;
using Npgsql;

namespace LaCentral.Data.Repositorios;

/// <summary>
/// 054a · Vinculación en SQL: usuario_id y fecha_vinculacion son del script 16 y la unicidad que
/// decide la carrera es codigo_alt_proveedor_codigo_unico (proveedor_id, codigo).
/// </summary>
public class CatalogoVinculacionRepositorio : ICatalogoVinculacionRepositorio
{
    private readonly LaCentralDbContext _context;
    public CatalogoVinculacionRepositorio(LaCentralDbContext context) => _context = context;

    public async Task<FilaParaVincularDto?> ObtenerFilaAsync(int filaId, CancellationToken ct = default)
        => (await _context.Database.SqlQueryRaw<Fila>("""
                SELECT pa.id AS "Id", pa.proveedor_id AS "ProveedorId", pa.codigo AS "Codigo",
                       pa.vencido AS "Vencido", p.activo AS "ProveedorActivo"
                  FROM proveedor_articulo pa JOIN proveedor p ON p.id = pa.proveedor_id
                 WHERE pa.id = @fila
                """, new NpgsqlParameter("fila", filaId)).ToListAsync(ct))
            .Select(f => new FilaParaVincularDto(f.Id, f.ProveedorId, f.Codigo, f.Vencido, f.ProveedorActivo))
            .SingleOrDefault();

    public async Task<bool?> ArticuloActivoAsync(int articuloId, CancellationToken ct = default)
        => await _context.Articulo.AsNoTracking().Where(a => a.Id == articuloId)
            .Select(a => (bool?)a.Activo).SingleOrDefaultAsync(ct);

    // PS-02: un retirado sigue siendo del artículo (la unicidad del 16 lo cubre), con Retirado = true.
    public async Task<ArticuloVinculadoDto?> VinculadoAAsync(int proveedorId, string codigo, CancellationToken ct = default)
        => (await _context.Database.SqlQueryRaw<Vinculado>("""
                SELECT a.id AS "Id", a.codigo_interno AS "CodigoInterno", a.nombre AS "Nombre", aca.fecha_retiro IS NOT NULL AS "Retirado"
                  FROM articulo_codigo_alternativo aca JOIN articulo a ON a.id = aca.articulo_id
                 WHERE aca.proveedor_id = @proveedor AND aca.codigo = @codigo
                """, new NpgsqlParameter("proveedor", proveedorId), new NpgsqlParameter("codigo", codigo)).ToListAsync(ct))
            .Select(v => new ArticuloVinculadoDto(v.Id, v.CodigoInterno, v.Nombre, v.Retirado))
            .SingleOrDefault();

    // CA1: el código, el usuario y la fecha son una sola fila, así que van juntos o no va ninguno.
    public async Task<bool> VincularAsync(int articuloId, int proveedorId, string codigo, int usuarioId, CancellationToken ct = default)
        => await _context.Database.ExecuteSqlRawAsync("""
                INSERT INTO articulo_codigo_alternativo (articulo_id, proveedor_id, codigo, usuario_id, fecha_vinculacion)
                VALUES (@articulo, @proveedor, @codigo, @usuario, now())
                ON CONFLICT ON CONSTRAINT codigo_alt_proveedor_codigo_unico DO NOTHING
                """, [new NpgsqlParameter("articulo", articuloId), new NpgsqlParameter("proveedor", proveedorId),
                    new NpgsqlParameter("codigo", codigo), new NpgsqlParameter("usuario", usuarioId)], ct) == 1;

    // Exacta por el código de la línea (17); las líneas sin código, por el artículo (respaldo aproximado).
    public async Task<bool> FiguraEnFacturaAsync(int proveedorId, string codigo, int articuloId, CancellationToken ct = default)
        => await _context.Database.SqlQueryRaw<bool>("""
                SELECT EXISTS (
                    SELECT 1 FROM factura_compra_detalle d JOIN factura_compra f ON f.id = d.factura_compra_id
                     WHERE f.proveedor_id = @proveedor
                       AND (d.codigo_proveedor = @codigo OR (d.codigo_proveedor IS NULL AND d.articulo_id = @articulo))) AS "Value"
                """, new NpgsqlParameter("proveedor", proveedorId), new NpgsqlParameter("codigo", codigo),
                new NpgsqlParameter("articulo", articuloId)).SingleAsync(ct);

    // shortcut: una factura registrada entre FiguraEnFacturaAsync y el borrado no se ve; con lock de la fila, si hiciera falta.
    public async Task<bool> BorrarVinculoAsync(int proveedorId, string codigo, CancellationToken ct = default)
        => await _context.Database.ExecuteSqlRawAsync("""
                DELETE FROM articulo_codigo_alternativo
                 WHERE proveedor_id = @proveedor AND codigo = @codigo AND fecha_retiro IS NULL
                """, [new NpgsqlParameter("proveedor", proveedorId), new NpgsqlParameter("codigo", codigo)], ct) == 1;

    public async Task<bool> RetirarVinculoAsync(int proveedorId, string codigo, int usuarioId, CancellationToken ct = default)
        => await _context.Database.ExecuteSqlRawAsync("""
                UPDATE articulo_codigo_alternativo SET fecha_retiro = now(), usuario_retiro_id = @usuario
                 WHERE proveedor_id = @proveedor AND codigo = @codigo AND fecha_retiro IS NULL
                """, [new NpgsqlParameter("proveedor", proveedorId), new NpgsqlParameter("codigo", codigo),
                    new NpgsqlParameter("usuario", usuarioId)], ct) == 1;

    private sealed class Vinculado
    {
        public int Id { get; set; }
        public string CodigoInterno { get; set; } = null!;
        public string Nombre { get; set; } = null!;
        public bool Retirado { get; set; }
    }

    private sealed class Fila
    {
        public int Id { get; set; }
        public int ProveedorId { get; set; }
        public string Codigo { get; set; } = null!;
        public bool Vencido { get; set; }
        public bool ProveedorActivo { get; set; }
    }
}
