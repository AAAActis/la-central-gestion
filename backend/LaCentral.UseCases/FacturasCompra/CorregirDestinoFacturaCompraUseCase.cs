using LaCentral.UseCases.Comun;
using LaCentral.UseCases.FacturasCompra.Dtos;
using LaCentral.UseCases.Puertos;

namespace LaCentral.UseCases.FacturasCompra;

/// <summary>HU-FCO-03 (027) v1.1 · corregir la sucursal de destino (D-S7-26). Esqueleto.</summary>
public class CorregirDestinoFacturaCompraUseCase
{
    public CorregirDestinoFacturaCompraUseCase(
        IFacturaCompraRepositorio facturas,
        IArticuloRepositorio articulos,
        IUnidadDeTrabajo unidadDeTrabajo,
        IContextoUsuario contexto,
        INotaCreditoCompraRepositorio notas)
    {
        _facturas = facturas;
    }

    private readonly IFacturaCompraRepositorio _facturas;

    // Esqueleto: escribe sin mover nada y dice que salió bien, así cada prueba arranca en rojo.
    public async Task<Result> EjecutarAsync(int facturaId, CorregirDestinoFacturaCompraRequest request, CancellationToken ct = default)
    {
        await _facturas.CorregirDestinoAsync(facturaId, [], ct);
        return Result.Success();
    }
}
