using System.Text.RegularExpressions;

namespace LaCentral.UseCases.Comun;

/// <summary>
/// Auditoría 04/12 F2: lo que la base rechaza en clientes y proveedores (largos de *_telefono y
/// *_direccion, CHECK *_cuit_formato) vuelve 400 con el campo, no 500. Se valida el valor que se guarda.
/// </summary>
public static class ValidacionTerceros
{
    public const int MaximoTelefono = 60;
    public const int MaximoDireccion = 120;
    public const int MaximoRazonSocial = 120;
    public const int MaximoUrl = 300;

    // [0-9] y no \d: en .NET \d acepta dígitos de cualquier alfabeto y el CHECK no.
    private static readonly Regex FormatoCuit = new("^[0-9]{2}-[0-9]{8}-[0-9]$");

    public static Result Validar(string? cuit, IEnumerable<string?>? telefonos, IEnumerable<string?>? direcciones)
    {
        if (!string.IsNullOrWhiteSpace(cuit) && !FormatoCuit.IsMatch(cuit))
            return Result.Failure(TipoError.Invalido, "El CUIT va como 30-12345678-9.");
        if (telefonos?.Any(t => t?.Length > MaximoTelefono) == true)
            return Result.Failure(TipoError.Invalido, $"Cada teléfono puede tener hasta {MaximoTelefono} caracteres.");
        if (direcciones?.Any(d => d?.Length > MaximoDireccion) == true)
            return Result.Failure(TipoError.Invalido, $"Cada dirección puede tener hasta {MaximoDireccion} caracteres.");
        return Result.Success();
    }

    public static Result ValidarProveedor(string razonSocial, string? cuit, string? url,
        IEnumerable<string?>? telefonos, IEnumerable<string?>? direcciones)
    {
        if (razonSocial.Length > MaximoRazonSocial)
            return Result.Failure(TipoError.Invalido, $"La razón social no puede superar los {MaximoRazonSocial} caracteres.");
        if (url?.Length > MaximoUrl)
            return Result.Failure(TipoError.Invalido, $"La URL de referencia no puede superar los {MaximoUrl} caracteres.");
        return Validar(cuit, telefonos, direcciones);
    }
}
