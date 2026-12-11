using LaCentral.UseCases.Comun;

namespace LaCentral.UseCases.Clientes;

public static class ClienteValidaciones
{
    /// <summary>Los valores del CHECK cliente_condicion_fiscal_valida (los mismos que ofrece la pantalla).</summary>
    public static readonly string[] CondicionesFiscales =
        ["RESPONSABLE_INSCRIPTO", "MONOTRIBUTO", "EXENTO", "CONSUMIDOR_FINAL", "NO_CATEGORIZADO"];

    public static Result ValidarLimites(string codigo, string razonSocial, string? cuit, string? condicionFiscal, string condicionPago)
    {
        if (string.IsNullOrWhiteSpace(codigo) || codigo.Length > 20 || 
            string.IsNullOrWhiteSpace(razonSocial) || razonSocial.Length > 120 || 
            // 045: la condición fiscal vacía es válida (se guarda NULL); solo se limita el largo.
            (condicionFiscal?.Length ?? 0) > 30 || 
            string.IsNullOrWhiteSpace(condicionPago) || condicionPago.Length > 60)
        {
            return Result.Failure(TipoError.Invalido, "Faltan campos obligatorios o superan la longitud máxima permitida en la base de datos.");
        }

        if (!string.IsNullOrWhiteSpace(cuit) && cuit.Length > 13)
        {
            return Result.Failure(TipoError.Invalido, "El CUIT/CUIL no puede superar los 13 caracteres.");
        }

        if (!string.IsNullOrEmpty(condicionFiscal) && !CondicionesFiscales.Contains(condicionFiscal))
        {
            return Result.Failure(TipoError.Invalido, "La condición fiscal no es una de las admitidas: " + string.Join(", ", CondicionesFiscales) + ".");
        }

        return Result.Success();
    }
}