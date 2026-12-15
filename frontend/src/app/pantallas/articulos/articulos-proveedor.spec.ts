import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { ComponentFixture, TestBed, fakeAsync, tick } from '@angular/core/testing';
import { ArticuloResultado, FichaArticulo, ProveedorResumen } from '../../nucleo/api';
import { Articulos } from './articulos';

/**
 * Javi, 14/12: el proveedor de un código se elige buscándolo, no escribiendo su Id interno. Con el campo
 * numérico, «00003» (AUTOCOR) mandaba el Id 3, que es otro proveedor. Los Ids de acá no coinciden con
 * los códigos a propósito.
 */
describe('Articulos · proveedor de cada código', () => {
  let fixture: ComponentFixture<Articulos>;
  let servidor: HttpTestingController;
  const raiz = () => fixture.nativeElement as HTMLElement;

  const AUTOCOR: ProveedorResumen = { id: 10, codigo: '00003', razonSocial: 'AUTOCOR SRL', cuit: null, activo: true };
  const EXPOYER: ProveedorResumen = { id: 7, codigo: '00035', razonSocial: 'Expoyer', cuit: null, activo: true };
  const OTRO: ProveedorResumen = { id: 3, codigo: '00350', razonSocial: 'Casa del Rodamiento', cuit: null, activo: true };

  const FICHA: FichaArticulo = {
    id: 7, codigoInterno: 'LC-000007', nombre: 'Bujía', activo: true, costoVigente: null, ultimoProveedorId: null,
    codigos: [], precios: [], motivoBaja: null, totalExistencias: 0, existencias: [],
  };

  const buscadores = () =>
    Array.from(raiz().querySelectorAll<HTMLInputElement>('input[aria-label="Código o nombre del proveedor"]'));
  const boton = (texto: string) =>
    Array.from(raiz().querySelectorAll('button')).find(b => b.textContent?.trim() === texto)!;
  const opciones = () => Array.from(raiz().querySelectorAll('button.opcion')).map(b => b.textContent!.trim());

  function estable() {
    fixture.detectChanges();
    tick();
    fixture.detectChanges();
  }

  function escribir(input: HTMLInputElement, valor: string) {
    input.value = valor;
    input.dispatchEvent(new Event('input'));
    estable();
  }

  function enter(input: HTMLInputElement) {
    input.dispatchEvent(new KeyboardEvent('keydown', { key: 'Enter', cancelable: true }));
  }

  function responder(texto: string, proveedores: ProveedorResumen[]) {
    const pedido = servidor.expectOne(r => r.url === '/api/proveedores');
    expect(pedido.request.params.get('texto')).toBe(texto);
    expect(pedido.request.params.get('porCuit')).toBe('false');
    pedido.flush({ items: proveedores });
    estable();
  }

  function abrirAltaConUnCodigo() {
    fixture.componentInstance.abrirAlta();
    estable();
    boton('+ Código').click();
    estable();
  }

  function abrirEdicionConUnCodigo() {
    fixture.componentInstance.verFicha({ id: FICHA.id } as ArticuloResultado);
    servidor.expectOne(`/api/articulos/${FICHA.id}`).flush(FICHA);
    estable();
    boton('+ Código').click();
    estable();
  }

  const codigo = () => raiz().querySelector<HTMLInputElement>('label.ancho input')!;

  function guardar(texto: string) {
    boton(texto).click();
    estable();
  }

  beforeEach(() => {
    TestBed.configureTestingModule({ imports: [Articulos], providers: [provideHttpClient(), provideHttpClientTesting()] });
    servidor = TestBed.inject(HttpTestingController);
    fixture = TestBed.createComponent(Articulos);
    fixture.detectChanges();
  });

  afterEach(() => {
    servidor.match(r => r.url.endsWith('/historial-compras'));
    servidor.verify();
  });

  it('no hay dónde escribir un Id interno, ni en el alta ni en la edición', fakeAsync(() => {
    abrirAltaConUnCodigo();
    abrirEdicionConUnCodigo();
    expect(raiz().textContent).not.toContain('Id proveedor');
    expect(raiz().querySelector('input[type="number"]')).toBeNull();
    expect(buscadores().length).toBe(2);
  }));

  for (const [texto, elegido] of [['00003', AUTOCOR], ['3', AUTOCOR], ['00035', EXPOYER], ['35', EXPOYER]] as const) {
    it(`alta: Enter con «${texto}» elige a ${elegido.razonSocial} y manda su Id`, fakeAsync(() => {
      abrirAltaConUnCodigo();
      escribir(buscadores()[0], texto);
      enter(buscadores()[0]);
      responder(texto, [elegido, OTRO]);

      expect(raiz().textContent).toContain(`${elegido.razonSocial} (${elegido.codigo})`);
      expect(opciones()).toEqual([]);

      escribir(codigo(), 'AB-1');
      guardar('Guardar');
      const alta = servidor.expectOne(r => r.method === 'POST' && r.url === '/api/articulos');
      expect(alta.request.body.codigosProveedor).toEqual([{ proveedorId: elegido.id, codigo: 'AB-1' }]);
      alta.flush({ id: 7, codigoInterno: 'LC-000007' });
      servidor.expectOne('/api/articulos/7').flush(FICHA);
    }));
  }

  it('el botón Buscar lista código y razón social; se elige de la lista y se puede cambiar', fakeAsync(() => {
    abrirAltaConUnCodigo();
    escribir(buscadores()[0], '35');
    boton('Buscar proveedor').click();
    responder('35', [EXPOYER, OTRO]);
    expect(opciones()).toEqual(['00035 Expoyer', '00350 Casa del Rodamiento']);

    raiz().querySelectorAll<HTMLButtonElement>('button.opcion')[1].click();
    estable();
    expect(raiz().textContent).toContain('Casa del Rodamiento (00350)');
    expect(buscadores().length).toBe(0);

    boton('Cambiar').click();
    estable();
    expect(buscadores().length).toBe(1);
  }));

  it('Enter sin código exacto lista y no elige', fakeAsync(() => {
    abrirAltaConUnCodigo();
    escribir(buscadores()[0], 'ex');
    enter(buscadores()[0]);
    responder('ex', [EXPOYER]);
    expect(opciones()).toEqual(['00035 Expoyer']);
    expect(buscadores().length).toBe(1);
  }));

  it('sin coincidencias lo dice', fakeAsync(() => {
    abrirAltaConUnCodigo();
    escribir(buscadores()[0], 'zzz');
    enter(buscadores()[0]);
    responder('zzz', []);
    expect(raiz().textContent).toContain('No hay proveedores activos para «zzz».');
  }));

  it('alta: sin proveedor elegido no se guarda, avisa', fakeAsync(() => {
    abrirAltaConUnCodigo();
    escribir(buscadores()[0], '00003');
    escribir(codigo(), 'AB-1');
    guardar('Guardar');

    servidor.expectNone(r => r.method === 'POST');
    expect(raiz().textContent).toContain('Elegí el proveedor de cada código');
  }));

  it('edición: manda el Id del proveedor elegido', fakeAsync(() => {
    abrirEdicionConUnCodigo();
    escribir(buscadores()[0], '00003');
    enter(buscadores()[0]);
    responder('00003', [AUTOCOR]);
    expect(raiz().textContent).toContain('AUTOCOR SRL (00003)');

    escribir(codigo(), 'AB-1');
    guardar('Guardar cambios');
    const cambio = servidor.expectOne(r => r.method === 'PUT');
    expect(cambio.request.body.codigosProveedor).toEqual([{ proveedorId: 10, codigo: 'AB-1' }]);
    cambio.flush(null);
    servidor.expectOne('/api/articulos/7').flush(FICHA);
  }));

  it('edición: sin proveedor elegido no se guarda, avisa', fakeAsync(() => {
    abrirEdicionConUnCodigo();
    escribir(codigo(), 'AB-1');
    guardar('Guardar cambios');

    servidor.expectNone(r => r.method === 'PUT');
    expect(raiz().textContent).toContain('Elegí el proveedor de cada código');
  }));

  it('quitar una fila no le pasa su búsqueda a la siguiente', fakeAsync(() => {
    abrirAltaConUnCodigo();
    boton('+ Código').click();
    estable();
    escribir(buscadores()[0], 'ex');
    enter(buscadores()[0]);
    responder('ex', [EXPOYER]);

    boton('Quitar').click();
    estable();
    expect(buscadores().length).toBe(1);
    expect(buscadores()[0].value).toBe('');
    expect(opciones()).toEqual([]);
  }));

  it('Enter en el buscador no envía el formulario', fakeAsync(() => {
    abrirAltaConUnCodigo();
    const evento = new KeyboardEvent('keydown', { key: 'Enter', cancelable: true });
    buscadores()[0].dispatchEvent(evento);
    expect(evento.defaultPrevented).toBeTrue();
    responder('', []);
  }));

  it('si la búsqueda falla, muestra el mensaje de la API', fakeAsync(() => {
    abrirAltaConUnCodigo();
    escribir(buscadores()[0], 'ex');
    enter(buscadores()[0]);
    servidor.expectOne(r => r.url === '/api/proveedores')
      .flush({ status: 400, detail: 'No se pudo buscar.' }, { status: 400, statusText: 'Bad Request' });
    estable();
    expect(raiz().textContent).toContain('No se pudo buscar.');
  }));

  it('cada búsqueda limpia lo anterior: el aviso, las opciones al fallar y la lista al elegir', fakeAsync(() => {
    abrirAltaConUnCodigo();
    const buscar = (texto: string) => {
      escribir(buscadores()[0], texto);
      enter(buscadores()[0]);
    };
    buscar('zzz');
    responder('zzz', []);
    buscar('ex');
    responder('ex', [EXPOYER]);
    expect(raiz().textContent).not.toContain('No hay proveedores activos');

    buscar('x');
    servidor.expectOne(r => r.url === '/api/proveedores').flush(null, { status: 500, statusText: 'Error' });
    estable();
    expect(opciones()).toEqual([]);

    buscar('ex');
    responder('ex', [EXPOYER]);
    raiz().querySelector<HTMLButtonElement>('button.opcion')!.click();
    estable();
    boton('Cambiar').click();
    estable();
    expect(opciones()).toEqual([]);
  }));

  it('una búsqueda nueva cancela la anterior: la respuesta vieja no pisa a la nueva', fakeAsync(() => {
    abrirAltaConUnCodigo();
    escribir(buscadores()[0], 'ex');
    enter(buscadores()[0]);
    const vieja = servidor.expectOne(r => r.url === '/api/proveedores');
    escribir(buscadores()[0], 'auto');
    enter(buscadores()[0]);
    expect(vieja.cancelled).toBeTrue();
    responder('auto', [AUTOCOR]);
    expect(opciones()).toEqual(['00003 AUTOCOR SRL']);
  }));

  it('un renglón sin código no frena el guardado ni viaja', fakeAsync(() => {
    abrirAltaConUnCodigo();
    guardar('Guardar');
    const alta = servidor.expectOne(r => r.method === 'POST');
    expect(alta.request.body.codigosProveedor).toEqual([]);
    alta.flush({ id: 7, codigoInterno: 'LC-000007' });
    servidor.expectOne('/api/articulos/7').flush(FICHA);
  }));

  it('un renglón con proveedor elegido y código en blanco no viaja', fakeAsync(() => {
    abrirAltaConUnCodigo();
    escribir(buscadores()[0], '3');
    enter(buscadores()[0]);
    responder('3', [AUTOCOR]);
    escribir(codigo(), '   ');
    guardar('Guardar');
    const alta = servidor.expectOne(r => r.method === 'POST');
    expect(alta.request.body.codigosProveedor).toEqual([]);
    alta.flush({ id: 7, codigoInterno: 'LC-000007' });
    servidor.expectOne('/api/articulos/7').flush(FICHA);
  }));

  it('el alta nueva arranca sin los renglones de la anterior', fakeAsync(() => {
    abrirAltaConUnCodigo();
    fixture.componentInstance.abrirAlta();
    estable();
    expect(buscadores().length).toBe(0);
  }));

  it('abrir otra ficha no arrastra los renglones sin guardar de la anterior', fakeAsync(() => {
    abrirEdicionConUnCodigo();
    fixture.componentInstance.verFicha({ id: 8 } as ArticuloResultado);
    servidor.expectOne('/api/articulos/8').flush({ ...FICHA, id: 8 });
    estable();
    expect(buscadores().length).toBe(0);
  }));
});
