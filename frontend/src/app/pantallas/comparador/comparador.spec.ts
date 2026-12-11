import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { ComponentFixture, TestBed } from '@angular/core/testing';
import { Comparador as DatosComparador, FichaArticulo, FilaComparador } from '../../nucleo/api';
import { Comparador } from './comparador';

/** 050 · HU-UI-12 (con 030, 032, 033, 034 y 054 CA4): el comparador, por el camino real hasta la API. */
describe('Comparador · HU-UI-12 (050)', () => {
  let fixture: ComponentFixture<Comparador>;
  let servidor: HttpTestingController;
  const raiz = () => fixture.nativeElement as HTMLElement;

  const fila = (proveedorId: number, cambios: Partial<FilaComparador> = {}): FilaComparador => ({
    proveedorId, proveedor: `Proveedor ${proveedorId}`, urlReferencia: null, codigo: `C-${proveedorId}`, nombre: 'Bomba',
    marca: 'SKF', precioNeto: 100, precioLista: 200, diferenciaConMasBarato: 0, estadoStock: 'HAY', stock: null,
    urlImagen: null, ultimaLectura: '2026-11-20T10:00:00Z', ultimoComprado: false, ultimaConsultaFallida: false, urlProducto: null,
    ...cambios,
  });

  const ficha = (precioLista: number | null): FichaArticulo => ({
    id: 5, codigoInterno: 'ART-5', nombre: 'Bomba de agua', activo: true, costoVigente: 80, ultimoProveedorId: null, codigos: [],
    existencias: [{ sucursalId: 1, sucursal: 'Casa central', cantidad: 3, ubicacionDeposito: 'A-1' },
      { sucursalId: 2, sucursal: 'Depósito 60', cantidad: 0, ubicacionDeposito: null }],
    totalExistencias: 3, motivoBaja: null,
    precios: [{ modalidad: 'Lista', base: 'CostoArticulo', porcentaje: 50, precio: precioLista, calculoManual: false,
      fechaCalculo: null, usuarioId: null, razonAusencia: precioLista === null ? 'SinConfiguracion' : null }],
  });

  beforeEach(() => {
    TestBed.configureTestingModule({ imports: [Comparador], providers: [provideHttpClient(), provideHttpClientTesting()] });
    servidor = TestBed.inject(HttpTestingController);
    fixture = TestBed.createComponent(Comparador);
    fixture.detectChanges();
  });

  afterEach(() => servidor.verify());

  function elegir(datos: DatosComparador, conPrecio: number | null = 150) {
    fixture.componentInstance.texto = 'bomba';
    raiz().querySelector<HTMLFormElement>('form.filtros')!.dispatchEvent(new Event('submit'));
    servidor.expectOne(r => r.url === '/api/articulos' && r.params.get('texto') === 'bomba').flush({
      articulos: [{ id: 5, codigoInterno: 'ART-5', nombre: 'Bomba de agua', activo: true, codigosProveedor: [] }],
      total: 1, pagina: 1, tamanoPagina: 20, conflictos: [],
    });
    fixture.detectChanges();
    raiz().querySelector<HTMLButtonElement>('button.opcion')!.click();
    servidor.expectOne('/api/articulos/5/comparador').flush(datos);
    servidor.expectOne('/api/articulos/5').flush(ficha(conPrecio));
    fixture.detectChanges();
  }

  const proveedores = () => Array.from(raiz().querySelectorAll('tr.proveedor')).map(tr => Number(tr.getAttribute('data-proveedor')));

  it('CA-001 (050) / CA-002 (030): muestra los proveedores en el orden de la API, el más barato primero', () => {
    elegir({ articuloId: 5, filas: [fila(2, { precioNeto: 90 }), fila(1, { precioNeto: 120, diferenciaConMasBarato: 30 })],
      existenciaPorProveedor: [], mensaje: null });

    expect(proveedores()).toEqual([2, 1]);
    const diferencias = Array.from(raiz().querySelectorAll('td.diferencia')).map(td => td.textContent!.trim());
    expect(diferencias[0]).toBe('El más barato');
    expect(diferencias[1]).toContain('30');
  });

  it('CA-003 (032): señala al último proveedor comprado', () => {
    elegir({ articuloId: 5, filas: [fila(1), fila(2, { ultimoComprado: true })], existenciaPorProveedor: [], mensaje: null });

    const filas = raiz().querySelectorAll('tr.proveedor');
    expect(filas[0].querySelector('.ultimo-comprado')).toBeNull();
    expect(filas[1].querySelector('.ultimo-comprado')).not.toBeNull();
  });

  it('CA-003 (050): si la última consulta a un proveedor falló, lo informa y muestra su último precio con la fecha', () => {
    elegir({ articuloId: 5, filas: [fila(1), fila(2, { ultimaConsultaFallida: true, precioNeto: 130 })], existenciaPorProveedor: [], mensaje: null });

    const filas = raiz().querySelectorAll('tr.proveedor');
    expect(filas[0].querySelector('.consulta-fallida')).toBeNull();
    const aviso = filas[1].querySelector('.consulta-fallida');
    expect(aviso).not.toBeNull();
    expect(aviso!.textContent).toContain('20/11/2026');
    expect(filas[1].textContent).toContain('130');
  });

  it('CA-001 (032): la vista Compra muestra el precio de lista y el bonificado del proveedor', () => {
    elegir({ articuloId: 5, filas: [fila(1, { precioLista: 200, precioNeto: 100 })], existenciaPorProveedor: [], mensaje: null });

    const celdas = Array.from(raiz().querySelectorAll('tr.proveedor td')).map(td => td.textContent!.trim());
    expect(celdas).toContain('200.00');
    expect(celdas.some(c => c.startsWith('100.00'))).toBeTrue();
  });

  it('CA-004 (032): el proveedor que publica un solo precio lo muestra aclarando que no informa bonificado', () => {
    elegir({ articuloId: 5, filas: [fila(1), fila(2, { precioNeto: null, diferenciaConMasBarato: null })], existenciaPorProveedor: [], mensaje: null });

    const filas = raiz().querySelectorAll('tr.proveedor');
    expect(filas[0].querySelector('.sin-bonificado')).toBeNull();
    expect(filas[1].querySelector('.sin-bonificado')).not.toBeNull();
    // Y el único precio que publica se ve en la columna Lista.
    expect(Array.from(filas[1].querySelectorAll('td')).map(td => td.textContent!.trim())).toContain('200.00');
  });

  it('si la API del comparador falla, lo informa en lugar de dejar la pantalla vacía', () => {
    fixture.componentInstance.texto = 'bomba';
    raiz().querySelector<HTMLFormElement>('form.filtros')!.dispatchEvent(new Event('submit'));
    servidor.expectOne(r => r.url === '/api/articulos').flush({
      articulos: [{ id: 5, codigoInterno: 'ART-5', nombre: 'Bomba de agua', activo: true, codigosProveedor: [] }],
      total: 1, pagina: 1, tamanoPagina: 20, conflictos: [],
    });
    fixture.detectChanges();
    raiz().querySelector<HTMLButtonElement>('button.opcion')!.click();
    servidor.expectOne('/api/articulos/5/comparador').flush({ mensaje: 'No se pudo comparar.' }, { status: 500, statusText: 'Error' });
    servidor.match('/api/articulos/5');
    fixture.detectChanges();

    expect(raiz().querySelector('[role="alert"]')).not.toBeNull();
    expect(raiz().querySelector('tr.proveedor')).toBeNull();
  });

  it('una búsqueda vacía no consulta a la API', () => {
    fixture.componentInstance.texto = '   ';
    raiz().querySelector<HTMLFormElement>('form.filtros')!.dispatchEvent(new Event('submit'));

    servidor.expectNone(r => r.url === '/api/articulos');
  });

  it('CA-001/CA-002 (034) y CA-005 (050): ofrece abrir el sitio solo si hay URL, en otra pestaña', () => {
    elegir({ articuloId: 5, filas: [fila(1, { urlReferencia: 'https://sur.example/' }), fila(2)], existenciaPorProveedor: [], mensaje: null });

    const filas = raiz().querySelectorAll('tr.proveedor');
    const enlace = filas[0].querySelector<HTMLAnchorElement>('a.sitio')!;
    expect(enlace.getAttribute('href')).toBe('https://sur.example/');
    expect(enlace.target).toBe('_blank');
    expect(enlace.rel).toContain('noopener');
    expect(filas[1].querySelector('a.sitio')).toBeNull();
  });

  it('CA-004 (034 v1.1): «Abrir sitio» va a la ficha del artículo; sin ella, al sitio del proveedor; sin ninguna, no hay link', () => {
    elegir({
      articuloId: 5, mensaje: null, existenciaPorProveedor: [],
      filas: [
        fila(1, { codigo: 'BS-1', urlReferencia: 'https://sur.example/', urlProducto: 'https://sur.example/p/bs-1' }),
        fila(1, { codigo: 'BS-2', urlReferencia: 'https://sur.example/', urlProducto: 'https://sur.example/p/bs-2' }),
        fila(1, { codigo: 'BS-3', urlReferencia: 'https://sur.example/' }),
        fila(2, { urlProducto: 'https://norte.example/p/9' }),
        fila(3),
      ],
    });

    const href = (i: number) => raiz().querySelectorAll('tr.proveedor')[i].querySelector<HTMLAnchorElement>('a.sitio')?.getAttribute('href') ?? null;
    expect([0, 1, 2, 3, 4].map(href)).toEqual([
      'https://sur.example/p/bs-1', 'https://sur.example/p/bs-2', 'https://sur.example/', 'https://norte.example/p/9', null,
    ]);
    const enlace = raiz().querySelectorAll('tr.proveedor')[0].querySelector<HTMLAnchorElement>('a.sitio')!;
    expect(enlace.target).toBe('_blank');
    expect(enlace.rel).toContain('noopener');
  });

  it('CA4 (054): el stock por proveedor es el que manda la API (el máximo)', () => {
    elegir({ articuloId: 5, filas: [fila(1)], existenciaPorProveedor: [{ proveedorId: 1, estadoStock: 'A_CONFIRMAR', stock: 4 }], mensaje: null });

    expect(raiz().querySelector('.stock-proveedor[data-proveedor="1"]')!.textContent).toContain('A confirmar (4)');
  });

  it('CA-004 (050) / CA-001 y CA-003 (033): la vista Venta muestra el precio estimado y la existencia por sucursal', () => {
    elegir({ articuloId: 5, filas: [fila(1)], existenciaPorProveedor: [], mensaje: null });
    expect(raiz().querySelector('.precio-estimado')).toBeNull();

    raiz().querySelector<HTMLButtonElement>('button.vista-venta')!.click();
    fixture.detectChanges();

    expect(raiz().querySelector('button.vista-venta')!.getAttribute('aria-pressed')).toBe('true');
    expect(raiz().querySelector('button.vista-compra')!.getAttribute('aria-pressed')).toBe('false');
    expect(raiz().querySelector('.precio-estimado')!.textContent).toContain('150');
    expect(raiz().querySelectorAll('tr.existencia').length).toBe(2);
    expect(proveedores()).toEqual([1]);   // junto a los precios de los proveedores
  });

  it('CA-004 (033): sin márgenes, la vista Venta dice que no hay precio estimado', () => {
    elegir({ articuloId: 5, filas: [fila(1)], existenciaPorProveedor: [], mensaje: null }, null);
    raiz().querySelector<HTMLButtonElement>('button.vista-venta')!.click();
    fixture.detectChanges();

    expect(raiz().querySelector('.precio-estimado')).toBeNull();
    expect(raiz().querySelector('.sin-estimado')).not.toBeNull();
  });

  it('CA-004 (030): sin proveedores vinculados muestra el mensaje y no la tabla', () => {
    elegir({ articuloId: 5, filas: [], existenciaPorProveedor: [], mensaje: 'El artículo no tiene filas de catálogo vinculadas de ningún proveedor activo.' });

    expect(raiz().querySelector('[role="status"]')!.textContent).toContain('no tiene filas de catálogo vinculadas');
    expect(raiz().querySelector('tr.proveedor')).toBeNull();
  });

  // Auditoría 04/12 F4: se elige A y enseguida B, y la respuesta de A llega última. Lo que queda es B.
  it('F4 · si se elige otro artículo antes de que responda el primero, quedan los precios del último elegido', () => {
    fixture.componentInstance.texto = 'bomba';
    raiz().querySelector<HTMLFormElement>('form.filtros')!.dispatchEvent(new Event('submit'));
    servidor.expectOne(r => r.url === '/api/articulos').flush({
      articulos: [{ id: 5, codigoInterno: 'ART-5', nombre: 'Bomba de agua', activo: true, codigosProveedor: [] },
        { id: 6, codigoInterno: 'ART-6', nombre: 'Bomba de nafta', activo: true, codigosProveedor: [] }],
      total: 2, pagina: 1, tamanoPagina: 20, conflictos: [],
    });
    fixture.detectChanges();
    const [a, b] = Array.from(raiz().querySelectorAll<HTMLButtonElement>('button.opcion'));
    a.click();
    const comparadorA = servidor.expectOne('/api/articulos/5/comparador');
    const fichaA = servidor.expectOne('/api/articulos/5');
    b.click();

    servidor.expectOne('/api/articulos/6/comparador').flush({ articuloId: 6, filas: [fila(60)], existenciaPorProveedor: [], mensaje: null });
    servidor.expectOne('/api/articulos/6').flush({ ...ficha(600), id: 6, nombre: 'Bomba de nafta' });
    // La respuesta vieja llega tarde (si el pedido sigue vivo).
    if (!comparadorA.cancelled) comparadorA.flush({ articuloId: 5, filas: [fila(50)], existenciaPorProveedor: [], mensaje: null });
    if (!fichaA.cancelled) fichaA.flush(ficha(500));
    fixture.detectChanges();

    expect(proveedores()).toEqual([60]);
    raiz().querySelector<HTMLButtonElement>('button.vista-venta')!.click();
    fixture.detectChanges();
    expect(raiz().querySelector('.precio-estimado')!.textContent).toContain('600');
  });
});
