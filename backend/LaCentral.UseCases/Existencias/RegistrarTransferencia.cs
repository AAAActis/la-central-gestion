using LaCentral.UseCases.Comun;
using LaCentral.UseCases.Entidades;
using LaCentral.UseCases.Puertos;

namespace LaCentral.UseCases.Existencias;

public sealed record LineaTransferenciaRequest(int ArticuloId, decimal Cantidad);

/// <summary>HU-STK-04. Sin usuario ni fecha: salen de la sesión y del reloj.</summary>
public sealed record RegistrarTransferenciaRequest(
    short? SucursalOrigenId, short? SucursalDestinoId, IReadOnlyList<LineaTransferenciaRequest>? Lineas,
    string? Observaciones = null);

public sealed record RegistrarTransferenciaResponse(int Id);

/// <summary>HU-STK-04 · Transferencia entre ubicaciones: resta en el origen y suma en el destino, en una operación.</summary>
public class RegistrarTransferenciaUseCase
{
    private readonly ITransferenciaRepositorio _transferencias;
    private readonly IUnidadDeTrabajo _unidadDeTrabajo;
    private readonly IContextoUsuario _contexto;
    private readonly TimeProvider _reloj;

    public RegistrarTransferenciaUseCase(ITransferenciaRepositorio transferencias, IUnidadDeTrabajo unidadDeTrabajo,
        IContextoUsuario contexto, TimeProvider? reloj = null)
    {
        _transferencias = transferencias;
        _unidadDeTrabajo = unidadDeTrabajo;
        _contexto = contexto;
        _reloj = reloj ?? TimeProvider.System;
    }

    private static readonly System.Globalization.CultureInfo EsAr = new("es-AR");

    public async Task<Result<RegistrarTransferenciaResponse>> EjecutarAsync(RegistrarTransferenciaRequest request, CancellationToken ct = default)
    {
        var validacion = ValidarDatos(request);
        if (!validacion.IsSuccess)
            return Fallo(validacion.Tipo, validacion.Error);
        var origen = request.SucursalOrigenId!.Value;
        var destino = request.SucursalDestinoId!.Value;
        var lineas = request.Lineas!;

        var usuarioId = _contexto.UsuarioId;
        if (usuarioId <= 0)
            return Fallo(TipoError.NoAutorizado, "No se pudo determinar el usuario que ejecuta la operación.");

        var sucursales = await _transferencias.ObtenerSucursalesAsync(ct);
        foreach (var id in new[] { origen, destino })
            if (!sucursales.ContainsKey(id))
                return Fallo(TipoError.Invalido, $"La sucursal {id} no existe.");

        // Precondición: los artículos existen y están activos.
        var ids = lineas.Select(l => l.ArticuloId).ToArray();
        var articulos = await _transferencias.ObtenerArticulosAsync(ids, ct);
        foreach (var linea in lineas)
        {
            if (!articulos.TryGetValue(linea.ArticuloId, out var articulo))
                return Fallo(TipoError.Invalido, $"El artículo {linea.ArticuloId} no existe.");
            if (!articulo.Activo)
                return Fallo(TipoError.Invalido, $"El artículo {articulo.Codigo} está dado de baja: no se puede transferir.");
        }

        // CA-004 (P8-05, provisoria): el origen no queda en negativo; se informa la diferencia. Al escribir,
        // el repositorio lo vuelve a exigir por si otra operación bajó el origen entretanto.
        var existencias = await _transferencias.ObtenerExistenciasAsync(origen, ids, ct);
        foreach (var linea in lineas)
        {
            var hay = existencias.GetValueOrDefault(linea.ArticuloId);
            if (hay < linea.Cantidad)
                return Fallo(TipoError.Invalido,
                    $"En {sucursales[origen]} hay {Numero(hay)} de {articulos[linea.ArticuloId].Codigo}: " +
                    $"faltan {Numero(linea.Cantidad - hay)} para transferir {Numero(linea.Cantidad)}.");
        }

        var transferencia = new Transferencia
        {
            SucursalOrigenId = origen,
            SucursalDestinoId = destino,
            UsuarioId = usuarioId,
            Fecha = _reloj.GetUtcNow().UtcDateTime,
            Observaciones = string.IsNullOrWhiteSpace(request.Observaciones) ? null : request.Observaciones.Trim(),
            Lineas = lineas.Select(l => new TransferenciaDetalle { ArticuloId = l.ArticuloId, Cantidad = l.Cantidad }).ToList()
        };

        var id_ = 0;
        var resultado = await _unidadDeTrabajo.EjecutarAsync(async token =>
        {
            var escrita = await _transferencias.RegistrarConEfectosAsync(transferencia, token);
            if (!escrita.IsSuccess)
                return escrita;
            id_ = escrita.Value;
            return Result.Success();
        }, ct);

        return resultado.IsSuccess
            ? Result<RegistrarTransferenciaResponse>.Success(new RegistrarTransferenciaResponse(id_))
            : Fallo(resultado.Tipo, resultado.Error);
    }

    private static Result ValidarDatos(RegistrarTransferenciaRequest request)
    {
        if (request.SucursalOrigenId is null || request.SucursalDestinoId is null)
            return Result.Failure(TipoError.Invalido, "Elegí el origen y el destino de la transferencia.");
        // CA-003.
        if (request.SucursalOrigenId == request.SucursalDestinoId)
            return Result.Failure(TipoError.Invalido, "El origen y el destino tienen que ser distintos.");
        if (request.Lineas is null || request.Lineas.Count == 0)
            return Result.Failure(TipoError.Invalido, "La transferencia tiene que tener al menos un artículo.");
        if (request.Lineas.Any(l => l is null))
            return Result.Failure(TipoError.Invalido, "La transferencia tiene una línea vacía: sacala o completala.");
        foreach (var linea in request.Lineas)
        {
            // transferencia_detalle y stock son NUMERIC(12,3); el CHECK exige > 0.
            if (linea.Cantidad <= 0 || linea.Cantidad != Math.Round(linea.Cantidad, 3) || linea.Cantidad >= 1_000_000_000m)
                return Result.Failure(TipoError.Invalido,
                    $"La cantidad del artículo {linea.ArticuloId} tiene que ser mayor que cero, con hasta 3 decimales y 9 dígitos enteros.");
        }
        // Un artículo una sola vez: es la clave de transferencia_detalle.
        if (request.Lineas.GroupBy(l => l.ArticuloId).FirstOrDefault(g => g.Count() > 1) is { } repetido)
            return Result.Failure(TipoError.Invalido, $"El artículo {repetido.Key} aparece en más de una línea: juntá las cantidades en una sola.");
        return Result.Success();
    }

    private static string Numero(decimal valor) => valor.ToString("0.###", EsAr);

    private static Result<RegistrarTransferenciaResponse> Fallo(TipoError tipo, string error) =>
        Result<RegistrarTransferenciaResponse>.Failure(tipo, error);
}
