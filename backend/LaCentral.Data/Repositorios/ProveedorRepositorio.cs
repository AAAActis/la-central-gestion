using Microsoft.EntityFrameworkCore;
using LaCentral.Data.Models; 
using LaCentral.UseCases.Articulos;
using LaCentral.UseCases.Puertos;

namespace LaCentral.Data.Repositorios;

public class ProveedorRepositorio : IProveedorRepositorio
{
    private readonly LaCentralDbContext _context;

    public ProveedorRepositorio(LaCentralDbContext context)
    {
        _context = context;
    }

    public async Task AgregarAsync(LaCentral.UseCases.Entidades.Proveedor proveedor, CancellationToken ct = default)
    {
        var proveedorBd = new LaCentral.Data.Models.Proveedor
        {
            Codigo = proveedor.Codigo,
            RazonSocial = proveedor.RazonSocial,
            Cuit = proveedor.Cuit, 
            UrlReferencia = proveedor.UrlReferencia,
            TipoComprobanteHabitual = proveedor.TipoComprobanteHabitual?[0],
            Activo = proveedor.Activo,
            
            ProveedorTelefono = proveedor.Telefonos
                .Select(t => new ProveedorTelefono { Numero = t })
                .ToList(),
            
            ProveedorDireccion = proveedor.Direcciones
                .Select(d => new ProveedorDireccion { Calle = d })
                .ToList()
        };

        await _context.Proveedor.AddAsync(proveedorBd, ct);
        await _context.SaveChangesAsync(ct);
    }

    public Task<bool> ExisteCuitAsync(string cuit, CancellationToken ct = default)
    {
        return _context.Proveedor.AnyAsync(p => p.Cuit == cuit, ct); 
    }

    public Task<bool> ExisteRazonSocialAsync(string razonSocial, CancellationToken ct = default)
    {
        return _context.Proveedor.AnyAsync(p => p.RazonSocial == razonSocial, ct);
    }

    // --- MÉTODO FALTANTE QUE ROMPÍA LA INTERFAZ ---
    private const double UmbralSimilitudRazonSocial = 0.2;

    // Fix D (Javi, 21/11): la razón social que contiene cada palabra escrita, sin acentos ni mayúsculas, como
    // artículos. La similitud mide contra el nombre entero: «Frenos» no llegaba a «Frenos y Embragues Córdoba SRL».
    private static IQueryable<Proveedor> ConTodasLasPalabras(IQueryable<Proveedor> query, string texto)
    {
        foreach (var palabra in NormalizacionArticulo.Palabras(texto))
            query = query.Where(p => p.RazonSocial.ToUpper()
                .Replace("Á", "A").Replace("É", "E").Replace("Í", "I")
                .Replace("Ó", "O").Replace("Ú", "U").Replace("Ü", "U").Contains(palabra));
        return query;
    }

    public async Task<(IReadOnlyList<LaCentral.UseCases.Entidades.Proveedor> Items, int Total)> BuscarAsync(
        string texto, bool incluirInactivos, int pagina, int tamanoPagina, bool porCuit, CancellationToken ct = default)
    {
        var query = _context.Proveedor.AsQueryable();

        if (!incluirInactivos)
        {
            query = query.Where(p => p.Activo);
        }

        var soloDigitos = new string(texto.Where(char.IsDigit).ToArray());

        if (porCuit && soloDigitos.Length == 11)
        {
            // El formato que guarda la base (CHECK proveedor_cuit_formato), con los 11 dígitos tipeados.
            var cuit = $"{soloDigitos[..2]}-{soloDigitos[2..10]}-{soloDigitos[10..]}";
            query = query.Where(p => p.Cuit == cuit).OrderBy(p => p.Id);
        }
        else
        {
            // HU-FCO-06 y Javi (14/12), como en clientes: el código exacto primero, después los que empiezan
            // con lo escrito y después la razón social. Con solo dígitos no cuentan los ceros a la izquierda
            // (35 encuentra 00035); con letras, tal cual, sin mayúsculas ni minúsculas.
            var soloNumero = texto.All(char.IsAsciiDigit);
            var codigo = soloNumero ? texto.TrimStart('0') : texto.ToUpper();
            var exactos = soloNumero
                ? query.Where(p => p.Codigo.TrimStart('0') == codigo)
                : query.Where(p => p.Codigo.ToUpper() == codigo);
            // Con «000» no queda nada que comparar: se empieza por lo escrito, no por todo el padrón.
            var empiezan = !soloNumero ? query.Where(p => p.Codigo.ToUpper().StartsWith(codigo))
                : codigo.Length > 0 ? query.Where(p => p.Codigo.TrimStart('0').StartsWith(codigo))
                : query.Where(p => p.Codigo.StartsWith(texto));
            var idsExactos = exactos.Select(p => p.Id);
            var idsEmpiezan = empiezan.Select(p => p.Id);
            var conPalabras = ConTodasLasPalabras(query, texto).Select(p => p.Id);
            query = query
                .Where(p => idsExactos.Contains(p.Id) || idsEmpiezan.Contains(p.Id) || conPalabras.Contains(p.Id) ||
                    EF.Functions.TrigramsSimilarity(p.RazonSocial, texto) > UmbralSimilitudRazonSocial)
                .OrderBy(p => idsExactos.Contains(p.Id) ? 0 : idsEmpiezan.Contains(p.Id) ? 1 : conPalabras.Contains(p.Id) ? 2 : 3)
                .ThenByDescending(p => EF.Functions.TrigramsSimilarity(p.RazonSocial, texto))
                .ThenBy(p => p.Id);
        }

        var total = await query.CountAsync(ct);
        // El orden tiene desempate por Id: sin él, dos páginas pueden repetir o saltear filas.
        var bd = await query.Skip((pagina - 1) * tamanoPagina).Take(tamanoPagina).ToListAsync(ct);

        return (bd.Select(p => new LaCentral.UseCases.Entidades.Proveedor
        {
            Id = p.Id,
            Codigo = p.Codigo,
            RazonSocial = p.RazonSocial,
            Cuit = p.Cuit,
            UrlReferencia = p.UrlReferencia,
            TipoComprobanteHabitual = p.TipoComprobanteHabitual?.ToString(),
            Activo = p.Activo
        }).ToList(), total);
    }
    // ----------------------------------------------

    public async Task<LaCentral.UseCases.Entidades.Proveedor?> ObtenerDetallePorIdAsync(int id, CancellationToken ct = default)
    {
        var bd = await _context.Proveedor 
            .Include(p => p.ProveedorTelefono)
            .Include(p => p.ProveedorDireccion)
            .FirstOrDefaultAsync(p => p.Id == id, ct);

        if (bd == null) return null;

        return new LaCentral.UseCases.Entidades.Proveedor
        {
            Id = bd.Id,
            Codigo = bd.Codigo,
            RazonSocial = bd.RazonSocial,
            Cuit = bd.Cuit, 
            UrlReferencia = bd.UrlReferencia,
            TipoComprobanteHabitual = bd.TipoComprobanteHabitual?.ToString(),
            Activo = bd.Activo,
            MotivoBaja = bd.MotivoBaja, // <--- FALTABA ESTA LÍNEA
            FechaBaja = bd.FechaBaja,
            Telefonos = bd.ProveedorTelefono.Select(t => t.Numero ?? string.Empty).ToList(),
            Direcciones = bd.ProveedorDireccion.Select(d => d.Calle ?? string.Empty).ToList()
        };
    }

    public async Task<IReadOnlyList<LaCentral.UseCases.Entidades.Proveedor>> BuscarActivosEnNegroPorRazonSocialAsync(
        string texto, int limite, CancellationToken ct = default)
    {
        var filas = await ConTodasLasPalabras(_context.Proveedor.AsNoTracking().Where(p => p.Activo && p.CuitSimulado), texto)
            .OrderBy(p => p.Id).Take(limite).ToListAsync(ct);
        return filas.Select(bd => new LaCentral.UseCases.Entidades.Proveedor
        {
            Id = bd.Id, Codigo = bd.Codigo, RazonSocial = bd.RazonSocial, Cuit = bd.Cuit, Activo = bd.Activo
        }).ToList();
    }

    public async Task<LaCentral.UseCases.Entidades.Proveedor?> ObtenerPorCuitAsync(string cuit, CancellationToken ct = default)
    {
        var bd = await _context.Proveedor.FirstOrDefaultAsync(p => p.Cuit == cuit, ct);
        if (bd == null) return null;

        return new LaCentral.UseCases.Entidades.Proveedor
        {
            Id = bd.Id,
            Codigo = bd.Codigo,
            RazonSocial = bd.RazonSocial,
            Cuit = bd.Cuit,
            Activo = bd.Activo
        };
    }

    public async Task<LaCentral.UseCases.Entidades.Proveedor?> ObtenerPorCodigoAsync(string codigo, CancellationToken ct = default)
    {
        var bd = await _context.Proveedor.AsNoTracking().FirstOrDefaultAsync(p => p.Codigo == codigo, ct);
        if (bd == null) return null;

        return new LaCentral.UseCases.Entidades.Proveedor
        {
            Id = bd.Id,
            Codigo = bd.Codigo,
            RazonSocial = bd.RazonSocial,
            Cuit = bd.Cuit,
            Activo = bd.Activo
        };
    }

    public async Task<bool> ActualizarAsync(LaCentral.UseCases.Entidades.Proveedor proveedor, CancellationToken ct = default)
{
    var bd = await _context.Proveedor
        .Include(p => p.ProveedorTelefono)
        .Include(p => p.ProveedorDireccion)
        .SingleOrDefaultAsync(p => p.Id == proveedor.Id, ct);

    if (bd == null) return false;

    bd.RazonSocial = proveedor.RazonSocial;
    bd.Cuit = proveedor.Cuit;
    bd.UrlReferencia = proveedor.UrlReferencia;
    bd.TipoComprobanteHabitual = proveedor.TipoComprobanteHabitual?[0];

    // FIX CRÍTICO 2: Mapeo de estado y motivo. La fecha la fija el caso de uso:
    // el repositorio ya no la estampa por su cuenta.
    bd.Activo = proveedor.Activo;
    bd.MotivoBaja = proveedor.MotivoBaja;
    bd.FechaBaja = proveedor.FechaBaja;

    // El historial D10 lo escribe IHistorialBajaRepositorio, desde el caso de uso.

    var telsABorrar = bd.ProveedorTelefono.Where(t => !proveedor.Telefonos.Contains(t.Numero ?? string.Empty)).ToList();
    foreach (var t in telsABorrar) _context.Remove(t);

    var telsNuevos = proveedor.Telefonos.Where(t => !bd.ProveedorTelefono.Any(b => b.Numero == t)).ToList();
    foreach (var t in telsNuevos) bd.ProveedorTelefono.Add(new LaCentral.Data.Models.ProveedorTelefono { Numero = t });

    var dirsABorrar = bd.ProveedorDireccion.Where(d => !proveedor.Direcciones.Contains(d.Calle ?? string.Empty)).ToList();
    foreach (var d in dirsABorrar) _context.Remove(d);

    // Misma convención que la lectura: sin calle en la base (NULL) es "" en el dominio.
    // Una dirección sin calle ("") solo se conserva si ya existía: no se crea una fila vacía.
    var dirsNuevas = proveedor.Direcciones.Where(d => d.Length > 0 && !bd.ProveedorDireccion.Any(b => (b.Calle ?? string.Empty) == d)).ToList();
    foreach (var d in dirsNuevas) bd.ProveedorDireccion.Add(new LaCentral.Data.Models.ProveedorDireccion { Calle = d });

    await _context.SaveChangesAsync(ct);
    return true;
    }  
}