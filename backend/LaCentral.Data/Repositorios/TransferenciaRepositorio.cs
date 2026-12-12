using LaCentral.Data.Models;
using LaCentral.UseCases.Comun;
using LaCentral.UseCases.Puertos;
using Microsoft.EntityFrameworkCore;

namespace LaCentral.Data.Repositorios;

public class TransferenciaRepositorio : ITransferenciaRepositorio
{
    private readonly LaCentralDbContext _context;

    public TransferenciaRepositorio(LaCentralDbContext context) => _context = context;

    public Task<IReadOnlyDictionary<short, string>> ObtenerSucursalesAsync(CancellationToken ct = default)
        => throw new NotImplementedException();

    public Task<IReadOnlyDictionary<int, (string Codigo, bool Activo)>> ObtenerArticulosAsync(IReadOnlyCollection<int> ids, CancellationToken ct = default)
        => throw new NotImplementedException();

    public Task<IReadOnlyDictionary<int, decimal>> ObtenerExistenciasAsync(short sucursalId, IReadOnlyCollection<int> articuloIds, CancellationToken ct = default)
        => throw new NotImplementedException();

    public Task<Result<int>> RegistrarConEfectosAsync(LaCentral.UseCases.Entidades.Transferencia transferencia, CancellationToken ct = default)
        => throw new NotImplementedException();
}
