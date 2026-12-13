import { DecimalPipe } from '@angular/common';
import { Component, ElementRef, computed, effect, inject, signal, viewChild } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { Subscription } from 'rxjs';
import {
  ApiLaCentral, DestinoFacturaCompra, FacturaCompraResumen, FiltroFacturasCompra, ProveedorResumen, TotalesFacturaCompra, mensajeDeError,
  textoAlicuota,
} from '../../nucleo/api';
import { SesionActual } from '../../nucleo/sesion';
import type { Pagina } from '../../compartido/listado';
import { exactoProveedor } from '../../compartido/codigo-exacto';
import { Modal } from '../../compartido/modal';
import { CampoFormulario, Formulario, ValoresFormulario } from '../../compartido/formulario/formulario';

const TAMANO_PAGINA = 20;

interface PrecioRevertido {
  articuloId: number; codigoInterno: string; nombre: string;
  cargando: boolean; costo: number | null; lista: number | null; error: string | null;
}

/** HU-UI-10 (048) CA-005: el resultado de la reversión de existencias y precios al anular. */
interface ReversionCompra {
  facturaId: number;
  numero: string;
  lineas: { articuloId: number; codigoInterno: string; nombre: string; cantidad: number; sucursal: string }[];
  precios: PrecioRevertido[];
}

/**
 * HU-FCO-02 (026) · Consulta de facturas de compra registradas: por proveedor, número y
 * rangos de emisión y de vencimiento. Las anuladas se muestran marcadas (CA-005).
 * HU-FCO-04 (028) · Desde cada fila activa se anula con un motivo. Anula un ADMINISTRADOR solo
 * (CA-006 y CA-007 v1.2, D-S7-04); a un OPERADOR la API le responde 403 y se muestra su mensaje.
 * HU-FCO-03 (027) · Un ADMINISTRADOR corrige la sucursal de destino de una factura activa,
 * de toda la factura o línea por línea (D-S7-26). Solo el destino: nada más es editable (CA-002).
 * HU-UI-10 (048) CA-005 · Al anular, el ADMINISTRADOR ve qué salió del stock y el costo y la Lista que quedaron.
 */
const CAMPOS_ANULACION: CampoFormulario[] = [
  { nombre: 'motivo', etiqueta: 'Motivo', obligatorio: true },
];

@Component({
  selector: 'app-compras-registradas',
  imports: [FormsModule, Modal, Formulario, DecimalPipe],
  template: `
    <section class="tarjeta">
      <h2>Buscar facturas</h2>
      <form class="filtros" (ngSubmit)="buscar()">
        @if (proveedor(); as p) {
          <p>Proveedor: <strong>{{ p.razonSocial }}</strong> <span class="tenue mono">({{ p.codigo }})</span>
            <button type="button" class="secundario" (click)="proveedor.set(null)">Quitar</button></p>
        } @else {
          <div class="fila de-campos">
            <label class="ancho">Proveedor (código o nombre)
              <input name="textoProveedor" [(ngModel)]="textoProveedor" (keydown.enter)="$event.preventDefault(); enterProveedor()" autocomplete="off" />
            </label>
            <button type="button" class="secundario" (click)="buscarProveedor()">Buscar proveedor</button>
          </div>
          @for (p of proveedores(); track p.id) {
            <button type="button" class="opcion" (click)="elegirProveedor(p)"><span class="mono">{{ p.codigo }}</span> {{ p.razonSocial }}</button>
          }
        }
        <div class="campos">
          <label>Número <input name="numero" [(ngModel)]="numero" maxlength="30" class="mono" [class.con-valor]="numero" /></label>
          <label>Emisión desde <input type="date" name="emisionDesde" [(ngModel)]="emisionDesde" [class.con-valor]="emisionDesde" /></label>
          <label>Emisión hasta <input type="date" name="emisionHasta" [(ngModel)]="emisionHasta" [class.con-valor]="emisionHasta" /></label>
          <label>Vencimiento desde <input type="date" name="vencimientoDesde" [(ngModel)]="vencimientoDesde" [class.con-valor]="vencimientoDesde" /></label>
          <label>Vencimiento hasta <input type="date" name="vencimientoHasta" [(ngModel)]="vencimientoHasta" [class.con-valor]="vencimientoHasta" /></label>
        </div>
        <button type="submit" class="primario">Buscar</button>
      </form>
    </section>

    @if (aviso()) { <p class="aviso ok" role="status">{{ aviso() }}</p> }
    @if (reversion(); as rv) {
      <section class="tarjeta" data-reversion>
        <h2>Stock y precios después de anular la factura {{ rv.numero }}</h2>
        <ul>
          @for (l of rv.lineas; track l.articuloId + '-' + l.sucursal) {
            <li><span class="mono">{{ l.codigoInterno }}</span> {{ l.nombre }}: −{{ l.cantidad | number: '1.0-3' }} en {{ l.sucursal }}</li>
          }
        </ul>
        <table class="sin-seleccion" data-precios>
          <thead><tr><th>Artículo</th><th>Costo vigente</th><th>Lista</th></tr></thead>
          <tbody>
            @for (pr of rv.precios; track pr.articuloId) {
              <tr><td><span class="mono">{{ pr.codigoInterno }}</span> {{ pr.nombre }}</td>
                @if (pr.error) { <td colspan="2" class="error">{{ pr.error }}</td> }
                @else if (pr.cargando) { <td colspan="2" class="tenue">Consultando…</td> }
                @else {
                  <td>{{ pr.costo === null ? 'sin costo' : '$ ' + (pr.costo | number: '1.2-2') }}</td>
                  <td>{{ pr.lista === null ? 'sin precio' : '$ ' + (pr.lista | number: '1.2-2') }}</td>
                }
              </tr>
            }
          </tbody>
        </table>
        <p class="tenue">Los precios se recalcularon con el costo que quedó vigente.</p>
      </section>
    }
    @if (error()) {
      <p class="error" role="alert">{{ error() }}</p>
    } @else if (resultado(); as r) {
      @if (r.items.length === 0) {
        <div class="tarjeta estado-vacio vacio" role="status"><h2>Sin resultados</h2><p>Probá con otro proveedor, número o rango de fechas.</p></div>
      } @else {
        <section class="tarjeta">
          <div class="tabla-caja">
            <table class="sin-seleccion registros">
              <thead><tr><th>Emisión</th><th>Proveedor</th><th>Número</th><th>Tipo</th><th>Vencimiento</th><th>Estado</th><th>Acción</th></tr></thead>
              <tbody>
                @for (f of r.items; track f.id) {
                  <tr [class.anulada]="f.anulada" [class.inactivo]="f.anulada">
                    <td>{{ f.fechaEmision }}</td>
                    <td>{{ f.proveedor }}</td>
                    <td class="mono">{{ f.numero }}</td>
                    <td>{{ f.tipoComprobante }}</td>
                    <td>{{ f.fechaVencimiento ?? '—' }}</td>
                    <td><span class="etiqueta" [class.activa]="!f.anulada">{{ f.anulada ? 'Anulada' : 'Activa' }}</span></td>
                    <td class="acciones">
                      <button type="button" class="secundario chico" (click)="verTotales(f)">Totales</button>
                      @if (!f.anulada) {
                        @if (esAdministrador()) { <button type="button" class="secundario chico" (click)="abrirDestino(f)">Corregir destino</button> }
                        <button type="button" class="peligro-borde chico" (click)="abrirAnulacion(f)">Anular</button>
                      }
                    </td>
                  </tr>
                }
              </tbody>
            </table>
          </div>
          @if (errorTotales()) { <p class="error" role="alert" #panelTotales>{{ errorTotales() }}</p> }
          @if (totales(); as t) {
            <div #panelTotales>
            <h2>Total de la factura {{ t.numero }}</h2>
            <table class="sin-seleccion" data-totales>
              <tbody>
                <tr><td>Neto (con descuentos)</td><td>$ {{ t.neto | number: '1.2-2' }}</td></tr>
                @for (a of t.alicuotas ?? []; track a.alicuota) {
                  <tr><td>IVA {{ textoAlicuota(a.alicuota) }} sobre $ {{ a.neto | number: '1.2-2' }}</td><td>$ {{ a.iva | number: '1.2-2' }}</td></tr>
                } @empty {
                  <tr><td>IVA</td><td>$ {{ t.iva | number: '1.2-2' }}</td></tr>
                }
                <tr><td>Percepciones</td><td>$ {{ t.percepciones | number: '1.2-2' }}</td></tr>
                <tr><th>Total</th><th>$ {{ t.total | number: '1.2-2' }}</th></tr>
              </tbody>
            </table>
            </div>
          }
          <div class="listado-pie">
            <p class="tenue">Mostrando {{ (r.pagina - 1) * r.tamanoPagina + 1 }}–{{ (r.pagina - 1) * r.tamanoPagina + r.items.length }} de {{ r.total }}</p>
            <div class="listado-paginas">
              <button type="button" class="secundario" [disabled]="r.pagina <= 1" (click)="irA(r.pagina - 1)">Anterior</button>
              <button type="button" class="secundario" [disabled]="r.pagina * r.tamanoPagina >= r.total" (click)="irA(r.pagina + 1)">Siguiente</button>
            </div>
          </div>
        </section>
      }
    }

    <app-modal [titulo]="'Corregir destino de ' + (destino()?.numero ?? '')" [(abierto)]="destinoAbierto">
      @if (destino(); as d) {
        <div data-destino>
          <label>Toda la factura a
            <select name="destinoToda" [(ngModel)]="destinoToda">
              <option [ngValue]="null">— línea por línea —</option>
              @for (s of d.sucursales; track s.id) { <option [ngValue]="s.id">{{ s.nombre }}</option> }
            </select>
          </label>
          @if (destinoToda === null) {
            <div class="tabla-caja">
              <table class="sin-seleccion">
                <thead><tr><th>Artículo</th><th>Cantidad</th><th>Destino</th></tr></thead>
                <tbody>
                  @for (l of d.lineas; track l.articuloId + '-' + l.sucursalId; let i = $index) {
                    <tr>
                      <td><span class="mono">{{ l.codigoInterno }}</span> {{ l.nombre }}</td>
                      <td>{{ l.cantidad }}</td>
                      <td><select [name]="'destino' + i" [(ngModel)]="lineasDestino[i].nuevaSucursalId" [attr.aria-label]="'Destino de ' + l.codigoInterno">
                        @for (s of d.sucursales; track s.id) { <option [ngValue]="s.id">{{ s.nombre }}</option> }
                      </select></td>
                    </tr>
                  }
                </tbody>
              </table>
            </div>
          }
          <p class="tenue">Mueve el stock de la sucursal de antes a la nueva; puede quedar en negativo.</p>
          @if (errorDestino()) { <p class="error" role="alert">{{ errorDestino() }}</p> }
          <div class="fila al-final">
            <button type="button" class="secundario" (click)="destinoAbierto.set(false)">Cancelar</button>
            <button type="button" class="primario" [disabled]="enviando()" (click)="corregirDestino()">{{ enviando() ? 'Guardando…' : 'Guardar' }}</button>
          </div>
        </div>
      }
    </app-modal>

    <app-modal [titulo]="'Anular factura ' + (aAnular()?.numero ?? '')" [(abierto)]="anulacionAbierta">
      <app-formulario [campos]="camposAnulacion" [valores]="valoresAnulacion()" varianteEnviar="peligro"
        textoEnviar="Anular" textoEnviando="Anulando…" [enviando]="enviando()" [errorGeneral]="errorAnulacion()"
        (enviar)="anular($event)">
        <button type="button" acciones (click)="anulacionAbierta.set(false)">Cancelar</button>
      </app-formulario>
    </app-modal>
  `,
})
export class ComprasRegistradas {
  private readonly api = inject(ApiLaCentral);
  private readonly panelTotales = viewChild<ElementRef<HTMLElement>>('panelTotales');

  constructor() {
    // El panel sale debajo de la tabla: con muchas filas queda fuera de la vista.
    effect(() => this.panelTotales()?.nativeElement.scrollIntoView({ block: 'nearest' }));
  }

  textoProveedor = '';
  numero = '';
  emisionDesde = '';
  emisionHasta = '';
  vencimientoDesde = '';
  vencimientoHasta = '';
  readonly proveedor = signal<ProveedorResumen | null>(null);
  readonly proveedores = signal<ProveedorResumen[]>([]);
  readonly resultado = signal<Pagina<FacturaCompraResumen> | null>(null);
  readonly error = signal<string | null>(null);
  readonly aviso = signal<string | null>(null);
  protected readonly camposAnulacion = CAMPOS_ANULACION;
  readonly aAnular = signal<FacturaCompraResumen | null>(null);
  readonly anulacionAbierta = signal(false);
  /** Un objeto nuevo en cada apertura: el formulario se rearma vacío, sin la contraseña anterior. */
  readonly valoresAnulacion = signal<ValoresFormulario>({});
  readonly enviando = signal(false);
  readonly errorAnulacion = signal<string | null>(null);
  /** Los criterios de la última búsqueda: la paginación no toma lo que se escribió después. */
  private buscado: FiltroFacturasCompra = {};

  buscarProveedor(alTerminar?: (p: ProveedorResumen[]) => boolean) {
    const texto = this.textoProveedor.trim();
    if (texto === '') return;
    this.api.proveedores(texto).subscribe({
      next: p => { if (!alTerminar?.(p)) this.proveedores.set(p); },
      error: e => this.error.set(mensajeDeError(e)),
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

  elegirProveedor(p: ProveedorResumen) {
    this.proveedor.set(p);
    this.proveedores.set([]);
    this.textoProveedor = '';
  }

  buscar() {
    this.aviso.set(null);
    this.reversion.set(null);
    this.buscado = {
      proveedorId: this.proveedor()?.id ?? null, numero: this.numero,
      emisionDesde: this.emisionDesde, emisionHasta: this.emisionHasta,
      vencimientoDesde: this.vencimientoDesde, vencimientoHasta: this.vencimientoHasta,
    };
    this.irA(1);
  }

  irA(pagina: number) {
    this.error.set(null);
    // Los totales son de una factura del listado anterior: no se arrastran a la búsqueda o página nueva.
    this.pedidoTotales?.unsubscribe();
    this.totales.set(null);
    this.errorTotales.set(null);
    this.api.facturasCompra(this.buscado, pagina, TAMANO_PAGINA).subscribe({
      next: r => this.resultado.set(r),
      error: e => { this.resultado.set(null); this.error.set(mensajeDeError(e)); },
    });
  }

  /** 058 CA-004: los totales de la factura registrada, con la alícuota que guardó cada línea. */
  readonly totales = signal<(TotalesFacturaCompra & { numero: string }) | null>(null);
  readonly errorTotales = signal<string | null>(null);
  readonly textoAlicuota = textoAlicuota;
  private pedidoTotales?: Subscription;

  verTotales(f: FacturaCompraResumen) {
    this.totales.set(null);
    this.errorTotales.set(null);
    this.pedidoTotales?.unsubscribe();
    this.pedidoTotales = this.api.totalesFacturaCompra(f.id).subscribe({
      next: t => this.totales.set({ ...t, numero: f.numero }),
      error: e => this.errorTotales.set(mensajeDeError(e)),
    });
  }

  abrirAnulacion(f: FacturaCompraResumen) {
    // CA-005 (048): las líneas antes de anular, para mostrar qué salió del stock. `/destino` es solo para
    // ADMINISTRADOR, igual que anular: a un OPERADOR no se le pide (la anulación le da 403 de todos modos).
    // Al ADMINISTRADOR el diálogo se abre cuando llegaron (o fallaron): así no se anula sin ellas.
    this.lineasAAnular = null;
    this.errorLineas = null;
    this.pedidoLineas?.unsubscribe();
    if (!this.esAdministrador()) { this.mostrarAnulacion(f); return; }
    this.pedidoLineas = this.api.destinoFacturaCompra(f.id).subscribe({
      next: d => { this.lineasAAnular = d; this.mostrarAnulacion(f); },
      error: e => { this.errorLineas = mensajeDeError(e); this.mostrarAnulacion(f); },
    });
  }

  private mostrarAnulacion(f: FacturaCompraResumen) {
    this.aAnular.set(f);
    this.valoresAnulacion.set({});
    this.errorAnulacion.set(null);
    this.anulacionAbierta.set(true);
  }

  anular(v: ValoresFormulario) {
    const f = this.aAnular()!;
    // Las líneas de ESTA anulación: si mientras viaja se abre otra, la reversión no toma las de la otra.
    const lineas = this.lineasAAnular;
    const errorLineas = this.errorLineas;
    this.enviando.set(true);
    this.api.anularFacturaCompra(f.id, {
      motivo: v['motivo'] as string,
    }).subscribe({
      next: () => {
        this.enviando.set(false);
        this.anulacionAbierta.set(false);
        this.aviso.set(errorLineas === null ? `Factura ${f.numero} anulada.`
          : `Factura ${f.numero} anulada. No se pudo leer qué salió del stock: ${errorLineas}`);
        this.mostrarReversion(f, lineas);
        this.irA(this.resultado()?.pagina ?? 1);
      },
      error: e => { this.enviando.set(false); this.errorAnulacion.set(mensajeDeError(e)); },
    });
  }

  // ---- 048 CA-005 · el resultado de la reversión ----
  readonly reversion = signal<ReversionCompra | null>(null);
  private lineasAAnular: DestinoFacturaCompra | null = null;
  private errorLineas: string | null = null;
  private pedidoLineas?: Subscription;

  /** Lo que salió del stock y, de cada artículo, el costo y la Lista que quedaron (la ficha, ya recalculada). */
  private mostrarReversion(f: FacturaCompraResumen, d: DestinoFacturaCompra | null) {
    if (!d) { this.reversion.set(null); return; }
    const nombreSucursal = (id: number) => d.sucursales.find(s => s.id === id)?.nombre ?? `sucursal ${id}`;
    const articulos = [...new Map(d.lineas.map(l => [l.articuloId, l])).values()];
    this.reversion.set({
      facturaId: f.id, numero: f.numero,
      lineas: d.lineas.map(l => ({ articuloId: l.articuloId, codigoInterno: l.codigoInterno, nombre: l.nombre, cantidad: l.cantidad, sucursal: nombreSucursal(l.sucursalId) })),
      precios: articulos.map(l => ({ articuloId: l.articuloId, codigoInterno: l.codigoInterno, nombre: l.nombre, cargando: true, costo: null, lista: null, error: null })),
    });
    for (const a of articulos)
      this.api.ficha(a.articuloId).subscribe({
        next: ficha => this.fijarPrecio(f.id, a.articuloId, {
          cargando: false, costo: ficha.costoVigente, lista: ficha.precios.find(p => p.modalidad === 'Lista')?.precio ?? null,
        }),
        error: e => this.fijarPrecio(f.id, a.articuloId, { cargando: false, error: mensajeDeError(e) }),
      });
  }

  /** Por id: el número de una compra se repite entre proveedores, y una ficha tardía no entra en otra reversión. */
  private fijarPrecio(facturaId: number, articuloId: number, cambios: Partial<PrecioRevertido>) {
    this.reversion.update(r => r?.facturaId !== facturaId ? r
      : { ...r, precios: r.precios.map(p => p.articuloId === articuloId ? { ...p, ...cambios } : p) });
  }

  // ---- 027 · corregir el destino ----
  private readonly sesion = inject(SesionActual);
  /** Ocultar no es autorizar: la API responde 403 a un OPERADOR igual (CA-007). */
  readonly esAdministrador = computed(() => this.sesion.sesion()?.rol === 'ADMINISTRADOR');
  readonly destino = signal<DestinoFacturaCompra | null>(null);
  readonly destinoAbierto = signal(false);
  readonly errorDestino = signal<string | null>(null);
  destinoToda: number | null = null;
  lineasDestino: { articuloId: number; sucursalId: number; nuevaSucursalId: number }[] = [];

  abrirDestino(f: FacturaCompraResumen) {
    this.error.set(null);
    this.api.destinoFacturaCompra(f.id).subscribe({
      next: d => {
        this.destino.set(d);
        this.destinoToda = null;
        this.lineasDestino = d.lineas.map(l => ({ articuloId: l.articuloId, sucursalId: l.sucursalId, nuevaSucursalId: l.sucursalId }));
        this.errorDestino.set(null);
        this.destinoAbierto.set(true);
      },
      error: e => this.error.set(mensajeDeError(e)),
    });
  }

  corregirDestino() {
    const d = this.destino()!;
    const lineas = this.lineasDestino.filter(l => l.nuevaSucursalId !== l.sucursalId);
    if (this.destinoToda === null && lineas.length === 0) {
      this.errorDestino.set('No cambiaste ningún destino.');
      return;
    }
    this.enviando.set(true);
    this.api.corregirDestinoFacturaCompra(d.id, this.destinoToda !== null ? { sucursalId: this.destinoToda } : { lineas }).subscribe({
      next: () => {
        this.enviando.set(false);
        this.destinoAbierto.set(false);
        this.aviso.set(`Destino de la factura ${d.numero} corregido.`);
        this.irA(this.resultado()?.pagina ?? 1);
      },
      error: e => { this.enviando.set(false); this.errorDestino.set(mensajeDeError(e)); },
    });
  }
}
