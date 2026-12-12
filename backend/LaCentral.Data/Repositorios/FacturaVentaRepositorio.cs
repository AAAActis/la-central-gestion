using LaCentral.Data.Models;
using LaCentral.UseCases.Comun;
using LaCentral.UseCases.FacturasVenta.Dtos;
using LaCentral.UseCases.Puertos;
using Microsoft.EntityFrameworkCore;

namespace LaCentral.Data.Repositorios;

public class FacturaVentaRepositorio : IFacturaVentaRepositorio
{
    private readonly LaCentralDbContext _context;

    public FacturaVentaRepositorio(LaCentralDbContext context) => _context = context;

    public Task<FacturaVentaExistente?> ObtenerNumeroActivoAsync(string numero, CancellationToken ct = default)
        => throw new NotImplementedException();

    public Task<IReadOnlyDictionary<int, bool>> ObtenerEstadoArticulosAsync(IReadOnlyCollection<int> ids, CancellationToken ct = default)
        => throw new NotImplementedException();

    public Task<IReadOnlyCollection<short>> ObtenerSucursalesDeSalidaAsync(CancellationToken ct = default)
        => throw new NotImplementedException();

    public Task<Result<int>> RegistrarConEfectosAsync(LaCentral.UseCases.Entidades.FacturaVenta factura, CancellationToken ct = default)
        => throw new NotImplementedException();
}
