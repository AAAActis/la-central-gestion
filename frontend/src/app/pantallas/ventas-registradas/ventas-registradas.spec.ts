import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { ComponentFixture, TestBed } from '@angular/core/testing';
import { appConfig } from '../../app.config';
import { FacturaVentaDetalle, FacturaVentaResumen } from '../../nucleo/api';
import { SesionActual } from '../../nucleo/sesion';
import { VentasRegistradas } from './ventas-registradas';

/**
 * HU-UI-10 (048) · Ventas registradas: la consulta (022), el detalle, la modificación (023) y la anulación (024)
 * en pantalla, con el resultado de la reversión de existencias (CA-005). Por el camino real hasta la API.
 */
describe('VentasRegistradas · HU-UI-10', () => {
  let fixture: ComponentFixture<VentasRegistradas>;
  let c: VentasRegistradas;
  let servidor: HttpTestingController;
  const raiz = () => fixture.nativeElement as HTMLElement;

  const factura = (id: number, numero: string, anulada = false): FacturaVentaResumen => ({
    id, clienteId: 9, cliente: 'Taller Don Pepe', numero, fecha: '2026-12-10', sucursalId: 1, sucursal: 'Fragueiro',
    medioCobro: 'EFECTIVO', total: 1500.5, anulada,
  });
  const detalle = (id: number, numero: string, cambios: Partial<FacturaVentaDetalle> = {}): FacturaVentaDetalle => ({
    ...factura(id, numero), ordenCompra: 'OC-1', movil: 'M-3', conComprobanteFiscal: true, motivoAnulacion: null, fechaAnulacion: null,
    lineas: [
      { articuloId: 100, codigo: 'LC-000100', articulo: 'Filtro de aceite', cantidad: 2, precioUnitario: 500.25, subtotal: 1000.5 },
      { articuloId: 200, codigo: 'LC-000200', articulo: 'Correa', cantidad: 1.5, precioUnitario: 333.33, subtotal: 500 },
    ],
    ...cambios,
  });
  const pagina = (items: FacturaVentaResumen[], total = items.length, numero = 1) =>
    ({ items, total, pagina: numero, tamanoPagina: 20 });
  const ficha = (existencias: { sucursalId: number; sucursal: string; esReclamos?: boolean }[]) => ({
    id: 100, codigoInterno: 'LC-000100', nombre: 'Filtro de aceite', activo: true, costoVigente: 100, ultimoProveedorId: null,
    codigos: [], existencias: existencias.map(e => ({ ...e, cantidad: 5, ubicacionDeposito: null })), totalExistencias: 5,
    precios: [], motivoBaja: null,
  });

  function iniciar(rol = 'ADMINISTRADOR') {
    TestBed.configureTestingModule({ imports: [VentasRegistradas], providers: [...appConfig.providers, provideHttpClientTesting()] });
    TestBed.inject(SesionActual).sesion.set({ token: 't', nombreUsuario: 'u', rol, sucursalId: 1 });
    servidor = TestBed.inject(HttpTestingController);
    fixture = TestBed.createComponent(VentasRegistradas);
    c = fixture.componentInstance;
    fixture.detectChanges();
  }

  afterEach(() => servidor.verify());

  const buscar = () => raiz().querySelector<HTMLFormElement>('form.filtros')!.dispatchEvent(new Event('submit'));
  const filas = () => Array.from(raiz().querySelectorAll<HTMLTableRowElement>('table.registros tbody tr'));
  const botonEn = (dentro: ParentNode, texto: string) =>
    Array.from(dentro.querySelectorAll<HTMLButtonElement>('button')).find(b => b.textContent?.includes(texto));
  const dialogo = () => raiz().querySelector<HTMLDialogElement>('dialog[open]');
  const campo = (etiqueta: string) =>
    Array.from(dialogo()?.querySelectorAll('label') ?? []).find(l => l.textContent?.trim().startsWith(etiqueta))?.control as HTMLInputElement | undefined;
  const escribir = (control: HTMLInputElement | HTMLSelectElement | undefined, valor: string) => {
    expect(control).withContext('el campo existe').toBeDefined();
    if (!control) return;
    control.value = valor;
    control.dispatchEvent(new Event(control instanceof HTMLSelectElement ? 'change' : 'input'));
    fixture.detectChanges();
  };

  /** El listado ya cargado, sin pasar por la búsqueda: así cada test se pone en rojo por lo que prueba. */
  function mostrar(items: FacturaVentaResumen[], total = items.length, numero = 1) {
    c.resultado.set(pagina(items, total, numero));
    fixture.detectChanges();
  }

  // ── Consulta (022) ─────────────────────────────────────────────────────────────────────
  describe('consulta', () => {
    beforeEach(() => iniciar());

    it('Enter sobre «1» filtra por el cliente 00001 aunque vengan 11 y 111', () => {
      c.textoCliente = '1';
      c.enterCliente();
      servidor.expectOne(r => r.url === '/api/clientes').flush(pagina(
        ['00001', '11', '111'].map((codigo, i) => ({ id: i + 1, codigo, razonSocial: `Cliente ${codigo}`, cuit: null, activo: true })) as never));

      expect(c.cliente()?.codigo).toBe('00001');
    });

    it('con letras, Enter sobre «A1» no elige el 0A1', () => {
      c.textoCliente = 'A1';
      c.enterCliente();
      servidor.expectOne(r => r.url === '/api/clientes').flush(pagina(
        [{ id: 1, codigo: '0A1', razonSocial: 'Cliente 0A1', cuit: null, activo: true }] as never));

      expect(c.cliente()).toBeNull();
    });

    it('busca por cliente, número y fechas, y solo manda los criterios con valor', () => {
      c.textoCliente = '9';
      c.enterCliente();
      const clientes = servidor.expectOne(r => r.url === '/api/clientes');
      expect(clientes.request.params.get('incluirInactivos')).withContext('una venta vieja puede ser de un cliente de baja').toBe('true');
      clientes.flush(pagina([{ id: 9, codigo: '00009', razonSocial: 'Taller Don Pepe', cuit: null, activo: true }] as never));
      fixture.detectChanges();
      expect(raiz().textContent).toContain('Cliente: Taller Don Pepe');

      c.numero = ' A-0001-00000001 ';
      c.desde = '2026-12-01';
      buscar();

      const pedido = servidor.expectOne(r => r.url === '/api/facturas-venta');
      expect(pedido.request.params.get('clienteId')).toBe('9');
      expect(pedido.request.params.get('numero')).toBe('A-0001-00000001');
      expect(pedido.request.params.get('desde')).toBe('2026-12-01');
      expect(pedido.request.params.has('hasta')).toBeFalse();
      expect([pedido.request.params.get('pagina'), pedido.request.params.get('tamanoPagina')]).toEqual(['1', '20']);
      pedido.flush(pagina([factura(1, 'A-0001-00000001'), factura(2, 'A-0001-00000001', true)]));
      fixture.detectChanges();

      expect(filas().length).toBe(2);
      expect(filas()[0].textContent).toContain('Taller Don Pepe');
      expect(filas()[0].textContent).toContain('Fragueiro');
      expect(filas()[0].textContent).toContain('1.500,50');
      expect(filas()[0].textContent).toContain('Activa');
      expect(filas()[1].textContent).withContext('las anuladas vienen marcadas').toContain('Anulada');
      expect(filas()[1].classList).toContain('anulada');
    });

    it('sin coincidencias muestra «Sin resultados»', () => {
      buscar();
      servidor.expectOne(r => r.url === '/api/facturas-venta').flush(pagina([]));
      fixture.detectChanges();
      expect(raiz().querySelector('.estado-vacio')?.textContent).toContain('Sin resultados');
    });

    it('el error del servidor se muestra y no deja la tabla anterior', () => {
      mostrar([factura(1, 'A-1')]);
      buscar();
      servidor.expectOne(r => r.url === '/api/facturas-venta').flush({ detail: 'La fecha desde es posterior a la hasta.' }, { status: 400, statusText: 'Bad Request' });
      fixture.detectChanges();
      expect(raiz().querySelector('[role="alert"]')?.textContent).toContain('La fecha desde es posterior a la hasta.');
      expect(filas().length).toBe(0);
    });

    // Verificador ronda 1 (m07): después de un error, la búsqueda nueva en vuelo no vuelve a mostrar la tabla vieja.
    it('después de un error, mientras la búsqueda nueva no responde, no reaparece la tabla anterior', () => {
      mostrar([factura(1, 'A-1')]);
      buscar();
      servidor.expectOne(r => r.url === '/api/facturas-venta').flush({ detail: 'Falla.' }, { status: 500, statusText: 'Error' });
      fixture.detectChanges();
      buscar();
      fixture.detectChanges();
      expect(filas().length).withContext('la tabla de antes del error no vuelve').toBe(0);
      servidor.expectOne(r => r.url === '/api/facturas-venta').flush(pagina([factura(2, 'A-2')]));
      fixture.detectChanges();
      expect(filas().length).toBe(1);
    });

    it('«Siguiente» pide la página 2 con los criterios de la búsqueda, no con lo que se escribió después', () => {
      c.numero = 'A-1';
      buscar();
      servidor.expectOne(r => r.url === '/api/facturas-venta').flush(pagina([factura(1, 'A-1')], 25));
      fixture.detectChanges();
      c.numero = 'otra cosa';
      botonEn(raiz(), 'Siguiente')!.click();
      const pedido = servidor.expectOne(r => r.url === '/api/facturas-venta');
      expect([pedido.request.params.get('pagina'), pedido.request.params.get('numero')]).toEqual(['2', 'A-1']);
      pedido.flush(pagina([factura(2, 'A-2')], 25, 2));
    });

    // Code-review: una respuesta lenta de la búsqueda anterior no pisa la nueva.
    it('una búsqueda nueva cancela la que seguía en vuelo', () => {
      c.numero = 'A-1';
      buscar();
      const vieja = servidor.expectOne(r => r.url === '/api/facturas-venta');
      c.numero = 'A-2';
      buscar();
      const nueva = servidor.expectOne(r => r.url === '/api/facturas-venta' && r.params.get('numero') === 'A-2');
      expect(vieja.cancelled).withContext('la búsqueda vieja se cancela').toBeTrue();
      nueva.flush(pagina([factura(2, 'A-2')]));
      fixture.detectChanges();
      expect(filas().map(f => f.querySelector('.mono')?.textContent)).toEqual(['A-2']);
    });

    it('«Detalle» muestra las líneas, la OC, el móvil y el total de esa factura', () => {
      mostrar([factura(1, 'A-1'), factura(2, 'A-2')]);
      botonEn(filas()[1], 'Detalle')!.click();
      servidor.expectOne('/api/facturas-venta/2').flush(detalle(2, 'A-2'));
      fixture.detectChanges();

      const panel = raiz().querySelector('[data-detalle]');
      expect(panel?.textContent).toContain('Factura A-2');
      expect(panel?.textContent).toContain('LC-000100');
      expect(panel?.textContent).toContain('Filtro de aceite');
      expect(panel?.textContent).toContain('1.000,50');
      expect(panel?.textContent).toContain('OC-1');
      expect(panel?.textContent).toContain('M-3');
      expect(panel?.textContent).toContain('1.500,50');
    });

    it('el detalle de una anulada dice cuándo y por qué', () => {
      mostrar([factura(1, 'A-1', true)]);
      botonEn(filas()[0], 'Detalle')!.click();
      servidor.expectOne('/api/facturas-venta/1')
        .flush(detalle(1, 'A-1', { anulada: true, motivoAnulacion: 'Cargada dos veces', fechaAnulacion: '2026-12-11T10:00:00Z' }));
      fixture.detectChanges();
      expect(raiz().querySelector('[data-detalle]')?.textContent).toContain('Cargada dos veces');
      // Code-review: la fecha viene de la API como DateTime ISO; se muestra legible.
      expect(raiz().querySelector('[data-detalle]')?.textContent).toContain('Anulada el 11/12/2026');
      expect(raiz().querySelector('[data-detalle]')?.textContent).not.toContain('T10:00');
    });

    it('si el detalle falla, lo avisa', () => {
      mostrar([factura(1, 'A-1')]);
      botonEn(filas()[0], 'Detalle')!.click();
      servidor.expectOne('/api/facturas-venta/1').flush({ detail: 'La factura no existe.' }, { status: 404, statusText: 'Not Found' });
      fixture.detectChanges();
      expect(raiz().querySelector('[role="alert"]')?.textContent).toContain('La factura no existe.');
    });

    it('una búsqueda nueva saca el detalle de la anterior', () => {
      mostrar([factura(1, 'A-1')]);
      botonEn(filas()[0], 'Detalle')!.click();
      servidor.expectOne('/api/facturas-venta/1').flush(detalle(1, 'A-1'));
      fixture.detectChanges();
      buscar();
      servidor.expectOne(r => r.url === '/api/facturas-venta').flush(pagina([factura(1, 'A-1')]));
      fixture.detectChanges();
      expect(raiz().querySelector('[data-detalle]')).toBeNull();
    });
  });

  // ── Anulación (024) y CA-005 ───────────────────────────────────────────────────────────
  describe('anulación', () => {
    function abrirAnulacion(fila: number, d: FacturaVentaDetalle) {
      botonEn(filas()[fila], 'Anular')!.click();
      servidor.expectOne(`/api/facturas-venta/${d.id}`).flush(d);
      fixture.detectChanges();
      expect(dialogo()).withContext('diálogo de anulación').not.toBeNull();
    }
    function confirmar(motivo: string) {
      escribir(campo('Motivo'), motivo);
      botonEn(dialogo()!, 'Anular')!.click();
      fixture.detectChanges();
    }

    it('P8-04: un OPERADOR no ve «Anular»', () => {
      iniciar('OPERADOR');
      mostrar([factura(1, 'A-1')]);
      expect(botonEn(filas()[0], 'Anular')).toBeUndefined();
    });

    it('el ADMINISTRADOR lo ve solo en las activas; una anulada tampoco ofrece «Modificar»', () => {
      iniciar();
      mostrar([factura(1, 'A-1'), factura(2, 'A-2', true)]);
      expect(botonEn(filas()[0], 'Anular')).toBeDefined();
      expect(botonEn(filas()[1], 'Anular')).toBeUndefined();
      expect(botonEn(filas()[1], 'Modificar')).toBeUndefined();
    });

    it('CA-005: anula con motivo y muestra lo que volvió al stock de la salida, línea por línea', () => {
      iniciar();
      c.numero = 'A';
      buscar();
      servidor.expectOne(r => r.url === '/api/facturas-venta').flush(pagina([factura(21, 'A-21'), factura(22, 'A-22')], 25, 2));
      fixture.detectChanges();
      abrirAnulacion(1, detalle(22, 'A-22'));
      expect(dialogo()!.querySelector('h2')?.textContent).toContain('A-22');

      confirmar('Cargada dos veces');
      const anulacion = servidor.expectOne('/api/facturas-venta/22/anulacion');
      expect(anulacion.request.method).toBe('POST');
      expect(anulacion.request.body).toEqual({ motivo: 'Cargada dos veces' });
      expect(botonEn(dialogo()!, 'Anulando…')?.disabled).withContext('deshabilitado mientras envía').toBeTrue();
      anulacion.flush(null);
      fixture.detectChanges();

      expect(dialogo()).withContext('el diálogo se cierra').toBeNull();
      const recarga = servidor.expectOne(r => r.url === '/api/facturas-venta');
      expect([recarga.request.params.get('pagina'), recarga.request.params.get('numero')]).withContext('recarga la misma página').toEqual(['2', 'A']);
      recarga.flush(pagina([factura(21, 'A-21'), factura(22, 'A-22', true)], 25, 2));
      fixture.detectChanges();

      expect(raiz().querySelector('[role="status"]')?.textContent).toContain('Factura A-22 anulada.');
      const reversion = raiz().querySelector('[data-reversion]');
      expect(reversion?.textContent).toContain('Fragueiro');
      const items = Array.from(reversion?.querySelectorAll('li') ?? []).map(li => li.textContent!.replace(/\s+/g, ' ').trim());
      expect(items).toEqual(['LC-000100 Filtro de aceite: +2', 'LC-000200 Correa: +1,5']);
      expect(reversion?.textContent).withContext('una venta no toca el costo').toContain('Los precios no cambian');
    });

    it('si la API rechaza la anulación, muestra su mensaje en el diálogo, no recarga y no informa reversión', () => {
      iniciar();
      mostrar([factura(1, 'A-1')]);
      abrirAnulacion(0, detalle(1, 'A-1'));
      confirmar('Error de carga');
      servidor.expectOne('/api/facturas-venta/1/anulacion').flush({ detail: 'La factura A-1 ya está anulada.' }, { status: 409, statusText: 'Conflict' });
      fixture.detectChanges();

      expect(dialogo()?.querySelector('[role="alert"]')?.textContent).toContain('ya está anulada');
      expect(botonEn(dialogo()!, 'Anular')?.disabled).withContext('se puede reintentar').toBeFalse();
      expect(raiz().querySelector('[data-reversion]')).toBeNull();
      servidor.expectNone(r => r.url === '/api/facturas-venta');
    });

    it('sin motivo no manda la anulación', () => {
      iniciar();
      mostrar([factura(1, 'A-1')]);
      abrirAnulacion(0, detalle(1, 'A-1'));
      confirmar('');
      servidor.expectNone(r => r.url.endsWith('/anulacion'));
      expect(dialogo()).not.toBeNull();
    });

    it('si no se puede leer la factura, no abre el diálogo y lo avisa', () => {
      iniciar();
      mostrar([factura(1, 'A-1')]);
      botonEn(filas()[0], 'Anular')!.click();
      servidor.expectOne('/api/facturas-venta/1').flush({ detail: 'La factura no existe.' }, { status: 404, statusText: 'Not Found' });
      fixture.detectChanges();
      expect(dialogo()).toBeNull();
      expect(raiz().querySelector('[role="alert"]')?.textContent).toContain('La factura no existe.');
      expect(filas().length).withContext('el listado sigue a la vista').toBe(1);
    });

    // Code-review: dos clics seguidos no abren el diálogo de la factura equivocada.
    it('abrir la anulación de otra fila cancela la lectura de la anterior', () => {
      iniciar();
      mostrar([factura(1, 'A-1'), factura(2, 'A-2')]);
      botonEn(filas()[0], 'Anular')!.click();
      const primera = servidor.expectOne('/api/facturas-venta/1');
      botonEn(filas()[1], 'Anular')!.click();
      const segunda = servidor.expectOne('/api/facturas-venta/2');
      expect(primera.cancelled).withContext('la lectura de la A-1 se cancela').toBeTrue();
      segunda.flush(detalle(2, 'A-2'));
      fixture.detectChanges();
      expect(dialogo()!.querySelector('h2')?.textContent).toContain('A-2');
    });

    it('al abrir otra anulación, el diálogo no arrastra el motivo ni el error anteriores', () => {
      iniciar();
      mostrar([factura(1, 'A-1'), factura(2, 'A-2')]);
      abrirAnulacion(0, detalle(1, 'A-1'));
      confirmar('Error de carga');
      servidor.expectOne('/api/facturas-venta/1/anulacion').flush({ detail: 'No.' }, { status: 409, statusText: 'Conflict' });
      fixture.detectChanges();
      botonEn(dialogo()!, 'Cancelar')!.click();
      fixture.detectChanges();

      abrirAnulacion(1, detalle(2, 'A-2'));
      expect(campo('Motivo')?.value).toBe('');
      expect(dialogo()!.querySelector('[role="alert"]')).toBeNull();
    });

    it('una búsqueda nueva saca el aviso y la reversión', () => {
      iniciar();
      mostrar([factura(1, 'A-1')]);
      abrirAnulacion(0, detalle(1, 'A-1'));
      confirmar('Error de carga');
      servidor.expectOne('/api/facturas-venta/1/anulacion').flush(null);
      servidor.expectOne(r => r.url === '/api/facturas-venta').flush(pagina([factura(1, 'A-1', true)]));
      fixture.detectChanges();
      expect(raiz().querySelector('[data-reversion]')).not.toBeNull();

      buscar();
      fixture.detectChanges();
      expect(raiz().querySelector('[data-reversion]')).toBeNull();
      expect(raiz().querySelector('p[role="status"]')).toBeNull();
      servidor.expectOne(r => r.url === '/api/facturas-venta').flush(pagina([]));
    });
  });

  // ── Modificación (023) ─────────────────────────────────────────────────────────────────
  describe('modificación', () => {
    const salidas = [{ sucursalId: 1, sucursal: 'Fragueiro' }, { sucursalId: 2, sucursal: 'San Vicente' }, { sucursalId: 9, sucursal: 'Reclamos', esReclamos: true }];

    function abrirModificacion(fila: number, d: FacturaVentaDetalle) {
      botonEn(filas()[fila], 'Modificar')!.click();
      servidor.expectOne(`/api/facturas-venta/${d.id}`).flush(d);
      servidor.expectOne(`/api/articulos/${d.lineas[0].articuloId}`).flush(ficha(salidas));
      fixture.detectChanges();
      expect(dialogo()).withContext('diálogo de modificación').not.toBeNull();
    }
    const select = () => dialogo()?.querySelector<HTMLSelectElement>('select') ?? undefined;
    const opciones = () => Array.from(select()?.options ?? []).map(o => o.textContent!.trim());
    const guardar = () => { botonEn(dialogo()!, 'Guardar')!.click(); fixture.detectChanges(); };

    beforeEach(() => iniciar('OPERADOR'));

    it('un OPERADOR también modifica; el diálogo arranca con la salida, la OC y el móvil de la factura, sin Reclamos', async () => {
      mostrar([factura(1, 'A-1'), factura(2, 'A-2')]);
      abrirModificacion(1, detalle(2, 'A-2'));
      await fixture.whenStable();
      fixture.detectChanges();

      expect(dialogo()!.querySelector('h2')?.textContent).toContain('A-2');
      expect(opciones()).toEqual(['Fragueiro', 'San Vicente']);
      expect(select()!.selectedOptions[0]?.textContent?.trim()).toBe('Fragueiro');
      expect(campo('Orden de compra')?.value).toBe('OC-1');
      expect(campo('Móvil')?.value).toBe('M-3');
    });

    it('CA-001 (023): cambia la salida y la OC; manda solo eso, avisa el movimiento de stock y recarga', async () => {
      c.numero = 'A';
      buscar();
      servidor.expectOne(r => r.url === '/api/facturas-venta').flush(pagina([factura(1, 'A-1')], 25, 2));
      fixture.detectChanges();
      abrirModificacion(0, detalle(1, 'A-1'));
      await fixture.whenStable();
      escribir(select(), select()!.options[1].value);
      escribir(campo('Orden de compra'), ' OC-9 ');
      guardar();

      const pedido = servidor.expectOne('/api/facturas-venta/1');
      expect(pedido.request.method).toBe('PUT');
      expect(pedido.request.body).toEqual({ sucursalId: 2, ordenCompra: 'OC-9', movil: 'M-3' });
      expect(botonEn(dialogo()!, 'Guardando…')?.disabled).withContext('deshabilitado mientras envía').toBeTrue();
      pedido.flush(null);
      fixture.detectChanges();

      expect(dialogo()).toBeNull();
      const recarga = servidor.expectOne(r => r.url === '/api/facturas-venta');
      expect([recarga.request.params.get('pagina'), recarga.request.params.get('numero')]).toEqual(['2', 'A']);
      recarga.flush(pagina([factura(1, 'A-1')], 25, 2));
      fixture.detectChanges();
      const aviso = raiz().querySelector('[role="status"]')?.textContent;
      expect(aviso).toContain('Factura A-1 modificada.');
      expect(aviso).toContain('volvió a Fragueiro');
      expect(aviso).toContain('San Vicente');
    });

    it('con la misma salida, el aviso no habla de stock; una OC vacía viaja vacía (se borra)', async () => {
      mostrar([factura(1, 'A-1')]);
      abrirModificacion(0, detalle(1, 'A-1'));
      await fixture.whenStable();
      escribir(campo('Orden de compra'), '   ');
      guardar();

      const pedido = servidor.expectOne('/api/facturas-venta/1');
      expect(pedido.request.body).toEqual({ sucursalId: 1, ordenCompra: '', movil: 'M-3' });
      pedido.flush(null);
      servidor.expectOne(r => r.url === '/api/facturas-venta').flush(pagina([factura(1, 'A-1')]));
      fixture.detectChanges();
      const aviso = raiz().querySelector('[role="status"]')?.textContent ?? '';
      expect(aviso).toContain('Factura A-1 modificada.');
      expect(aviso).not.toContain('stock');
    });

    it('sin cambios no manda nada y lo dice', async () => {
      mostrar([factura(1, 'A-1')]);
      abrirModificacion(0, detalle(1, 'A-1'));
      await fixture.whenStable();
      escribir(campo('Orden de compra'), ' OC-1 ');
      guardar();
      servidor.expectNone('/api/facturas-venta/1');
      expect(dialogo()?.querySelector('[role="alert"]')?.textContent).toContain('No cambiaste nada.');
    });

    it('una factura sin OC ni móvil arranca con los campos vacíos', async () => {
      mostrar([factura(1, 'A-1')]);
      abrirModificacion(0, detalle(1, 'A-1', { ordenCompra: null, movil: null }));
      await fixture.whenStable();
      expect(campo('Orden de compra')?.value).toBe('');
      expect(campo('Móvil')?.value).toBe('');
    });

    // Verificador ronda 1 (m18): la reversión de una anulación anterior no queda junto al aviso de una modificación.
    it('modificar otra factura saca la reversión de una anulación anterior', async () => {
      TestBed.inject(SesionActual).sesion.set({ token: 't', nombreUsuario: 'u', rol: 'ADMINISTRADOR', sucursalId: 1 });
      mostrar([factura(1, 'A-1'), factura(2, 'A-2')]);
      botonEn(filas()[0], 'Anular')!.click();
      servidor.expectOne('/api/facturas-venta/1').flush(detalle(1, 'A-1'));
      fixture.detectChanges();
      escribir(campo('Motivo'), 'Error de carga');
      botonEn(dialogo()!, 'Anular')!.click();
      servidor.expectOne('/api/facturas-venta/1/anulacion').flush(null);
      servidor.expectOne(r => r.url === '/api/facturas-venta').flush(pagina([factura(1, 'A-1', true), factura(2, 'A-2')]));
      fixture.detectChanges();
      expect(raiz().querySelector('[data-reversion]')).not.toBeNull();

      abrirModificacion(1, detalle(2, 'A-2'));
      await fixture.whenStable();
      escribir(campo('Móvil'), 'M-9');
      guardar();
      servidor.expectOne('/api/facturas-venta/2').flush(null);
      servidor.expectOne(r => r.url === '/api/facturas-venta').flush(pagina([factura(1, 'A-1', true), factura(2, 'A-2')]));
      fixture.detectChanges();
      expect(raiz().querySelector('[role="status"]')?.textContent).toContain('Factura A-2 modificada.');
      expect(raiz().querySelector('[data-reversion]')).toBeNull();
    });

    it('si la API la rechaza, muestra su mensaje en el diálogo y no recarga', async () => {
      mostrar([factura(1, 'A-1')]);
      abrirModificacion(0, detalle(1, 'A-1'));
      await fixture.whenStable();
      escribir(campo('Móvil'), 'M-4');
      guardar();
      servidor.expectOne('/api/facturas-venta/1').flush({ detail: 'La factura A-1 está anulada.' }, { status: 409, statusText: 'Conflict' });
      fixture.detectChanges();
      expect(dialogo()?.querySelector('[role="alert"]')?.textContent).toContain('está anulada');
      expect(botonEn(dialogo()!, 'Guardar')?.disabled).toBeFalse();
      servidor.expectNone(r => r.url === '/api/facturas-venta');
    });

    it('si la ficha del artículo falla, no abre el diálogo y lo avisa', () => {
      mostrar([factura(1, 'A-1')]);
      botonEn(filas()[0], 'Modificar')!.click();
      servidor.expectOne('/api/facturas-venta/1').flush(detalle(1, 'A-1'));
      servidor.expectOne('/api/articulos/100').flush({ detail: 'Sin conexión.' }, { status: 500, statusText: 'Error' });
      fixture.detectChanges();
      expect(dialogo()).toBeNull();
      expect(raiz().querySelector('[role="alert"]')?.textContent).toContain('Sin conexión.');
      expect(filas().length).withContext('el listado sigue a la vista').toBe(1);
    });

    it('abrir «Modificar» en otra fila cancela la lectura de la anterior', () => {
      mostrar([factura(1, 'A-1'), factura(2, 'A-2')]);
      botonEn(filas()[0], 'Modificar')!.click();
      const primera = servidor.expectOne('/api/facturas-venta/1');
      botonEn(filas()[1], 'Modificar')!.click();
      expect(primera.cancelled).withContext('la lectura de la A-1 se cancela').toBeTrue();
      servidor.expectOne('/api/facturas-venta/2').flush(detalle(2, 'A-2'));
      servidor.expectOne('/api/articulos/100').flush(ficha(salidas));
      fixture.detectChanges();
      expect(dialogo()!.querySelector('h2')?.textContent).toContain('A-2');
    });
  });
});
