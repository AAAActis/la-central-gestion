using LaCentral.UseCases.Comun;
using LaCentral.UseCases.FacturasCompra.Dtos;
using LaCentral.UseCases.Puertos;

namespace LaCentral.UseCases.FacturasCompra;

/// <summary>
/// HU-FCO-03 (027) · el destino de cada línea, para la pantalla que lo corrige. Con los mismos
/// permisos que la corrección: solo ADMINISTRADOR (CA-007) y solo facturas activas (CA-004).
/// </summary>
public class ConsultarDestinoFacturaCompraUseCase
{
    private readonly IFacturaCompraRepositorio _facturas;
    private readonly IContextoUsuario _contexto;

    public ConsultarDestinoFacturaCompraUseCase(IFacturaCompraRepositorio facturas, IContextoUsuario contexto)
        => (_facturas, _contexto) = (facturas, contexto);

    public async Task<Result<DestinoFacturaCompraDto>> EjecutarAsync(int facturaId, CancellationToken ct = default)
    {
        if (_contexto.UsuarioId <= 0)
            return Result<DestinoFacturaCompraDto>.Failure(TipoError.NoAutorizado, "No se pudo determinar el usuario que ejecuta la operación.");
        if (!_contexto.EsAdministrador)
            return Result<DestinoFacturaCompraDto>.Failure(TipoError.Prohibido, "Solo un ADMINISTRADOR puede corregir el destino de una factura de compra.");
        var leido = await _facturas.ObtenerDestinoAsync(facturaId, ct);
        if (leido is null)
            return Result<DestinoFacturaCompraDto>.Failure(TipoError.NoEncontrado, "La factura de compra indicada no existe.");
        if (!leido.Activa)
            return Result<DestinoFacturaCompraDto>.Failure(TipoError.Conflicto, $"La factura {leido.Destino.Numero} está anulada: no se puede modificar.");
        return Result<DestinoFacturaCompraDto>.Success(leido.Destino);
    }
}
