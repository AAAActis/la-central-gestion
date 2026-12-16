using LaCentral.Api.Dtos;
using LaCentral.Api.Middleware;
using LaCentral.UseCases.Comun;
using LaCentral.UseCases.Proveedores;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using DtosNucleo = LaCentral.UseCases.Proveedores.Dtos;

namespace LaCentral.Api.Controllers;

[ApiController]
[Route("api/proveedores")]
// Mismo criterio que ClientesController: [Authorize] sin roles, cualquier
// puesto autenticado opera con proveedores.
[Authorize]
public class ProveedoresController : ControllerBase
{
    private readonly CrearProveedorUseCase _crearProveedor;
    private readonly ConsultarProveedoresUseCase _consultarProveedores;
    private readonly ModificarProveedorUseCase _modificarProveedor;

    public ProveedoresController(
        CrearProveedorUseCase crearProveedor,
        ConsultarProveedoresUseCase consultarProveedores,
        ModificarProveedorUseCase modificarProveedor)
    {
        _crearProveedor = crearProveedor;
        _consultarProveedores = consultarProveedores;
        _modificarProveedor = modificarProveedor;
    }

    /// <summary>Alta de proveedor con sus teléfonos y direcciones. HU-PRO-01.</summary>
    [HttpPost]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Crear(
        CrearProveedorRequest request, CancellationToken cancellationToken)
    {
        var entrada = new DtosNucleo.CrearProveedorRequest(
            request.Codigo,
            request.RazonSocial,
            request.Cuit,
            request.UrlReferencia,
            // El núcleo espera listas, no null.
            request.Telefonos ?? new List<string>(),
            request.Direcciones ?? new List<string>(),
            request.TipoComprobanteHabitual);

        var resultado = await _crearProveedor.EjecutarAsync(entrada, cancellationToken);

        // Devuelve 200 con cuerpo y no 204: la respuesta trae la advertencia
        // de Razón Social repetida, igual que en Cliente.
        return this.AResultadoHttp(resultado);
    }

    /// <summary>
    /// Búsqueda de proveedores por código (el exacto primero), Razón Social
    /// (coincidencia difusa, puede devolver varios) o por CUIT (coincidencia
    /// exacta, devuelve a lo sumo uno). HU-PRO-02.
    /// </summary>
    [HttpGet]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task<IActionResult> Consultar(
        [FromQuery] string texto, [FromQuery] bool incluirInactivos, CancellationToken cancellationToken,
        [FromQuery] int pagina = 1, [FromQuery] int tamanoPagina = 20, [FromQuery] bool porCuit = true)
    {
        // HU-FCO-06 CA-001: la factura de compra busca solo por código y nombre (porCuit=false).
        var resultado = await _consultarProveedores.EjecutarAsync(texto, incluirInactivos, pagina, tamanoPagina, cancellationToken, porCuit);

        return this.AResultadoHttp(resultado);
    }

    /// <summary>Ficha del proveedor con todos sus teléfonos, direcciones y URL. 045 · CA-002 y CA-003.</summary>
    [HttpGet("{id}")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> ObtenerDetalle(
        int id, [FromServices] ObtenerProveedorDetalleUseCase obtenerDetalle, CancellationToken cancellationToken)
        => this.AResultadoHttp(await obtenerDetalle.EjecutarAsync(id, cancellationToken));

    /// <summary>
    /// Modificación de un proveedor activo, incluidos teléfonos, direcciones y URL. HU-PRO-03.
    /// </summary>
    [HttpPut("{id}")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Modificar(
        int id, [FromBody] ModificarProveedorRequest request, CancellationToken ct)
    {
        // #168: sin la clave, el reemplazo lo borraría en silencio.
        if (!request.TraeTipoComprobanteHabitual)
            return this.AResultadoHttp(Result.Failure(TipoError.Invalido,
                "Falta el tipo de comprobante habitual: A, B o null para dejarlo vacío."));

        var resultado = await _modificarProveedor.EjecutarAsync(id, new DtosNucleo.ModificarProveedorRequest(
            request.RazonSocial, request.Cuit, request.UrlReferencia, request.Telefonos, request.Direcciones,
            request.TipoComprobanteHabitual), ct);
        return this.AResultadoHttp(resultado);
    }

    /// <summary>
    /// Baja lógica de un proveedor exigiendo confirmación explícita (CUIT o Código) y motivo. HU-PRO-04.
    /// </summary>
    [HttpPost("{id}/baja")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> DarDeBaja(
        int id,
        [FromBody] BajaProveedorRequest request,
        [FromServices] DarDeBajaProveedorUseCase useCase,
        CancellationToken ct)
    {
        var entrada = new DtosNucleo.DarDeBajaProveedorRequest(request.MotivoBaja, request.Confirmacion);
        var resultado = await useCase.EjecutarAsync(id, entrada, ct);
        return this.AResultadoHttp(resultado);
    }

    /// <summary>
    /// Reactivación de un proveedor inactivo conservando su historial de baja. HU-PRO-05.
    /// </summary>
    [HttpPost("{id}/reactivacion")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Reactivar(
        int id,
        [FromServices] ReactivarProveedorUseCase useCase,
        CancellationToken ct)
    {
        var resultado = await useCase.EjecutarAsync(id, ct);
        return this.AResultadoHttp(resultado);
    }
}
