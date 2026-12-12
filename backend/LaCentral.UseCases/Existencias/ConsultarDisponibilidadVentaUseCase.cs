using LaCentral.UseCases.Comun;
using LaCentral.UseCases.Puertos;

namespace LaCentral.UseCases.Existencias;

/// <summary>Otra sucursal (nunca Reclamos) y su existencia.</summary>
public sealed record ExistenciaEnOtraSucursal(short SucursalId, string Sucursal, decimal Existencia);

/// <summary>
/// HU-STK-03 CA-003 y CA-004 (y 048 CA-003): lo que hay para vender una línea desde la sucursal de salida.
/// <c>Faltante</c> es lo que no cubre la salida (cero si cubre; una existencia negativa cuenta como cero).
/// <c>OtrasQueCubren</c>: las sucursales que tienen el faltante entero, para pedirlo desde ahí. Nunca bloquea:
/// la venta se registra igual (D-S8 · HU-STK-03, nota).
/// </summary>
public sealed record DisponibilidadVenta(
    int ArticuloId, short SucursalId, string Sucursal, decimal Cantidad, decimal Existencia, decimal Faltante,
    IReadOnlyList<ExistenciaEnOtraSucursal> OtrasQueCubren, string? Aviso)
{
    public bool Cubre => Faltante == 0m;
}

/// <summary>HU-STK-03 CA-003: aviso al cargar la línea de una venta. Solo lee.</summary>
public class ConsultarDisponibilidadVentaUseCase
{
    private readonly IConsultaArticulosRepositorio _articulos;

    public ConsultarDisponibilidadVentaUseCase(IConsultaArticulosRepositorio articulos) => _articulos = articulos;

    public Task<Result<DisponibilidadVenta>> EjecutarAsync(int articuloId, short? sucursalId, decimal cantidad, CancellationToken ct = default)
        => throw new NotImplementedException();
}
