using LaCentral.UseCases.Comun;
using LaCentral.UseCases.FacturasVenta.Dtos;
using LaCentral.UseCases.Puertos;

namespace LaCentral.UseCases.FacturasVenta;

/// <summary>HU-FVE-02 (022) · Consulta de facturas de venta: el listado y una factura con sus líneas.</summary>
public class ConsultarFacturasVentaUseCase
{
    private readonly IFacturaVentaRepositorio _facturas;

    public ConsultarFacturasVentaUseCase(IFacturaVentaRepositorio facturas) => _facturas = facturas;

    public Task<Result<PaginaDto<FacturaVentaResumen>>> BuscarAsync(
        FiltroFacturasVenta filtro, int pagina = 1, int tamanoPagina = 20, CancellationToken ct = default)
        => throw new NotImplementedException();

    public Task<Result<FacturaVentaDetalleDto>> ObtenerAsync(int id, CancellationToken ct = default)
        => throw new NotImplementedException();
}
