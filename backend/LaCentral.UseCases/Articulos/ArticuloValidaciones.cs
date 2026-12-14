using LaCentral.UseCases.Articulos.Dtos;
using LaCentral.UseCases.Comun;

namespace LaCentral.UseCases.Articulos;

/// <summary>Validaciones del artículo, compartidas por el alta y la modificación.</summary>
public static class ArticuloValidaciones
{
    // Límites de articulo.nombre, stock.ubicacion_deposito y articulo_codigo_alternativo.codigo.
    public const int LargoNombre = 200;
    public const int LargoUbicacion = 60;
    public const int LargoCodigo = 60;
    // articulo.codigo_interno.
    public const int LargoCodigoInterno = 40;

    // El prefijo de los códigos internos que genera el alta desde la identidad (LC-{id:D6}).
    public const string PrefijoCodigoGenerado = "LC-";

    /// <summary>
    /// Un código interno puesto a mano. No puede usar el prefijo del sistema: chocaría con el
    /// que el alta le asigna a un artículo futuro.
    /// </summary>
    public static Result ValidarCodigoInterno(string clave)
    {
        if (clave.Length == 0 || clave.Length > LargoCodigoInterno)
            return Result.Failure(TipoError.Invalido, $"El código interno es obligatorio y no puede superar los {LargoCodigoInterno} caracteres.");
        if (clave.StartsWith(PrefijoCodigoGenerado, StringComparison.Ordinal))
            return Result.Failure(TipoError.Invalido, $"Los códigos que empiezan con {PrefijoCodigoGenerado} los genera el sistema.");
        return Result.Success();
    }

    public static Result ValidarDatos(string nombre)
    {
        if (string.IsNullOrWhiteSpace(nombre) || nombre.Trim().Length > LargoNombre)
            return Result.Failure(TipoError.Invalido, $"El nombre es obligatorio y no puede superar los {LargoNombre} caracteres.");

        return Result.Success();
    }

    // articulo.codigo_original y articulo.marca (script 19).
    public const int LargoCodigoOriginal = 60;
    public const int LargoMarca = 60;

    /// <summary>C4: el original normalizado como los códigos de proveedor; vacío o solo espacios, null.</summary>
    public static string? NormalizarOriginal(string? codigoOriginal) =>
        string.IsNullOrWhiteSpace(codigoOriginal) ? null : NormalizacionArticulo.Codigo(codigoOriginal);

    /// <summary>C4: la marca como se escribió, sin espacios en los extremos; vacía, null.</summary>
    public static string? NormalizarMarca(string? marca) =>
        string.IsNullOrWhiteSpace(marca) ? null : marca.Trim();

    /// <summary>C4: los largos de las columnas del script 19, sobre lo que se va a guardar.</summary>
    public static Result ValidarOriginalYMarca(string? codigoOriginal, string? marca)
    {
        if (codigoOriginal is not null && codigoOriginal.Length > LargoCodigoOriginal)
            return Result.Failure(TipoError.Invalido, $"El código original no puede superar los {LargoCodigoOriginal} caracteres.");
        if (marca is not null && marca.Length > LargoMarca)
            return Result.Failure(TipoError.Invalido, $"La marca no puede superar los {LargoMarca} caracteres.");
        return Result.Success();
    }

    public static Result ValidarUbicacion(string? ubicacionDeposito)
    {
        if (ubicacionDeposito is not null && ubicacionDeposito.Trim().Length > LargoUbicacion)
            return Result.Failure(TipoError.Invalido, $"La ubicación en depósito no puede superar los {LargoUbicacion} caracteres.");

        return Result.Success();
    }

    /// <summary>
    /// Forma de cada código y las dos unicidades dentro de la misma petición: D2 (uno por
    /// proveedor) y la global (la misma clave normalizada, aunque sea de otro proveedor).
    /// </summary>
    public static Result ValidarCodigos(IReadOnlyList<CodigoProveedorRequest> codigos)
    {
        foreach (var codigo in codigos)
        {
            var clave = NormalizacionArticulo.Codigo(codigo.Codigo ?? string.Empty);
            if (clave.Length == 0 || clave.Length > LargoCodigo)
                return Result.Failure(TipoError.Invalido, $"Cada código de proveedor es obligatorio y no puede superar los {LargoCodigo} caracteres.");
            if (codigo.ProveedorId <= 0)
                return Result.Failure(TipoError.Invalido, "Cada código tiene que indicar su proveedor.");
        }

        var repetida = codigos.GroupBy(c => NormalizacionArticulo.Codigo(c.Codigo))
            .FirstOrDefault(g => g.Count() > 1);
        if (repetida is not null)
            return Result.Failure(TipoError.Conflicto, $"El código {repetida.Key} está más de una vez en el artículo.");

        return Result.Success();
    }
}
