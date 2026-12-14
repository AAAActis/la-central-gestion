import { Component } from '@angular/core';
import { ComponentFixture, TestBed } from '@angular/core/testing';
import { HttpClient, provideHttpClient, withInterceptors } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { Router, provideRouter } from '@angular/router';
import { App, PANTALLA_ANCHA } from './app';
import { appConfig } from './app.config';
import { rutasDe } from './app.routes';
import { MODULOS_DEL_SISTEMA } from './modulos';
import { MODULOS, Modulo } from './nucleo/acceso';
import { AVISO_SESION_VENCIDA, SesionActual, agregarToken } from './nucleo/sesion';

@Component({ template: '<p id="pantalla-admin">Pantalla de administrador</p>' })
class PantallaDeAdministrador {}

/** Un módulo exclusivo de ADMINISTRADOR. Solo existe en el test: no hay pantalla de usuarios. */
const SOLO_ADMINISTRADOR: Modulo = {
  ruta: 'solo-administrador', titulo: 'Solo administrador', roles: ['ADMINISTRADOR'], componente: PantallaDeAdministrador,
};

async function armar(modulos: readonly Modulo[]): Promise<ComponentFixture<App>> {
  TestBed.configureTestingModule({
    imports: [App],
    providers: [
      provideRouter(rutasDe(modulos)),
      { provide: MODULOS, useValue: modulos },
      provideHttpClient(withInterceptors([agregarToken])),
      provideHttpClientTesting(),
    ],
  });
  const fixture = TestBed.createComponent(App);
  fixture.autoDetectChanges();
  await fixture.whenStable();
  return fixture;
}

function entrarComo(rol: string, nombreUsuario = 'prueba') {
  TestBed.inject(SesionActual).iniciar({ token: 'token-de-prueba', nombreUsuario, rol, sucursalId: 1 });
}

async function ir(fixture: ComponentFixture<App>, url: string) {
  await TestBed.inject(Router).navigateByUrl(url);
  await fixture.whenStable();
}

function enlacesDelMenu(fixture: ComponentFixture<App>): HTMLAnchorElement[] {
  return Array.from((fixture.nativeElement as HTMLElement).querySelectorAll<HTMLAnchorElement>('header nav a'));
}

function enlace(fixture: ComponentFixture<App>, titulo: string): HTMLAnchorElement | undefined {
  return enlacesDelMenu(fixture).find(a => a.textContent?.trim() === titulo);
}

function pantalla(fixture: ComponentFixture<App>, selector: string): Element | null {
  return (fixture.nativeElement as HTMLElement).querySelector(`main ${selector}`);
}

describe('App · marco común y navegación (HU-UI-01)', () => {
  // La sesión se guarda en sessionStorage (HU-UI-03): sin limpiarlo, un test hereda la del anterior.
  beforeEach(() => sessionStorage.clear());

  describe('con los módulos del sistema', () => {
    let fixture: ComponentFixture<App>;

    beforeEach(async () => {
      fixture = await armar(MODULOS_DEL_SISTEMA);
    });

    it('sin sesión muestra el login y no muestra el menú', async () => {
      await ir(fixture, '/factura-compra');
      expect(pantalla(fixture, 'app-login')).not.toBeNull();
      expect(pantalla(fixture, 'app-factura-compra')).toBeNull();
      expect((fixture.nativeElement as HTMLElement).querySelector('header')).toBeNull();
    });

    it('al iniciar sesión abre el primer módulo habilitado', async () => {
      await ir(fixture, '/');
      entrarComo('OPERADOR');
      await fixture.whenStable();
      expect(pantalla(fixture, 'app-articulos')).not.toBeNull();
      expect(TestBed.inject(Router).url).toBe('/articulos');
    });

    it('CA1 · con sesión, el menú muestra los módulos habilitados con su ruta', async () => {
      entrarComo('OPERADOR');
      await ir(fixture, '/articulos');
      const enlaces = enlacesDelMenu(fixture);
      expect(enlaces.map(a => a.textContent?.trim())).toEqual(['Artículos', 'Clientes', 'Proveedores', 'Factura de compra', 'Compras registradas', 'Nota de crédito de proveedor', 'Notas de crédito registradas', 'Factura de venta', 'Ventas registradas', 'Transferencia de stock', 'Vincular catálogo', 'Comparador de precios']);
      expect(enlaces.map(a => a.getAttribute('href'))).toEqual(['/articulos', '/clientes', '/proveedores', '/factura-compra', '/compras-registradas', '/nota-credito-compra', '/notas-credito-registradas', '/factura-venta', '/ventas-registradas', '/transferencias', '/vinculacion', '/comparador']);
    });

    it('CA1 · marca el módulo en el que está el usuario', async () => {
      entrarComo('OPERADOR');
      await ir(fixture, '/factura-compra');
      const activos = enlacesDelMenu(fixture).filter(a => a.getAttribute('aria-current') === 'page');
      expect(activos.map(a => a.textContent?.trim())).toEqual(['Factura de compra']);
    });

    // Sin valores de color (CLAUDE.md, Frontend): lo que importa es que el activo se distinga.
    it('CA1 · la marca se ve: solo el módulo activo lleva la clase, y se distingue del resto', async () => {
      entrarComo('OPERADOR');
      await ir(fixture, '/factura-compra');
      const activo = enlace(fixture, 'Factura de compra')!;
      const otro = enlace(fixture, 'Artículos')!;
      expect(activo.classList).toContain('activo');
      expect(otro.classList).not.toContain('activo');
      expect(getComputedStyle(activo).backgroundColor).not.toBe(getComputedStyle(otro).backgroundColor);
    });

    it('cada módulo del menú lleva su ícono decorativo junto al nombre', async () => {
      entrarComo('OPERADOR');
      await ir(fixture, '/articulos');
      for (const a of enlacesDelMenu(fixture))
        expect(a.querySelector('svg[aria-hidden="true"]')).withContext(a.textContent ?? '').not.toBeNull();
    });

    it('«Saltar al contenido» lleva el foco al contenido sin cambiar de pantalla', async () => {
      document.body.appendChild(fixture.nativeElement);
      entrarComo('OPERADOR');
      await ir(fixture, '/factura-compra');
      const raiz = fixture.nativeElement as HTMLElement;

      raiz.querySelector<HTMLAnchorElement>('.saltar')!.click();
      await fixture.whenStable();

      expect(document.activeElement).toBe(raiz.querySelector('main'));
      expect(TestBed.inject(Router).url).toBe('/factura-compra');
      raiz.remove();
    });

    it('CA3 · cambiar de sección por el menú no recarga la aplicación ni pierde la sesión', async () => {
      entrarComo('OPERADOR');
      await ir(fixture, '/articulos');
      const encabezado = (fixture.nativeElement as HTMLElement).querySelector('header');

      const aFactura = enlace(fixture, 'Factura de compra');
      expect(aFactura).withContext('enlace a Factura de compra').toBeDefined();
      aFactura?.click();
      await fixture.whenStable();

      expect(TestBed.inject(Router).url).toBe('/factura-compra');
      expect(pantalla(fixture, 'app-factura-compra')).not.toBeNull();
      expect(pantalla(fixture, 'app-articulos')).toBeNull();
      expect((fixture.nativeElement as HTMLElement).querySelector('header')).toBe(encabezado);
      expect(TestBed.inject(SesionActual).sesion()?.token).toBe('token-de-prueba');

      enlace(fixture, 'Artículos')?.click();
      await fixture.whenStable();
      expect(pantalla(fixture, 'app-articulos')).not.toBeNull();
      expect(TestBed.inject(SesionActual).sesion()?.token).toBe('token-de-prueba');
    });

    it('una ruta que no existe lleva al primer módulo habilitado', async () => {
      entrarComo('OPERADOR');
      await ir(fixture, '/no-existe');
      expect(TestBed.inject(Router).url).toBe('/articulos');
    });

    it('Salir cierra la sesión y vuelve al login', async () => {
      entrarComo('OPERADOR');
      await ir(fixture, '/articulos');
      const salir = Array.from((fixture.nativeElement as HTMLElement).querySelectorAll('header button'))
        .find(b => b.textContent?.trim() === 'Salir') as HTMLButtonElement;

      salir.click();
      await fixture.whenStable();

      expect(TestBed.inject(SesionActual).sesion()).toBeNull();
      expect(pantalla(fixture, 'app-login')).not.toBeNull();
      expect(pantalla(fixture, 'app-articulos')).toBeNull();
      // El botón Salir desaparece con el marco: el foco no puede quedar en la nada.
      const usuario = Array.from((fixture.nativeElement as HTMLElement).querySelectorAll('app-login label'))
        .find(l => l.textContent?.trim() === 'Usuario') as HTMLLabelElement | undefined;
      expect(document.activeElement).toBe(usuario?.control ?? null);
    });

    it('el encabezado lleva la marca compacta, el usuario con su rol y Salir; abajo va el pie', async () => {
      entrarComo('OPERADOR', 'mostrador');
      await ir(fixture, '/articulos');
      const encabezado = (fixture.nativeElement as HTMLElement).querySelector('header')!;
      expect(encabezado.querySelector('app-marca .logo.compacta')).not.toBeNull();
      expect(encabezado.textContent).toContain('mostrador');
      expect((fixture.nativeElement as HTMLElement).querySelector('footer')?.textContent).toContain('La Central Repuestos');
    });

    // Referencias 02 y 09: el nombre arriba y el rol abajo, como se lee, no en mayúsculas.
    it('el usuario va en dos líneas: el nombre arriba y el rol abajo', async () => {
      entrarComo('ADMINISTRADOR', 'mostrador');
      await ir(fixture, '/articulos');
      const usuario = (fixture.nativeElement as HTMLElement).querySelector('header .usuario')!;
      const nombre = usuario.querySelector<HTMLElement>('.usuario-nombre');
      const rol = usuario.querySelector<HTMLElement>('.usuario-rol');
      expect(nombre?.textContent?.trim()).toBe('mostrador');
      expect(rol?.textContent?.trim()).toBe('Administrador');
      expect(rol?.getBoundingClientRect().top ?? 0).withContext('el rol, debajo del nombre').toBeGreaterThanOrEqual(nombre?.getBoundingClientRect().bottom ?? 1);
    });

    // El backend devuelve DESCONOCIDO para un rol que no es ninguno de los dos (AuthenticarUsuarioCase.cs).
    it('un rol que el encabezado no conoce se muestra como lo devolvió el servidor', async () => {
      entrarComo('DESCONOCIDO', 'mostrador');
      await fixture.whenStable().catch(() => undefined);
      const rol = (fixture.nativeElement as HTMLElement).querySelector('header .usuario-rol');
      expect(rol?.textContent?.trim()).toBe('DESCONOCIDO');
    });

    // Sin sesión, la ruta de un módulo muestra el login con la misma URL (app.routes.ts).
    it('sin sesión, sobre el acceso no aparecen el título ni la bajada del módulo de la URL', async () => {
      await ir(fixture, '/articulos');
      expect(pantalla(fixture, 'app-login')).not.toBeNull();
      const titulos = Array.from((fixture.nativeElement as HTMLElement).querySelectorAll('main h1'));
      expect(titulos.map(h => h.textContent?.trim())).toEqual(['Ingresar']);
      expect(pantalla(fixture, '.pantalla-encabezado')).toBeNull();
    });

    it('con la URL escrita a mano con parámetros, la pantalla conserva su título', async () => {
      entrarComo('OPERADOR');
      await ir(fixture, '/articulos?x=1#y');
      const titulos = Array.from((fixture.nativeElement as HTMLElement).querySelectorAll('main h1'));
      expect(titulos.map(h => h.textContent?.trim())).toEqual(['Artículos']);
    });

    it('cada pantalla lleva su título y, si tiene referencia, su bajada', async () => {
      entrarComo('OPERADOR');
      const casos: [string, string, string | null][] = [
        ['/articulos', 'Artículos', 'Buscá repuestos por nombre o código y consultá su ficha.'],
        ['/factura-compra', 'Factura de compra', 'Cargá el comprobante y asigná una sucursal de destino a cada artículo.'],
        ['/clientes', 'Clientes', null],
      ];
      for (const [url, titulo, bajada] of casos) {
        await ir(fixture, url);
        const titulos = Array.from((fixture.nativeElement as HTMLElement).querySelectorAll('main h1'));
        expect(titulos.map(h => h.textContent?.trim())).withContext(url).toEqual([titulo]);
        expect(pantalla(fixture, '.bajada')?.textContent?.trim() ?? null).withContext(url).toBe(bajada);
      }
    });

    for (const ancho of [1024, 768, 480]) {
      it(`CA4 · a ${ancho} px de ancho, el menú y el contenido no desbordan a lo ancho`, async () => {
        const raiz = fixture.nativeElement as HTMLElement;
        raiz.style.display = 'block';
        raiz.style.width = `${ancho}px`;
        entrarComo('ADMINISTRADOR', 'un nombre de usuario bastante largo');
        for (const url of ['/articulos', '/factura-compra']) {
          await ir(fixture, url);
          expect(raiz.scrollWidth).withContext(url).toBeLessThanOrEqual(raiz.clientWidth);
          expect(raiz.querySelector('header')!.scrollWidth).withContext(url).toBeLessThanOrEqual(ancho);
        }
      });
    }
  });

  describe('CA2 · con un módulo exclusivo de ADMINISTRADOR', () => {
    let fixture: ComponentFixture<App>;

    beforeEach(async () => {
      fixture = await armar([...MODULOS_DEL_SISTEMA, SOLO_ADMINISTRADOR]);
    });

    it('el administrador lo ve en el menú y puede abrirlo', async () => {
      entrarComo('ADMINISTRADOR');
      await ir(fixture, '/solo-administrador');
      expect(enlacesDelMenu(fixture).map(a => a.textContent?.trim())).toContain('Solo administrador');
      expect(pantalla(fixture, '#pantalla-admin')).not.toBeNull();
    });

    it('el operador no lo ve en el menú, y si escribe la ruta queda en su primer módulo', async () => {
      entrarComo('OPERADOR');
      await ir(fixture, '/solo-administrador');
      expect(enlacesDelMenu(fixture).map(a => a.textContent?.trim())).not.toContain('Solo administrador');
      expect(pantalla(fixture, '#pantalla-admin')).toBeNull();
      expect(TestBed.inject(Router).url).toBe('/articulos');
    });
  });
});

describe('App · menú desplegable (pantallas angostas)', () => {
  /** El ancho se maneja con un doble de MediaQueryList: el navegador de las pruebas no se redimensiona. */
  class AnchoDePrueba extends EventTarget {
    matches = false;
    cambiar(ancha: boolean) {
      this.matches = ancha;
      this.dispatchEvent(Object.assign(new Event('change'), { matches: ancha }));
    }
  }

  let fixture: ComponentFixture<App>;
  let ancho: AnchoDePrueba;
  const raiz = () => fixture.nativeElement as HTMLElement;
  const panel = () => raiz().querySelector<HTMLDialogElement>('.panel-menu')!;
  const boton = (nombre: string) => raiz().querySelector<HTMLButtonElement>(`button[aria-label="${nombre}"]`)!;
  /** El foco al título se pide con un setTimeout, después de la navegación. */
  const esperar = () => new Promise(r => setTimeout(r, 20));

  beforeEach(async () => {
    sessionStorage.clear();
    ancho = new AnchoDePrueba();
    TestBed.overrideProvider(PANTALLA_ANCHA, { useValue: ancho });
    fixture = await armar(MODULOS_DEL_SISTEMA);
    document.body.appendChild(raiz());
    entrarComo('OPERADOR');
    await ir(fixture, '/articulos');
    boton('Abrir menú').focus();
    boton('Abrir menú').click();
  });

  afterEach(() => {
    panel()?.close();
    raiz().remove();
  });

  it('«Abrir menú» lo abre como modal, con el foco adentro y el fondo sin scroll', () => {
    expect(panel().matches(':modal')).toBeTrue();
    expect(panel().contains(document.activeElement)).toBeTrue();
    expect(getComputedStyle(document.documentElement).overflowY).toBe('hidden');
  });

  it('«Cerrar menú» lo cierra, devuelve el foco al botón que lo abrió y libera el scroll', () => {
    boton('Cerrar menú').click();
    expect(panel().open).toBeFalse();
    expect(document.activeElement).toBe(boton('Abrir menú'));
    expect(getComputedStyle(document.documentElement).overflowY).not.toBe('hidden');
  });

  it('Escape lo cierra', () => {
    panel().dispatchEvent(new KeyboardEvent('keydown', { key: 'Escape', cancelable: true, bubbles: true }));
    expect(panel().open).toBeFalse();
  });

  it('un clic en el fondo lo cierra; uno dentro del panel, no', () => {
    panel().querySelector<HTMLElement>('.panel-cabecera')!.click();
    expect(panel().open).toBeTrue();
    // El clic en el velo llega con el propio <dialog> como destino.
    panel().click();
    expect(panel().open).toBeFalse();
  });

  it('elegir un destino lo cierra, navega y deja el foco en el título de la pantalla nueva', async () => {
    enlace(fixture, 'Clientes')!.click();
    await fixture.whenStable();
    await esperar();
    expect(panel().open).toBeFalse();
    expect(TestBed.inject(Router).url).toBe('/clientes');
    expect(document.activeElement).toBe(raiz().querySelector('main h1'));
  });

  it('elegir la pantalla en la que ya se está también lo cierra y enfoca el título', async () => {
    enlace(fixture, 'Artículos')!.click();
    await fixture.whenStable();
    await esperar();
    expect(panel().open).toBeFalse();
    expect(document.activeElement).toBe(raiz().querySelector('main h1'));
  });

  it('con el panel cerrado (escritorio), un clic en un enlace del menú no mueve el foco al título', async () => {
    panel().close();
    enlace(fixture, 'Clientes')!.click();
    await fixture.whenStable();
    await esperar();
    expect(TestBed.inject(Router).url).toBe('/clientes');
    expect(document.activeElement).not.toBe(raiz().querySelector('main h1'));
  });

  it('al pasar a escritorio se cierra y deja de ser un diálogo', async () => {
    ancho.cambiar(true);
    await fixture.whenStable();
    expect(panel().open).toBeFalse();
    expect(panel().getAttribute('role')).toBe('none');
    expect(getComputedStyle(document.documentElement).overflowY).not.toBe('hidden');
  });

  it('al destruirse, quita el listener que escucha el cambio de ancho', () => {
    const quitar = spyOn(ancho, 'removeEventListener').and.callThrough();
    // El listener que se quita tiene que ser el mismo que se registró (la app ya está creada: se lo mira por el contrato).
    const registrado = spyOn(ancho, 'addEventListener').and.callThrough();
    const otra = TestBed.createComponent(App);
    otra.detectChanges();
    const escucha = registrado.calls.mostRecent().args[1];
    otra.destroy();
    expect(quitar).toHaveBeenCalledWith('change', escucha);
  });

  it('si la sesión termina con el panel abierto, no queda el scroll bloqueado', async () => {
    TestBed.inject(SesionActual).cerrar();
    await fixture.whenStable();
    expect(raiz().querySelector('header')).toBeNull();
    expect(getComputedStyle(document.documentElement).overflowY).not.toBe('hidden');
  });
});

describe('App · control de sesión (HU-UI-03)', () => {
  // La sesión se guarda en sessionStorage (HU-UI-03): sin limpiarlo, un test hereda la del anterior.
  beforeEach(() => sessionStorage.clear());

  let fixture: ComponentFixture<App>;

  beforeEach(async () => {
    fixture = await armar(MODULOS_DEL_SISTEMA);
  });

  function enLogin() {
    return pantalla(fixture, 'app-login') !== null && (fixture.nativeElement as HTMLElement).querySelector('header') === null;
  }

  it('F5 · recargar la página no pierde la sesión ni la pantalla', async () => {
    entrarComo('OPERADOR');
    await ir(fixture, '/factura-compra');

    TestBed.resetTestingModule();
    const recargada = await armar(MODULOS_DEL_SISTEMA);
    await ir(recargada, '/factura-compra');

    expect((recargada.nativeElement as HTMLElement).querySelector('main app-factura-compra')).not.toBeNull();
    expect((recargada.nativeElement as HTMLElement).querySelector('header')).not.toBeNull();
  });

  it('CA-002 · si la API rechaza el token vencido, vuelve al ingreso e informa que la sesión venció', async () => {
    entrarComo('OPERADOR');
    await ir(fixture, '/articulos');

    TestBed.inject(HttpClient).get('/api/articulos').subscribe({ error: () => {} });
    TestBed.inject(HttpTestingController).expectOne('/api/articulos').flush(null, { status: 401, statusText: 'Unauthorized' });
    await fixture.whenStable();

    expect(enLogin()).toBeTrue();
    expect(pantalla(fixture, '.aviso-flotante')?.textContent?.trim()).toBe(AVISO_SESION_VENCIDA);
  });

  it('CA-003 · sin sesión, escribir la dirección de una pantalla interna lleva al ingreso', async () => {
    await ir(fixture, '/articulos');
    expect(enLogin()).toBeTrue();
    expect(pantalla(fixture, 'app-articulos')).toBeNull();
  });

  it('CA-004 · después de Salir, volver a la pantalla anterior no deja seguir operando', async () => {
    entrarComo('OPERADOR');
    await ir(fixture, '/factura-compra');
    TestBed.inject(SesionActual).cerrar();
    await fixture.whenStable();

    await ir(fixture, '/factura-compra');
    expect(enLogin()).toBeTrue();
    expect(pantalla(fixture, 'app-factura-compra')).toBeNull();
  });
});

describe('appConfig · el cableado real de la aplicación', () => {
  // La sesión se guarda en sessionStorage (HU-UI-03): sin limpiarlo, un test hereda la del anterior.
  beforeEach(() => sessionStorage.clear());

  it('con los providers de producción, el menú del operador lleva a Artículos, Clientes, Proveedores y Factura de compra', async () => {
    TestBed.configureTestingModule({ imports: [App], providers: [...appConfig.providers, provideHttpClientTesting()] });
    const fixture = TestBed.createComponent(App);
    fixture.autoDetectChanges();
    entrarComo('OPERADOR');
    await ir(fixture, '/factura-compra');

    expect(enlacesDelMenu(fixture).map(a => a.getAttribute('href'))).toEqual(['/articulos', '/clientes', '/proveedores', '/factura-compra', '/compras-registradas', '/nota-credito-compra', '/notas-credito-registradas', '/factura-venta', '/ventas-registradas', '/transferencias', '/vinculacion', '/comparador']);
    expect(pantalla(fixture, 'app-factura-compra')).not.toBeNull();
  });
});
