import { DecimalPipe } from '@angular/common';
import { Component, inject, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { forkJoin, of, switchMap } from 'rxjs';
import {
  ApiLaCentral, ArticuloResultado, FacturaCompraResumen, NotaCreditoCompraNueva, ProveedorResumen, TotalesNotaCreditoCompra,
  mensajeDeError,
  textoAlicuota,
} from '../../nucleo/api';
import { exactoArticulo, exactoProveedor } from '../../compartido/codigo-exacto';
import { lineaRepetida } from '../../compartido/linea-repetida';

/** 057 CA-005: un artículo devuelto y su origen, elegido por línea (D9). */
interface LineaDevuelta { articulo: ArticuloResultado; sucursalId: number | null; cantidad: number | null; }
/** CA-013: un artículo que, con esta devolución, queda en negativo en un origen. */
interface StockNegativo { articulo: string; origen: string; queda: number; }
interface Origen { id: number; nombre: string; }

/**
 * HU-FCO-07 (057) · carga manual de la nota de crédito de proveedor. Es siempre A: no se elige el
 * tipo, el número se copia y el IVA (21 %) lo calcula la API. No cambia el costo de ningún artículo.
 * Referencia al menos una factura activa del proveedor; la devolución baja el stock del origen de
 * cada línea (una sucursal o Reclamos).
 */
@Component({
  selector: 'app-nota-credito-compra',
  imports: [FormsModule, DecimalPipe],
  template: `
    @if (registrada(); as numeroRegistrado) {
      <section class="tarjeta ancho-form">
        <h2>Nota de crédito {{ numeroRegistrado }} registrada</h2>
        <p class="tenue">No cambió el costo de ningún artículo.</p>
        <button type="button" class="primario" (click)="nueva()">Cargar otra nota de crédito</button>
      </section>
    } @else {
      <form (ngSubmit)="registrar()" (input)="invalidarTotales()" (change)="invalidarTotales()" (keydown.enter)="noEnviarConEnter($event)">
        <section class="tarjeta">
          <h2>Carga desde PDF</h2>
          <label>Cargar desde el PDF del proveedor
            <input type="file" accept="application/pdf" (change)="elegirPdf($event)" [disabled]="leyendoPdf()" />
          </label>
          @if (leyendoPdf()) { <p class="aviso info" role="status">Leyendo el PDF…</p> }
          @if (errorPdf()) { <p class="error" role="alert">{{ errorPdf() }}</p> }
        </section>

        <section class="tarjeta">
          <h2>Proveedor</h2>
          @if (proveedor(); as p) {
            <p>Proveedor: <strong>{{ p.razonSocial }}</strong> <span class="tenue mono">({{ p.codigo }})</span>
              <button type="button" class="secundario" (click)="cambiarProveedor()">Cambiar</button></p>
          } @else {
            @if (revisar('proveedorId')) {
              <p><span class="etiqueta revisar">Revisar</span> El PDF no trae un proveedor activo que el sistema reconozca: buscalo.</p>
            }
            <div class="fila">
              <input name="textoProveedor" [(ngModel)]="textoProveedor" placeholder="Código o nombre del proveedor"
                aria-label="Código o nombre del proveedor" (keydown.enter)="$event.preventDefault(); enterProveedor()" />
              <button type="button" class="secundario" (click)="buscarProveedor()">Buscar proveedor</button>
            </div>
            @if (errorProveedor()) { <p class="error">{{ errorProveedor() }}</p> }
            @for (p of proveedores(); track p.id) {
              <button type="button" class="opcion" (click)="elegirProveedor(p)"><span class="mono">{{ p.codigo }}</span> {{ p.razonSocial }}</button>
            }
          }
        </section>

        <section class="tarjeta">
          <h2>Datos del comprobante</h2>
          <p class="ayuda">Es siempre tipo A: el número se copia tal cual, sin 99, y lleva IVA: en una devolución, con la alícuota de la factura; en una bonificación, 21 %. No cambia el costo de los artículos.</p>
          <div class="campos">
            <label>Número @if (revisar('numero')) { <span class="etiqueta revisar">Revisar</span> } <input name="numero" [(ngModel)]="numero" maxlength="30" required class="mono" /></label>
            <label>Emisión @if (revisar('fechaEmision')) { <span class="etiqueta revisar">Revisar</span> } <input type="date" name="emision" [(ngModel)]="fechaEmision" required /></label>
            <label>Clase @if (revisar('clase')) { <span class="etiqueta revisar">Revisar</span> }
              <select name="clase" [(ngModel)]="clase">
                <option value="BONIFICACION">Bonificación o diferencia de precio · no mueve stock</option>
                <option value="DEVOLUCION">Devolución de mercadería · baja el stock del origen</option>
              </select>
            </label>
            <label>Importe neto @if (revisar('importeNeto')) { <span class="etiqueta revisar">Revisar</span> } <input type="number" min="0.01" step="0.01" name="importeNeto" [(ngModel)]="importeNeto" required /></label>
          </div>
          <fieldset>
            <legend>Percepciones del comprobante @if (revisar('percepciones')) { <span class="etiqueta revisar">Revisar</span> }</legend>
            <div class="campos">
              <label>IVA <input type="number" min="0" step="0.01" name="pIva" [(ngModel)]="percepciones.iva" /></label>
              <label>Ingresos Brutos <input type="number" min="0" step="0.01" name="pIibb" [(ngModel)]="percepciones.iibb" /></label>
              <label>Municipal <input type="number" min="0" step="0.01" name="pMunicipal" [(ngModel)]="percepciones.municipal" /></label>
              <label>Ganancias <input type="number" min="0" step="0.01" name="pGanancias" [(ngModel)]="percepciones.ganancias" /></label>
            </div>
          </fieldset>
        </section>

        @if (proveedor()) {
          <section class="tarjeta">
            <h2>Facturas a las que corresponde</h2>
            @if (facturasSinEncontrar().length > 0) {
              <p data-sin-encontrar><span class="etiqueta revisar">Revisar</span> El PDF nombra facturas que no son facturas activas de este proveedor:
                <span class="mono">{{ facturasSinEncontrar().join(', ') }}</span>.</p>
            }
            @if (errorFacturas()) {
              <p class="error">{{ errorFacturas() }}</p>
            } @else if (facturas().length === 0) {
              <p class="vacio">El proveedor no tiene facturas de compra activas: sin al menos una, la nota de crédito no se registra.</p>
            }
            @for (f of facturas(); track f.id) {
              <label class="factura"><input type="checkbox" [checked]="marcadas().has(f.id)" (change)="alternarFactura(f.id)" />
                <span class="mono">{{ f.numero }}</span> <span class="tenue">· {{ f.fechaEmision }}</span></label>
            }
          </section>
        }

        @if (clase === 'DEVOLUCION') {
          <section class="tarjeta">
            <h2>Mercadería devuelta</h2>
            @if (lineas.length === 0) {
              <p class="vacio">Todavía no hay artículos. Buscalos por código o nombre.</p>
            } @else {
              <div class="tabla-caja">
                <table class="sin-seleccion lineas">
                  <thead><tr><th>Artículo</th><th>Cantidad</th><th>Sale de</th><th></th></tr></thead>
                  <tbody>
                    @for (l of lineas; track $index; let i = $index) {
                      <tr>
                        <td><span class="mono">{{ l.articulo.codigoInterno }}</span> {{ l.articulo.nombre }}</td>
                        <td><input class="corto" type="number" min="0.001" step="0.001" [name]="'cantidad' + i" [(ngModel)]="l.cantidad" aria-label="Cantidad" /></td>
                        <td>
                          <select [name]="'origen' + i" [(ngModel)]="l.sucursalId" aria-label="Sale de">
                            <option [ngValue]="null" disabled>Elegí</option>
                            @for (o of origenes(); track o.id) { <option [ngValue]="o.id">{{ o.nombre }}</option> }
                          </select>
                        </td>
                        <td><button type="button" class="secundario" (click)="quitarLinea(i)">Quitar</button></td>
                      </tr>
                    }
                  </tbody>
                </table>
              </div>
            }
            <div class="fila">
              <input name="textoArticulo" [(ngModel)]="textoArticulo" placeholder="Código o nombre del artículo"
                aria-label="Código o nombre del artículo" (keydown.enter)="$event.preventDefault(); enterArticulo()" />
              <button type="button" class="secundario" (click)="buscarArticulo()">Buscar artículo</button>
            </div>
            @if (errorArticulo()) { <p class="error" role="alert">{{ errorArticulo() }}</p> }
            @for (a of articulos(); track a.id) {
              <button type="button" class="opcion" (click)="agregarArticulo(a)"><span class="mono">{{ a.codigoInterno }}</span> {{ a.nombre }}</button>
            }
          </section>
        }

        <section class="tarjeta">
          @if (error()) { <p class="error" role="alert">{{ error() }}</p> }
          @if (stockNegativo().length > 0) {
            <div class="aviso alerta" role="status" data-aviso-stock>
              <p>La devolución deja stock en negativo. Se registra igual:</p>
              <ul>
                @for (n of stockNegativo(); track $index) {
                  <li>{{ n.articulo }} queda en {{ n.queda | number: '1.0-3' }} en {{ n.origen }}</li>
                }
              </ul>
            </div>
          }
          @if (totales(); as t) {
            <table class="sin-seleccion totales" data-totales>
              <tbody>
                <tr><td>Neto</td><td>$ {{ t.neto | number: '1.2-2' }}</td></tr>
                @for (a of t.alicuotas ?? []; track a.alicuota) {
                  <tr><td>IVA {{ textoAlicuota(a.alicuota) }} sobre $ {{ a.neto | number: '1.2-2' }}</td><td>$ {{ a.iva | number: '1.2-2' }}</td></tr>
                } @empty {
                  <tr><td>IVA</td><td>$ {{ t.iva | number: '1.2-2' }}</td></tr>
                }
                <tr><td>Percepciones</td><td>$ {{ t.percepciones | number: '1.2-2' }}</td></tr>
                <tr><th>Total</th><th>$ {{ t.total | number: '1.2-2' }}</th></tr>
              </tbody>
            </table>
          }
          <div class="fila">
            <button type="button" class="secundario" name="calcular" (click)="calcular()" [disabled]="!nota()">Calcular el total</button>
            <button type="submit" name="registrar" class="primario" [disabled]="!totales() || enviando()">Registrar nota de crédito</button>
          </div>
        </section>
      </form>
    }
  `,
})
export class NotaCreditoCompra {
  /** 058 (D-S7-27): devolución con las alícuotas de la factura; bonificación al 21 %. */
  readonly textoAlicuota = textoAlicuota;

  private readonly api = inject(ApiLaCentral);

  textoProveedor = '';
  readonly proveedores = signal<ProveedorResumen[]>([]);
  readonly errorProveedor = signal<string | null>(null);
  readonly errorArticulo = signal<string | null>(null);
  readonly proveedor = signal<ProveedorResumen | null>(null);
  readonly facturas = signal<FacturaCompraResumen[]>([]);
  readonly errorFacturas = signal<string | null>(null);
  readonly marcadas = signal<ReadonlySet<number>>(new Set());

  numero = '';
  fechaEmision = '';
  clase: 'BONIFICACION' | 'DEVOLUCION' = 'BONIFICACION';
  importeNeto: number | null = null;
  percepciones: { iva: number | null; iibb: number | null; municipal: number | null; ganancias: number | null } =
    { iva: null, iibb: null, municipal: null, ganancias: null };

  textoArticulo = '';
  readonly articulos = signal<ArticuloResultado[]>([]);
  lineas: LineaDevuelta[] = [];
  /** Los orígenes salen de las existencias de la ficha: las sucursales y Reclamos. */
  readonly origenes = signal<Origen[]>([]);
  /** CA-013: las existencias de cada artículo devuelto, por origen, de su ficha. */
  private readonly existencias = new Map<number, Map<number, number>>();

  readonly totales = signal<TotalesNotaCreditoCompra | null>(null);
  readonly error = signal<string | null>(null);
  readonly enviando = signal(false);
  readonly registrada = signal<string | null>(null);

  /** CA-010: la carga desde el PDF precarga este mismo formulario. */
  readonly leyendoPdf = signal(false);
  readonly errorPdf = signal<string | null>(null);
  readonly paraRevisar = signal<string[]>([]);
  readonly facturasSinEncontrar = signal<string[]>([]);

  private desdePdf = false;

  elegirPdf(evento: Event) {
    const entrada = evento.target as HTMLInputElement;
    const archivo = entrada.files?.[0];
    // Vaciarlo permite volver a elegir el mismo archivo.
    entrada.value = '';
    if (archivo) this.cargarPdf(archivo);
  }

  /** CA-010: interpreta el PDF y precarga el formulario; nada se guarda hasta registrar. */
  cargarPdf(archivo: File) {
    this.errorPdf.set(null);
    this.leyendoPdf.set(true);
    this.api.interpretarNotaCreditoPdf(archivo).pipe(
      switchMap(n => forkJoin({ n: of(n), proveedor: n.proveedorId === null ? of(null) : this.api.fichaTercero('proveedores', n.proveedorId) })),
    ).subscribe({
      next: ({ n, proveedor }) => {
        this.nueva();
        if (proveedor) {
          this.elegirProveedor({ id: n.proveedorId!, codigo: proveedor.codigo, razonSocial: proveedor.razonSocial, cuit: proveedor.cuit, activo: proveedor.activo });
          this.marcadas.set(new Set(n.facturaIds));
        }
        this.numero = n.numero ?? '';
        this.fechaEmision = n.fechaEmision ?? '';
        if (n.clase) this.clase = n.clase;
        this.importeNeto = n.importeNeto;
        this.paraRevisar.set(n.paraRevisar);
        this.facturasSinEncontrar.set(n.facturasSinEncontrar);
        this.desdePdf = true;
        this.leyendoPdf.set(false);
      },
      error: e => {
        this.leyendoPdf.set(false);
        this.errorPdf.set(mensajeDeError(e));
      },
    });
  }

  /** CA-010: el campo que el PDF no pudo afirmar. */
  revisar(campo: string) {
    return this.paraRevisar().includes(campo);
  }

  buscarProveedor(alTerminar?: (p: ProveedorResumen[]) => boolean) {
    this.errorProveedor.set(null);
    const texto = this.textoProveedor;
    this.api.proveedores(texto).subscribe({
      next: p => {
        if (alTerminar?.(p)) return;
        this.proveedores.set(p);
        if (p.length === 0) this.errorProveedor.set(`No hay proveedores activos para «${texto}».`);
      },
      error: e => {
        this.proveedores.set([]);
        this.errorProveedor.set(mensajeDeError(e));
      },
    });
  }

  /** HU-FCO-06 CA-002 y CA-003, como en la factura: Enter sobre un código exacto lo elige sin listar. */
  enterProveedor() {
    const texto = this.textoProveedor;
    this.buscarProveedor(p => {
      const exacto = exactoProveedor(p, texto);
      if (exacto) this.elegirProveedor(exacto);
      return !!exacto;
    });
  }

  /** CA-001: solo las facturas activas de ESTE proveedor. */
  elegirProveedor(p: ProveedorResumen) {
    // Un segundo Enter no lo vuelve a elegir: pediría otra vez las facturas y vaciaría las marcadas.
    if (this.proveedor()?.id === p.id) return;
    this.proveedor.set(p);
    this.proveedores.set([]);
    this.marcadas.set(new Set());
    this.facturas.set([]);
    this.errorFacturas.set(null);
    this.invalidarTotales();
    // shortcut: las 100 facturas más recientes del proveedor; con más, hace falta filtrar por número o fecha.
    this.api.facturasCompra({ proveedorId: p.id }, 1, 100).subscribe({
      next: pagina => this.facturas.set(pagina.items.filter(f => !f.anulada)),
      error: e => this.errorFacturas.set(mensajeDeError(e)),
    });
  }

  cambiarProveedor() {
    this.proveedor.set(null);
    this.facturas.set([]);
    this.marcadas.set(new Set());
    this.invalidarTotales();
  }

  /** CA-002: una o varias facturas. */
  alternarFactura(id: number) {
    const marcadas = new Set(this.marcadas());
    if (!marcadas.delete(id)) marcadas.add(id);
    this.marcadas.set(marcadas);
  }

  buscarArticulo(alTerminar?: (a: ArticuloResultado[]) => boolean) {
    this.errorArticulo.set(null);
    this.api.buscar(this.textoArticulo, false, 1, 20).subscribe({
      next: r => { if (!alTerminar?.(r.articulos)) this.articulos.set(r.articulos); },
      error: e => this.error.set(mensajeDeError(e)),
    });
  }

  /** HU-FCO-06 CA-009, como en la factura: Enter sobre el código exacto de un artículo lo elige sin listar. */
  enterArticulo() {
    const texto = this.textoArticulo;
    this.buscarArticulo(a => {
      const exacto = exactoArticulo(a, texto);
      if (exacto) this.agregarArticulo(exacto);
      return !!exacto;
    });
  }

  agregarArticulo(a: ArticuloResultado) {
    this.articulos.set([]);
    // La línea nueva entra sin origen: choca con otra del mismo artículo que todavía no lo tenga.
    if (lineaRepetida(this.lineas, a.id, null)) {
      this.errorArticulo.set(`${a.codigoInterno} ya está en la devolución: corregí su línea.`);
      return;
    }
    this.lineas = [...this.lineas, { articulo: a, sucursalId: null, cantidad: 1 }];
    this.textoArticulo = '';
    this.invalidarTotales();
    this.api.ficha(a.id).subscribe(f => {
      this.existencias.set(a.id, new Map(f.existencias.map(e => [e.sucursalId, e.cantidad])));
      if (this.origenes().length === 0)
        this.origenes.set(f.existencias.map(e => ({ id: e.sucursalId, nombre: e.sucursal })));
    });
  }

  /** CA-013 (D-S6-24): lo que queda en negativo en cada origen. La API no acepta dos líneas del mismo artículo y origen. */
  stockNegativo(): StockNegativo[] {
    if (this.clase !== 'DEVOLUCION') return [];
    return this.lineas.flatMap(l => {
      const hay = l.sucursalId === null ? undefined : this.existencias.get(l.articulo.id)?.get(l.sucursalId);
      if (hay === undefined || !l.cantidad || hay - l.cantidad >= 0) return [];
      const origen = this.origenes().find(o => o.id === l.sucursalId)?.nombre ?? `${l.sucursalId}`;
      return [{ articulo: l.articulo.nombre, origen, queda: hay - l.cantidad }];
    });
  }

  quitarLinea(i: number) {
    this.lineas = this.lineas.filter((_, j) => j !== i);
    this.invalidarTotales();
  }

  /** Lo que viaja a la API, o null si falta algo para calcular. La bonificación va sin líneas. */
  nota(): NotaCreditoCompraNueva | null {
    const p = this.proveedor();
    const devolucion = this.clase === 'DEVOLUCION';
    if (!p || !this.numero.trim() || !this.fechaEmision || !this.importeNeto || this.importeNeto <= 0 || this.marcadas().size === 0)
      return null;
    if (devolucion && (this.lineas.length === 0 || this.lineas.some(l => l.sucursalId === null || !l.cantidad || l.cantidad <= 0)))
      return null;
    return {
      proveedorId: p.id,
      numero: this.numero.trim(),
      fechaEmision: this.fechaEmision,
      clase: this.clase,
      importeNeto: this.importeNeto,
      percepcionIva: this.percepciones.iva,
      percepcionIibb: this.percepciones.iibb,
      percepcionMunicipal: this.percepciones.municipal,
      percepcionGanancias: this.percepciones.ganancias,
      facturaIds: [...this.marcadas()],
      lineas: devolucion ? this.lineas.map(l => ({ articuloId: l.articulo.id, sucursalId: l.sucursalId!, cantidad: l.cantidad! })) : [],
      ...(this.desdePdf ? { desdePdf: true } : {}),
    };
  }

  /** CA-007: el total lo calcula la API, antes de guardar nada. */
  calcular() {
    const nota = this.nota();
    if (!nota) return;
    this.error.set(null);
    this.api.calcularNotaCreditoCompra(nota).subscribe({
      next: t => this.totales.set(t),
      error: e => this.error.set(mensajeDeError(e)),
    });
  }

  /** CA-007: cambiar algo después de ver el total obliga a recalcularlo. */
  invalidarTotales() {
    this.totales.set(null);
  }

  /** Enter en un campo deja el valor tipeado (el modelo ya lo tiene) y no envía el form: registra solo el botón. */
  noEnviarConEnter(evento: Event) {
    if (evento.target instanceof HTMLInputElement) evento.preventDefault();
  }

  registrar() {
    const nota = this.nota();
    if (!this.totales() || !nota) return;
    this.enviando.set(true);
    this.error.set(null);
    this.api.registrarNotaCreditoCompra(nota).subscribe({
      next: () => {
        this.enviando.set(false);
        this.registrada.set(nota.numero);
      },
      error: e => {
        this.enviando.set(false);
        this.error.set(mensajeDeError(e));
      },
    });
  }

  nueva() {
    this.registrada.set(null);
    this.cambiarProveedor();
    this.numero = '';
    this.fechaEmision = '';
    this.clase = 'BONIFICACION';
    this.importeNeto = null;
    this.percepciones = { iva: null, iibb: null, municipal: null, ganancias: null };
    this.lineas = [];
    this.errorArticulo.set(null);
    this.paraRevisar.set([]);
    this.facturasSinEncontrar.set([]);
    this.desdePdf = false;
    this.errorPdf.set(null);
  }
}
