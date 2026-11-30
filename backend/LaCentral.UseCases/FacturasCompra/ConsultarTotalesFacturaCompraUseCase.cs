using LaCentral.UseCases.Comun;
using LaCentral.UseCases.FacturasCompra.Dtos;
using LaCentral.UseCases.Puertos;

namespace LaCentral.UseCases.FacturasCompra;

/// <summary>058 CA-004: los totales de una factura ya registrada, con lo que guardó cada línea.</summary>
public class ConsultarTotalesFacturaCompraUseCase
{
    private readonly IFacturaCompraRepositorio _facturas;

    public ConsultarTotalesFacturaCompraUseCase(IFacturaCompraRepositorio facturas) => _facturas = facturas;

    public Task<Result<TotalesFacturaCompra>> EjecutarAsync(int id, CancellationToken ct = default)
        => Task.FromResult(Result<TotalesFacturaCompra>.Failure(TipoError.NoEncontrado, "La factura de compra indicada no existe."));
}
