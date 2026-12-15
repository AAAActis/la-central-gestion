import { Component, inject, signal } from '@angular/core';
import { NgTemplateOutlet } from '@angular/common';
import { FormsModule } from '@angular/forms';
import { TimeoutError, timeout } from 'rxjs';
import { ApiLaCentral, ArticuloResultado, CandidatoCatalogo, ResultadoCandidatos, mensajeDeError } from '../../nucleo/api';

/** La API corta cada una de sus dos consultas a los 30 s: pasado esto, ya no va a contestar. */
const ESPERA_MAXIMA_MS = 65_000;

/**
 * 053 · HU-CMP-06 · Candidatos de vinculación: entre los catálogos de todos los proveedores, primero
 * las coincidencias exactas y, aparte, las aproximadas de mayor a menor parecido (CA1). Una fila ya
 * vinculada dice a qué artículo (CA4). Sin candidatos, se dice para qué texto (CA6).
 * 054a · HU-CMP-07: con un artículo propio elegido, cada fila sin vincular se vincula a él (CA1);
 * si el código ya es de otro artículo, se muestra lo que dice la API (CA6).
 * 054b: una fila vinculada se desvincula (CA7); si su código figura en facturas queda retirado (CA8)
 * y no se vuelve a vincular (PS-02). CA10: lo puede hacer un OPERADOR.
 * Solo clases del sistema visual (docs/diseno/SISTEMA-VISUAL.md): no agrega estilos.
 */
@Component({
  selector: 'app-vinculacion',
  imports: [FormsModule, NgTemplateOutlet],
  template: `
    <section class="tarjeta">
      <h2>Vincular catálogo de proveedores</h2>
      <form class="filtros" (ngSubmit)="buscar()">
        <div class="fila">
          <label>Repuesto (código, número original o nombre)
            <input name="texto" [(ngModel)]="texto" autocomplete="off" />
          </label>
          <button type="submit" class="primario" [disabled]="buscando()">{{ buscando() ? 'Buscando…' : 'Buscar' }}</button>
        </div>
      </form>
      <form class="filtros articulo" (ngSubmit)="buscarArticulo()">
        <div class="fila">
          <label>Artículo propio (código interno, código de proveedor o nombre)
            <input name="textoArticulo" [(ngModel)]="textoArticulo" autocomplete="off" />
          </label>
          <button type="submit" [disabled]="buscandoArticulo()">{{ buscandoArticulo() ? 'Buscando…' : 'Buscar artículo' }}</button>
        </div>
      </form>
      @if (elegido(); as a) {
        <p class="elegido" role="status">Vinculando a <span class="mono">{{ a.codigoInterno }}</span> · {{ a.nombre }}</p>
      } @else if (articulos().length > 0) {
        <ul>
          @for (a of articulos(); track a.id) {
            <li><button type="button" class="elegir" (click)="elegir(a)"><span class="mono">{{ a.codigoInterno }}</span> · {{ a.nombre }}</button></li>
          }
        </ul>
      }
    </section>

    @if (error()) {
      <p class="error" role="alert">{{ error() }}</p>
    } @else if (resultado(); as r) {
      @if (mensajeVinculacion()) { <p class="error" role="alert">{{ mensajeVinculacion() }}</p> }
      @if (r.mensaje) {
        <div class="estado-vacio vacio" role="status"><h2>Sin candidatos</h2><p>{{ r.mensaje }}</p></div>
      } @else {
        <section class="tarjeta exactas">
          <h3>Coincidencias exactas</h3>
          @if (r.exactas.length === 0) {
            <p class="tenue">Ninguna fila coincide exacto con «{{ r.texto }}».</p>
          } @else {
            <ng-container *ngTemplateOutlet="tabla; context: { $implicit: r.exactas, conParecido: false }" />
          }
        </section>
        <section class="tarjeta aproximadas">
          <h3>Por aproximación</h3>
          @if (r.aproximadas.length === 0) {
            <p class="tenue">Ninguna fila se parece lo suficiente a «{{ r.texto }}».</p>
          } @else {
            <ng-container *ngTemplateOutlet="tabla; context: { $implicit: r.aproximadas, conParecido: true }" />
          }
        </section>
      }
    }

    <ng-template #tabla let-filas let-conParecido="conParecido">
      <div class="tabla-caja">
        <table>
          <thead><tr>
            <th>Proveedor</th><th>Código</th><th>Nombre</th><th>N.º original</th><th>Marca</th>
            @if (conParecido) { <th>Parecido</th> }
            <th>Vinculación</th>
          </tr></thead>
          <tbody>
            @for (f of asFilas(filas); track f.id) {
              <tr [attr.data-id]="f.id">
                <td>{{ f.proveedor }}</td>
                <td class="mono">{{ f.codigo }}</td>
                <td>{{ f.nombre }}</td>
                <td class="mono">{{ f.numeroOriginal ?? '—' }}</td>
                <td>{{ f.marca ?? '—' }}</td>
                @if (conParecido) { <td>{{ porcentaje(f.parecido) }}</td> }
                <td>
                  @if (f.vinculado?.retirado) {
                    <span class="etiqueta revisar retirado">Código retirado: figura en facturas de compra</span>
                  } @else if (f.vinculado; as v) {
                    <span class="etiqueta activa vinculada">Vinculada a <span class="mono">{{ v.codigoInterno }}</span> · {{ v.nombre }}</span>
                    <button type="button" class="desvincular" [disabled]="vinculando() === f.id" (click)="desvincular(f)">
                      {{ vinculando() === f.id ? 'Desvinculando…' : 'Desvincular' }}
                    </button>
                  } @else {
                    <span class="tenue">Sin vincular</span>
                    <button type="button" class="vincular" [disabled]="!elegido() || vinculando() === f.id" (click)="vincular(f)">
                      {{ vinculando() === f.id ? 'Vinculando…' : 'Vincular' }}
                    </button>
                    <button type="button" class="alta" [disabled]="vinculando() === f.id" (click)="darDeAlta(f)">Dar de alta y vincular</button>
                  }
                </td>
              </tr>
            }
          </tbody>
        </table>
      </div>
    </ng-template>
  `,
})
export class Vinculacion {
  private readonly api = inject(ApiLaCentral);

  texto = '';
  textoArticulo = '';
  readonly resultado = signal<ResultadoCandidatos | null>(null);
  readonly error = signal<string | null>(null);
  readonly buscando = signal(false);
  readonly articulos = signal<ArticuloResultado[]>([]);
  readonly elegido = signal<ArticuloResultado | null>(null);
  readonly buscandoArticulo = signal(false);
  readonly vinculando = signal<number | null>(null);
  /** CA6: el error de vincular no tapa los resultados, como sí lo hace el de buscar. */
  readonly mensajeVinculacion = signal<string | null>(null);

  buscar() {
    const texto = this.texto.trim();
    if (texto === '') {
      this.error.set('Escribí un código, número original o nombre para buscar.');
      return;
    }
    this.error.set(null);
    this.buscando.set(true);
    this.api.candidatos(texto).pipe(timeout(ESPERA_MAXIMA_MS)).subscribe({
      next: r => { this.resultado.set(r); this.buscando.set(false); },
      error: e => {
        this.buscando.set(false);
        this.resultado.set(null);
        this.error.set(e instanceof TimeoutError
          ? 'La búsqueda tardó demasiado. Probá de nuevo o con un texto más preciso.' : mensajeDeError(e));
      },
    });
  }

  buscarArticulo() {
    const texto = this.textoArticulo.trim();
    if (texto === '') return;
    this.elegido.set(null);
    this.buscandoArticulo.set(true);
    this.api.buscar(texto, false, 1, 10).subscribe({
      next: p => { this.articulos.set(p.articulos); this.buscandoArticulo.set(false); },
      error: e => { this.articulos.set([]); this.error.set(mensajeDeError(e)); this.buscandoArticulo.set(false); },
    });
  }

  elegir(articulo: ArticuloResultado) {
    this.elegido.set(articulo);
  }

  vincular(fila: CandidatoCatalogo) {
    const articulo = this.elegido();
    if (!articulo) return;
    this.mensajeVinculacion.set(null);
    this.vinculando.set(fila.id);
    this.api.vincular(fila.id, articulo.id).subscribe({
      next: () => this.marcarVinculada(fila.id, { id: articulo.id, codigoInterno: articulo.codigoInterno, nombre: articulo.nombre }),
      error: e => { this.mensajeVinculacion.set(mensajeDeError(e)); this.vinculando.set(null); },
    });
  }

  /** CA5: el artículo nuevo lleva el nombre de la fila; se corrige después desde su ficha. */
  darDeAlta(fila: CandidatoCatalogo) {
    this.mensajeVinculacion.set(null);
    this.vinculando.set(fila.id);
    this.api.altaVinculada(fila.id, fila.nombre).subscribe({
      next: a => this.marcarVinculada(fila.id, { id: a.articuloId, codigoInterno: a.codigoInterno, nombre: fila.nombre }),
      error: e => { this.mensajeVinculacion.set(mensajeDeError(e)); this.vinculando.set(null); },
    });
  }

  desvincular(fila: CandidatoCatalogo) {
    const vinculado = fila.vinculado;
    if (!vinculado) return;
    this.mensajeVinculacion.set(null);
    this.vinculando.set(fila.id);
    this.api.desvincular(fila.proveedorId, fila.codigo).subscribe({
      next: d => this.marcarVinculada(fila.id, d.retirado ? { ...vinculado, retirado: true } : null),
      error: e => { this.mensajeVinculacion.set(mensajeDeError(e)); this.vinculando.set(null); },
    });
  }

  private marcarVinculada(filaId: number, vinculado: CandidatoCatalogo['vinculado']) {
    const marcar = (filas: CandidatoCatalogo[]) => filas.map(f => f.id === filaId ? { ...f, vinculado } : f);
    this.resultado.update(r => r && { ...r, exactas: marcar(r.exactas), aproximadas: marcar(r.aproximadas) });
    this.vinculando.set(null);
  }

  protected porcentaje(parecido: number | null): string {
    return parecido === null ? '—' : `${Math.round(parecido * 100)} %`;
  }

  protected asFilas(filas: unknown): CandidatoCatalogo[] {
    return filas as CandidatoCatalogo[];
  }
}
