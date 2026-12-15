using System.Globalization;
using LaCentral.Data.Models;
using LaCentral.UseCases.Catalogo;
using LaCentral.UseCases.Puertos;
using Microsoft.EntityFrameworkCore;
using Npgsql;

namespace LaCentral.Data.Repositorios;

/// <summary>053 · Candidatos sobre proveedor_articulo, en SQL: la similitud es pg_trgm.</summary>
public class CatalogoCandidatosRepositorio : ICatalogoCandidatosRepositorio
{
    private readonly LaCentralDbContext _context;
    public CatalogoCandidatosRepositorio(LaCentralDbContext context) => _context = context;

    /// <summary>La misma regla que NormalizacionCatalogo.Clave, en SQL. Las dos cajas: upper() no pasa a mayúscula fuera de ASCII en todo locale.</summary>
    private static string Normalizar(string columna) =>
        $"regexp_replace(translate(upper({columna}), 'ÁÉÍÓÚÜÑáéíóúüñ', 'AEIOUUNAEIOUUN'), '[^A-Z0-9]', '', 'g')";

    // D-S7-08 y D-S7-14: vinculada si (proveedor_id, código) está en articulo_codigo_alternativo, con el
    // código como lo guarda la ficha. CA3: proveedor activo. D-S7-10: sin vencidos.
    private const string Desde = """
          FROM proveedor_articulo pa
          JOIN proveedor p ON p.id = pa.proveedor_id AND p.activo
          LEFT JOIN articulo_codigo_alternativo aca
                 ON aca.proveedor_id = pa.proveedor_id AND aca.codigo = upper(btrim(pa.codigo))
          LEFT JOIN articulo a ON a.id = aca.articulo_id
         WHERE NOT pa.vencido
        """;

    private const string Columnas = """
        SELECT pa.id AS "Id", pa.proveedor_id AS "ProveedorId", p.razon_social AS "Proveedor", pa.codigo AS "Codigo",
               pa.nombre AS "Nombre", pa.numero_original AS "NumeroOriginal", pa.marca AS "Marca",
               a.id AS "ArticuloId", a.codigo_interno AS "ArticuloCodigoInterno", a.nombre AS "ArticuloNombre",
               aca.fecha_retiro IS NOT NULL AS "Retirado"
        """;

    // Solo se interpolan constantes de esta clase; los valores van siempre como parámetros.
    private static readonly string SqlTextos = $"""
            SELECT pa.nombre AS "Value" {Desde} AND aca.articulo_id = @articulo AND aca.fecha_retiro IS NULL ORDER BY pa.id
            """;

    private static readonly string SqlExactas = $"""
            {Columnas}, NULL::float8 AS "Parecido"
            {Desde}
               AND @clave IN ({Normalizar("pa.codigo")}, {Normalizar("pa.numero_original")},
                              {Normalizar("pa.codigo_barras")}, {Normalizar("pa.nombre")})
             ORDER BY p.razon_social, pa.codigo, pa.id
             LIMIT 200
            """;

    // El % usa ix_proveedor_articulo_nombre_trgm (su umbral se fija en la transacción); similarity() fila
    // por fila sobre todo el catálogo tardaba 13 s con 230 mil filas. numero_original no tiene índice.
    // Afuera no se vuelve a filtrar por umbral: PostgreSQL empujaría ese filtro y calcularía el parecido en todas.
    private static readonly string SqlAproximadas = $"""
            WITH cercanas AS (
                SELECT n.id FROM unnest(@textos) AS t JOIN proveedor_articulo n ON n.nombre % t
                 UNION
                SELECT n.id FROM proveedor_articulo n, unnest(@textos) AS t
                 WHERE n.numero_original IS NOT NULL AND similarity(n.numero_original, t) >= @umbral
            )
            SELECT * FROM (
                {Columnas},
                       (SELECT max(greatest(similarity(pa.nombre, t), coalesce(similarity(pa.numero_original, t), 0)))
                          FROM unnest(@textos) AS t)::float8 AS "Parecido"
                {Desde}
                   AND pa.id IN (SELECT id FROM cercanas)
            ) c
             ORDER BY c."Parecido" DESC, c."Id"
             LIMIT @limite
            """;

    public async Task<IReadOnlyList<string>?> TextosDeArticuloAsync(int articuloId, CancellationToken ct = default)
    {
        var nombre = await _context.Articulo.AsNoTracking().Where(a => a.Id == articuloId)
            .Select(a => a.Nombre).SingleOrDefaultAsync(ct);
        if (nombre is null) return null;
        var vinculadas = await _context.Database.SqlQueryRaw<string>(SqlTextos, new NpgsqlParameter("articulo", articuloId)).ToListAsync(ct);
        return [nombre, .. vinculadas];
    }

    public async Task<IReadOnlyList<CandidatoCatalogoDto>> BuscarExactasAsync(string clave, CancellationToken ct = default)
    {
        return await ConsultarCatalogoAsync(SqlExactas, null, ct, new NpgsqlParameter("clave", clave));
    }

    public async Task<IReadOnlyList<CandidatoCatalogoDto>> BuscarAproximadasAsync(
        IReadOnlyList<string> textos, double umbral, int limite, CancellationToken ct = default)
    {
        if (textos.Count == 0) return [];
        return await ConsultarCatalogoAsync(SqlAproximadas, umbral, ct,
            new NpgsqlParameter("textos", textos.ToArray()),
            new NpgsqlParameter("umbral", umbral),
            new NpgsqlParameter("limite", limite));
    }

    /// <summary>
    /// Las dos consultas leen el catálogo entero: se deja que PostgreSQL las reparta en paralelo (de 15 s a
    /// 8 s las exactas). Los ajustes son locales a la transacción, no quedan en la conexión del pool.
    /// </summary>
    // shortcut: las exactas normalizan 4 columnas fila por fila; bajar de ahí pide índices de expresión
    // (script SQL, decisión del equipo).
    private async Task<IReadOnlyList<CandidatoCatalogoDto>> ConsultarCatalogoAsync(
        string sql, double? umbral, CancellationToken ct, params NpgsqlParameter[] parametros)
    {
        await using var transaccion = await _context.Database.BeginTransactionAsync(ct);
        await _context.Database.ExecuteSqlRawAsync(
            "SELECT set_config('parallel_setup_cost', '0', true), set_config('parallel_tuple_cost', '0', true)", ct);
        if (umbral is double u)
            await _context.Database.ExecuteSqlRawAsync("SELECT set_config('pg_trgm.similarity_threshold', {0}, true)",
                [u.ToString(CultureInfo.InvariantCulture)], ct);
        var filas = await _context.Database.SqlQueryRaw<Fila>(sql, parametros).ToListAsync(ct);
        return filas.Select(f => f.ADto()).ToList();
    }

    private sealed class Fila
    {
        public int Id { get; set; }
        public int ProveedorId { get; set; }
        public string Proveedor { get; set; } = null!;
        public string Codigo { get; set; } = null!;
        public string Nombre { get; set; } = null!;
        public string? NumeroOriginal { get; set; }
        public string? Marca { get; set; }
        public int? ArticuloId { get; set; }
        public string? ArticuloCodigoInterno { get; set; }
        public string? ArticuloNombre { get; set; }
        public double? Parecido { get; set; }
        public bool Retirado { get; set; }

        public CandidatoCatalogoDto ADto() => new(Id, ProveedorId, Proveedor, Codigo, Nombre, NumeroOriginal, Marca, Parecido,
            ArticuloId is int id ? new ArticuloVinculadoDto(id, ArticuloCodigoInterno!, ArticuloNombre!, Retirado) : null);
    }
}
