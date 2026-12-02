using LaCentral.Api.Pdf;
using LaCentral.UseCases.Comun;
using LaCentral.UseCases.FacturasCompra;
using LaCentral.UseCases.FacturasCompra.Dtos;

namespace LaCentral.Tests.FacturasCompra;

/// <summary>
/// HU-FCO-05 (029) CA-001 y CA-002: el texto de un PDF y su interpretación por layout, sobre
/// PDF sintéticos con datos inventados. Sin base.
/// </summary>
public class LecturaPdfTests
{
    private static IReadOnlyList<string> Renglones(byte[] pdf)
    {
        var leido = new LectorTextoPdf().LeerRenglones(pdf);
        Assert.True(leido.IsSuccess, leido.Error);
        return leido.Value;
    }

    private static ComprobanteLeido Leer(byte[] pdf, string? nombreArchivo = null)
        => LayoutsPdf.Leer(Renglones(pdf), nombreArchivo) ?? throw new Xunit.Sdk.XunitException("El layout no se reconoció.");

    [Fact]
    public void Lector_DevuelveLosRenglonesDeArribaHaciaAbajo_YLasPalabrasDeIzquierdaADerecha()
    {
        var pdf = PdfSintetico.Generar([(300, "derecha"), (20, "izquierda dos")], [(20, "abajo")]);

        Assert.Equal(["izquierda dos derecha", "abajo"], Renglones(pdf));
    }

    [Fact]
    public void Lector_PalabrasDelMismoRenglonConLineasDeBaseApenasDistintas_VanJuntasYDeIzquierdaADerecha()
        => Assert.Equal(["izquierda derecha", "abajo"], Renglones(PdfSintetico.RenglonTorcido()));

    [Fact]
    public void Lector_UnArchivoQueNoEsPdf_Invalido()
    {
        var leido = new LectorTextoPdf().LeerRenglones("no soy un PDF"u8.ToArray());

        Assert.Equal(TipoError.Invalido, leido.Tipo);
    }

    [Fact]
    public void Lector_UnPdfSinTexto_NoDevuelveRenglones()
        => Assert.Empty(Renglones(PdfSintetico.SinTexto()));

    [Fact]
    public void Layouts_UnTextoQueNoEsDeNingunLayoutConocido_Null()
        => Assert.Null(LayoutsPdf.Leer(["Factura de un proveedor nuevo", "Total 10,00"]));

    [Fact]
    public void Etman_LeeLaCabecera_ConLosNumerosEnFormatoEstadounidense()
    {
        var leido = Leer(PdfSintetico.FacturaEtman());

        Assert.Equal([PdfSintetico.CuitProveedor, PdfSintetico.CuitCliente], leido.Cuits);
        Assert.Equal(("A", "0042-00001234"), (leido.TipoComprobante, leido.Numero));
        Assert.Equal((new DateOnly(2027, 2, 3), new DateOnly(2027, 3, 10)), (leido.FechaEmision, leido.FechaVencimiento));
        Assert.Equal((2000.25m, 1000.50m), (leido.PercepcionIva, leido.PercepcionIibb));
        Assert.Null(leido.PercepcionMunicipal);
        Assert.Null(leido.PercepcionGanancias);
        Assert.Equal(["lineas[0].descuento4", "lineas[1].descuento4"], leido.ParaRevisar);
    }

    [Fact]
    public void Etman_ProponeElPagoContadoComoCuartoDescuentoDeCadaLinea_YLoMarcaParaRevisar()
    {
        // D-S6-15: el 5 % de pago contado no viene en las líneas, sale del renglón «Pago Contado 5%».
        var leido = Leer(PdfSintetico.FacturaEtman());

        Assert.All(leido.Lineas, l => Assert.Equal(5m, l.Descuento4));
        Assert.Contains("lineas[0].descuento4", leido.ParaRevisar);
        Assert.Contains("lineas[1].descuento4", leido.ParaRevisar);
    }

    [Fact]
    public void Etman_PagoContadoConDecimales_LoProponeCompleto()
    {
        var renglones = Renglones(PdfSintetico.FacturaEtman())
            .Select(r => r.StartsWith("Pago Contado") ? r.Replace("5%", "2.5%") : r).ToList();

        var leido = LayoutsPdf.Leer(renglones)!;

        Assert.All(leido.Lineas, l => Assert.Equal(2.5m, l.Descuento4));
        Assert.Contains("lineas[0].descuento4", leido.ParaRevisar);
    }

    [Fact]
    public void Etman_SinElRenglonDePagoContado_NoProponeCuartoDescuento()
    {
        var renglones = Renglones(PdfSintetico.FacturaEtman()).Where(r => !r.StartsWith("Pago Contado")).ToList();

        var leido = LayoutsPdf.Leer(renglones)!;

        Assert.All(leido.Lineas, l => Assert.Equal(0m, l.Descuento4));
        Assert.Empty(leido.ParaRevisar);
    }

    [Fact]
    public void Etman_LeeLasLineas_ConSusTresDescuentosEnPositivo_YSaltaLaContinuacionDeLaDescripcion()
    {
        var leido = Leer(PdfSintetico.FacturaEtman());

        Assert.Equal(
            [
                new LineaLeida("AB-100", "PASTILLA FICTICIA DELANTERA MARCAX", 2m, 4000m, 0m, 5m, 20m, 5m),
                new LineaLeida("ZZ9", "FILTRO FICTICIO MARCAY", 1m, 1250.50m, 10m, 0m, 0m, 5m),
            ],
            leido.Lineas);
    }

    [Theory]
    [InlineData("06", "B")]
    [InlineData("01", "A")]
    public void Etman_ElTipoSaleDelCodigoDeComprobante(string codigoAfip, string tipo)
        => Assert.Equal(tipo, Leer(PdfSintetico.FacturaEtman(codigoAfip)).TipoComprobante);

    [Fact]
    public void Etman_UnCodigoDeComprobanteQueNoEsAniB_NoAdivinaElTipo_YLoMarcaParaRevisar()
    {
        var leido = Leer(PdfSintetico.FacturaEtman(codigoAfip: "03"));

        Assert.Null(leido.TipoComprobante);
        Assert.Equal(["tipoComprobante"], leido.ParaRevisar.Where(c => !c.EndsWith(".descuento4")));
    }

    [Fact]
    public void Etman_UnaLineaCuyoTotalNoCierraConSusDescuentos_SeMarcaParaRevisar()
    {
        var leido = Leer(PdfSintetico.FacturaEtman(totalPrimeraLinea: "6,000.00"));

        Assert.Equal(["lineas[0]"], leido.ParaRevisar.Where(c => !c.EndsWith(".descuento4")));
    }

    [Theory]
    [InlineData("", "2,000.25", "percepcionIibb")]
    [InlineData("1,000.50", "", "percepcionIva")]
    [InlineData("1.000,50", "2,000.25", "percepcionIibb")]
    [InlineData("1,000.50", "2.000,25", "percepcionIva")]
    public void Etman_UnaPercepcionDelBloqueQueNoSePuedeLeer_QuedaNull_YSeMarcaParaRevisar(string iibb, string iva, string campo)
    {
        var leido = Leer(PdfSintetico.FacturaEtman(percepcionIibb: iibb, percepcionIva: iva));

        Assert.Null(campo == "percepcionIibb" ? leido.PercepcionIibb : leido.PercepcionIva);
        Assert.Equal([campo], leido.ParaRevisar.Where(c => !c.EndsWith(".descuento4")));
    }

    [Fact]
    public void Expoyer_LeeLaCabecera_SinTomarElCuitDelClienteNiInventarElVencimiento()
    {
        var leido = Leer(PdfSintetico.FacturaExpoyer());

        // El CUIT del cliente viene sin guiones: no se toma. «CUENTA CORRIENTE 35 DIAS» no es una fecha.
        Assert.Equal([PdfSintetico.CuitProveedor], leido.Cuits);
        Assert.Equal(("A", "0012-00001234"), (leido.TipoComprobante, leido.Numero));
        Assert.Equal(new DateOnly(2027, 2, 3), leido.FechaEmision);
        Assert.Null(leido.FechaVencimiento);
        Assert.Null(leido.PercepcionIva);
        Assert.Null(leido.PercepcionIibb);
        Assert.Empty(leido.ParaRevisar);
    }

    [Fact]
    public void Expoyer_LeeLasDosColumnas_ConLosPreciosYaNetos_YLosCodigosConEspacios()
    {
        var leido = Leer(PdfSintetico.FacturaExpoyer());

        Assert.Equal(
            [
                new LineaLeida("AB-100", "PASTILLA FICTICIA", 2m, 1000m, 0m, 0m, 0m),
                new LineaLeida("C 1234 5- F", "BOMBA FICTICIA 6325", 1m, 1250.50m, 0m, 0m, 0m),
                new LineaLeida("ZZ9", "FILTRO FICTICIO", 3m, 100m, 0m, 0m, 0m),
            ],
            leido.Lineas);
    }

    [Theory]
    [InlineData("6", "B")]
    [InlineData("1", "A")]
    public void Expoyer_ElTipoSaleDelCodigoDeComprobante(string codigoAfip, string tipo)
        => Assert.Equal(tipo, Leer(PdfSintetico.FacturaExpoyer(codigoAfip)).TipoComprobante);

    [Fact]
    public void Expoyer_UnCodigoDeComprobanteQueNoEsAniB_NoAdivinaElTipo_YLoMarcaParaRevisar()
    {
        var leido = Leer(PdfSintetico.FacturaExpoyer("3"));

        Assert.Null(leido.TipoComprobante);
        Assert.Equal(["tipoComprobante"], leido.ParaRevisar);
    }

    [Fact]
    public void Expoyer_UnaLineaCuyoTotalNoCierra_SeMarcaParaRevisar()
        => Assert.Equal(["lineas[2]"], Leer(PdfSintetico.FacturaExpoyer(totalTercera: "310.00")).ParaRevisar);

    [Fact]
    public void Expoyer_UnaPercepcionQueElLectorNoSabeLeer_MarcaLasPercepcionesParaRevisar()
    {
        var leido = Leer(PdfSintetico.FacturaExpoyer(percepcion: "Percepcion IIBB Cordoba 35.50"));

        Assert.Null(leido.PercepcionIibb);
        Assert.Equal(["percepcionIva", "percepcionIibb"], leido.ParaRevisar);
    }

    private const string EncabezadoExpoyer = "Cant. Codigo Descripcion P.Unit. Total Cant. Codigo Descripcion P.Unit. Total";

    [Theory]
    [InlineData("1 ZZ FILTRO 1.00 1.00", "ZZ", "FILTRO")]               // un código sin dígitos es el primer token
    [InlineData("2 AB-1 6325 100.00 200.00", "AB-1", "6325")]           // siempre queda una palabra de descripción
    public void Expoyer_ElCodigoEsElPrimerTokenYLosQueSiguenConDigitoOUnaLetra(string renglon, string codigo, string descripcion)
    {
        var leido = LayoutsPdf.Leer([EncabezadoExpoyer, renglon]);

        Assert.NotNull(leido);
        Assert.Equal((codigo, descripcion), (leido.Lineas[0].CodigoProveedor, leido.Lineas[0].Descripcion));
    }

    [Fact]
    public void Expoyer_ConElSignoDeNumeroYLasTildesDelTextoReal()
    {
        // El PDF sintético no puede escribir «º» ni tildes; el texto real del PDF las trae.
        var leido = LayoutsPdf.Leer([
            "FACTURA Nº 0012-00001234",
            "Código Identificatorio del Tipo de Comprobante. Código Nº 6 FECHA: 03/02/2027",
            "Cant. Código Descripción P.Unit. Total Cant. Código Descripción P.Unit. Total",
            "1 AB-1 PASTILLA 1.00 1.00",
        ]);

        Assert.NotNull(leido);
        Assert.Equal(("B", "0012-00001234", new DateOnly(2027, 2, 3)), (leido.TipoComprobante, leido.Numero, leido.FechaEmision));
    }

    [Fact]
    public void Expoyer_SinNumeroNiFecha_LosMarcaParaRevisar()
    {
        var leido = LayoutsPdf.Leer(["Comprobante. Codigo No 1", EncabezadoExpoyer, "1 AB-1 PASTILLA 1.00 1.00"]);

        Assert.NotNull(leido);
        Assert.Equal(("A", null, null), (leido.TipoComprobante, leido.Numero, leido.FechaEmision));
        Assert.Equal(["numero", "fechaEmision"], leido.ParaRevisar);
    }

    [Fact]
    public void Fazio_LeeElPresupuesto_ConLosNumerosEnFormatoArgentino_YElPFinalComoPrecioSinDescuentos()
    {
        var leido = Leer(PdfSintetico.PresupuestoFazio());

        Assert.Equal([PdfSintetico.CuitCliente], leido.Cuits);
        Assert.Equal(new DateOnly(2027, 2, 5), leido.FechaEmision);
        Assert.Null(leido.FechaVencimiento);
        Assert.Null(leido.PercepcionIva);
        // D-S6-17: el costo es el «P. Final», lo que se paga; los descuentos ya están adentro.
        Assert.Equal([new LineaLeida("QQ123", "Campana ficticia", 2m, 5616m, 0m, 0m, 0m)], leido.Lineas);
    }

    [Fact]
    public void Fazio_ElCostoEsElPFinal_AunqueElRecalculoDesdeLaListaDeOtroCentavo()
    {
        // 10.000,01 × 0,72 × 0,78 = 5.616,0056: el proveedor cobra 5.616,01 por unidad.
        var leido = Leer(PdfSintetico.PresupuestoFazio(lista: "10.000,01", final: "5.616,01", total: "11.232,02"));

        Assert.Equal((5616.01m, 0m, 0m, 0m), (leido.Lineas[0].PrecioUnitario, leido.Lineas[0].Descuento1,
            leido.Lineas[0].Descuento2, leido.Lineas[0].Descuento3));
        Assert.DoesNotContain("lineas[0]", leido.ParaRevisar);
    }

    [Fact]
    public void Fazio_SiElPFinalPorLaCantidadNoDaElTotal_LaLineaQuedaParaRevisar()
    {
        var leido = Leer(PdfSintetico.PresupuestoFazio(total: "11.300,00"));

        Assert.Contains("lineas[0]", leido.ParaRevisar);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("factura.pdf")]
    [InlineData("Presupuesto_.pdf")]
    [InlineData("copia_Presupuesto_12345.pdf")]   // el nombre tiene que empezar con «Presupuesto_»
    public void Fazio_SinElNumeroEnElNombreDelArchivo_EsB_YElNumeroQuedaParaRevisar(string? nombreArchivo)
    {
        var leido = Leer(PdfSintetico.PresupuestoFazio(), nombreArchivo);

        // D-S6-13: lo comprado en negro es B; ya no es una suposición que haya que revisar.
        Assert.Equal("B", leido.TipoComprobante);
        Assert.Null(leido.Numero);
        Assert.Equal(["numero"], leido.ParaRevisar);
    }

    [Theory]
    [InlineData("Presupuesto_12345.pdf", "99-12345")]
    [InlineData("presupuesto_00777.PDF", "99-00777")]
    [InlineData("descargas/Presupuesto_4242.pdf", "99-4242")]   // algunos navegadores mandan la ruta
    public void Fazio_ElNumeroSaleDelNombreDelArchivo_ConPrefijo99_YQuedaParaRevisar(string nombreArchivo, string numero)
    {
        var leido = Leer(PdfSintetico.PresupuestoFazio(), nombreArchivo);

        Assert.Equal(("B", numero), (leido.TipoComprobante, leido.Numero));
        Assert.Equal(["numero"], leido.ParaRevisar);
    }

    [Fact]
    public void Fazio_ConMasDeTresDescuentos_TomaIgualElPFinal_SinRevisarLaLinea()
    {
        var leido = Leer(PdfSintetico.PresupuestoFazio(partes: "10+10+10+5"));

        Assert.Equal((5616m, 0m, 0m, 0m), (leido.Lineas[0].PrecioUnitario, leido.Lineas[0].Descuento1,
            leido.Lineas[0].Descuento2, leido.Lineas[0].Descuento3));
        Assert.DoesNotContain("lineas[0]", leido.ParaRevisar);
    }

    [Fact]
    public void FazioA_LeeLaCabecera_SinVencimiento_YConLaPercepcionDeIibb()
    {
        var leido = Leer(PdfSintetico.FacturaAFazio());

        Assert.Equal(("A", "0007-00001234", "Fazio"), (leido.TipoComprobante, leido.Numero, leido.RazonSocial));
        Assert.Equal(new DateOnly(2027, 2, 8), leido.FechaEmision);
        // El vencimiento que trae el texto es el del CAE, no el del pago.
        Assert.Null(leido.FechaVencimiento);
        Assert.Equal(100.50m, leido.PercepcionIibb);
        Assert.Null(leido.PercepcionIva);
        Assert.Null(leido.PercepcionMunicipal);
        Assert.Null(leido.PercepcionGanancias);
        Assert.Empty(leido.ParaRevisar);
    }

    [Fact]
    public void FazioA_LeeLasLineas_ConElPrecioDeListaYLosDescuentos_SinElCuartoDeLaCondicionDeVenta()
    {
        var leido = Leer(PdfSintetico.FacturaAFazio());

        Assert.Equal(
            [
                new LineaLeida("QQ123", "FILTRO FICTICIO UNO", 4m, 1234.56m, 28m, 10m, 5m, AlicuotaIva: 21m),
                new LineaLeida("ZZ 900/B", "JUNTA FICTICIA 2.0D 4XY1", 1m, 10000m, 28m, 10m, 5m, AlicuotaIva: 21m),
                new LineaLeida("AB-100", "BULON FICTICIO", 2m, 200m, 10m, 0m, 0m, AlicuotaIva: 21m),
            ],
            leido.Lineas);
    }

    [Fact]
    public void FazioA_ElUnicoCuitQueSeToma_EsElDelEmisor()
        => Assert.Equal([PdfSintetico.CuitProveedor], Leer(PdfSintetico.FacturaAFazio()).Cuits);

    [Fact]
    public void FazioA_ElDestinatarioEsElBloqueDelCliente_HastaLaCondicionDeVenta()
    {
        var destinatario = Leer(PdfSintetico.FacturaAFazio()).Destinatario;

        Assert.StartsWith("Cliente: CLIENTE DE PRUEBA", destinatario);
        Assert.Contains("CALLE FALSA 123", destinatario);
        Assert.DoesNotContain("Condicion", destinatario);
    }

    [Fact]
    public void FazioA_SinElRenglonDelCliente_NoTomaNingunCuitNiDestinatario()
    {
        var renglones = Renglones(PdfSintetico.FacturaAFazio()).Where(r => !r.StartsWith("Cliente:")).ToList();

        var leido = LayoutsPdf.Leer(renglones)!;

        Assert.Empty(leido.Cuits);
        Assert.Null(leido.Destinatario);
    }

    [Theory]
    [InlineData("6", "B")]
    [InlineData("3", null)]
    public void FazioA_ElTipoSaleDelCodigoDeComprobante_YSiNoEsAniBQuedaParaRevisar(string codigoAfip, string? tipo)
    {
        var leido = Leer(PdfSintetico.FacturaAFazio(codigoAfip));

        Assert.Equal(tipo, leido.TipoComprobante);
        Assert.Equal(tipo is null ? ["tipoComprobante"] : Array.Empty<string>(), leido.ParaRevisar);
    }

    [Fact]
    public void FazioA_SinNumeroNiFechaDeEmision_NoTomaOtraFecha_YLosMarcaParaRevisar()
    {
        var renglones = Renglones(PdfSintetico.FacturaAFazio())
            .Where(r => !r.StartsWith("Factura No") && !r.StartsWith("Fecha: ")).ToList();

        var leido = LayoutsPdf.Leer(renglones)!;

        Assert.Equal((null, null), (leido.Numero, leido.FechaEmision));
        Assert.Equal(["numero", "fechaEmision"], leido.ParaRevisar);
    }

    // Cada caso cambia una sola cosa de la primera línea; el resto del comprobante sigue cerrando.
    [Theory]
    [InlineData("21,00", "28+10+5", "759,99")]     // el cálculo desde la lista no da la columna Neto
    [InlineData("21,00", "28+10+5+2", "760,00")]   // un cuarto descuento del proveedor no tiene dónde ir
    public void FazioA_UnaLineaQueNoSePuedeAfirmar_QuedaParaRevisar(string iva, string dto, string neto)
    {
        var leido = Leer(PdfSintetico.FacturaAFazio(iva: iva, dto: dto, neto: neto));

        Assert.Equal(["lineas[0]"], leido.ParaRevisar);
    }

    // 058 CA-007: la factura A de Fazio trae la alícuota de cada línea; una al 10,5 % ya no se revisa por eso.
    [Fact]
    public void FazioA_UnaLineaAl10_5_SeAfirma_YLlevaSuAlicuota()
    {
        var leido = Leer(PdfSintetico.FacturaAFazio(iva: "10,50"));

        Assert.Equal([10.5m, 21m, 21m], leido.Lineas.Select(l => l.AlicuotaIva));
        Assert.DoesNotContain("lineas[0]", leido.ParaRevisar);
    }

    [Fact]
    public void FazioA_SiUnaLineaNoSeLee_ElSubtotalNoCierra_YTodasQuedanParaRevisar()
    {
        var leido = Leer(PdfSintetico.FacturaAFazio(dtoTercera: ""));

        Assert.Equal(2, leido.Lineas.Count);
        Assert.Equal(["lineas[0]", "lineas[1]"], leido.ParaRevisar);
    }

    [Fact]
    public void FazioA_UnaLineaYaMarcada_NoSeRepiteCuandoElSubtotalNoCierra()
    {
        var leido = Leer(PdfSintetico.FacturaAFazio(iva: "10,50", dtoTercera: ""));

        Assert.Equal(["lineas[0]", "lineas[1]"], leido.ParaRevisar);
    }

    [Fact]
    public void FazioA_SinElCodigoDeComprobante_NoAdivinaElTipo_YLoMarcaParaRevisar()
    {
        var renglones = Renglones(PdfSintetico.FacturaAFazio()).Where(r => !r.StartsWith("Codigo no")).ToList();

        var leido = LayoutsPdf.Leer(renglones)!;

        Assert.Null(leido.TipoComprobante);
        Assert.Equal(["tipoComprobante"], leido.ParaRevisar);
    }

    // Con tres líneas, el redondeo admite hasta 0,02 (medio centavo por línea y el del propio Subtotal).
    [Theory]
    [InlineData("9.556,00", "11.663,26", false)]
    [InlineData("9.556,01", "11.663,27", true)]
    public void FazioA_ElRedondeoDelSubtotal_SeAdmiteHastaMedioCentavoPorLineaMasUno(string subtotal, string total, bool seRevisa)
        => Assert.Equal(seRevisa ? 3 : 0, Leer(PdfSintetico.FacturaAFazio(subtotal: subtotal, total: total)).ParaRevisar.Count);

    [Fact]
    public void FazioA_ElNetoSeRedondeaAlejandoseDeCero_ComoElCostoDelSistema()
    {
        // 200,05 × 0,90 = 180,045: la columna Neto dice 180,05.
        var renglones = Renglones(PdfSintetico.FacturaAFazio())
            .Select(r => r.Replace("200,00 10 180,00 360,00", "200,05 10 180,05 360,09")
                .Replace("9.555,98 2.006,76 100,50 $ 11.663,24", "9.556,07 2.006,76 100,50 $ 11.663,33")).ToList();

        var leido = LayoutsPdf.Leer(renglones)!;

        Assert.Equal(200.05m, leido.Lineas[2].PrecioUnitario);
        Assert.Empty(leido.ParaRevisar);
    }

    [Fact]
    public void FazioA_UnaPercepcionDeIibbEnCero_SeLeeComoCero()
    {
        var leido = Leer(PdfSintetico.FacturaAFazio(iibb: "0,00", total: "11.562,74"));

        Assert.Equal(0m, leido.PercepcionIibb);
        Assert.Empty(leido.ParaRevisar);
    }

    [Fact]
    public void FazioA_SiElPieNoSuma_LasPercepcionesQuedanParaRevisar()
    {
        // Algo del total no está en Subtotal, 21% ni IIBB: puede haber otra percepción.
        var leido = Leer(PdfSintetico.FacturaAFazio(total: "11.700,00"));

        Assert.Equal(100.50m, leido.PercepcionIibb);
        Assert.Equal(["percepcionIva", "percepcionIibb"], leido.ParaRevisar);
    }

    [Fact]
    public void FazioA_ConUnPieQueNoConoce_NoAdivina_YRevisaPercepcionesYLineas()
    {
        var leido = Leer(PdfSintetico.FacturaAFazio(encabezadoPie: "IIBB Perc.IVA"));

        Assert.Equal((null, null), (leido.PercepcionIva, leido.PercepcionIibb));
        Assert.Equal(["percepcionIva", "percepcionIibb", "lineas[0]", "lineas[1]", "lineas[2]"], leido.ParaRevisar);
    }
}
