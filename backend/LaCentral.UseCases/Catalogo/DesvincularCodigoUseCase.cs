using LaCentral.UseCases.Articulos;
using LaCentral.UseCases.Comun;
using LaCentral.UseCases.Puertos;

namespace LaCentral.UseCases.Catalogo;

/// <summary>
/// 054b · HU-CMP-07: desvincular un código de proveedor desde la pantalla de vinculación. CA10 y
/// PS-01: lo puede hacer un OPERADOR (el retiro desde la ficha, HU-ART-03, sigue siendo del ADMINISTRADOR).
/// </summary>
public class DesvincularCodigoUseCase
{
    private readonly ICatalogoVinculacionRepositorio _catalogo;
    private readonly IContextoUsuario _contexto;

    public DesvincularCodigoUseCase(ICatalogoVinculacionRepositorio catalogo, IContextoUsuario contexto)
        => (_catalogo, _contexto) = (catalogo, contexto);

    /// <summary>
    /// CA7: si el código no figura en ninguna factura de compra, se borra. CA8: si figura, queda
    /// retirado (no vuelve a aparecer en búsquedas ni en compras nuevas, y el historial lo conserva).
    /// </summary>
    public async Task<Result<DesvinculacionDto>> EjecutarAsync(int proveedorId, string? codigo, CancellationToken ct = default)
    {
        if (string.IsNullOrWhiteSpace(codigo))
            return Result<DesvinculacionDto>.Failure(TipoError.Invalido, "Indicá el código a desvincular.");
        var normalizado = NormalizacionArticulo.Codigo(codigo);

        var vinculado = await _catalogo.VinculadoAAsync(proveedorId, normalizado, ct);
        if (vinculado is null)
            return Result<DesvinculacionDto>.Failure(TipoError.NoEncontrado, $"El código {normalizado} de este proveedor no está vinculado a ningún artículo.");
        if (vinculado.Retirado)
            return Result<DesvinculacionDto>.Failure(TipoError.Conflicto, $"El código {normalizado} de este proveedor ya está retirado.");

        var retirar = await _catalogo.FiguraEnFacturaAsync(proveedorId, normalizado, vinculado.Id, ct);
        var hecho = retirar
            ? await _catalogo.RetirarVinculoAsync(proveedorId, normalizado, _contexto.UsuarioId, ct)
            : await _catalogo.BorrarVinculoAsync(proveedorId, normalizado, ct);
        return hecho
            ? Result<DesvinculacionDto>.Success(new DesvinculacionDto(vinculado.Id, proveedorId, normalizado, retirar))
            : Result<DesvinculacionDto>.Failure(TipoError.NoEncontrado, $"El código {normalizado} de este proveedor ya no está vinculado: otro lo desvinculó.");
    }
}
