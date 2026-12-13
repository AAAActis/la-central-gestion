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

    // factura_venta.orden_compra y movil son VARCHAR(40), como en el registro.
    private const int LargoReferencia = 40;

    public async Task<Result> EjecutarAsync(int facturaId, ModificarFacturaVentaRequest request, CancellationToken ct = default)
    {
        var usuarioId = _contexto.UsuarioId;
        if (usuarioId <= 0)
            return Result.Failure(TipoError.NoAutorizado, "No se pudo determinar el usuario que ejecuta la operación.");
        // CA-002: el detalle no se ofrece. Si el pedido lo trae, se niega en lugar de ignorarlo en silencio.
        if (request.Lineas is not null)
            return Result.Failure(TipoError.Invalido,
                "Los artículos, cantidades y precios no se modifican: para corregirlos, anulá la factura y cargala de nuevo.");
        if (request.SucursalId is not { } salida)
            return Result.Failure(TipoError.Invalido, "La ubicación de salida es obligatoria.");
        var ordenCompra = Opcional(request.OrdenCompra);
        var movil = Opcional(request.Movil);
        if (ordenCompra?.Length > LargoReferencia)
            return Result.Failure(TipoError.Invalido, $"La orden de compra admite hasta {LargoReferencia} caracteres.");
        if (movil?.Length > LargoReferencia)
            return Result.Failure(TipoError.Invalido, $"El móvil admite hasta {LargoReferencia} caracteres.");
        // Como en el registro: cualquier sucursal menos el depósito Reclamos.
        var salidas = await _facturas.ObtenerSucursalesDeSalidaAsync(ct);
        if (!salidas.Contains(salida))
            return Result.Failure(TipoError.Invalido, "La ubicación de salida indicada no existe o no puede ser salida de una venta.");

        return await _unidadDeTrabajo.EjecutarAsync(async token =>
        {
            // Con la fila bloqueada: una anulación simultánea espera o hace esperar, nunca se cruzan.
            var factura = await _facturas.ObtenerParaModificarAsync(facturaId, token);
            if (factura is null)
                return Result.Failure(TipoError.NoEncontrado, "La factura de venta indicada no existe.");
            // CA-004.
            if (!factura.Activa)
                return Result.Failure(TipoError.Conflicto, $"La factura {factura.Numero} está anulada: no se puede modificar.");
            // CA-003. Mandar el mismo cliente no es cambiarlo.
            if (request.ClienteId is { } cliente && cliente != factura.ClienteId)
                return Result.Failure(TipoError.Invalido,
                    "El cliente de una factura no se cambia: para corregirlo, anulá la factura y cargala de nuevo.");

            // Ausente (null) queda como está; vacío se borra: un pedido que solo trae la salida no borra nada.
            return await _facturas.ModificarConEfectosAsync(new ModificacionFacturaVenta(facturaId, factura.SucursalId, salida,
                request.OrdenCompra is null ? factura.OrdenCompra : ordenCompra,
                request.Movil is null ? factura.Movil : movil), token);
        }, ct);
    }

    private static string? Opcional(string? valor) => string.IsNullOrWhiteSpace(valor) ? null : valor.Trim();
}
