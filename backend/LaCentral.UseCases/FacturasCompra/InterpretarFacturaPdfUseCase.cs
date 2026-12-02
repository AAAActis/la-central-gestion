using LaCentral.UseCases.Iva;
using LaCentral.UseCases.Comun;
using LaCentral.UseCases.FacturasCompra.Dtos;
using LaCentral.UseCases.Puertos;

namespace LaCentral.UseCases.FacturasCompra;

/// <summary>
/// HU-FCO-05 (029) · Interpreta el PDF del proveedor y propone la factura para revisar. Solo
/// lee: no guarda nada (CA-003) ni crea artículos (CA-004, RF-011).
/// </summary>
public class InterpretarFacturaPdfUseCase
{
    private const string CargaManual = "Cargá la factura por la vía manual.";

    private readonly ILectorTextoPdf _lector;
    private readonly IProveedorRepositorio _proveedores;
    private readonly IFacturaCompraRepositorio _facturas;
    private readonly AlicuotasIva _alicuotas;

    public InterpretarFacturaPdfUseCase(ILectorTextoPdf lector, IProveedorRepositorio proveedores, IFacturaCompraRepositorio facturas,
        AlicuotasIva alicuotas)
        => (_lector, _proveedores, _facturas, _alicuotas) = (lector, proveedores, facturas, alicuotas);

    /// <param name="nombreArchivo">El nombre con el que se subió: hay layouts que no traen el número en el texto.</param>
    /// <param name="proveedorElegido">El proveedor que el operador eligió a mano, cuando el PDF no trae uno reconocible.</param>
    public async Task<Result<FacturaPdfInterpretada>> EjecutarAsync(
        byte[] archivo, string? nombreArchivo = null, int? proveedorElegido = null, CancellationToken ct = default)
    {
        // CA-002: ni un archivo que no es PDF ni un escaneado se interpretan.
        var texto = _lector.LeerRenglones(archivo);
        if (!texto.IsSuccess)
            return Fallo($"El archivo no es un PDF. {CargaManual}");
        if (texto.Value.Count == 0)
            return Fallo($"El PDF está escaneado, sin texto: el sistema no lo puede leer. {CargaManual}");
        if (LayoutsPdf.Leer(texto.Value, nombreArchivo) is not { } leido)
            return Fallo($"El sistema no reconoce el formato de este comprobante. {CargaManual}");

        // Un proveedor elegido a mano manda: el PDF no trae uno reconocible (Fazio no trae CUIT).
        int? proveedorId = null;
        var porRazonSocial = false;
        if (proveedorElegido is { } elegido)
        {
            if (await _proveedores.ObtenerDetallePorIdAsync(elegido, ct) is not { Activo: true } proveedor)
                return Fallo($"El proveedor {elegido} no existe o está dado de baja.");
            proveedorId = proveedor.Id;
        }
        // Si no, es el dueño de uno de los CUIT del texto (el otro es el de la empresa).
        else
        {
            var cuitConocido = false;
            foreach (var cuit in leido.Cuits)
                if (await _proveedores.ObtenerPorCuitAsync(cuit, ct) is { } dueno)
                {
                    cuitConocido = true;
                    if (dueno.Activo)
                    {
                        proveedorId = dueno.Id;
                        break;
                    }
                }
            // Fix E2 (D-S7-12): sin un CUIT que lo ubique es una compra en negro, así que la razón social del layout
            // solo busca entre los proveedores en negro, nunca para una factura A; la coincidencia tiene que ser
            // única y queda para revisar. Un CUIT de un proveedor dado de baja no se reemplaza por otro.
            if (!cuitConocido && leido.TipoComprobante != "A")
            {
                var coincidencias = (await _proveedores.BuscarActivosEnNegroPorRazonSocialAsync(leido.RazonSocial, 2, ct)).Where(p => p.Activo).ToList();
                if (coincidencias.Count == 1)
                {
                    proveedorId = coincidencias[0].Id;
                    porRazonSocial = true;
                }
            }
        }

        // CA-004: sin proveedor no hay de quién buscar los códigos; ninguna línea se resuelve.
        var articulos = proveedorId is { } id
            ? await _facturas.ObtenerArticulosPorCodigoProveedorAsync(id, leido.Lineas.Select(l => l.CodigoProveedor).Distinct().ToArray(), ct)
            : new Dictionary<string, int>();

        // 058 CA-007: las alícuotas de los artículos, para las líneas cuyo PDF no trae una configurada.
        var ids = articulos.Values.Distinct().ToArray();
        var alicuotas = ids.Length > 0 ? await _facturas.ObtenerAlicuotasIvaAsync(ids, ct) : new Dictionary<int, decimal>();
        // 058 CA-007: la alícuota del PDF, si la trae y está configurada; si no, la del artículo, para revisar.
        var delPdf = leido.Lineas.Select(l => l.AlicuotaIva is { } p && _alicuotas.Admite(p)).ToArray();
        var lineas = leido.Lineas.Select((l, i) =>
        {
            int? articuloId = articulos.TryGetValue(l.CodigoProveedor, out var id) ? id : null;
            return new LineaPdfInterpretada(l.CodigoProveedor, l.Descripcion, articuloId,
                l.Cantidad, l.PrecioUnitario, l.Descuento1, l.Descuento2, l.Descuento3, l.Descuento4,
                delPdf[i] ? l.AlicuotaIva : articuloId is { } a ? alicuotas.GetValueOrDefault(a, AlicuotasIva.General) : null);
        }).ToList();
        // Fix E: la sucursal solo se sugiere si el destinatario nombra una y la base la conoce.
        var sucursal = SucursalDestinataria.Reconocer(leido.Destinatario) is { } codigoSucursal
            ? await _facturas.ObtenerSucursalIdPorCodigoAsync(codigoSucursal, ct)
            : null;
        List<string> revisar = [.. leido.ParaRevisar];
        if (proveedorId is null || porRazonSocial)
            revisar.Add("proveedorId");
        if (sucursal is not null)
            revisar.Add("sucursalSugeridaId");
        revisar.AddRange(lineas.Select((l, i) => (l, i)).Where(x => x.l.AlicuotaIva is not null && !delPdf[x.i]).Select(x => $"lineas[{x.i}].alicuotaIva"));

        return Result<FacturaPdfInterpretada>.Success(new FacturaPdfInterpretada(
            proveedorId, leido.TipoComprobante, leido.Numero, leido.FechaEmision, leido.FechaVencimiento,
            leido.PercepcionIva, leido.PercepcionIibb, leido.PercepcionMunicipal, leido.PercepcionGanancias, lineas, revisar, sucursal));
    }

    private static Result<FacturaPdfInterpretada> Fallo(string error) => Result<FacturaPdfInterpretada>.Failure(TipoError.Invalido, error);
}
