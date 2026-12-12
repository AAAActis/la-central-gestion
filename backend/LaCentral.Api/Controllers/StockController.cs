using LaCentral.Api.Middleware;
using LaCentral.UseCases.Existencias;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace LaCentral.Api.Controllers;

[ApiController]
[Route("api/stock")]
[Authorize(Roles = "ADMINISTRADOR,OPERADOR")]
public class StockController : ControllerBase
{
    /// <summary>
    /// HU-STK-03 CA-003 y CA-004: al cargar una línea de venta, cuánto hay en la sucursal de salida, cuánto
    /// falta y qué otra sucursal tiene el faltante. Solo lee; nunca bloquea la venta. 200; 400 si la cantidad
    /// o la sucursal no sirven o el artículo está de baja; 404 si el artículo no existe.
    /// </summary>
    [HttpGet("disponibilidad")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Disponibilidad(
        [FromQuery] int? articuloId, [FromQuery] short? sucursalId, [FromQuery] decimal? cantidad,
        [FromServices] ConsultarDisponibilidadVentaUseCase useCase, CancellationToken ct)
        => this.AResultadoHttp(await useCase.EjecutarAsync(articuloId, sucursalId, cantidad, ct));

    /// <summary>
    /// HU-STK-04. Resta en el origen y suma en el destino, en una sola operación. 201 con el Id; 400 si origen y
    /// destino son iguales, si el origen no tiene la cantidad (informa la diferencia) o si los datos no sirven.
    /// No hay edición ni borrado (CA-005): un error se corrige con la transferencia inversa.
    /// </summary>
    [HttpPost("transferencias")]
    [ProducesResponseType(StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    public async Task<IActionResult> Transferir([FromBody] RegistrarTransferenciaRequest request,
        [FromServices] RegistrarTransferenciaUseCase useCase, CancellationToken ct)
        => this.ACreadoHttp(await useCase.EjecutarAsync(request, ct), t => $"/api/stock/transferencias/{t.Id}");
}
