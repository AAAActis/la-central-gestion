import { DecimalPipe } from '@angular/common';
import { Component, inject, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { ApiLaCentral, ArticuloResultado, FichaArticulo, mensajeDeError } from '../../nucleo/api';
import { SesionActual } from '../../nucleo/sesion';
import { exactoArticulo } from '../../compartido/codigo-exacto';

interface Ubicacion { id: number; nombre: string; }

interface LineaTransferencia {
  articulo: ArticuloResultado;
  cantidad: number | null;
  /** La existencia de cada ubicación, de la ficha; null mientras no llega. */
  existencias: Record<number, number> | null;
  total: number | null;
  errorFicha?: string;
}

/**
 * HU-UI-09 (047) · Transferencia de stock entre ubicaciones (HU-STK-04, 020). Cada artículo muestra su existencia en
 * cada ubicación y el total (CA-001), con las negativas a la vista y marcadas (CA-002). Con origen igual a destino
 * (CA-003) o sin la cantidad en el origen (CA-004, P8-05: sin negativo) no se habilita «Transferir»; la API vuelve a
 * validar. No hay edición ni borrado: un error se corrige con la transferencia inversa.
 */
@Component({
  selector: 'app-transferencias',
  imports: [FormsModule, DecimalPipe],
  template: `
    @if (registrada(); as id) {
      <section class="tarjeta ancho-form">
        <h2>Transferencia {{ id }} registrada</h2>
        <p>El stock bajó en el origen y subió en el destino. Si hubo un error, se corrige con la transferencia inversa.</p>
        <button type="button" class="primario" (click)="nueva()">Cargar otra transferencia</button>
      </section>
    } @else {
      <section class="tarjeta">
        <h2>Artículos</h2>
        @if (lineas.length > 0) {
          <div class="tabla-caja">
            <table class="sin-seleccion" data-lineas>
              <thead><tr><th>Artículo</th>
                @for (u of ubicaciones(); track u.id) { <th>{{ u.nombre }}</th> }
                <th>Total</th><th>A trasladar</th><th></th></tr></thead>
              <tbody>
                @for (l of lineas; track l.articulo.id; let i = $index) {
                  <tr>
                    <td><span class="mono">{{ l.articulo.codigoInterno }}</span> {{ l.articulo.nombre }}</td>
                    @for (u of ubicaciones(); track u.id) {
                      <td [class.error]="(l.existencias?.[u.id] ?? 0) < 0" [attr.data-existencia]="u.id">{{ l.existencias ? (l.existencias[u.id] ?? 0 | number: '1.0-3') : '…' }}</td>
                    }
                    <td [class.error]="(l.total ?? 0) < 0" data-total>{{ l.total === null ? '…' : (l.total | number: '1.0-3') }}</td>
                    <td><input type="number" min="0" step="0.001" [name]="'cantidad' + i" [(ngModel)]="l.cantidad"
                      [attr.aria-label]="'Cantidad de ' + l.articulo.codigoInterno" /></td>
                    <td><button type="button" class="secundario chico" (click)="sacar(i)">Sacar</button></td>
                  </tr>
                  @if (l.errorFicha) {
                    <tr><td [attr.colspan]="ubicaciones().length + 4"><p class="error" role="alert">{{ l.errorFicha }}</p></td></tr>
                  } @else if (faltante(l); as falta) {
                    <tr><td [attr.colspan]="ubicaciones().length + 4"><p class="aviso alerta" data-faltante>
                      En {{ nombre(origen) }} hay {{ existenciaEnOrigen(l) | number: '1.0-3' }}: faltan {{ falta | number: '1.0-3' }}.</p></td></tr>
                  }
                }
              </tbody>
            </table>
          </div>
        }
        <div class="fila agregar">
          <input name="textoArticulo" [(ngModel)]="textoArticulo" placeholder="Código o nombre del artículo"
            aria-label="Código o nombre del artículo" (keydown.enter)="$event.preventDefault(); enterArticulo()" />
          <button type="button" class="secundario" (click)="buscarArticulo()">Buscar artículo</button>
        </div>
        @if (errorArticulo()) { <p class="error">{{ errorArticulo() }}</p> }
        @for (a of articulos(); track a.id) {
          <button type="button" class="opcion" (click)="elegirArticulo(a)"><span class="mono">{{ a.codigoInterno }}</span> {{ a.nombre }}</button>
        }
      </section>

      @if (ubicaciones().length > 0) {
        <section class="tarjeta">
          <h2>Origen y destino</h2>
          <div class="campos">
            <label>Origen
              <select name="origen" [(ngModel)]="origen">
                @for (u of ubicaciones(); track u.id) { <option [ngValue]="u.id">{{ u.nombre }}</option> }
              </select>
            </label>
            <label>Destino
              <select name="destino" [(ngModel)]="destino">
                @for (u of ubicaciones(); track u.id) { <option [ngValue]="u.id">{{ u.nombre }}</option> }
              </select>
            </label>
            <label>Observaciones <input name="observaciones" [(ngModel)]="observaciones" maxlength="200" /></label>
          </div>
          @if (origen === destino) { <p class="error" role="alert" data-mismo>El origen y el destino tienen que ser distintos.</p> }
        </section>
      }

      @if (errorRegistro()) { <p class="error" role="alert">{{ errorRegistro() }}</p> }
      <button type="button" class="primario" data-transferir [disabled]="!sePuedeTransferir() || registrando()" (click)="transferir()">
        {{ registrando() ? 'Transfiriendo…' : 'Transferir' }}</button>
    }
  `,
})
export class Transferencias {
  private readonly api = inject(ApiLaCentral);
  private readonly sesion = inject(SesionActual);

  textoArticulo = '';
  observaciones = '';
  origen: number | null = null;
  destino: number | null = null;
  lineas: LineaTransferencia[] = [];
  readonly ubicaciones = signal<Ubicacion[]>([]);
  readonly articulos = signal<ArticuloResultado[]>([]);
  readonly errorArticulo = signal<string | null>(null);
  readonly errorRegistro = signal<string | null>(null);
  readonly registrando = signal(false);
  readonly registrada = signal<number | null>(null);

  buscarArticulo(alTerminar?: (a: ArticuloResultado[]) => boolean) { /* esqueleto */ }

  /** Enter sobre el código interno exacto lo elige sin listar, como en las facturas. */
  enterArticulo() { /* esqueleto */ }

  elegirArticulo(articulo: ArticuloResultado) { /* esqueleto */ }

  /** Toda ubicación de la ficha, Reclamos incluido. Origen: la sucursal de la sesión; destino: la primera otra. */
  private fijarUbicaciones(f: FichaArticulo) { /* esqueleto */ }

  sacar(i: number) { /* esqueleto */ }

  nombre(id: number | null) {
    return this.ubicaciones().find(u => u.id === id)?.nombre ?? '';
  }

  existenciaEnOrigen(l: LineaTransferencia) {
    return l.existencias?.[this.origen!] ?? 0;
  }

  /** CA-004: cuánto falta en el origen para esa cantidad; null si alcanza o todavía no se sabe. */
  faltante(l: LineaTransferencia): number | null { return null; /* esqueleto */ }

  sePuedeTransferir() { return false; /* esqueleto */ }

  transferir() { /* esqueleto */ }

  nueva() { /* esqueleto */ }
}
