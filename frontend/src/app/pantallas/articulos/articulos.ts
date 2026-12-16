import { DatePipe, DecimalPipe } from '@angular/common';
import { Component, computed, inject, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { map, Subscription } from 'rxjs';
import { ConfirmacionMotivo } from '../../compartido/confirmacion-motivo';
import { Consulta, Listado } from '../../compartido/listado';
import {
  AltaArticulo, ApiLaCentral, ArticuloResultado, FichaArticulo, Modalidad, ModificacionArticulo,
  RazonAusencia, RegistroHistorialCompra, mensajeDeError, textoAlicuota,
} from '../../nucleo/api';
import { Avisos } from '../../nucleo/avisos';
import { SesionActual } from '../../nucleo/sesion';

const NOMBRE_MODALIDAD: Record<Modalidad, string> = {
  Lista: 'Lista',
  Tarjeta3: 'Tarjeta 3 cuotas',
  Tarjeta6: 'Tarjeta 6 cuotas',
  EfectivoTransferencia: 'Efectivo / transferencia',
  Costo: 'Costo',
  CasoEspecial: 'Caso especial',
};

const TEXTO_RAZON: Record<RazonAusencia, string> = {
  SinConfiguracion: 'sin configuración',
  SinCosto: 'sin costo',
  CasoEspecialNoFijado: 'caso especial no fijado',
  TasaSinDefinir: 'tasa sin definir',
};

@Component({
  selector: 'app-articulos',
  imports: [FormsModule, DatePipe, DecimalPipe, Listado, ConfirmacionMotivo],
  template: `
    <app-listado [consultar]="consultar" [columnas]="['Código interno', 'Nombre', 'Original', 'Marca', 'Códigos de proveedor', '']"
      etiqueta="Buscar artículos" nombrePlural="artículos"
      ayuda="Código interno, código de proveedor, código original, marca o nombre. Usá * para buscar alternativas: filtro * correa"
      inicial="Buscá un artículo para consultar su ficha.">
      <button type="button" (click)="abrirAlta()">Nuevo artículo</button>
      <ng-template #fila let-a>
        <td class="mono">{{ a.codigoInterno }}</td>
        <td>{{ a.nombre }}</td>
        <td class="mono">{{ a.codigoOriginal ?? '—' }}</td>
        <td>{{ a.marca ?? '—' }}</td>
        <td>
          @for (c of a.codigosProveedor; track c.proveedorId) {
            <span class="codigo" [title]="c.razonSocial">{{ c.codigo }}</span>
          } @empty { <span class="tenue">—</span> }
        </td>
        <td><button type="button" class="chico" (click)="verFicha(a)">Ver ficha</button></td>
      </ng-template>
    </app-listado>

    @if (alta()) {
      <section class="tarjeta ancho-form">
        <h2>Nuevo artículo</h2>
        <form (ngSubmit)="crear()">
          <label>Nombre <input name="nombre" [(ngModel)]="nuevo.nombre" maxlength="200" required /></label>
          <div class="fila de-campos">
            <label>Código original <input name="codigoOriginal" [(ngModel)]="nuevo.codigoOriginal" maxlength="60" /></label>
            <label>Marca <input name="marca" [(ngModel)]="nuevo.marca" maxlength="60" /></label>
          </div>
          <fieldset>
            <legend>Códigos de proveedor</legend>
            @for (c of nuevo.codigosProveedor; track $index; let i = $index) {
              <div class="fila de-campos">
                <label>Id proveedor
                  <input type="number" min="1" [name]="'prov' + i" [(ngModel)]="c.proveedorId" class="corto" /></label>
                <label class="ancho">Código
                  <input [name]="'cod' + i" [(ngModel)]="c.codigo" maxlength="60" /></label>
                <button type="button" class="secundario" (click)="quitarCodigo(i)">Quitar</button>
              </div>
            }
            <button type="button" class="secundario" (click)="agregarCodigo()">+ Código</button>
          </fieldset>
          @if (errorAlta()) { <p class="error">{{ errorAlta() }}</p> }
          <div class="fila">
            <button type="submit">Guardar</button>
            <button type="button" class="secundario" (click)="alta.set(false)">Cancelar</button>
          </div>
        </form>
      </section>
    }

    @if (errorFicha()) { <p class="error">{{ errorFicha() }}</p> }
    @if (ficha(); as f) {
      <section class="tarjeta ancho-form">
        <h2><span class="mono">{{ f.codigoInterno }}</span> · {{ f.nombre }}
          @if (!f.activo) { <span class="etiqueta">inactivo</span> }</h2>
        <p class="dato-clave">Costo vigente: @if (f.costoVigente !== null) { $ {{ f.costoVigente | number: '1.2-2' }} } @else { <span class="tenue">sin costo</span> }</p>
        <p data-ultimo-proveedor>Último proveedor:
          @if (f.ultimoProveedorId === null) { <span class="tenue">sin compras</span> }
          @else if (ultimoProveedor(); as p) {
            @if (p.codigo) { <span class="mono">{{ p.codigo }}</span> · }
            @if (p.razonSocial) { {{ p.razonSocial }} } @else { <span class="tenue">proveedor n.º {{ f.ultimoProveedorId }} (no figura en la lista)</span> }
          } @else { <span class="tenue">…</span> }</p>
        <p data-original-marca>Código original: @if (f.codigoOriginal) { <span class="mono">{{ f.codigoOriginal }}</span> } @else { <span class="tenue">sin cargar</span> }
          · Marca: @if (f.marca) { {{ f.marca }} } @else { <span class="tenue">sin cargar</span> }</p>
        <div class="fila">
          <p data-alicuota>Alícuota de IVA: {{ textoAlicuota(f.alicuotaIva ?? 21) }}</p>
          @if (alicuotas(); as opciones) {
            <label>Nueva alícuota
              <select name="alicuotaIva" [(ngModel)]="alicuotaElegida">
                @for (a of opciones; track a) { <option [ngValue]="a">{{ textoAlicuota(a) }}</option> }
              </select></label>
            <button type="button" class="primario" (click)="guardarAlicuota(f)">Guardar alícuota</button>
            <button type="button" class="secundario" (click)="alicuotas.set(null)">Cancelar</button>
          } @else {
            <button type="button" class="secundario" (click)="cambiarAlicuota(f)">Cambiar alícuota</button>
          }
        </div>
        @if (errorAlicuota()) { <p class="error" role="alert">{{ errorAlicuota() }}</p> }

        <div class="bloque">
        <h3>Precios por modalidad</h3>
        <div class="tabla-caja">
        <table class="sin-seleccion">
          <thead><tr><th>Modalidad</th><th>Precio</th><th>Regla</th></tr></thead>
          <tbody>
            @for (p of f.precios; track p.modalidad) {
              <tr>
                <td>{{ nombreModalidad(p.modalidad) }}</td>
                <td>
                  @if (p.precio !== null) { $ {{ p.precio | number: '1.2-2' }} }
                  @else { <span class="razon">{{ textoRazon(p.razonAusencia) }}</span> }
                </td>
                <td class="tenue">
                  @if (p.calculoManual) { manual }
                  @else if (p.base) { {{ p.base === 'CostoArticulo' ? 'costo' : 'lista' }} {{ p.porcentaje! >= 0 ? '+' : '' }}{{ p.porcentaje | number: '1.0-2' }} % }
                  @else { — }
                </td>
              </tr>
            }
          </tbody>
        </table>
        </div>
        </div>

        <div class="bloque">
        <h3>Códigos de proveedor</h3>
        @for (c of f.codigos; track c.proveedorId + '|' + c.claveNormalizada) {
          <p><span class="codigo">{{ c.codigoOriginal }}</span> {{ c.razonSocial }}
            @if (esAdministrador() && f.activo) {
              <button type="button" class="secundario" (click)="retirarCodigo(f, c.proveedorId, c.claveNormalizada)">Retirar</button>
            }
          </p>
        } @empty { <p class="tenue">Sin códigos de proveedor.</p> }
        @if (errorCodigos()) { <p class="error">{{ errorCodigos() }}</p> }
        </div>

        <!-- 016 · solo lectura: los registros los escribe y los anula la factura de compra (CA-005). -->
        <div class="bloque">
        <h3>Historial de compras</h3>
        @if (errorHistorial()) {
          <p class="error">{{ errorHistorial() }}</p>
        } @else {
          <div class="tabla-caja">
          <table class="sin-seleccion">
            <thead><tr><th>Fecha</th><th>Proveedor</th><th>Factura</th><th>Costo unitario</th></tr></thead>
            <tbody>
              @for (h of historial(); track $index) {
                <tr [class.anulado]="h.anulado" [class.tenue]="h.anulado">
                  <td>{{ h.fecha | date: 'dd/MM/yyyy' }}</td>
                  <td>{{ h.proveedor }}</td>
                  <td class="mono">{{ h.numeroFactura }} @if (h.anulado) { <span class="etiqueta">anulado</span> }</td>
                  <td>$ {{ h.precioCosto | number: '1.2-2' }}</td>
                </tr>
              } @empty {
                <tr><td colspan="4" class="tenue">Sin compras registradas.</td></tr>
              }
            </tbody>
          </table>
          </div>
        }
        </div>

        <div class="bloque">
        <h3>Stock</h3>
        <div class="tabla-caja">
        <table class="sin-seleccion">
          <tbody>
            @for (e of f.existencias; track e.sucursalId) {
              <tr>
                <td>{{ e.sucursal }}</td>
                <td [class.error]="e.cantidad < 0">{{ e.cantidad | number: '1.0-3' }}</td>
                <td>
                  @if (f.activo) {
                    <span class="con-control">
                      <input [name]="'ubicacion' + e.sucursalId" [(ngModel)]="ubicaciones[e.sucursalId]" maxlength="60"
                        placeholder="Ubicación en depósito" [attr.aria-label]="'Ubicación en ' + e.sucursal" />
                      <button type="button" class="secundario chico" (click)="guardarUbicacion(f, e.sucursalId)">Guardar</button>
                    </span>
                  } @else {
                    {{ e.ubicacionDeposito ?? '' }}
                  }
                </td>
              </tr>
            }
            <tr><th>Total</th><th [class.error]="f.totalExistencias < 0">{{ f.totalExistencias | number: '1.0-3' }}</th><th></th></tr>
          </tbody>
        </table>
        </div>
        @if (errorUbicacion()) { <p class="error">{{ errorUbicacion() }}</p> }
        </div>

        @if (f.activo) {
          <div class="bloque">
          <h3>Modificar</h3>
          <form (ngSubmit)="modificar(f)">
            <label>Nombre <input name="mNombre" [(ngModel)]="edicion.nombre" maxlength="200" required /></label>
            <label>Código interno
              <input name="mCodigoInterno" [(ngModel)]="edicion.codigoInterno" maxlength="40" [disabled]="!esAdministrador()" />
              @if (!esAdministrador()) { <span class="tenue">solo un administrador lo cambia</span> }
            </label>
            <div class="fila de-campos">
              <label>Código original <input name="mCodigoOriginal" [(ngModel)]="edicion.codigoOriginal" maxlength="60" /></label>
              <label>Marca <input name="mMarca" [(ngModel)]="edicion.marca" maxlength="60" /></label>
            </div>
            <fieldset>
              <legend>Agregar códigos de proveedor (los existentes se conservan)</legend>
              @for (c of edicion.codigosProveedor; track $index; let i = $index) {
                <div class="fila de-campos">
                  <label>Id proveedor
                    <input type="number" min="1" [name]="'mProv' + i" [(ngModel)]="c.proveedorId" class="corto" /></label>
                  <label class="ancho">Código
                    <input [name]="'mCod' + i" [(ngModel)]="c.codigo" maxlength="60" /></label>
                  <button type="button" class="secundario" (click)="edicion.codigosProveedor.splice(i, 1)">Quitar</button>
                </div>
              }
              <button type="button" class="secundario" (click)="edicion.codigosProveedor.push({ proveedorId: $any(null), codigo: '' })">+ Código</button>
            </fieldset>
            @if (errorModificacion()) { <p class="error">{{ errorModificacion() }}</p> }
            <button type="submit">Guardar cambios</button>
          </form>
          </div>

          <div class="bloque">
          <h3>Dar de baja</h3>
          <button type="button" class="peligro-borde" (click)="errorBaja.set(null); bajaAbierta.set(true)">Dar de baja</button>
          <!-- 014 · CA-004: se reescribe el código interno, como pide la 044. -->
          <app-confirmacion-motivo [titulo]="'Dar de baja ' + f.codigoInterno" [(abierto)]="bajaAbierta" [maximoMotivo]="200"
            [clave]="f.codigoInterno" textoConfirmar="Dar de baja" [enviando]="enviandoBaja()" [errorGeneral]="errorBaja()"
            (confirmar)="darDeBaja(f, $event)" />
          </div>
        } @else {
          <div class="bloque">
          <h3>Dado de baja</h3>
          <p>Motivo: {{ f.motivoBaja ?? '—' }}. Para modificarlo, primero hay que reactivarlo.</p>
          <button type="button" (click)="reactivar(f)">Reactivar</button>
          </div>
        }
        @if (errorEstado()) { <p class="error">{{ errorEstado() }}</p> }
      </section>
    }
  `,
})
export class Articulos {
  private readonly api = inject(ApiLaCentral);
  private readonly avisos = inject(Avisos);
  readonly consultar: Consulta<ArticuloResultado> = (texto, incluirInactivos, pagina, tamanoPagina) =>
    this.api.buscar(texto, incluirInactivos, pagina, tamanoPagina)
      .pipe(map(p => ({ items: p.articulos, total: p.total, pagina: p.pagina, tamanoPagina: p.tamanoPagina })));

  readonly ficha = signal<FichaArticulo | null>(null);
  readonly errorFicha = signal<string | null>(null);
  readonly historial = signal<RegistroHistorialCompra[]>([]);
  readonly errorHistorial = signal<string | null>(null);

  readonly alta = signal(false);
  readonly errorAlta = signal<string | null>(null);
  nuevo: AltaArticulo = Articulos.altaVacia();

  /** Confirma la operación y relee la ficha. */
  private hecho(id: number, texto: string) {
    this.avisos.confirmar(texto);
    this.cargarFicha(id);
  }

  verFicha(articulo: ArticuloResultado) {
    this.cargarFicha(articulo.id);
  }

  /** Ficha e historial del artículo abierto: abrir otro los cancela, así no quedan de artículos distintos. */
  private pedidoFicha?: Subscription;

  /**
   * HU-ART-02 CA-005 · la API solo manda el Id del último proveedor: la razón social sale de los códigos
   * de la ficha o del historial de compras, y el código del proveedor, de la lista de proveedores.
   * `undefined` = todavía se está resolviendo; sin razón social ni código = no figura.
   */
  readonly ultimoProveedor = signal<{ codigo: string | null; razonSocial: string | null } | undefined>(undefined);
  private historialListo = false;
  private proveedorConsultado = false;

  private resolverUltimoProveedor() {
    const f = this.ficha();
    if (!f || f.ultimoProveedorId === null || this.proveedorConsultado) return;
    const id = f.ultimoProveedorId;
    const nombre = f.codigos.find(c => c.proveedorId === id)?.razonSocial
      ?? this.historial().find(h => h.proveedorId === id)?.proveedor ?? null;
    // Sin nombre se espera al historial; si tampoco lo trae, se busca el Id en la primera página de la lista.
    if (nombre === null && !this.historialListo) return;
    this.proveedorConsultado = true;
    this.ultimoProveedor.set(nombre === null ? undefined : { codigo: null, razonSocial: nombre });
    this.pedidoFicha?.add(this.api.proveedores(nombre ?? '').subscribe({
      next: lista => {
        const p = lista.find(x => x.id === id);
        this.ultimoProveedor.set({ codigo: p?.codigo ?? null, razonSocial: p?.razonSocial ?? nombre });
      },
      error: () => this.ultimoProveedor.set({ codigo: null, razonSocial: nombre }),
    }));
  }

  private cargarFicha(id: number) {
    this.pedidoFicha?.unsubscribe();
    this.pedidoFicha = new Subscription();
    this.ultimoProveedor.set(undefined);
    this.historialListo = false;
    this.proveedorConsultado = false;
    this.errorFicha.set(null);
    this.alicuotas.set(null);
    this.errorAlicuota.set(null);
    this.historial.set([]);
    this.errorHistorial.set(null);
    this.pedidoFicha.add(this.api.historialCompras(id).subscribe({
      next: h => { this.historial.set(h); this.historialListo = true; this.resolverUltimoProveedor(); },
      error: e => { this.errorHistorial.set(mensajeDeError(e)); this.historialListo = true; this.resolverUltimoProveedor(); },
    }));
    this.pedidoFicha.add(this.api.ficha(id).subscribe({
      next: f => {
        this.ficha.set(f);
        this.resolverUltimoProveedor();
        this.edicion = Articulos.edicionDe(f);
        this.ubicaciones = Object.fromEntries(f.existencias.map(e => [e.sucursalId, e.ubicacionDeposito ?? '']));
        this.errorUbicacion.set(null);
        this.errorModificacion.set(null);
        this.errorCodigos.set(null);
        this.errorEstado.set(null);
      },
      error: e => {
        this.ficha.set(null);
        this.errorFicha.set(mensajeDeError(e));
      },
    }));
  }

  nombreModalidad(m: Modalidad) {
    return NOMBRE_MODALIDAD[m];
  }

  textoRazon(r: RazonAusencia | null) {
    return r ? TEXTO_RAZON[r] : 'sin precio';
  }

  abrirAlta() {
    this.nuevo = Articulos.altaVacia();
    this.errorAlta.set(null);
    this.alta.set(true);
  }

  agregarCodigo() {
    this.nuevo.codigosProveedor.push({ proveedorId: null as unknown as number, codigo: '' });
  }

  quitarCodigo(i: number) {
    this.nuevo.codigosProveedor.splice(i, 1);
  }

  crear() {
    this.errorAlta.set(null);
    const alta: AltaArticulo = {
      nombre: this.nuevo.nombre,
      codigosProveedor: this.nuevo.codigosProveedor
        .filter(c => c.codigo.trim() !== '')
        .map(c => ({ proveedorId: Number(c.proveedorId), codigo: c.codigo })),
    };
    if (this.nuevo.codigoOriginal?.trim()) alta.codigoOriginal = this.nuevo.codigoOriginal;
    if (this.nuevo.marca?.trim()) alta.marca = this.nuevo.marca;
    this.api.crear(alta).subscribe({
      next: creado => {
        this.alta.set(false);
        this.avisos.confirmar(`Artículo ${creado.codigoInterno} dado de alta.`);
        this.cargarFicha(creado.id);
      },
      error: e => this.errorAlta.set(mensajeDeError(e)),
    });
  }

  private static altaVacia(): AltaArticulo {
    return { nombre: '', codigosProveedor: [], codigoOriginal: '', marca: '' };
  }

  // ---- HU-ART-03 ----

  private readonly sesion = inject(SesionActual);
  /** Solo para mostrar u ocultar controles: los permisos los decide la API con la sesión. */
  readonly esAdministrador = computed(() => this.sesion.sesion()?.rol === 'ADMINISTRADOR');

  edicion: ModificacionArticulo = { nombre: '', codigoInterno: null, codigosProveedor: [] };
  /** N-9 · lo que se escribe en la ubicación de cada sucursal, por Id de sucursal. */
  ubicaciones: Record<number, string> = {};
  readonly errorUbicacion = signal<string | null>(null);
  readonly bajaAbierta = signal(false);
  readonly enviandoBaja = signal(false);
  readonly errorBaja = signal<string | null>(null);
  readonly errorModificacion = signal<string | null>(null);
  readonly errorCodigos = signal<string | null>(null);
  readonly errorEstado = signal<string | null>(null);

  /** null = no se tocó; "" = se vació a propósito. */
  private static cambio(escrito?: string | null, actual?: string | null): string | null {
    return (escrito ?? '') === (actual ?? '') ? null : (escrito ?? '');
  }

  private static edicionDe(f: FichaArticulo): ModificacionArticulo {
    return {
      nombre: f.nombre, codigoInterno: f.codigoInterno, codigosProveedor: [],
      codigoOriginal: f.codigoOriginal ?? '', marca: f.marca ?? '',
    };
  }

  /** 058 CA-002: la alícuota por defecto del artículo; las que se ofrecen salen de la configuración. */
  readonly alicuotas = signal<number[] | null>(null);
  readonly errorAlicuota = signal<string | null>(null);
  readonly textoAlicuota = textoAlicuota;
  alicuotaElegida = 21;

  cambiarAlicuota(f: FichaArticulo) {
    this.errorAlicuota.set(null);
    this.alicuotaElegida = f.alicuotaIva ?? 21;
    this.api.alicuotasIva().subscribe({
      next: a => this.alicuotas.set(a),
      error: e => this.errorAlicuota.set(mensajeDeError(e)),
    });
  }

  guardarAlicuota(f: FichaArticulo) {
    this.errorAlicuota.set(null);
    this.api.cambiarAlicuotaIva(f.id, this.alicuotaElegida).subscribe({
      next: () => {
        this.alicuotas.set(null);
        this.avisos.confirmar('Alícuota guardada.');
        this.cargarFicha(f.id);
      },
      error: e => this.errorAlicuota.set(mensajeDeError(e)),
    });
  }

  guardarUbicacion(f: FichaArticulo, sucursalId: number) {
    this.errorUbicacion.set(null);
    this.api.asignarUbicacion(f.id, sucursalId, this.ubicaciones[sucursalId]?.trim() || null).subscribe({
      next: () => this.hecho(f.id, 'Ubicación guardada.'),
      error: e => this.errorUbicacion.set(mensajeDeError(e)),
    });
  }

  modificar(f: FichaArticulo) {
    this.errorModificacion.set(null);
    const cambios: ModificacionArticulo = {
      nombre: this.edicion.nombre,
      // Un operador no lo puede cambiar: se manda null y la API conserva el actual.
      codigoInterno: this.esAdministrador() ? this.edicion.codigoInterno : null,
      codigosProveedor: this.edicion.codigosProveedor
        .filter(c => c.codigo.trim() !== '')
        .map(c => ({ proveedorId: Number(c.proveedorId), codigo: c.codigo })),
      codigoOriginal: Articulos.cambio(this.edicion.codigoOriginal, f.codigoOriginal),
      marca: Articulos.cambio(this.edicion.marca, f.marca),
    };
    this.api.modificar(f.id, cambios).subscribe({
      next: () => this.hecho(f.id, 'Cambios guardados.'),
      error: e => this.errorModificacion.set(mensajeDeError(e)),
    });
  }

  retirarCodigo(f: FichaArticulo, proveedorId: number, codigo: string) {
    this.errorCodigos.set(null);
    this.api.retirarCodigo(f.id, proveedorId, codigo).subscribe({
      next: () => this.hecho(f.id, 'Código retirado.'),
      error: e => this.errorCodigos.set(mensajeDeError(e)),
    });
  }

  darDeBaja(f: FichaArticulo, motivo: string) {
    this.enviandoBaja.set(true);
    this.api.darDeBaja(f.id, motivo, f.codigoInterno).subscribe({
      next: () => {
        this.enviandoBaja.set(false);
        this.bajaAbierta.set(false);
        this.hecho(f.id, `Artículo ${f.codigoInterno} dado de baja.`);
      },
      // CA-002: lo que queda en cada sucursal lo informa la API; el diálogo sigue abierto.
      error: e => {
        this.enviandoBaja.set(false);
        this.errorBaja.set(mensajeDeError(e));
      },
    });
  }

  reactivar(f: FichaArticulo) {
    this.errorEstado.set(null);
    this.api.reactivar(f.id).subscribe({
      next: () => this.hecho(f.id, `Artículo ${f.codigoInterno} reactivado.`),
      error: e => this.errorEstado.set(mensajeDeError(e)),
    });
  }
}
