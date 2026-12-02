import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { ComponentFixture, TestBed, fakeAsync, tick } from '@angular/core/testing';
import { ArticuloResultado, FichaArticulo } from '../../nucleo/api';
import { Articulos } from './articulos';

/** 058 CA-002 · la alícuota de IVA por defecto del artículo, en su ficha. Datos inventados. */
describe('Articulos · 058 · alícuota de IVA', () => {
  let fixture: ComponentFixture<Articulos>;
  let servidor: HttpTestingController;
  const raiz = () => fixture.nativeElement as HTMLElement;

  const FICHA: FichaArticulo = {
    id: 7, codigoInterno: 'LC-000007', nombre: 'Pan rallado', activo: true, costoVigente: null, ultimoProveedorId: null,
    codigos: [], precios: [], motivoBaja: null, totalExistencias: 0, existencias: [], alicuotaIva: 10.5,
  };

  function estable() {
    fixture.detectChanges();
    tick();
    fixture.detectChanges();
  }

  function abrirFicha(ficha: FichaArticulo = FICHA) {
    fixture.componentInstance.verFicha({ id: ficha.id } as ArticuloResultado);
    servidor.expectOne(`/api/articulos/${ficha.id}`).flush(ficha);
    estable();
  }

  function boton(texto: string) {
    const b = Array.from(raiz().querySelectorAll('button')).find(x => x.textContent!.trim() === texto);
    expect(b).withContext(`botón «${texto}»`).toBeDefined();
    return b;
  }
  const desplegable = () => raiz().querySelector('select[name="alicuotaIva"]') as HTMLSelectElement | null;

  beforeEach(() => {
    TestBed.configureTestingModule({ imports: [Articulos], providers: [provideHttpClient(), provideHttpClientTesting()] });
    servidor = TestBed.inject(HttpTestingController);
    fixture = TestBed.createComponent(Articulos);
    fixture.detectChanges();
  });

  afterEach(() => {
    servidor.match(r => r.url.endsWith('/historial-compras'));
    servidor.verify();
  });

  it('CA-002: la ficha muestra la alícuota del artículo', fakeAsync(() => {
    abrirFicha();

    expect(raiz().querySelector('[data-alicuota]')?.textContent).toContain('10,5 %');
    expect(desplegable()).toBeNull();
  }));

  it('CA-002: sin dato, la ficha muestra 21 % (D-S7-29)', fakeAsync(() => {
    abrirFicha({ ...FICHA, alicuotaIva: undefined });

    expect(raiz().querySelector('[data-alicuota]')?.textContent).toContain('21 %');
  }));

  it('CA-001 y CA-002: cambiarla ofrece las configuradas y guarda la elegida', fakeAsync(() => {
    abrirFicha();

    boton('Cambiar alícuota')?.click();
    servidor.expectOne('/api/iva/alicuotas').flush([27, 21, 10.5]);
    estable();
    expect(Array.from(desplegable()!.options).map(o => o.textContent!.trim())).toEqual(['27 %', '21 %', '10,5 %']);
    desplegable()!.value = desplegable()!.options[1].value;
    desplegable()!.dispatchEvent(new Event('change'));
    estable();
    boton('Guardar alícuota')?.click();

    const pedido = servidor.expectOne('/api/articulos/7/alicuota-iva');
    expect(pedido.request.method).toBe('PUT');
    expect(pedido.request.body).toEqual({ alicuotaIva: 21 });
    pedido.flush(null, { status: 204, statusText: 'No Content' });
    servidor.expectOne('/api/articulos/7').flush({ ...FICHA, alicuotaIva: 21 });
    estable();
    expect(raiz().querySelector('[data-alicuota]')?.textContent).toContain('21 %');
    expect(desplegable()).toBeNull();
  }));

  it('CA-002: si la API la rechaza, muestra el error y no la da por guardada', fakeAsync(() => {
    abrirFicha();
    boton('Cambiar alícuota')?.click();
    servidor.expectOne('/api/iva/alicuotas').flush([21, 10.5]);
    estable();
    // El desplegable arranca en la del artículo: guardar sin tocarlo no la cambia a 21 %.
    expect(desplegable()!.selectedOptions[0].textContent!.trim()).toBe('10,5 %');
    boton('Guardar alícuota')?.click();

    const pedido = servidor.expectOne('/api/articulos/7/alicuota-iva');
    expect(pedido.request.body).toEqual({ alicuotaIva: 10.5 });
    pedido.flush({ detail: 'Esa alícuota no está habilitada.' }, { status: 400, statusText: 'Bad Request' });
    estable();

    expect(raiz().querySelector('[role="alert"]')?.textContent).toContain('Esa alícuota no está habilitada.');
    expect(desplegable()).not.toBeNull();
  }));

  it('CA-002: si no llega la lista de alícuotas, lo dice', fakeAsync(() => {
    abrirFicha();
    boton('Cambiar alícuota')?.click();

    servidor.expectOne('/api/iva/alicuotas').flush({ detail: 'No se pudieron leer las alícuotas.' }, { status: 500, statusText: 'Server Error' });
    estable();

    expect(raiz().querySelector('[role="alert"]')?.textContent).toContain('No se pudieron leer las alícuotas.');

    // Al reintentar, el error viejo se va.
    boton('Cambiar alícuota')?.click();
    estable();
    expect(raiz().querySelector('[role="alert"]')).toBeNull();
    servidor.expectOne('/api/iva/alicuotas').flush([21, 10.5]);
  }));
});
