import { Component, computed, inject } from '@angular/core';
import { RouterLink, RouterLinkActive } from '@angular/router';
import { MODULOS, modulosPara } from '../nucleo/acceso';
import { SesionActual } from '../nucleo/sesion';

/** El menú de módulos: solo los que el rol de la sesión tiene habilitados. */
@Component({
  selector: 'app-menu',
  imports: [RouterLink, RouterLinkActive],
  template: `
    <nav class="menu" aria-label="Módulos">
      @for (m of modulos(); track m.ruta) {
        <a [routerLink]="'/' + m.ruta" routerLinkActive="activo" ariaCurrentWhenActive="page">
          @if (m.icono) {
            <svg viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="1.8" stroke-linecap="round"
              stroke-linejoin="round" aria-hidden="true" focusable="false"><path [attr.d]="m.icono" /></svg>
          }
          <span>{{ m.titulo }}</span>
        </a>
      }
    </nav>
  `,
})
export class Menu {
  private readonly todos = inject(MODULOS);
  private readonly sesion = inject(SesionActual);
  protected readonly modulos = computed(() => modulosPara(this.sesion.sesion()?.rol ?? '', this.todos));
}
