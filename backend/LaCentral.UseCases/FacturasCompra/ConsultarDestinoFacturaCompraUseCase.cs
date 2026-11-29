using LaCentral.UseCases.Comun;
using LaCentral.UseCases.FacturasCompra.Dtos;
using LaCentral.UseCases.Puertos;

namespace LaCentral.UseCases.FacturasCompra;

/// <summary>HU-FCO-03 (027) · el destino de cada línea, para la pantalla que lo corrige. Esqueleto.</summary>
public class ConsultarDestinoFacturaCompraUseCase
{
    public ConsultarDestinoFacturaCompraUseCase(IFacturaCompraRepositorio facturas, IContextoUsuario contexto)
    {
    }

    public Task<Result<DestinoFacturaCompraDto>> EjecutarAsync(int facturaId, CancellationToken ct = default)
        => Task.FromResult(Result<DestinoFacturaCompraDto>.Success(new DestinoFacturaCompraDto(0, "", [], [])));
}
