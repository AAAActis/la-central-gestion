import { HttpTestingController, TestRequest, provideHttpClientTesting } from '@angular/common/http/testing';
import { ComponentFixture, TestBed, fakeAsync, tick } from '@angular/core/testing';
import { appConfig } from '../../app.config';
import { RELOJ } from '../../compartido/fecha-abreviada';
import { MODULOS_DEL_SISTEMA } from '../../modulos';
import { SesionActual } from '../../nucleo/sesion';
import { FacturaVenta } from './factura-venta';

/**
 * HU-UI-10 (048) · carga de la factura de venta, por el camino real hasta la API (021 y 019). El total
 * y los subtotales los calcula la pantalla con la misma regla que la API (CA-001); la existencia la
 * informa la API (CA-003).
 */
describe('FacturaVenta · HU-UI-10 (048)', () => {
  let fixture: ComponentFixture<FacturaVenta>;
  let servidor: HttpTestingController;
  let c: FacturaVenta;
  const raiz = () => fixture.nativeElement as HTMLElement;

  const cliente = (id: number, codigo: string) => ({ id, codigo, razonSocial: `Cliente ${codigo}`, cuit: null, activo: true });
  const articulo = (id: number, codigo: string) => ({ id, codigoInterno: codigo, nombre: `Artículo ${codigo}`, activo: true, codigosProveedor: [] });
  const pagina = (...a: unknown[]) => ({ articulos: a, total: a.length, pagina: 1, tamanoPagina: 10, conflictos: [] });
  const precio = (modalidad: string, valor: number | null) =>
    ({ modalidad, base: null, porcentaje: null, precio: valor, calculoManual: false, fechaCalculo: null, usuarioId: null, razonAusencia: null });
  const ficha = (id: number, lista: number | null = 1000, efectivo: number | null = 900) => ({
    id, codigoInterno: `A${id}`, nombre: `Artículo ${id}`, activo: true, costoVigente: 600, ultimoProveedorId: null, codigos: [],
    precios: [precio('Lista', lista), precio('EfectivoTransferencia', efectivo), precio('Costo', 600)],
    existencias: [{ sucursalId: 1, sucursal: 'Fragueiro', cantidad: 5, ubicacionDeposito: null },
      { sucursalId: 2, sucursal: 'San Vicente', cantidad: 3, ubicacionDeposito: null },
      { sucursalId: 3, sucursal: 'Reclamos (depósito)', cantidad: 0, ubicacionDeposito: null, esReclamos: true }],
    totalExistencias: 8, motivoBaja: null,
  });
  const disponibilidad = (articuloId: number, sucursalId: number, cantidad: number, aviso: string | null = null) => ({
    articuloId, sucursalId, sucursal: 'Fragueiro', cantidad, existencia: 5, faltante: aviso ? 1 : 0,
    otrasQueCubren: [], aviso, cubre: !aviso,
  });

  beforeEach(() => {
    // Con los providers de producción: los importes se leen en es-AR.
    TestBed.configureTestingModule({
      imports: [FacturaVenta],
      providers: [...appConfig.providers, provideHttpClientTesting(), { provide: RELOJ, useValue: () => new Date(2026, 11, 13, 10, 0) }],
    });
    TestBed.inject(SesionActual).sesion.set({ token: 't', nombreUsuario: 'u', rol: 'OPERADOR', sucursalId: 1 });
    servidor = TestBed.inject(HttpTestingController);
    fixture = TestBed.createComponent(FacturaVenta);
    c = fixture.componentInstance;
    fixture.detectChanges();
  });

  afterEach(() => servidor.verify());

  const esDisponibilidad = (r: { url: string }) => r.url === '/api/stock/disponibilidad';

  function elegirCliente(codigo = 'C10', id = 10) {
    c.textoCliente = codigo;
    c.enterCliente();
    servidor.expectOne(r => r.url === '/api/clientes').flush({ items: [cliente(id, codigo)], total: 1, pagina: 1, tamanoPagina: 10 });
    fixture.detectChanges();
  }

  /** Agrega por Enter sobre el código exacto y responde la ficha y la disponibilidad de la cantidad inicial (1). */
  function agregar(id: number, codigo: string, f = ficha(id), aviso: string | null = null) {
    c.escribirArticulo(codigo);
    c.enterArticulo();
    servidor.expectOne(r => r.url === '/api/articulos' && r.params.get('texto') === codigo).flush(pagina(articulo(id, codigo)));
    servidor.expectOne(`/api/articulos/${id}`).flush(f);
    servidor.expectOne(esDisponibilidad).flush(disponibilidad(id, 1, 1, aviso));
    fixture.detectChanges();
  }

  function cambiarCantidad(i: number, cantidad: number): TestRequest {
    c.lineas[i].cantidad = cantidad;
    c.cambioCantidad(i);
    return servidor.expectOne(esDisponibilidad);
  }

  function completarCabecera() {
    elegirCliente();
    c.numero = ' 0003-00000045 ';
    c.medioCobro = 'TARJETA DE DEBITO';
  }

  // ---- el módulo ----

  it('es un módulo del menú para ADMINISTRADOR y OPERADOR, como el [Authorize] de la API', () => {
    const modulo = MODULOS_DEL_SISTEMA.find(m => m.ruta === 'factura-venta');
    expect(modulo?.componente).toBe(FacturaVenta);
    expect([...modulo!.roles].sort()).toEqual(['ADMINISTRADOR', 'OPERADOR']);
  });

  // ---- CA-002: el artículo por nombre o por cualquier código ----

  it('CA-002: Enter sobre el código exacto lo incorpora al detalle sin listar', () => {
    agregar(10, 'A10');

    expect(c.lineas.map(l => l.articulo.codigoInterno)).toEqual(['A10']);
    expect(c.articulos()).toEqual([]);
    expect(raiz().textContent).toContain('Artículo A10');
  });

  it('CA-002: por nombre (o un código de proveedor) lista las coincidencias y elegir una la incorpora', () => {
    c.escribirArticulo('filtro');
    c.enterArticulo();
    servidor.expectOne(r => r.url === '/api/articulos').flush(pagina(articulo(10, 'A10'), articulo(11, 'A11')));
    fixture.detectChanges();
    expect(raiz().querySelectorAll('button.opcion').length).toBe(2);

    c.elegirArticulo(articulo(11, 'A11'));
    servidor.expectOne('/api/articulos/11').flush(ficha(11));
    servidor.expectOne(esDisponibilidad).flush(disponibilidad(11, 1, 1));
    fixture.detectChanges();

    expect(c.lineas.map(l => l.articulo.id)).toEqual([11]);
    expect(raiz().querySelectorAll('button.opcion').length).toBe(0);
  });

  it('CA-002: con tres letras o más propone coincidencias aproximadas mientras se escribe', fakeAsync(() => {
    c.escribirArticulo('fil');
    tick(250);
    const pedido = servidor.expectOne(r => r.url === '/api/articulos');
    expect(pedido.request.params.get('aproximada')).toBe('true');
    pedido.flush(pagina(articulo(10, 'A10')));

    expect(c.articulos().map(a => a.id)).toEqual([10]);
  }));

  it('CA-002: sin coincidencias lo dice', () => {
    c.escribirArticulo('zzz');
    c.buscarArticulo();
    servidor.expectOne(r => r.url === '/api/articulos').flush(pagina());
    fixture.detectChanges();

    expect(raiz().querySelector('p.error')?.textContent).toContain('No hay artículos activos para «zzz».');
  });

  it('el mismo artículo dos veces no se agrega: se corrige su línea', () => {
    agregar(10, 'A10');
    c.escribirArticulo('A10');
    c.enterArticulo();
    servidor.expectOne(r => r.url === '/api/articulos').flush(pagina(articulo(10, 'A10')));
    fixture.detectChanges();

    expect(c.lineas.length).toBe(1);
    expect(raiz().querySelector('p.error')?.textContent).toContain('A10 ya está en la factura');
  });

  // ---- P8-01 (supuesto provisorio): el precio propuesto sigue al medio de cobro ----

  it('P8-01: con tarjeta propone el precio de Lista; con efectivo o transferencia, el de EfectivoTransferencia', () => {
    c.medioCobro = 'TARJETA DE CREDITO';
    agregar(10, 'A10');
    expect(c.lineas[0].precioUnitario).toBe(1000);

    c.cambiarMedioCobro('EFECTIVO');
    expect(c.lineas[0].precioUnitario).toBe(900);
    c.cambiarMedioCobro('TRANSFERENCIA');
    expect(c.lineas[0].precioUnitario).toBe(900);
  });

  it('P8-01: un precio cambiado a mano no se pisa al cambiar el medio de cobro', () => {
    c.medioCobro = 'TARJETA DE CREDITO';
    agregar(10, 'A10');
    c.lineas[0].precioUnitario = 1234;
    c.cambioPrecio(0);

    c.cambiarMedioCobro('EFECTIVO');

    expect(c.lineas[0].precioUnitario).toBe(1234);
  });

  it('P8-01: sin precio de la modalidad no se propone nada (nunca cero)', () => {
    c.medioCobro = 'CUENTA CORRIENTE';
    agregar(10, 'A10', ficha(10, null));

    expect(c.lineas[0].precioUnitario).toBeNull();
  });

  // ---- CA-001: subtotales y total en pantalla, no editables ----

  it('CA-001: el total es la suma de los subtotales redondeados, y se recalcula al cambiar una línea', () => {
    c.medioCobro = 'TARJETA DE CREDITO';
    agregar(10, 'A10');
    agregar(11, 'A11');
    expect(c.total()).toBe(2000);

    cambiarCantidad(0, 2.5).flush(disponibilidad(10, 1, 2.5));
    c.lineas[1].precioUnitario = 0.01;
    c.lineas[1].cantidad = 0.5;
    c.cambioPrecio(1);
    servidor.match(esDisponibilidad);
    fixture.detectChanges();

    // 2,5 × 1000 + (0,5 × 0,01 = 0,005 → 0,01, alejándose del cero como la API).
    expect(c.subtotal(c.lineas[1])).toBe(0.01);
    expect(c.total()).toBe(2500.01);
    expect(raiz().querySelector('[data-total]')?.textContent).toContain('2.500,01');
  });

  it('CA-001: el total no es un campo editable', () => {
    agregar(10, 'A10');

    const total = raiz().querySelector('[data-total]')!;
    expect(total.querySelector('input, select, textarea')).toBeNull();
    expect(total.closest('input, select, textarea')).toBeNull();
  });

  it('CA-001: una línea sin precio no suma y el total lo avisa', () => {
    c.medioCobro = 'CUENTA CORRIENTE';
    agregar(10, 'A10', ficha(10, null));
    fixture.detectChanges();

    expect(c.total()).toBe(0);
    expect(raiz().querySelector('[data-total]')?.textContent).toContain('sin precio');
  });

  // ---- CA-003: la existencia de la salida, al cargar la línea ----

  it('CA-003: al cargar la línea pide la disponibilidad en la salida con la cantidad', () => {
    c.escribirArticulo('A10');
    c.enterArticulo();
    servidor.expectOne(r => r.url === '/api/articulos').flush(pagina(articulo(10, 'A10')));
    servidor.expectOne('/api/articulos/10').flush(ficha(10));
    const pedido = servidor.expectOne(esDisponibilidad);

    expect(['articuloId', 'sucursalId', 'cantidad'].map(p => pedido.request.params.get(p))).toEqual(['10', '1', '1']);
    pedido.flush(disponibilidad(10, 1, 1));
  });

  it('CA-003: si no alcanza, muestra el aviso de la API bajo la línea y se puede seguir', () => {
    agregar(10, 'A10');
    completarCabecera();
    const aviso = 'En Fragueiro hay 5: faltan 2. San Vicente tiene 3: pedilo desde ahí. Podés seguir con la venta.';

    cambiarCantidad(0, 7).flush(disponibilidad(10, 1, 7, aviso));
    fixture.detectChanges();

    const avisos = raiz().querySelectorAll('[data-disponibilidad]');
    expect(avisos.length).toBe(1);
    expect(avisos[0].getAttribute('role')).toBe('status');
    expect(avisos[0].textContent).toContain(aviso);
    expect(raiz().querySelector<HTMLButtonElement>('button[data-registrar]')!.disabled).toBeFalse();
  });

  it('CA-003: si alcanza, no hay aviso; y si después alcanza, el aviso se va', () => {
    agregar(10, 'A10', ficha(10), 'En Fragueiro hay 0: faltan 1.');
    expect(raiz().querySelectorAll('[data-disponibilidad]').length).toBe(1);

    cambiarCantidad(0, 0.5).flush(disponibilidad(10, 1, 0.5));
    fixture.detectChanges();

    expect(raiz().querySelectorAll('[data-disponibilidad]').length).toBe(0);
  });

  it('CA-003: cambiar la salida vuelve a consultar cada línea con la sucursal nueva', () => {
    agregar(10, 'A10');
    agregar(11, 'A11');

    c.cambiarSalida(2);
    const pedidos = servidor.match(esDisponibilidad);

    expect(pedidos.map(p => [p.request.params.get('articuloId'), p.request.params.get('sucursalId')])).toEqual([['10', '2'], ['11', '2']]);
    pedidos.forEach(p => p.flush(disponibilidad(Number(p.request.params.get('articuloId')), 2, 1)));
  });

  it('CA-003: una respuesta vieja (de una cantidad anterior) no pisa el aviso de la última', () => {
    agregar(10, 'A10');
    const vieja = cambiarCantidad(0, 9);
    const nueva = cambiarCantidad(0, 1);

    nueva.flush(disponibilidad(10, 1, 1));
    vieja.flush(disponibilidad(10, 1, 9, 'En Fragueiro hay 5: faltan 4.'));
    fixture.detectChanges();

    expect(raiz().querySelectorAll('[data-disponibilidad]').length).toBe(0);
  });

  it('las salidas que se ofrecen no incluyen el depósito Reclamos y arrancan en la de la sesión', () => {
    agregar(10, 'A10');

    expect(c.sucursales().map(s => s.id)).toEqual([1, 2]);
    expect(c.salida).toBe(1);
    const opciones = Array.from(raiz().querySelectorAll('select[name="salida"] option')).map(o => o.textContent?.trim());
    expect(opciones).not.toContain('Reclamos (depósito)');
  });

  // ---- CA-004: sin líneas no se confirma ----

  it('CA-004: sin líneas, «Registrar» no se habilita y no viaja nada', () => {
    completarCabecera();
    fixture.detectChanges();

    expect(raiz().querySelector<HTMLButtonElement>('button[data-registrar]')!.disabled).toBeTrue();
    c.registrar();
    fixture.detectChanges();

    servidor.expectNone(r => r.url === '/api/facturas-venta');
    expect(raiz().querySelector('p.error')?.textContent).toContain('al menos un artículo');
  });

  it('CA-004: después de quitar la única línea, vuelve a bloquearse', () => {
    agregar(10, 'A10');
    completarCabecera();
    c.quitarLinea(0);
    fixture.detectChanges();

    expect(raiz().querySelector<HTMLButtonElement>('button[data-registrar]')!.disabled).toBeTrue();
  });

  // ---- El registro ----

  it('registrar manda la factura a la API y muestra el número y el total que devolvió', () => {
    completarCabecera();
    agregar(10, 'A10');
    c.lineas[0].precioUnitario = 1500;
    c.cambioPrecio(0);
    cambiarCantidad(0, 3).flush(disponibilidad(10, 1, 3));
    c.ordenCompra = ' OC-1 ';
    c.movil = '';
    c.conComprobanteFiscal = false;

    c.registrar();
    const pedido = servidor.expectOne(r => r.url === '/api/facturas-venta' && r.method === 'POST');
    expect(pedido.request.body).toEqual({
      clienteId: 10, numero: '0003-00000045', fecha: '2026-12-13', sucursalId: 1, medioCobro: 'TARJETA DE DEBITO',
      lineas: [{ articuloId: 10, cantidad: 3, precioUnitario: 1500 }],
      ordenCompra: 'OC-1', movil: null, conComprobanteFiscal: false,
    });
    pedido.flush({ id: 77, total: 4500 });
    fixture.detectChanges();

    expect(raiz().textContent).toContain('Factura 0003-00000045 registrada');
    expect(raiz().textContent).toContain('4.500,00');
  });

  it('un rechazo de la API (número repetido) se muestra y la carga queda como estaba', () => {
    completarCabecera();
    agregar(10, 'A10');

    c.registrar();
    servidor.expectOne(r => r.url === '/api/facturas-venta').flush(
      { detail: 'Ya hay una factura activa con el número 0003-00000045 (Id 5, del 01/12/2026).' },
      { status: 409, statusText: 'Conflict' });
    fixture.detectChanges();

    expect(raiz().querySelector('p.error')?.textContent).toContain('Id 5');
    expect(c.lineas.length).toBe(1);
  });

  it('sin cliente no viaja nada y lo pide', () => {
    agregar(10, 'A10');
    c.numero = '1';
    c.medioCobro = 'EFECTIVO';

    c.registrar();
    fixture.detectChanges();

    servidor.expectNone(r => r.url === '/api/facturas-venta');
    expect(raiz().querySelector('p.error')?.textContent).toContain('cliente');
  });

  it('el cliente se elige por Enter sobre el código exacto', () => {
    elegirCliente('C10');

    expect(c.cliente()?.codigo).toBe('C10');
    expect(raiz().textContent).toContain('Cliente C10');
  });

  // Javi, 14/12: la API trae primero el código exacto y además los que empiezan igual.
  function enterConClientes(texto: string, ...codigos: string[]) {
    c.textoCliente = texto;
    const campo = raiz().querySelector<HTMLInputElement>('input[name="textoCliente"]')!;
    campo.dispatchEvent(new KeyboardEvent('keydown', { key: 'Enter' }));
    servidor.expectOne(r => r.url === '/api/clientes' && r.params.get('texto') === texto)
      .flush({ items: codigos.map((codigo, i) => cliente(i + 1, codigo)), total: codigos.length, pagina: 1, tamanoPagina: 10 });
    fixture.detectChanges();
  }

  it('Enter sobre «1» elige el 00001 aunque vengan 11, 111 y 12', () => {
    enterConClientes('1', '00001', '11', '111', '12');

    expect(c.cliente()?.codigo).toBe('00001');
  });

  it('escribir no elige ni consulta: recién con Enter', () => {
    const campo = raiz().querySelector<HTMLInputElement>('input[name="textoCliente"]')!;
    for (const texto of ['1', '11']) {
      campo.value = texto;
      campo.dispatchEvent(new Event('input'));
      campo.dispatchEvent(new Event('blur'));
    }

    expect(c.cliente()).toBeNull();
    servidor.expectNone(r => r.url === '/api/clientes');
  });

  it('con dos códigos equivalentes no elige: los lista', () => {
    enterConClientes('1', '00001', '1');

    expect(c.cliente()).toBeNull();
    expect(raiz().querySelectorAll('button.opcion').length).toBe(2);
  });

  it('«Cambiar» después de elegir por Enter deja buscar otro cliente', () => {
    enterConClientes('1', '00001', '11');
    Array.from(raiz().querySelectorAll('button')).find(b => b.textContent?.trim() === 'Cambiar')!.click();
    fixture.detectChanges();
    enterConClientes('11', '11', '111');

    expect(c.cliente()?.codigo).toBe('11');
  });

  it('con letras, Enter sobre «A1» no elige el 0A1', () => {
    enterConClientes('A1', '0A1');

    expect(c.cliente()).toBeNull();
  });

  it('«Cargar otra factura» deja el formulario vacío', () => {
    completarCabecera();
    agregar(10, 'A10');
    c.registrar();
    servidor.expectOne(r => r.url === '/api/facturas-venta').flush({ id: 77, total: 1000 });
    fixture.detectChanges();

    c.nueva();
    fixture.detectChanges();

    expect(c.registrada()).toBeNull();
    expect(c.lineas).toEqual([]);
    expect(c.cliente()).toBeNull();
    expect(c.numero).toBe('');
  });

  // ---- /code-review de la 048a ----

  it('una línea sin precio no viaja como $ 0: se pide el precio', () => {
    completarCabecera();
    c.medioCobro = 'CUENTA CORRIENTE';
    agregar(10, 'A10', ficha(10, null));

    c.registrar();
    fixture.detectChanges();

    servidor.expectNone(r => r.url === '/api/facturas-venta');
    expect(raiz().querySelector('p.error')?.textContent).toContain('precio');
  });

  it('una línea sin cantidad tampoco viaja', () => {
    completarCabecera();
    agregar(10, 'A10');
    c.lineas[0].cantidad = null;

    c.registrar();
    fixture.detectChanges();

    servidor.expectNone(r => r.url === '/api/facturas-venta');
    expect(raiz().querySelector('p.error')?.textContent).toContain('cantidad');
  });

  it('sin medio de cobro no viaja y lo pide', () => {
    completarCabecera();
    agregar(10, 'A10');
    c.medioCobro = '';

    c.registrar();
    fixture.detectChanges();

    servidor.expectNone(r => r.url === '/api/facturas-venta');
    expect(raiz().querySelector('p.error')?.textContent).toContain('medio de cobro');
  });

  it('Enter en la cantidad o en el precio no registra la factura', () => {
    agregar(10, 'A10');
    // Las de la línea se ubican por su aria-label: con [name] de NgModel, el atributo no llega al DOM.
    for (const selector of ['input[aria-label="Cantidad"]', 'input[aria-label="Precio unitario"]',
      'input[name="numero"]', 'input[name="ordenCompra"]', 'input[name="movil"]']) {
      const evento = new KeyboardEvent('keydown', { key: 'Enter', bubbles: true, cancelable: true });
      raiz().querySelector(selector)!.dispatchEvent(evento);
      expect(evento.defaultPrevented).withContext(selector).toBeTrue();
    }
  });

  // En binario, 0,015 × 1035 da 15,524999…: redondear el float daría 15,52; la API redondea el decimal exacto (15,525 → 15,53).
  it('CA-001: el subtotal redondea el decimal exacto como la API (0,015 × 1035 → 15,53; 0,022 × 792,50 → 17,44)', () => {
    agregar(10, 'A10');
    c.lineas[0].precioUnitario = 1035;
    c.cambioPrecio(0);
    cambiarCantidad(0, 0.015).flush(disponibilidad(10, 1, 0.015));
    expect(c.subtotal(c.lineas[0])).toBe(15.53);

    c.lineas[0].precioUnitario = 792.5;
    cambiarCantidad(0, 0.022).flush(disponibilidad(10, 1, 0.022));
    expect(c.subtotal(c.lineas[0])).toBe(17.44);
    expect(c.total()).toBe(17.44);
  });

  it('CA-003: si la ficha no llega, igual se consulta la disponibilidad de la línea', () => {
    c.escribirArticulo('A10');
    c.enterArticulo();
    servidor.expectOne(r => r.url === '/api/articulos').flush(pagina(articulo(10, 'A10')));
    servidor.expectOne('/api/articulos/10').flush({ detail: 'falla' }, { status: 500, statusText: 'Error' });

    servidor.expectOne(esDisponibilidad).flush(disponibilidad(10, 1, 1, 'En Fragueiro hay 0: faltan 1.'));
    fixture.detectChanges();
    expect(raiz().querySelectorAll('[data-disponibilidad]').length).toBe(1);
  });

  it('sin salida no viaja y la pide (no manda la sucursal 0)', () => {
    completarCabecera();
    agregar(10, 'A10');
    c.salida = null;

    c.registrar();
    fixture.detectChanges();

    servidor.expectNone(r => r.url === '/api/facturas-venta');
    expect(raiz().querySelector('p.error')?.textContent).toContain('salida');
  });

  it('si la sucursal de la sesión no es una salida posible, arranca en la primera que se ofrece', () => {
    TestBed.inject(SesionActual).sesion.set({ token: 't', nombreUsuario: 'u', rol: 'OPERADOR', sucursalId: 3 });
    fixture = TestBed.createComponent(FacturaVenta);
    c = fixture.componentInstance;
    fixture.detectChanges();

    agregar(10, 'A10');

    expect(c.salida).toBe(1);
  });

  it('«Cargar otra factura» vuelve la salida a la de la sesión y vacía el medio de cobro y las búsquedas', () => {
    agregar(10, 'A10');
    c.cambiarSalida(2);
    servidor.expectOne(esDisponibilidad).flush(disponibilidad(10, 2, 1));
    c.medioCobro = 'EFECTIVO';
    c.textoArticulo = 'algo';
    c.articulos.set([articulo(11, 'A11')]);

    c.nueva();

    expect([c.salida, c.medioCobro, c.textoArticulo, c.articulos().length]).toEqual([1, '', '', 0]);
  });

  it('CA-002: al acortar el texto por debajo de tres letras, las sugerencias viejas se van', fakeAsync(() => {
    c.escribirArticulo('filtro');
    tick(250);
    servidor.expectOne(r => r.url === '/api/articulos').flush(pagina(articulo(10, 'A10')));
    expect(c.articulos().length).toBe(1);

    c.escribirArticulo('fi');
    tick(250);

    expect(c.articulos()).toEqual([]);
  }));

  // ---- verificador-tdd ronda 1 ----

  it('una fecha mal tipeada no viaja vacía: se pide corregirla', () => {
    completarCabecera();
    agregar(10, 'A10');
    c.textoFecha = '31/02';
    c.fijarFecha();

    c.registrar();
    fixture.detectChanges();

    servidor.expectNone(r => r.url === '/api/facturas-venta');
    expect(raiz().querySelector('p.error[role="alert"]')?.textContent).toContain('fecha');
  });

  it('el total que se informa al registrar es el que devolvió la API, no el de la pantalla', () => {
    completarCabecera();
    agregar(10, 'A10');

    c.registrar();
    servidor.expectOne(r => r.url === '/api/facturas-venta').flush({ id: 77, total: 1234.5 });
    fixture.detectChanges();

    expect(c.registrada()?.total).toBe(1234.5);
    expect(raiz().textContent).toContain('1.234,50');
  });
});
