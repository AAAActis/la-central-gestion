import { HttpClient, HttpErrorResponse, HttpParams } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { Observable, map } from 'rxjs';
import { Sesion } from './sesion';
import type { Pagina } from '../compartido/listado';

export interface CodigoProveedorResumen {
  proveedorId: number;
  razonSocial: string;
  codigo: string;
}

export interface ArticuloResultado {
  id: number;
  codigoInterno: string;
  nombre: string;
  activo: boolean;
  codigosProveedor: CodigoProveedorResumen[];
  /** C4 (D-S8-01): null = no cargado. */
  codigoOriginal?: string | null;
  marca?: string | null;
}

export interface PaginaArticulos {
  articulos: ArticuloResultado[];
  total: number;
  pagina: number;
  tamanoPagina: number;
  conflictos: { claveNormalizada: string; articuloIds: number[] }[];
}

export type Modalidad =
  | 'Lista' | 'Tarjeta3' | 'Tarjeta6' | 'EfectivoTransferencia' | 'Costo' | 'CasoEspecial';
export type RazonAusencia = 'SinConfiguracion' | 'SinCosto' | 'CasoEspecialNoFijado' | 'TasaSinDefinir';

export interface PrecioFicha {
  modalidad: Modalidad;
  base: 'CostoArticulo' | 'PrecioLista' | null;
  porcentaje: number | null;
  precio: number | null;
  calculoManual: boolean;
  fechaCalculo: string | null;
  usuarioId: number | null;
  razonAusencia: RazonAusencia | null;
}

export interface FichaArticulo {
  id: number;
  codigoInterno: string;
  nombre: string;
  activo: boolean;
  costoVigente: number | null;
  ultimoProveedorId: number | null;
  codigos: { proveedorId: number; razonSocial: string; codigoOriginal: string; claveNormalizada: string }[];
  /** esReclamos (057 CA-008): el depósito Reclamos, que no es destino de una compra. */
  existencias: { sucursalId: number; sucursal: string; cantidad: number; ubicacionDeposito: string | null; esReclamos?: boolean }[];
  totalExistencias: number;
  precios: PrecioFicha[];
  motivoBaja: string | null;
  /** 058 CA-002: la alícuota de IVA por defecto, en porcentaje; sin dato, 21 (D-S7-29). */
  alicuotaIva?: number;
  codigoOriginal?: string | null;
  marca?: string | null;
}

/** 016 · un registro del historial de compras (solo lectura: lo escribe la factura de compra). */
export interface RegistroHistorialCompra {
  fecha: string;
  proveedorId: number;
  proveedor: string;
  precioCosto: number;
  facturaCompraId: number;
  numeroFactura: string;
  anulado: boolean;
}

/** La ubicación no va en el alta: se carga desde la ficha, por sucursal (N-9). */
export interface AltaArticulo {
  nombre: string;
  codigosProveedor: { proveedorId: number; codigo: string }[];
  codigoOriginal?: string;
  marca?: string;
}

/** PUT /api/articulos/{id}. codigoInterno null = no se cambia; los códigos omitidos NO se retiran. */
export interface ModificacionArticulo {
  nombre: string;
  codigoInterno: string | null;
  codigosProveedor: { proveedorId: number; codigo: string }[];
  /** null = no se cambia; "" = se borra. */
  codigoOriginal?: string | null;
  marca?: string | null;
}

export interface ProveedorResumen {
  id: number;
  codigo: string;
  razonSocial: string;
  cuit: string | null;
  activo: boolean;
  /** HU-FCO-06: lo que el proveedor suele emitir. Solo un valor por defecto. */
  tipoComprobanteHabitual?: 'A' | 'B' | null;
}

/** 045 · clientes y proveedores comparten pantalla: lo que difiere lo pone la configuración. */
export type BaseTerceros = 'clientes' | 'proveedores';

export interface TerceroResumen {
  id: number;
  codigo: string;
  razonSocial: string;
  cuit: string | null;
  activo: boolean;
}

/** La ficha de `GET /api/{clientes|proveedores}/{id}`. Cada base trae sus campos propios. */
export interface FichaTercero {
  codigo: string;
  razonSocial: string;
  cuit: string | null;
  activo: boolean;
  telefonos: string[];
  direcciones: string[];
  condicionFiscal?: string | null;
  condicionPago?: string | null;
  urlReferencia?: string | null;
  tipoComprobanteHabitual?: 'A' | 'B' | null;
  motivoBaja?: string | null;
}

export interface LineaFacturaCompra {
  articuloId: number;
  sucursalId: number;
  cantidad: number;
  precioUnitario: number;
  descuentoPorcentaje: number;
  descuento2Porcentaje: number;
  descuento3Porcentaje: number;
  /** D-S6-15: el externo por marca o por artículo. */
  descuento4Porcentaje: number;
  /** 058 CA-003: la de la línea; sin dato, la API usa 21 %. */
  alicuotaIva?: number;
  /** 054b: el código del proveedor con que se compró (el del PDF); opcional. */
  codigoProveedor?: string;
}

export interface FacturaCompraNueva {
  proveedorId: number;
  numero: string;
  tipoComprobante: string;
  fechaEmision: string;
  fechaVencimiento: string | null;
  fechaImputacion: string | null;
  percepcionIva: number;
  percepcionIibb: number;
  percepcionMunicipal: number;
  percepcionGanancias: number;
  lineas: LineaFacturaCompra[];
  /** HU-FCO-05 (029) CA-006: se cargó desde el PDF del proveedor. */
  desdePdf?: boolean;
}

/** HU-FCO-05 (029): una línea leída del PDF; sin `articuloId`, el código del proveedor no tiene artículo. */
export interface LineaPdfInterpretada {
  codigoProveedor: string;
  descripcion: string;
  articuloId: number | null;
  cantidad: number;
  precioUnitario: number;
  descuentoPorcentaje: number;
  descuento2Porcentaje: number;
  descuento3Porcentaje: number;
  /** D-S6-15: el externo por marca o por artículo. */
  descuento4Porcentaje: number;
  /** 058 CA-007: la del artículo, para revisar; sin artículo, null. */
  alicuotaIva?: number | null;
}

/** HU-FCO-05 (029): lo que devuelve `POST /api/facturas-compra/pdf`. Nada quedó guardado. */
export interface FacturaPdfInterpretada {
  proveedorId: number | null;
  tipoComprobante: 'A' | 'B' | null;
  numero: string | null;
  fechaEmision: string | null;
  fechaVencimiento: string | null;
  percepcionIva: number | null;
  percepcionIibb: number | null;
  percepcionMunicipal: number | null;
  percepcionGanancias: number | null;
  lineas: LineaPdfInterpretada[];
  /** Fix E: la sucursal a la que parece ir la mercadería, según el destinatario del PDF; null si no hay una sola. */
  sucursalSugeridaId?: number | null;
  /** Campos que el sistema no pudo afirmar: `proveedorId`, `tipoComprobante`, `numero`, `fechaEmision`, `lineas[i]`, `sucursalSugeridaId`. */
  paraRevisar: string[];
}

/** HU-FCO-06 CA-015: lo que devuelve POST /api/facturas-compra/calculo. El IVA lo decide la API. */
export interface TotalesFacturaCompra {
  neto: number;
  iva: number;
  percepciones: number;
  total: number;
  /** 058 CA-004: el IVA por alícuota, de la mayor a la menor. Una factura B no lo discrimina. */
  alicuotas?: IvaPorAlicuota[];
}

/** 058: una alícuota como se lee en pantalla, «10,5 %». */
export const textoAlicuota = (alicuota: number) => `${alicuota.toLocaleString('es-AR')} %`;

/** 058: el neto y el IVA de una alícuota. */
export interface IvaPorAlicuota {
  alicuota: number;
  neto: number;
  iva: number;
}

/** 053 · El artículo propio al que ya está vinculada una fila de catálogo (CA4). */
export interface ArticuloVinculado { id: number; codigoInterno: string; nombre: string; retirado?: boolean; }

/** 054b · Resultado de desvincular: retirado si el código figura en facturas de compra (CA8). */
export interface Desvinculacion { articuloId: number; proveedorId: number; codigo: string; retirado: boolean; }

/** 053 · Una fila del catálogo de un proveedor. `parecido` (0 a 1) solo en las aproximadas. */
export interface CandidatoCatalogo {
  id: number; proveedorId: number; proveedor: string; codigo: string; nombre: string;
  numeroOriginal: string | null; marca: string | null; parecido: number | null; vinculado: ArticuloVinculado | null;
}

/** 053 · CA1: exactas y, aparte, aproximadas. CA6: `mensaje` cuando no hay ninguna. */
export interface ResultadoCandidatos {
  texto: string; exactas: CandidatoCatalogo[]; aproximadas: CandidatoCatalogo[]; mensaje: string | null;
}

/** 030 · Una fila del comparador: un código vinculado de un proveedor (D-S7-09). */
export interface FilaComparador {
  proveedorId: number; proveedor: string; urlReferencia: string | null; codigo: string; nombre: string; marca: string | null;
  precioNeto: number | null; precioLista: number | null; diferenciaConMasBarato: number | null;
  estadoStock: 'HAY' | 'NO_HAY' | 'A_CONFIRMAR' | null; stock: number | null; urlImagen: string | null;
  ultimaLectura: string; ultimoComprado: boolean;
  /** 050 CA-003: falló la última corrida terminada del scrape de este proveedor; el precio es el último conocido. */
  ultimaConsultaFallida: boolean;
  /** 034 CA-004 (v1.1): la ficha del artículo en el sitio del proveedor, si el scrape la trajo. «Abrir sitio» va ahí primero. */
  urlProducto: string | null;
}

/** 030 · El comparador de un artículo; `existenciaPorProveedor` es el máximo entre sus filas (054 CA4). */
export interface Comparador {
  articuloId: number; filas: FilaComparador[];
  existenciaPorProveedor: { proveedorId: number; estadoStock: FilaComparador['estadoStock']; stock: number | null }[];
  mensaje: string | null;
}

@Injectable({ providedIn: 'root' })
export class ApiLaCentral {
  private readonly http = inject(HttpClient);

  login(nombreUsuario: string, contrasena: string): Observable<Sesion> {
    return this.http.post<Sesion>('/api/acceso/login', { nombreUsuario, contrasena });
  }

  buscar(texto: string, incluirInactivos: boolean, pagina: number, tamanoPagina: number, aproximada = false): Observable<PaginaArticulos> {
    let params = new HttpParams()
      .set('texto', texto)
      .set('incluirInactivos', incluirInactivos)
      .set('pagina', pagina)
      .set('tamanoPagina', tamanoPagina);
    // HU-FCO-06 CA-008: solo la factura de compra pide coincidencias aproximadas.
    if (aproximada) params = params.set('aproximada', true);
    return this.http.get<PaginaArticulos>('/api/articulos', { params });
  }

  ficha(id: number): Observable<FichaArticulo> {
    return this.http.get<FichaArticulo>(`/api/articulos/${id}`);
  }

  /** 030 · El comparador de precios de un artículo, del más barato al más caro por precio neto. */
  comparador(id: number): Observable<Comparador> {
    return this.http.get<Comparador>(`/api/articulos/${id}/comparador`);
  }

  historialCompras(id: number): Observable<RegistroHistorialCompra[]> {
    return this.http.get<RegistroHistorialCompra[]>(`/api/articulos/${id}/historial-compras`);
  }

  /** 053 · Candidatos de vinculación por texto y, si se indica, también por un artículo propio (CA5). */
  candidatos(texto: string, articuloId: number | null = null): Observable<ResultadoCandidatos> {
    let params = new HttpParams().set('texto', texto);
    if (articuloId !== null) params = params.set('articuloId', articuloId);
    return this.http.get<ResultadoCandidatos>('/api/catalogo/candidatos', { params });
  }

  /** 054a · Vincula una fila de catálogo con un artículo propio. 409 si el código ya es de otro (CA6). */
  vincular(filaId: number, articuloId: number): Observable<{ articuloId: number; proveedorId: number; codigo: string }> {
    return this.http.post<{ articuloId: number; proveedorId: number; codigo: string }>(
      `/api/catalogo/filas/${filaId}/vinculacion`, { articuloId });
  }

  /** 054b · Desvincula un código de proveedor (CA7 borra, CA8 retira). OPERADOR también (CA10). */
  desvincular(proveedorId: number, codigo: string): Observable<Desvinculacion> {
    return this.http.delete<Desvinculacion>('/api/catalogo/vinculaciones', { params: { proveedorId, codigo } });
  }

  /** 054a CA5 · Da de alta el artículo desde la fila de catálogo y lo deja vinculado, en una sola operación. */
  altaVinculada(filaId: number, nombre: string): Observable<{ articuloId: number; codigoInterno: string; proveedorId: number; codigo: string }> {
    return this.http.post<{ articuloId: number; codigoInterno: string; proveedorId: number; codigo: string }>(
      `/api/catalogo/filas/${filaId}/alta-vinculada`, { nombre });
  }

  crear(alta: AltaArticulo): Observable<{ id: number; codigoInterno: string }> {
    return this.http.post<{ id: number; codigoInterno: string }>('/api/articulos', alta);
  }

  modificar(id: number, cambios: ModificacionArticulo): Observable<void> {
    return this.http.put<void>(`/api/articulos/${id}`, cambios);
  }

  /** N-9 · ubicación en depósito de ESA sucursal. null la borra. */
  asignarUbicacion(id: number, sucursalId: number, ubicacionDeposito: string | null): Observable<void> {
    return this.http.put<void>(`/api/articulos/${id}/ubicaciones/${sucursalId}`, { ubicacionDeposito });
  }

  /** Solo ADMINISTRADOR: lo decide la API con el rol de la sesión. */
  /** D-S7-19: el código va en la consulta (hay códigos con «/») porque un proveedor puede tener varios. */
  retirarCodigo(id: number, proveedorId: number, codigo: string): Observable<void> {
    return this.http.delete<void>(`/api/articulos/${id}/codigos/${proveedorId}`, { params: { codigo } });
  }

  /** 014 · `confirmacion` es el código interno reescrito (CA-004): lo compara la API. */
  darDeBaja(id: number, motivo: string, confirmacion: string): Observable<void> {
    return this.http.post<void>(`/api/articulos/${id}/baja`, { motivo, confirmacion });
  }

  reactivar(id: number): Observable<void> {
    return this.http.post<void>(`/api/articulos/${id}/reactivacion`, null);
  }

  /**
   * Solo activos: a un proveedor inactivo no se le registran compras. La primera página (#147).
   * HU-FCO-06 CA-001: por código o nombre, sin CUIT.
   */
  proveedores(texto: string): Observable<ProveedorResumen[]> {
    const params = new HttpParams().set('texto', texto).set('incluirInactivos', false).set('porCuit', false);
    return this.http.get<{ items: ProveedorResumen[] }>('/api/proveedores', { params }).pipe(map(p => p.items));
  }

  /** Un proveedor por su Id, activo o dado de baja (GET /api/proveedores/{id}). */
  proveedor(id: number): Observable<ProveedorResumen> {
    return this.http.get<ProveedorResumen>(`/api/proveedores/${id}`);
  }

  terceros(base: BaseTerceros, texto: string, incluirInactivos: boolean, pagina: number, tamanoPagina: number) {
    const params = new HttpParams().set('texto', texto).set('incluirInactivos', incluirInactivos)
      .set('pagina', pagina).set('tamanoPagina', tamanoPagina);
    return this.http.get<Pagina<TerceroResumen>>(`/api/${base}`, { params });
  }

  fichaTercero(base: BaseTerceros, id: number): Observable<FichaTercero> {
    return this.http.get<FichaTercero>(`/api/${base}/${id}`);
  }

  crearTercero(base: BaseTerceros, alta: Record<string, unknown>): Observable<unknown> {
    return this.http.post(`/api/${base}`, alta);
  }

  modificarTercero(base: BaseTerceros, id: number, cambios: Record<string, unknown>): Observable<void> {
    return this.http.put<void>(`/api/${base}/${id}`, cambios);
  }

  darDeBajaTercero(base: BaseTerceros, id: number, baja: Record<string, string>): Observable<void> {
    return this.http.post<void>(`/api/${base}/${id}/baja`, baja);
  }

  reactivarTercero(base: BaseTerceros, id: number): Observable<void> {
    return this.http.post<void>(`/api/${base}/${id}/reactivacion`, null);
  }

  /** HU-FVE-01 (021): la API calcula el total con la misma regla que la pantalla y lo devuelve. */
  registrarFacturaVenta(factura: FacturaVentaNueva): Observable<{ id: number; total: number }> {
    return this.http.post<{ id: number; total: number }>('/api/facturas-venta', factura);
  }

  /** HU-STK-03 CA-003 (019): lo que hay en la salida para una línea y quién tiene el faltante. Nunca bloquea. */
  disponibilidad(articuloId: number, sucursalId: number, cantidad: number): Observable<DisponibilidadVenta> {
    const params = new HttpParams().set('articuloId', articuloId).set('sucursalId', sucursalId).set('cantidad', cantidad);
    return this.http.get<DisponibilidadVenta>('/api/stock/disponibilidad', { params });
  }

  /** HU-STK-04 (020): resta en el origen y suma en el destino; 400 con la diferencia si el origen no alcanza. */
  registrarTransferencia(transferencia: TransferenciaNueva): Observable<{ id: number }> {
    return this.http.post<{ id: number }>('/api/stock/transferencias', transferencia);
  }

  /** HU-FVE-02 (022): solo viajan los criterios que tienen valor. */
  facturasVenta(filtro: FiltroFacturasVenta, pagina: number, tamanoPagina: number): Observable<Pagina<FacturaVentaResumen>> {
    let params = new HttpParams().set('pagina', pagina).set('tamanoPagina', tamanoPagina);
    for (const [clave, valor] of Object.entries(filtro))
      if (valor !== null && valor !== undefined && String(valor).trim() !== '') params = params.set(clave, String(valor).trim());
    return this.http.get<Pagina<FacturaVentaResumen>>('/api/facturas-venta', { params });
  }

  facturaVenta(id: number): Observable<FacturaVentaDetalle> {
    return this.http.get<FacturaVentaDetalle>(`/api/facturas-venta/${id}`);
  }

  /** HU-FVE-03 (023): salida, OC y móvil. */
  modificarFacturaVenta(id: number, cambios: ModificacionFacturaVenta): Observable<void> {
    return this.http.put<void>(`/api/facturas-venta/${id}`, cambios);
  }

  /** HU-FVE-04 (024): solo ADMINISTRADOR (P8-04); devuelve el stock a la salida. */
  anularFacturaVenta(id: number, anulacion: { motivo: string }): Observable<void> {
    return this.http.post<void>(`/api/facturas-venta/${id}/anulacion`, anulacion);
  }

  /** HU-FCO-02: solo viajan los criterios que tienen valor. */
  facturasCompra(filtro: FiltroFacturasCompra, pagina: number, tamanoPagina: number): Observable<Pagina<FacturaCompraResumen>> {
    let params = new HttpParams().set('pagina', pagina).set('tamanoPagina', tamanoPagina);
    for (const [clave, valor] of Object.entries(filtro))
      if (valor !== null && valor !== undefined && String(valor).trim() !== '') params = params.set(clave, String(valor).trim());
    return this.http.get<Pagina<FacturaCompraResumen>>('/api/facturas-compra', { params });
  }

  /** HU-FCO-04 (028): quien anula sale de la sesión y tiene que ser ADMINISTRADOR (D-S7-04). */
  anularFacturaCompra(id: number, anulacion: AnulacionFacturaCompra): Observable<void> {
    return this.http.post<void>(`/api/facturas-compra/${id}/anulacion`, anulacion);
  }

  /** HU-FCO-03 (027): solo ADMINISTRADOR. */
  destinoFacturaCompra(id: number): Observable<DestinoFacturaCompra> {
    return this.http.get<DestinoFacturaCompra>(`/api/facturas-compra/${id}/destino`);
  }

  corregirDestinoFacturaCompra(id: number, correccion: CorreccionDestino): Observable<void> {
    return this.http.put<void>(`/api/facturas-compra/${id}/destino`, correccion);
  }

  registrarFacturaCompra(factura: FacturaCompraNueva): Observable<{ id: number }> {
    return this.http.post<{ id: number }>('/api/facturas-compra', factura);
  }

  /** HU-FCO-05 (029): el PDF viaja como formulario, en el campo «archivo». */
  /** Con proveedorId, los códigos de las líneas se buscan en ese proveedor (uno elegido a mano). */
  interpretarFacturaPdf(archivo: File, proveedorId?: number): Observable<FacturaPdfInterpretada> {
    const formulario = new FormData();
    formulario.append('archivo', archivo);
    if (proveedorId !== undefined) formulario.append('proveedorId', String(proveedorId));
    return this.http.post<FacturaPdfInterpretada>('/api/facturas-compra/pdf', formulario);
  }

  /** 058 CA-001: las alícuotas de IVA habilitadas (configuración, D-S7-29). */
  alicuotasIva(): Observable<number[]> {
    return this.http.get<number[]>('/api/iva/alicuotas');
  }

  /** 058 CA-002: la alícuota por defecto del artículo. */
  cambiarAlicuotaIva(id: number, alicuotaIva: number): Observable<void> {
    return this.http.put<void>(`/api/articulos/${id}/alicuota-iva`, { alicuotaIva });
  }

  /** 058 CA-004: los totales de una factura registrada, con lo que guardó cada línea. */
  totalesFacturaCompra(id: number): Observable<TotalesFacturaCompra> {
    return this.http.get<TotalesFacturaCompra>(`/api/facturas-compra/${id}/totales`);
  }

  calcularFacturaCompra(factura: FacturaCompraNueva): Observable<TotalesFacturaCompra> {
    return this.http.post<TotalesFacturaCompra>('/api/facturas-compra/calculo', factura);
  }

  /** HU-FCO-07 (057): el usuario sale de la sesión; es siempre A, así que no viaja el tipo. */
  registrarNotaCreditoCompra(nota: NotaCreditoCompraNueva): Observable<{ id: number }> {
    return this.http.post<{ id: number }>('/api/notas-credito-compra', nota);
  }

  /** 057 CA-012: el listado de notas; solo viajan los criterios con valor. */
  notasCreditoCompra(filtro: FiltroNotasCreditoCompra, pagina: number, tamanoPagina: number): Observable<Pagina<NotaCreditoCompraResumen>> {
    let params = new HttpParams().set('pagina', pagina).set('tamanoPagina', tamanoPagina);
    for (const [clave, valor] of Object.entries(filtro))
      if (valor !== null && valor !== undefined && String(valor).trim() !== '') params = params.set(clave, String(valor).trim());
    return this.http.get<Pagina<NotaCreditoCompraResumen>>('/api/notas-credito-compra', { params });
  }

  /** 057 CA-012 (v1.3, D-S7-04): como la factura (028), con motivo; la anula un ADMINISTRADOR solo. */
  anularNotaCreditoCompra(id: number, anulacion: AnulacionFacturaCompra): Observable<void> {
    return this.http.post<void>(`/api/notas-credito-compra/${id}/anulacion`, anulacion);
  }

  /** 057 CA-010: el PDF viaja como formulario, en el campo «archivo». Nada se guarda. */
  interpretarNotaCreditoPdf(archivo: File): Observable<NotaCreditoPdfInterpretada> {
    const formulario = new FormData();
    formulario.append('archivo', archivo);
    return this.http.post<NotaCreditoPdfInterpretada>('/api/notas-credito-compra/pdf', formulario);
  }

  /** 057 CA-007: neto, IVA (058: discriminado por alícuota) y percepciones, sin guardar nada. */
  calcularNotaCreditoCompra(nota: NotaCreditoCompraNueva): Observable<TotalesNotaCreditoCompra> {
    return this.http.post<TotalesNotaCreditoCompra>('/api/notas-credito-compra/calculo', nota);
  }
}

/** HU-FCO-07 (057): un artículo devuelto; sale del stock de sucursalId (una sucursal o Reclamos). */
export interface LineaNotaCreditoCompra {
  articuloId: number;
  sucursalId: number;
  cantidad: number;
}

/** 057: el cuerpo de `POST /api/notas-credito-compra`. La bonificación va sin líneas. */
export interface NotaCreditoCompraNueva {
  proveedorId: number;
  numero: string;
  fechaEmision: string;
  clase: 'BONIFICACION' | 'DEVOLUCION';
  importeNeto: number;
  percepcionIva: number | null;
  percepcionIibb: number | null;
  percepcionMunicipal: number | null;
  percepcionGanancias: number | null;
  facturaIds: number[];
  lineas: LineaNotaCreditoCompra[];
  /** CA-010: se cargó desde el PDF del proveedor. */
  desdePdf?: boolean;
}

/** 057 CA-012: los criterios del listado; todos opcionales. */
export interface FiltroNotasCreditoCompra {
  proveedorId?: number | null;
  emisionDesde?: string;
  emisionHasta?: string;
}

/** 057 CA-012: una fila del listado; las anuladas vienen marcadas. */
export interface NotaCreditoCompraResumen {
  id: number;
  proveedorId: number;
  proveedor: string;
  numero: string;
  clase: 'BONIFICACION' | 'DEVOLUCION';
  fechaEmision: string;
  importeNeto: number;
  anulada: boolean;
}

/** 057 CA-010: lo que devuelve `POST /api/notas-credito-compra/pdf`. `paraRevisar` nombra lo que el PDF no afirmó. */
export interface NotaCreditoPdfInterpretada {
  proveedorId: number | null;
  numero: string | null;
  fechaEmision: string | null;
  clase: 'BONIFICACION' | 'DEVOLUCION' | null;
  importeNeto: number | null;
  facturaIds: number[];
  /** Los números de «Doc.Asoc.» que no son una factura activa del proveedor. */
  facturasSinEncontrar: string[];
  paraRevisar: string[];
}

export interface TotalesNotaCreditoCompra {
  neto: number;
  iva: number;
  percepciones: number;
  total: number;
  /** 058 CA-005 y CA-006 (D-S7-27): la devolución, con las de la factura; la bonificación, 21 %. */
  alicuotas?: IvaPorAlicuota[];
}

/** HU-FCO-04 (028): el cuerpo de `POST /api/facturas-compra/{id}/anulacion`. */
/** HU-FCO-03 (027): las líneas con su destino y las sucursales que pueden serlo (sin Reclamos). */
export interface DestinoFacturaCompra {
  id: number;
  numero: string;
  lineas: { articuloId: number; codigoInterno: string; nombre: string; sucursalId: number; cantidad: number }[];
  sucursales: { id: number; nombre: string }[];
}

/** 027: una de dos, toda la factura (`sucursalId`) o solo esas líneas. */
export type CorreccionDestino =
  | { sucursalId: number }
  | { lineas: { articuloId: number; sucursalId: number; nuevaSucursalId: number }[] };

export interface AnulacionFacturaCompra {
  motivo: string;
}

/** HU-FCO-02 (026): criterios de `GET /api/facturas-compra`; las fechas en ISO (aaaa-mm-dd). */
export interface FiltroFacturasCompra {
  proveedorId?: number | null;
  numero?: string;
  emisionDesde?: string;
  emisionHasta?: string;
  vencimientoDesde?: string;
  vencimientoHasta?: string;
}

export interface FacturaCompraResumen {
  id: number;
  proveedorId: number;
  proveedor: string;
  numero: string;
  tipoComprobante: string;
  fechaEmision: string;
  fechaVencimiento: string | null;
  anulada: boolean;
}

/** HU-FVE-01 (021): el cuerpo de `POST /api/facturas-venta`. Las fechas en ISO (aaaa-mm-dd). */
export interface FacturaVentaNueva {
  clienteId: number;
  numero: string;
  fecha: string;
  sucursalId: number;
  medioCobro: string;
  lineas: { articuloId: number; cantidad: number; precioUnitario: number }[];
  ordenCompra: string | null;
  movil: string | null;
  conComprobanteFiscal: boolean;
}

/** Los medios de cobro que acepta la API (dominio de `factura_venta.medio_cobro`). */
export const MEDIOS_DE_COBRO = ['EFECTIVO', 'TRANSFERENCIA', 'TARJETA DE DEBITO', 'TARJETA DE CREDITO', 'CUENTA CORRIENTE'] as const;

/** HU-STK-03 CA-003 (019): la respuesta de `GET /api/stock/disponibilidad`. */
export interface DisponibilidadVenta {
  articuloId: number;
  sucursalId: number;
  sucursal: string;
  cantidad: number;
  existencia: number;
  faltante: number;
  otrasQueCubren: { sucursalId: number; sucursal: string; existencia: number }[];
  aviso: string | null;
  cubre: boolean;
}

/** HU-FVE-02 (022): criterios de `GET /api/facturas-venta`; las fechas en ISO (aaaa-mm-dd). */
export interface FiltroFacturasVenta {
  clienteId?: number | null;
  numero?: string;
  desde?: string;
  hasta?: string;
}

/** HU-FVE-02 (022): una fila del listado; las anuladas vienen marcadas. */
export interface FacturaVentaResumen {
  id: number;
  clienteId: number;
  cliente: string;
  numero: string;
  fecha: string;
  sucursalId: number;
  sucursal: string;
  medioCobro: string;
  total: number;
  anulada: boolean;
}

/** HU-FVE-02 (022): la factura completa, con sus líneas y su anulación si la tiene. */
export interface FacturaVentaDetalle extends FacturaVentaResumen {
  ordenCompra: string | null;
  movil: string | null;
  conComprobanteFiscal: boolean;
  motivoAnulacion: string | null;
  fechaAnulacion: string | null;
  lineas: { articuloId: number; codigo: string; articulo: string; cantidad: number; precioUnitario: number; subtotal: number }[];
}

/** HU-FVE-03 (023): solo la salida, la OC y el móvil. Una OC o un móvil vacíos se borran. */
export interface ModificacionFacturaVenta {
  sucursalId: number;
  ordenCompra: string;
  movil: string;
}

/** HU-STK-04 (020): el cuerpo de `POST /api/stock/transferencias`. */
export interface TransferenciaNueva {
  sucursalOrigenId: number;
  sucursalDestinoId: number;
  lineas: { articuloId: number; cantidad: number }[];
  observaciones: string | null;
}

/** El detalle de un ProblemDetails, o un texto genérico según el código. */
export function mensajeDeError(error: unknown): string {
  if (!(error instanceof HttpErrorResponse)) return 'Error inesperado.';
  const cuerpo = error.error;
  if (cuerpo?.detail) return cuerpo.detail;
  // Las claves «$…» son de la lectura del JSON: su mensaje es técnico y en inglés (HU-UI-13 CA-001).
  if (cuerpo?.errors && Object.keys(cuerpo.errors).some(c => c.startsWith('$')))
    return 'Algún dato no tiene el formato correcto. Revisalo y probá de nuevo.';
  if (cuerpo?.errors) return Object.values(cuerpo.errors as Record<string, string[]>).flat().join(' ');
  switch (error.status) {
    case 0: case 502: case 503: case 504: return 'No hay conexión con el servidor. Probá de nuevo.';
    case 401: return 'La sesión no es válida o venció. Volvé a entrar.';
    case 403: return 'Tu rol no tiene permiso para esta operación.';
    case 404: return 'No existe.';
    default: return error.status >= 500
      ? 'El servidor no pudo completar la operación. Probá de nuevo.'
      : `Error ${error.status}.`;
  }
}
