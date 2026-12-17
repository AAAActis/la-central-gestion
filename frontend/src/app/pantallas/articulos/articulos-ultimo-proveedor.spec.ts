import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { ComponentFixture, TestBed, fakeAsync, tick } from '@angular/core/testing';
import { ArticuloResultado, FichaArticulo, ProveedorResumen, RegistroHistorialCompra } from '../../nucleo/api';
import { SesionActual } from '../../nucleo/sesion';
import { Articulos } from './articulos';

/** HU-ART-02 CA-005: la ficha muestra el código y la razón social del último proveedor comprado. */
describe('Articulos · último proveedor en la ficha', () => {
  let fixture: ComponentFixture<Articulos>;
  let servidor: HttpTestingController;
  const raiz = () => fixture.nativeElement as HTMLElement;

  const FICHA: FichaArticulo = {
    id: 7, codigoInterno: 'LC-000007', nombre: 'Filtro', activo: true, costoVigente: 120.5, ultimoProveedorId: 2,
    codigos: [], precios: [], motivoBaja: null, totalExistencias: 0, existencias: [],
  };
  const COMPRA: RegistroHistorialCompra = {
    fecha: '2026-10-20T12:00:00Z', proveedorId: 2, proveedor: 'Repuestos Sur', precioCosto: 120.5,
    facturaCompraId: 2, numeroFactura: 'A-0002-00000020', anulado: false,
  };
  const SUR: ProveedorResumen = { id: 2, codigo: 'PR-000002', razonSocial: 'Repuestos Sur', cuit: null, activo: true };

  const dato = () => raiz().querySelector('[data-ultimo-proveedor]')?.textContent?.replace(/\s+/g, ' ').trim();
  const detalle = (id: number) => servidor.expectOne(r => r.method === 'GET' && r.url === `/api/proveedores/${id}`);

  function abrir(ficha: FichaArticulo, historial: RegistroHistorialCompra[]) {
    fixture.componentInstance.verFicha({ id: ficha.id } as ArticuloResultado);
    servidor.expectOne(`/api/articulos/${ficha.id}/historial-compras`).flush(historial);
    servidor.expectOne(`/api/articulos/${ficha.id}`).flush(ficha);
    tick();
    fixture.detectChanges();
  }

  beforeEach(() => {
    TestBed.configureTestingModule({ imports: [Articulos], providers: [provideHttpClient(), provideHttpClientTesting()] });
    spyOn(TestBed.inject(SesionActual), 'sesion').and.returnValue({ rol: 'OPERADOR' } as never);
    servidor = TestBed.inject(HttpTestingController);
    fixture = TestBed.createComponent(Articulos);
    fixture.detectChanges();
  });

  afterEach(() => servidor.verify());

  it('muestra el código y la razón social del último proveedor, pedidos por su Id', fakeAsync(() => {
    abrir(FICHA, [COMPRA]);
    detalle(2).flush(SUR);
    fixture.detectChanges();
    expect(dato()).toContain('PR-000002');
    expect(dato()).toContain('Repuestos Sur');
  }));

  it('un proveedor dado de baja también muestra su código', fakeAsync(() => {
    abrir(FICHA, []);
    detalle(2).flush({ ...SUR, activo: false });
    fixture.detectChanges();
    expect(dato()).toContain('PR-000002 · Repuestos Sur');
  }));

  it('sin último proveedor dice «sin compras», nunca «null», y no pide nada más', fakeAsync(() => {
    abrir({ ...FICHA, ultimoProveedorId: null }, []);
    expect(dato()).toContain('sin compras');
    expect(dato()).not.toContain('null');
  }));

  it('si el proveedor no existe, muestra la razón social del historial sin inventar un código', fakeAsync(() => {
    abrir(FICHA, [COMPRA]);
    detalle(2).flush({ detail: 'El proveedor indicado no existe.' }, { status: 404, statusText: 'Not Found' });
    fixture.detectChanges();
    expect(dato()).toContain('Repuestos Sur');
    expect(dato()).not.toContain('PR-');
    expect(dato()).not.toContain('null');
  }));

  it('si falla y no se sabe ni el nombre, avisa el Id', fakeAsync(() => {
    abrir({ ...FICHA, ultimoProveedorId: 9 }, []);
    detalle(9).flush('error', { status: 500, statusText: 'Error' });
    fixture.detectChanges();
    expect(dato()).toContain('n.º 9');
    expect(dato()).not.toContain('null');
  }));

  it('si falla, toma la razón social de los códigos de la ficha', fakeAsync(() => {
    const ficha = { ...FICHA, codigos: [{ proveedorId: 2, razonSocial: 'Repuestos Sur', codigoOriginal: 'X1', claveNormalizada: 'X1' }] };
    abrir(ficha, []);
    detalle(2).flush('error', { status: 500, statusText: 'Error' });
    fixture.detectChanges();
    expect(dato()).toContain('Repuestos Sur');
  }));

  it('abrir otro artículo antes de que llegue el proveedor del anterior muestra el del nuevo', fakeAsync(() => {
    const NORTE = { ...SUR, id: 5, codigo: 'PR-000005', razonSocial: 'Filtros Norte' };
    fixture.componentInstance.verFicha({ id: 7 } as ArticuloResultado);
    servidor.expectOne('/api/articulos/7').flush(FICHA);
    const delAnterior = detalle(2);
    // El historial del nuevo llega antes que su ficha: no se resuelve con la ficha vieja.
    fixture.componentInstance.verFicha({ id: 9 } as ArticuloResultado);
    servidor.expectOne('/api/articulos/9/historial-compras').flush([]);
    servidor.expectNone(r => r.url.startsWith('/api/proveedores/'));
    servidor.expectOne('/api/articulos/9').flush({ ...FICHA, id: 9, ultimoProveedorId: 5 });
    detalle(5).flush(NORTE);
    tick();
    fixture.detectChanges();
    expect(delAnterior.cancelled).toBeTrue();
    expect(dato()).toContain('PR-000005 · Filtros Norte');
    servidor.match('/api/articulos/7/historial-compras');
  }));
});
