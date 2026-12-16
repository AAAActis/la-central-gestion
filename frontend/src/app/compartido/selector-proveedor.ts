import { Component, inject, model, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { Subscription } from 'rxjs';
import { ApiLaCentral, ProveedorResumen, mensajeDeError } from '../nucleo/api';
import { exactoProveedor } from './codigo-exacto';

/**
 * Proveedor por código o razón social, como en la factura de compra: Enter sobre el código exacto elige,
 * el botón lista. El Id interno no se ve ni se escribe.
 */
@Component({
  selector: 'app-selector-proveedor',
  imports: [FormsModule],
  template: `
    @if (proveedor(); as p) {
      <p>Proveedor: <strong>{{ p.razonSocial }}</strong>&ngsp;<span class="tenue mono">({{ p.codigo }})</span>
        <button type="button" class="secundario" (click)="proveedor.set(null)">Cambiar</button></p>
    } @else {
      <div class="fila">
        <input [(ngModel)]="texto" [ngModelOptions]="{ standalone: true }" placeholder="Código o nombre del proveedor"
          aria-label="Código o nombre del proveedor" (keydown.enter)="$event.preventDefault(); buscar(true)" />
        <button type="button" class="secundario" (click)="buscar(false)">Buscar proveedor</button>
      </div>
      @if (error()) { <p class="error" role="alert">{{ error() }}</p> }
      @for (p of opciones(); track p.id) {
        <button type="button" class="opcion" (click)="elegir(p)"><span class="mono">{{ p.codigo }}</span> {{ p.razonSocial }}</button>
      }
    }
  `,
})
export class SelectorProveedor {
  private readonly api = inject(ApiLaCentral);
  readonly proveedor = model<ProveedorResumen | null>(null);

  texto = '';
  readonly opciones = signal<ProveedorResumen[]>([]);
  readonly error = signal<string | null>(null);
  private pedido?: Subscription;

  buscar(conEnter: boolean) {
    this.pedido?.unsubscribe();
    this.error.set(null);
    const texto = this.texto;
    this.pedido = this.api.proveedores(texto).subscribe({
      next: items => {
        const exacto = conEnter ? exactoProveedor(items, texto) : null;
        if (exacto) return this.elegir(exacto);
        this.opciones.set(items);
        if (items.length === 0) this.error.set(`No hay proveedores activos para «${texto}».`);
      },
      error: e => {
        this.opciones.set([]);
        this.error.set(mensajeDeError(e));
      },
    });
  }

  elegir(p: ProveedorResumen) {
    this.proveedor.set(p);
    this.opciones.set([]);
  }
}
