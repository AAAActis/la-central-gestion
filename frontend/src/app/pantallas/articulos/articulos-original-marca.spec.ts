import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { ComponentFixture, TestBed, fakeAsync, tick } from '@angular/core/testing';
import { ArticuloResultado, FichaArticulo } from '../../nucleo/api';
import { SesionActual } from '../../nucleo/sesion';
import { Articulos } from './articulos';

/** 046 · C4 (D-S8-01): código original y marca en la ficha, el alta, la modificación y la lista. */
describe('Articulos · código original y marca', () => {
  let fixture: ComponentFixture<Articulos>;
  let servidor: HttpTestingController;
  const raiz = () => fixture.nativeElement as HTMLElement;

  const SIN: FichaArticulo = {
    id: 7, codigoInterno: 'LC-000007', nombre: 'Filtro', activo: true, costoVigente: null, ultimoProveedorId: null,
    codigos: [], precios: [], motivoBaja: null, totalExistencias: 0, existencias: [],
    codigoOriginal: null, marca: null,
  };
  const CON: FichaArticulo = { ...SIN, codigoOriginal: 'W712', marca: 'Mann' };

  // ngModel escribe en el ciclo siguiente.
  function estable() {
    fixture.detectChanges();
    tick();
    fixture.detectChanges();
  }

  function abrirFicha(ficha: FichaArticulo) {
    fixture.componentInstance.verFicha({ id: ficha.id } as ArticuloResultado);
    servidor.expectOne('/api/articulos/7').flush(ficha);
    estable();
  }

  const campo = (nombre: string) => raiz().querySelector<HTMLInputElement>(`input[name="${nombre}"]`)!;

  function escribir(nombre: string, valor: string) {
    campo(nombre).value = valor;
    campo(nombre).dispatchEvent(new Event('input'));
  }

  function enviar(input: string) {
    campo(input).closest('form')!.dispatchEvent(new Event('submit'));
  }

  function modificacion(ficha: FichaArticulo, cambios: () => void = () => {}) {
    abrirFicha(ficha);
    cambios();
    enviar('mNombre');
    const pedido = servidor.expectOne(r => r.method === 'PUT' && r.url === '/api/articulos/7');
    pedido.flush(null);
    servidor.expectOne('/api/articulos/7').flush(ficha);
    return pedido.request.body;
  }

  function alta(cambios: () => void) {
    fixture.componentInstance.abrirAlta();
    estable();
    escribir('nombre', 'Filtro');
    cambios();
    enviar('nombre');
    const pedido = servidor.expectOne(r => r.method === 'POST' && r.url === '/api/articulos');
    pedido.flush({ id: 7, codigoInterno: 'LC-000007' });
    servidor.expectOne('/api/articulos/7').flush(SIN);
    return pedido.request.body;
  }

  const dato = () => raiz().querySelector('[data-original-marca]')?.textContent?.replace(/\s+/g, ' ').trim();

  beforeEach(() => {
    TestBed.configureTestingModule({ imports: [Articulos], providers: [provideHttpClient(), provideHttpClientTesting()] });
    spyOn(TestBed.inject(SesionActual), 'sesion').and.returnValue({ rol: 'OPERADOR' } as never);
    servidor = TestBed.inject(HttpTestingController);
    fixture = TestBed.createComponent(Articulos);
    fixture.detectChanges();
  });

  afterEach(() => {
    servidor.match(r => r.url.endsWith('/historial-compras'));
    servidor.verify();
  });

  it('la ficha muestra el original y la marca', fakeAsync(() => {
    abrirFicha(CON);
    expect(dato()).toBe('Código original: W712 · Marca: Mann');
  }));

  it('la ficha sin original ni marca dice «sin cargar», nunca «null»', fakeAsync(() => {
    abrirFicha(SIN);
    expect(dato()).toBe('Código original: sin cargar · Marca: sin cargar');
    expect(raiz().textContent).not.toContain('null');
    expect(campo('mCodigoOriginal').value).toBe('');
    expect(campo('mMarca').value).toBe('');
  }));

  it('el alta manda el original y la marca', fakeAsync(() => {
    const cuerpo = alta(() => { escribir('codigoOriginal', 'w712'); escribir('marca', 'Mann'); });
    expect(cuerpo.codigoOriginal).toBe('w712');
    expect(cuerpo.marca).toBe('Mann');
  }));

  it('el alta con uno solo no manda el otro', fakeAsync(() => {
    const cuerpo = alta(() => escribir('marca', 'Mann'));
    expect(cuerpo.marca).toBe('Mann');
    expect('codigoOriginal' in cuerpo).toBeFalse();
  }));

  it('el alta sin ninguno, o en blanco, no los manda', fakeAsync(() => {
    const cuerpo = alta(() => { escribir('codigoOriginal', '   '); escribir('marca', '   '); });
    expect('codigoOriginal' in cuerpo).toBeFalse();
    expect('marca' in cuerpo).toBeFalse();
  }));

  it('la modificación sin tocar los campos manda null en los dos', fakeAsync(() => {
    const cuerpo = modificacion(CON);
    expect(cuerpo.codigoOriginal).toBeNull();
    expect(cuerpo.marca).toBeNull();
  }));

  it('la modificación de un artículo sin cargar, sin tocarlos, manda null', fakeAsync(() => {
    const cuerpo = modificacion(SIN);
    expect(cuerpo.codigoOriginal).toBeNull();
    expect(cuerpo.marca).toBeNull();
  }));

  it('un campo vaciado manda "" y el otro, sin tocar, null', fakeAsync(() => {
    const cuerpo = modificacion(CON, () => escribir('mCodigoOriginal', ''));
    expect(cuerpo.codigoOriginal).toBe('');
    expect(cuerpo.marca).toBeNull();
  }));

  it('un campo cambiado manda el valor nuevo', fakeAsync(() => {
    const cuerpo = modificacion(CON, () => escribir('mMarca', 'Mahle'));
    expect(cuerpo.marca).toBe('Mahle');
    expect(cuerpo.codigoOriginal).toBeNull();
  }));

  it('un OPERADOR edita original y marca; el código interno sigue solo de administrador', fakeAsync(() => {
    abrirFicha(CON);
    expect(campo('mCodigoOriginal').disabled).toBeFalse();
    expect(campo('mMarca').disabled).toBeFalse();
    expect(campo('mCodigoInterno').disabled).toBeTrue();
  }));

  it('los cuatro campos admiten hasta 60 caracteres', fakeAsync(() => {
    abrirFicha(CON);
    fixture.componentInstance.abrirAlta();
    estable();
    for (const nombre of ['codigoOriginal', 'marca', 'mCodigoOriginal', 'mMarca']) {
      expect(campo(nombre).maxLength).withContext(nombre).toBe(60);
    }
  }));

  it('el 400 de la API por el largo se muestra y el formulario queda', fakeAsync(() => {
    abrirFicha(CON);
    escribir('mMarca', 'x'.repeat(61));
    enviar('mNombre');
    servidor.expectOne(r => r.method === 'PUT').flush(
      { detail: 'La marca no puede superar los 60 caracteres.' }, { status: 400, statusText: 'Bad Request' });
    estable();
    expect(raiz().textContent).toContain('La marca no puede superar los 60 caracteres.');
    expect(campo('mMarca').value).toBe('x'.repeat(61));
  }));

  it('la ayuda del buscador nombra el código original y la marca', fakeAsync(() => {
    const ayuda = raiz().querySelector('app-listado')!.textContent;
    expect(ayuda).toContain('código original');
    expect(ayuda).toContain('marca');
  }));

  it('la lista muestra el original y la marca de cada resultado, y una raya si faltan', fakeAsync(() => {
    const base = { activo: true, codigosProveedor: [] };
    const caja = raiz().querySelector<HTMLInputElement>('app-listado input')!;
    caja.value = 'filtro';
    caja.dispatchEvent(new Event('input'));
    caja.closest('form')!.dispatchEvent(new Event('submit'));
    servidor.expectOne(r => r.url === '/api/articulos').flush({
      total: 2, pagina: 1, tamanoPagina: 20, conflictos: [],
      articulos: [
        { ...base, id: 1, codigoInterno: 'LC-000001', nombre: 'Uno', codigoOriginal: 'W712', marca: 'Mann' },
        { ...base, id: 2, codigoInterno: 'LC-000002', nombre: 'Dos', codigoOriginal: null, marca: null },
      ],
    });
    estable();
    const textos = (fila: Element) => Array.from(fila.querySelectorAll('th, td')).map(c => c.textContent!.trim());
    const [encabezado, uno, dos] = Array.from(raiz().querySelectorAll('app-listado tr')).map(textos);
    const [original, marca] = [encabezado.indexOf('Original'), encabezado.indexOf('Marca')];
    expect([uno[original], uno[marca]]).toEqual(['W712', 'Mann']);
    expect([dos[original], dos[marca]]).toEqual(['—', '—']);
  }));
});
