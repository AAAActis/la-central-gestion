import { HttpInterceptorFn } from '@angular/common/http';
import { Injectable, computed, signal } from '@angular/core';

/** Cuánto se espera una respuesta antes de darla por perdida (HU-UI-13 CA-002). */
export const ESPERA_MS = 60_000;
export const REVISAR_ANTES_DE_REINTENTAR =
  'No hay conexión con el servidor. Revisá si la operación quedó guardada antes de reintentar.';

/** Las lecturas que quedaron esperando porque el servidor no responde. */
@Injectable({ providedIn: 'root' })
export class Conexion {
  private readonly esperando = signal(0);
  readonly caida = computed(() => this.esperando() > 0);

  reintentar() {}
  cancelar() {}
}

export const vigilarConexion: HttpInterceptorFn = (peticion, siguiente) => siguiente(peticion);
