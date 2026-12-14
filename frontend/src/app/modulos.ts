import { Modulo } from './nucleo/acceso';
import { Articulos } from './pantallas/articulos/articulos';
import { Comparador } from './pantallas/comparador/comparador';
import { ComprasRegistradas } from './pantallas/compras-registradas/compras-registradas';
import { FacturaCompra } from './pantallas/factura-compra/factura-compra';
import { FacturaVenta } from './pantallas/factura-venta/factura-venta';
import { VentasRegistradas } from './pantallas/ventas-registradas/ventas-registradas';
import { Transferencias } from './pantallas/transferencias/transferencias';
import { NotaCreditoCompra } from './pantallas/nota-credito-compra/nota-credito-compra';
import { NotasCreditoRegistradas } from './pantallas/notas-credito-registradas/notas-credito-registradas';
import { Clientes, Proveedores } from './pantallas/terceros/terceros';
import { Vinculacion } from './pantallas/vinculacion/vinculacion';

/**
 * Los módulos del sistema. Un módulo nuevo se agrega acá y aparece en el menú y en las rutas;
 * los roles son los mismos que exige el [Authorize] de su controlador.
 */
export const MODULOS_DEL_SISTEMA: readonly Modulo[] = [
  {
    ruta: 'articulos', icono: 'M21 8l-9-5-9 5v8l9 5 9-5V8zM3 8l9 5 9-5M12 13v8', titulo: 'Artículos', bajada: 'Buscá repuestos por nombre o código y consultá su ficha.',
    roles: ['ADMINISTRADOR', 'OPERADOR'], componente: Articulos,
  },
  // [Authorize] sin roles en ClientesController y ProveedoresController: cualquier puesto autenticado.
  { ruta: 'clientes', icono: 'M16 20v-1a4 4 0 0 0-4-4H6a4 4 0 0 0-4 4v1M9 11a4 4 0 1 0 0-8 4 4 0 0 0 0 8zM22 20v-1a4 4 0 0 0-3-3.9M16 3.1a4 4 0 0 1 0 7.8', titulo: 'Clientes', roles: ['ADMINISTRADOR', 'OPERADOR'], componente: Clientes },
  { ruta: 'proveedores', icono: 'M3 6h11v10H3zM14 10h4l3 3v3h-7M7 19a2 2 0 1 0 0-4 2 2 0 0 0 0 4zM17 19a2 2 0 1 0 0-4 2 2 0 0 0 0 4z', titulo: 'Proveedores', roles: ['ADMINISTRADOR', 'OPERADOR'], componente: Proveedores },
  {
    ruta: 'factura-compra', icono: 'M14 3H6v18h12V7zM14 3v4h4M12 11v6M9 14h6', titulo: 'Factura de compra', bajada: 'Cargá el comprobante y asigná una sucursal de destino a cada artículo.',
    roles: ['ADMINISTRADOR', 'OPERADOR'], componente: FacturaCompra,
  },
  {
    ruta: 'compras-registradas', icono: 'M14 3H6v18h12V7zM14 3v4h4M9 12h6M9 16h6', titulo: 'Compras registradas', bajada: 'Consultá las facturas de compra por proveedor, número o fechas.',
    roles: ['ADMINISTRADOR', 'OPERADOR'], componente: ComprasRegistradas,
  },
  {
    ruta: 'nota-credito-compra', icono: 'M14 3H6v18h12V7zM14 3v4h4M9 14h6', titulo: 'Nota de crédito de proveedor', bajada: 'Registrá una bonificación o una devolución y las facturas a las que corresponde.',
    roles: ['ADMINISTRADOR', 'OPERADOR'], componente: NotaCreditoCompra,
  },
  {
    ruta: 'notas-credito-registradas', icono: 'M3 5h18v4H3zM5 9v11h14V9M10 13h4', titulo: 'Notas de crédito registradas', bajada: 'Consultá las notas de crédito por proveedor o fecha y anulá una con autorización.',
    roles: ['ADMINISTRADOR', 'OPERADOR'], componente: NotasCreditoRegistradas,
  },
  // HU-UI-10 (048): [Authorize(Roles = "ADMINISTRADOR,OPERADOR")] en FacturasVentaController. Sin referencia de bajada.
  { ruta: 'factura-venta', icono: 'M6 3h12v18l-3-2-3 2-3-2-3 2zM9 8h6M9 12h6M9 16h3', titulo: 'Factura de venta', roles: ['ADMINISTRADOR', 'OPERADOR'], componente: FacturaVenta },
  {
    ruta: 'ventas-registradas', icono: 'M6 3h12v18l-3-2-3 2-3-2-3 2zM9 9h6M9 13h6', titulo: 'Ventas registradas', bajada: 'Consultá las facturas de venta, corregí la salida, la OC o el móvil, o anulá una.',
    roles: ['ADMINISTRADOR', 'OPERADOR'], componente: VentasRegistradas,
  },
  // HU-UI-09 (047): [Authorize(Roles = "ADMINISTRADOR,OPERADOR")] en StockController.
  {
    ruta: 'transferencias', icono: 'M4 8h13l-3-3M20 16H7l3 3', titulo: 'Transferencia de stock', bajada: 'Pasá mercadería de una ubicación a otra; el origen tiene que tenerla.',
    roles: ['ADMINISTRADOR', 'OPERADOR'], componente: Transferencias,
  },
  {
    ruta: 'vinculacion', icono: 'M10 14a4 4 0 0 0 6 .5l3-3a4 4 0 0 0-5.7-5.7L11.5 7.5M14 10a4 4 0 0 0-6-.5l-3 3a4 4 0 0 0 5.7 5.7l1.8-1.7', titulo: 'Vincular catálogo', bajada: 'Buscá un repuesto en los catálogos de los proveedores y vinculalo con un artículo propio.',
    roles: ['ADMINISTRADOR', 'OPERADOR'], componente: Vinculacion,
  },
  {
    ruta: 'comparador', icono: 'M4 20V10M10 20V4M16 20v-7M22 20H2', titulo: 'Comparador de precios', bajada: 'Mirá lo que cuesta un artículo en cada proveedor, del más barato al más caro.',
    roles: ['ADMINISTRADOR', 'OPERADOR'], componente: Comparador,
  },
];
