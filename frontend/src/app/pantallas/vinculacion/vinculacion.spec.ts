import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { ComponentFixture, TestBed, fakeAsync, tick } from '@angular/core/testing';
import { CandidatoCatalogo, ResultadoCandidatos } from '../../nucleo/api';
import { Vinculacion } from './vinculacion';

/** 053 · HU-CMP-06: candidatos de vinculación, por el camino real hasta la API. */
describe('Vinculacion · HU-CMP-06 (053)', () => {
  let fixture: ComponentFixture<Vinculacion>;
  let servidor: HttpTestingController;
  const raiz = () => fixture.nativeElement as HTMLElement;

  const fila = (id: number, parecido: number | null = null, vinculado: CandidatoCatalogo['vinculado'] = null): CandidatoCatalogo => ({
    id, proveedorId: 7, proveedor: 'Expoyer', codigo: `C-${id}`, nombre: `Bomba ${id}`,
    numeroOriginal: null, marca: 'SKF', parecido, vinculado,
  });

  beforeEach(() => {
    TestBed.configureTestingModule({ imports: [Vinculacion], providers: [provideHttpClient(), provideHttpClientTesting()] });
    servidor = TestBed.inject(HttpTestingController);
    fixture = TestBed.createComponent(Vinculacion);
    fixture.detectChanges();
  });

  afterEach(() => servidor.verify());

  function buscar(texto: string, respuesta: ResultadoCandidatos) {
    fixture.componentInstance.texto = texto;
    raiz().querySelector<HTMLFormElement>('form.filtros')!.dispatchEvent(new Event('submit'));
    const pedido = servidor.expectOne(r => r.url === '/api/catalogo/candidatos');
    expect(pedido.request.params.get('texto')).toBe(texto.trim());
    expect(pedido.request.params.has('articuloId')).toBeFalse();
    pedido.flush(respuesta);
    fixture.detectChanges();
  }

  const ids = (seccion: string) =>
    Array.from(raiz().querySelectorAll(`section.${seccion} tbody tr`)).map(tr => Number(tr.getAttribute('data-id')));

  it('CA1: muestra las exactas y, en una sección aparte, las aproximadas en el orden que vienen, con su parecido', () => {
    buscar(' bomba agua ', { texto: 'bomba agua', exactas: [fila(1)], aproximadas: [fila(2, 0.82), fila(3, 0.41)], mensaje: null });

    expect(ids('exactas')).toEqual([1]);
    expect(ids('aproximadas')).toEqual([2, 3]);
    const aproximadas = raiz().querySelector('section.aproximadas')!.textContent!;
    expect(aproximadas).toContain('82 %');
    expect(aproximadas).toContain('41 %');
    expect(raiz().querySelector('section.exactas thead')!.textContent).not.toContain('Parecido');
  });

  it('CA4: la fila ya vinculada dice a qué artículo; las otras, que no están vinculadas', () => {
    buscar('termostato', {
      texto: 'termostato', exactas: [fila(1, null, { id: 9, codigoInterno: 'ART-9', nombre: 'Termostato' })],
      aproximadas: [fila(2, 0.5)], mensaje: null,
    });

    const vinculada = raiz().querySelector('section.exactas tbody tr')!;
    expect(vinculada.querySelector('.vinculada')).not.toBeNull();
    expect(vinculada.textContent).toContain('ART-9');
    expect(raiz().querySelector('section.aproximadas tbody tr .vinculada')).toBeNull();
    expect(raiz().querySelector('section.aproximadas tbody tr')!.textContent).toContain('Sin vincular');
  });

  it('CA6: sin candidatos, muestra el mensaje con el texto buscado en lugar de tablas vacías', () => {
    buscar('amortiguador', { texto: 'amortiguador', exactas: [], aproximadas: [], mensaje: 'No hay candidatos para «amortiguador».' });

    expect(raiz().querySelector('[role="status"]')!.textContent).toContain('No hay candidatos para «amortiguador».');
    expect(raiz().querySelector('table')).toBeNull();
  });

  it('con texto vacío no consulta', () => {
    fixture.componentInstance.texto = '   ';
    raiz().querySelector<HTMLFormElement>('form.filtros')!.dispatchEvent(new Event('submit'));
    servidor.expectNone('/api/catalogo/candidatos');
  });

  it('con el campo vacío avisa qué falta y no consulta', () => {
    raiz().querySelector<HTMLFormElement>('form.filtros')!.dispatchEvent(new Event('submit'));
    fixture.detectChanges();

    servidor.expectNone('/api/catalogo/candidatos');
    expect(raiz().querySelector('[role="alert"]')?.textContent ?? '').toContain('Escribí');
  });

  it('si la API no contesta, deja de decir «Buscando…», lo explica y se puede reintentar', fakeAsync(() => {
    const boton = () => raiz().querySelector<HTMLButtonElement>('form.filtros button[type="submit"]')!;
    const enviar = () => {
      raiz().querySelector<HTMLFormElement>('form.filtros')!.dispatchEvent(new Event('submit'));
      fixture.detectChanges();
    };
    fixture.componentInstance.texto = 'bomba';
    enviar();
    const colgado = servidor.expectOne(r => r.url === '/api/catalogo/candidatos');
    expect(boton().textContent!.trim()).toBe('Buscando…');

    // La API tiene dos consultas de hasta 30 s: a los 60 s todavía puede contestar.
    tick(60_000);
    fixture.detectChanges();
    expect(colgado.cancelled).toBeFalse();
    expect(boton().textContent!.trim()).toBe('Buscando…');

    tick(10_000);
    fixture.detectChanges();

    expect(colgado.cancelled).toBeTrue();
    expect(boton().disabled).toBeFalse();
    expect(boton().textContent!.trim()).toBe('Buscar');
    expect(raiz().querySelector('[role="alert"]')!.textContent).toContain('tardó demasiado');

    enviar();
    servidor.expectOne(r => r.url === '/api/catalogo/candidatos')
      .flush({ texto: 'bomba', exactas: [], aproximadas: [], mensaje: 'No hay candidatos para «bomba».' });
    fixture.detectChanges();
    expect(raiz().querySelector('[role="alert"]')).toBeNull();
    expect(raiz().textContent).toContain('No hay candidatos');
  }));

  it('el botón queda deshabilitado mientras busca, y un error se muestra como alerta', () => {
    fixture.componentInstance.texto = 'bomba';
    raiz().querySelector<HTMLFormElement>('form.filtros')!.dispatchEvent(new Event('submit'));
    fixture.detectChanges();
    expect(raiz().querySelector<HTMLButtonElement>('button[type="submit"]')!.disabled).toBeTrue();

    servidor.expectOne(r => r.url === '/api/catalogo/candidatos')
      .flush({ detail: 'Ingresá un texto o elegí un artículo para buscar candidatos.' }, { status: 400, statusText: 'Bad Request' });
    fixture.detectChanges();

    expect(raiz().querySelector<HTMLButtonElement>('button[type="submit"]')!.disabled).toBeFalse();
    expect(raiz().querySelector('[role="alert"]')).not.toBeNull();
  });

  // 054a · HU-CMP-07: vincular una fila con un artículo propio.
  const sinMensaje = (exactas: CandidatoCatalogo[]): ResultadoCandidatos => ({ texto: 'bomba', exactas, aproximadas: [], mensaje: null });
  const botonVincular = (id: number) => raiz().querySelector<HTMLButtonElement>(`tr[data-id="${id}"] button.vincular`);

  function elegirArticulo() {
    fixture.componentInstance.textoArticulo = 'bomba';
    raiz().querySelector<HTMLFormElement>('form.articulo')!.dispatchEvent(new Event('submit'));
    servidor.expectOne(r => r.url === '/api/articulos' && r.params.get('texto') === 'bomba').flush({
      articulos: [{ id: 5, codigoInterno: 'ART-005', nombre: 'Bomba de agua' }], total: 1, pagina: 1, tamanoPagina: 10,
    });
    fixture.detectChanges();
    raiz().querySelector<HTMLButtonElement>('button.elegir')!.click();
    fixture.detectChanges();
  }

  it('054a: sin artículo elegido, Vincular está deshabilitado; una fila ya vinculada no lo ofrece', () => {
    buscar('bomba', sinMensaje([fila(1), fila(2, null, { id: 8, codigoInterno: 'ART-008', nombre: 'Otra' })]));
    expect(botonVincular(1)?.disabled).toBeTrue();
    expect(botonVincular(2)).toBeNull();
  });

  it('054a CA1: con el artículo elegido, Vincular lo manda a la API y la fila queda vinculada a él', () => {
    buscar('bomba', sinMensaje([fila(1)]));
    elegirArticulo();
    expect(raiz().querySelector('.elegido')?.textContent).toContain('ART-005');

    botonVincular(1)!.click();
    const pedido = servidor.expectOne('/api/catalogo/filas/1/vinculacion');
    expect(pedido.request.method).toBe('POST');
    expect(pedido.request.body).toEqual({ articuloId: 5 });
    pedido.flush({ articuloId: 5, proveedorId: 7, codigo: 'C-1' });
    fixture.detectChanges();

    expect(raiz().querySelector('tr[data-id="1"] .vinculada')?.textContent).toContain('ART-005');
    expect(botonVincular(1)).toBeNull();
  });

  it('054a CA6: si el código ya es de otro artículo, muestra lo que dice la API y la fila queda sin vincular', () => {
    buscar('bomba', sinMensaje([fila(1)]));
    elegirArticulo();
    botonVincular(1)!.click();
    servidor.expectOne('/api/catalogo/filas/1/vinculacion').flush(
      { detail: 'El código C-1 de este proveedor ya está vinculado a el artículo ART-008 · Otra.' },
      { status: 409, statusText: 'Conflict' });
    fixture.detectChanges();

    expect(raiz().querySelector('[role="alert"]')?.textContent).toContain('ART-008');
    expect(botonVincular(1)).not.toBeNull();
  });

  it('054a CA5: Dar de alta crea el artículo con el nombre de la fila y la deja vinculada a él, sin elegir otro', () => {
    buscar('bomba', sinMensaje([fila(1)]));
    raiz().querySelector<HTMLButtonElement>('tr[data-id="1"] button.alta')!.click();
    const pedido = servidor.expectOne('/api/catalogo/filas/1/alta-vinculada');
    expect(pedido.request.method).toBe('POST');
    expect(pedido.request.body).toEqual({ nombre: 'Bomba 1' });
    pedido.flush({ articuloId: 31, codigoInterno: 'LC-000031', proveedorId: 7, codigo: 'C-1' });
    fixture.detectChanges();

    expect(raiz().querySelector('tr[data-id="1"] .vinculada')?.textContent).toContain('LC-000031');
  });

  const botonDesvincular = (id: number) => raiz().querySelector<HTMLButtonElement>(`tr[data-id="${id}"] button.desvincular`);
  const vinculadaA8 = { id: 8, codigoInterno: 'ART-008', nombre: 'Otra' };

  it('054b CA7: Desvincular manda proveedor y código a la API y, si se borró, la fila queda sin vincular', () => {
    buscar('bomba', sinMensaje([fila(1, null, vinculadaA8)]));

    botonDesvincular(1)!.click();
    const pedido = servidor.expectOne(r => r.url === '/api/catalogo/vinculaciones');
    expect(pedido.request.method).toBe('DELETE');
    expect(pedido.request.params.get('proveedorId')).toBe('7');
    expect(pedido.request.params.get('codigo')).toBe('C-1');
    expect(botonDesvincular(1)!.disabled).toBeFalse();
    fixture.detectChanges();
    expect(botonDesvincular(1)!.disabled).toBeTrue();
    pedido.flush({ articuloId: 8, proveedorId: 7, codigo: 'C-1', retirado: false });
    fixture.detectChanges();

    expect(raiz().querySelector('tr[data-id="1"] .vinculada')).toBeNull();
    expect(botonVincular(1)).not.toBeNull();
  });

  it('054b CA8: si el código figura en facturas, la fila dice que quedó retirado y no ofrece vincularlo', () => {
    buscar('bomba', sinMensaje([fila(1, null, vinculadaA8)]));

    botonDesvincular(1)!.click();
    servidor.expectOne(r => r.url === '/api/catalogo/vinculaciones')
      .flush({ articuloId: 8, proveedorId: 7, codigo: 'C-1', retirado: true });
    fixture.detectChanges();

    expect(raiz().querySelector('tr[data-id="1"] .retirado')).not.toBeNull();
    expect(botonVincular(1)).toBeNull();
    expect(botonDesvincular(1)).toBeNull();
  });

  it('054b PS-02: una fila con el código ya retirado lo dice y no ofrece vincular ni desvincular', () => {
    buscar('bomba', sinMensaje([fila(1, null, { ...vinculadaA8, retirado: true })]));

    expect(raiz().querySelector('tr[data-id="1"] .retirado')).not.toBeNull();
    expect(botonVincular(1)).toBeNull();
    expect(botonDesvincular(1)).toBeNull();
  });

  it('054b: si la API rechaza desvincular, muestra lo que dice y la fila sigue vinculada', () => {
    buscar('bomba', sinMensaje([fila(1, null, vinculadaA8)]));

    botonDesvincular(1)!.click();
    servidor.expectOne(r => r.url === '/api/catalogo/vinculaciones').flush(
      { detail: 'El código C-1 de este proveedor ya no está vinculado: otro lo desvinculó.' }, { status: 404, statusText: 'Not Found' });
    fixture.detectChanges();

    expect(raiz().querySelector('[role="alert"]')?.textContent).toContain('otro lo desvinculó');
    expect(raiz().querySelector('tr[data-id="1"] .vinculada')).not.toBeNull();
  });
});
