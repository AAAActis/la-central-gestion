using LaCentral.UseCases.Comun;
using LaCentral.UseCases.FacturasVenta.Dtos;
using LaCentral.UseCases.Puertos;

namespace LaCentral.UseCases.FacturasVenta;

/// <summary>HU-FVE-04 (024) · Anulación de factura de venta: la hace un ADMINISTRADOR (P8-04, provisoria).</summary>
public class AnularFacturaVentaUseCase
{
    private readonly IFacturaVentaRepositorio _facturas;
    private readonly IUnidadDeTrabajo _unidadDeTrabajo;
    private readonly IContextoUsuario _contexto;
    private readonly TimeProvider _reloj;

    public AnularFacturaVentaUseCase(
        IFacturaVentaRepositorio facturas,
        IUnidadDeTrabajo unidadDeTrabajo,
        IContextoUsuario contexto,
        TimeProvider? reloj = null)
    {
        _facturas = facturas;
        _unidadDeTrabajo = unidadDeTrabajo;
        _contexto = contexto;
        _reloj = reloj ?? TimeProvider.System;
    }

    public Task<Result> EjecutarAsync(int facturaId, AnularFacturaVentaRequest request, CancellationToken ct = default)
        => throw new NotImplementedException();
}
