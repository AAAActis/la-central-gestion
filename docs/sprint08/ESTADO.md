# ESTADO · Sprint 8

**Entregable (12/12/2026):** al cerrar este sprint, una persona puede entrar al sistema y registrar, consultar,
corregir y anular una factura de venta con su descuento de stock, transferir stock entre Fragueiro y San Vicente, y
cargar artículos con su código original y su marca, sobre `lacentral_demo`.

Abierto el 12/12/2026 (borrador: el orden de las HU y las compuertas esperan el OK del equipo). Fechas
**estimadas**: 28/12/2026 → 15/01/2027 (`docs/PLAN-SPRINTS-6-7-8.md`). El Sprint 7 **todavía no está cerrado**:
falta el recorrido DoD 10 (Javi con Sergio). Si ese recorrido encuentra algo roto, va antes que todo lo de acá.

---

## Tablero · milestone «Sprint 8»

| Issue | HU | SP | Espera | Estado |
|---|---|---|---|---|
| #28 | 021 · HU-FVE-01 · registro de factura de venta (pide `medio_cobro`, D-S5-01) | 8 | P8-01, P8-03 (provisorias) | **API lista** en `feature/021-registro-factura-venta` (`POST /api/facturas-venta`): suite 1264/1264 sobre `a4829b0`, verificador-tdd APTO, auditor-persistencia APTO. PR sin abrir. La pantalla va en la 048 |
| #26 | 019 · HU-STK-03 · descuento de stock por factura de venta | 5 | 021 | CA-001, 002, 004 y 005 entran con la 021 (#245). CA-003: `GET /api/stock/disponibilidad` en `feature/019-disponibilidad-otra-sucursal`, apilada sobre el #245; suite 1289/1289 sobre `96d8eac`, verificador-tdd APTO (ronda 2), auditor APTO |
| #29 | 022 · HU-FVE-02 · consulta de facturas de venta | 3 | 021 | PR apilado sobre el #248 (`GET /api/facturas-venta` y `/{id}`) |
| #31 | 024 · HU-FVE-04 · anulación | 5 | 021, P8-04 | PR apilado sobre el #247 (P8-04 provisoria: solo ADMINISTRADOR) |
| #30 | 023 · HU-FVE-03 · modificación acotada | 2 | 021, P8-02 | PR apilado sobre el #250 (`PUT /api/facturas-venta/{id}`: salida, OC y móvil; P8-02 provisoria) |
| #50 | 048 · HU-UI-10 · pantallas de facturas (venta; CA-005 también compra) | 5 | 021, 024 | Partida en dos PR. **048a** (carga, CA-001 a CA-004) lista en `feature/048-pantalla-factura-venta`: frontend 547/547 sobre `b5389a7`, verificador-tdd APTO en la ronda 2 (auditor no aplica: solo frontend). PR apilado sobre el #251. **048b** (ventas registradas: consulta, detalle, modificación, anulación; CA-005 en venta y compra) lista en `feature/048b-ventas-registradas`: frontend 584/584 sobre `7ea5970`, verificador-tdd APTO en la ronda 3. PR apilado sobre el de la 048a. **048 completa del lado del código; falta el recorrido manual** |
| #27 | 020 · HU-STK-04 · transferencia entre ubicaciones | 8 | P8-05 (provisoria) | `POST /api/stock/transferencias` en `feature/020-transferencia-sucursales`, apilada sobre el #246; suite 1320/1320 sobre `cf74f81`, verificador-tdd APTO (ronda 2), auditor APTO |
| #49 | 047 · HU-UI-09 · pantalla de stock y transferencias | 3 | 020 | Pantalla «Transferencia de stock» en `feature/047-pantalla-stock`: frontend 609/609 sobre `2b5a1d1`, verificador-tdd APTO en la ronda 2 (auditor no aplica). PR apilado sobre el #253. Falta el recorrido manual |
| #47 | 046 · HU-UI-08 · pantalla de artículos (existe) | 5 | **C4** | Pendiente |
| #41 | 040 · HU-UI-02 · inicio de sesión (existe; CA sin verificar) | 2 | — | Pendiente |
| #53 | 051 · HU-UI-13 · manejo global de errores y avisos | 2 | — | Pendiente |
| #54 | 052 · HU-UI-14 · documentación del frontend | 5 | Todo lo demás | Pendiente (va al final) |
| #15 | 012 · HU-ART-02 · CA2, CA4 y CA5 sin test desde el Sprint 3 | — | — | Pendiente |

**53 SP** + ítems sin SP. Contra unos 34 por sprint: **el sprint se estira, no se recorta** (D-PL-01).

## Lo que ya existe en el esquema (verificado en `backend/db/`, 12/12/2026)

- `stock` (artículo × sucursal, `cantidad` NUMERIC(12,3), **admite negativos**, comentario «HU-STK-03»), con
  `ubicacion_deposito` (07/08) y `minimo` (07).
- `transferencia` + `transferencia_detalle`: CHECK origen ≠ destino (020 CA-003) y cantidad > 0. Sin columnas
  de anulación: cuadra con la 020 CA-005 (no se edita ni se borra; se corrige con una inversa).
- `factura_venta`: `numero` VARCHAR(30), `fecha`, `sucursal_id` (ubicación de salida, una por factura), `estado`
  ACTIVA/ANULADA con `fv_anulacion_coherente`, índice único parcial `ux_factura_venta_numero_activa` (021 CA-003 y
  024 CA-003), `medio_cobro` NOT NULL con dominio (script 07, B.3).
- `factura_venta_detalle`: PK (`factura_venta_id`, `articulo_id`) → **un artículo una sola vez por factura**;
  cantidad > 0, precio ≥ 0. Sin total guardado (021 CA-005: se calcula).
- Sin código de venta todavía: no hay caso de uso, repositorio ni pantalla de ventas ni de stock.

**Cambio de esquema del sprint (uno solo):** el script **19**. Hoy solo lo necesita C4 (código original y marca).
Si P8-01 a P8-04 piden columnas en `factura_venta` (por ejemplo, la modalidad de la línea), van en el mismo 19.

## Compuertas · cada una bloquea solo las HU de su fila

| Compuerta | Bloquea | Estado |
|---|---|---|
| **C4** · código original y marca | 046; reabre la 011 y la 013 | **Cerrada el 12/12/2026 por la D-S8-01 (opción A).** Antes: Sergio ya respondió (19/10/2026 y D-S6-06, 11/11): original = clave normalizada, lo corrige cualquier empleado, la marca distingue dos artículos con el mismo original y sale del proveedor; el original «se obtiene del código de barras». Falta que el equipo decida si lo adopta: contradice el código generado (`LC-000123`) y el «solo ADMINISTRADOR cambia el código». Ver «Propuesta C4» |
| P8-01 · precio de venta | 021, 048 | **Provisoria (D-S8-03):** supuesto abajo; falta Sergio |
| P8-02 · cambiar la ubicación de salida mueve stock | 023 | **Provisoria (D-S8-03):** sí |
| P8-03 · número de factura de venta | 021 | **Provisoria (D-S8-03):** a mano |
| P8-04 · quién anula una venta | 024 | **Provisoria (D-S8-03):** un ADMINISTRADOR con motivo |
| P8-05 · transferencia sin negativo en origen | 020 | **Provisoria (D-S8-03):** sin negativo |

## Orden propuesto (para el OK del equipo)

1. **Decidir C4 y responder P8-01 a P8-05** (en paralelo con el recorrido del 7). Sin esto, no se escribe el 19.
2. **021 → 019** (venta). La 021 registra la factura y descuenta stock (su CA-001 = 019 CA-001); la 019 suma las
   reglas del stock: negativo permitido, aviso de la otra sucursal, sin ubicación bloquea. Una HU por PR.
3. **020** (transferencia), en paralelo con el paso 2: no comparte código con la venta, solo la tabla `stock`.
4. **024** (anulación: devuelve stock, atómica, CA-005) → **022** (consulta) → **023** (modificación).
5. **048** (pantallas de facturas de venta; su CA-005 también para la anulación de compra) y **047** (stock y
   transferencias).
6. **Script 19 + 046** cuando C4 esté decidida.
7. **040, 051 y #15 (012)** cuando haya un hueco: chicas e independientes.
8. **052** (documentación del frontend) al final, con todas las pantallas hechas.

## Decisiones

| # | Decisión | Quién | Impacto |
|---|---|---|---|
| D-S8-01 | **C4, opción A:** el artículo suma `codigo_original` y `marca` (script 19), buscables y editables por ADMINISTRADOR y OPERADOR. El código interno generado (`LC-000123`) y su regla («solo ADMINISTRADOR lo cambia») no cambian. La 011 y la 013 no se reabren. La carga de los 2644 originales desde el código de barras queda fuera (riesgo R2). | Santi, 12/12/2026 | 046, script 19 |
| D-S8-02 | **Orden de las HU aprobado** tal como está en «Orden propuesto». | Santi, 12/12/2026 | Todo el sprint |
| D-S8-03 | **Provisorias (P8-01 a P8-05), revisables al final del Sprint 8:** se toman las propuestas de abajo y, para la P8-01, el supuesto. Si al final cambian, se ajusta el código en ese momento. | Santi, 12/12/2026 | 020, 021, 023, 024, 048 |

## Preguntas · 12/12/2026

- **P8-01 · para Sergio · precio de venta.** Al cargar una línea, ¿el precio sale de la modalidad (Lista, Efectivo =
  Lista − 10 %, L2) según cómo paga el cliente, y se puede cambiar a mano en la factura? ¿Hay descuentos por línea en
  la venta? Hoy `factura_venta_detalle` guarda solo `precio_unitario`. **Supuesto provisorio (D-S8-03):** la pantalla propone el
  precio de la modalidad que corresponde al medio de cobro (EFECTIVO y TRANSFERENCIA → EfectivoTransferencia; el resto →
  Lista), el vendedor lo puede cambiar en la línea, y la API guarda el `precio_unitario` que llega (≥ 0). Sin descuentos
  por línea: no hay columna y no se agrega.
- **P8-02 · para el equipo · 023 CA-001.** Si se cambia la ubicación de salida de una factura ya registrada, ¿se
  mueve el stock (vuelve a la vieja y se descuenta de la nueva)? **Propuesta:** sí, en la misma transacción; si no,
  el stock queda mal en las dos sucursales.
- **P8-03 · para Sergio · número.** ¿El número de factura de venta lo copia el vendedor del comprobante fiscal
  (emitido en otro sistema, la 021 no emite ante ARCA) o lo genera La Central? **Propuesta:** se carga a mano, que
  es lo que suponen la 021 CA-003 y la 024 CA-003.
- **P8-04 · para el equipo · 024.** ¿Quién anula una venta? **Propuesta:** como la compra (D-S7-04), un
  ADMINISTRADOR con motivo obligatorio, y queda quién anuló (`usuario_anulacion_id` ya existe).
- **P8-05 · para el equipo · 020.** Confirmar que la transferencia **no** admite negativo en el origen (020, nota),
  a diferencia de la venta.

## Propuesta C4 (para el equipo)

- **Opción A (recomendada):** sumar `codigo_original` y `marca` al artículo (script 19), buscables, editables por
  ADMINISTRADOR y OPERADOR, **sin** cambiar el código interno generado ni su regla. Lo que pide Sergio (buscar y
  distinguir por original y marca) queda cubierto sin rehacer la 011 y la 013. La carga de los 2644 originales
  desde el código de barras es otro trabajo (riesgo R2).
- **Opción B:** adoptar todo: el original pasa a ser la clave del artículo, lo corrige cualquiera. Reabre la 011 y
  la 013 y cambia la regla de permisos de `CLAUDE.md`; no entra en 5 SP.

## PRÓXIMA SESIÓN

- 12/12 · ESTADO abierto en borrador (rama `docs/sprint08-apertura`, sin push). C4 cerrada (D-S8-01, opción A). Orden aprobado (D-S8-02); P8-01 a P8-05
  provisorias (D-S8-03), se revisan al final del sprint.
- 12/12 · 021 (API) lista en `feature/021-registro-factura-venta`, sobre esta misma rama de docs: falta abrir el PR contra
  `develop` (lo pide Santi). PR #245 abierto.
- 12/12 · 019 (CA-003, disponibilidad) lista; PR apilado sobre el #245 (#246).
- 12/12 · 020 (transferencia) lista; PR apilado sobre el #246. Sigue la 024.
- 13/12 · 024 (anulación de venta) lista; PR apilado sobre el #247. CA-004 «modificarla» queda para la 023. Sigue la 022.
- 13/12 · 022 (consulta) lista; PR apilado sobre el #248. Sigue la 023.
- 13/12 · 023 (modificación) lista; PR apilado sobre el #250. Supuesto para el equipo: solo salida, OC y móvil se corrigen. Las ventas (021, 019, 020, 024, 022, 023) quedan del lado API; sigue la 048 (pantallas de facturas).
- 13/12 · 048a (pantalla de carga de la factura de venta) lista; PR apilado sobre el #251. Sigue la 048b (ventas registradas).
- 13/12 · 048b (ventas registradas y CA-005) lista; PR apilado sobre el de la 048a. Sigue la 047 (pantallas de stock y transferencias).
- 13/12 · 047 (transferencia de stock) lista; PR apilado sobre el #253. Sigue el script 19 + 046 (C4 opción A: código original y marca en el artículo).
