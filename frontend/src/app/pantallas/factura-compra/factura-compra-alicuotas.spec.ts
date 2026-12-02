import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { ComponentFixture, TestBed, fakeAsync, tick } from '@angular/core/testing';
import { appConfig } from '../../app.config';
import { FacturaPdfInterpretada } from '../../nucleo/api';
import { SesionActual } from '../../nucleo/sesion';
import { FacturaCompra } from './factura-compra';

/** 058 · la alícuota de IVA por línea (D-S7-02, D-S7-29). Datos inventados. */
describe('FacturaCompra · 058 · alícuotas de IVA', () => {
  let fixture: ComponentFixture<FacturaCompra>;
  let servidor: HttpTestingController;
  let c: FacturaCompra;
  const raiz = () => fixture.nativeElement as HTMLElement;

  const proveedor = { id: 7, codigo: 'P7', razonSocial: 'Proveedor P7', cuit: null, urlReferencia: null, activo: true, tipoComprobanteHabitual: 'A' };
  const articulo = (id: number) => ({ id, codigoInterno: `A${id}`, nombre: `Artículo ${id}`, activo: true, codigosProveedor: [] });
  const ficha = (id: number, alicuotaIva?: number) => ({
    id, codigoInterno: `A${id}`, nombre: `Artículo ${id}`, activo: true, costoVigente: null, precios: [], codigos: [], alicuotaIva,
    existencias: [{ sucursalId: 1, sucursal: 'Fragueiro', cantidad: 0 }],
  });

  beforeEach(() => {
    TestBed.configureTestingModule({ imports: [FacturaCompra], providers: [...appConfig.providers, provideHttpClientTesting()] });
    TestBed.inject(SesionActual).sesion.set({ token: 't', nombreUsuario: 'u', rol: 'OPERADOR', sucursalId: 1 });
    servidor = TestBed.inject(HttpTestingController);
    fixture = TestBed.createComponent(FacturaCompra);
    c = fixture.componentInstance;
    fixture.detectChanges();
    // CA-001: las que se ofrecen salen de la configuración, no del código.
    servidor.expectOne('/api/iva/alicuotas').flush([27, 21, 10.5]);
    fixture.detectChanges();
  });

  afterEach(() => {
    servidor.match('/api/iva/alicuotas');
    servidor.verify();
  });

  function agregar(id: number, alicuota?: number) {
    c.textoArticulo = `A${id}`;
    c.enterArticulo();
    servidor.expectOne(r => r.url === '/api/articulos').flush({ articulos: [articulo(id)], total: 1, pagina: 1, tamanoPagina: 10, conflictos: [] });
    servidor.expectOne(`/api/articulos/${id}`).flush(ficha(id, alicuota));
    fixture.detectChanges();
  }

  const desplegable = (i: number) =>
    raiz().querySelectorAll('table.lineas tbody tr')[i]?.querySelector('select[aria-label="Alícuota de IVA"]') as HTMLSelectElement;

  // ngModel escribe en el ciclo siguiente.
  function estable() {
    fixture.detectChanges();
    tick();
    fixture.detectChanges();
  }

  it('CA-001 y CA-003: cada línea ofrece las alícuotas configuradas y propone la del artículo', fakeAsync(() => {
    agregar(10, 10.5);
    agregar(11);
    estable();

    expect(Array.from(desplegable(0).options).map(o => o.textContent!.trim())).toEqual(['27 %', '21 %', '10,5 %']);
    expect(desplegable(0).selectedOptions[0].textContent!.trim()).toBe('10,5 %');
    // Sin dato en la ficha, 21 % (D-S7-29).
    expect(desplegable(1).selectedOptions[0].textContent!.trim()).toBe('21 %');
  }));

  it('CA-003: una alícuota que no está entre las configuradas no se pierde: la línea la sigue ofreciendo', fakeAsync(() => {
    agregar(12, 5);
    estable();

    expect(Array.from(desplegable(0).options).map(o => o.textContent!.trim())).toEqual(['27 %', '21 %', '10,5 %', '5 %']);
    expect(desplegable(0).selectedOptions[0].textContent!.trim()).toBe('5 %');
  }));

  it('CA-003: la alícuota elegida en la línea viaja al cálculo y al registro', fakeAsync(() => {
    agregar(10, 10.5);
    estable();
    desplegable(0).value = desplegable(0).options[0].value;
    desplegable(0).dispatchEvent(new Event('change'));
    estable();
    c.proveedor.set(proveedor as never);
    c.numero = '0001-00000001';
    c.cambiarTipo('A');
    c.fechaEmision = '2026-11-30';
    c.lineas[0].cantidad = 1;
    c.lineas[0].precioUnitario = 100;

    c.registrar();

    const pedido = servidor.expectOne('/api/facturas-compra/calculo');
    expect(pedido.request.body.lineas.map((l: { alicuotaIva: number }) => l.alicuotaIva)).toEqual([27]);
    pedido.flush({ neto: 100, iva: 27, percepciones: 0, total: 127, alicuotas: [{ alicuota: 27, neto: 100, iva: 27 }] });
  }));

  it('CA-004: el total discrimina el IVA por alícuota', fakeAsync(() => {
    agregar(10, 10.5);
    estable();
    c.totales.set({
      neto: 400, iva: 73.5, percepciones: 0, total: 473.5,
      alicuotas: [{ alicuota: 21, neto: 300, iva: 63 }, { alicuota: 10.5, neto: 100, iva: 10.5 }],
    });
    fixture.detectChanges();

    const filas = Array.from(raiz().querySelectorAll('[data-totales] tr')).map(f => f.textContent!.replace(/\s+/g, ' ').trim());
    expect(filas.some(f => f.includes('IVA 21 %') && f.includes('63,00'))).toBeTrue();
    expect(filas.some(f => f.includes('IVA 10,5 %') && f.includes('10,50'))).toBeTrue();
  }));

  it('CA-007: la alícuota que propone el PDF queda marcada para revisar', fakeAsync(() => {
    const leida: FacturaPdfInterpretada = {
      proveedorId: null, tipoComprobante: 'A', numero: null, fechaEmision: null, fechaVencimiento: null,
      percepcionIva: null, percepcionIibb: null, percepcionMunicipal: null, percepcionGanancias: null,
      lineas: [{ codigoProveedor: 'AB-1', descripcion: 'x', articuloId: 50, cantidad: 1, precioUnitario: 10,
        descuentoPorcentaje: 0, descuento2Porcentaje: 0, descuento3Porcentaje: 0, descuento4Porcentaje: 0, alicuotaIva: 10.5 }],
      paraRevisar: ['lineas[0].alicuotaIva'],
    };
    c.cargarPdf(new File(['%PDF-1.7'], 'f.pdf', { type: 'application/pdf' }));
    servidor.expectOne('/api/facturas-compra/pdf').flush(leida);
    servidor.expectOne('/api/articulos/50').flush(ficha(50, 21));
    estable();

    expect(desplegable(0).selectedOptions[0].textContent!.trim()).toBe('10,5 %');
    expect(desplegable(0).getAttribute('aria-invalid')).toBe('true');
    expect(desplegable(0).closest('td')!.querySelector('.etiqueta.revisar')).not.toBeNull();
  }));
});
