import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { ComponentFixture, TestBed, fakeAsync, tick } from '@angular/core/testing';
import { AVISO_SESION_VENCIDA, SesionActual } from '../../nucleo/sesion';
import { Login } from './login';

describe('Login · pantalla de acceso (HU-UI-03)', () => {
  let fixture: ComponentFixture<Login>;
  let servidor: HttpTestingController;
  const raiz = () => fixture.nativeElement as HTMLElement;
  const aviso = () => raiz().querySelector<HTMLElement>('.aviso-flotante');
  const ingresar = () => raiz().querySelector<HTMLButtonElement>('button[type=submit]')!;

  /** El control asociado a la etiqueta, por su texto: lo que encuentra quien usa la pantalla. */
  function campo(etiqueta: string): HTMLInputElement {
    const label = Array.from(raiz().querySelectorAll('label')).find(l => l.textContent?.trim().startsWith(etiqueta))!;
    return (label.control ?? label.querySelector('input')) as HTMLInputElement;
  }

  function montar() {
    fixture = TestBed.createComponent(Login);
    fixture.detectChanges();
  }

  function intentar(usuario = 'admin', contrasena = 'mala') {
    for (const [input, valor] of [[campo('Usuario'), usuario], [campo('Contraseña'), contrasena]] as const) {
      input.value = valor;
      input.dispatchEvent(new Event('input'));
    }
    ingresar().click();
    fixture.detectChanges();
  }

  function responder(status: number, cuerpo: object | null = null) {
    servidor.expectOne('/api/acceso/login').flush(cuerpo, { status, statusText: 'x' });
    fixture.detectChanges();
  }

  // El aviso escribe su texto en el ciclo siguiente (aviso-flotante.ts).
  function escrito() {
    tick(0);
    fixture.detectChanges();
  }

  beforeEach(() => {
    sessionStorage.clear();
    TestBed.configureTestingModule({ imports: [Login], providers: [provideHttpClient(), provideHttpClientTesting()] });
    servidor = TestBed.inject(HttpTestingController);
  });

  afterEach(() => servidor.verify());

  it('un ingreso fallido va al aviso flotante de error y no dice cuál de los dos datos falló', fakeAsync(() => {
    montar();
    intentar();
    // Aunque el servidor dijera de más, la pantalla no confirma que el usuario existe.
    responder(401, { status: 401, detail: 'La contraseña de admin es incorrecta.' });
    escrito();

    expect(aviso()?.getAttribute('role')).toBe('alert');
    expect(aviso()?.textContent?.trim()).toBe('Usuario o contraseña incorrectos.');
    expect(raiz().querySelector('.error:not(.aviso-flotante)')).withContext('sin error suelto en la tarjeta').toBeNull();
  }));

  it('dos ingresos fallidos iguales dejan un solo aviso y lo vuelven a anunciar', fakeAsync(() => {
    montar();
    intentar();
    responder(401);
    escrito();

    intentar();
    responder(401);
    expect(aviso()?.textContent?.trim()).withContext('la región se vacía antes de reescribirse').toBe('');
    escrito();

    expect(raiz().querySelectorAll('.aviso-flotante').length).toBe(1);
    expect(aviso()?.textContent?.trim()).toBe('Usuario o contraseña incorrectos.');
  }));

  it('un error que no es de credenciales dice su motivo', fakeAsync(() => {
    montar();
    intentar();
    responder(0);
    escrito();

    expect(aviso()?.textContent).toContain('No hay conexión con el servidor');
  }));

  // 040 · CA-003: sin respuesta del servidor (o con el proxy sin poder llegarle), sin detalles técnicos.
  for (const [status, texto] of [
    [0, 'No hay conexión con el servidor. Probá de nuevo.'],
    [502, 'No hay conexión con el servidor. Probá de nuevo.'],
    [503, 'No hay conexión con el servidor. Probá de nuevo.'],
    [504, 'No hay conexión con el servidor. Probá de nuevo.'],
    // El proxy de `ng serve` responde 500 cuando la API está caída.
    [500, 'No hay conexión con el servidor. Probá de nuevo.'],
  ] as const) {
    it(`040 CA-003 · con estado ${status} lo dice sin detalles técnicos y deja reintentar`, fakeAsync(() => {
      montar();
      intentar();
      responder(status);
      escrito();
      expect(aviso()?.textContent?.trim()).toBe(texto);
      expect(ingresar().disabled).toBeFalse();
    }));
  }

  // Con la API levantada, un 500 trae su ProblemDetails: no es «sin conexión» y el motivo se muestra.
  it('un 500 de la API con su explicación la muestra, no dice que no hay conexión', fakeAsync(() => {
    montar();
    intentar();
    responder(500, { detail: 'Ocurrió un error inesperado. Si persiste, informá al administrador.' });
    escrito();
    expect(aviso()?.textContent?.trim()).toBe('Ocurrió un error inesperado. Si persiste, informá al administrador.');
    expect(ingresar().disabled).toBeFalse();
  }));

  // 040 · CA-004: cada campo vacío bloquea el envío y se señala; el otro, no.
  for (const [vacio, usuario, contrasena] of [['Usuario', '', 'clave'], ['Contraseña', 'admin', '']] as const) {
    it(`040 CA-004 · sin ${vacio} no envía y señala ese campo`, fakeAsync(() => {
      montar();
      intentar(usuario, contrasena);
      servidor.expectNone('/api/acceso/login');
      const marcados = Array.from(raiz().querySelectorAll<HTMLInputElement>('input[aria-invalid="true"]'));
      expect(marcados).toEqual([campo(vacio)]);
      expect(raiz().textContent).toContain('Este campo es obligatorio.');
      tick();
    }));
  }

  it('Ingresar es la única acción principal de la pantalla', () => {
    montar();
    const primarios = Array.from(raiz().querySelectorAll('button.primario'));
    expect(primarios).toEqual([ingresar()]);
    // El botón en carga guarda las dos etiquetas para no cambiar de ancho: cuenta la visible.
    expect(ingresar().querySelector('.boton-etiquetas > :not(.oculta)')?.textContent?.trim()).toBe('Ingresar');
  });

  it('mientras ingresa, el botón queda deshabilitado y ocupado, y no envía dos veces', fakeAsync(() => {
    montar();
    intentar();
    expect(ingresar().disabled).toBeTrue();
    expect(ingresar().getAttribute('aria-busy')).toBe('true');

    ingresar().click();
    fixture.detectChanges();
    expect(servidor.match('/api/acceso/login').length).withContext('pedidos de login').toBe(1);
  }));

  it('un ingreso envía lo que el usuario escribió en cada campo', async () => {
    montar();
    await fixture.whenStable(); // NgForm registra los controles en una microtarea.
    intentar('admin', 'buena');
    expect(servidor.expectOne('/api/acceso/login').request.body).toEqual({ nombreUsuario: 'admin', contrasena: 'buena' });
  });

  it('un ingreso correcto inicia la sesión con lo que devuelve la API', () => {
    montar();
    intentar('admin', 'buena');
    const sesion = { token: 't', nombreUsuario: 'admin', rol: 'ADMINISTRADOR', sucursalId: 1 };
    responder(200, sesion);
    expect(TestBed.inject(SesionActual).sesion()).toEqual(sesion);
  });

  it('CA-002 · si la sesión anterior venció, la pantalla de acceso lo informa', fakeAsync(() => {
    TestBed.inject(SesionActual).cerrar(AVISO_SESION_VENCIDA);
    montar();
    escrito();

    expect(aviso()?.textContent?.trim()).toBe(AVISO_SESION_VENCIDA);
  }));

  it('al abrirse, el foco queda en Usuario: después de Salir o de un vencimiento no se pierde', async () => {
    montar();
    await fixture.whenStable();
    expect(document.activeElement).toBe(campo('Usuario'));
  });

  it('la contraseña no se ve y los dos campos los completa el gestor de contraseñas', () => {
    montar();
    expect(campo('Contraseña').type).toBe('password');
    expect(campo('Usuario').getAttribute('autocomplete')).toBe('username');
    expect(campo('Contraseña').getAttribute('autocomplete')).toBe('current-password');
  });

  it('la tarjeta lleva el panel con la marca en su variante completa', () => {
    montar();
    expect(raiz().querySelector('app-marca .logo.completa')).not.toBeNull();
  });

  // Textos copiados de docs/diseno/referencias/01-acceso.png.
  it('el formulario lleva su título, la bajada y el pie de la referencia', () => {
    montar();
    const formulario = raiz().querySelector<HTMLElement>('.acceso-formulario');
    expect(formulario).withContext('la columna del formulario').not.toBeNull();
    expect(formulario?.querySelector('h1')?.textContent?.trim()).toBe('Ingresar');
    expect(formulario?.querySelector('.acceso-antetitulo')?.textContent?.trim()).toBe('Sistema de gestión');
    expect(formulario?.querySelector('.bajada')?.textContent?.trim()).toBe('Ingresá tus datos para comenzar a trabajar.');
    expect(formulario?.querySelector('.acceso-pie')?.textContent?.trim()).toBe('Acceso para personal autorizado');
  });

  it('el panel de la marca lleva su título, su bajada y su pie', () => {
    montar();
    const panel = raiz().querySelector<HTMLElement>('.acceso-marca')!;
    expect(panel.querySelector('h2')?.textContent?.replace(/\s+/g, ' ').trim()).toBe('Todo en orden. Listos para seguir.');
    expect(panel.querySelector('.bajada')?.textContent?.replace(/\s+/g, ' ').trim()).toBe('Gestión comercial de La Central Repuestos.');
    expect(panel.querySelector('.acceso-pie')?.textContent?.trim()).toBe('La Central Repuestos');
  });

  it('Ingresar ocupa todo el ancho del formulario y lleva una flecha', () => {
    montar();
    const formulario = ingresar().closest('form')!;
    expect(ingresar().getBoundingClientRect().width).toBeCloseTo(formulario.getBoundingClientRect().width, 0);
    expect(ingresar().querySelector('svg[aria-hidden="true"]')).withContext('la flecha es decorativa').not.toBeNull();
  });
});
