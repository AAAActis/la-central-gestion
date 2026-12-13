import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { ComponentFixture, TestBed } from '@angular/core/testing';
import { appConfig } from '../../app.config';
import { ArticuloResultado } from '../../nucleo/api';
import { SesionActual } from '../../nucleo/sesion';
import { Transferencias } from './transferencias';

/** HU-UI-09 (047) · Transferencia de stock entre ubicaciones, por el camino real hasta la API (020). */
describe('Transferencias · HU-UI-09', () => {
  let fixture: ComponentFixture<Transferencias>;
  let c: Transferencias;
  let servidor: HttpTestingController;
  const raiz = () => fixture.nativeElement as HTMLElement;

  const articulo = (id: number, codigo: string): ArticuloResultado =>
    ({ id, codigoInterno: codigo, nombre: `Artículo ${id}`, activo: true, codigosProveedor: [] });
  const pagina = (...articulos: ArticuloResultado[]) => ({ articulos, total: articulos.length, pagina: 1, tamanoPagina: 10, conflictos: [] });
  /** Fragueiro (1), San Vicente (2) y Reclamos (9). */
  const ficha = (id: number, fragueiro: number, sanVicente: number, reclamos = 0) => ({
    id, codigoInterno: `LC-${id}`, nombre: `Artículo ${id}`, activo: true, costoVigente: 100, ultimoProveedorId: null, codigos: [],
    existencias: [
      { sucursalId: 1, sucursal: 'Fragueiro', cantidad: fragueiro, ubicacionDeposito: null },
      { sucursalId: 2, sucursal: 'San Vicente', cantidad: sanVicente, ubicacionDeposito: null },
      { sucursalId: 9, sucursal: 'Reclamos', cantidad: reclamos, ubicacionDeposito: null, esReclamos: true },
    ],
    totalExistencias: fragueiro + sanVicente + reclamos, precios: [], motivoBaja: null,
  });

  beforeEach(() => {
    TestBed.configureTestingModule({ imports: [Transferencias], providers: [...appConfig.providers, provideHttpClientTesting()] });
    TestBed.inject(SesionActual).sesion.set({ token: 't', nombreUsuario: 'u', rol: 'OPERADOR', sucursalId: 2 });
    servidor = TestBed.inject(HttpTestingController);
    fixture = TestBed.createComponent(Transferencias);
    c = fixture.componentInstance;
    fixture.detectChanges();
  });

  afterEach(() => servidor.verify());

  const transferir = () => raiz().querySelector<HTMLButtonElement>('[data-transferir]')!;
  const filas = () => Array.from(raiz().querySelectorAll<HTMLTableRowElement>('[data-lineas] tbody tr'))
    .filter(tr => tr.querySelector('[data-total]'));
  const celdas = (tr: HTMLTableRowElement) => Array.from(tr.querySelectorAll('td')).map(td => td.textContent!.trim());
  const campo = (etiqueta: string) =>
    Array.from(raiz().querySelectorAll('label')).find(l => l.textContent?.trim().startsWith(etiqueta))?.control as HTMLInputElement | HTMLSelectElement | undefined;

  /** Enter sobre el código exacto: agrega la línea y trae su ficha. */
  async function agregar(id: number, f: ReturnType<typeof ficha>) {
    c.textoArticulo = `LC-${id}`;
    c.enterArticulo();
    servidor.expectOne(r => r.url === '/api/articulos' && r.params.get('texto') === `LC-${id}`).flush(pagina(articulo(id, `LC-${id}`)));
    servidor.expectOne(`/api/articulos/${id}`).flush(f);
    fixture.detectChanges();
    await fixture.whenStable();
    fixture.detectChanges();
  }
  async function cantidad(i: number, valor: number) {
    const input = raiz().querySelector<HTMLInputElement>(`input[aria-label="Cantidad de ${c.lineas[i].articulo.codigoInterno}"]`);
    expect(input).withContext('el campo de cantidad').not.toBeNull();
    if (!input) return;
    input.value = String(valor);
    input.dispatchEvent(new Event('input'));
    fixture.detectChanges();
    await fixture.whenStable();
    fixture.detectChanges();
  }
  async function elegir(etiqueta: string, nombre: string) {
    const select = campo(etiqueta) as HTMLSelectElement | undefined;
    expect(select).withContext(`el selector ${etiqueta}`).toBeDefined();
    if (!select) return;
    select.value = Array.from(select.options).find(o => o.textContent?.trim() === nombre)!.value;
    select.dispatchEvent(new Event('change'));
    fixture.detectChanges();
    await fixture.whenStable();
    fixture.detectChanges();
  }

  it('CA-001: cada artículo muestra su existencia en cada ubicación por separado, más el total', async () => {
    await agregar(10, ficha(10, 5, 3.5, 1));

    expect(Array.from(raiz().querySelectorAll('[data-lineas] thead th')).map(th => th.textContent!.trim()))
      .toEqual(['Artículo', 'Fragueiro', 'San Vicente', 'Reclamos', 'Total', 'A trasladar', '']);
    expect(celdas(filas()[0]).slice(0, 5)).toEqual(['LC-10 Artículo 10', '5', '3,5', '1', '9,5']);
  });

  it('CA-002: una existencia negativa se muestra, marcada, sin ocultarla; las demás no se marcan', async () => {
    await agregar(10, ficha(10, -2, 3));

    const fila = filas()[0];
    const fragueiro = fila.querySelector('[data-existencia="1"]')!;
    const sanVicente = fila.querySelector('[data-existencia="2"]')!;
    expect(fragueiro.textContent!.trim()).toBe('-2');
    expect(fragueiro.classList).toContain('error');
    expect(sanVicente.classList).not.toContain('error');
    expect(fila.querySelector('[data-total]')!.classList).not.toContain('error');
  });

  it('CA-002: un total negativo también se marca', async () => {
    await agregar(10, ficha(10, -5, 3));
    expect(filas()[0].querySelector('[data-total]')!.classList).toContain('error');
  });

  it('el origen arranca en la sucursal de la sesión y el destino en la primera otra; Reclamos es una ubicación posible', async () => {
    await agregar(10, ficha(10, 5, 5));
    expect((campo('Origen') as HTMLSelectElement).selectedOptions[0].textContent!.trim()).toBe('San Vicente');
    expect((campo('Destino') as HTMLSelectElement).selectedOptions[0].textContent!.trim()).toBe('Fragueiro');
    expect(Array.from((campo('Destino') as HTMLSelectElement).options).map(o => o.textContent!.trim())).toEqual(['Fragueiro', 'San Vicente', 'Reclamos']);
  });

  it('transfiere: manda origen, destino, líneas y observaciones, y confirma con el número', async () => {
    await agregar(10, ficha(10, 1, 5));
    await agregar(20, ficha(20, 0, 2));
    await cantidad(0, 3);
    await cantidad(1, 2);
    const observaciones = campo('Observaciones') as HTMLInputElement;
    observaciones.value = '  para el mostrador ';
    observaciones.dispatchEvent(new Event('input'));
    fixture.detectChanges();

    expect(transferir().disabled).toBeFalse();
    transferir().click();
    fixture.detectChanges();
    const pedido = servidor.expectOne('/api/stock/transferencias');
    expect(pedido.request.method).toBe('POST');
    expect(pedido.request.body).toEqual({
      sucursalOrigenId: 2, sucursalDestinoId: 1,
      lineas: [{ articuloId: 10, cantidad: 3 }, { articuloId: 20, cantidad: 2 }],
      observaciones: 'para el mostrador',
    });
    expect(transferir().disabled).withContext('deshabilitado mientras envía').toBeTrue();
    pedido.flush({ id: 41 }, { status: 201, statusText: 'Created' });
    fixture.detectChanges();
    expect(raiz().querySelector('h2')?.textContent).toContain('Transferencia 41 registrada');
  });

  it('CA-003: con origen y destino iguales lo informa y no habilita «Transferir»', async () => {
    await agregar(10, ficha(10, 5, 5));
    await cantidad(0, 1);
    expect(transferir().disabled).toBeFalse();
    await elegir('Destino', 'San Vicente');

    expect(raiz().querySelector('[data-mismo]')?.textContent).toContain('El origen y el destino tienen que ser distintos.');
    expect(transferir().disabled).toBeTrue();
    transferir().click();
    servidor.expectNone('/api/stock/transferencias');
  });

  it('CA-004: si el origen no tiene la cantidad, informa la diferencia en la línea y no habilita «Transferir»', async () => {
    await agregar(10, ficha(10, 0, 2.5));
    await cantidad(0, 4);

    expect(raiz().querySelector('[data-faltante]')?.textContent?.replace(/\s+/g, ' ').trim()).toBe('En San Vicente hay 2,5: faltan 1,5.');
    expect(transferir().disabled).toBeTrue();

    await cantidad(0, 2.5);
    expect(raiz().querySelector('[data-faltante]')).withContext('con lo justo alcanza').toBeNull();
    expect(transferir().disabled).toBeFalse();
  });

  it('CA-004: la diferencia se calcula contra el origen elegido, y con existencia negativa como la API (cantidad − existencia)', async () => {
    await agregar(10, ficha(10, -3, 10));
    await cantidad(0, 4);
    expect(raiz().querySelector('[data-faltante]')).toBeNull();

    await elegir('Origen', 'Fragueiro');
    await elegir('Destino', 'San Vicente');
    expect(raiz().querySelector('[data-faltante]')?.textContent?.replace(/\s+/g, ' ').trim()).toBe('En Fragueiro hay -3: faltan 7.');
    expect(transferir().disabled).toBeTrue();
  });

  it('sin líneas, sin cantidad o mientras no llega la ficha, «Transferir» no se habilita', async () => {
    expect(transferir().disabled).withContext('sin líneas').toBeTrue();
    c.textoArticulo = 'LC-10';
    c.enterArticulo();
    servidor.expectOne(r => r.url === '/api/articulos').flush(pagina(articulo(10, 'LC-10')));
    const pedidoFicha = servidor.expectOne('/api/articulos/10');
    fixture.detectChanges();
    c.lineas[0].cantidad = 1;
    fixture.detectChanges();
    expect(transferir().disabled).withContext('sin la ficha no se sabe cuánto hay').toBeTrue();
    pedidoFicha.flush(ficha(10, 5, 5));
    fixture.detectChanges();
    await cantidad(0, 0);
    expect(transferir().disabled).withContext('cantidad cero').toBeTrue();
  });

  it('si la API la rechaza, muestra su mensaje y se puede reintentar', async () => {
    await agregar(10, ficha(10, 5, 5));
    await cantidad(0, 1);
    transferir().click();
    servidor.expectOne('/api/stock/transferencias')
      .flush({ detail: 'En San Vicente hay 0 de LC-10: faltan 1.' }, { status: 400, statusText: 'Bad Request' });
    servidor.expectOne('/api/articulos/10').flush(ficha(10, 5, 5));
    fixture.detectChanges();
    expect(raiz().querySelector('[role="alert"]')?.textContent).toContain('faltan 1.');
    expect(transferir().disabled).toBeFalse();
  });

  it('el mismo artículo dos veces no agrega otra línea: se corrige la cantidad', async () => {
    await agregar(10, ficha(10, 5, 5));
    c.textoArticulo = 'LC-10';
    c.enterArticulo();
    servidor.expectOne(r => r.url === '/api/articulos').flush(pagina(articulo(10, 'LC-10')));
    fixture.detectChanges();
    expect(filas().length).toBe(1);
    expect(raiz().textContent).toContain('LC-10 ya está en la transferencia');
  });

  it('«Buscar artículo» lista las coincidencias y elegir una la agrega', async () => {
    c.textoArticulo = 'filtro';
    c.buscarArticulo();
    servidor.expectOne(r => r.url === '/api/articulos' && r.params.get('texto') === 'filtro').flush(pagina(articulo(10, 'LC-10'), articulo(11, 'LC-11')));
    fixture.detectChanges();
    const opciones = Array.from(raiz().querySelectorAll<HTMLButtonElement>('button.opcion'));
    expect(opciones.length).toBe(2);
    opciones[1].click();
    servidor.expectOne('/api/articulos/11').flush(ficha(11, 1, 1));
    fixture.detectChanges();
    expect(filas().length).toBe(1);
    expect(raiz().querySelectorAll('button.opcion').length).toBe(0);
  });

  it('sin coincidencias lo dice', () => {
    c.textoArticulo = 'nada';
    c.buscarArticulo();
    servidor.expectOne(r => r.url === '/api/articulos').flush(pagina());
    fixture.detectChanges();
    expect(raiz().textContent).toContain('No hay artículos activos para «nada».');
  });

  it('si la ficha falla, lo dice en la línea y no se puede transferir', async () => {
    c.textoArticulo = 'LC-10';
    c.enterArticulo();
    servidor.expectOne(r => r.url === '/api/articulos').flush(pagina(articulo(10, 'LC-10')));
    servidor.expectOne('/api/articulos/10').flush({ detail: 'Sin conexión.' }, { status: 500, statusText: 'Error' });
    fixture.detectChanges();
    expect(raiz().querySelector('[data-lineas] [role="alert"]')?.textContent).toContain('No se pudo leer el stock de LC-10: Sin conexión.');
    expect(transferir().disabled).toBeTrue();
  });

  it('«Sacar» quita la línea', async () => {
    await agregar(10, ficha(10, 5, 5));
    await agregar(20, ficha(20, 5, 5));
    Array.from(filas()[0].querySelectorAll('button')).find(b => b.textContent?.includes('Sacar'))!.click();
    fixture.detectChanges();
    expect(filas().map(f => celdas(f)[0])).toEqual(['LC-20 Artículo 20']);
  });

  it('«Cargar otra transferencia» empieza de cero', async () => {
    await agregar(10, ficha(10, 5, 5));
    await cantidad(0, 1);
    transferir().click();
    servidor.expectOne('/api/stock/transferencias').flush({ id: 41 }, { status: 201, statusText: 'Created' });
    fixture.detectChanges();
    Array.from(raiz().querySelectorAll('button')).find(b => b.textContent?.includes('Cargar otra'))!.click();
    fixture.detectChanges();
    expect(filas().length).toBe(0);
    expect(campo('Origen')).withContext('sin artículos no hay ubicaciones').toBeUndefined();
    expect(transferir().disabled).toBeTrue();
  });

  // ── Hallazgos del /code-review ─────────────────────────────────────────────────────────
  it('si la API la rechaza, vuelve a leer el stock de cada línea: el faltante se ve y no se reintenta igual', async () => {
    await agregar(10, ficha(10, 5, 5));
    await cantidad(0, 3);
    transferir().click();
    servidor.expectOne('/api/stock/transferencias')
      .flush({ detail: 'En San Vicente hay 0 de LC-10: faltan 3.' }, { status: 400, statusText: 'Bad Request' });
    servidor.expectOne('/api/articulos/10').flush(ficha(10, 5, 0));
    fixture.detectChanges();
    expect(raiz().querySelector('[data-faltante]')?.textContent?.replace(/\s+/g, ' ').trim()).toBe('En San Vicente hay 0: faltan 3.');
    expect(transferir().disabled).toBeTrue();
  });

  it('una cantidad con más de 3 decimales o de 10 dígitos enteros se avisa en la línea y no habilita «Transferir»', async () => {
    await agregar(10, ficha(10, 5, 2e9));
    await cantidad(0, 1.2345);
    expect(raiz().querySelector('[data-cantidad-invalida]')?.textContent).toContain('hasta 3 decimales');
    expect(transferir().disabled).toBeTrue();
    await cantidad(0, 1e9);
    expect(raiz().querySelector('[data-cantidad-invalida]')).not.toBeNull();
    expect(transferir().disabled).toBeTrue();
    await cantidad(0, 1.234);
    expect(raiz().querySelector('[data-cantidad-invalida]')).toBeNull();
    expect(transferir().disabled).toBeFalse();
  });

  it('la ficha de una línea que ya se sacó no trae de vuelta origen y destino', async () => {
    c.textoArticulo = 'LC-10';
    c.enterArticulo();
    servidor.expectOne(r => r.url === '/api/articulos').flush(pagina(articulo(10, 'LC-10')));
    const tardia = servidor.expectOne('/api/articulos/10');
    fixture.detectChanges();
    c.sacar(0);
    fixture.detectChanges();
    tardia.flush(ficha(10, 5, 5));
    fixture.detectChanges();
    expect(campo('Origen')).toBeUndefined();
    expect(c.lineas.length).toBe(0);
  });

  it('una búsqueda nueva cancela la anterior que seguía en vuelo', () => {
    c.textoArticulo = 'filtro';
    c.buscarArticulo();
    const vieja = servidor.expectOne(r => r.url === '/api/articulos' && r.params.get('texto') === 'filtro');
    c.textoArticulo = 'correa';
    c.buscarArticulo();
    expect(vieja.cancelled).toBeTrue();
    servidor.expectOne(r => r.url === '/api/articulos' && r.params.get('texto') === 'correa').flush(pagina());
  });

  it('mientras se transfiere, no se pueden cambiar las líneas ni las ubicaciones', async () => {
    await agregar(10, ficha(10, 5, 5));
    await cantidad(0, 1);
    transferir().click();
    fixture.detectChanges();
    await fixture.whenStable();
    const sacar = Array.from(filas()[0].querySelectorAll('button')).find(b => b.textContent?.includes('Sacar'))!;
    expect(sacar.matches(':disabled')).withContext('«Sacar»').toBeTrue();
    expect(campo('Origen')!.matches(':disabled')).withContext('origen').toBeTrue();
    expect(raiz().querySelector<HTMLInputElement>('input[aria-label="Cantidad de LC-10"]')!.matches(':disabled')).withContext('cantidad').toBeTrue();
    servidor.expectOne('/api/stock/transferencias').flush({ id: 1 }, { status: 201, statusText: 'Created' });
  });

  // ── Ronda 1 del verificador ─────────────────────────────────────────────────────────────
  it('m04: una línea agregada después, con cantidad pero sin su ficha todavía, no habilita «Transferir»', async () => {
    await agregar(10, ficha(10, 5, 5));
    await cantidad(0, 1);
    expect(transferir().disabled).toBeFalse();
    c.textoArticulo = 'LC-20';
    c.enterArticulo();
    servidor.expectOne(r => r.url === '/api/articulos').flush(pagina(articulo(20, 'LC-20')));
    const pedidoFicha = servidor.expectOne('/api/articulos/20');
    fixture.detectChanges();
    await fixture.whenStable();
    await cantidad(1, 1);
    expect(transferir().disabled).withContext('sin la ficha de LC-20 no se sabe cuánto hay').toBeTrue();
    pedidoFicha.flush(ficha(20, 5, 5));
    fixture.detectChanges();
    expect(transferir().disabled).toBeFalse();
  });

  it('m16: una existencia o un total en cero no se marcan como negativos, ni las celdas mientras no llega la ficha', async () => {
    c.textoArticulo = 'LC-10';
    c.enterArticulo();
    servidor.expectOne(r => r.url === '/api/articulos').flush(pagina(articulo(10, 'LC-10')));
    servidor.expectOne('/api/articulos/10').flush(ficha(10, 0, 0, 0));
    fixture.detectChanges();
    c.textoArticulo = 'LC-20';
    c.enterArticulo();
    servidor.expectOne(r => r.url === '/api/articulos').flush(pagina(articulo(20, 'LC-20')));
    const pendiente = servidor.expectOne('/api/articulos/20');
    fixture.detectChanges();

    expect(raiz().querySelectorAll('[data-lineas] td.error').length).withContext('nada en negativo').toBe(0);
    pendiente.flush(ficha(20, 1, 1));
  });

  it('m22: buscar con la caja vacía no consulta', () => {
    c.textoArticulo = '   ';
    c.buscarArticulo();
    c.enterArticulo();
    servidor.expectNone(r => r.url === '/api/articulos');
  });

  it('m23: el origen elegido a mano no vuelve a la sucursal de la sesión al agregar otro artículo ni al releer tras un rechazo', async () => {
    await agregar(10, ficha(10, 5, 5));
    await elegir('Origen', 'Fragueiro');
    await elegir('Destino', 'San Vicente');
    await agregar(20, ficha(20, 5, 5));
    expect((campo('Origen') as HTMLSelectElement).selectedOptions[0].textContent!.trim()).toBe('Fragueiro');

    await cantidad(0, 1);
    await cantidad(1, 1);
    transferir().click();
    const pedido = servidor.expectOne('/api/stock/transferencias');
    expect(pedido.request.body.sucursalOrigenId).toBe(1);
    pedido.flush({ detail: 'No.' }, { status: 400, statusText: 'Bad Request' });
    servidor.expectOne('/api/articulos/10').flush(ficha(10, 5, 5));
    servidor.expectOne('/api/articulos/20').flush(ficha(20, 5, 5));
    fixture.detectChanges();
    await fixture.whenStable();
    fixture.detectChanges();
    expect((campo('Origen') as HTMLSelectElement).selectedOptions[0].textContent!.trim()).toBe('Fragueiro');
  });
});
