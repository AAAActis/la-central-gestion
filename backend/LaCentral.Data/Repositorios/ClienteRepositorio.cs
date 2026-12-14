using Microsoft.EntityFrameworkCore;
using LaCentral.Data.Models; // La base de datos
using LaCentral.UseCases.Articulos;
using LaCentral.UseCases.Puertos;

namespace LaCentral.Data.Repositorios;

public class ClienteRepositorio : IClienteRepositorio
{
    private readonly LaCentralDbContext _context;

    public ClienteRepositorio(LaCentralDbContext context)
    {
        _context = context;
    }

    public async Task AgregarAsync(LaCentral.UseCases.Entidades.Cliente cliente, CancellationToken cancellationToken = default)
    {
        // Mapeo inverso: Entidad de dominio pura -> Entidad de EF Core
        var clienteBd = new LaCentral.Data.Models.Cliente
        {
            Codigo = cliente.Codigo,
            RazonSocial = cliente.RazonSocial,
            CuitCuil = cliente.Cuit,
            Activo = cliente.Activo, // La entidad nace activa
            CondicionFiscal = VacioANull(cliente.CondicionFiscal),
            CondicionPago = VacioANull(cliente.CondicionPago),

            // El filtrado de vacíos ya se realizó en el Caso de Uso.
            // Solo mapeamos directamente a los modelos de EF Core.
            ClienteTelefono = cliente.Telefonos
                .Select(tel => new ClienteTelefono { Numero = tel })
                .ToList(),
        
            ClienteDireccion = cliente.Direcciones
                .Select(dir => new ClienteDireccion { Calle = dir })
                .ToList()
        };

        await _context.Cliente.AddAsync(clienteBd, cancellationToken);
        await _context.SaveChangesAsync(cancellationToken);
    }

    public async Task<LaCentral.UseCases.Entidades.Cliente?> ObtenerPorCodigoAsync(string codigo, CancellationToken ct = default)
    {
        var c = await _context.Cliente.AsNoTracking().FirstOrDefaultAsync(x => x.Codigo == codigo, ct);
        if (c == null) return null;

        return new LaCentral.UseCases.Entidades.Cliente
        {
            Id = c.Id,
            Codigo = c.Codigo,
            RazonSocial = c.RazonSocial,
            Cuit = c.CuitCuil,
            Activo = c.Activo
        };
    }

    public Task<bool> ExisteCuitAsync(string cuit, CancellationToken ct = default)
    {
        return _context.Cliente
            .AnyAsync(c => c.CuitCuil == cuit, ct);
    }

    public async Task<bool> ExisteRazonSocialAsync(string razonSocial, CancellationToken cancellationToken = default)
    {
        return await _context.Cliente
            .AnyAsync(c => c.RazonSocial == razonSocial, cancellationToken);
    }

    // HU-CLI-02: por debajo de este umbral la similitud de trigramas empieza a
    // traer resultados que no tienen nada que ver con lo buscado.
    private const double UmbralSimilitudRazonSocial = 0.2;

    public async Task<(IReadOnlyList<LaCentral.UseCases.Entidades.Cliente> Items, int Total)> BuscarAsync(
        string texto, bool incluirInactivos, int pagina, int tamanoPagina, CancellationToken cancellationToken = default)
    {
        var query = _context.Cliente.AsQueryable();

        if (!incluirInactivos)
        {
            query = query.Where(c => c.Activo);
        }

        // Detecta CUIT/CUIL por cantidad de dígitos (11), sin importar guiones u
        // otro formato que haya tipeado el operador.
        var soloDigitos = new string(texto.Where(char.IsDigit).ToArray());

        if (soloDigitos.Length == 11)
        {
            // Coincidencia exacta contra el formato que guarda la base (CHECK cliente_cuit_formato),
            // armado con los 11 dígitos tipeados.
            var cuit = $"{soloDigitos[..2]}-{soloDigitos[2..10]}-{soloDigitos[10..]}";
            query = query.Where(c => c.CuitCuil == cuit).OrderBy(c => c.Id);
        }
        else
        {
            // HU-FCO-06 en clientes (Javi, 14/12): el código exacto primero, después los que empiezan con lo
            // escrito. Con solo dígitos no cuentan los ceros a la izquierda (1 encuentra 00001); con letras,
            // tal cual, sin mayúsculas ni minúsculas.
            var soloNumero = texto.All(char.IsAsciiDigit);
            var codigo = soloNumero ? texto.TrimStart('0') : texto.ToUpper();
            var exactos = soloNumero
                ? query.Where(c => c.Codigo.TrimStart('0') == codigo)
                : query.Where(c => c.Codigo.ToUpper() == codigo);
            // Con «000» no queda nada que comparar: se empieza por lo escrito, no por todo el padrón.
            var empiezan = !soloNumero ? query.Where(c => c.Codigo.ToUpper().StartsWith(codigo))
                : codigo.Length > 0 ? query.Where(c => c.Codigo.TrimStart('0').StartsWith(codigo))
                : query.Where(c => c.Codigo.StartsWith(texto));
            var idsExactos = exactos.Select(c => c.Id);
            var idsEmpiezan = empiezan.Select(c => c.Id);

            // Búsqueda difusa por Razón Social, usando el índice GIN
            // ix_cliente_razon_social_trgm ya existente en la base.
            // Fix D (Javi, 21/11): también la que contiene cada palabra escrita, sin acentos ni mayúsculas,
            // como artículos; primero esas. La similitud sola mide contra el nombre entero y se pierde «Frenos».
            var conPalabras = query;
            foreach (var palabra in NormalizacionArticulo.Palabras(texto))
                conPalabras = conPalabras.Where(c => c.RazonSocial.ToUpper()
                    .Replace("Á", "A").Replace("É", "E").Replace("Í", "I")
                    .Replace("Ó", "O").Replace("Ú", "U").Replace("Ü", "U").Contains(palabra));
            var ids = conPalabras.Select(c => c.Id);
            query = query
                .Where(c => idsExactos.Contains(c.Id) || idsEmpiezan.Contains(c.Id) || ids.Contains(c.Id) ||
                    EF.Functions.TrigramsSimilarity(c.RazonSocial, texto) > UmbralSimilitudRazonSocial)
                .OrderBy(c => idsExactos.Contains(c.Id) ? 0 : idsEmpiezan.Contains(c.Id) ? 1 : ids.Contains(c.Id) ? 2 : 3)
                .ThenByDescending(c => EF.Functions.TrigramsSimilarity(c.RazonSocial, texto))
                .ThenBy(c => c.Id);
        }

        var total = await query.CountAsync(cancellationToken);
        // El orden tiene desempate por Id: sin él, dos páginas pueden repetir o saltear filas.
        var clientesBd = await query.Skip((pagina - 1) * tamanoPagina).Take(tamanoPagina).ToListAsync(cancellationToken);

        // Mapeo inverso: Entidad de EF Core -> Entidad de dominio pura.
        return (clientesBd
            .Select(c => new LaCentral.UseCases.Entidades.Cliente
            {
                Id = c.Id,
                Codigo = c.Codigo,
                RazonSocial = c.RazonSocial,
                Cuit = c.CuitCuil,
                CondicionFiscal = c.CondicionFiscal ?? string.Empty,
                CondicionPago = c.CondicionPago ?? string.Empty,
                Activo = c.Activo
            })
            .ToList(), total);
    }

    public async Task<LaCentral.UseCases.Entidades.Cliente?> ObtenerDetallePorIdAsync(int id, CancellationToken cancellationToken = default)
    {
        // Usamos los nombres reales de las propiedades de navegación de LaCentral.Data.Models.Cliente
        var clienteBd = await _context.Cliente
            .Include(c => c.ClienteTelefono)
            .Include(c => c.ClienteDireccion)
            .FirstOrDefaultAsync(c => c.Id == id, cancellationToken);

        if (clienteBd == null) return null;

        // N-11: quién dio de baja sale de la ÚLTIMA baja del historial. Reactivado, el cliente
        // la conserva como rastro, igual que motivo y fecha (D10).
        var usuarioBajaId = await _context.ClienteHistorialBaja
            .Where(h => h.ClienteId == clienteBd.Id)
            .OrderByDescending(h => h.FechaBaja).ThenByDescending(h => h.Id)
            .Select(h => h.UsuarioBajaId).FirstOrDefaultAsync(cancellationToken);

        return new LaCentral.UseCases.Entidades.Cliente
        {
            Id = clienteBd.Id,
            Codigo = clienteBd.Codigo,
            RazonSocial = clienteBd.RazonSocial,
            Cuit = clienteBd.CuitCuil,
            CondicionFiscal = clienteBd.CondicionFiscal ?? string.Empty,
            CondicionPago = clienteBd.CondicionPago ?? string.Empty,
            Activo = clienteBd.Activo,
            MotivoBaja = clienteBd.MotivoBaja,
            FechaBaja = clienteBd.FechaBaja,
            UsuarioBajaId = usuarioBajaId,

            // Mapeamos leyendo desde ClienteTelefonos y ClienteDireccions
            Telefonos = clienteBd.ClienteTelefono.Select(t => t.Numero).ToList(), 
            Direcciones = clienteBd.ClienteDireccion.Select(d => d.Calle ?? string.Empty).ToList()
        };
    }

    public async Task<LaCentral.UseCases.Entidades.Cliente?> ObtenerPorCuitAsync(string cuit, CancellationToken ct = default)
    {
        var c = await _context.Cliente.FirstOrDefaultAsync(x => x.CuitCuil == cuit, ct);
        if (c == null) return null;
        
        // Mapeo mínimo para el mensaje de error del CA-003
        return new LaCentral.UseCases.Entidades.Cliente 
        { 
            Id = c.Id,
            Codigo = c.Codigo, 
            RazonSocial = c.RazonSocial, 
            Cuit = c.CuitCuil,
            Activo = c.Activo
        };
    }

    public async Task<bool> ActualizarAsync(LaCentral.UseCases.Entidades.Cliente cliente, CancellationToken ct = default)
{
    // Por Id: el código es mutable y puede ser justamente lo que se está cambiando (CRÍTICO 3).
    var clienteBd = await _context.Cliente
        .Include(c => c.ClienteTelefono)
        .Include(c => c.ClienteDireccion)
        .SingleOrDefaultAsync(c => c.Id == cliente.Id, ct);

    if (clienteBd == null) return false;

    // Actualización de primitivos
    clienteBd.RazonSocial = cliente.RazonSocial;
    clienteBd.CuitCuil = cliente.Cuit;
    clienteBd.CondicionFiscal = VacioANull(cliente.CondicionFiscal);
    clienteBd.CondicionPago = VacioANull(cliente.CondicionPago);
    clienteBd.Codigo = cliente.Codigo;
    clienteBd.Activo = cliente.Activo;
    clienteBd.MotivoBaja = cliente.MotivoBaja;
    clienteBd.FechaBaja = cliente.FechaBaja;
    // N-11: quién dio de baja lo guarda solo el historial D10, que lo escribe IHistorialBajaRepositorio, desde el caso de uso.

    // Sincronización inteligente de Teléfonos
    var telsABorrar = clienteBd.ClienteTelefono.Where(t => !cliente.Telefonos.Contains(t.Numero)).ToList();
    foreach (var t in telsABorrar) _context.Remove(t);

    var telsNuevos = cliente.Telefonos.Where(t => !clienteBd.ClienteTelefono.Any(bd => bd.Numero == t)).ToList();
    foreach (var t in telsNuevos) clienteBd.ClienteTelefono.Add(new LaCentral.Data.Models.ClienteTelefono { Numero = t });

    // Sincronización inteligente de Direcciones
    var dirsABorrar = clienteBd.ClienteDireccion.Where(d => !cliente.Direcciones.Contains(d.Calle ?? string.Empty)).ToList();
    foreach (var d in dirsABorrar) _context.Remove(d);

    // Una dirección sin calle ("") solo se conserva si ya existía: no se crea una fila vacía.
    var dirsNuevas = cliente.Direcciones.Where(d => d.Length > 0 && !clienteBd.ClienteDireccion.Any(bd => (bd.Calle ?? string.Empty) == d)).ToList();
    foreach (var d in dirsNuevas) clienteBd.ClienteDireccion.Add(new LaCentral.Data.Models.ClienteDireccion { Calle = d });

    await _context.SaveChangesAsync(ct);
    return true;
    }

    // El dominio representa "sin dato" como cadena vacía; la base, como NULL.
    // Los CHECK de condición fiscal/pago aceptan NULL pero no "".
    private static string? VacioANull(string? valor)
        => string.IsNullOrWhiteSpace(valor) ? null : valor;
}