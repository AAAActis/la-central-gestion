using LaCentral.UseCases.Iva;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace LaCentral.Api.Controllers;

/// <summary>058 CA-001 (D-S7-29): las alícuotas de IVA habilitadas, para los desplegables.</summary>
[ApiController]
[Route("api/iva")]
[Authorize(Roles = "ADMINISTRADOR,OPERADOR")]
public class IvaController : ControllerBase
{
    [HttpGet("alicuotas")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public IReadOnlyList<decimal> Alicuotas([FromServices] AlicuotasIva alicuotas) => alicuotas.Porcentajes;
}
