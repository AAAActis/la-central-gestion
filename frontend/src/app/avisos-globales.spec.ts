import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed, fakeAsync, tick } from '@angular/core/testing';
import { App } from './app';
import { appConfig } from './app.config';
import { ApiLaCentral, ArticuloResultado, CandidatoCatalogo, FichaArticulo } from './nucleo/api';
import { Avisos } from './nucleo/avisos';
import { SesionActual } from './nucleo/sesion';
import { Articulos } from './pantallas/articulos/articulos';
import { Vinculacion } from './pantallas/vinculacion/vinculacion';

const FICHA: FichaArticulo = {
  id: 7, codigoInterno: 'LC-000007', nombre: 'Bujía', activo: true, costoVigente: null, ultimoProveedorId: null,
  codigos: [], precios: [], motivoBaja: null, totalExistencias: 0, existencias: [],
};

/** HU-UI-13 · el marco: el aviso de conexión con «Reintentar» y la confirmación, con el cableado real. */
describe('App · errores y avisos globales (HU-UI-13)', () => {
  beforeEach(() => {
    sessionStorage.clear();
    TestBed.configureTestingModule({ imports: [App], providers: [...appConfig.providers, provideHttpClientTesting()] });
  });

  const boton = (raiz: HTMLElement, texto: string) =>
    Array.from(raiz.querySelectorAll('button')).find(b => b.textContent?.trim() === texto);

  it('CA-002 · sin respuesta del servidor avisa y «Reintentar» vuelve a pedir', () => {
    const fixture = TestBed.createComponent(App);
    const servidor = TestBed.inject(HttpTestingController);
    const recibido: unknown[] = [];
    TestBed.inject(ApiLaCentral).ficha(7).subscribe({ next: f => recibido.push(f), error: () => {} });
    servidor.expectOne('/api/articulos/7').flush(null, { status: 0, statusText: 'x' });
    fixture.detectChanges();

    const raiz = fixture.nativeElement as HTMLElement;
    expect(raiz.querySelector('[role="alert"]')?.textContent).toContain('No hay conexión con el servidor.');
    boton(raiz, 'Reintentar')!.click();
    servidor.expectOne('/api/articulos/7').flush(FICHA);
    fixture.detectChanges();

    expect(recibido).toEqual([FICHA]);
    expect(boton(raiz, 'Reintentar')).toBeUndefined();
  });

  it('CA-002 · «Cancelar» no vuelve a pedir: la pantalla recibe el error', () => {
    const fixture = TestBed.createComponent(App);
    const servidor = TestBed.inject(HttpTestingController);
    const errores: unknown[] = [];
    TestBed.inject(ApiLaCentral).ficha(7).subscribe({ error: e => errores.push(e) });
    servidor.expectOne('/api/articulos/7').flush(null, { status: 0, statusText: 'x' });
    fixture.detectChanges();

    boton(fixture.nativeElement, 'Cancelar')!.click();
    fixture.detectChanges();

    servidor.expectNone('/api/articulos/7');
    expect(errores.length).toBe(1);
    expect(boton(fixture.nativeElement, 'Cancelar')).toBeUndefined();
  });

  it('CA-002 · al salir, el aviso de conexión se va y la lectura que esperaba no se repite', () => {
    const sesion = TestBed.inject(SesionActual);
    sesion.iniciar({ token: 't', nombreUsuario: 'ana', rol: 'OPERADOR' } as never);
    const fixture = TestBed.createComponent(App);
    fixture.detectChanges();
    const servidor = TestBed.inject(HttpTestingController);
    const errores: unknown[] = [];
    TestBed.inject(ApiLaCentral).ficha(7).subscribe({ error: e => errores.push(e) });
    servidor.expectOne('/api/articulos/7').flush(null, { status: 0, statusText: 'x' });
    fixture.detectChanges();
    expect(boton(fixture.nativeElement, 'Reintentar')).toBeDefined();

    sesion.cerrar();
    fixture.detectChanges();
    TestBed.tick();
    fixture.detectChanges();

    expect(boton(fixture.nativeElement, 'Reintentar')).toBeUndefined();
    expect(errores.length).toBe(1);
    servidor.match(() => true);
  });

  it('CA-003 · la confirmación se muestra sin interrumpir', fakeAsync(() => {
    const fixture = TestBed.createComponent(App);
    TestBed.inject(Avisos).confirmar('Cambios guardados.');
    fixture.detectChanges();
    tick(0);
    fixture.detectChanges();

    const aviso = (fixture.nativeElement as HTMLElement).querySelector('.aviso-flotante');
    expect(aviso?.getAttribute('role')).toBe('status');
    expect(aviso?.classList).toContain('ok');
    expect(aviso?.textContent?.trim()).toBe('Cambios guardados.');
    tick(60_000);
  }));
});

describe('CA-003 · Artículos confirma cada operación', () => {
  let servidor: HttpTestingController;
  let pantalla: Articulos;
  const confirmado = () => TestBed.inject(Avisos).ultimo()?.texto;

  beforeEach(() => {
    TestBed.configureTestingModule({ imports: [Articulos], providers: [provideHttpClient(), provideHttpClientTesting()] });
    servidor = TestBed.inject(HttpTestingController);
    pantalla = TestBed.createComponent(Articulos).componentInstance;
    pantalla.verFicha({ id: 7 } as ArticuloResultado);
    servidor.expectOne('/api/articulos/7').flush(FICHA);
  });

  const OPERACIONES: [string, () => void, string, string][] = [
    ['el alta', () => pantalla.crear(), '/api/articulos', 'Artículo LC-000007 dado de alta.'],
    ['la modificación', () => pantalla.modificar(FICHA), '/api/articulos/7', 'Cambios guardados.'],
    ['la alícuota', () => pantalla.guardarAlicuota(FICHA), '/api/articulos/7/alicuota-iva', 'Alícuota guardada.'],
    ['la ubicación', () => pantalla.guardarUbicacion(FICHA, 1), '/api/articulos/7/ubicaciones/1', 'Ubicación guardada.'],
    ['el retiro de un código', () => pantalla.retirarCodigo(FICHA, 1, 'X'), '/api/articulos/7/codigos/1', 'Código retirado.'],
    ['la baja', () => pantalla.darDeBaja(FICHA, 'm'), '/api/articulos/7/baja', 'Artículo LC-000007 dado de baja.'],
    ['la reactivación', () => pantalla.reactivar(FICHA), '/api/articulos/7/reactivacion', 'Artículo LC-000007 reactivado.'],
  ];

  for (const [nombre, operar, url, texto] of OPERACIONES) {
    it(`${nombre} confirma, y solo cuando la API respondió bien`, () => {
      operar();
      const pedido = servidor.expectOne(r => r.url === url && r.method !== 'GET');
      expect(confirmado()).toBeUndefined();
      pedido.flush({ id: 7, codigoInterno: 'LC-000007' });
      expect(confirmado()).toBe(texto);
    });
  }

  it('un rechazo no confirma nada', () => {
    pantalla.modificar(FICHA);
    servidor.expectOne(r => r.method === 'PUT').flush({ detail: 'No.' }, { status: 409, statusText: 'x' });
    expect(confirmado()).toBeUndefined();
  });
});

describe('CA-003 · Vinculación confirma cada operación', () => {
  let servidor: HttpTestingController;
  let pantalla: Vinculacion;
  const confirmado = () => TestBed.inject(Avisos).ultimo()?.texto;
  const FILA = { id: 3, proveedorId: 1, codigo: 'X', nombre: 'Filtro', vinculado: { id: 7, codigoInterno: 'LC-000007', nombre: 'Bujía' } } as CandidatoCatalogo;

  beforeEach(() => {
    TestBed.configureTestingModule({ imports: [Vinculacion], providers: [provideHttpClient(), provideHttpClientTesting()] });
    servidor = TestBed.inject(HttpTestingController);
    pantalla = TestBed.createComponent(Vinculacion).componentInstance;
  });

  it('vincular', () => {
    pantalla.elegir({ id: 7, codigoInterno: 'LC-000007', nombre: 'Bujía' } as ArticuloResultado);
    pantalla.vincular(FILA);
    servidor.expectOne('/api/catalogo/filas/3/vinculacion').flush({ articuloId: 7, proveedorId: 1, codigo: 'X' });
    expect(confirmado()).toBe('Código vinculado.');
  });

  it('dar de alta y vincular', () => {
    pantalla.darDeAlta(FILA);
    servidor.expectOne(r => r.method === 'POST').flush({ articuloId: 8, codigoInterno: 'LC-000008', proveedorId: 1, codigo: 'X' });
    expect(confirmado()).toBe('Artículo LC-000008 creado y vinculado.');
  });

  it('desvincular', () => {
    pantalla.desvincular(FILA);
    servidor.expectOne(r => r.method !== 'GET').flush({ articuloId: 7, proveedorId: 1, codigo: 'X', retirado: false });
    expect(confirmado()).toBe('Código desvinculado.');
  });
});
