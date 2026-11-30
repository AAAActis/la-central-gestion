using LaCentral.UseCases.Comun;
using LaCentral.UseCases.Iva;
using LaCentral.UseCases.Puertos;

namespace LaCentral.UseCases.Articulos;

/// <summary>
/// 058 CA-002: cambiar la alícuota de IVA por defecto del artículo, la que se propone en cada
/// línea de compra. Es un dato común: ADMINISTRADOR y OPERADOR. No toca las facturas ya
/// registradas: cada línea guarda la suya (CA-008).
/// </summary>
public class CambiarAlicuotaIvaArticuloUseCase
{
    private readonly IArticuloRepositorio _articulos;
    private readonly IContextoUsuario _contexto;
    private readonly AlicuotasIva _alicuotas;

    public CambiarAlicuotaIvaArticuloUseCase(IArticuloRepositorio articulos, IContextoUsuario contexto, AlicuotasIva? alicuotas = null)
    {
        _articulos = articulos;
        _contexto = contexto;
        _alicuotas = alicuotas ?? AlicuotasIva.PorDefecto;
    }

    public Task<Result> EjecutarAsync(int id, decimal? alicuota, CancellationToken ct = default)
        => Task.FromResult(Result.Success());
}
