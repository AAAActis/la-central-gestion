import { DecimalPipe } from '@angular/common';
import { Component, inject, signal } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { FormsModule } from '@angular/forms';
import { Subject, catchError, debounceTime, filter, map, of, switchMap } from 'rxjs';
import {
  ApiLaCentral, ArticuloResultado, FacturaVentaNueva, FichaArticulo, MEDIOS_DE_COBRO, TerceroResumen, mensajeDeError,
} from '../../nucleo/api';
import { SesionActual } from '../../nucleo/sesion';
import { RELOJ, aTextoFecha, hoyIso, interpretarFecha } from '../../compartido/fecha-abreviada';
import { exactoArticulo, exactoProveedor } from '../../compartido/codigo-exacto';

export interface LineaVentaEnCarga {
  articulo: ArticuloResultado;
  cantidad: number | null;
  precioUnitario: number | null;
  /** P8-01: los precios de la ficha que se proponen según el medio de cobro. */
  precioLista?: number | null;
  precioEfectivo?: number | null;
  /** Un precio cambiado a mano no se vuelve a proponer. */
  precioTocado?: boolean;
  /** CA-003: el aviso de la API para la cantidad y la salida de ahora; null si alcanza. */
  aviso?: string | null;
  /** Cada consulta de disponibilidad sube la versión: una respuesta vieja no pisa la última. */
  consulta?: number;
}

interface Sucursal { id: number; nombre: string; }

/** Las salidas posibles: las existencias de la ficha, sin el depósito Reclamos (como en la API). */
const salidas = (f: FichaArticulo): Sucursal[] =>
  f.existencias.filter(e => !e.esReclamos).map(e => ({ id: e.sucursalId, nombre: e.sucursal }));

/**
 * El subtotal en centavos con la regla de la API (FacturaVentaDetalle.Subtotal): cantidad × precio redondeado a dos
 * decimales, alejándose del cero. Se calcula en enteros (milésimas × centavos): en binario, 0,015 × 1035 da
 * 15,52499…, y redondear ese float daría un centavo menos. Cantidad y precio son ≥ 0.
 */
const subtotalEnCentavos = (cantidad: number, precio: number): bigint =>
  (BigInt(Math.round(cantidad * 1000)) * BigInt(Math.round(precio * 100)) + 500n) / 1000n;

/** P8-01 (supuesto provisorio D-S8-03): efectivo y transferencia van con EfectivoTransferencia; el resto, con Lista. */
const conPrecioEfectivo = (medio: string) => medio === 'EFECTIVO' || medio === 'TRANSFERENCIA';

/**
 * HU-UI-10 (048) · carga de la factura de venta (HU-FVE-01). El total se calcula acá con la regla de la API
 * y no se edita (CA-001); el artículo se busca por nombre o código (CA-002); cada línea consulta la
 * existencia de la salida y muestra el aviso sin bloquear (CA-003); sin líneas no se registra (CA-004).
 */
@Component({
  selector: 'app-factura-venta',
  imports: [FormsModule, DecimalPipe],
  template: `
    @if (registrada(); as r) {
      <section class="tarjeta ancho-form">
        <h2>Factura {{ r.numero }} registrada</h2>
        <p>Total: <strong>$ {{ r.total | number: '1.2-2' }}</strong>. La existencia de cada artículo bajó en la sucursal de salida.</p>
        <button type="button" class="primario" (click)="nueva()">Cargar otra factura</button>
      </section>
    } @else {
      <form (ngSubmit)="registrar()" (keydown.enter)="sinEnvioConEnter($event)">
        <section class="tarjeta">
          <h2>Cliente</h2>
          @if (cliente(); as cl) {
            <p>Cliente: <strong>{{ cl.razonSocial }}</strong> <span class="tenue mono">({{ cl.codigo }})</span>
              <button type="button" class="secundario" (click)="cliente.set(null)">Cambiar</button></p>
          } @else {
            <div class="fila">
              <input name="textoCliente" [(ngModel)]="textoCliente" placeholder="Código o nombre del cliente"
                aria-label="Código o nombre del cliente" (keydown.enter)="$event.preventDefault(); enterCliente()" />
              <button type="button" class="secundario" (click)="buscarCliente()">Buscar cliente</button>
            </div>
            @if (errorCliente()) { <p class="error">{{ errorCliente() }}</p> }
            @for (cl of clientes(); track cl.id) {
              <button type="button" class="opcion" (click)="elegirCliente(cl)"><span class="mono">{{ cl.codigo }}</span> {{ cl.razonSocial }}</button>
            }
          }
        </section>

        <section class="tarjeta">
          <h2>Datos del comprobante</h2>
          <div class="campos">
            <label>Número
              <input name="numero" [(ngModel)]="numero" maxlength="30" required class="mono" /></label>
            <label>Fecha
              <input name="fecha" [(ngModel)]="textoFecha" placeholder="dd/mm/aaaa" inputmode="numeric" class="mono" required
                (keydown.enter)="$event.preventDefault(); fijarFecha()" (blur)="fijarFecha()"
                [attr.aria-invalid]="!!errorFecha() || null" [attr.aria-describedby]="errorFecha() ? 'error-fecha' : null" />
              @if (errorFecha(); as e) { <span class="error" id="error-fecha">{{ e }}</span> }
            </label>
            <label>Medio de cobro
              <select name="medioCobro" [ngModel]="medioCobro" (ngModelChange)="cambiarMedioCobro($event)" required>
                <option value="" disabled>Elegí</option>
                @for (m of medios; track m) { <option [value]="m">{{ m }}</option> }
              </select>
            </label>
            @if (sucursales().length > 0) {
              <label>Salida
                <select name="salida" [ngModel]="salida" (ngModelChange)="cambiarSalida($event)">
                  @for (s of sucursales(); track s.id) { <option [ngValue]="s.id">{{ s.nombre }}</option> }
                </select>
              </label>
            }
            <label>Orden de compra <input name="ordenCompra" [(ngModel)]="ordenCompra" maxlength="40" /></label>
            <label>Móvil <input name="movil" [(ngModel)]="movil" maxlength="40" /></label>
          </div>
          <label class="check"><input type="checkbox" name="comprobanteFiscal" [(ngModel)]="conComprobanteFiscal" /> Con comprobante fiscal</label>
          <p class="ayuda">Fecha: 5 es el día 5 de este mes; 2010, el 20/10 de este año. La salida arranca en tu sucursal y se puede cambiar.</p>
        </section>

        <section class="tarjeta">
          <h2>Artículos vendidos</h2>
          @if (lineas.length === 0) {
            <p class="vacio">Todavía no hay líneas. Escribí el código o el nombre de un artículo.</p>
          } @else {
            <div class="tabla-caja">
            <table class="sin-seleccion lineas">
              <thead><tr><th>Artículo</th><th>Cantidad</th><th>Precio unitario</th><th>Subtotal</th><th></th></tr></thead>
              <tbody>
                @for (l of lineas; track $index; let i = $index) {
                  <tr>
                    <td><span class="mono">{{ l.articulo.codigoInterno }}</span> {{ l.articulo.nombre }}</td>
                    <td><input type="number" min="0" step="any" class="corto" aria-label="Cantidad" [name]="'cantidad' + i"
                      [(ngModel)]="l.cantidad" (change)="cambioCantidad(i)" required /></td>
                    <td><input type="number" min="0" step="0.01" class="corto" aria-label="Precio unitario" [name]="'precio' + i"
                      [(ngModel)]="l.precioUnitario" (input)="cambioPrecio(i)" required placeholder="Sin precio" /></td>
                    <td>@if (l.precioUnitario !== null) { $ {{ subtotal(l) | number: '1.2-2' }} } @else { <span class="tenue">sin precio</span> }</td>
                    <td class="acciones"><button type="button" class="secundario" (click)="quitarLinea(i)">Quitar</button></td>
                  </tr>
                  @if (l.aviso) {
                    <tr><td colspan="5"><p class="aviso alerta" role="status" data-disponibilidad>{{ l.aviso }}</p></td></tr>
                  }
                }
              </tbody>
            </table>
            </div>
          }
          <div class="fila agregar">
            <input name="textoArticulo" [ngModel]="textoArticulo" (ngModelChange)="escribirArticulo($event)"
              placeholder="Código o nombre del artículo" aria-label="Código o nombre del artículo"
              (keydown.enter)="$event.preventDefault(); enterArticulo()" />
            <button type="button" class="secundario" (click)="buscarArticulo()">Buscar artículo</button>
          </div>
          @if (errorArticulo()) { <p class="error">{{ errorArticulo() }}</p> }
          @for (a of articulos(); track a.id) {
            <button type="button" class="opcion" (click)="elegirArticulo(a)"><span class="mono">{{ a.codigoInterno }}</span> {{ a.nombre }}</button>
          }
        </section>

        <section class="tarjeta">
          <h2>Total de la factura</h2>
          <p data-total>Total: <strong>$ {{ total() | number: '1.2-2' }}</strong>
            @if (haySinPrecio()) { <span class="tenue">(hay líneas sin precio: no suman)</span> }</p>
          @if (errorRegistro()) { <p class="error" role="alert">{{ errorRegistro() }}</p> }
          <div class="fila">
            <button type="submit" class="primario" data-registrar [disabled]="lineas.length === 0 || registrando()">Registrar la venta</button>
            @if (lineas.length === 0) { <span class="tenue">Agregá al menos un artículo para registrar.</span> }
            <span class="tenue">Se descuenta la existencia en la salida, aunque quede en negativo.</span>
          </div>
        </section>
      </form>
    }
  `,
})
export class FacturaVenta {
  private readonly api = inject(ApiLaCentral);
  private readonly sesion = inject(SesionActual);
  private readonly reloj = inject(RELOJ);
  private readonly escrito = new Subject<string>();

  readonly medios = MEDIOS_DE_COBRO;

  textoCliente = '';
  readonly clientes = signal<TerceroResumen[]>([]);
  readonly cliente = signal<TerceroResumen | null>(null);
  readonly errorCliente = signal<string | null>(null);

  numero = '';
  /** Viaja a la API como aaaa-mm-dd; en pantalla se tipea abreviada, como en la compra. */
  fecha = hoyIso(this.reloj());
  textoFecha = aTextoFecha(this.fecha);
  readonly errorFecha = signal<string | null>(null);
  medioCobro = '';
  ordenCompra = '';
  movil = '';
  conComprobanteFiscal = true;
  /** La salida arranca en la sucursal de la sesión; las opciones salen de la ficha del primer artículo. */
  salida: number | null = this.sesion.sesion()?.sucursalId ?? null;
  readonly sucursales = signal<Sucursal[]>([]);

  textoArticulo = '';
  readonly articulos = signal<ArticuloResultado[]>([]);
  readonly errorArticulo = signal<string | null>(null);
  lineas: LineaVentaEnCarga[] = [];

  readonly registrando = signal(false);
  readonly errorRegistro = signal<string | null>(null);
  readonly registrada = signal<{ numero: string; total: number } | null>(null);

  constructor() {
    // CA-002: con tres caracteres o más, coincidencias aproximadas mientras se escribe.
    this.escrito.pipe(
      debounceTime(250),
      filter(texto => texto.length >= 3),
      switchMap(texto => this.api.buscar(texto, false, 1, 10, true).pipe(
        map(p => ({ texto, articulos: p.articulos })),
        catchError(() => of({ texto, articulos: [] as ArticuloResultado[] })))),
      takeUntilDestroyed(),
    ).subscribe(r => {
      if (r.texto === this.textoArticulo.trim()) this.articulos.set(r.articulos);
    });
  }

  buscarCliente(alTerminar?: (c: TerceroResumen[]) => boolean) {
    this.errorCliente.set(null);
    const texto = this.textoCliente;
    this.api.terceros('clientes', texto, false, 1, 10).subscribe({
      next: p => {
        if (alTerminar?.(p.items)) return;
        this.clientes.set(p.items);
        if (p.items.length === 0) this.errorCliente.set(`No hay clientes activos para «${texto}».`);
      },
      error: e => {
        this.clientes.set([]);
        this.errorCliente.set(mensajeDeError(e));
      },
    });
  }

  /** Enter sobre el código exacto (sin ceros a la izquierda) elige sin listar, como en la compra. */
  enterCliente() {
    const texto = this.textoCliente;
    this.buscarCliente(c => {
      const exacto = exactoProveedor(c, texto);
      if (exacto) this.elegirCliente(exacto);
      return !!exacto;
    });
  }

  elegirCliente(c: TerceroResumen) {
    this.cliente.set(c);
    this.clientes.set([]);
  }

  fijarFecha() {
    const r = interpretarFecha(this.textoFecha, this.reloj());
    this.errorFecha.set('error' in r ? r.error : null);
    this.fecha = 'iso' in r ? r.iso : '';
    if ('iso' in r) this.textoFecha = aTextoFecha(r.iso);
  }

  escribirArticulo(texto: string) {
    this.textoArticulo = texto;
    // Con menos de tres letras no se sugiere: las sugerencias de un texto más largo ya no corresponden.
    if (texto.trim().length < 3) this.articulos.set([]);
    this.escrito.next(texto.trim());
  }

  buscarArticulo(alTerminar?: (a: ArticuloResultado[]) => boolean) {
    this.errorArticulo.set(null);
    const texto = this.textoArticulo;
    this.api.buscar(texto, false, 1, 10, !!alTerminar).subscribe({
      next: p => {
        if (alTerminar?.(p.articulos)) return;
        this.articulos.set(p.articulos);
        if (p.articulos.length === 0) this.errorArticulo.set(`No hay artículos activos para «${texto}».`);
      },
      error: e => {
        this.articulos.set([]);
        this.errorArticulo.set(mensajeDeError(e));
      },
    });
  }

  /** CA-002: Enter sobre el código interno exacto lo elige sin listar. */
  enterArticulo() {
    const texto = this.textoArticulo;
    this.buscarArticulo(a => {
      const exacto = exactoArticulo(a, texto);
      if (exacto) this.elegirArticulo(exacto);
      return !!exacto;
    });
  }

  elegirArticulo(articulo: ArticuloResultado) {
    this.articulos.set([]);
    // La API no acepta el mismo artículo dos veces en una venta: se corrige su línea.
    if (this.lineas.some(l => l.articulo.id === articulo.id)) {
      this.errorArticulo.set(`${articulo.codigoInterno} ya está en la factura: corregí su línea.`);
      return;
    }
    this.errorArticulo.set(null);
    this.textoArticulo = '';
    const linea: LineaVentaEnCarga = { articulo, cantidad: 1, precioUnitario: null };
    this.lineas.push(linea);
    this.api.ficha(articulo.id).subscribe({
      next: f => {
        if (this.sucursales().length === 0) this.fijarSucursales(salidas(f));
        const precio = (modalidad: string) => f.precios.find(p => p.modalidad === modalidad)?.precio ?? null;
        linea.precioLista = precio('Lista');
        linea.precioEfectivo = precio('EfectivoTransferencia');
        this.proponerPrecio(linea);
        this.consultarDisponibilidad(linea);
      },
      // Sin la ficha no se propone precio (la línea queda para cargarlo a mano), pero la existencia se consulta igual.
      error: e => {
        this.errorArticulo.set(mensajeDeError(e));
        this.consultarDisponibilidad(linea);
      },
    });
  }

  /** Si la salida de la sesión no está entre las posibles (Reclamos, o sin fila), arranca en la primera. */
  private fijarSucursales(sucursales: Sucursal[]) {
    this.sucursales.set(sucursales);
    if (!sucursales.some(s => s.id === this.salida)) this.salida = sucursales[0]?.id ?? null;
  }

  /** Enter en un campo de texto no envía el formulario: solo «Registrar la venta» registra. */
  sinEnvioConEnter(evento: Event) {
    if (evento.target instanceof HTMLInputElement) evento.preventDefault();
  }

  /** P8-01: el precio de la modalidad del medio de cobro; sin precio, nada (nunca cero, D1). */
  private proponerPrecio(l: LineaVentaEnCarga) {
    if (l.precioTocado) return;
    l.precioUnitario = (conPrecioEfectivo(this.medioCobro) ? l.precioEfectivo : l.precioLista) ?? null;
  }

  cambiarMedioCobro(medio: string) {
    this.medioCobro = medio;
    this.lineas.forEach(l => this.proponerPrecio(l));
  }

  cambioPrecio(i: number) {
    this.lineas[i].precioTocado = true;
  }

  cambioCantidad(i: number) {
    this.consultarDisponibilidad(this.lineas[i]);
  }

  cambiarSalida(salida: number) {
    this.salida = salida;
    this.lineas.forEach(l => this.consultarDisponibilidad(l));
  }

  /** CA-003: la API dice si la salida alcanza y, si no, quién tiene el faltante. Nunca bloquea. */
  private consultarDisponibilidad(l: LineaVentaEnCarga) {
    const consulta = (l.consulta ?? 0) + 1;
    l.consulta = consulta;
    const cantidad = Number(l.cantidad);
    if (this.salida === null || !(cantidad > 0)) {
      l.aviso = null;
      return;
    }
    this.api.disponibilidad(l.articulo.id, this.salida, cantidad).subscribe({
      next: d => { if (l.consulta === consulta) l.aviso = d.aviso; },
      // Sin respuesta no hay aviso: la API valida igual al registrar.
      error: () => { if (l.consulta === consulta) l.aviso = null; },
    });
  }

  quitarLinea(i: number) {
    this.lineas.splice(i, 1);
  }

  /** CA-001: con la regla de la API. Una línea sin precio o sin cantidad no suma. */
  subtotal(l: LineaVentaEnCarga): number {
    if (l.precioUnitario === null || l.cantidad === null) return 0;
    return Number(subtotalEnCentavos(Number(l.cantidad), Number(l.precioUnitario))) / 100;
  }

  total(): number {
    return Number(this.lineas.reduce((suma, l) => l.precioUnitario === null || l.cantidad === null
      ? suma : suma + subtotalEnCentavos(Number(l.cantidad), Number(l.precioUnitario)), 0n)) / 100;
  }

  haySinPrecio(): boolean {
    return this.lineas.some(l => l.precioUnitario === null);
  }

  private factura(): FacturaVentaNueva | null {
    const cliente = this.cliente();
    if (!cliente) {
      this.errorRegistro.set('Elegí el cliente de la factura.');
      return null;
    }
    // CA-004.
    if (this.lineas.length === 0) {
      this.errorRegistro.set('Agregá al menos un artículo a la factura.');
      return null;
    }
    // Un campo vacío no viaja como cero: una línea sin precio sería una venta gratis.
    const sinPrecio = this.lineas.find(l => l.precioUnitario === null || String(l.precioUnitario).trim() === '');
    if (sinPrecio) {
      this.errorRegistro.set(`Falta el precio de ${sinPrecio.articulo.codigoInterno}.`);
      return null;
    }
    const sinCantidad = this.lineas.find(l => l.cantidad === null || String(l.cantidad).trim() === '');
    if (sinCantidad) {
      this.errorRegistro.set(`Falta la cantidad de ${sinCantidad.articulo.codigoInterno}.`);
      return null;
    }
    if (!this.medioCobro) {
      this.errorRegistro.set('Elegí el medio de cobro.');
      return null;
    }
    if (this.salida === null) {
      this.errorRegistro.set('Elegí la sucursal de salida.');
      return null;
    }
    if (this.errorFecha()) {
      this.errorRegistro.set('Corregí la fecha.');
      return null;
    }
    const opcional = (texto: string) => texto.trim() === '' ? null : texto.trim();
    return {
      clienteId: cliente.id,
      numero: this.numero.trim(),
      fecha: this.fecha,
      sucursalId: this.salida,
      medioCobro: this.medioCobro,
      lineas: this.lineas.map(l => ({ articuloId: l.articulo.id, cantidad: Number(l.cantidad), precioUnitario: Number(l.precioUnitario) })),
      ordenCompra: opcional(this.ordenCompra),
      movil: opcional(this.movil),
      conComprobanteFiscal: this.conComprobanteFiscal,
    };
  }

  registrar() {
    const factura = this.factura();
    if (!factura) return;
    this.errorRegistro.set(null);
    this.registrando.set(true);
    this.api.registrarFacturaVenta(factura).subscribe({
      next: r => {
        this.registrando.set(false);
        this.registrada.set({ numero: factura.numero, total: r.total });
      },
      error: e => {
        this.registrando.set(false);
        this.errorRegistro.set(mensajeDeError(e));
      },
    });
  }

  nueva() {
    this.registrada.set(null);
    this.cliente.set(null);
    this.textoCliente = '';
    this.numero = '';
    this.fecha = hoyIso(this.reloj());
    this.textoFecha = aTextoFecha(this.fecha);
    this.errorFecha.set(null);
    this.ordenCompra = '';
    this.movil = '';
    this.conComprobanteFiscal = true;
    this.medioCobro = '';
    this.salida = this.sesion.sesion()?.sucursalId ?? null;
    this.sucursales.set([]);
    this.clientes.set([]);
    this.errorCliente.set(null);
    this.textoArticulo = '';
    this.articulos.set([]);
    this.errorArticulo.set(null);
    this.lineas = [];
    this.errorRegistro.set(null);
  }
}
