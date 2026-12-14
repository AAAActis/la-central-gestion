using LaCentral.UseCases.Comun;
using LaCentral.UseCases.Entidades;
using LaCentral.UseCases.FacturasVenta.Dtos;
using LaCentral.UseCases.Puertos;

namespace LaCentral.UseCases.FacturasVenta;

/// <summary>HU-FVE-01 · Registro de factura de venta, con el descuento de stock de HU-STK-03.</summary>
public class RegistrarFacturaVentaUseCase
{
    private readonly IFacturaVentaRepositorio _facturas;
    private readonly IClienteRepositorio _clientes;
    private readonly IUnidadDeTrabajo _unidadDeTrabajo;
    private readonly IContextoUsuario _contexto;
    private readonly TimeProvider _reloj;

    public RegistrarFacturaVentaUseCase(
        IFacturaVentaRepositorio facturas,
        IClienteRepositorio clientes,
        IUnidadDeTrabajo unidadDeTrabajo,
        IContextoUsuario contexto,
        TimeProvider? reloj = null)
    {
        _facturas = facturas;
        _clientes = clientes;
        _unidadDeTrabajo = unidadDeTrabajo;
        _contexto = contexto;
        _reloj = reloj ?? TimeProvider.System;
    }

    public async Task<Result<RegistrarFacturaVentaResponse>> EjecutarAsync(
        RegistrarFacturaVentaRequest request, CancellationToken ct = default)
    {
        var validacion = ValidarDatos(request);
        if (!validacion.IsSuccess)
            return Fallo(validacion.Tipo, validacion.Error);
        var numero = request.Numero!.Trim();
        var lineas = request.Lineas!;

        var usuarioId = _contexto.UsuarioId;
        if (usuarioId <= 0)
            return Fallo(TipoError.NoAutorizado, "No se pudo determinar el usuario que ejecuta la operación.");

        // Precondición: el cliente existe y está activo.
        var cliente = await _clientes.ObtenerDetallePorIdAsync(request.ClienteId, ct);
        if (cliente is null)
            return Fallo(TipoError.Invalido, $"El cliente {request.ClienteId} no existe.");
        if (!cliente.Activo)
            return Fallo(TipoError.Invalido, $"El cliente {cliente.RazonSocial} está dado de baja: no se le pueden registrar ventas.");

        // HU-STK-03 CA-005: la ubicación de salida es una sucursal real, nunca el depósito Reclamos.
        var salidas = await _facturas.ObtenerSucursalesDeSalidaAsync(ct);
        if (!salidas.Contains(request.SucursalId!.Value))
            return Fallo(TipoError.Invalido, $"La sucursal {request.SucursalId} no es una ubicación de salida válida.");

        // CA-004: solo artículos que existen y están activos.
        var articulos = await _facturas.ObtenerEstadoArticulosAsync(lineas.Select(l => l.ArticuloId).ToArray(), ct);
        foreach (var linea in lineas)
        {
            if (!articulos.TryGetValue(linea.ArticuloId, out var activo))
                return Fallo(TipoError.Invalido, $"El artículo {linea.ArticuloId} no existe.");
            if (!activo)
                return Fallo(TipoError.Invalido, $"El artículo {linea.ArticuloId} está dado de baja: no se puede vender.");
        }

        // CA-003: validación previa. Ante dos altas simultáneas decide ux_factura_venta_numero_activa,
        // que el manejador global traduce a 409.
        var existente = await _facturas.ObtenerNumeroActivoAsync(numero, ct);
        if (existente is not null)
            return Fallo(TipoError.Conflicto,
                $"Ya hay una factura de venta activa con el número {existente.Numero} " +
                $"(Id {existente.Id}, del {existente.Fecha:dd/MM/yyyy}).");

        var factura = new FacturaVenta
        {
            ClienteId = request.ClienteId,
            Numero = numero,
            Fecha = request.Fecha!.Value,
            SucursalId = request.SucursalId.Value,
            MedioCobro = MedioNormalizado(request.MedioCobro)!,
            OrdenCompra = Opcional(request.OrdenCompra),
            Movil = Opcional(request.Movil),
            ConComprobanteFiscal = request.ConComprobanteFiscal,
            UsuarioId = usuarioId,
            FechaRegistro = _reloj.GetUtcNow().UtcDateTime,
            Lineas = lineas.Select(l => new FacturaVentaDetalle
            {
                ArticuloId = l.ArticuloId, Cantidad = l.Cantidad, PrecioUnitario = l.PrecioUnitario
            }).ToList()
        };

        var id = 0;
        var resultado = await _unidadDeTrabajo.EjecutarAsync(async token =>
        {
            var escrita = await _facturas.RegistrarConEfectosAsync(factura, token);
            if (!escrita.IsSuccess)
                return escrita;
            id = escrita.Value;
            return Result.Success();
        }, ct);

        return resultado.IsSuccess
            ? Result<RegistrarFacturaVentaResponse>.Success(new RegistrarFacturaVentaResponse(id, factura.Total))
            : Fallo(resultado.Tipo, resultado.Error);
    }

    private Result ValidarDatos(RegistrarFacturaVentaRequest request)
    {
        if (string.IsNullOrWhiteSpace(request.Numero))
            return Result.Failure(TipoError.Invalido, "El número de factura es obligatorio.");
        if (request.Numero.Trim().Length > LargoNumero)
            return Result.Failure(TipoError.Invalido, $"El número de factura no puede superar los {LargoNumero} caracteres.");
        if (request.Fecha is not { } fecha)
            return Result.Failure(TipoError.Invalido, "La fecha de la factura es obligatoria.");
        // No se registra una venta con fecha futura. «Hoy» es el de Argentina: UTC-3, sin horario de verano.
        if (fecha > DateOnly.FromDateTime(_reloj.GetUtcNow().UtcDateTime.AddHours(-3)))
            return Result.Failure(TipoError.Invalido, $"La fecha de la factura ({fecha:dd/MM/yyyy}) no puede ser posterior a hoy.");
        // HU-STK-03 CA-005: sin ubicación de salida no se confirma.
        if (request.SucursalId is null)
            return Result.Failure(TipoError.Invalido, "Elegí la ubicación de salida: es la sucursal de donde baja el stock.");
        if (MedioNormalizado(request.MedioCobro) is null)
            return Result.Failure(TipoError.Invalido,
                $"El medio de cobro es obligatorio y tiene que ser uno de: {string.Join(", ", MediosCobro.Validos)}.");
        if (Opcional(request.OrdenCompra)?.Length > LargoReferencia)
            return Result.Failure(TipoError.Invalido, $"La orden de compra no puede superar los {LargoReferencia} caracteres.");
        if (Opcional(request.Movil)?.Length > LargoReferencia)
            return Result.Failure(TipoError.Invalido, $"El móvil no puede superar los {LargoReferencia} caracteres.");

        // CA-002: sin líneas no hay venta.
        if (request.Lineas is null || request.Lineas.Count == 0)
            return Result.Failure(TipoError.Invalido, "La factura tiene que tener al menos un artículo.");
        // Un `null` en la lista del JSON llega como línea null: es un dato inválido, no un 500.
        if (request.Lineas.Any(l => l is null))
            return Result.Failure(TipoError.Invalido, "La factura tiene una línea vacía: sacala o completala.");
        foreach (var linea in request.Lineas)
        {
            if (linea.Cantidad <= 0)
                return Result.Failure(TipoError.Invalido, $"La cantidad del artículo {linea.ArticuloId} tiene que ser mayor que cero.");
            if (linea.PrecioUnitario < 0)
                return Result.Failure(TipoError.Invalido, $"El precio unitario del artículo {linea.ArticuloId} no puede ser negativo.");
            if (!EntraEnColumna(linea.Cantidad, Cantidad))
                return Result.Failure(TipoError.Invalido, $"La cantidad del artículo {linea.ArticuloId} admite hasta 3 decimales y 9 dígitos enteros.");
            if (!EntraEnColumna(linea.PrecioUnitario, Importe))
                return Result.Failure(TipoError.Invalido, $"El precio unitario del artículo {linea.ArticuloId} admite hasta 2 decimales y 12 dígitos enteros.");
        }
        // Un artículo una sola vez: es la clave primaria de factura_venta_detalle.
        if (request.Lineas.GroupBy(l => l.ArticuloId).FirstOrDefault(g => g.Count() > 1) is { } repetido)
            return Result.Failure(TipoError.Invalido,
                $"El artículo {repetido.Key} aparece en más de una línea: juntá las cantidades en una sola.");

        return Result.Success();
    }

    // factura_venta.numero es VARCHAR(30); orden_compra y movil, VARCHAR(40).
    private const int LargoNumero = 30;
    private const int LargoReferencia = 40;

    // NUMERIC(precisión, escala) de las columnas: lo que la base no puede guardar tal cual se rechaza
    // acá como Invalido, en lugar de terminar en un 500.
    private static readonly (int Precision, int Escala) Cantidad = (12, 3);
    private static readonly (int Precision, int Escala) Importe = (14, 2);

    private static bool EntraEnColumna(decimal valor, (int Precision, int Escala) columna)
    {
        var limite = 1m;
        for (var i = 0; i < columna.Precision - columna.Escala; i++) limite *= 10;
        return valor == Math.Round(valor, columna.Escala) && Math.Abs(valor) < limite;
    }

    private static string? MedioNormalizado(string? medio)
    {
        var normalizado = medio?.Trim().ToUpperInvariant();
        return normalizado is not null && MediosCobro.Validos.Contains(normalizado) ? normalizado : null;
    }

    private static string? Opcional(string? texto) => string.IsNullOrWhiteSpace(texto) ? null : texto.Trim();

    private static Result<RegistrarFacturaVentaResponse> Fallo(TipoError tipo, string error) =>
        Result<RegistrarFacturaVentaResponse>.Failure(tipo, error);
}
