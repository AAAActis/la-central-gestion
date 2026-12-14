import { DecimalPipe } from '@angular/common';
import { Component, inject, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { Subscription } from 'rxjs';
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
                    <td><input type="number" min="0" step="0.001" [name]="'cantidad' + i" [(ngModel)]="l.cantidad" [disabled]="registrando()"
                      [attr.aria-label]="'Cantidad de ' + l.articulo.codigoInterno" /></td>
                    <td><button type="button" class="secundario chico" [disabled]="registrando()" (click)="sacar(i)">Sacar</button></td>
                  </tr>
                  @if (l.errorFicha) {
                    <tr><td [attr.colspan]="ubicaciones().length + 4"><p class="error" role="alert">{{ l.errorFicha }}</p></td></tr>
                  } @else if (cantidadInvalida(l)) {
                    <tr><td [attr.colspan]="ubicaciones().length + 4"><p class="aviso alerta" data-cantidad-invalida>
                      La cantidad va con hasta 3 decimales y menos de 1.000.000.000.</p></td></tr>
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
          <input name="textoArticulo" [(ngModel)]="textoArticulo" [disabled]="registrando()" placeholder="Código o nombre del artículo"
            aria-label="Código o nombre del artículo" (keydown.enter)="$event.preventDefault(); enterArticulo()" />
          <button type="button" class="secundario" [disabled]="registrando()" (click)="buscarArticulo()">Buscar artículo</button>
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
              <select name="origen" [(ngModel)]="origen" [disabled]="registrando()">
                @for (u of ubicaciones(); track u.id) { <option [ngValue]="u.id">{{ u.nombre }}</option> }
              </select>
            </label>
            <label>Destino
              <select name="destino" [(ngModel)]="destino" [disabled]="registrando()">
                @for (u of ubicaciones(); track u.id) { <option [ngValue]="u.id">{{ u.nombre }}</option> }
              </select>
            </label>
            <label>Observaciones <input name="observaciones" [(ngModel)]="observaciones" [disabled]="registrando()" maxlength="200" /></label>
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
  private pedidoBusqueda?: Subscription;

  buscarArticulo(alTerminar?: (a: ArticuloResultado[]) => boolean) {
    this.errorArticulo.set(null);
    const texto = this.textoArticulo.trim();
    if (texto === '') return;
    // Una búsqueda vieja que responde tarde no trae de vuelta su lista ni elige por un texto que ya no está.
    this.pedidoBusqueda?.unsubscribe();
    this.pedidoBusqueda = this.api.buscar(texto, false, 1, 10, !!alTerminar).subscribe({
      next: p => {
        if (alTerminar?.(p.articulos)) return;
        this.articulos.set(p.articulos);
        if (p.articulos.length === 0) this.errorArticulo.set(`No hay artículos activos para «${texto}».`);
      },
      error: e => { this.articulos.set([]); this.errorArticulo.set(mensajeDeError(e)); },
    });
  }

  /** Enter sobre el código interno exacto lo elige sin listar, como en las facturas. */
  enterArticulo() {
    const texto = this.textoArticulo;
    this.buscarArticulo(a => {
      const exacto = exactoArticulo(a, texto);
      if (exacto) this.elegirArticulo(exacto);
      return !!exacto;
    });
  }

  elegirArticulo(articulo: ArticuloResultado) {
    this.pedidoBusqueda?.unsubscribe();
    this.articulos.set([]);
    // La API no acepta el mismo artículo dos veces: se corrige su línea.
    if (this.lineas.some(l => l.articulo.id === articulo.id)) {
      this.errorArticulo.set(`${articulo.codigoInterno} ya está en la transferencia: corregí su cantidad.`);
      return;
    }
    this.errorArticulo.set(null);
    this.textoArticulo = '';
    const linea: LineaTransferencia = { articulo, cantidad: null, existencias: null, total: null };
    this.lineas.push(linea);
    this.leerStock(linea);
  }

  /** La ficha de la línea. Si la línea ya se sacó cuando llega, no toca nada (ni las ubicaciones). */
  private leerStock(linea: LineaTransferencia) {
    this.api.ficha(linea.articulo.id).subscribe({
      next: f => {
        if (!this.lineas.includes(linea)) return;
        if (this.ubicaciones().length === 0) this.fijarUbicaciones(f);
        linea.existencias = Object.fromEntries(f.existencias.map(e => [e.sucursalId, e.cantidad]));
        linea.total = f.totalExistencias;
        linea.errorFicha = undefined;
      },
      error: e => {
        if (this.lineas.includes(linea)) linea.errorFicha = `No se pudo leer el stock de ${linea.articulo.codigoInterno}: ${mensajeDeError(e)}`;
      },
    });
  }

  /** Toda ubicación de la ficha, Reclamos incluido. Origen: la sucursal de la sesión; destino: la primera otra. */
  private fijarUbicaciones(f: FichaArticulo) {
    const ubicaciones = f.existencias.map(e => ({ id: e.sucursalId, nombre: e.sucursal }));
    this.ubicaciones.set(ubicaciones);
    const deSesion = this.sesion.sesion()?.sucursalId;
    this.origen = ubicaciones.some(u => u.id === deSesion) ? deSesion! : ubicaciones[0].id;
    this.destino = ubicaciones.find(u => u.id !== this.origen)?.id ?? null;
  }

  sacar(i: number) {
    this.lineas.splice(i, 1);
  }

  nombre(id: number | null) {
    return this.ubicaciones().find(u => u.id === id)?.nombre ?? '';
  }

  existenciaEnOrigen(l: LineaTransferencia) {
    return l.existencias?.[this.origen!] ?? 0;
  }

  /** CA-004: cuánto falta en el origen para esa cantidad, con la cuenta de la API (cantidad − existencia); null si alcanza. */
  faltante(l: LineaTransferencia): number | null {
    if (!l.existencias || !l.cantidad || l.cantidad <= 0) return null;
    const falta = l.cantidad - this.existenciaEnOrigen(l);
    return falta > 0 ? Math.round(falta * 1000) / 1000 : null;
  }

  /** NUMERIC(12,3) en la base: hasta 3 decimales y menos de mil millones, como valida la API. */
  cantidadInvalida(l: LineaTransferencia) {
    return !!l.cantidad && (l.cantidad !== Math.round(l.cantidad * 1000) / 1000 || l.cantidad >= 1_000_000_000);
  }

  sePuedeTransferir() {
    return this.lineas.length > 0 && this.origen !== null && this.destino !== null && this.origen !== this.destino
      && this.lineas.every(l => l.existencias !== null && !!l.cantidad && l.cantidad > 0 && !this.cantidadInvalida(l) && this.faltante(l) === null);
  }

  /** Solo la llama «Transferir», que está deshabilitado con la misma condición: no repite la guarda. */
  transferir() {
    this.errorRegistro.set(null);
    this.registrando.set(true);
    this.api.registrarTransferencia({
      sucursalOrigenId: this.origen!, sucursalDestinoId: this.destino!,
      lineas: this.lineas.map(l => ({ articuloId: l.articulo.id, cantidad: l.cantidad! })),
      observaciones: this.observaciones.trim() || null,
    }).subscribe({
      next: r => { this.registrando.set(false); this.registrada.set(r.id); },
      error: e => {
        this.registrando.set(false);
        this.errorRegistro.set(mensajeDeError(e));
        // El stock pudo cambiar desde que se agregó cada línea (por ejemplo, una venta): se vuelve a leer.
        this.lineas.forEach(l => this.leerStock(l));
      },
    });
  }

  nueva() {
    this.lineas = [];
    this.ubicaciones.set([]);
    this.origen = null;
    this.destino = null;
    this.observaciones = '';
    this.textoArticulo = '';
    this.articulos.set([]);
    this.errorArticulo.set(null);
    this.errorRegistro.set(null);
    this.registrada.set(null);
  }
}
