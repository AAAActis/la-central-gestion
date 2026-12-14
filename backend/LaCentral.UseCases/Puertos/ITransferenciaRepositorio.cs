using LaCentral.UseCases.Comun;
using LaCentral.UseCases.Entidades;

namespace LaCentral.UseCases.Puertos;

/// <summary>HU-STK-04 · Transferencia de stock entre ubicaciones.</summary>
public interface ITransferenciaRepositorio
{
    /// <summary>Id → nombre de todas las ubicaciones (Reclamos incluida: a Reclamos se llega por transferencia).</summary>
    Task<IReadOnlyDictionary<short, string>> ObtenerSucursalesAsync(CancellationToken ct = default);

    /// <summary>Id → (código interno, activo) de los artículos pedidos. Los que no existen no aparecen.</summary>
    Task<IReadOnlyDictionary<int, (string Codigo, bool Activo)>> ObtenerArticulosAsync(IReadOnlyCollection<int> ids, CancellationToken ct = default);

    /// <summary>Artículo → existencia en esa sucursal. Sin fila de stock, cero.</summary>
    Task<IReadOnlyDictionary<int, decimal>> ObtenerExistenciasAsync(short sucursalId, IReadOnlyCollection<int> articuloIds, CancellationToken ct = default);

    /// <summary>
    /// Escribe la transferencia y su detalle, resta en el origen (sin dejarlo negativo: si otra operación lo bajó
    /// entretanto, Invalido) y suma en el destino. Se llama dentro de IUnidadDeTrabajo: si algo falla, no queda nada.
    /// </summary>
    Task<Result<int>> RegistrarConEfectosAsync(Transferencia transferencia, CancellationToken ct = default);
}
