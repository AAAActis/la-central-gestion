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

    public async Task<Result> EjecutarAsync(int facturaId, AnularFacturaVentaRequest request, CancellationToken ct = default)
    {
        var usuarioId = _contexto.UsuarioId;
        if (usuarioId <= 0)
            return Result.Failure(TipoError.NoAutorizado, "No se pudo determinar el usuario que ejecuta la operación.");
        // P8-04 (provisoria D-S8-03): como la compra (D-S7-04), solo un ADMINISTRADOR anula.
        if (!_contexto.EsAdministrador)
            return Result.Failure(TipoError.Prohibido, "Solo un ADMINISTRADOR puede anular una factura de venta.");
        // CA-002.
        var motivo = request?.Motivo?.Trim();
        if (string.IsNullOrEmpty(motivo))
            return Result.Failure(TipoError.Invalido, "El motivo de la anulación es obligatorio.");

        var factura = await _facturas.ObtenerParaAnularAsync(facturaId, ct);
        if (factura is null)
            return Result.Failure(TipoError.NoEncontrado, "La factura de venta indicada no existe.");
        // CA-004. Ante dos anulaciones simultáneas decide el repositorio (solo marca si sigue ACTIVA).
        if (!factura.Activa)
            return Result.Failure(TipoError.Conflicto, $"La factura {factura.Numero} ya está anulada.");

        var anulacion = new AnulacionFacturaVenta(facturaId, motivo, usuarioId, _reloj.GetUtcNow().UtcDateTime);
        // CA-001 y CA-005: la marca y la devolución de stock, juntas o ninguna.
        return await _unidadDeTrabajo.EjecutarAsync(token => _facturas.AnularConEfectosAsync(anulacion, token), ct);
    }
}
