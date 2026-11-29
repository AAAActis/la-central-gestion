using LaCentral.UseCases.Comun;
using LaCentral.UseCases.Puertos;

namespace LaCentral.UseCases.Catalogo;

/// <summary>054b · HU-CMP-07: desvincular un código de proveedor desde la pantalla de vinculación.</summary>
public class DesvincularCodigoUseCase
{
    private readonly ICatalogoVinculacionRepositorio _catalogo;
    private readonly IContextoUsuario _contexto;

    public DesvincularCodigoUseCase(ICatalogoVinculacionRepositorio catalogo, IContextoUsuario contexto)
        => (_catalogo, _contexto) = (catalogo, contexto);

    public Task<Result<DesvinculacionDto>> EjecutarAsync(int proveedorId, string? codigo, CancellationToken ct = default)
        => throw new NotImplementedException();
}
