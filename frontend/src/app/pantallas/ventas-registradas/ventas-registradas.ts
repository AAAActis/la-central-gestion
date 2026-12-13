import { DecimalPipe } from '@angular/common';
import { Component, computed, inject, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { Subscription } from 'rxjs';
import {
  ApiLaCentral, FacturaVentaDetalle, FacturaVentaResumen, FiltroFacturasVenta, TerceroResumen, mensajeDeError,
} from '../../nucleo/api';
import { SesionActual } from '../../nucleo/sesion';
import type { Pagina } from '../../compartido/listado';
import { exactoProveedor } from '../../compartido/codigo-exacto';
import { Modal } from '../../compartido/modal';
import { CampoFormulario, Formulario, ValoresFormulario } from '../../compartido/formulario/formulario';

const TAMANO_PAGINA = 20;

const CAMPOS_ANULACION: CampoFormulario[] = [
  { nombre: 'motivo', etiqueta: 'Motivo', obligatorio: true },
];

interface Sucursal { id: number; nombre: string; }

/** HU-UI-10 CA-005: lo que la anulación devolvió al stock, línea por línea. */
interface Reversion {
  numero: string;
  sucursal: string;
  lineas: { codigo: string; articulo: string; cantidad: number }[];
}

/**
 * HU-UI-10 (048) · Ventas registradas. Consulta (HU-FVE-02, 022) por cliente, número y fechas, con las anuladas
 * marcadas; el detalle con sus líneas. «Modificar» corrige solo la salida, la OC y el móvil (HU-FVE-03, 023).
 * «Anular» (HU-FVE-04, 024) lo ve solo un ADMINISTRADOR (P8-04): ocultar no es autorizar, la API da 403 igual.
 * CA-005: al anular se muestra lo que volvió al stock de la salida; los precios no cambian (la venta no toca el costo).
 */
@Component({
  selector: 'app-ventas-registradas',
  imports: [FormsModule, Modal, Formulario, DecimalPipe],
  template: `
    <section class="tarjeta">
      <h2>Buscar ventas</h2>
      <form class="filtros" (ngSubmit)="buscar()">
        @if (cliente(); as cl) {
          <p>Cliente: <strong>{{ cl.razonSocial }}</strong> <span class="tenue mono">({{ cl.codigo }})</span>
            <button type="button" class="secundario" (click)="cliente.set(null)">Quitar</button></p>
        } @else {
          <div class="fila de-campos">
            <label class="ancho">Cliente (código o nombre)
              <input name="textoCliente" [(ngModel)]="textoCliente" (keydown.enter)="$event.preventDefault(); enterCliente()" autocomplete="off" />
            </label>
            <button type="button" class="secundario" (click)="buscarCliente()">Buscar cliente</button>
          </div>
          @for (cl of clientes(); track cl.id) {
            <button type="button" class="opcion" (click)="elegirCliente(cl)"><span class="mono">{{ cl.codigo }}</span> {{ cl.razonSocial }}</button>
          }
        }
        <div class="campos">
          <label>Número <input name="numero" [(ngModel)]="numero" maxlength="30" class="mono" [class.con-valor]="numero" /></label>
          <label>Desde <input type="date" name="desde" [(ngModel)]="desde" [class.con-valor]="desde" /></label>
          <label>Hasta <input type="date" name="hasta" [(ngModel)]="hasta" [class.con-valor]="hasta" /></label>
        </div>
        <button type="submit" class="primario">Buscar</button>
      </form>
    </section>

    @if (aviso()) { <p class="aviso ok" role="status">{{ aviso() }}</p> }
    @if (reversion(); as rv) {
      <section class="tarjeta" data-reversion>
        <h2>Stock devuelto por la factura {{ rv.numero }}</h2>
        <p>Volvió a {{ rv.sucursal }}:</p>
        <ul>
          @for (l of rv.lineas; track l.codigo) {
            <li><span class="mono">{{ l.codigo }}</span> {{ l.articulo }}: +{{ l.cantidad | number: '1.0-3' }}</li>
          }
        </ul>
        <p class="tenue">Los precios no cambian: una venta no toca el costo.</p>
      </section>
    }
    @if (error()) {
      <p class="error" role="alert">{{ error() }}</p>
    } @else if (resultado(); as r) {
      @if (r.items.length === 0) {
        <div class="tarjeta estado-vacio vacio" role="status"><h2>Sin resultados</h2><p>Probá con otro cliente, número o rango de fechas.</p></div>
      } @else {
        <section class="tarjeta">
          <div class="tabla-caja">
            <table class="sin-seleccion registros">
              <thead><tr><th>Fecha</th><th>Cliente</th><th>Número</th><th>Salida</th><th>Medio de cobro</th><th>Total</th><th>Estado</th><th>Acción</th></tr></thead>
              <tbody>
                @for (f of r.items; track f.id) {
                  <tr [class.anulada]="f.anulada" [class.inactivo]="f.anulada">
                    <td>{{ f.fecha }}</td>
                    <td>{{ f.cliente }}</td>
                    <td class="mono">{{ f.numero }}</td>
                    <td>{{ f.sucursal }}</td>
                    <td>{{ f.medioCobro }}</td>
                    <td>$ {{ f.total | number: '1.2-2' }}</td>
                    <td><span class="etiqueta" [class.activa]="!f.anulada">{{ f.anulada ? 'Anulada' : 'Activa' }}</span></td>
                    <td class="acciones">
                      <button type="button" class="secundario chico" (click)="verDetalle(f)">Detalle</button>
                      @if (!f.anulada) {
                        <button type="button" class="secundario chico" (click)="abrirModificacion(f)">Modificar</button>
                        @if (esAdministrador()) { <button type="button" class="peligro-borde chico" (click)="abrirAnulacion(f)">Anular</button> }
                      }
                    </td>
                  </tr>
                }
              </tbody>
            </table>
          </div>
          @if (errorDetalle()) { <p class="error" role="alert">{{ errorDetalle() }}</p> }
          @if (detalle(); as d) {
            <div data-detalle>
              <h2>Factura {{ d.numero }}</h2>
              <p>{{ d.cliente }} · {{ d.fecha }} · salida {{ d.sucursal }} · {{ d.medioCobro }}
                @if (d.ordenCompra) { · OC <span class="mono">{{ d.ordenCompra }}</span> }
                @if (d.movil) { · móvil {{ d.movil }} }
                {{ d.conComprobanteFiscal ? '· con comprobante fiscal' : '' }}</p>
              @if (d.anulada) { <p class="aviso alerta">Anulada el {{ d.fechaAnulacion }}: {{ d.motivoAnulacion }}</p> }
              <table class="sin-seleccion">
                <thead><tr><th>Artículo</th><th>Cantidad</th><th>Precio</th><th>Subtotal</th></tr></thead>
                <tbody>
                  @for (l of d.lineas; track l.articuloId) {
                    <tr><td><span class="mono">{{ l.codigo }}</span> {{ l.articulo }}</td><td>{{ l.cantidad | number: '1.0-3' }}</td>
                      <td>$ {{ l.precioUnitario | number: '1.2-2' }}</td><td>$ {{ l.subtotal | number: '1.2-2' }}</td></tr>
                  }
                  <tr><th colspan="3">Total</th><th>$ {{ d.total | number: '1.2-2' }}</th></tr>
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

    <app-modal [titulo]="'Modificar factura ' + (aModificar()?.numero ?? '')" [(abierto)]="modificacionAbierta">
      @if (aModificar(); as m) {
        <div data-modificacion>
          <label>Salida
            <select name="salida" [(ngModel)]="salida">
              @for (s of sucursales(); track s.id) { <option [ngValue]="s.id">{{ s.nombre }}</option> }
            </select>
          </label>
          <label>Orden de compra <input name="ordenCompra" [(ngModel)]="ordenCompra" maxlength="50" /></label>
          <label>Móvil <input name="movil" [(ngModel)]="movil" maxlength="50" /></label>
          <p class="tenue">El cliente y las líneas no se modifican: para eso, anulá la factura y cargala de nuevo.
            Si cambia la salida, el stock vuelve a la anterior y se descuenta de la nueva (puede quedar en negativo).</p>
          @if (errorModificacion()) { <p class="error" role="alert">{{ errorModificacion() }}</p> }
          <div class="fila al-final">
            <button type="button" class="secundario" (click)="modificacionAbierta.set(false)">Cancelar</button>
            <button type="button" class="primario" [disabled]="enviando()" (click)="modificar()">{{ enviando() ? 'Guardando…' : 'Guardar' }}</button>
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
export class VentasRegistradas {
  private readonly api = inject(ApiLaCentral);
  private readonly sesion = inject(SesionActual);
  /** P8-04: anula solo un ADMINISTRADOR. Ocultar no es autorizar: la API responde 403 a un OPERADOR igual. */
  readonly esAdministrador = computed(() => this.sesion.sesion()?.rol === 'ADMINISTRADOR');

  textoCliente = '';
  numero = '';
  desde = '';
  hasta = '';
  readonly cliente = signal<TerceroResumen | null>(null);
  readonly clientes = signal<TerceroResumen[]>([]);
  readonly resultado = signal<Pagina<FacturaVentaResumen> | null>(null);
  readonly error = signal<string | null>(null);
  readonly aviso = signal<string | null>(null);
  readonly reversion = signal<Reversion | null>(null);
  readonly enviando = signal(false);
  /** Los criterios de la última búsqueda: la paginación no toma lo que se escribió después. */
  private buscado: FiltroFacturasVenta = {};

  // ---- consulta (022) ----
  buscarCliente(alTerminar?: (c: TerceroResumen[]) => boolean) { /* esqueleto */ }

  /** Enter sobre un código exacto lo elige sin listar, como en la carga. */
  enterCliente() { /* esqueleto */ }

  elegirCliente(c: TerceroResumen) { /* esqueleto */ }

  buscar() { /* esqueleto */ }

  irA(pagina: number) { /* esqueleto */ }

  private recargar() { /* esqueleto */ }

  // ---- detalle ----
  readonly detalle = signal<FacturaVentaDetalle | null>(null);
  readonly errorDetalle = signal<string | null>(null);
  private pedidoDetalle?: Subscription;

  verDetalle(f: FacturaVentaResumen) { /* esqueleto */ }

  // ---- modificación (023) ----
  readonly aModificar = signal<FacturaVentaDetalle | null>(null);
  readonly modificacionAbierta = signal(false);
  readonly errorModificacion = signal<string | null>(null);
  readonly sucursales = signal<Sucursal[]>([]);
  salida: number | null = null;
  ordenCompra = '';
  movil = '';

  /** Las salidas posibles salen de la ficha de un artículo de la factura (sin Reclamos), como en la carga. */
  abrirModificacion(f: FacturaVentaResumen) { /* esqueleto */ }

  modificar() { /* esqueleto */ }

  // ---- anulación (024) y CA-005 ----
  protected readonly camposAnulacion = CAMPOS_ANULACION;
  readonly aAnular = signal<FacturaVentaDetalle | null>(null);
  readonly anulacionAbierta = signal(false);
  /** Un objeto nuevo en cada apertura: el formulario se rearma vacío. */
  readonly valoresAnulacion = signal<ValoresFormulario>({});
  readonly errorAnulacion = signal<string | null>(null);

  /** Se trae el detalle antes: es lo que la anulación devuelve al stock (CA-005). */
  abrirAnulacion(f: FacturaVentaResumen) { /* esqueleto */ }

  anular(v: ValoresFormulario) { /* esqueleto */ }
}
