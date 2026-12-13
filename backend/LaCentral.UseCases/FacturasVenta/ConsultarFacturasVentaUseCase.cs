using LaCentral.UseCases.Comun;
using LaCentral.UseCases.FacturasVenta.Dtos;
using LaCentral.UseCases.Puertos;

namespace LaCentral.UseCases.FacturasVenta;

/// <summary>HU-FVE-02 (022) · Consulta de facturas de venta: el listado y una factura con sus líneas.</summary>
public class ConsultarFacturasVentaUseCase
{
    private readonly IFacturaVentaRepositorio _facturas;

    public ConsultarFacturasVentaUseCase(IFacturaVentaRepositorio facturas) => _facturas = facturas;

    public async Task<Result<PaginaDto<FacturaVentaResumen>>> BuscarAsync(
        FiltroFacturasVenta filtro, int pagina = 1, int tamanoPagina = 20, CancellationToken ct = default)
    {
        // Como la consulta de compra: el Skip, (pagina − 1) × tamaño, tiene que entrar en un int.
        if (pagina < 1 || tamanoPagina is < 1 or > 100 || (long)(pagina - 1) * tamanoPagina > int.MaxValue)
            return Result<PaginaDto<FacturaVentaResumen>>.Failure(TipoError.Invalido, "La página o su tamaño no son válidos.");
        // CA-003.
        if (filtro.Desde > filtro.Hasta)
            return Result<PaginaDto<FacturaVentaResumen>>.Failure(TipoError.Invalido, "El rango de fechas empieza después de terminar.");

        var numero = string.IsNullOrWhiteSpace(filtro.Numero) ? null : filtro.Numero.Trim();
        var (items, total) = await _facturas.BuscarAsync(filtro with { Numero = numero }, pagina, tamanoPagina, ct);
        // CA-004: sin coincidencias es una página vacía; el «sin resultados» lo muestra la pantalla (048).
        return Result<PaginaDto<FacturaVentaResumen>>.Success(new PaginaDto<FacturaVentaResumen>(items, total, pagina, tamanoPagina));
    }

    public async Task<Result<FacturaVentaDetalleDto>> ObtenerAsync(int id, CancellationToken ct = default)
    {
        var factura = await _facturas.ObtenerDetalleAsync(id, ct);
        return factura is null
            ? Result<FacturaVentaDetalleDto>.Failure(TipoError.NoEncontrado, "La factura de venta indicada no existe.")
            : Result<FacturaVentaDetalleDto>.Success(factura);
    }
}
