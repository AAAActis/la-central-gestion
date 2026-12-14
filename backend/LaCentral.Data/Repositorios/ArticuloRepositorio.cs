using LaCentral.UseCases.Iva;
using LaCentral.Data.Models;
using LaCentral.UseCases.Articulos;
using LaCentral.UseCases.Articulos.Dtos;
using LaCentral.UseCases.Puertos;
using Microsoft.EntityFrameworkCore;

namespace LaCentral.Data.Repositorios;

public class ArticuloRepositorio : IConsultaArticulosRepositorio, IArticuloRepositorio, IPreciosArticuloRepositorio, IHistorialComprasRepositorio
{
    private readonly LaCentralDbContext _context;

    public ArticuloRepositorio(LaCentralDbContext context) => _context = context;

    public async Task<IReadOnlyDictionary<int, PreciosDeArticulo>> ObtenerAsync(IReadOnlyCollection<int> articuloIds, CancellationToken ct = default)
    {
        var articulos = await _context.Articulo.AsNoTracking()
            .Where(a => articuloIds.Contains(a.Id))
            .Select(a => new { a.Id, a.PrecioCosto, Filas = a.ArticuloPrecioModalidad.ToList() })
            .ToListAsync(ct);

        return articulos.ToDictionary(a => a.Id, a => new PreciosDeArticulo(a.PrecioCosto, a.Filas
            .Select(p => new LaCentral.UseCases.Entidades.PrecioModalidad
            {
                Modalidad = ModalidadPersistida.Leer(p.Modalidad),
                Base = ModalidadPersistida.LeerBase(p.Base),
                Porcentaje = p.Porcentaje,
                Precio = p.Precio,
                CalculoManual = p.CalculoManual,
                FechaCalculo = p.FechaCalculo,
                UsuarioId = p.UsuarioId
            }).ToList()));
    }

    /// <summary>
    /// Por artículo y modalidad (la clave primaria). Solo precio y fecha: la configuración
    /// (base, porcentaje, calculo_manual) y el usuario no los cambia un recálculo. Nunca
    /// escribe una fila manual: el filtro va en el UPDATE, así que vale lo que la fila es al
    /// escribir, no lo que era al leer (otra sesión pudo fijarla entre medio).
    /// </summary>
    public async Task ActualizarPreciosAsync(int articuloId, IReadOnlyList<LaCentral.UseCases.Entidades.PrecioModalidad> precios, CancellationToken ct = default)
    {
        foreach (var precio in precios)
        {
            var modalidad = ModalidadPersistida.Escribir(precio.Modalidad);
            await _context.ArticuloPrecioModalidad
                .Where(p => p.ArticuloId == articuloId && p.Modalidad == modalidad && !p.CalculoManual)
                .ExecuteUpdateAsync(s => s
                    .SetProperty(p => p.Precio, precio.Precio)
                    .SetProperty(p => p.FechaCalculo, precio.FechaCalculo), ct);
        }
    }

    /// <summary>
    /// Un solo SaveChanges para artículo, códigos, stock y precios. codigo_interno es NOT NULL
    /// y único: entra un provisional irrepetible hasta que el caso de uso asigna el definitivo,
    /// derivado del Id, en la misma transacción.
    /// </summary>
    public async Task<int> AgregarAsync(LaCentral.UseCases.Entidades.Articulo articulo, CancellationToken ct = default)
    {
        var fila = new Articulo
        {
            CodigoInterno = "TMP-" + Guid.NewGuid().ToString("N"),
            Nombre = articulo.Nombre,
            PrecioCosto = articulo.CostoVigente,
            CodigoOriginal = articulo.CodigoOriginal,
            Marca = articulo.Marca,
            Activo = articulo.Activo,
            MotivoBaja = articulo.MotivoBaja,
            FechaBaja = articulo.FechaBaja,
            ArticuloCodigoAlternativo = articulo.CodigosAlternativos
                .Select(c => new ArticuloCodigoAlternativo { Codigo = c.Codigo, ProveedorId = c.ProveedorId }).ToList(),
            Stock = articulo.Existencias
                .Select(e => new Stock { SucursalId = checked((short)e.SucursalId), Cantidad = e.Cantidad }).ToList(),
            ArticuloPrecioModalidad = articulo.Precios.Select(p => new ArticuloPrecioModalidad
            {
                Modalidad = ModalidadPersistida.Escribir(p.Modalidad),
                Base = ModalidadPersistida.EscribirBase(p.Base),
                Porcentaje = p.Porcentaje,
                Precio = p.Precio,
                CalculoManual = p.CalculoManual,
                FechaCalculo = p.FechaCalculo,
                UsuarioId = p.UsuarioId
            }).ToList()
        };
        _context.Articulo.Add(fila);
        await _context.SaveChangesAsync(ct);
        return fila.Id;
    }

    public async Task<bool> AsignarCodigoInternoAsync(int id, string codigoInterno, CancellationToken ct = default)
        => await _context.Articulo.Where(a => a.Id == id)
            .ExecuteUpdateAsync(s => s.SetProperty(a => a.CodigoInterno, codigoInterno), ct) == 1;

    public async Task<IReadOnlyList<short>> ObtenerSucursalesAsync(CancellationToken ct = default)
        => await _context.Sucursal.AsNoTracking().OrderBy(s => s.Id).Select(s => s.Id).ToListAsync(ct);

    // HU-ART-03. Todo por Id, y la condición de estado en el WHERE: vale lo que la fila es al
    // escribir, no lo que era al leer (otra sesión pudo darla de baja entre medio).
    // Sin código interno nuevo, la columna no entra en el SET: escribir el valor leído pisaría
    // el que otra sesión pudo cambiar entre la lectura y la escritura.
    public async Task<bool> ActualizarDatosAsync(int id, string nombre, string? codigoInterno,
        CancellationToken ct = default)
    {
        var articulo = _context.Articulo.Where(a => a.Id == id && a.Activo);
        var filas = codigoInterno is null
            ? await articulo.ExecuteUpdateAsync(s => s
                .SetProperty(a => a.Nombre, nombre), ct)
            : await articulo.ExecuteUpdateAsync(s => s
                .SetProperty(a => a.Nombre, nombre)
                .SetProperty(a => a.CodigoInterno, codigoInterno), ct);
        return filas == 1;
    }

    // C4 (D-S8-01). Como el código interno: la columna sin cambio no entra en el SET, así no se
    // pisa lo que otra sesión escribió entre la lectura y la escritura. Sin condición de "activo":
    // corre después de ActualizarDatosAsync en la misma transacción, que ya la verificó y dejó la
    // fila bloqueada (una baja concurrente espera al commit).
    public async Task ActualizarOriginalYMarcaAsync(int id, LaCentral.UseCases.Entidades.CambioTexto? codigoOriginal,
        LaCentral.UseCases.Entidades.CambioTexto? marca, CancellationToken ct = default)
    {
        var original = codigoOriginal?.Valor;
        var nuevaMarca = marca?.Valor;
        await _context.Articulo.Where(a => a.Id == id).ExecuteUpdateAsync(s =>
        {
            if (codigoOriginal is not null) s.SetProperty(a => a.CodigoOriginal, original);
            if (marca is not null) s.SetProperty(a => a.Marca, nuevaMarca);
        }, ct);
    }

    // Un solo INSERT ... SELECT: la condición "activo" y el alta de la fila de stock (en cero,
    // si no existía) van en la misma sentencia. Con fila, solo cambia la ubicación.
    public async Task<bool> AsignarUbicacionAsync(int id, short sucursalId, string? ubicacionDeposito, CancellationToken ct = default)
        => await _context.Database.ExecuteSqlInterpolatedAsync($"""
            INSERT INTO stock (articulo_id, sucursal_id, cantidad, ubicacion_deposito)
            SELECT a.id, {sucursalId}, 0, {ubicacionDeposito} FROM articulo a WHERE a.id = {id} AND a.activo
            ON CONFLICT (articulo_id, sucursal_id) DO UPDATE SET ubicacion_deposito = EXCLUDED.ubicacion_deposito
            """, ct) == 1;

    // Solo inserta: los códigos que el artículo ya tiene no se tocan. Una carrera con otro
    // artículo la cierra codigo_alt_proveedor_codigo_unico (el 16; 23505 → 409).
    public async Task AgregarCodigosAsync(int id, IReadOnlyList<LaCentral.UseCases.Entidades.CodigoAlternativo> codigos,
        CancellationToken ct = default)
    {
        _context.ArticuloCodigoAlternativo.AddRange(codigos.Select(c =>
            new ArticuloCodigoAlternativo { ArticuloId = id, ProveedorId = c.ProveedorId, Codigo = c.Codigo }));
        await _context.SaveChangesAsync(ct);
    }

    public async Task<bool> RetirarCodigoAsync(int id, int proveedorId, string codigo, CancellationToken ct = default)
        // D-S7-19: solo ese código; la clave llega normalizada y la fila se compara igual que en la ficha.
        => await _context.ArticuloCodigoAlternativo
            .Where(c => c.ArticuloId == id && c.ProveedorId == proveedorId && c.Codigo.Trim(new[] { ' ' }).ToUpper() == codigo)
            .ExecuteDeleteAsync(ct) > 0;

    public async Task<bool> CambiarAlicuotaIvaAsync(int id, decimal alicuota, CancellationToken ct = default)
        => await _context.Articulo.Where(a => a.Id == id)
            .ExecuteUpdateAsync(u => u.SetProperty(a => a.AlicuotaIva, alicuota), ct) > 0;

    public async Task<bool> DarDeBajaAsync(int id, string motivo, DateTime fechaBaja, CancellationToken ct = default)
    {
        // 014 · CA-002: la existencia se mira en el mismo UPDATE, no en una lectura previa. Antes se
        // bloquea la fila: si una compra en curso la tiene, se espera a que confirme, y el UPDATE (otra
        // sentencia, snapshot nuevo) ve su stock. Sin esto, la reevaluación del UPDATE bloqueado
        // miraba stock con el snapshot viejo y la baja se escribía con existencia.
        await _context.Database.ExecuteSqlInterpolatedAsync($"SELECT 1 FROM articulo WHERE id = {id} FOR UPDATE", ct);
        return await _context.Articulo.Where(a => a.Id == id && a.Activo && !a.Stock.Any(s => s.Cantidad > 0))
            .ExecuteUpdateAsync(s => s
                .SetProperty(a => a.Activo, false)
                .SetProperty(a => a.MotivoBaja, motivo)
                .SetProperty(a => a.FechaBaja, fechaBaja), ct) == 1;
    }

    // D10: motivo y fecha quedan en la fila como rastro de la última baja.
    public async Task<bool> ReactivarAsync(int id, CancellationToken ct = default)
        => await _context.Articulo.Where(a => a.Id == id && !a.Activo)
            .ExecuteUpdateAsync(s => s.SetProperty(a => a.Activo, true), ct) == 1;

    private const double UmbralAproximada = 0.3;

    // Query completo antes de paginar, expuesto a los tests de traducción SQL.
    internal IQueryable<CoincidenciaArticulo> CrearCoincidencias(ConsultaArticulos consulta)
    {
        var articulos = _context.Articulo.AsNoTracking();
        if (!consulta.IncluirInactivos)
            articulos = articulos.Where(a => a.Activo);

        IQueryable<CoincidenciaArticulo>? coincidencias = null;
        foreach (var alternativa in NormalizacionArticulo.Alternativas(consulta.Texto))
        {
            var interno = articulos.Where(a => a.CodigoInterno.Trim(new[] { ' ' }).ToUpper() == alternativa)
                .Select(a => new CoincidenciaArticulo { Id = a.Id, Prioridad = 0 });
            // D-S7-25: un código retirado no aparece en búsquedas.
            var proveedor = articulos.Where(a => a.ArticuloCodigoAlternativo.Any(
                    c => c.FechaRetiro == null && c.Codigo.Trim(new[] { ' ' }).ToUpper() == alternativa))
                .Select(a => new CoincidenciaArticulo { Id = a.Id, Prioridad = 1 });
            // C4 (D-S8-01): el código original del fabricante, con la prioridad de un código de proveedor.
            var original = articulos.Where(a => a.CodigoOriginal != null &&
                    a.CodigoOriginal.Trim(new[] { ' ' }).ToUpper() == alternativa)
                .Select(a => new CoincidenciaArticulo { Id = a.Id, Prioridad = 1 });

            var nombres = articulos;
            foreach (var palabra in NormalizacionArticulo.Palabras(alternativa))
            {
                var termino = palabra;
                // C4: las palabras se buscan en el nombre y en la marca.
                nombres = nombres.Where(a => (a.Nombre + " " + (a.Marca ?? "")).ToUpper()
                    .Replace("Á", "A").Replace("É", "E").Replace("Í", "I")
                    .Replace("Ó", "O").Replace("Ú", "U").Replace("Ü", "U").Contains(termino));
            }

            var grupo = interno.Concat(proveedor).Concat(original).Concat(nombres.Select(
                a => new CoincidenciaArticulo { Id = a.Id, Prioridad = 2 }));
            coincidencias = coincidencias is null ? grupo : coincidencias.Concat(grupo);
        }

        // HU-FCO-06 CA-008: además, lo parecido por nombre o código interno (pg_trgm), después
        // de lo exacto. Umbral 0,3: el de pg_trgm por defecto.
        if (consulta.Aproximada)
        {
            var texto = consulta.Texto.Trim();
            coincidencias = coincidencias!.Concat(articulos
                .Where(a => EF.Functions.TrigramsSimilarity(a.Nombre, texto) > UmbralAproximada ||
                    EF.Functions.TrigramsSimilarity(a.CodigoInterno, texto) > UmbralAproximada)
                .Select(a => new CoincidenciaArticulo { Id = a.Id, Prioridad = 3 }));
        }

        return coincidencias!.GroupBy(c => c.Id)
            .Select(g => new CoincidenciaArticulo { Id = g.Key, Prioridad = g.Min(c => c.Prioridad) });
    }

    internal IQueryable<FilaPaginaArticulo> CrearPagina(ConsultaArticulos consulta)
    {
        var coincidencias = CrearCoincidencias(consulta);
        return (from c in coincidencias
                join a in _context.Articulo.AsNoTracking() on c.Id equals a.Id
                orderby c.Prioridad, a.Nombre, a.Id
                select new FilaPaginaArticulo(a.Id, a.CodigoInterno, a.Nombre, a.Activo, a.CodigoOriginal, a.Marca))
            .Skip((consulta.Pagina - 1) * consulta.TamanoPagina).Take(consulta.TamanoPagina);
    }

    public async Task<PaginaArticulosDto> BuscarAsync(ConsultaArticulos consulta, CancellationToken ct = default)
    {
        var total = await CrearCoincidencias(consulta).CountAsync(ct);
        var resultados = await CrearPagina(consulta).ToListAsync(ct);
        var conflictos = new List<ConflictoCodigoArticuloDto>();
        foreach (var alternativa in NormalizacionArticulo.Alternativas(consulta.Texto))
        {
            // Incluye conflictos fuera de esta página y artículos inactivos.
            var exactos = await ObtenerConflictosCodigoAsync(alternativa, ct);
            if (exactos.Count > 1)
                conflictos.Add(new(alternativa, exactos.Select(a => a.Id).ToArray()));
        }
        // Los códigos de proveedor de la página, en una sola consulta aparte: la paginación
        // se hace sobre artículos y no se multiplica por sus códigos.
        var ids = resultados.Select(a => a.Id).ToArray();
        var codigos = (await _context.ArticuloCodigoAlternativo.AsNoTracking()
                .Where(c => ids.Contains(c.ArticuloId) && c.FechaRetiro == null)
                .OrderBy(c => c.ProveedorId).ThenBy(c => c.Id)
                .Select(c => new { c.ArticuloId, Codigo = new CodigoProveedorResumenDto(c.ProveedorId, c.Proveedor.RazonSocial, c.Codigo) })
                .ToListAsync(ct))
            .ToLookup(c => c.ArticuloId, c => c.Codigo);
        var articulos = resultados
            .Select(a => new ArticuloResultadoBusquedaDto(a.Id, a.CodigoInterno, a.Nombre, a.Activo,
                codigos[a.Id].ToArray(), a.CodigoOriginal, a.Marca)).ToArray();
        return new(articulos, total, consulta.Pagina, consulta.TamanoPagina, conflictos);
    }

    public async Task<IReadOnlyList<ArticuloResumenConsultaDto>> ObtenerConflictosCodigoAsync(
        string codigo, CancellationToken ct = default)
    {
        var clave = NormalizacionArticulo.Codigo(codigo);
        if (clave.Length == 0) throw new ArgumentException("El código no puede estar vacío.", nameof(codigo));
        return await _context.Articulo.AsNoTracking()
            .Where(a => a.CodigoInterno.Trim(new[] { ' ' }).ToUpper() == clave ||
                a.ArticuloCodigoAlternativo.Any(c => c.Codigo.Trim(new[] { ' ' }).ToUpper() == clave))
            .OrderBy(a => a.Id)
            .Select(a => new ArticuloResumenConsultaDto(a.Id, a.CodigoInterno, a.Nombre, a.Activo))
            .ToListAsync(ct);
    }

    public async Task<ArticuloResumenConsultaDto?> ObtenerDuenioCodigoProveedorAsync(int proveedorId, string codigo, CancellationToken ct = default)
    {
        var clave = NormalizacionArticulo.Codigo(codigo);
        return await _context.ArticuloCodigoAlternativo.AsNoTracking()
            .Where(c => c.ProveedorId == proveedorId && c.Codigo.Trim(new[] { ' ' }).ToUpper() == clave)
            .Select(c => new ArticuloResumenConsultaDto(c.Articulo.Id, c.Articulo.CodigoInterno, c.Articulo.Nombre, c.Articulo.Activo))
            .FirstOrDefaultAsync(ct);
    }

    public async Task<IReadOnlyList<RegistroHistorialCompraDto>?> HistorialComprasAsync(int articuloId, CancellationToken ct = default)
    {
        if (!await _context.Articulo.AnyAsync(a => a.Id == articuloId, ct)) return null;
        // Desempate por Id: dos líneas de la misma factura tienen la misma fecha.
        return await _context.ArticuloHistorialCompra.AsNoTracking()
            .Where(h => h.ArticuloId == articuloId)
            .OrderByDescending(h => h.Fecha).ThenByDescending(h => h.Id)
            .Select(h => new RegistroHistorialCompraDto(
                // CA9 (D-S7-25): el proveedor como estaba al registrar la compra.
                h.Fecha, h.ProveedorId, h.FacturaCompra.ProveedorRazonSocial ?? h.Proveedor.RazonSocial, h.PrecioCosto,
                h.FacturaCompraId, h.FacturaCompra.Numero, h.Anulado))
            .ToListAsync(ct);
    }

    public async Task<ArticuloDetalleConsultaDto?> ObtenerDetallePorIdAsync(int id, CancellationToken ct = default)
    {
        var articulo = await _context.Articulo.AsNoTracking()
            .Include(a => a.ArticuloCodigoAlternativo).ThenInclude(c => c.Proveedor)
            .Include(a => a.Stock)
            .Include(a => a.ArticuloPrecioModalidad)
            .SingleOrDefaultAsync(a => a.Id == id, ct);
        if (articulo is null) return null;
        var sucursales = await _context.Sucursal.AsNoTracking().OrderBy(s => s.Id).ToListAsync(ct);

        return new(articulo.Id, articulo.CodigoInterno, articulo.Nombre, articulo.Activo,
            articulo.PrecioCosto, articulo.UltimoProveedorId,
            articulo.ArticuloCodigoAlternativo.OrderBy(c => c.ProveedorId).ThenBy(c => c.Id)
                .Select(c => new CodigoProveedorConsultaDto(c.ProveedorId, c.Proveedor.RazonSocial,
                    c.Codigo, NormalizacionArticulo.Codigo(c.Codigo))).ToArray(),
            // HU-STK-01 CA-002: toda sucursal aparece; sin fila en stock (sin movimientos) es cero, no vacío.
            sucursales.Select(s => new StockSucursalConsultaDto(s.Id, s.Nombre,
                articulo.Stock.SingleOrDefault(e => e.SucursalId == s.Id)?.Cantidad ?? 0m,
                articulo.Stock.SingleOrDefault(e => e.SucursalId == s.Id)?.UbicacionDeposito, s.EsReclamos)).ToArray(),
            // D1: precios estampados en articulo_precio_modalidad, sin recalcular.
            // Sin filas, lista vacía: la razón de cada ausencia la arma ObtenerArticuloDetalleUseCase.
            PreciosPorModalidad: articulo.ArticuloPrecioModalidad
                    .Select(p => new PrecioModalidadConsultaDto(ModalidadPersistida.Leer(p.Modalidad),
                        ModalidadPersistida.LeerBase(p.Base), p.Porcentaje, p.Precio,
                        p.CalculoManual, p.FechaCalculo, p.UsuarioId))
                    .OrderBy(p => p.Modalidad).ToArray(),
            MotivoBaja: articulo.MotivoBaja,
            AlicuotaIva: articulo.AlicuotaIva ?? AlicuotasIva.General,
            CodigoOriginal: articulo.CodigoOriginal,
            Marca: articulo.Marca);
    }

    // Una fila de la página de búsqueda; los códigos de proveedor se suman aparte.
    internal sealed record FilaPaginaArticulo(int Id, string CodigoInterno, string Nombre, bool Activo,
        string? CodigoOriginal, string? Marca);

    internal sealed class CoincidenciaArticulo
    {
        public int Id { get; set; }
        public int Prioridad { get; set; }
    }
}
