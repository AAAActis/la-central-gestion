import { TestBed } from '@angular/core/testing';
import { BotonTema, CLAVE_TEMA, Tema } from './tema';

describe('Tema · claro y oscuro', () => {
  const atributo = () => document.documentElement.dataset['tema'];

  beforeEach(() => localStorage.removeItem(CLAVE_TEMA));
  afterEach(() => {
    localStorage.removeItem(CLAVE_TEMA);
    delete document.documentElement.dataset['tema'];
  });

  it('sin una elección guardada arranca con el del sistema', () => {
    const delSistema = matchMedia('(prefers-color-scheme: dark)').matches ? 'oscuro' : 'claro';
    TestBed.inject(Tema);
    expect(atributo()).toBe(delSistema);
  });

  for (const guardado of ['claro', 'oscuro']) {
    it(`arranca con el elegido antes (${guardado})`, () => {
      localStorage.setItem(CLAVE_TEMA, guardado);
      TestBed.inject(Tema);
      expect(atributo()).toBe(guardado);
    });
  }

  it('el botón alterna el tema, lo recuerda y dice si está activado', () => {
    localStorage.setItem(CLAVE_TEMA, 'claro');
    const fixture = TestBed.createComponent(BotonTema);
    fixture.detectChanges();
    const boton = (fixture.nativeElement as HTMLElement).querySelector('button')!;
    expect(boton.getAttribute('aria-pressed')).toBe('false');

    boton.click();
    fixture.detectChanges();
    expect(atributo()).toBe('oscuro');
    expect(localStorage.getItem(CLAVE_TEMA)).toBe('oscuro');
    expect(boton.getAttribute('aria-pressed')).toBe('true');

    boton.click();
    fixture.detectChanges();
    expect(atributo()).toBe('claro');
    expect(localStorage.getItem(CLAVE_TEMA)).toBe('claro');
  });

  it('si el navegador no deja guardar, el tema cambia igual', () => {
    const tema = TestBed.inject(Tema);
    spyOn(Storage.prototype, 'setItem').and.throwError('sin almacenamiento');
    const antes = tema.oscuro();
    tema.alternar();
    expect(tema.oscuro()).toBe(!antes);
    expect(atributo()).toBe(antes ? 'claro' : 'oscuro');
  });
});
