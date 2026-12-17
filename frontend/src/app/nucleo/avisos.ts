import { Injectable, signal } from '@angular/core';
import { Aviso } from '../compartido/aviso-flotante';

/** HU-UI-13 CA-003: la confirmación breve de una operación; la muestra el marco (app.ts). */
@Injectable({ providedIn: 'root' })
export class Avisos {
  readonly ultimo = signal<Aviso | null>(null);

  confirmar(texto: string) {
    this.ultimo.set({ texto });
  }
}
