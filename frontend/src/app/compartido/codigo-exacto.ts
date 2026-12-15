/** Qué resultado elige el Enter de un buscador (HU-FCO-06 CA-002, CA-003 y CA-009). */

/** CA-003 de HU-FCO-06: los ceros a la izquierda no cuentan, igual que en la API de proveedores. */
export function exactoProveedor<T extends { codigo: string }>(proveedores: T[], texto: string): T | null {
  return unico(proveedores, texto, /^0+(?=.)/);
}

/** Como la API de clientes: los ceros a la izquierda solo se ignoran si el código es un número. */
export function exactoCliente<T extends { codigo: string }>(clientes: T[], texto: string): T | null {
  return unico(clientes, texto, /^0+(?=\d+$)/);
}

function unico<T extends { codigo: string }>(items: T[], texto: string, ceros: RegExp): T | null {
  const normalizar = (codigo: string) => codigo.trim().toUpperCase().replace(ceros, '');
  const buscado = normalizar(texto);
  const exactos = items.filter(i => normalizar(i.codigo) === buscado);
  return exactos.length === 1 ? exactos[0] : null;
}

/** CA-009: el artículo cuyo código interno es el texto. */
export function exactoArticulo<T extends { codigoInterno: string }>(articulos: T[], texto: string): T | null {
  const codigo = texto.trim().toUpperCase();
  return articulos.find(a => a.codigoInterno.trim().toUpperCase() === codigo) ?? null;
}
