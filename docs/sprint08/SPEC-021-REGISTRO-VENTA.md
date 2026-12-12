# SPEC · 021 · HU-FVE-01 · registro de factura de venta (backend)

12/12/2026. Proforma: `docs/historias/021-HU-FVE-01.md` (v1.0). Issue #28. La pantalla es la 048 (#50): este PR es
solo la API. Las reglas provisorias salen de la D-S8-03 (`docs/sprint08/ESTADO.md`).

## Objetivo

Que un vendedor registre una factura de venta a un cliente con sus líneas, que quede ACTIVA y que el stock de la
ubicación de salida baje en la misma operación.

## Endpoint

`POST /api/facturas-venta` · roles ADMINISTRADOR y OPERADOR (alta de datos comunes). El usuario sale de la sesión.

```json
{
  "clienteId": 12, "numero": "0003-00001234", "fecha": "2026-12-12", "sucursalId": 1,
  "medioCobro": "EFECTIVO", "ordenCompra": null, "movil": null, "conComprobanteFiscal": true,
  "lineas": [ { "articuloId": 7, "cantidad": 2, "precioUnitario": 1500.00 } ]
}
```

- **201** `{ "id": 41, "total": 3000.00 }`.
- **400** datos inválidos (abajo). **401** sin sesión. **409** número repetido entre las activas.

## Reglas

| # | Regla | Origen |
|---|---|---|
| R1 | El cliente existe y está activo. | Precondición, CA-001 |
| R2 | Al menos una línea. | CA-002 |
| R3 | El número (a mano, D-S8-03 / P8-03) no se repite entre las facturas ACTIVAS: se informa la factura con la que choca (Id, número, fecha). Ante dos altas simultáneas decide `ux_factura_venta_numero_activa` → 409 por el manejador global. | CA-003 |
| R4 | Un artículo inexistente o dado de baja se rechaza. | CA-004 (la pantalla no lo ofrece; la API igual lo rechaza) |
| R5 | El total es la suma de cantidad × precio de cada línea, redondeada a centavos por línea. No se recibe: se calcula y se devuelve. | CA-005 |
| R6 | El stock de la sucursal de salida baja la cantidad de cada línea, en la misma transacción; puede quedar negativo; si no había fila de stock, se crea en negativo. | CA-001 y 019 CA-001/CA-002 |
| R7 | La sucursal de salida existe y no es el depósito Reclamos. | 019 CA-005 (la falta de ubicación la cubre el 400 del cuerpo) |
| R8 | `medioCobro` obligatorio, uno de EFECTIVO, TRANSFERENCIA, TARJETA DE DEBITO, TARJETA DE CREDITO, CUENTA CORRIENTE (CHECK del 07). | D-S5-01 |
| R9 | La fecha no puede ser posterior a hoy (Argentina, UTC-3), como la compra. | Decisión técnica (D-S7-13) |
| R10 | Un artículo aparece una sola vez: es la clave de `factura_venta_detalle`. Repetido → 400 que lo nombra. | Esquema |
| R11 | Cantidad > 0 con hasta 3 decimales y 9 enteros; precio ≥ 0 con hasta 2 decimales y 12 enteros; número hasta 30; orden de compra y móvil hasta 40. Lo que no entra en la columna es 400, no 500. | Esquema |
| R12 | El precio llega de la pantalla (propuesto desde la modalidad, editable): la API no lo recalcula. Sin descuentos por línea. | D-S8-03 / P8-01 |

## Pruebas

- Caso de uso con Moq: R1 a R5 y R7 a R12, y que no se llama al repositorio cuando algo falla.
- PostgreSQL real (contexto nuevo al releer): la factura, el detalle y el stock (con y sin fila previa, negativo);
  atomicidad (si falla la segunda línea no queda nada); el índice de número activo (dos altas, una entra).
- HTTP: 201 con el total; 409 por número repetido; 401 sin sesión.

## Criterios de aceptación → pruebas

| CA | Se cubre con |
|---|---|
| CA-001 | PostgreSQL: factura ACTIVA + stock descontado |
| CA-002 | Moq: sin líneas → 400 |
| CA-003 | Moq: choque informado; PostgreSQL/HTTP: 409 |
| CA-004 | Moq: artículo de baja → 400 |
| CA-005 | Moq: total calculado; HTTP: total devuelto |

## Fuera

Pantalla (048), aviso de la otra sucursal (019 CA-003), consulta (022), modificación (023) y anulación (024).
