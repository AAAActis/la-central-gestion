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

    private static readonly System.Globalization.CultureInfo EsAr = new("es-AR");

    public Task<Result<DisponibilidadVenta>> EjecutarAsync(int? articuloId, short? sucursalId, decimal? cantidad, CancellationToken ct = default)
    {
        if (articuloId is null)
            return Task.FromResult(Fallo(TipoError.Invalido, "Falta el artículo."));
        if (cantidad is not { } valor || valor <= 0)
            return Task.FromResult(Fallo(TipoError.Invalido, "La cantidad tiene que ser mayor que cero."));
        // Lo mismo que acepta la venta: stock y detalle son NUMERIC(12,3).
        if (valor != Math.Round(valor, 3) || valor >= 1_000_000_000m)
            return Task.FromResult(Fallo(TipoError.Invalido, "La cantidad admite hasta 3 decimales y 9 dígitos enteros."));
        return ConsultarAsync(articuloId.Value, sucursalId, valor, ct);
    }

    private async Task<Result<DisponibilidadVenta>> ConsultarAsync(int articuloId, short? sucursalId, decimal cantidad, CancellationToken ct)
    {
        if (sucursalId is not { } salidaId)
            return Fallo(TipoError.Invalido, "Elegí la ubicación de salida: es la sucursal de donde baja el stock.");

        var articulo = await _articulos.ObtenerDetallePorIdAsync(articuloId, ct);
        if (articulo is null)
            return Fallo(TipoError.NoEncontrado, $"El artículo {articuloId} no existe.");
        if (!articulo.Activo)
            return Fallo(TipoError.Invalido, $"El artículo {articulo.CodigoInterno} está dado de baja: no se puede vender.");

        // La ficha trae todas las sucursales (sin fila de stock, cero). Reclamos no es salida ni «la otra».
        var sucursales = articulo.Existencias.Where(e => !e.EsReclamos).ToList();
        if (sucursales.FirstOrDefault(e => e.SucursalId == salidaId) is not { } salida)
            return Fallo(TipoError.Invalido, $"La sucursal {salidaId} no es una ubicación de salida válida.");

        // Una existencia negativa no cubre nada: cuenta como cero.
        var faltante = Math.Max(0m, cantidad - Math.Max(0m, salida.Cantidad));
        var otras = faltante == 0m
            ? []
            : sucursales.Where(e => e.SucursalId != salidaId && e.Cantidad >= faltante)
                .Select(e => new ExistenciaEnOtraSucursal(e.SucursalId, e.Sucursal, e.Cantidad)).ToList();

        return Result<DisponibilidadVenta>.Success(new DisponibilidadVenta(
            articulo.Id, salida.SucursalId, salida.Sucursal, cantidad, salida.Cantidad, faltante, otras,
            Aviso(salida.Sucursal, salida.Cantidad, faltante, otras)));
    }

    private static string? Aviso(string salida, decimal existencia, decimal faltante, IReadOnlyList<ExistenciaEnOtraSucursal> otras)
    {
        if (faltante == 0m)
            return null;
        var hay = existencia < 0m
            ? $"En {salida} la existencia está en negativo ({Numero(existencia)}): faltan {Numero(faltante)}."
            : $"En {salida} hay {Numero(existencia)}: faltan {Numero(faltante)}.";
        // CA-003: la otra sucursal dispone del faltante, para pedirlo desde allí. La venta sigue.
        if (otras.Count > 0)
            return $"{hay} {string.Join(" y ", otras.Select(o => $"{o.Sucursal} tiene {Numero(o.Existencia)}"))}: pedilo desde ahí. Podés seguir con la venta.";
        // CA-004: nadie lo cubre; se registra igual y se compra al proveedor con entrega posterior.
        return $"{hay} Ninguna sucursal tiene el faltante: la venta se registra igual y la existencia queda en negativo hasta que llegue la compra.";
    }

    private static string Numero(decimal valor) => valor.ToString("0.###", EsAr);

    private static Result<DisponibilidadVenta> Fallo(TipoError tipo, string error) => Result<DisponibilidadVenta>.Failure(tipo, error);
}
