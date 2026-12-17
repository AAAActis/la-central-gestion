import { HttpErrorResponse } from '@angular/common/http';
import { Component, ElementRef, afterNextRender, inject, signal } from '@angular/core';
import { Aviso, AvisoFlotante } from '../../compartido/aviso-flotante';
import { CampoFormulario, Formulario, ValoresFormulario } from '../../compartido/formulario/formulario';
import { Marca } from '../../diseno/marca';
import { BotonTema } from '../../diseno/tema';
import { ApiLaCentral, mensajeDeError } from '../../nucleo/api';
import { SesionActual } from '../../nucleo/sesion';

/** Un ingreso fallido no dice cuál de los dos datos falló: no se confirma que un usuario existe. */
const CREDENCIALES = 'Usuario o contraseña incorrectos.';
/**
 * CA-003: un 5xx sin explicación también es «no responde»: el proxy de `ng serve` contesta 500 sin cuerpo con la
 * API caída. Un 5xx con su ProblemDetails viene de la API levantada: su `detail` se muestra (mensajeDeError).
 */
const SIN_CONEXION = 'No hay conexión con el servidor. Probá de nuevo.';

const CAMPOS: CampoFormulario[] = [
  { nombre: 'nombreUsuario', etiqueta: 'Usuario', obligatorio: true, autocompletar: 'username' },
  { nombre: 'contrasena', etiqueta: 'Contraseña', tipo: 'password', obligatorio: true, autocompletar: 'current-password' },
];

/**
 * Pantalla de acceso: tarjeta partida (formulario y panel de marca) sobre el fondo hexagonal (§5).
 * Los errores no van al formulario sino al aviso flotante: el acceso es donde el usuario reintenta.
 */
@Component({
  selector: 'app-login',
  imports: [AvisoFlotante, BotonTema, Formulario, Marca],
  styles: `
    :host {
      position: fixed; inset: 0; overflow-y: auto;
      display: grid; place-items: center; padding: calc(2 * var(--esp-32)) var(--esp-16) var(--esp-20);
    }
    app-boton-tema { position: absolute; top: var(--esp-16); right: var(--esp-16); }
    .acceso-tarjeta {
      display: grid; grid-template-columns: 1fr 1fr; width: min(var(--ancho-form), 100%);
      margin: 0; overflow: hidden; color: var(--tinta); box-shadow: var(--sombra);
    }
    .acceso-formulario { display: flex; flex-direction: column; justify-content: center; }
    .acceso-antetitulo { margin: 0 0 var(--esp-12); font-size: var(--t-etiqueta); color: var(--texto-2); }
    h1 { margin: 0 0 var(--esp-12); }
    .bajada { margin: 0 0 var(--esp-24); color: var(--texto-2); }
    .acceso-pie { margin: var(--esp-24) 0 0; padding-top: var(--esp-16); border-top: 1px solid var(--linea); font-size: var(--t-ayuda); color: var(--texto-2); }
    .acceso-marca {
      display: flex; flex-direction: column; gap: var(--esp-24); padding: var(--esp-24);
      background: var(--grafito); color: var(--blanco); border-left: var(--filete-marca) solid var(--rojo);
    }
    .acceso-marca h2 { margin: auto 0 0; font-size: var(--t-acceso); }
    .acceso-marca .bajada { margin: 0; color: var(--linea-2); }
    .acceso-marca .acceso-pie { margin-top: auto; padding: 0; border: 0; color: var(--linea-2); }
    /* Celular: una columna, la marca arriba y sin la presentación decorativa. */
    @media (max-width: 760px) {
      .acceso-tarjeta { grid-template-columns: 1fr; }
      .acceso-marca { order: -1; padding: var(--esp-16); border-left: 0; border-bottom: var(--filete-marca) solid var(--rojo); }
      .acceso-marca > :not(app-marca) { display: none; }
    }
  `,
  host: { class: 'fondo-hex' },
  template: `
    <div class="tarjeta acceso-tarjeta">
      <div class="tarjeta-cuerpo acceso-formulario">
        <p class="acceso-antetitulo">Sistema de gestión</p>
        <h1>Ingresar</h1>
        <p class="bajada">Ingresá tus datos para comenzar a trabajar.</p>
        <app-formulario [campos]="campos" [enviando]="enviando()" textoEnviar="Ingresar" textoEnviando="Ingresando…"
                        [enviarDestacado]="true" (enviar)="entrar($event)" />
        <p class="acceso-pie">Acceso para personal autorizado</p>
      </div>
      <div class="acceso-marca">
        <app-marca variante="completa" />
        <h2>Todo en orden. <br />Listos para seguir.</h2>
        <p class="bajada">Gestión comercial de <br />La Central Repuestos.</p>
        <p class="acceso-pie">La Central Repuestos</p>
      </div>
    </div>
    <app-boton-tema />
    <app-aviso-flotante [(mensaje)]="aviso" tipo="error" />
  `,
})
export class Login {
  private readonly api = inject(ApiLaCentral);
  private readonly sesion = inject(SesionActual);

  private readonly anfitrion = inject<ElementRef<HTMLElement>>(ElementRef);

  protected readonly campos = CAMPOS;
  readonly enviando = signal(false);
  /** Un objeto por intento: dos errores iguales seguidos se vuelven a anunciar (aviso-flotante.ts). */
  protected readonly aviso = signal<Aviso | null>(null);

  constructor() {
    const motivo = this.sesion.avisoAlCerrar();
    if (motivo) this.aviso.set({ texto: motivo });
    // Al salir o vencer la sesión, el botón que tenía el foco desaparece con el marco.
    afterNextRender(() => this.anfitrion.nativeElement.querySelector('input')?.focus());
  }

  entrar(valores: ValoresFormulario) {
    this.enviando.set(true);
    this.api.login(String(valores['nombreUsuario']), String(valores['contrasena'])).subscribe({
      next: s => this.sesion.iniciar(s),
      error: e => {
        const estado = e instanceof HttpErrorResponse ? e.status : null;
        const explicado = e instanceof HttpErrorResponse && !!e.error?.detail;
        const texto = estado === 401 ? CREDENCIALES
          : estado !== null && estado >= 500 && !explicado ? SIN_CONEXION : mensajeDeError(e);
        this.aviso.set({ texto });
        this.enviando.set(false);
      },
    });
  }
}
