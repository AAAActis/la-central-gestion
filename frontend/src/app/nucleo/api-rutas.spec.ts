import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { Observable } from 'rxjs';
import { ApiLaCentral } from './api';

/** `vigilarConexion` no filtra por ruta: todo lo que pide la aplicación va a la API propia. */
describe('ApiLaCentral · rutas', () => {
  it('cada método pide una ruta bajo /api/', () => {
    TestBed.configureTestingModule({ providers: [provideHttpClient(), provideHttpClientTesting()] });
    const api = TestBed.inject(ApiLaCentral) as unknown as Record<string, (...a: unknown[]) => Observable<unknown>>;
    const metodos = Object.getOwnPropertyNames(ApiLaCentral.prototype).filter(m => m !== 'constructor');

    for (const metodo of metodos) api[metodo]({}, {}, {}, {}, {}).subscribe();

    const pedidos = TestBed.inject(HttpTestingController).match(() => true);
    expect(pedidos.length).toBe(metodos.length);
    expect(pedidos.map(p => p.request.url).filter(url => !url.startsWith('/api/'))).toEqual([]);
  });
});
