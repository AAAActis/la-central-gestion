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
  const listaDeProveedores = (texto: string) =>
    servidor.expectOne(r => r.url === '/api/proveedores' && r.params.get('texto') === texto);

  function abrir(ficha: FichaArticulo, historial: RegistroHistorialCompra[]) {
    fixture.componentInstance.verFicha({ id: ficha.id } as ArticuloResultado);
    servidor.expectOne('/api/articulos/7/historial-compras').flush(historial);
    servidor.expectOne('/api/articulos/7').flush(ficha);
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

  it('muestra el código y la razón social del último proveedor', fakeAsync(() => {
    abrir(FICHA, [COMPRA]);
    listaDeProveedores('Repuestos Sur').flush({ items: [SUR] });
    fixture.detectChanges();
    expect(dato()).toContain('PR-000002');
    expect(dato()).toContain('Repuestos Sur');
  }));

  it('toma la razón social de los códigos de la ficha si el historial no la trae', fakeAsync(() => {
    const ficha = { ...FICHA, codigos: [{ proveedorId: 2, razonSocial: 'Repuestos Sur', codigoOriginal: 'X1', claveNormalizada: 'X1' }] };
    abrir(ficha, []);
    listaDeProveedores('Repuestos Sur').flush({ items: [SUR] });
    fixture.detectChanges();
    expect(dato()).toContain('Repuestos Sur');
  }));

  it('sin último proveedor dice «sin compras», nunca «null»', fakeAsync(() => {
    abrir({ ...FICHA, ultimoProveedorId: null }, []);
    expect(dato()).toContain('sin compras');
    expect(dato()).not.toContain('null');
  }));

  it('si el proveedor no figura en la lista, muestra la razón social sin inventar un código', fakeAsync(() => {
    abrir(FICHA, [COMPRA]);
    listaDeProveedores('Repuestos Sur').flush({ items: [] });
    fixture.detectChanges();
    expect(dato()).toContain('Repuestos Sur');
    expect(dato()).not.toContain('PR-');
    expect(dato()).not.toContain('null');
  }));

  it('si no se sabe ni el nombre, busca en la lista por Id y, si tampoco está, avisa el Id', fakeAsync(() => {
    abrir({ ...FICHA, ultimoProveedorId: 9 }, []);
    listaDeProveedores('').flush({ items: [SUR] });
    fixture.detectChanges();
    expect(dato()).toContain('n.º 9');
    expect(dato()).not.toContain('null');
  }));

  it('si la lista de proveedores falla, la ficha sigue mostrando la razón social', fakeAsync(() => {
    abrir(FICHA, [COMPRA]);
    listaDeProveedores('Repuestos Sur').flush('error', { status: 500, statusText: 'Error' });
    fixture.detectChanges();
    expect(dato()).toContain('Repuestos Sur');
  }));
});
