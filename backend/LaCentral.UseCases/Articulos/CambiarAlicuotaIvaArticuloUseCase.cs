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

    public async Task<Result> EjecutarAsync(int id, decimal? alicuota, CancellationToken ct = default)
    {
        if (_contexto.UsuarioId <= 0)
            return Result.Failure(TipoError.NoAutorizado, "No se pudo determinar el usuario que ejecuta la operación.");
        if (alicuota is not { } valor || !_alicuotas.Admite(valor))
            return Result.Failure(TipoError.Invalido,
                $"La alícuota de IVA tiene que ser una de las habilitadas: {string.Join(", ", _alicuotas.Porcentajes.Select(p => $"{p:0.##} %"))}.");
        return await _articulos.CambiarAlicuotaIvaAsync(id, valor, ct)
            ? Result.Success()
            : Result.Failure(TipoError.NoEncontrado, "El artículo indicado no existe.");
    }
}
