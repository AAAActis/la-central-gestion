# Plan de los sprints 6, 7 y 8

Aprobado por Santi el 09/11/2026. Todo lo que queda abierto entra en estos tres sprints: no se
recorta funcionalidad y no hay trabajo futuro. El tablero (milestones de GitHub), el índice de
historias (`docs/historias/INDICE.md`) y el `ESTADO.md` de cada sprint dicen lo mismo que este
archivo; si uno cambia, los otros cambian en el mismo push.

## Reglas del reparto

1. **Cada sprint entrega features completas, nunca dos a medias** (regla en `CLAUDE.md`, junto a
   la §1).
2. Las áreas grandes se llevan un sprint cada una; las chicas se agrupan, todas terminadas.
3. Una feature nunca se parte entre dos sprints.
4. **El sprint cierra por entregable, no por fecha.** Las fechas son **estimaciones** de tres
   semanas. El proyecto termina a fines de enero de 2027.

## Los tres sprints

| Sprint | Fechas **estimadas** | Contenido | SP |
|---|---|---|---|
| 6 | 16/11/2026 → 04/12/2026 | Factura de compra: carga con la mecánica del negocio, a mano o desde el PDF | 34 |
| 7 | 07/12/2026 → 25/12/2026 | Comparador completo (scrapes, vinculación de catálogos y comparación) + lo que falta de factura de compra | 59 (eran 67: la 028 y la 026 ya están, 17/11/2026; la 027 pasa de 2 a 5 SP, 29/11/2026) |
| 8 | 28/12/2026 → 15/01/2027 | Factura de venta + stock + UI y artículos | 53 + ítems sin SP |

**Total: 167 SP** con SP conocidos o estimados (141 hasta el 12/11; la 056 suma 13 estimados, D-PL-04; la 057 suma 13 estimados, D-PL-06; D-PL-05 intercambia 21 SP entre el 6 y el 7 y el total no cambia; 11 de esos 167 —la 028 y la 026— ya se entregaron el 16/11, por eso el Sprint 7 queda en 56), contra unos 34 SP por sprint de dos semanas (velocidad del
Sprint 3: 3,4 SP/día con tres personas). El Sprint 5 entregó unos 19. Por eso se estiran a tres
semanas en lugar de recortar (decisión D-PL-01).

### Sprint 6 · factura de compra · 47 SP

**Entregable:** al cerrar este sprint, una persona puede entrar al sistema y cargar una factura de
compra con la mecánica del negocio, a mano o desde el PDF del proveedor, sobre `lacentral_demo`.
La mecánica es la de la 056: proveedor y artículos por código o nombre (Enter sobre el código
exacto selecciona, sin ceros a la izquierda), tipo de comprobante propuesto desde el proveedor y
siempre editable, 99 precargado en el B, 21 % de IVA en el A, fechas de emisión, vencimiento e
imputación, precio editable y hasta tres descuentos por línea, sucursal heredada de la cabecera, y
el total final con percepciones e IVA antes de confirmar.

| Issue | HU | SP | Área |
|---|---|---|---|
| #163 | 056 · HU-FCO-06 · carga de factura de compra con la mecánica del negocio | 13 | Compra |
| #13 | 029 · HU-FCO-05 · carga de factura desde PDF | 13 | PDF |
| #51 | 049 · HU-UI-11 · pantalla de carga desde PDF | 8 | PDF |
| #182 | 057 · HU-FCO-07 · registro de nota de crédito de proveedor | 13 | Compra |

**47 SP** (13 + 13 + 8 + 13). Los 13 de la 056 y los de la 057 son estimación (proformas del
13/11 y del 18/11/2026). La 057 entró el 18/11/2026 (D-PL-06, aprobada por el equipo), como última HU: el sprint se estira, no se recorta.

- **La 056 es alcance nuevo sobre la 025 (HU-FCO-01), ya entregada y aceptada**: va como historia
  propia, con sus criterios (`docs/historias/056-HU-FCO-06.md`), no parcheada sobre la 025.
- **El PDF va después de la 056**, contra el esquema de factura de compra ya rehecho: una sola
  vez. El cotejo de códigos del CA-004 de la 029 se hace contra los códigos por proveedor que ya
  existen (HU-ART-01). La tabla de vinculación aprendida (C2) pasa al Sprint 7 con el
  comparador: si al escribir el cotejo hace falta, lo decide el equipo.
- El cambio de esquema del Sprint 6 es el de la 056 (scripts 09 y 10) y el de la 057 (script 11,
  D-PL-06). C2 y C1 se van con el comparador.

### Sprint 7 · comparador completo + lo que falta de compra · 59 SP

**Entregable:** al cerrar este sprint, una persona puede entrar al sistema, incorporar el
catálogo de un proveedor desde su scrape, vincular sus renglones con los artículos propios a
partir de las propuestas del sistema, buscar un repuesto y ver los precios de todos sus
proveedores ordenados (consultados en vivo, o el último conocido con su fecha), alternar entre
la vista de compra y la de venta, abrir el sitio del proveedor, y consultar, corregir y anular
facturas de compra, sobre `lacentral_demo`.

| Issue | HU | SP | Área |
|---|---|---|---|
| #128 | 055 · HU-CMP-08 · catálogo de un proveedor (a reescribir: desde el scrape, D-S6-01) | 5 | Comparador · vinculación |
| #126 | 053 · HU-CMP-06 · candidatos por aproximación entre catálogos | 8 | Comparador · vinculación |
| #127 | 054 · HU-CMP-07 · vinculación manual con aprendizaje | 8 | Comparador · vinculación |
| #16 | 030 · HU-CMP-01 · búsqueda comparativa por nombre | 5 | Comparador |
| #18 | 031 · HU-CMP-02 · consulta en vivo a los sitios de proveedores | 13 | Comparador |
| #19 | 032 · HU-CMP-03 · vista Compra | 3 | Comparador |
| #20 | 033 · HU-CMP-04 · vista Venta | 3 | Comparador |
| #35 | 034 · HU-CMP-05 · redirección al sitio del proveedor | 1 | Comparador |
| #52 | 050 · HU-UI-12 · pantalla del comparador | 8 | Comparador |
| ~~#33~~ | ~~026 · HU-FCO-02 · consulta de facturas de compra~~ · **hecha:** PR #174, mergeado 16/11/2026 | ~~3~~ | Compra |
| #34 | 027 · HU-FCO-03 · modificación acotada de factura de compra | 5 (eran 2; reestimada el 29/11/2026, D-S7-26) | Compra |
| ~~#9~~ | ~~028 · HU-FCO-04 · anulación de factura de compra~~ · **construida:** PR #173 y #175, mergeados 16/11/2026 (queda la interpretación del CA-002 para Sergio) | ~~8~~ | Compra |

**59 SP** (5 + 8 + 8 + 5 + 13 + 3 + 3 + 1 + 8 + 5; la 027 pasó de 2 a 5 el 29/11/2026, D-S7-26: el sprint se estira, no se recorta). Eran 67: la 028 (8) y la 026 (3) se construyeron
adelantadas el 14/11 y se mergearon el 16/11/2026, así que salen de la cuenta (17/11/2026). La 026 sale
por la misma razón que la 028: ya está hecha.

- **La 050 no se parte:** su CA-002 y su CA-003 necesitan la 031.
- **La 031 entra completa**, no como prueba de concepto (D-PL-02). Armar los scrapes de cada sitio
  lo hacen a mano Javi, Lauti y Santi en paralelo, **fuera del conteo de SP**.
- **La vinculación (053, 054, 055) viene del Sprint 6 (D-PL-05):** necesita filas de catálogo, y
  la única fuente son los scrapes de la 031. La pantalla de vinculación entra en las proformas de
  la 053 y la 054 (C5); sus 16 SP son estimación hasta que existan.
- La 028 cierra el CA-003 de la 016 (#23) y cubre el CA-004 con la misma interpretación pendiente
  que su CA-002 (17/11/2026). Destraba la 048 para el Sprint 8.

### Sprint 8 · venta + stock + UI y artículos · 53 SP + ítems sin SP

**Entregable:** al cerrar este sprint, una persona puede entrar al sistema, registrar, consultar,
corregir y anular una factura de venta con su descuento de stock, transferir stock entre
sucursales, y cargar artículos con su código original y su marca, sobre `lacentral_demo`.

| Issue | HU | SP | Área |
|---|---|---|---|
| #26 | 019 · HU-STK-03 · descuento de stock por factura de venta | 5 | Venta |
| #28 | 021 · HU-FVE-01 · registro de factura de venta (pide `medio_cobro`, D-S5-01) | 8 | Venta |
| #29 | 022 · HU-FVE-02 · consulta de facturas de venta | 3 | Venta |
| #30 | 023 · HU-FVE-03 · modificación acotada | 2 | Venta |
| #31 | 024 · HU-FVE-04 · anulación | 5 | Venta |
| #50 | 048 · HU-UI-10 · pantallas de facturas (venta y compra; CA-005 necesita la 024 y la 028) | 5 | Venta |
| #27 | 020 · HU-STK-04 · transferencia entre ubicaciones | 8 | Stock |
| #49 | 047 · HU-UI-09 · pantalla de stock y transferencias | 3 | Stock |
| #41 | 040 · HU-UI-02 · pantalla de inicio de sesión (existe; CA sin verificar) | 2 | UI |
| #47 | 046 · HU-UI-08 · pantalla de artículos (existe; espera C4) | 5 | UI y artículos |
| #53 | 051 · HU-UI-13 · manejo global de errores y avisos | 2 | UI |
| #54 | 052 · HU-UI-14 · documentación del frontend | 5 | UI |
| #15 | 012 · HU-ART-02 · CA2, CA4 y CA5 sin test desde el Sprint 3 | — | Artículos |

**Ítems sin SP**, que esperan una respuesta de Sergio (`docs/sprint05/PREGUNTAS-SERGIO.md`) o su
proforma: C4 (código original y marca, reabre la 011 y la 013; pregunta 5), precio «caso
especial» (HU sin escribir; pregunta 4), provincia en las
direcciones (D-S5-02; pregunta 7), validar la condición fiscal (pregunta 1), y el bug de la
compra que suma stock a un artículo dado de baja. Cada uno lleva SP cuando tenga su regla.
El CA-003 de la 014 (#160) salió de la lista el 12/11/2026: Sergio respondió el 11/11 que primero
se corrige la existencia y después se da de baja; el CA quedó anulado (014 v1.1) y la #160 cerrada
sin trabajo.

**Fuera del plan, por ser mantenimiento:** #137 (Deuda27) y lo que queda de la fase 2 visual.

## Compuertas

| Compuerta | Bloquea | Se cierra |
|---|---|---|
| **Pregunta 6 a Sergio** (de dónde sale «el archivo») | 055 | **Cerrada el 11/11/2026:** no hay archivo, la fuente son los scrapes (D-S6-01) |
| **Pregunta a Sergio** · qué entrega un scrape | 055 reescrita | Sprint 7, antes de la 055 |
| C2 · tabla `proveedor_articulo` y vinculaciones aprendidas | 055, 053, 054 | Sprint 7, al arrancar (D-PL-05) |
| Esquema de la 056 · tipo de comprobante habitual en `proveedor` (nullable, valor por defecto); tipo de comprobante y fecha de imputación en `factura_compra`; hasta tres descuentos por línea en `factura_compra_detalle` | 056; la 029 y la 049 lo usan | Sprint 6, al arrancar. Es el único cambio de esquema del Sprint 6 |
| C5 · escribir las proformas de la 053 y la 054 (con la pantalla de vinculación) | 053, 054 | Sprint 7, al arrancar (D-PL-05) |
| C6 · medición sobre 50 artículos | 053 | Sprint 7, con los primeros scrapes (D-PL-05) |
| C1 · modalidad L2 y retiro de Tarjeta3/6 | 032, 033 y el CA-004 de la 050 | Sprint 7, en el mismo cambio de esquema que C2 |
| C4 · código original y marca | 046; reabre la 011 y la 013 | Sprint 8, cuando Sergio responda |

Una HU no se empieza hasta que su compuerta esté cerrada, aunque esté en el milestone.

**Un cambio de esquema por sprint** (script en `backend/db/` + re-scaffold, nunca migraciones):
en el 6, el de la 056 y el de la 057 (D-PL-06); en el 7, C2 y C1 (D-PL-05).

## Decisiones

| # | Decisión | Fecha | Quién | Motivo |
|---|---|---|---|---|
| D-PL-01 | No se recorta nada: los sprints se estiran a tres semanas estimadas. | 09/11/2026 | Santi | El sprint cierra por entregable, no por fecha (§1 de `CLAUDE.md`). 141 SP contra unos 102. |
| D-PL-02 | **La 031 entra completa, no como prueba de concepto. Reemplaza la D16** (18/10/2026: «la ingesta automatizada es etapa 2, con un proveedor como prueba de concepto»). | 09/11/2026 | Santi | No queda trabajo futuro: todo lo abierto entra en los sprints 6, 7 y 8. Los scrapes los arman a mano Javi, Lauti y Santi en paralelo, fuera del conteo de SP. |
| D-PL-03 | La 050 no se parte; la pantalla de vinculación va en las proformas de la 053 y la 054. | 09/11/2026 | Santi | Todos los CA de la 050 son del comparador. |
| D-PL-04 | ~~La 056 (HU-FCO-06, rehecha de la carga de factura de compra) entra en el Sprint 6; la factura desde PDF (029 #13 y 049 #51) pasa al Sprint 7.~~ **Reemplazada por la D-PL-05 (13/11/2026).** | 12/11/2026 | Lauti | La rehecha aprovecha el cambio de esquema ya previsto en el Sprint 6; el PDF necesita ese esquema terminado y la tabla de vinculación, así que se construye después y una sola vez. |
| D-PL-05 | **El Sprint 6 pasa a ser factura de compra (056 + 029 + 049) y el comparador se va completo al Sprint 7 (053, 054 y 055 se suman al 7). Reemplaza la D-PL-04 (12/11/2026).** Los SP no cambian: es un intercambio de 21 SP (029 + 049 por 053 + 054 + 055). | 13/11/2026 | Santi | El entregable del Sprint 6 como estaba (vinculación de catálogos) no se puede demostrar: necesita filas de catálogo, y la única fuente son los scrapes, que están en el 7. |
| D-PL-06 | **La 057 (HU-FCO-07, nota de crédito de proveedor, #182, 13 SP estimados) entra en el Sprint 6, no en el 8 (D-S6-18).** El Sprint 6 pasa de 34 a 47 SP y se estira: cierra por entregable. Trae su propio cambio de esquema (script 11). **Aprobada por el equipo (Santi, Javi y Lauti) el 18/11/2026, como última HU del Sprint 6; tutor avisado; el Mandato pasa a v3.1.** | 18/11/2026 | Santi | Es parte de la factura de compra y no tiene que quedar colgada. |
