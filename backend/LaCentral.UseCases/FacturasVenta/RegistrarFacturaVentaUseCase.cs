using LaCentral.UseCases.Comun;
using LaCentral.UseCases.FacturasVenta.Dtos;
using LaCentral.UseCases.Puertos;

namespace LaCentral.UseCases.FacturasVenta;

/// <summary>HU-FVE-01 · Registro de factura de venta, con el descuento de stock de HU-STK-03.</summary>
public class RegistrarFacturaVentaUseCase
{
    private readonly IFacturaVentaRepositorio _facturas;
    private readonly IClienteRepositorio _clientes;
    private readonly IUnidadDeTrabajo _unidadDeTrabajo;
    private readonly IContextoUsuario _contexto;
    private readonly TimeProvider _reloj;

    public RegistrarFacturaVentaUseCase(
        IFacturaVentaRepositorio facturas,
        IClienteRepositorio clientes,
        IUnidadDeTrabajo unidadDeTrabajo,
        IContextoUsuario contexto,
        TimeProvider? reloj = null)
    {
        _facturas = facturas;
        _clientes = clientes;
        _unidadDeTrabajo = unidadDeTrabajo;
        _contexto = contexto;
        _reloj = reloj ?? TimeProvider.System;
    }

    public Task<Result<RegistrarFacturaVentaResponse>> EjecutarAsync(
        RegistrarFacturaVentaRequest request, CancellationToken ct = default)
        => throw new NotImplementedException();
}
