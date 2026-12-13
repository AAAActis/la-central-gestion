import { Component, signal } from '@angular/core';
import { ArticuloResultado, TerceroResumen } from '../../nucleo/api';

export interface LineaVentaEnCarga {
  articulo: ArticuloResultado;
  cantidad: number | null;
  precioUnitario: number | null;
}

/** HU-UI-10 (048) · carga de la factura de venta. Esqueleto: todavía no hace nada. */
@Component({
  selector: 'app-factura-venta',
  template: ``,
})
export class FacturaVenta {
  textoCliente = '';
  readonly cliente = signal<TerceroResumen | null>(null);
  numero = '';
  medioCobro = '';
  ordenCompra = '';
  movil = '';
  conComprobanteFiscal = true;
  salida: number | null = null;
  readonly sucursales = signal<{ id: number; nombre: string }[]>([]);
  readonly articulos = signal<ArticuloResultado[]>([]);
  lineas: LineaVentaEnCarga[] = [];
  readonly registrada = signal<{ numero: string; total: number } | null>(null);

  enterCliente() {}
  escribirArticulo(_texto: string) {}
  enterArticulo() {}
  buscarArticulo() {}
  elegirArticulo(_a: ArticuloResultado) {}
  cambioCantidad(_i: number) {}
  cambioPrecio(_i: number) {}
  cambiarMedioCobro(_medio: string) {}
  cambiarSalida(_salida: number) {}
  quitarLinea(_i: number) {}
  subtotal(_l: LineaVentaEnCarga): number { return 0; }
  total(): number { return 0; }
  registrar() {}
  nueva() {}
}
