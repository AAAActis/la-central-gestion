using LaCentral.UseCases.Iva;
using LaCentral.UseCases.Articulos;
using LaCentral.UseCases.Comun;
using LaCentral.UseCases.Entidades;
using LaCentral.UseCases.FacturasCompra.Dtos;
using LaCentral.UseCases.Puertos;

namespace LaCentral.UseCases.FacturasCompra;

/// <summary>HU-FCO-01 · Registro manual de factura de compra.</summary>
public class RegistrarFacturaCompraUseCase
{
    // factura_compra.numero es VARCHAR(30).
    private const int LargoMaximoNumero = 30;

    private readonly IFacturaCompraRepositorio _facturas;
    private readonly IProveedorRepositorio _proveedores;
    private readonly IArticuloRepositorio _articulos;
    private readonly IUnidadDeTrabajo _unidadDeTrabajo;
    private readonly IContextoUsuario _contexto;
    private readonly CalcularPreciosArticuloUseCase _calcularPrecios;

    private readonly AlicuotasIva _alicuotas;
    private readonly TimeProvider _reloj;

    public RegistrarFacturaCompraUseCase(
        IFacturaCompraRepositorio facturas,
        IProveedorRepositorio proveedores,
        IArticuloRepositorio articulos,
        IUnidadDeTrabajo unidadDeTrabajo,
        IContextoUsuario contexto,
        CalcularPreciosArticuloUseCase calcularPrecios,
        AlicuotasIva? alicuotas = null,
        TimeProvider? reloj = null)
    {
        _alicuotas = alicuotas ?? AlicuotasIva.PorDefecto;
        _reloj = reloj ?? TimeProvider.System;
        _facturas = facturas;
        _proveedores = proveedores;
        _articulos = articulos;
        _unidadDeTrabajo = unidadDeTrabajo;
        _contexto = contexto;
        _calcularPrecios = calcularPrecios;
    }

    public async Task<Result<RegistrarFacturaCompraResponse>> EjecutarAsync(
        RegistrarFacturaCompraRequest request, CancellationToken ct = default)
    {
        var validacion = ValidarDatos(request);
        if (!validacion.IsSuccess)
            return Fallo(validacion.Tipo, validacion.Error);
        var numero = request.Numero.Trim();
        var lineas = request.Lineas!;
        var tipo = TipoNormalizado(request.TipoComprobante)!;

        var usuarioId = _contexto.UsuarioId;
        if (usuarioId <= 0)
            return Fallo(TipoError.NoAutorizado, "No se pudo determinar el usuario que ejecuta la operación.");

        // CA1: proveedor activo.
        var proveedor = await _proveedores.ObtenerDetallePorIdAsync(request.ProveedorId, ct);
        if (proveedor is null)
            return Fallo(TipoError.Invalido, $"El proveedor {request.ProveedorId} no existe.");
        if (!proveedor.Activo)
            return Fallo(TipoError.Invalido, $"El proveedor {proveedor.RazonSocial} está inactivo: no se le pueden registrar compras.");

        var articulos = await _facturas.ObtenerEstadoArticulosAsync(lineas.Select(l => l.ArticuloId).ToArray(), ct);
        foreach (var linea in lineas)
        {
            if (!articulos.TryGetValue(linea.ArticuloId, out var activo))
                return Fallo(TipoError.Invalido, $"El artículo {linea.ArticuloId} no existe.");
            if (!activo)
                return Fallo(TipoError.Invalido, $"El artículo {linea.ArticuloId} está dado de baja: reactivalo antes de registrarle una compra.");
        }

        // D9: el destino de cada línea tiene que ser una sucursal real.
        var sucursales = await _articulos.ObtenerSucursalesAsync(ct);
        if (lineas.FirstOrDefault(l => !sucursales.Contains(l.SucursalId)) is { } sinDestino)
            return Fallo(TipoError.Invalido, $"La sucursal {sinDestino.SucursalId} de la línea del artículo {sinDestino.ArticuloId} no existe.");
        // HU-FCO-07 CA-008: a Reclamos se llega por transferencia o devolución, nunca por compra.
        var reclamos = await _facturas.ObtenerIdReclamosAsync(ct);
        if (lineas.FirstOrDefault(l => l.SucursalId == reclamos) is { } aReclamos)
            return Fallo(TipoError.Invalido, $"El depósito Reclamos no es destino de una compra: elegí una sucursal para el artículo {aReclamos.ArticuloId}.");

        // CA2: validación previa. Ante dos registros simultáneos decide el índice
        // ux_factura_compra_numero_activa, que el manejador global traduce a 409.
        var existente = await _facturas.ObtenerNumeroActivoAsync(request.ProveedorId, numero, ct);
        if (existente is not null)
            return Fallo(TipoError.Conflicto,
                $"El proveedor {proveedor.RazonSocial} ya tiene la factura {existente.Numero} activa " +
                $"(Id {existente.Id}, emitida el {existente.FechaEmision:dd/MM/yyyy}).");

        var factura = new FacturaCompra
        {
            ProveedorId = request.ProveedorId,
            Numero = numero,
            FechaEmision = request.FechaEmision,
            FechaVencimiento = request.FechaVencimiento,
            FechaImputacion = request.FechaImputacion ?? request.FechaEmision,
            TipoComprobante = tipo,
            PercepcionIva = request.PercepcionIva,
            PercepcionIibb = request.PercepcionIibb,
            PercepcionMunicipal = request.PercepcionMunicipal,
            PercepcionGanancias = request.PercepcionGanancias,
            UsuarioId = usuarioId,
            FechaRegistro = DateTime.UtcNow,
            DesdePdf = request.DesdePdf,
            Lineas = lineas.Select(l => new FacturaCompraDetalle
            {
                AlicuotaIva = l.AlicuotaIva ?? AlicuotasIva.General,
                ArticuloId = l.ArticuloId,
                SucursalId = l.SucursalId,
                Cantidad = l.Cantidad,
                PrecioUnitario = l.PrecioUnitario,
                DescuentoPorcentaje = l.DescuentoPorcentaje,
                Descuento2Porcentaje = l.Descuento2Porcentaje,
                Descuento3Porcentaje = l.Descuento3Porcentaje,
                Descuento4Porcentaje = l.Descuento4Porcentaje,
                CodigoProveedor = string.IsNullOrWhiteSpace(l.CodigoProveedor) ? null : NormalizacionArticulo.Codigo(l.CodigoProveedor)
            }).ToList()
        };

        RegistrarFacturaCompraResponse? registrada = null;
        var resultado = await _unidadDeTrabajo.EjecutarAsync(async token =>
        {
            var escrita = await _facturas.RegistrarConEfectosAsync(factura, token);
            if (!escrita.IsSuccess)
                return escrita;
            registrada = new RegistrarFacturaCompraResponse(escrita.Value);
            // CA5 (HU-ART-05 CA-001): en la MISMA unidad de trabajo, los precios por modalidad
            // de los comprados se recalculan con el costo que se acaba de escribir. Si el
            // recálculo rechaza, la unidad de trabajo descarta también la compra.
            return await _calcularPrecios.EjecutarAsync(
                factura.Lineas.Select(l => l.ArticuloId).ToArray(), factura.FechaRegistro, token);
        }, ct);

        // Si la unidad de trabajo dio éxito, la operación terminó y asignó `registrada`.
        return resultado.IsSuccess
            ? Result<RegistrarFacturaCompraResponse>.Success(registrada!)
            : Fallo(resultado.Tipo, resultado.Error);
    }

    /// <summary>HU-FCO-06 CA-014 y CA-015: los totales de la factura, sin guardar nada.</summary>
    public Result<TotalesFacturaCompra> CalcularTotales(RegistrarFacturaCompraRequest request)
    {
        var validacion = ValidarDatos(request);
        if (!validacion.IsSuccess)
            return Result<TotalesFacturaCompra>.Failure(validacion.Tipo, validacion.Error);

        return Result<TotalesFacturaCompra>.Success(Totales(TipoNormalizado(request.TipoComprobante)!,
            request.Lineas!.Select(l => new FacturaCompraDetalle
            {
                Cantidad = l.Cantidad, PrecioUnitario = l.PrecioUnitario, DescuentoPorcentaje = l.DescuentoPorcentaje,
                Descuento2Porcentaje = l.Descuento2Porcentaje, Descuento3Porcentaje = l.Descuento3Porcentaje,
                Descuento4Porcentaje = l.Descuento4Porcentaje, AlicuotaIva = l.AlicuotaIva ?? AlicuotasIva.General
            }),
            request.PercepcionIva + request.PercepcionIibb + request.PercepcionMunicipal + request.PercepcionGanancias));
    }

    /// <summary>
    /// CA-014/CA-015: neto (cada línea redondeada a centavos), IVA y total. El IVA sale del tipo de
    /// ESTA factura (D-S6-11); 058 CA-004: discriminado por alícuota y sumado; un B no discrimina IVA.
    /// </summary>
    internal static TotalesFacturaCompra Totales(string tipo, IEnumerable<FacturaCompraDetalle> lineas, decimal percepciones)
    {
        var netos = lineas.Select(l => (l.AlicuotaIva, Neto: Math.Round(l.Cantidad * l.CostoUnitario, 2, MidpointRounding.AwayFromZero))).ToArray();
        var neto = netos.Sum(n => n.Neto);
        var alicuotas = tipo == "A" ? AlicuotasIva.Discriminar(netos) : [];
        var iva = alicuotas.Sum(a => a.Iva);
        return new(neto, iva, percepciones, neto + iva + percepciones, alicuotas);
    }

    private static string? TipoNormalizado(string? tipo) => tipo?.Trim().ToUpperInvariant() switch
    {
        "A" => "A",
        "B" => "B",
        _ => null
    };

    private Result ValidarDatos(RegistrarFacturaCompraRequest request)
    {
        if (string.IsNullOrWhiteSpace(request.Numero))
            return Result.Failure(TipoError.Invalido, "El número de factura es obligatorio.");
        if (request.Numero.Trim().Length > LargoMaximoNumero)
            return Result.Failure(TipoError.Invalido, $"El número de factura no puede superar los {LargoMaximoNumero} caracteres.");
        // 054b: factura_compra_detalle.codigo_proveedor es VARCHAR(60).
        if (request.Lineas?.FirstOrDefault(l => l.CodigoProveedor?.Trim().Length > 60) is { } largo)
            return Result.Failure(TipoError.Invalido, $"El código del proveedor de la línea del artículo {largo.ArticuloId} no puede superar los 60 caracteres.");
        // HU-FCO-06 (D-S6-10): el tipo es de la factura. El B lleva 99 en el primer tramo; el A
        // se copia tal cual. El 999 no se usa.
        var tipo = TipoNormalizado(request.TipoComprobante);
        if (tipo is null)
            return Result.Failure(TipoError.Invalido, "El tipo de comprobante es obligatorio: A o B.");
        if (tipo == "B" && request.Numero.Trim().Split('-')[0] != "99")
            return Result.Failure(TipoError.Invalido, "El comprobante B lleva 99 en el primer tramo del número (por ejemplo, 99-00001234).");
        // No se registra una compra todavía no emitida. «Hoy» es el de Argentina: UTC-3, sin horario de verano.
        if (request.FechaEmision > DateOnly.FromDateTime(_reloj.GetUtcNow().UtcDateTime.AddHours(-3)))
            return Result.Failure(TipoError.Invalido, $"La fecha de emisión ({request.FechaEmision:dd/MM/yyyy}) no puede ser posterior a hoy.");
        if (request.FechaVencimiento < request.FechaEmision)
            return Result.Failure(TipoError.Invalido, "El vencimiento no puede ser anterior a la emisión.");
        // CA4/D8: las percepciones se guardan como datos; solo se exige que no sean negativas
        // y que entren en su columna.
        if (request.PercepcionIva < 0 || request.PercepcionIibb < 0 ||
            request.PercepcionMunicipal < 0 || request.PercepcionGanancias < 0)
            return Result.Failure(TipoError.Invalido, "Las percepciones no pueden ser negativas.");
        if (!new[] { request.PercepcionIva, request.PercepcionIibb, request.PercepcionMunicipal, request.PercepcionGanancias }
                .All(p => EntraEnColumna(p, Importe)))
            return Result.Failure(TipoError.Invalido, "Las percepciones admiten hasta 2 decimales y 12 dígitos enteros.");

        // CA3: sin líneas no hay compra.
        if (request.Lineas is null || request.Lineas.Count == 0)
            return Result.Failure(TipoError.Invalido, "La factura tiene que tener al menos una línea de detalle.");
        foreach (var linea in request.Lineas)
        {
            if (linea.Cantidad <= 0)
                return Result.Failure(TipoError.Invalido, $"La cantidad del artículo {linea.ArticuloId} tiene que ser mayor que cero.");
            if (linea.PrecioUnitario < 0)
                return Result.Failure(TipoError.Invalido, $"El precio unitario del artículo {linea.ArticuloId} no puede ser negativo.");
            if (new[] { linea.DescuentoPorcentaje, linea.Descuento2Porcentaje, linea.Descuento3Porcentaje, linea.Descuento4Porcentaje }.Any(d => d < 0 || d > 100))
                return Result.Failure(TipoError.Invalido, $"Los descuentos del artículo {linea.ArticuloId} tienen que estar entre 0 y 100.");
            if (!EntraEnColumna(linea.Cantidad, Cantidad))
                return Result.Failure(TipoError.Invalido, $"La cantidad del artículo {linea.ArticuloId} admite hasta 3 decimales y 9 dígitos enteros.");
            if (!EntraEnColumna(linea.PrecioUnitario, Importe))
                return Result.Failure(TipoError.Invalido, $"El precio unitario del artículo {linea.ArticuloId} admite hasta 2 decimales y 12 dígitos enteros.");
            if (!new[] { linea.DescuentoPorcentaje, linea.Descuento2Porcentaje, linea.Descuento3Porcentaje, linea.Descuento4Porcentaje }.All(d => EntraEnColumna(d, Descuento)))
                return Result.Failure(TipoError.Invalido, $"Los descuentos del artículo {linea.ArticuloId} admiten hasta 2 decimales.");
            // 058 CA-001: solo las alícuotas de la configuración.
            if (linea.AlicuotaIva is { } alicuota && !_alicuotas.Admite(alicuota))
                return Result.Failure(TipoError.Invalido,
                    $"La alícuota de IVA {alicuota:0.##} % del artículo {linea.ArticuloId} no está habilitada ({string.Join(", ", _alicuotas.Porcentajes.Select(p => $"{p:0.##} %"))}).");
        }
        // Una línea por artículo y sucursal: es la clave primaria del detalle (07). El mismo
        // artículo puede ir a dos sucursales en la misma factura (D9).
        if (request.Lineas.GroupBy(l => (l.ArticuloId, l.SucursalId)).FirstOrDefault(g => g.Count() > 1) is { } repetido)
            return Result.Failure(TipoError.Invalido,
                $"El artículo {repetido.Key.ArticuloId} aparece en más de una línea con destino a la sucursal {repetido.Key.SucursalId}.");

        return Result.Success();
    }

    // NUMERIC(precisión, escala) de las columnas: lo que la base no puede guardar tal cual
    // (la redondearía, la rechazaría por un CHECK o por desborde) se rechaza acá como
    // Invalido, en lugar de terminar en un 500.
    private static readonly (int Precision, int Escala) Cantidad = (12, 3);   // detalle y stock
    private static readonly (int Precision, int Escala) Importe = (14, 2);    // precio, percepciones y costo
    private static readonly (int Precision, int Escala) Descuento = (6, 2);

    private static bool EntraEnColumna(decimal valor, (int Precision, int Escala) columna)
    {
        var limite = 1m;
        for (var i = 0; i < columna.Precision - columna.Escala; i++) limite *= 10;
        return valor == Math.Round(valor, columna.Escala) && Math.Abs(valor) < limite;
    }

    private static Result<RegistrarFacturaCompraResponse> Fallo(TipoError tipo, string error) =>
        Result<RegistrarFacturaCompraResponse>.Failure(tipo, error);
}
