import { Component, DestroyRef, ElementRef, InjectionToken, computed, inject, signal, viewChild } from '@angular/core';
import { takeUntilDestroyed, toObservable, toSignal } from '@angular/core/rxjs-interop';
import { NavigationEnd, Router, RouterOutlet } from '@angular/router';
import { filter, map, skip, take } from 'rxjs';
import { AvisoFlotante } from './compartido/aviso-flotante';
import { Marca } from './diseno/marca';
import { Menu } from './diseno/menu';
import { BotonTema } from './diseno/tema';
import { MODULOS } from './nucleo/acceso';
import { Avisos } from './nucleo/avisos';
import { Conexion } from './nucleo/conexion';
import { SesionActual } from './nucleo/sesion';

/** El rol como se lee en el encabezado (referencias 02 y 09); uno desconocido se muestra tal cual. */
const ROLES: Record<string, string> = { ADMINISTRADOR: 'Administrador', OPERADOR: 'Operador' };

/** Desde este ancho el menú es una barra fija; debajo, un panel. El mismo corte que usa styles.css. */
export const PANTALLA_ANCHA = new InjectionToken<MediaQueryList>('PANTALLA_ANCHA', {
  providedIn: 'root', factory: () => matchMedia('(min-width: 1200px)'),
});

@Component({
  selector: 'app-root',
  imports: [RouterOutlet, Marca, Menu, BotonTema, AvisoFlotante],
  // El pie queda abajo aunque la pantalla tenga poco contenido. El resto del marco está en styles.css.
  styles: `
    :host { display: flex; flex-direction: column; min-height: 100vh; }
    @media (min-width: 1200px) { :host:has(> header) { padding-left: var(--ancho-lateral); } }
    main { flex: 1 0 auto; box-sizing: border-box; width: 100%; max-width: var(--ancho-max); min-width: 0; margin: 0 auto; padding: var(--esp-16); }
    @media (min-width: 1200px) { main { padding: var(--esp-24) var(--esp-32); } }
  `,
  template: `
    @if (sesion.sesion(); as s) {
      <a class="saltar" href="#contenido" (click)="$event.preventDefault(); principal.focus()">Saltar al contenido</a>
      <header>
        <dialog #panel class="panel-menu" [attr.role]="ancha() ? 'none' : null" [attr.aria-label]="ancha() ? null : 'Menú'"
                (click)="pulsarEnPanel($event)" (keydown.escape)="$event.preventDefault(); cerrarMenu()">
          <div class="panel-contenido">
            <div class="panel-cabecera">
              <app-marca variante="compacta" />
              <button type="button" class="boton-icono oscuro cerrar-menu" aria-label="Cerrar menú" (click)="cerrarMenu()">
                <svg viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="1.8" stroke-linecap="round"
                  stroke-linejoin="round" aria-hidden="true" focusable="false"><path d="M6 6l12 12M18 6L6 18" /></svg>
              </button>
            </div>
            <app-menu />
          </div>
        </dialog>
        <div class="barra-superior">
          <button type="button" class="boton-icono abrir-menu" aria-label="Abrir menú" aria-haspopup="dialog" (click)="abrirMenu()">
            <svg viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="1.8" stroke-linecap="round"
              stroke-linejoin="round" aria-hidden="true" focusable="false"><path d="M4 6h16M4 12h16M4 18h16" /></svg>
          </button>
          <app-marca variante="compacta" />
          <div class="usuario">
            <span class="usuario-datos">
              <span class="usuario-nombre">{{ s.nombreUsuario }}</span>
              <span class="usuario-rol">{{ rolLegible(s.rol) }}</span>
            </span>
            <app-boton-tema />
            <button type="button" (click)="sesion.cerrar()">Salir</button>
          </div>
        </div>
      </header>
    }
    <main #principal id="contenido" tabindex="-1">
      @if (conexion.caida()) {
        <div class="aviso error" role="alert">
          <span>No hay conexión con el servidor.</span>
          <button type="button" (click)="conexion.reintentar()">Reintentar</button>
          <button type="button" class="secundario" (click)="conexion.cancelar()">Cancelar</button>
        </div>
      }
      @if (sesion.sesion() && moduloActual(); as m) {
        <div class="pantalla-encabezado">
          <h1 #titulo tabindex="-1">{{ m.titulo }}</h1>
          @if (m.bajada) { <p class="bajada">{{ m.bajada }}</p> }
        </div>
      }
      <router-outlet />
    </main>
    <app-aviso-flotante [(mensaje)]="avisos.ultimo" tipo="ok" />
    @if (sesion.sesion()) {
      <footer class="pie">La Central Repuestos</footer>
    }
  `,
})
export class App {
  protected readonly sesion = inject(SesionActual);
  protected readonly conexion = inject(Conexion);
  protected readonly avisos = inject(Avisos);
  private readonly router = inject(Router);
  private readonly modulos = inject(MODULOS);
  private readonly destruir = inject(DestroyRef);

  private readonly panel = viewChild<ElementRef<HTMLDialogElement>>('panel');
  private readonly titulo = viewChild<ElementRef<HTMLHeadingElement>>('titulo');
  private readonly pantallaAncha = inject(PANTALLA_ANCHA);
  protected readonly ancha = signal(this.pantallaAncha.matches);

  /** El título y la bajada salen del módulo de la URL: una sola fuente, la misma que el menú. */
  private readonly url = toSignal(
    this.router.events.pipe(filter(e => e instanceof NavigationEnd), map(() => this.router.url)),
    { initialValue: this.router.url });
  protected readonly moduloActual = computed(() => {
    const ruta = this.url().split(/[?#]/)[0].split('/')[1];
    return this.modulos.find(m => m.ruta === ruta) ?? null;
  });

  protected rolLegible(rol: string) {
    return ROLES[rol] ?? rol;
  }

  protected abrirMenu() {
    this.panel()?.nativeElement.showModal();
  }

  /** Al cerrar, el navegador devuelve el foco al botón que abrió el panel. */
  protected cerrarMenu() {
    this.panel()?.nativeElement.close();
  }

  protected pulsarEnPanel(evento: Event) {
    const panel = this.panel()!.nativeElement;
    if (!panel.open) return;
    const destino = evento.target as Element;
    // El contenido ocupa todo el panel: un clic cuyo destino es el propio <dialog> cayó en el fondo.
    if (destino === panel) return panel.close();
    const enlace = destino.closest('a');
    if (!enlace) return;
    panel.close();
    // El foco va al título de la pantalla, después de que ella haya tomado el suyo.
    const enfocar = () => { setTimeout(() => this.titulo()?.nativeElement.focus()); };
    // La pantalla en la que ya se está no navega (el router la descarta antes de llegar acá).
    if (enlace.getAttribute('aria-current') === 'page') return enfocar();
    this.router.events.pipe(filter(e => e instanceof NavigationEnd), take(1), takeUntilDestroyed(this.destruir))
      .subscribe(enfocar);
  }

  constructor() {
    // Entrar o salir cambia qué rutas existen: se vuelve a resolver la URL actual, sin recargar.
    // Las lecturas que esperaban conexión eran de la sesión anterior: se cancelan y el aviso se va.
    toObservable(this.sesion.sesion).pipe(skip(1)).subscribe(() => {
      this.conexion.cancelar();
      this.router.navigateByUrl(this.router.url, { onSameUrlNavigation: 'reload' });
    });

    const alCambiarAncho = (e: Event) => {
      this.ancha.set((e as MediaQueryListEvent).matches);
      // Al volver a escritorio no queda panel modal, velo ni scroll bloqueado.
      if (this.ancha()) this.cerrarMenu();
    };
    this.pantallaAncha.addEventListener('change', alCambiarAncho);
    this.destruir.onDestroy(() => this.pantallaAncha.removeEventListener('change', alCambiarAncho));
  }
}
