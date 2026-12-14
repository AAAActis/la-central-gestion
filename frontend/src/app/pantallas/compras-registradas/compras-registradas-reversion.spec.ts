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

  const ok = { items: [], total: 0, pagina: 1, tamanoPagina: 20 };

  /** «Anular» de la fila. Con `lineasDe`, el ADMINISTRADOR recibe primero las líneas (o el error) de `/destino`. */
  function abrir(fila: number, lineasDe?: { id: number; respuesta: object; error?: boolean }) {
    botonEn(raiz().querySelectorAll('table.registros tbody tr')[fila], 'Anular')!.click();
    fixture.detectChanges();
    if (lineasDe) {
      const pedido = servidor.expectOne(`/api/facturas-compra/${lineasDe.id}/destino`);
      if (lineasDe.error) pedido.flush(lineasDe.respuesta, { status: 409, statusText: 'Conflict' });
      else pedido.flush(lineasDe.respuesta);
      fixture.detectChanges();
    }
  }
  function confirmar(motivo = 'Cargada dos veces') {
    const control = Array.from(dialogo()?.querySelectorAll('label') ?? []).find(l => l.textContent?.trim() === 'Motivo')?.control as HTMLInputElement | undefined;
    expect(control).withContext('el diálogo está abierto').toBeDefined();
    if (!control) return;
    control.value = motivo;
    control.dispatchEvent(new Event('input'));
    fixture.detectChanges();
    botonEn(dialogo()!, 'Anular')!.click();
    fixture.detectChanges();
  }

  it('el ADMINISTRADOR ve qué salió del stock, por línea y sucursal, y el costo y la Lista que quedaron de cada artículo', () => {
    iniciar('ADMINISTRADOR');
    // Las líneas se leen al abrir, antes de anular.
    abrir(0, { id: 5, respuesta: lineas });
    confirmar();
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

  // Code-review: si se confirmaba antes de que llegaran las líneas, la reversión no aparecía y nadie decía por qué.
  it('al ADMINISTRADOR el diálogo se abre cuando llegaron las líneas: no se puede anular sin ellas', () => {
    iniciar('ADMINISTRADOR');
    abrir(0);
    expect(dialogo()).withContext('todavía no llegaron las líneas').toBeNull();
    servidor.expectOne('/api/facturas-compra/5/destino').flush(lineas);
    fixture.detectChanges();
    expect(dialogo()).not.toBeNull();
  });

  it('mientras la ficha no llega dice «Consultando…»; si falla, lo dice en esa fila', () => {
    iniciar('ADMINISTRADOR');
    abrir(0, { id: 5, respuesta: lineas });
    confirmar();
    servidor.expectOne('/api/facturas-compra/5/anulacion').flush(null);
    servidor.expectOne(r => r.url === '/api/facturas-compra').flush(ok);
    fixture.detectChanges();
    expect(precios()).toEqual(['LC-000100 Arandela Consultando…', 'LC-000200 Bulón Consultando…']);

    servidor.expectOne('/api/articulos/100').flush({ detail: 'Sin conexión.' }, { status: 500, statusText: 'Error' });
    servidor.expectOne('/api/articulos/200').flush(ficha(200, 10, 15));
    fixture.detectChanges();
    expect(precios()).toEqual(['LC-000100 Arandela Sin conexión.', 'LC-000200 Bulón $ 10,00 $ 15,00']);
  });

  it('a un OPERADOR no se le piden las líneas (`/destino` es de ADMINISTRADOR) y no se muestra reversión', () => {
    iniciar('OPERADOR');
    abrir(0);
    servidor.expectNone('/api/facturas-compra/5/destino');
    confirmar();
    servidor.expectOne('/api/facturas-compra/5/anulacion')
      .flush({ detail: 'Solo un ADMINISTRADOR puede anular.' }, { status: 403, statusText: 'Forbidden' });
    fixture.detectChanges();
    expect(reversion()).toBeNull();
  });

  it('si las líneas no se pudieron leer, se puede anular igual y el aviso dice que no hay detalle de la reversión', () => {
    iniciar('ADMINISTRADOR');
    abrir(0, { id: 5, respuesta: { detail: 'La factura cambió.' }, error: true });
    confirmar();
    servidor.expectOne('/api/facturas-compra/5/anulacion').flush(null);
    servidor.expectOne(r => r.url === '/api/facturas-compra').flush(ok);
    fixture.detectChanges();
    const aviso = raiz().querySelector('[role="status"]')?.textContent ?? '';
    expect(aviso).toContain('Factura A-5 anulada.');
    expect(aviso).toContain('No se pudo leer qué salió del stock: La factura cambió.');
    expect(reversion()).toBeNull();
  });

  // Code-review: el número de compra se repite entre proveedores; la reversión se identifica por la factura.
  it('una ficha tardía de una anulación anterior no pisa los precios de otra factura con el mismo número', () => {
    iniciar('ADMINISTRADOR');
    abrir(0, { id: 5, respuesta: lineas });
    confirmar();
    servidor.expectOne('/api/facturas-compra/5/anulacion').flush(null);
    servidor.expectOne(r => r.url === '/api/facturas-compra')
      .flush({ items: [factura(5, 'A-5', true), factura(6, 'A-5')], total: 2, pagina: 1, tamanoPagina: 20 });
    fixture.detectChanges();
    const tardia = servidor.expectOne('/api/articulos/100');
    servidor.expectOne('/api/articulos/200').flush(ficha(200, 1, 2));

    // Otra factura A-5, de otro proveedor, con el mismo artículo.
    abrir(1, { id: 6, respuesta: { ...lineas, id: 6, lineas: [lineas.lineas[0]] } });
    confirmar();
    servidor.expectOne('/api/facturas-compra/6/anulacion').flush(null);
    servidor.expectOne(r => r.url === '/api/facturas-compra').flush(ok);
    const actual = servidor.match('/api/articulos/100').find(r => !r.cancelled)!;
    if (!tardia.cancelled) tardia.flush(ficha(100, 999, 999));
    fixture.detectChanges();
    expect(precios()).withContext('la respuesta de la anulación anterior no entra').toEqual(['LC-000100 Arandela Consultando…']);
    actual.flush(ficha(100, 80, 120));
    fixture.detectChanges();
    expect(precios()).toEqual(['LC-000100 Arandela $ 80,00 $ 120,00']);
  });

  // Verificador ronda 1 (m13): con la anulación de A en vuelo se cierra el diálogo y se abre la de B. Cuando A termina,
  // su reversión es la de sus propias líneas, no las de B.
  it('si se abre otra anulación mientras la anterior sigue en vuelo, cada reversión muestra sus propias líneas', () => {
    iniciar('ADMINISTRADOR');
    abrir(0, { id: 5, respuesta: lineas });
    confirmar();
    const anulacionA = servidor.expectOne('/api/facturas-compra/5/anulacion');
    botonEn(dialogo()!, 'Cancelar')!.click();
    fixture.detectChanges();
    abrir(1, { id: 6, respuesta: { id: 6, numero: 'A-6', lineas: [{ articuloId: 300, codigoInterno: 'LC-000300', nombre: 'Tuerca', sucursalId: 1, cantidad: 9 }], sucursales: lineas.sucursales } });

    anulacionA.flush(null);
    servidor.expectOne(r => r.url === '/api/facturas-compra').flush(ok);
    servidor.match(r => r.url.startsWith('/api/articulos/')).forEach(r => r.flush(ficha(Number(r.request.url.split('/').pop()), 1, 2)));
    fixture.detectChanges();

    expect(reversion()?.textContent).toContain('A-5');
    expect(textos('li')).toEqual(['LC-000100 Arandela: −4 en Fragueiro', 'LC-000100 Arandela: −1 en San Vicente', 'LC-000200 Bulón: −2,5 en San Vicente']);
  });

  // Verificador ronda 2 (c5): el aviso usa el error de lectura de ESTA anulación, no el de la que se abrió después.
  it('si fallaron las líneas de A y con A en vuelo se abre B, el aviso de A sigue diciendo que no se pudieron leer', () => {
    iniciar('ADMINISTRADOR');
    abrir(0, { id: 5, respuesta: { detail: 'La factura cambió.' }, error: true });
    confirmar();
    const anulacionA = servidor.expectOne('/api/facturas-compra/5/anulacion');
    botonEn(dialogo()!, 'Cancelar')!.click();
    fixture.detectChanges();
    abrir(1, { id: 6, respuesta: { ...lineas, id: 6, numero: 'A-6' } });

    anulacionA.flush(null);
    servidor.expectOne(r => r.url === '/api/facturas-compra').flush(ok);
    fixture.detectChanges();
    expect(raiz().querySelector('[role="status"]')?.textContent).toContain('Factura A-5 anulada. No se pudo leer qué salió del stock: La factura cambió.');
    expect(reversion()).toBeNull();
  });

  it('una búsqueda nueva saca la reversión', () => {
    iniciar('ADMINISTRADOR');
    abrir(0, { id: 5, respuesta: lineas });
    confirmar();
    servidor.expectOne('/api/facturas-compra/5/anulacion').flush(null);
    servidor.expectOne(r => r.url === '/api/facturas-compra').flush(ok);
    servidor.expectOne('/api/articulos/100').flush(ficha(100, 80, 120));
    servidor.expectOne('/api/articulos/200').flush(ficha(200, 1, 2));
    fixture.detectChanges();
    expect(reversion()).not.toBeNull();

    fixture.componentInstance.buscar();
    fixture.detectChanges();
    expect(reversion()).toBeNull();
    servidor.expectOne(r => r.url === '/api/facturas-compra').flush(ok);
  });
});
