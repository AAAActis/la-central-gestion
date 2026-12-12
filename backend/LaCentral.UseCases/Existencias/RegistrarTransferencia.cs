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

    public Task<Result<RegistrarTransferenciaResponse>> EjecutarAsync(RegistrarTransferenciaRequest request, CancellationToken ct = default)
        => throw new NotImplementedException();
}
