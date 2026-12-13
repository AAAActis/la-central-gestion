import { HttpClient, HttpErrorResponse, provideHttpClient, withInterceptors } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed, fakeAsync, tick } from '@angular/core/testing';
import { mensajeDeError } from './api';
import { Conexion, ESPERA_MS, vigilarConexion } from './conexion';

describe('vigilarConexion · HU-UI-13', () => {
  let http: HttpClient;
  let servidor: HttpTestingController;
  let conexion: Conexion;
  let recibido: unknown[];
  let errores: HttpErrorResponse[];

  beforeEach(() => {
    TestBed.configureTestingModule({
      providers: [provideHttpClient(withInterceptors([vigilarConexion])), provideHttpClientTesting()],
    });
    http = TestBed.inject(HttpClient);
    servidor = TestBed.inject(HttpTestingController);
    conexion = TestBed.inject(Conexion);
    recibido = [];
    errores = [];
  });

  afterEach(() => servidor.verify());

  const observador = { next: (v: unknown) => recibido.push(v), error: (e: HttpErrorResponse) => errores.push(e) };
  const leer = () => http.get('/api/articulos/7').subscribe(observador);
  const caer = (status: number, cuerpo: object | null = null) =>
    servidor.expectOne(r => r.url.startsWith('/api/')).flush(cuerpo, { status, statusText: 'x' });

  // 500 sin cuerpo: lo que contesta el proxy de `ng serve` con la API caída.
  for (const status of [0, 500, 502, 503, 504]) {
    it(`CA-002 · una lectura sin conexión (${status}) espera el reintento y entrega la respuesta`, () => {
      leer();
      caer(status);
      expect(conexion.caida()).toBeTrue();
      expect(errores).toEqual([]);

      conexion.reintentar();
      servidor.expectOne('/api/articulos/7').flush({ id: 7 });

      expect(recibido).toEqual([{ id: 7 }]);
      expect(conexion.caida()).toBeFalse();
    });
  }

  it('CA-002 · al agotarse el tiempo de espera avisa que no hay conexión', fakeAsync(() => {
    leer();
    const pedido = servidor.expectOne('/api/articulos/7');
    tick(ESPERA_MS - 1);
    expect(conexion.caida()).toBeFalse();
    tick(1);
    expect(pedido.cancelled).toBeTrue();
    expect(conexion.caida()).toBeTrue();
    conexion.cancelar();
    expect(mensajeDeError(errores[0])).toBe('No hay conexión con el servidor. Probá de nuevo.');
  }));

  it('cancelar entrega el error a la pantalla y saca el aviso', () => {
    leer();
    caer(0);
    conexion.cancelar();
    expect(errores.map(e => e.status)).toEqual([0]);
    expect(conexion.caida()).toBeFalse();
  });

  it('si la pantalla deja de esperar, el aviso se va', () => {
    const pedido = leer();
    caer(0);
    expect(conexion.caida()).toBeTrue();
    pedido.unsubscribe();
    expect(conexion.caida()).toBeFalse();
  });

  it('una escritura sin conexión no se reintenta sola y pide revisar antes de repetirla', () => {
    http.post('/api/articulos', {}).subscribe(observador);
    caer(0);
    expect(conexion.caida()).toBeFalse();
    expect(mensajeDeError(errores[0])).toBe(
      'No hay conexión con el servidor. Revisá si la operación quedó guardada antes de reintentar.');
  });

  it('un error que la API explicó pasa tal cual, sea 400 o 500', () => {
    for (const status of [400, 500]) {
      leer();
      caer(status, { detail: `motivo ${status}` });
    }
    expect(errores.map(mensajeDeError)).toEqual(['motivo 400', 'motivo 500']);
    expect(conexion.caida()).toBeFalse();
  });

  it('el ingreso no pasa por acá: lo informa su pantalla', () => {
    http.post('/api/acceso/login', {}).subscribe(observador);
    caer(0);
    expect(errores[0].error).toBeNull();
  });

  it('CA-001 · un dato que la API no pudo leer no se muestra con su mensaje técnico', () => {
    const tecnico = 'The JSON value could not be converted to System.Int32. Path: $.sucursalId';
    const error = new HttpErrorResponse({ status: 400, error: { errors: { '$.sucursalId': [tecnico] } } });
    expect(mensajeDeError(error)).toBe('Algún dato no tiene el formato correcto. Revisalo y probá de nuevo.');
  });
});
