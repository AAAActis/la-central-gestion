import { HttpErrorResponse, HttpInterceptorFn } from '@angular/common/http';
import { Injectable, computed, inject, signal } from '@angular/core';
import { Observable, Subject, catchError, defer, finalize, mergeMap, of, retry, take, throwError } from 'rxjs';

/** Cuánto se espera una respuesta antes de darla por perdida (HU-UI-13 CA-002). */
export const ESPERA_MS = 60_000;
export const REVISAR_ANTES_DE_REINTENTAR =
  'No hay conexión con el servidor. Revisá si la operación quedó guardada antes de reintentar.';

/** Las lecturas que quedaron esperando porque el servidor no responde. */
@Injectable({ providedIn: 'root' })
export class Conexion {
  private readonly esperando = signal(0);
  private readonly respuesta = new Subject<boolean>();
  readonly caida = computed(() => this.esperando() > 0);

  reintentar() { this.respuesta.next(true); }
  cancelar() { this.respuesta.next(false); }

  /** Emite cuando hay que reintentar y falla con `error` si se cancela. */
  esperar(error: unknown): Observable<unknown> {
    return defer(() => {
      this.esperando.update(n => n + 1);
      return this.respuesta.pipe(
        take(1),
        mergeMap(reintentar => reintentar ? of(true) : throwError(() => error)),
        finalize(() => this.esperando.update(n => n - 1)),
      );
    });
  }
}

/** 500 sin cuerpo es lo que contesta el proxy de `ng serve` con la API caída; la API siempre explica sus 500. */
function sinRespuesta(error: unknown): boolean {
  return error instanceof HttpErrorResponse
    && ([0, 502, 503, 504].includes(error.status) || (error.status === 500 && !error.error));
}

/**
 * HU-UI-13 CA-002. Una lectura sin respuesta espera a que el usuario reintente: repetirla no cambia
 * nada y la pantalla no pierde lo escrito. Una escritura no se repite sola: pudo haberse guardado.
 */
export const vigilarConexion: HttpInterceptorFn = (peticion, siguiente) => {
  // El ingreso lo informa su pantalla. Vincular catálogo corta a los 65 s con su propio mensaje: la API puede
  // tardar hasta ~60 s en sus dos consultas, y el aviso global a los 60 s mostraría dos mensajes (#258/#261).
  if (peticion.url.endsWith('/api/acceso/login') || peticion.url.endsWith('/api/catalogo/candidatos')) return siguiente(peticion);
  const conexion = inject(Conexion);
  const lectura = peticion.method === 'GET';
  // El tiempo de espera es el del propio pedido: un temporizador de RxJS deja la aplicación sin estabilizar.
  return siguiente(peticion.clone({ timeout: ESPERA_MS })).pipe(
    catchError(error => throwError(() => sinRespuesta(error)
      ? new HttpErrorResponse({ status: 0, url: peticion.url, error: lectura ? null : { detail: REVISAR_ANTES_DE_REINTENTAR } })
      : error)),
    retry({ delay: error => lectura && error.status === 0 ? conexion.esperar(error) : throwError(() => error) }),
  );
};
