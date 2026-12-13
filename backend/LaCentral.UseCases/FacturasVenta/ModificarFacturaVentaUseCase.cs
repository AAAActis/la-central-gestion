using LaCentral.UseCases.Comun;
using LaCentral.UseCases.FacturasVenta.Dtos;
using LaCentral.UseCases.Puertos;

namespace LaCentral.UseCases.FacturasVenta;

/// <summary>
/// HU-FVE-03 (023) · Modificación acotada de factura de venta: salida, orden de compra y móvil. Cambiar la
/// salida mueve el stock (P8-02, provisoria D-S8-03). El detalle y el cliente no se tocan: se anula y se rehace.
/// </summary>
public class ModificarFacturaVentaUseCase
{
    private readonly IFacturaVentaRepositorio _facturas;
    private readonly IUnidadDeTrabajo _unidadDeTrabajo;
    private readonly IContextoUsuario _contexto;

    public ModificarFacturaVentaUseCase(IFacturaVentaRepositorio facturas, IUnidadDeTrabajo unidadDeTrabajo, IContextoUsuario contexto)
    {
        _facturas = facturas;
        _unidadDeTrabajo = unidadDeTrabajo;
        _contexto = contexto;
    }

    public Task<Result> EjecutarAsync(int facturaId, ModificarFacturaVentaRequest request, CancellationToken ct = default)
        => throw new NotImplementedException();
}
