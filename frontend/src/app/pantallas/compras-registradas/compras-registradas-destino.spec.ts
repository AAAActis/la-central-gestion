import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { ComponentFixture, TestBed } from '@angular/core/testing';
import { FacturaCompraResumen } from '../../nucleo/api';
import { SesionActual } from '../../nucleo/sesion';
import { ComprasRegistradas } from './compras-registradas';

/** HU-FCO-03 (027) v1.1, D-S7-26: corregir la sucursal de destino desde «Compras registradas». */
describe('ComprasRegistradas · HU-FCO-03 corregir destino', () => {
  let fixture: ComponentFixture<ComprasRegistradas>;
  let c: ComprasRegistradas;
  let servidor: HttpTestingController;
  const raiz = () => fixture.nativeElement as HTMLElement;

  const factura = (id: number, numero: string, anulada = false): FacturaCompraResumen => ({
    id, proveedorId: 7, proveedor: 'Lubricantes del Sur', numero, tipoComprobante: 'A',
    fechaEmision: '2026-10-01', fechaVencimiento: '2026-10-31', anulada,
  });
  const destino = {
    id: 5, numero: 'A-0001-00000005',
    lineas: [
      { articuloId: 100, codigoInterno: 'ART-100', nombre: 'Arandela', sucursalId: 1, cantidad: 4 },
      { articuloId: 200, codigoInterno: 'ART-200', nombre: 'Bulón', sucursalId: 1, cantidad: 2 },
    ],
    sucursales: [{ id: 1, nombre: 'Fragueiro' }, { id: 2, nombre: 'San Vicente' }],
  };

  function iniciar(rol: string) {
    TestBed.configureTestingModule({ imports: [ComprasRegistradas], providers: [provideHttpClient(), provideHttpClientTesting()] });
    TestBed.inject(SesionActual).sesion.set({ token: 't', nombreUsuario: 'u', rol, sucursalId: 1 });
    servidor = TestBed.inject(HttpTestingController);
    fixture = TestBed.createComponent(ComprasRegistradas);
    c = fixture.componentInstance;
    fixture.detectChanges();
    c.buscar();
    servidor.expectOne(r => r.url === '/api/facturas-compra')
      .flush({ items: [factura(5, 'A-0001-00000005'), factura(6, 'A-0001-00000006', true)], total: 2, pagina: 1, tamanoPagina: 20 });
    fixture.detectChanges();
  }

  afterEach(() => servidor.verify());

  const botonesDestino = () => Array.from(raiz().querySelectorAll<HTMLButtonElement>('tbody button'))
    .filter(b => b.textContent?.includes('Corregir destino'));

  function abrir() {
    botonesDestino()[0].click();
    servidor.expectOne('/api/facturas-compra/5/destino').flush(destino);
    fixture.detectChanges();
  }

  it('CA-007: un OPERADOR no ve «Corregir destino»', () => {
    iniciar('OPERADOR');
    expect(botonesDestino().length).toBe(0);
  });

  it('CA-004 y CA-007: el ADMINISTRADOR lo ve solo en las facturas activas', () => {
    iniciar('ADMINISTRADOR');
    expect(botonesDestino().length).toBe(1);
    expect(botonesDestino()[0].closest('tr')!.textContent).toContain('A-0001-00000005');
  });

  it('CA-002: el diálogo muestra cada línea con su destino, sin campos de artículo, cantidad ni proveedor', () => {
    iniciar('ADMINISTRADOR');
    abrir();

    const dialogo = raiz().querySelector('[data-destino]')!;
    expect(dialogo.textContent).toContain('ART-100');
    expect(dialogo.textContent).toContain('Bulón');
    expect(dialogo.querySelectorAll('select').length).toBe(3);   // toda la factura + una por línea
    expect(dialogo.querySelectorAll('input').length).toBe(0);
  });

  // Obs. 1 del cierre del Sprint 7: el mismo orden que el resto de los modales.
  it('los botones van al final: «Cancelar» y después «Guardar»', () => {
    iniciar('ADMINISTRADOR');
    abrir();

    const pie = raiz().querySelector('[data-destino] .fila.al-final')!;
    expect(pie).withContext('fila de botones alineada al final').not.toBeNull();
    expect(Array.from(pie.querySelectorAll('button')).map(b => b.textContent!.trim())).toEqual(['Cancelar', 'Guardar']);
  });

  it('CA-001: toda la factura a una sucursal manda solo la sucursal', () => {
    iniciar('ADMINISTRADOR');
    abrir();

    c.destinoToda = 2;
    c.corregirDestino();

    const pedido = servidor.expectOne('/api/facturas-compra/5/destino');
    expect(pedido.request.method).toBe('PUT');
    expect(pedido.request.body).toEqual({ sucursalId: 2 });
    pedido.flush(null, { status: 204, statusText: 'No Content' });
    servidor.expectOne(r => r.url === '/api/facturas-compra').flush({ items: [], total: 0, pagina: 1, tamanoPagina: 20 });
    fixture.detectChanges();
    expect(raiz().querySelector('[role="status"]')!.textContent).toContain('A-0001-00000005');
  });

  it('CA-005: línea por línea manda solo las líneas que cambiaron', () => {
    iniciar('ADMINISTRADOR');
    abrir();

    c.lineasDestino[1].nuevaSucursalId = 2;
    c.corregirDestino();

    expect(servidor.expectOne('/api/facturas-compra/5/destino').request.body)
      .toEqual({ lineas: [{ articuloId: 200, sucursalId: 1, nuevaSucursalId: 2 }] });
  });

  it('sin ningún cambio no manda nada y lo dice', () => {
    iniciar('ADMINISTRADOR');
    abrir();

    c.corregirDestino();

    servidor.expectNone('/api/facturas-compra/5/destino');
    expect(c.errorDestino()).toContain('No cambiaste');
  });

  it('un rechazo del servidor se muestra en el diálogo y no cierra', () => {
    iniciar('ADMINISTRADOR');
    abrir();

    c.destinoToda = 2;
    c.corregirDestino();
    servidor.expectOne('/api/facturas-compra/5/destino')
      .flush({ title: 'La factura A-0001-00000005 tiene notas de crédito vigentes' }, { status: 409, statusText: 'Conflict' });
    fixture.detectChanges();

    expect(c.destinoAbierto()).toBeTrue();
    expect(c.errorDestino()).toBeTruthy();
  });
});
