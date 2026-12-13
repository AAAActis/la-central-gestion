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
    private readonly ConsultarFacturasVentaUseCase _consultar;
    private readonly ModificarFacturaVentaUseCase _modificar;

    public FacturasVentaController(
        RegistrarFacturaVentaUseCase registrar, AnularFacturaVentaUseCase anular, ConsultarFacturasVentaUseCase consultar,
        ModificarFacturaVentaUseCase modificar)
    {
        _registrar = registrar;
        _anular = anular;
        _consultar = consultar;
        _modificar = modificar;
    }

    /// <summary>
    /// HU-FVE-03 (023). Corrige la sucursal de salida (y mueve el stock, P8-02), la orden de compra y el móvil.
    /// 204; 400 si los datos no sirven o si se intenta cambiar el cliente o el detalle; 404 si no existe; 409 si
    /// está anulada.
    /// </summary>
    [HttpPut("{id}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Modificar(int id, [FromBody] ModificarFacturaVentaRequest request, CancellationToken ct)
        => this.AResultadoHttp(await _modificar.EjecutarAsync(id, request, ct));

    /// <summary>
    /// HU-FVE-02 (022). Filtros opcionales y combinables: cliente, número exacto y rango de fechas (inclusive).
    /// Las anuladas vienen marcadas (CA-005). 200 con la página, vacía si no hay (CA-004).
    /// </summary>
    [HttpGet]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    public async Task<IActionResult> Consultar(
        [FromQuery] int? clienteId, [FromQuery] string? numero, [FromQuery] DateOnly? desde, [FromQuery] DateOnly? hasta,
        CancellationToken ct, [FromQuery] int pagina = 1, [FromQuery] int tamanoPagina = 20)
        => this.AResultadoHttp(await _consultar.BuscarAsync(new FiltroFacturasVenta(clienteId, numero, desde, hasta), pagina, tamanoPagina, ct));

    /// <summary>HU-FVE-02 (022): la factura con sus líneas y su anulación, si la tiene. 404 si no existe.</summary>
    [HttpGet("{id}")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Obtener(int id, CancellationToken ct)
        => this.AResultadoHttp(await _consultar.ObtenerAsync(id, ct));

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
