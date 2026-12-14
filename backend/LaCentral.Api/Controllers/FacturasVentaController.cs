using LaCentral.Api.Middleware;
using LaCentral.UseCases.FacturasVenta;
using LaCentral.UseCases.FacturasVenta.Dtos;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace LaCentral.Api.Controllers;

[ApiController]
[Route("api/facturas-venta")]
// Alta de datos comunes: ADMINISTRADOR y OPERADOR. El usuario sale de la sesión.
[Authorize(Roles = "ADMINISTRADOR,OPERADOR")]
public class FacturasVentaController : ControllerBase
{
    private readonly RegistrarFacturaVentaUseCase _registrar;
    private readonly AnularFacturaVentaUseCase _anular;

    public FacturasVentaController(RegistrarFacturaVentaUseCase registrar, AnularFacturaVentaUseCase anular)
    {
        _registrar = registrar;
        _anular = anular;
    }

    /// <summary>
    /// HU-FVE-01. En una sola operación: la factura ACTIVA y el descuento de stock de la sucursal de
    /// salida (HU-STK-03; puede quedar negativo). 201 con el Id y el total calculado; 400 si los datos no
    /// sirven; 409 si el número ya está en una factura activa, informando con cuál choca.
    /// </summary>
    [HttpPost]
    [ProducesResponseType(StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Registrar([FromBody] RegistrarFacturaVentaRequest request, CancellationToken ct)
        => this.ACreadoHttp(await _registrar.EjecutarAsync(request, ct), registrada => $"/api/facturas-venta/{registrada.Id}");

    /// <summary>
    /// HU-FVE-04 (024). Marca la factura ANULADA y devuelve el stock a la sucursal de salida, en una sola
    /// operación. Solo ADMINISTRADOR (P8-04, provisoria). 204; 400 sin motivo; 403 si no es ADMINISTRADOR;
    /// 404 si no existe; 409 si ya estaba anulada.
    /// </summary>
    [HttpPost("{id}/anulacion")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Anular(int id, [FromBody] AnularFacturaVentaRequest request, CancellationToken ct)
        => this.AResultadoHttp(await _anular.EjecutarAsync(id, request, ct));
}
