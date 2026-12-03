import { Component, Injectable, inject, signal } from '@angular/core';

/** Dónde se recuerda el tema elegido en este navegador. */
export const CLAVE_TEMA = 'lacentral.tema';

function temaInicial(): boolean {
  try {
    const guardado = localStorage.getItem(CLAVE_TEMA);
    if (guardado) return guardado === 'oscuro';
  } catch { /* sin almacenamiento: el del sistema */ }
  return matchMedia('(prefers-color-scheme: dark)').matches;
}

/** Tema claro u oscuro: arranca con el del sistema y recuerda lo que se elija. Los colores están en styles.css. */
@Injectable({ providedIn: 'root' })
export class Tema {
  readonly oscuro = signal(temaInicial());

  constructor() {
    this.aplicar();
  }

  alternar() {
    this.oscuro.update(o => !o);
    this.aplicar();
    try { localStorage.setItem(CLAVE_TEMA, this.oscuro() ? 'oscuro' : 'claro'); } catch { /* vale hasta recargar */ }
  }

  private aplicar() {
    document.documentElement.dataset['tema'] = this.oscuro() ? 'oscuro' : 'claro';
  }
}

@Component({
  selector: 'app-boton-tema',
  template: `
    <button type="button" class="boton-icono boton-sobre-oscuro" aria-label="Tema oscuro" title="Tema claro u oscuro"
            [attr.aria-pressed]="tema.oscuro()" (click)="tema.alternar()">
      <svg viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="1.8" stroke-linecap="round"
        stroke-linejoin="round" aria-hidden="true" focusable="false">
        @if (tema.oscuro()) {
          <path d="M12 8a4 4 0 1 0 0 8 4 4 0 0 0 0-8zM12 2v2M12 20v2M4.9 4.9l1.4 1.4M17.7 17.7l1.4 1.4M2 12h2M20 12h2M4.9 19.1l1.4-1.4M17.7 6.3l1.4-1.4" />
        } @else {
          <path d="M21 13A9 9 0 1 1 11 3a7 7 0 0 0 10 10z" />
        }
      </svg>
    </button>
  `,
})
export class BotonTema {
  protected readonly tema = inject(Tema);
}
