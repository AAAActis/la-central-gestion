import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { ComponentFixture, TestBed } from '@angular/core/testing';
import { appConfig } from '../../app.config';
import { FacturaCompraResumen } from '../../nucleo/api';
import { SesionActual } from '../../nucleo/sesion';
import { ComprasRegistradas } from './compras-registradas';

/** HU-UI-10 (048) CA-005: al anular una compra se muestra el resultado de la reversión de existencias y precios. */
describe('ComprasRegistradas · HU-UI-10 CA-005 reversión', () => {
  let fixture: ComponentFixture<ComprasRegistradas>;
  let servidor: HttpTestingController;
  const raiz = () => fixture.nativeElement as HTMLElement;

  const factura = (id: number, numero: string, anulada = false): FacturaCompraResumen => ({
    id, proveedorId: 7, proveedor: 'Lubricantes del Sur', numero, tipoComprobante: 'A',
    fechaEmision: '2026-10-01', fechaVencimiento: '2026-10-31', anulada,
  });
  const lineas = {
    id: 5, numero: 'A-5',
    lineas: [
      { articuloId: 100, codigoInterno: 'LC-000100', nombre: 'Arandela', sucursalId: 1, cantidad: 4 },
      { articuloId: 100, codigoInterno: 'LC-000100', nombre: 'Arandela', sucursalId: 2, cantidad: 1 },
      { articuloId: 200, codigoInterno: 'LC-000200', nombre: 'Bulón', sucursalId: 2, cantidad: 2.5 },
    ],
    sucursales: [{ id: 1, nombre: 'Fragueiro' }, { id: 2, nombre: 'San Vicente' }],
  };
  const ficha = (id: number, costo: number | null, lista: number | null) => ({
    id, codigoInterno: `LC-000${id}`, nombre: 'x', activo: true, costoVigente: costo, ultimoProveedorId: null, codigos: [],
    existencias: [], totalExistencias: 0, motivoBaja: null,
    precios: [{ modalidad: 'Lista', base: 'CostoArticulo', porcentaje: 50, precio: lista, calculoManual: false, fechaCalculo: null, usuarioId: null, razonAusencia: null }],
  });

  function iniciar(rol: string) {
    TestBed.configureTestingModule({ imports: [ComprasRegistradas], providers: [...appConfig.providers, provideHttpClientTesting()] });
    TestBed.inject(SesionActual).sesion.set({ token: 't', nombreUsuario: 'u', rol, sucursalId: 1 });
    servidor = TestBed.inject(HttpTestingController);
    fixture = TestBed.createComponent(ComprasRegistradas);
    fixture.detectChanges();
    fixture.componentInstance.buscar();
    servidor.expectOne(r => r.url === '/api/facturas-compra')
      .flush({ items: [factura(5, 'A-5'), factura(6, 'A-6')], total: 2, pagina: 1, tamanoPagina: 20 });
    fixture.detectChanges();
  }

  afterEach(() => servidor.verify());

  const dialogo = () => raiz().querySelector<HTMLDialogElement>('dialog[open]');
  const botonEn = (dentro: ParentNode, texto: string) =>
    Array.from(dentro.querySelectorAll<HTMLButtonElement>('button')).find(b => b.textContent?.includes(texto));
  const reversion = () => raiz().querySelector('[data-reversion]');
  const textos = (selector: string) =>
    Array.from(reversion()?.querySelectorAll(selector) ?? []).map(e => e.textContent!.replace(/\s+/g, ' ').trim());
  /** Cada fila de precios como sus celdas separadas por un espacio. */
  const precios = () => Array.from(reversion()?.querySelectorAll('[data-precios] tbody tr') ?? [])
    .map(tr => Array.from(tr.querySelectorAll('td')).map(td => td.textContent!.replace(/\s+/g, ' ').trim()).join(' '));

  function abrirYAnular(fila: number, motivo = 'Cargada dos veces') {
    botonEn(raiz().querySelectorAll('tbody tr')[fila], 'Anular')!.click();
    fixture.detectChanges();
    const control = Array.from(dialogo()!.querySelectorAll('label')).find(l => l.textContent?.trim() === 'Motivo')!.control as HTMLInputElement;
    control.value = motivo;
    control.dispatchEvent(new Event('input'));
    fixture.detectChanges();
    botonEn(dialogo()!, 'Anular')!.click();
    fixture.detectChanges();
  }

  it('el ADMINISTRADOR ve qué salió del stock, por línea y sucursal, y el costo y la Lista que quedaron de cada artículo', () => {
    iniciar('ADMINISTRADOR');
    abrirYAnular(0);
    // Las líneas se leen al abrir el diálogo, antes de anular.
    servidor.expectOne('/api/facturas-compra/5/destino').flush(lineas);
    servidor.expectOne('/api/facturas-compra/5/anulacion').flush(null);
    servidor.expectOne(r => r.url === '/api/facturas-compra').flush({ items: [factura(5, 'A-5', true)], total: 1, pagina: 1, tamanoPagina: 20 });
    // Una ficha por artículo, no por línea: ya con los precios recalculados.
    servidor.expectOne('/api/articulos/100').flush(ficha(100, 80, 120));
    servidor.expectOne('/api/articulos/200').flush(ficha(200, null, null));
    fixture.detectChanges();

    expect(reversion()?.textContent).toContain('A-5');
    expect(textos('li')).toEqual(['LC-000100 Arandela: −4 en Fragueiro', 'LC-000100 Arandela: −1 en San Vicente', 'LC-000200 Bulón: −2,5 en San Vicente']);
    expect(precios()).toEqual(['LC-000100 Arandela $ 80,00 $ 120,00', 'LC-000200 Bulón sin costo sin precio']);
  });

  it('mientras la ficha no llega dice «Consultando…»; si falla, lo dice en esa fila', () => {
    iniciar('ADMINISTRADOR');
    abrirYAnular(0);
    servidor.expectOne('/api/facturas-compra/5/destino').flush(lineas);
    servidor.expectOne('/api/facturas-compra/5/anulacion').flush(null);
    servidor.expectOne(r => r.url === '/api/facturas-compra').flush({ items: [], total: 0, pagina: 1, tamanoPagina: 20 });
    fixture.detectChanges();
    expect(precios()).toEqual(['LC-000100 Arandela Consultando…', 'LC-000200 Bulón Consultando…']);

    servidor.expectOne('/api/articulos/100').flush({ detail: 'Sin conexión.' }, { status: 500, statusText: 'Error' });
    servidor.expectOne('/api/articulos/200').flush(ficha(200, 10, 15));
    fixture.detectChanges();
    expect(precios()).toEqual(['LC-000100 Arandela Sin conexión.', 'LC-000200 Bulón $ 10,00 $ 15,00']);
  });

  it('a un OPERADOR no se le piden las líneas (`/destino` es de ADMINISTRADOR) y no se muestra reversión', () => {
    iniciar('OPERADOR');
    abrirYAnular(0);
    servidor.expectNone('/api/facturas-compra/5/destino');
    servidor.expectOne('/api/facturas-compra/5/anulacion')
      .flush({ detail: 'Solo un ADMINISTRADOR puede anular.' }, { status: 403, statusText: 'Forbidden' });
    fixture.detectChanges();
    expect(reversion()).toBeNull();
  });

  it('si las líneas no se pudieron leer, la anulación sigue y solo se informa que se anuló', () => {
    iniciar('ADMINISTRADOR');
    abrirYAnular(0);
    servidor.expectOne('/api/facturas-compra/5/destino').flush({ detail: 'x' }, { status: 409, statusText: 'Conflict' });
    servidor.expectOne('/api/facturas-compra/5/anulacion').flush(null);
    servidor.expectOne(r => r.url === '/api/facturas-compra').flush({ items: [], total: 0, pagina: 1, tamanoPagina: 20 });
    fixture.detectChanges();
    expect(raiz().querySelector('[role="status"]')?.textContent).toContain('Factura A-5 anulada.');
    expect(reversion()).toBeNull();
  });

  it('las líneas leídas para otra factura no se muestran como reversión de esta', () => {
    iniciar('ADMINISTRADOR');
    // Abre la A-5, lee sus líneas y cancela.
    botonEn(raiz().querySelectorAll('tbody tr')[0], 'Anular')!.click();
    fixture.detectChanges();
    servidor.expectOne('/api/facturas-compra/5/destino').flush(lineas);
    botonEn(dialogo()!, 'Cancelar')!.click();
    fixture.detectChanges();
    // Anula la A-6 antes de que lleguen sus líneas.
    abrirYAnular(1);
    const pedidoLineas = servidor.expectOne('/api/facturas-compra/6/destino');
    servidor.expectOne('/api/facturas-compra/6/anulacion').flush(null);
    servidor.expectOne(r => r.url === '/api/facturas-compra').flush({ items: [], total: 0, pagina: 1, tamanoPagina: 20 });
    fixture.detectChanges();
    expect(reversion()).withContext('no muestra las líneas de la A-5').toBeNull();
    pedidoLineas.flush({ ...lineas, id: 6, numero: 'A-6' });
    fixture.detectChanges();
    expect(reversion()).withContext('una respuesta tardía no la muestra después').toBeNull();
  });

  it('una búsqueda nueva saca la reversión', () => {
    iniciar('ADMINISTRADOR');
    abrirYAnular(0);
    servidor.expectOne('/api/facturas-compra/5/destino').flush(lineas);
    servidor.expectOne('/api/facturas-compra/5/anulacion').flush(null);
    servidor.expectOne(r => r.url === '/api/facturas-compra').flush({ items: [], total: 0, pagina: 1, tamanoPagina: 20 });
    servidor.expectOne('/api/articulos/100').flush(ficha(100, 80, 120));
    servidor.expectOne('/api/articulos/200').flush(ficha(200, 1, 2));
    fixture.detectChanges();
    expect(reversion()).not.toBeNull();

    fixture.componentInstance.buscar();
    fixture.detectChanges();
    expect(reversion()).toBeNull();
    servidor.expectOne(r => r.url === '/api/facturas-compra').flush({ items: [], total: 0, pagina: 1, tamanoPagina: 20 });
  });
});
