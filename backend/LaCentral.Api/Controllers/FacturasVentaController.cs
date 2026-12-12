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

    public FacturasVentaController(RegistrarFacturaVentaUseCase registrar) => _registrar = registrar;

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
}
