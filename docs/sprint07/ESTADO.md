# ESTADO · Sprint 7

**Entregable (23/11/2026):** al cerrar este sprint, una persona puede entrar al sistema y comparar los precios de un
repuesto entre todos sus proveedores —a partir del catálogo que n8n incorpora desde cada scrape y de la vinculación de
sus renglones con los artículos propios—, en la vista de compra o de venta y con el sitio del proveedor a un clic, y
consultar, corregir y anular facturas de compra (anula un administrador, y el costo vuelve al de antes de la factura),
con el IVA discriminado por alícuota, sobre `lacentral_demo`.

Abierto el 23/11/2026. El Sprint 6 **todavía no está cerrado**: falta el detalle del recorrido DoD 10 (Javi con
Sergio). Si ese recorrido encontró algo roto, va antes que todo lo de acá.

---

## Reparto · 25/11/2026

Lo pidió Santi el 25/11/2026, para que cada uno (y su Claude) sepa qué es suyo.

**Santi (su Claude):**
- Script 13 (#202).
- Script 16 y vinculación: 053 (#126) y 054 (#127).
- Comparador: 030 (#16), 031 (#18, en lo que toca al sistema), 032 (#19), 033 (#20), 034 (#35) y 050 (#52).
- Compras: 026, 027 (#34), 028 (#9), 016 (#23) y #195.
- Scrapes y workflows de n8n: fuera del repo.

**Javi (su Claude):**
- Fix E2 (proveedor sin CUIT, ver D-S7-12).
- Fix F F.3 a F.5 (vencimiento por proveedor; usa las columnas del 14, #201).
- La 058 (#194, alícuotas, script 15), cuando Sergio conteste la P7-02.

**Regla:**
- Nadie toca lo del otro.
- `ESTADO` y bitácora: cada uno agrega sus bloques y nunca reescribe los del otro. Los conflictos se resuelven con merge, conservando los dos lados.
- Scripts: el 13 y el 16 son de Santi; el 14 y el 15, de Javi. Si uno necesita tocar una tabla del script del otro, avisa antes.

---

## Tablero · Sprint 7 (milestone «Sprint 7») · 23/11/2026

| Issue | HU | SP | Espera | Estado |
|---|---|---|---|---|
| #128 | 055 · HU-CMP-08 · incorporar al catálogo del proveedor el resultado de un scrape (proforma reescrita, v2.0) | 5 | C2 (script 12, Santi) | Script 12 (datos reales de Expoyer) y `CONTRATO-N8N.md`: 9 pruebas contra PostgreSQL, verificadores APTO. **#199 mergeado (`0633b3b`, 24/11).** El 12 en `lacentral_test` y `lacentral_demo`; `lacentral` con el bloque fish de Santi. Re-scaffold contra `public`: 0 diferencias de modelo |
| #126 | 053 · HU-CMP-06 · candidatos por aproximación entre catálogos | 8 | C2, C5, C6 | Sin proforma (C5) |
| #127 | 054 · HU-CMP-07 · vinculación manual con aprendizaje | 8 | C2, C5 y ~~el CA3 contra D2~~ (D-S7-06) | Sin proforma (C5). CA3 cerrado por la D-S7-06; esquema en el script 16 |
| #16 | 030 · HU-CMP-01 · búsqueda comparativa por nombre | 5 | C2 y filas de catálogo | Pendiente |
| #18 | 031 · HU-CMP-02 · consulta en vivo a los sitios de proveedores | 13 | C2 | Pendiente. Los workflows de n8n los arma Santi, fuera de SP (D-PL-02) |
| #19 | 032 · HU-CMP-03 · vista Compra | 3 | C1 | Pendiente |
| #20 | 033 · HU-CMP-04 · vista Venta | 3 | C1 | Pendiente |
| #35 | 034 · HU-CMP-05 · redirección al sitio del proveedor | 1 | — | Pendiente |
| #52 | 050 · HU-UI-12 · pantalla del comparador | 8 | 031; su CA-004, C1 | Pendiente. No se parte (D-PL-03) |
| #34 | 027 · HU-FCO-03 · modificación acotada de factura de compra | ~~2~~ **5** (reestimada el 29/11) | — | **Destrabada el 29/11** (P7-01 respondida, D-S7-26). PR #216 → develop, **APTO** (verificador ronda 5, auditor ronda 2), suite 992/992 sobre `0704d92` |
| #9 (y #23) | 028 · HU-FCO-04 CA-002 y 016 · HU-ART-06 CA-004 · costo al anular (D-S7-03) | 3 | Script 13 | 028 v1.2 y 016 v1.1. #9 y #23 siguen abiertas hasta este cambio |
| #195 | D-S7-04 · anulación con un administrador (028 CA-006 y CA-007, 057 CA-012) | 2 | Script 13 | 028 v1.2 y 057 v1.3 |
| #194 | 058 · HU-FCO-08 · IVA por alícuota en la factura de compra y la nota de crédito (D-S7-02) | 8 | Script 15 | 058a: PR #223 → develop, **APTO** (verificador ronda 3, auditor), suite 978/978 sobre `02d92f6`. 058b y 058c en curso. **El 15 va en `lacentral` antes del despliegue.** |

**69 SP** (los 56 del plan + 3 + 2 + 8). Contra unos 34 por sprint: **el sprint se estira, no se recorta** (§1 de
`CLAUDE.md`, D-PL-01). Los SP de la 053, la 054, la 058 y de los cambios de D-S7-03 y D-S7-04 son estimación.

## Compuertas · cada una bloquea solo las HU de su fila

| Compuerta | Bloquea | Estado |
|---|---|---|
| ~~Qué entrega un scrape~~ | 055 | **Cerrada el 23/11/2026 por la D-S7-01:** n8n escribe directo en la base |
| **C2** · catálogo de proveedores (script 12: `scrape_corrida`, `proveedor_articulo`, `proveedor_articulo_historial`, rol `lacentral_n8n`) | 055, 053, 054, 030, 031, 050 | Script escrito con los datos de Expoyer y ensayado; contrato en `docs/sprint07/CONTRATO-N8N.md`; **lo aplica Santi** (bitácora, «PARA SANTI · 23/11 · script 12») |
| C5 · proformas de la 053 y la 054 (con la pantalla de vinculación) | 053, 054 | Sin escribir. El CA3 de la 054 choca con la D2: lo decide el equipo antes |
| C6 · medición sobre 50 artículos | 053 | Con los primeros scrapes de Santi |
| ~~C1 · modalidad L2 y retiro de Tarjeta3/6~~ | 032, 033 y el CA-004 de la 050 | **Cerrada el 29/11/2026 por la D-S7-23:** la vista Venta usa la modalidad Lista, sin script. Antes: **Propuesta (para el equipo):** no va en el 12. El plan la ponía junto con C2, pero C2 destraba los scrapes y no tiene que esperar el cambio de modalidades, que además toca código de precios. Script propio cuando arranquen la 032 y la 033 |
| E13 · script 13 (costo previo por línea, D-S7-03; anulación sin doble certificación, D-S7-04) | #9, #23, #195 | Escrito y ensayado (25/11/2026) en `feature/s7-script-13`: `13: TODO OK.` en un esquema descartable de `lacentral_test` (borrado después), idempotente, con una guarda nueva (corta si hay facturas anuladas sin quién las anuló). 11 pruebas PostgreSQL (`Script13PostgreSqlTests`) que corren el archivo tal cual. **Lo aplica Santi** en test, demo y la real (con backup); el bloque fish está en `docs/sprint07/BITACORA.md`. Después: re-scaffold en PR aparte |
| E15 · script 15 (alícuotas, D-S7-02) | #194 | **Destrabada el 30/11 (P7-02, D-S7-27).** La escribe Santi (D-S7-28) |
| E14 · script 14 (vencimiento de facturas por proveedor, Fix F) | #197 | Mergeado a `develop` (`54569b8`, 25/11/2026), antes que el #200, que quedó con conflicto en la bitácora y se resolvió con merge (`4300cd5`). Aplicado por Santi (25/11) en `lacentral_test`, `lacentral_demo` y `lacentral`, con «14: TODO OK.» en las tres (backup de la real antes, en `~/dev/TESIS/backups/lacentral-antes-14.dump`). Re-scaffold en `chore/rescaffold-14` (`99d6320`): solo `VencimientoModo` y `VencimientoDias` en `Proveedor` y su configuración. Era el «12» del #197, renumerado el 24/11/2026 (decisión de Santi: el 12 es C2) |

**Por qué tres scripts (12, 13 y 15) y no uno:** (el 14 es el Fix F del #197, otro tema) el 12 solo crea tablas nuevas y destraba a Santi hoy; no espera a
nadie. El 13 junta dos cambios chicos y ya definidos sobre las tablas de la anulación (`factura_compra_detalle`,
`nota_credito_compra`), con un solo re-scaffold. El 15 (alícuotas) toca artículo, líneas, nota de crédito, lectores de
PDF y pantallas, y tiene una pregunta abierta sobre la nota de crédito: meterlo en el 13 frenaría lo que ya está
decidido. El número 06, reservado para C2 desde el Sprint 4, queda sin usar.

## Decisiones · 23/11/2026

| # | Decisión | Quién | Impacto |
|---|---|---|---|
| D-S7-01 | **Scrapes:** los arma el equipo en n8n, y n8n **escribe directo en la base**. Responde «qué entrega un scrape». | Equipo, 23/11/2026 | Cierra esa compuerta. C2 (script 12) da las tablas y un rol `lacentral_n8n` con permisos mínimos. La 055 se reescribe (v2.0). Los workflows de Expoyer, Autocor, Nafazio (Fazio) y ETMAN los arma Santi |
| D-S7-02 | **IVA por alícuota** (cierra C7-01, entra): 21 % y 10,5 % son tipos de alícuota. La alícuota suele ser del artículo (valor por defecto), pero en cada línea de la factura de compra se puede cambiar con un desplegable. El IVA se discrimina y se suma por alícuota en el total. Sergio pasa más alícuotas después: el diseño no supone solo dos. La nota de crédito hereda la alícuota de la línea de la factura original. | Equipo, 23/11/2026 | 058 nueva (#194). Hoy está fija en 21 % en `RegistrarFacturaCompraUseCase`, `RegistrarNotaCreditoCompraUseCase`, el lector de ETMAN y el control del neto de Expoyer. Script 15 |
| D-S7-03 | **Costo al anular** (cierra C7-02, entra): al anular una factura, el costo del artículo vuelve al que tenía justo antes de esa factura. Si entre la factura y la anulación alguien lo cambió a mano, queda el de a mano. Exige guardar el costo previo en cada línea al registrarla. | Equipo, 23/11/2026 | Reemplaza la interpretación del CA-002 de la 028 (v1.2) y el CA-004 de la 016 (v1.1). Script 13. #9 y #23 |
| D-S7-04 | **Anulación con UN administrador** (cierra C7-03, entra): se saca la doble certificación. Anula un ADMINISTRADOR, con motivo obligatorio, y queda registrado quién anuló. **Revierte el pedido de la Dirección del 02/11/2026 (B.4 del script 07); Santi avisa a quien lo pidió.** | Equipo, 23/11/2026 | Cambia el CA-006 y el CA-007 de la 028 (v1.2: un OPERADOR ya no pide la anulación), el CA-012 de la 057 (v1.3) y `Comun/DobleCertificacion`. Script 13 (el CHECK `ncc_anulacion_coherente` hoy exige quien autoriza). #195 |
| D-S7-05 | **Numeración de los scripts** (choque de dos «12»): el **12** es el catálogo de proveedores (C2, #199), que está verificado y es el que necesita el scrape. El **13** es la anulación (D-S7-03 y D-S7-04). El Fix F del #197 (vencimiento de facturas por proveedor) pasa a ser el **14**: C2 no lo cubre, porque su `vencido` es del renglón del catálogo, no de la factura. Las alícuotas (D-S7-02) pasan al **15**. | Santi, 24/11/2026 | #197 renumerado en `3eef61b`; comentario en el #197 |
| D-S7-06 | **D2 revisada** (cierra el CA3 de la 054 contra la D2): un artículo propio puede tener varios códigos del mismo proveedor (la misma bomba en dos marcas, cada una con su código). Se mantiene UNIQUE (`proveedor_id`, `codigo`): cada código de un proveedor apunta a un solo artículo y la factura de compra lo identifica sin ambigüedad. Se saca la unicidad global del código. En el comparador cada código es su propia fila; el CA4 informa el máximo. | Santi, 25/11/2026 | Script 16. La ficha del artículo (alta y modificación) sigue cargando un código por proveedor (decisión técnica, abajo) |
| D-S7-07 | **La vinculación es la fila de `articulo_codigo_alternativo`** (`proveedor_id`, `codigo`, `articulo_id`), con `usuario_id` y `fecha_vinculacion`. `proveedor_articulo` se cruza con ella por (`proveedor_id`, `codigo`); no lleva `articulo_id`. n8n no toca esa tabla. | Santi, 25/11/2026 | Script 16 |
| D-S7-08 | **Vinculación automática por código:** si (`proveedor_id`, `codigo`) de `proveedor_articulo` ya existe en `articulo_codigo_alternativo`, la fila está vinculada. Lo que no coincide pasa a candidatos por parecido de nombre y número original (053), y lo confirma el operador (054). | Santi, 25/11/2026 | 053, 054 |
| D-S7-09 | **Comparador:** una fila por código vinculado, con marca, precio neto, precio de lista, estado de stock e imagen, ordenada por precio neto. Se compara `precio_neto` (costo sin IVA); el de lista se muestra pero no se compara. CA4 de la 054: el estado de stock máximo entre las filas del mismo proveedor. | Santi, 25/11/2026 | 030, 050, 054 CA4 |
| D-S7-10 | **Vencidos fuera:** las filas con `vencido = true` no aparecen ni en el comparador ni como candidatos. | Santi, 25/11/2026 | 030, 050, 053 |
| D-S7-11 | **C6 postergada:** la 053 se construye con el umbral de parecido configurable en 0,3 (el valor por defecto de pg_trgm). Se mide cuando el scrape corra contra la base real (artículos reales y catálogo juntos). La prueba manual del entregable va sobre la demo: los vínculos que hagan falta se cargan por la pantalla o con una siembra de la demo, nunca en `lacentral`. | Santi, 25/11/2026 | 053; C6 sigue abierta |
| D-S7-12 | **Factura sin CUIT** (decisión de negocio de Javi): «una factura sin CUIT es remito o presupuesto: compra en negro». Para el Fix E2 queda sugerido usar `proveedor.cuit_simulado`: la única coincidencia por nombre con `cuit_simulado = true`, marcada «Revisar». Lo decide e implementa Javi. | Javi, 25/11/2026 | Fix E2 (Javi). Los números D-S7-06 a D-S7-11 los usan las ramas de Santi todavía sin mergear (#202 y la del 16) |
| D-S7-20 | **Comparador fuera de la pila del 16, en dos PR.** El comparador no usa las columnas del 16 (cruza `articulo_codigo_alternativo` con `proveedor_articulo` por (`proveedor_id`, `codigo`), que ya existen desde el 12), así que sale desde `develop` y no espera al 16. PR 1, `feature/030-comparador-api`: el endpoint y su caso de uso (030, con los CA de la 032 y la 034 que sirve el mismo endpoint). PR 2, `feature/050-comparador-pantalla`, apilado sobre el 1: la pantalla (050, con la vista Venta de la 033) y la cobertura de la 031. Partir el endpoint por HU daría PR que no se prueban solos. Las reglas que aplica (D-S7-06, D-S7-09, D-S7-10, D-S7-16) están en el ESTADO de `feature/127-vinculacion-esquema`; entran a `develop` con el PR del 16. | Asistente, 27/11/2026 (D-S7-13) | 030, 032, 033, 034, 050 |
| D-S7-13 | **Las decisiones técnicas las toma el asistente** (esquema, índices, tipos, nombres, número de script, pantallas, valores por defecto configurables) y se registran acá con fecha. Se para solo por una regla de negocio que falta, por datos reales de `lacentral` o por CA contradictorios. Las preguntas de negocio se juntan al final de cada HU. | Santi, 25/11/2026 | Forma de trabajo |
| D-S7-14 | **Sin función de normalización en el 16:** la vinculación automática es igualdad exacta por `(proveedor_id, codigo)`, con el código normalizado como lo guarda la ficha (`NormalizacionArticulo`: sin espacios en los extremos y en mayúsculas). La cubre `codigo_alt_proveedor_codigo_unico`. Si los candidatos por número original de la 053 necesitan un índice, va en el script de la 053. | Asistente, 25/11/2026 (decisión técnica, D-S7-13) | 053, 054 |
| D-S7-15 | **053 · cómo se busca.** Exacta: la clave en mayúsculas, sin acentos y solo con letras y dígitos («GN/100» = «gn 100»), contra código, número original, código de barras y nombre; la misma regla en C# (`NormalizacionCatalogo.Clave`) y en SQL. Aproximada: `similarity()` de pg_trgm contra nombre y número original, el máximo entre los textos buscados (CA5: el del artículo y el de sus filas vinculadas); umbral en `Catalogo:UmbralParecido` (0,3), hasta 50 filas. Fuera: proveedor de baja (CA3) y vencidos (D-S7-10). | Asistente, 26/11/2026 (D-S7-13) | 053 |
| D-S7-16 | **Comparador · detalle.** Ordena por precio neto ascendente; una fila sin neto va al final y dice «No informa precio bonificado» (032 CA-004). La diferencia (032 CA-002) es neto menos el neto más barato. El stock máximo por proveedor (054 CA4) ordena HAY > A_CONFIRMAR > NO_HAY. La vista Venta toma el precio estimado (modalidad Lista) y las existencias de la ficha del artículo, sin endpoint nuevo. | Asistente, 26/11/2026 (D-S7-13) | 030, 032, 033, 050 |
| D-S7-17 | **054 en dos PR.** 054a: vincular (CA1, CA2, CA3, CA5, CA6, CA10 para vincular), cuando el 16 esté aplicado y re-scaffoldeado. 054b: desvincular, retiro y copia del proveedor y el código en el historial de compras (CA7, CA8, CA9), con un script 17, después de PS-01 y PS-02. | Asistente, 26/11/2026 (D-S7-13) | 054 |
| D-S7-18 | **054a · vincular.** `POST /api/catalogo/filas/{filaId}/vinculacion` con `{ articuloId }`; el usuario sale de la sesión. El código se guarda como la ficha (`NormalizacionArticulo.Codigo`), para que la vinculación automática por igualdad lo encuentre. Ya vinculado al mismo artículo: éxito sin escribir. Vinculado a otro: 409 con el código interno y el nombre de ese artículo, sin cambiar nada (CA6; corregir es desvincular, en la 054b). La carrera la decide `codigo_alt_proveedor_codigo_unico` (`ON CONFLICT DO NOTHING`) y responde igual. Fila vencida, proveedor o artículo de baja: 400. El repositorio es SQL, así no espera el re-scaffold del 16. El CA5 (alta y vínculo en una operación) va en la 054a, después de correr lo demás contra la base. | Asistente, 26/11/2026 (D-S7-13) | 054 |
| D-S7-19 | **Ficha con dos códigos del mismo proveedor (deuda para el PR del re-scaffold del 16).** Con la 054a un artículo puede tener dos códigos del mismo proveedor, y hoy `ArticuloRepositorio.RetirarCodigoAsync(id, proveedorId)` borra **todos** los de ese proveedor: retirar uno desde la ficha (HU-ART-03) se lleva los dos. Va en el PR del re-scaffold: el retiro identifica el código por (`proveedor_id`, `codigo`), con su prueba en rojo por ese camino. Además, `ObtenerConflictosCodigoAsync` del alta y la modificación sigue siendo global; con el 16 pasa a ser por proveedor. Ninguna de las dos se puede dar antes de que se aplique el 16: hasta entonces, `un_codigo_por_proveedor` impide el segundo código. | Asistente, 26/11/2026 (D-S7-13) | 16, HU-ART-03 |

### Catálogo de los 4 proveedores en `lacentral_demo` · 27/11/2026

Informado por Santi el 27/11/2026: los cuatro scrapes en SUCCESS y con 0 vencidos. Los workflows de n8n y sus credenciales son de Santi, fuera del repo.

| Proveedor | `proveedor_id` (demo) | Corrida | Productos |
|---|---|---|---|
| Expoyer | 7 | 2 | 103.478 |
| Autocor | 10 | 7 | 54.657 |
| Fazio (NESTOR FAZIO S.A.) | 11 | 12 | 38.098 |
| ETMAN | 8 (por `proveedor`: «ETMAN Repuestos (demo)»; sin confirmar en `scrape_corrida`, que `lacentral_santi` no puede leer) | 13 | 32.707 |

- **ETMAN:** `precio_neto` = «Lista Venta 2» (el costo con los descuentos de su factura) y `precio_lista` = «Precio Etman». Los códigos que se repiten entre marcas llevan la marca agregada, así que no coinciden con el código de la factura: en la 053/054 van por candidatos, no por vinculación automática (D-S7-08 no los encuentra; es lo esperado).
- Con esto hay datos para la prueba manual del entregable (comparador con 4 proveedores), que va al final del sprint.

### Primer scrape · Expoyer · relevado el 23/11/2026

Portal con API JSON y token Bearer. Lo que entró al diseño de C2 (script 12 y `CONTRATO-N8N.md`):

- **Volumen:** unos 103.900 productos en 194 rubros. El buscador corta en 10.000 por consulta: n8n baja rubro por
  rubro, de a 500 (unos 400 pedidos por corrida); el único rubro de más de 10.000 se baja ordenado en los dos sentidos
  y el upsert absorbe los repetidos. **Unos 100.000 renglones por proveedor.** Todo lo que corre por renglón usa la
  clave `(proveedor_id, codigo)` o el id; el vencimiento recorre el catálogo del proveedor una vez por corrida.
- **Stock:** no viene cantidad, viene un **estado por depósito** del proveedor (CASEROS y CORDOBA): 1 = hay, 3 = no hay,
  2 = a confirmar. Se guarda el de **CORDOBA** como `HAY`, `NO_HAY` o `A_CONFIRMAR`; la cantidad queda NULL.
- **Precios:** lista (`basePrice`) y neto con el descuento del cliente (`discountedPrice`), validado contra la factura
  real: lista × (1 − 61,08 %) × (1 − 15 %). Pago anticipado (`earlyPaymentPrice`), opcional. **`salePrice` (neto + 80 %
  de la vista cliente) no se guarda.**
- **Códigos:** `commercialCode` («C 000100 14 E», el de las facturas) es el código y se cruza con
  `articulo_codigo_alternativo`; `internalCode` («C00010014E») es el id externo.
- **Además:** número original (`familyCode`, varios con « / »), marca del producto (`supplier.name`; `brandName` es la
  marca del vehículo), rubro del proveedor (`category.name`), URL de imagen, IVA (`vatRate` viene null: queda NULL y
  el comparador usa la alícuota del artículo o 21 %, D-S7-02).

**P7-03 · para Sergio · 23/11/2026 · abierta:** ¿qué quiere decir el estado 2 de stock de Expoyer? ¿«pocas»? Hasta que
conteste se guarda como `A_CONFIRMAR`.

**Riesgo (para el equipo):** el historial crece unos 100.000 registros por corrida y por proveedor (RF-016 pide uno por
corrida). Con varios proveedores y corridas nocturnas son decenas de millones por año en una base que corre en una
netbook. No se resuelve en C2: se mide con los primeros scrapes. Opción si hace falta: registrar solo cuando cambian el
precio o el stock.

**Cerrado (25/11/2026, D-S7-06):** el CA3 de la 054 (#127) contra la D2 (dos códigos del mismo proveedor para el mismo
artículo). Vale el CA3; la D2 queda revisada.

### P7-01 contra la D-S6-29 · revisión del 23/11/2026

La D-S6-29 dice que la mercadería entra al depósito de la sucursal que compró, y que eso se define **en la carga** de
la factura. Confirma la interpretación (a) de la P7-01 —la «ubicación de ingreso» es la sucursal de destino— **pero no
responde la pregunta**, que es sobre **corregirla después** de registrada. **La 027 sigue bloqueada.** Falta que Sergio
diga:

1. si se corrige línea por línea o una sucursal para toda la factura;
2. si en la sucursal original ya se vendió parte, si se permite que quede en negativo (como en la anulación, 028 CA-003);
3. quién la corrige: ¿alcanza con OPERADOR, o solo ADMINISTRADOR? (Con la D-S7-04 ya no hay doble certificación.)

Con (a), corregir mueve stock entre sucursales: la 027 hay que reestimarla (hoy 2 SP).

### P7-02 · 058 · nota de crédito por bonificación con dos alícuotas · 23/11/2026 · **cerrada el 30/11/2026** (ver D-S7-27)

La nota de crédito guarda un solo importe neto, sin precios por línea (la de devolución tiene artículos y cantidades,
no importes). «Hereda la alícuota de la línea de la factura original» se resuelve en una devolución, pero no en una
**bonificación** sobre una factura con líneas al 21 % y al 10,5 %: **¿cómo se reparte el neto entre las alícuotas?**
¿El comprobante del proveedor ya trae el neto discriminado por alícuota? Sin esa respuesta el script 15 no se escribe.

---

## Construido antes de tiempo · 17/11/2026

Construidas el 14/11 (pedido de Santi) y mergeadas por Javi el 16/11/2026. Salen de la cuenta de
SP del Sprint 7 (`docs/PLAN-SPRINTS-6-7-8.md`: 67 → 56).

| Issue | HU | SP | PR | Estado |
|---|---|---|---|---|
| #33 | 026 · HU-FCO-02 · consulta de facturas de compra | 3 | #174 | **Terminada.** Los 5 CA con test (`ConsultarFacturasCompraPostgreSqlTests`, pantalla «Compras registradas»). Issue cerrada el 17/11 con referencia al #174. Observación no bloqueante del auditor: el desempate por id con la misma emisión no tiene test |
| #9 | 028 · HU-FCO-04 · anulación de factura de compra | 8 | #173 (backend) y #175 (pantalla) | **Construida. Issue abierta:** el CA-002 está probado con una interpretación pendiente de Sergio («conserva su precio de costo previo» = el costo no se toca). Pregunta en «Lo que vuelve a Sergio · 17/11» del `docs/sprint06/ESTADO.md` |

La 028 **cierra el CA-003 de la 016 (#23)**; el CA-004 de la 016 queda con la misma interpretación
pendiente que el CA-002 de la 028, y la #23 sigue abierta hasta la respuesta.

Recorrido DoD 10 de la 026 y la 028 contra `lacentral_demo`: sin hacer, va con el del Sprint 7.

---

## PREGUNTAS PARA SANTI · 26/11/2026

Juntadas al cerrar el código de la 053, la 054 y el comparador (D-S7-13). Mientras no estén contestadas, sigue lo que no depende de ellas.

- **PS-01 · 054 CA10 contra `CLAUDE.md` (CA contradictorios).** El CA10 dice que un OPERADOR puede desvincular, y `CLAUDE.md` dice «Retirar un código de proveedor: SOLO ADMINISTRADOR». ¿Desvincular desde la pantalla de vinculación lo puede hacer el OPERADOR, mientras que el retiro desde la ficha del artículo (HU-ART-03) sigue siendo solo del ADMINISTRADOR? Bloquea la 054b (desvincular: CA7 y CA8).
- **PS-02 · 054 CA8 · código retirado.** Un código que figura en una factura queda «retirado» y no vuelve a aparecer. ¿Ese mismo código (`proveedor_id`, `codigo`) se puede vincular después a **otro** artículo? Si sí, la unicidad del 16 tiene que dejar afuera a los retirados (índice único parcial); si no, queda como está. Bloquea el script 17 (retiro).
- **PS-03 · 054 CA4 · pedido de compra.** «Un pedido de compra no puede exceder ese máximo»: el sistema no tiene pedidos de compra. ¿Esa mitad del CA queda NO verificada, fuera del sprint, o hay que construirla? El máximo de stock por proveedor ya está en el comparador.
- **PS-04 · 030 CA-004 sin «entonces».** El CA dice «Dado que el artículo no tiene ningún proveedor asociado, cuando el vendedor lo selecciona», y no dice qué pasa. Hice que el comparador informe «El artículo no tiene filas de catálogo vinculadas de ningún proveedor activo.». ¿Vale?
- **PS-05 · 033 CA-002 · factura de venta.** «Permite ingresar un precio distinto del estimado al registrar una factura de venta»: no hay factura de venta en el sistema. Lo declaro NO verificado en el PR. ¿Va así?

### Respuestas de Santi · 29/11/2026

- **PS-01 · cerrada.** El OPERADOR puede desvincular desde la pantalla de vinculación (054 CA10). El retiro desde la ficha del artículo (HU-ART-03) sigue siendo solo del ADMINISTRADOR. `CLAUDE.md` (Permisos) dice las dos cosas.
- **PS-02 · cerrada.** Un código retirado no se vuelve a vincular a otro artículo. La unicidad del 16 queda como está, sin índice parcial. Con eso se escriben la 054b y el script 17.
- **PS-04 · cerrada.** Vale el mensaje «El artículo no tiene filas de catálogo vinculadas de ningún proveedor activo.».
- **PS-05 · cerrada.** La factura de venta es la HU-FVE-01 (021, #28), del **Sprint 8** (`docs/PLAN-SPRINTS-6-7-8.md`). El CA-002 de la 033 se declara NO verificado en el PR, con la 021 y el Sprint 8 como el lugar donde se cumple.
- **PS-03 · sigue abierta (para Santi).** El pedido de compra no tiene HU: no figura en ninguna proforma de `docs/historias/`, ni en `INDICE.md`, ni en `docs/PLAN-SPRINTS-6-7-8.md`. La mitad del CA4 de la 054 («un pedido de compra no puede exceder ese máximo») queda NO verificada y sin sprint hasta que exista esa HU.
- **C1 · cerrada (D-S7-23).**
- **13 y 16 aplicados (Santi, 29/11/2026)** en `public` de `lacentral_test` y en `lacentral_demo`, los dos con «TODO OK.». En `lacentral` todavía no: se aplican cuando estén mergeados el #202 (ya en `develop`, `dd02015`) y el PR del 16.

| # | Decisión | Quién | Impacto |
|---|---|---|---|
| D-S7-23 | **C1 cerrada sin script.** La vista Venta (033) toma el precio estimado de la modalidad Lista, que ya existe (D-S7-16). No se crea L2 ni se retiran Tarjeta3/6: su tasa sigue sin definir (D1). | Asistente, 29/11/2026 (D-S7-13), con el OK de Santi | 032, 033 y el CA-004 de la 050 dejan de esperar la C1 |

### PS-03 cerrada · 29/11/2026

- **PS-03 · cerrada (D-S7-24).** No se crea HU de pedido de compra: no hay RF que lo cubra y el alcance pactado deja afuera los módulos no mencionados.
- **054 CA4 reescrito** (issue #127, 29/11/2026). Antes: «… entonces el sistema informa el MÁXIMO entre ellas y nunca la suma, y un pedido de compra no puede exceder ese máximo.» Ahora: «… entonces el sistema informa el MÁXIMO entre ellas y nunca la suma, en el comparador (vista Compra), junto al estado de stock de cada fila.» Se prueba entero: `CA4_054_…` (unitaria del comparador) y «CA4 (054)» (spec de la pantalla). No va como NO verificado (RNF-017: una prueba por criterio).
- **033 CA-002:** NO verificado en el PR, con la HU-FVE-01 (021, Sprint 8) como el lugar donde se verifica (OK de Santi, 29/11).
- **054b:** sigue según lo propuesto (D-S7-25): un código que figura en una factura se marca retirado en lugar de borrarse, y la factura copia el nombre y el código del proveedor (script 17).

| # | Decisión | Quién | Impacto |
|---|---|---|---|
| D-S7-24 | **Pedido de compra fuera del alcance de la tesis; queda para post-tesis (junto al Sprint 9 de devoluciones).** | Santi, 29/11/2026 | Cierra la PS-03. CA4 de la 054 reescrito sin el pedido de compra |
| D-S7-25 | **054b · retiro y copia (script 17).** Desvincular (CA7): si el código (`proveedor_id`, `codigo`) no figura en ninguna factura de compra de ese proveedor, se borra la fila. Si figura (CA8): queda con `fecha_retiro` y `usuario_retiro_id`, no aparece en búsquedas, comparador, candidatos ni compras nuevas, y no se vuelve a vincular (PS-02; la unicidad del 16 queda). «Figura en una factura» = una línea de una factura de ese proveedor con ese artículo, en cualquier estado: la línea no guarda el código usado. CA9: `factura_compra` copia `proveedor_razon_social` y `proveedor_codigo` al registrarse (las existentes se completan desde `proveedor`), y el historial muestra la copia. | Asistente, 29/11/2026 (D-S7-13), con el OK de Santi | 054b, script 17 |

## PREGUNTAS PARA SANTI · 04/12/2026 (spec de la auditoría, sección 3: no se programa sin respuesta)

- **D1 · Retirar un código desde la ficha del artículo (C7-08).** Hoy borra el código aunque figure en facturas, la ficha muestra los ya retirados con botón «Retirar», y un retirado cuenta para «un código por proveedor».
  - ¿El retiro desde la ficha sigue la misma regla que desvincular (D-S7-25: no se borra, se marca retirado), solo para ADMINISTRADOR?
  - ¿La ficha oculta los retirados o los muestra marcados, sin botón?
  - Si se vuelve a cargar en el mismo artículo un código que estaba retirado: ¿se reactiva el mismo o es un error?
- **D2 · Proveedor sin CUIT (los «en negro»).** El alta lo admite, la modificación lo exige: no se les puede cambiar ni la URL. ¿La modificación acepta CUIT vacío? (Lo decide Javi; relacionado con que la app no escribe `cuit_simulado`.)
- **D3 · Seguridad · el acceso sigue después de una baja.** Un usuario dado de baja, con clave restablecida o con otro rol sigue entrando hasta que vence el token (12 h). ¿Se acepta así, o se revalida contra la base en cada pedido (más carga) o se versiona la sesión (cambio de esquema)?
- **D4 · Costo tomado de una factura anulada.** Costo 80; factura A a 90; factura B a 100. Se anula A (queda 100) y después B: hoy queda 90, el costo que puso A, ya anulada. ¿Corresponde 90 o 80?
- **D5 · Redondeo.** Se redondea el costo unitario antes de multiplicar; en un PDF real de Fazio el total queda 2 centavos arriba del impreso. ¿Se redondea al final (como el impreso) o se deja así?
- **T1 · Medición del comparador.** Con 100.000 renglones en un proveedor (base local), la consulta de un artículo tarda ~69 ms y recorre el catálogo entero del proveedor por cada código. Si en la demo da lento: ¿se agrega un índice por expresión sobre `upper(trim(codigo))` (cambio de esquema)?
- **Bitácora · bloque «03/12/2026 00:44 · #226, #227 y #228»** sigue «en curso» aunque los tres están mergeados. ¿Lo cierra quien lo abrió?

## Deuda · F6 de la auditoría del 04/12/2026 (no valían un PR esta noche)

- **Nota de crédito, primeras 100 facturas:** `nota-credito-compra.ts` (`elegirProveedor`) pide 100 facturas del proveedor y las demás no se pueden elegir. Pide diseño de pantalla (buscar por número o paginar): queda para el equipo.
- **«Último administrador activo» fuera de la transacción de la baja:** dos bajas simultáneas de los dos últimos administradores pasarían las dos. Es de la misma familia que C7-07 (falta de `FOR UPDATE`); conviene resolverlas juntas, con prueba de dos conexiones contra PostgreSQL.
- **Roles con números mágicos (1, 2)** en Acceso y en `UsuarioRepositorio`: prolijidad, sin defecto observable.
- **`?? 21m` literal en repositorios** en lugar de `AlicuotasIva.General`: prolijidad, sin defecto observable.
- **`RestablecerContrasena` ignora el `bool` de `ActualizarAsync`:** no se reproduce (no hay borrado de usuarios; el `false` no es alcanzable). Si algún día se borran usuarios, devolver `NoEncontrado`.
- **Hecho como PR:** la URL de referencia solo http/https (`fix/url-referencia-solo-http`).

## PREGUNTAS PARA SANTI · 30/11/2026

- **PS-06 · 058 · las percepciones de una devolución (regla de negocio que falta).**
  - **Lo que dijo Sergio (P7-02):** la nota por devolución tiene «el mismo IVA y las mismas retenciones que tenía la factura».
  - **El IVA ya está resuelto:** cada línea hereda la alícuota de su línea de factura.
  - **Lo que no cierra:** las percepciones están en la cabecera de la factura (D8), no en cada línea.
  - **La pregunta:** en una devolución **parcial**, ¿la nota lleva las percepciones de la factura **prorrateadas** por lo devuelto (con qué base: neto de las líneas devueltas sobre neto de la factura), o las que trae impresas la nota del proveedor?
  - **Mientras tanto:** se cargan a mano, como en la 057 (las del comprobante), y no se propone nada.

## Preguntas para Sergio

### P7-01 · 027 (#34) · ¿qué es la «ubicación de ingreso» que se puede corregir? · 14/11/2026 · **cerrada el 29/11/2026** (ver D-S7-26)

La 027 **no se arranca** hasta que Sergio conteste (decisión de Santi del 14/11).

**Frase textual de la proforma** (`docs/historias/027-HU-FCO-03.md` v1.0):

> **CA-001** · Dado que la factura está activa · cuando el usuario modifica la ubicación de
> ingreso · entonces el sistema guarda el cambio

> **Notas** · La ubicación es editable justamente porque no proviene del comprobante sino de una
> selección manual durante la carga (HU-STK-02).

La 018 (HU-STK-02) usa la misma frase para la **sucursal** que recibe la mercadería: «el sistema
incrementa la existencia de cada artículo del detalle en esa ubicación»; «si la factura ingresa
mercadería a San Vicente […] no modifica la existencia de Fragueiro».

**Interpretaciones:**

- **(a) La sucursal de destino de la mercadería (San Vicente o Fragueiro).** Es lo que dice la
  018. Desde la D9, el destino se elige **por línea** (`factura_compra_detalle.sucursal_id`), no por
  factura. Corregirlo no es un dato administrativo: hay que mover stock que ya entró, restarlo en
  una sucursal y sumarlo en la otra. Para eso, Sergio tiene que contestar:
  - ¿se corrige línea por línea, o una sucursal para toda la factura?
  - si en la sucursal original ya se vendió parte, ¿se permite que quede en negativo, como en la
    anulación (028 CA-003)?
  - ¿alcanza con OPERADOR, o pide la doble certificación de la anulación (028 CA-006)?
- **(b) La ubicación física en el depósito** (estante, pasillo: `stock.ubicacion_deposito`, hasta
  60 caracteres). No es un dato de la factura sino del artículo en cada sucursal, y ya se edita con
  `PUT /api/articulos/{id}/ubicaciones/{sucursalId}`. Con esta lectura, el CA-001 no agrega nada, y
  la 027 queda solo con los rechazos (CA-002 a CA-004).

**Lectura del agente:** la (a), porque la nota remite a la 018. Pero la D9 la vuelve un movimiento
de stock, más cerca de la 020 (transferencia entre ubicaciones, 8 SP) que de los 2 SP de la 027.
Si es la (a), la 027 hay que reestimarla.

---

## Candidatas desde el cierre del Sprint 6 · 23/11/2026

Salen de lo que Sergio contestó (relevado por Javi el 23/11/2026) y de lo que quedó pendiente al
cerrar el Sprint 6. **Ninguna está decidida ni estimada**: no tienen SP, y no entran al sprint hasta que el
equipo las decida. Se registran; no se implementan. **C7-01, C7-02 y C7-03 las decidió el equipo el 23/11/2026 (D-S7-02 a D-S7-04)
y entran al sprint**; C7-05 y C7-06 siguen como candidatas.

### C7-01 · IVA 10,5 % (artículos de electricidad) · **cerrada por la D-S7-02 (23/11/2026): entra como 058, #194**

- **Qué dijo Sergio:** hay artículos de electricidad con IVA 10,5 %.
- **Hoy:** la tasa 21 % está fija en el código (`TasaIva = 0.21m` en `RegistrarFacturaCompraUseCase` y en
  `RegistrarNotaCreditoCompraUseCase`). El lector de ETMAN y el control del neto de la nota de crédito de Expoyer
  también asumen 21 %. El esquema **no tiene alícuota** por artículo ni por línea.
- **Decisión de equipo pendiente:** dónde vive la alícuota, en el artículo o en la línea de la factura. Lleva un
  script 12 (esquema + re-scaffold). La nota de crédito tendría que heredar la alícuota de la factura original.
- **Respuesta de Sergio (vía Javi, 23/11/2026):** la alícuota suele ser del producto, pero siempre puede variar, así que
  tiene que haber un desplegable con los tipos de alícuota. Si la factura tiene dos artículos, uno con la general (21 %) y
  otro con la diferencial (10,5 %), el IVA de ambos se suma en el total (se discrimina por alícuota). Hay más tipos, pero hoy
  se usan 21 y 10,5: **Sergio pasa las otras cuando las tenga**. Sigue pendiente la decisión de equipo (artículo con
  posibilidad de cambiarla en la línea, o solo línea) y el script 12.

### C7-02 · Costo al anular una factura · **cerrada por la D-S7-03 (23/11/2026): entra, #9 y #23**

- **Qué dijo Sergio:** al anular, el costo vuelve al anterior a la factura. Ejemplo: costo 1450, factura a 1500, se
  anula: 1450.
- **Hoy:** `AnularConEfectosAsync` vuelve al costo del último registro válido de `articulo_historial_compra`; si no hay
  registro anterior (valor importado o cambio manual), conserva el actual.
- **Para cumplir el ejemplo en todos los casos** habría que guardar el costo previo en cada línea de la factura al
  registrarla (script 13; el 12 es el catálogo de proveedores, C2).
- **Respuesta de Sergio (23/11/2026) sobre el cambio a mano:** si el costo se cambió a mano entre la factura y la anulación,
  **queda el que se puso a mano** (no se vuelve al anterior a la factura).
- **Regla al anular (Sergio, 23/11/2026; D-S7-03 en el #198):** el costo **vuelve al de justo antes de la factura**,
  salvo que lo hayan cambiado a mano después de la factura: en ese caso **queda el de a mano**. Es lo que quiere decir
  «costo a mano se respeta» en la bitácora del #192.
- **Pendiente:** el esquema (la regla ya está completa).
- Reemplaza la «interpretación pendiente» del CA-002 de la 028 (`docs/historias/028-HU-FCO-04.md`, actualizado el
  23/11 con la respuesta; el código no cambia). El CA-004 de la 016 (#23) tenía la misma interpretación.

### C7-03 · Anulación con un solo administrador · **cerrada por la D-S7-04 (23/11/2026): entra, #195**

- **Qué dijo Sergio:** «con uno solo sí se puede anular».
- **Choque:** el CA-006 de la 028 exige que autorice **otra** persona con rol ADMINISTRADOR, distinta de quien pide: rechaza la
  autoautorización (pedido de la Dirección del 02/11/2026). Con un solo administrador, la anulación no se puede hacer.
- **No se cambia el código en esta tarea.**
- **Respuesta de Sergio (vía Javi, 23/11/2026):** **el mismo administrador puede anular y autorizarse solo.** Contradice el
  CA-006 y el pedido de la Dirección del 02/11/2026 (doble certificación): **lo decide el equipo/Dirección** antes de tocar
  el CA-006 y su código.

### C7-05 · H1 · vencimiento según proveedor y H2 · reconocimiento de proveedor y sucursal en PDF

Ya descriptas en la spec de correcciones del Sprint 6. Quedan como candidatas. **Sergio todavía no contestó (23/11); falta:**

- la tabla de condiciones de pago pasada a texto;
- qué significa «quincena», y la fecha base;
- cómo se marca el vencimiento manual (Fric-Rot, Etman);
- los PDF reales de Fragueiro y San Vicente, y los números de cuenta.

### C7-06 · Deuda técnica menor

- Mover `LectorTextoPdf` (PdfPig) de `Api` a `Data` y loguear su `catch`.
- Mover `NormalizacionArticulo.Palabras` y la cadena de `Replace` de acentos (repetida en tres repositorios) a un lugar
  común.
- Limitar los intentos de contraseña en el login y en la anulación.
- Unificar el parser de fechas abreviadas en las demás pantallas con fechas.
- **`backend/db/base_completa.sql` desfasado del esquema vivo (26/11/2026).** Es la v3.0 del 26/08/2026: contra `public` de
  `lacentral_test` difieren 112 restricciones; los 4 CHECK `*_baja_coherente` (aviso de Javi) se corrigieron a la D10 en
  `fix/base-completa-check-baja`, con `BaseCompletaPostgreSqlTests` acotada a esos 4 y a la PK de esas tablas. Quedan 108:
  todo lo de los scripts 01 a 14 (NC, precios por modalidad, catálogo y scrape, historiales de baja, provincias, PK de
  `factura_compra_detalle` con `sucursal_id`) y sobra `articulo_margen`. El encabezado avisa que es histórico. Propuesta
  (Santi, 26/11): al cerrar el Sprint 7, regenerar la PARTE A desde `pg_dump --schema-only` de `public` (no a mano),
  ampliar la prueba a todas las restricciones y marcar la PARTE C (importación de los CSV) como histórica: ya no
  corre sobre el esquema de hoy (p. ej., inserta `proveedor_direccion.provincia` como texto y hoy es `provincia_id`).

## Fuera de la tesis · Sprint 9 · post-tesis

**Decisión del equipo (Javi y Santi, 23/11/2026), D-S6-30:** lo de esta sección queda **fuera de la tesis**. Se construye
después de la defensa, como mejora para el negocio. No entra a los Sprints 7 ni 8.

### S9-01 · Módulo de devoluciones a proveedor (Reclamos, alerta de pendientes, PDF) · antes C7-04

- HU nueva, con esquema nuevo. Depende de la 020 (transferencias, Sprint 8): la mercadería entra a Reclamos con una
  transferencia (D-S6-20).
- **Ya existen:** el depósito Reclamos, la nota de crédito con líneas devueltas, su anulación y la reposición con factura
  nueva (D-S6-21).
- **Respuestas de Sergio (vía Javi, 23/11/2026):**
  - motivos: el proveedor mandó roto o mal; nosotros pedimos mal; el cliente pidió mal;
  - dos salidas: **devolución** y **nota de crédito**;
  - la alerta la ve el ADMINISTRADOR y se muestra siempre: desde 0 días sin nota de crédito hasta que se cargue;
  - **no se cierra con una nota de crédito parcial:** es una devolución y se espera la nota de crédito.
- **Todavía abiertas para la proforma:** estados exactos; qué es el PDF (remito de devolución o pedido de reclamo), con qué
  datos y cómo se envía; el depósito **«Vélez»**, que Sergio nombró como origen de las devoluciones y que no existe en
  el sistema (¿es una sucursal, otro nombre de un depósito existente o un depósito nuevo?).

---

## PRÓXIMA SESIÓN

- **12/12 · CIERRE TÉCNICO DEL SPRINT 7: solo falta el recorrido de Javi con Sergio (DoD 10).** Decidido por Santi el 12/12: las pruebas manuales las hacen Javi con Sergio; el Sprint 8 arrancó en paralelo (`docs/sprint08/`).
  - **Código:** todo en `develop`. El **#244** (sentencia h, D-S7-35) lo aprobó y mergeó Javi el 13/12.
  - **Catálogo en `lacentral_demo`:** los cuatro scrapes de n8n cerraron en SUCCESS el 12/12: Expoyer (corrida 21, 103.919 renglones), Fazio (28, 38.065), ETMAN (29, 32.650) y Autocor (32, 54.850 de 54.850). Quedan programados todos los días: Expoyer 02:00, Autocor 03:00, Fazio 04:00, ETMAN 05:00 (hora de Córdoba).
  - **Recorrido DoD 10, en el navegador contra `lacentral_demo`.** Anotar acá qué se probó, con qué datos y qué dijo Sergio:
    1. Comparador: buscar un repuesto por nombre y ver los precios de los cuatro proveedores (030, 050).
    2. Vista Compra y vista Venta del mismo repuesto (032, 033).
    3. «Abrir sitio»: con Expoyer abre la ficha del artículo; con Autocor, Fazio y ETMAN, el sitio del proveedor (034 v1.1, D-S7-34).
    4. Vinculación: un renglón del catálogo sin vincular, buscar candidatos y vincularlo a un artículo propio; la próxima corrida no la pierde (053, 054).
    5. Factura de compra: registrarla con dos alícuotas de IVA y ver el IVA discriminado (058).
    6. Corregir esa factura dentro de lo permitido (027).
    7. Anularla como ADMINISTRADOR: el costo vuelve al de antes de la factura (028, 016, D-S7-03 y D-S7-04). Probar que un OPERADOR no puede anular.
    8. Nota de crédito de una devolución: cada línea hereda su alícuota (058, D-S7-33).
  - **Después del recorrido:** si encuentra algo roto, va antes que el Sprint 8. Si está bien, PR `develop` → `main` «Sprint 7 · cierre», que cierra los issues del milestone «Sprint 7» (#9, #16, #18, #19, #20, #23, #34, #35, #52, #126, #127, #128, #194, #195).
- **11/12 · corrida de scrape colgada** (`fix/scrape-corrida-colgada`). **D-S7-35 · decisión técnica (11/12/2026):** una ejecución de n8n que se corta deja su corrida en RUNNING y la siguiente choca con `ux_scrape_corrida_en_curso` (23505; pasó con Autocor). Sentencia nueva **h)** del contrato, antes de a): cierra en FAILED la RUNNING del proveedor con más de 6 horas y sin historial en los últimos 30 minutos. Las de menos se cancelan a mano (receta en el contrato). Los 4 scrapes de n8n llevan el nodo h) (archivos en la carpeta del proyecto, fuera del repo).
- **11/12 · 034 v1.1, «Abrir sitio» a la ficha del artículo** (`feature/034-url-producto`, PR contra develop). **D-S7-34 · decisión de negocio (11/12/2026, Santi):** el link del comparador lleva a la página del artículo que trae el scrape (`proveedor_articulo.url_producto`), y si no hay, a `proveedor.url_referencia`; sin ninguna, no hay link. Spec `SPEC-034-URL-PRODUCTO.md`.
  - Script **18** (`url_producto` + CHECK http/https) y `$20` en b) del contrato de n8n (lo que no es http/https o pasa de 1000 caracteres queda NULL, el renglón entra igual).
  - **Falta, de Santi, ANTES del merge:** aplicar el 18 en `lacentral_test`, `lacentral_demo` y `lacentral` (con backup). Con el modelo nuevo, EF lee `url_producto`: una base sin el 18 da 42703 en el comparador (500), y en `lacentral_test` el fixture no valida y caen todos los `[PostgreSqlFact]`. Cada uno también lo aplica en su base de test local.
  - **Después, en n8n:** sumar `$20` en los workflows (Expoyer y los que tengan la URL). Mientras no lo manden, la columna queda NULL y el link va al sitio del proveedor, como antes.
  - Pregunta abierta: de qué campo sale la URL del artículo en cada scrape.
- **04/12 · al día (sección 4 del spec de la auditoría):** la cola del 02 y 03/12 está toda en `develop` (`b168760`): #216, #219, #220, #221, #224, #225, #226, #227, #228 y #229 mergeados. Ya no queda nada de esa cola pendiente; lo que figuraba como «falta el merge» o «esperan su base» se sacó de acá (está en el historial de git y en la bitácora).
- **04/12 · fixes de la auditoría (SPEC-FIXES-AUDITORIA-2026-12-04), noche de Lauti.** Bitácora, bloque «04/12/2026 14:30». Sin `gh` en la máquina: ramas pusheadas, PR sin abrir (cuerpos en `docs/sprint07/prs/`).
  - **F5** `fix/factura-compra-ficha-error`: reproducido y arreglado. Suite FE 491/491 sobre `b0c24f6`. Solo frontend: sin auditor. Verificador ronda 1 NO APTO (M3), arreglado con un test; **ronda 2 APTO**. Listo para review. Deuda que encontró el verificador (no es de este PR): en `elegirArticulo()`, las guardas `linea.articulo.id === articulo.id` y `p?.alicuotaIva == null` no tienen test que las discrimine.
  - **F4** `fix/comparador-pedido-viejo`: reproducido y arreglado (comparador y ficha de artículos). Suite FE 490/490 sobre `5dd69de`. Solo frontend: sin auditor. **Verificador APTO** (ronda 1, 8/8 mutaciones muertas). Listo para review.
  - **F2** `fix/validacion-terceros`: reproducido (17 HTTP en 500 y spec de pantalla) y arreglado. Ronda 1 NO APTO (bordes del CUIT y lista), tests `197d962`. Suite backend 1164/1164 sobre `197d962`; FE 489/489. **Ronda 2 APTO.** Auditor NO APTO (CUIT de cliente en blanco → 500): rojo `4de528b`, arreglo `07ac52d`. Verificador sobre el arreglo NO APTO (CUIT válido sin test): test `1596ffa`. Suite 1167/1167 sobre `1596ffa` (3 hilos: el rol de tests choca con su límite de 10 conexiones con 5). **Verificador APTO, auditor APTO (ronda 2). Listo para review.** Deuda menor: el regex del CUIT usa `$` (acepta un salto de línea final que hoy cortan otras guardas); `z` lo cerraría en origen.
  - **F1** `fix/costo-al-anular-compra-posterior`: reproducido y arreglado (rojo `011e3b1`, arreglo `236e890`). Ronda 1 del verificador NO APTO (M5, M9, M6, M11), arreglada con tests (`3fb4762`) y M10 borrada (`5517507`). Ronda 2 NO APTO (M12), test `c8fc3f0`. Suite en la Arch 1132/1132 sobre `c8fc3f0`. **Ronda 3 APTO; auditor APTO. Listo para review.**
  - **T1** `chore/demo-comparador-mock`: script y README listos, **sin aplicar**. Lo aplica Santi o Javi con el bloque «PARA SANTI · T1» de la bitácora (GRANT + dos corridas + medición). Falta el recorrido en el navegador.
  - **F3** `fix/buscar-cuit-sin-guiones`: reproducido en clientes y en proveedores, arreglado en los dos. Arch: filtradas 48/48. **Borrador:** la suite completa no se pudo cerrar (la Arch dio 3, 8 y 10 timeouts de lectura en tres corridas, todos en clases ajenas, que pasan filtradas). Falta suite y verificadores.
  - **F6 · URL** `fix/url-referencia-solo-http`: reproducido y arreglado (unitarias). **Borrador** hasta la suite completa en la Arch y los verificadores.

- **03/12 · Observaciones del cierre, en review:** #231 (front, obs. 1 a 5, FE 492/492) → #232 (obs. 6, `Closes #230`: emisión posterior a hoy rechazada; backend 1133/1133, FE 495/495, `verificador-tdd` APTO en ronda 2) → el PR de docs. Se mergean en ese orden; si chocan `BITACORA.md` o `ESTADO.md`, se conservan los dos lados.
  - Preguntas abiertas en #230 (para Santi): la misma regla en fecha de imputación y nota de crédito. La compra de `lacentral_demo` con emisión 2066 (id 16) se deja.

- **03/12 · #228:** develop (`208eac2`, con el #227) traído con merge; CorregirDestino|Alicuota 99/99. Base `develop`, falta el merge.

- **02/12 · #216 en develop (`643ee0d`).**
  - Quedan abiertos:
    - #224 y #225: review de Javi.
    - #220 y #219: aprobados. El #219 choca con develop en `compras-registradas.ts`; la resolución está en `feature/034-adapta-219`.
    - #226, #227 y #228: APTO, esperan su base.

- **03/12 · #227:** develop (`12c37d5`, con el #226) traído con merge; PDF|Fazio 165/165. Base `develop`, falta el merge.

- **03/12 · #226:** develop (`f1806fb`) traído con merge; NotaCredito|Alicuota 133/133. Base `develop`, falta el merge.

- **03/12 · #225:** develop (`aa646ec`) traído con merge. FE 488/488; bundle 533,59 kB contra 500. Falta el OK de Javi para pushearlo.

- **03/12 · #219:** develop (`89385de`, con el #220) traído con merge; conflictos solo en docs.

- **03/12 · #220:** develop (`9adc67a`) traído con merge; build sin errores y PDF/Fazio 162/162.
- **03/12 · #219:** develop (`9adc67a`) traído con merge. FE 475/475; bundle 527,82 kB contra 500. «Totales» llega con el #225, con la resolución de `feature/194-pantallas-adapta-219`.

- **02/12 · PR de Javi revisados:** #218 aprobado, #220 aprobado, #219 con cambios pedidos (íconos de `vinculacion` y `comparador`; si no, develop queda 1 FAILED).
  - Orden de merge: #218 → #222 → #221 → #220 → #219 → #216 → #223 → #224 → #225.
  - Adaptaciones mías después de cada merge:
    - el 027 y la 058c, al #219;
    - la 058b, al #220: la columna IVA de la factura A de Fazio da la alícuota de la línea (058 CA-007).
  - #214 y #215 en develop; #217 cerrado por Santi.

- **02/12 · 058, pila completa y APTO:** #223 (058a) → #224 (058b) → #225 (058c).
  - #223: verificador ronda 3 y auditor, 978/978.
  - #224: verificador ronda 2 y auditor, 992/992.
  - #225: verificador ronda 3, solo frontend, 438/438 FE.
  - Se mergean en ese orden; cada uno pasa a develop cuando entra el de abajo.
  - Pregunta para el equipo (#224): «la factura más reciente» hoy es la última cargada (id), no la de fecha de emisión.

- **02/12 · Estado de la cola:**
  - En develop: #221 y #229. **develop compila.**
  - Listo para mergear: **#216**.
  - Para review de Javi: #224 y #225.
  - #219 aprobado: los íconos están; develop + #219 da FE 468/468; bundle 523,71 kB contra 500.
  - #220 aprobado desde antes.
  - APTO, esperando su base:
    - #226 (D-S7-33), sobre el #224;
    - #227 (Fazio A), sobre el #224 + #220;
    - #228 (alícuota al juntar), sobre el #225 + #216.
  - Cuando entre el #219: traer develop al #216 o al #225, con la resolución ya hecha en `feature/034-adapta-219` y `feature/194-pantallas-adapta-219`.

- **02/12 · Scripts en la real (`lacentral`):** el 13, el 16, el 17 y el 15 están aplicados (Santi, 02/12/2026, con backup antes). Ya no quedan scripts del Sprint 7 por aplicar en la real.
- **02/12 · Review de Javi:**
  - #221 y #216, aprobados.
  - #229 (develop roto tras el #223), prioridad.
  - #224 retargeteado a develop y con develop adentro (`5eaf2d1`). #225 sigue sobre el #224 (`7fee3ce`).
  - Nit del #216: el summary de CorregirDestino, acomodado.

- **02/12 · (resuelto: #229 en develop)** develop no compila desde el merge del #223 (`b0a570b`, entró `8a4b17f` sin el arreglo `7f85f80`). El arreglo es el **#229**: mergearlo antes que cualquier otro.
- **02/12 · Cierre en código del Sprint 7 (las ramas de abajo ya entraron como #226, #227 y #228):**
  - #216 con 054b: no junta líneas con distinto código del proveedor. Suite sobre `2844044`: backend 1039/1039, FE 450/450.
  - Ramas nuevas, sin PR todavía:
    - `feature/194-alicuota-devolucion` (D-S7-33), sobre la 058b.
    - `feature/194-fazio-a-alicuota`, sobre la 058b + #220.
    - `feature/034-058-alicuota-junta`, sobre la 058c + 027.
    - `feature/034-adapta-219` y `feature/194-pantallas-adapta-219`, preparadas contra el #219 actual.
  - **Permiso de la demo:** la app usa `lacentral_santi`, que no tiene permisos sobre las tablas del script 11 (ni las del 12). GRANT mínimo, como `lacentral`, **solo en `lacentral_demo`**:
    ```sql
    GRANT SELECT, INSERT, UPDATE ON nota_credito_compra TO lacentral_santi;
    GRANT SELECT, INSERT ON nota_credito_compra_factura, nota_credito_compra_detalle TO lacentral_santi;
    -- solo si se muestra el comparador en la demo:
    GRANT SELECT ON proveedor_articulo, scrape_corrida TO lacentral_santi;
    ```

### 30/11/2026 · el 17 en test, P7-02 respondida y reparto de la 058

- **El 17 está aplicado en `lacentral_test`** («17: TODO OK.», Santi, 30/11/2026). Ya estaba en demo desde el 29/11. A la real va cuando se mergee el #212.
- **P7-02 cerrada (D-S7-27, 30/11/2026).** Respuesta de Sergio: «Si la nota de crédito es por una devolución va a tener el mismo IVA y las mismas retenciones que tenía en la factura; si es un descuento o una bonificación, el IVA es del 21 % siempre.» «Retenciones» son las percepciones de la factura (D8).
  - **Devolución:** cada línea hereda la alícuota de la línea de la factura, y las percepciones son las de la factura.
  - **Bonificación o descuento:** el IVA es siempre del 21 %.
  - **La E15 (script 15) queda destrabada.**
- **D-S7-28 · reparto (Santi, 30/11/2026):** la 058 (#194) y el script 15 pasan de Javi a Santi y su asistente. Santi le avisa a Javi.
- **Repuesto del guion para Sergio:** la correa Poly-V 6PK1200, LC-000017. Está en los cuatro catálogos de la demo:
  - Expoyer: F000KR9838 (Bosch)
  - Autocor: 448V483 (Dayco)
  - Fazio: DEXPV06PK1200 (DEX)
  - ETMAN: 6PK1200 (SKF)

### 30/11/2026 · novedades de Santi

- **#207 y #208:** los aprobó y mergeó Javi a propósito (29/11). No se revierte nada.
  - **#207 es re-scaffold puro: no lleva verificadores**, igual que el #201.
  - **#208 tiene lógica.** Después de los verificadores de las pilas van `verificador-tdd` y `auditor-persistencia`, acotados a los commits del #208 que no son re-scaffold, con la suite de una pila cuya punta lo contenga. Si da NO APTO, el arreglo va en un PR nuevo desde `develop`.
- **Base real:** el 13 y el 16 están aplicados en `lacentral`, con backup antes (`~/dev/TESIS/backups/lacentral-antes-13-16.dump`), los dos con «TODO OK.». El 17 va a la real cuando se mergee el #212.
- **#206:** mergeado en `develop` (`7d908f2`), con «Accept both» en BITACORA y ESTADO. Revisado el 30/11: no quedan marcadores ni encabezados duplicados. Los bloques del 26 y el 27/11 quedaron al final, sin orden cronológico.
- **#217 (nuevo):** solo pruebas. Desde el #208, `develop` daba rojo en 2 pruebas del alta que esperaban la unicidad global (D-S7-06). Se mergeó en la base de cada pila.
- **Javi aprobó todos los PR, pero no se mergea nada sin APTO.** El orden:
  1. suites de las pilas C y B;
  2. aviso «test libre» a Santi;
  3. Santi aplica el 17 en `lacentral_test`;
  4. verificadores, de a uno;
  5. terminar el #212;
  6. lista de merges en orden.

### 30/11/2026 · retomo tras el corte

- `develop` trae **#207 y #208 mergeados** (Santi, 29/11, 19:42 y 19:44). El **#206 sigue OPEN**. Las tres pilas tienen `develop` mergeado (sin rebase). #209 y #210 tienen base `develop`.
- Las suites de las pilas C y B del 29/11 se cortaron sin resumen. Se corren de nuevo sobre las puntas nuevas: C `d7677f7` y B `d429ccc`.
- **027 (#34):** #216 → develop, **listo para mergear** (02/12). Tiene verificador APTO (ronda 5), auditor APTO (ronda 2), suite 992/992 sobre `0704d92` y FE 432/432. Sin script 18. Cuando se junte con la 058, `MismasCondiciones` tiene que comparar también `alicuota_iva`.
  - Unitarias 610/610 y frontend 427/427.
  - `CorregirDestinoFacturaCompraApiPostgreSqlTests` (11) está escrita y **falta correrla**.
- Después de las suites de C y B: frenar, avisar «test libre» a Santi, esperar el 17 en `lacentral_test` y recién ahí seguir con los verificadores y el #212.
- **02/12 · 058a #223:** listo para mergear. Deuda que dejó el auditor:
  - C7-09: `Iva:Alicuotas` no se valida (un valor fuera de 0..100 da 23514, un 500);
  - el alta de artículo deja `alicuota_iva` en NULL, que se lee al 21 %;
  - `lacentral_santi` no tiene SELECT sobre `nota_credito_compra_detalle` en `lacentral_demo` (42501).
- **#217:** su commit de código `c7a9a99` ya está en develop, así que solo le agrega docs; se puede cerrar o mergear.

### 30/11/2026 · cierre del código del Sprint 7 (en curso)

- **D-S7-30 · decisión técnica (30/11/2026, D-S7-13):**
  - El comparador también tiene que excluir los códigos retirados (D-S7-25). Ese filtro va en un PR propio, `fix/comparador-retirados`, sobre el #212 y el #214.
  - **Por qué no va en el #213:** el #213 no tiene el re-scaffold del 17.
  - **Merge:** después de los dos.
- **D-S7-31 · decisión técnica (30/11/2026, D-S7-13), 058:**
  - **Una línea sin alícuota va al 21 %** (D-S7-29). La pantalla y la lectura del PDF proponen la alícuota del artículo (CA-003), y el servidor no la busca.
  - **Cambio de alícuota del artículo:** tiene su propio endpoint, `PUT /api/articulos/{id}/alicuota-iva`. Lo pueden usar ADMINISTRADOR y OPERADOR, porque es un dato común.
  - **Lista de alícuotas:** `GET /api/iva/alicuotas`, que la lee de la configuración `Iva:Alicuotas`. Si la configuración no la trae, son 21 y 10,5.
  - **La 058 va en tres PR:**
    - 058a: artículo, factura y totales.
    - 058b: nota de crédito y PDF.
    - 058c: pantallas.
- **D-S7-33 · decisión de negocio (02/12/2026, Sergio vía Santi), 058:**
  - **La devolución toma el IVA que la línea tenía en la factura** («el mismo IVA que tenía en la factura»).
  - **Si el artículo está en varias facturas de la nota, manda la de fecha de emisión más reciente.** Si dos tienen la misma fecha, manda la última cargada.
  - **Nota sin factura:** no hay. CA-001 exige al menos una factura (`SinFacturas_Invalido`), así que no se programa ese caso.

- **Avance 30/11/2026:**
  - Re-verificaciones: **#214 APTO** (ronda 2, `3ba3279`) y **#213 APTO** (ronda 2, `4f225a7`).
  - **058a** (`feature/194-alicuotas-iva`): suite sobre `f4c4414`, 929/929.
  - **058b** (`feature/194-alicuotas-nc`, sobre la 058a): `dc57311` rojo y `8d88da0` verde.
  - **058c** (`feature/194-alicuotas-pantallas`, sobre la 058b): `63378f5` rojo y `56a8046` verde. Frontend 431/431.
  - Queda abierta la **PS-06**: las percepciones de una devolución parcial.
- **Avance 01/12/2026:** #209 NO APTO en ronda 1 (M14, `UltimoProveedorId` en la anulación con costo cambiado a mano); arreglo `63046ce`, suite 907/907 sobre ese HEAD, ronda 2 en curso. Santi mergea cada PR apenas queda APTO con su base en develop.
- **#209 APTO** (verificador ronda 2 + auditor, 01/12), suite 907/907 sobre `63046ce`: listo para mergear.
- **#213 APTO** (verificador ronda 2 + auditor, 01/12), suite 910/910 sobre `4f225a7`: listo para mergear. #214 (solo frontend) detrás.
- **#215 APTO** (verificador + auditor, 01/12), suite 897/897 y frontend 416/416 sobre `7e6baa2`: listo cuando el #209 esté en develop.
- **#210 APTO** (ronda 2 + auditor, 01/12), suite 919/919 sobre `3da9e89`: listo para mergear.
- **#211 APTO** (ronda 2 + auditor, 01/12), suite 941/941 sobre `fde4dcf`: listo cuando el #210 esté en develop.
- **#212 APTO** (ronda 2 + auditor, 01/12), suite 971/971 sobre `323e32f`: listo cuando #210 y #211 estén en develop.
- **Deuda C7-08 (auditor #212, 01/12):** carrera en desvincular (consulta y DELETE en dos sentencias; ya declarado shortcut); la ficha del artículo muestra los códigos retirados sin marca; `RetirarCodigoAsync` (HU-ART-03) puede borrar físicamente una fila retirada. Lo decide el equipo.
- **Merges de Santi, 01/12/2026 (merge commit):** #209, #210 y #213 en develop (`97b7ed8`). El #213 tuvo un conflicto en `Program.cs`, que se resolvió en GitHub.
  - **Ojo:** el #211 y el #212 se mergearon en sus bases apiladas, no en develop. El #211 entró en `feature/126-candidatos-vinculacion` (`2a6d82a`) y el #212 en `feature/127-vincular` (`3ca2e53`). Para llevarlos a develop hace falta un PR `feature/127-vincular → develop`.
  - El 17 va a la real recién cuando ese PR esté en develop.
- **#214:** retargeteado a develop, frontend 437/437 sobre `6a233f6`. Listo para mergear.
- **#215 listo para mergear** (01/12): merge de develop `1846538`, filtrado 16/16, retargeteado a develop.
- **#222 (`feature/127-vincular → develop`) listo para mergear:** lleva la 054a y la 054b a develop. Suites sobre `6b8886f`: 996/996 y 435/435.
- **#221** (comparador sin retirados): `verificador-tdd` APTO; suites sobre `4d158e9`: 997/997 y 447/447; auditor en curso. Va después del #222 y del #214.
- **Script 17 en `lacentral` (la real), después de mergear el #222.** Desde la raíz del repo, en fish. Tiene que decir `backup OK` antes de aplicar y terminar con `NOTICE:  17: TODO OK.`. Es una sola transacción: si corta, no deja nada a medias.
  ```fish
  git fetch origin
  mkdir -p ~/dev/TESIS/backups
  ssh atiz@arch docker exec lacentral_db pg_dump -U lacentral -Fc lacentral > ~/dev/TESIS/backups/lacentral-antes-17.dump
  and test -s ~/dev/TESIS/backups/lacentral-antes-17.dump
  and echo "backup OK"
  and git show origin/develop:backend/db/rescaffold/17_Retiro_Codigo_Y_Copia_Proveedor.sql | ssh atiz@arch docker exec -i lacentral_db psql -U lacentral -d lacentral -v ON_ERROR_STOP=1
  ```
  Si corta con «17: falta el script 16», el 16 no está en la real: se aplica el 16 antes.
- **Deuda C7-07 (auditor #209, 01/12):** el costo previo se lee sin `FOR UPDATE` (`FacturaCompraRepositorio.cs:46-49`): dos facturas simultáneas del mismo artículo guardan el mismo costo previo, y anular la segunda pierde el costo de la primera. La anulación lee y escribe el costo en dos sentencias. Sin prueba de concurrencia. Lo decide el equipo.
- **Limpieza pendiente:** 3 esquemas `pr110_test_*` huérfanos en `lacentral_test` (sin conexiones), de corridas viejas.

### 30/11/2026 · script 15 y D-S7-29

- **D-S7-29 · decisión técnica (30/11/2026, D-S7-13):**
  - **Dónde se guarda:** la alícuota de IVA es una columna `alicuota_iva NUMERIC(5,2)` en `articulo`, `factura_compra_detalle` y `nota_credito_compra_detalle`. Admite NULL, con CHECK 0..100, y lo que ya existía queda en 21 %.
  - **NULL** es «sin dato» y se lee como 21 %. **0** es exento.
  - **Sin tabla catálogo:** el fixture de pruebas aborta si `public` tiene una tabla que el modelo no conoce, y una tabla nueva dejaría sin pruebas PostgreSQL a todas las ramas sin el re-scaffold del 15.
  - **Lista de alícuotas:** sale de la configuración `Iva:Alicuotas`, así que una nueva no cambia código (058 CA-001).
  - Se aparta de la nota de la proforma de la 058, que proponía un catálogo.
- **Script 15:** escrito, probado (`Script15PostgreSql` 9/9) y ensayado en `feature/194-script-15`. Lo aplica Santi en test y en demo.
- **El 15 está aplicado en `lacentral_test` y en `lacentral_demo`** («15: TODO OK.», Santi, 30/11/2026). **D-S7-29 aprobada** (Santi, 30/11/2026). El 15 y el 17 van a la real cuando se mergeen sus PR, con backup.
**01/12/2026 · recorrido de DoD 10 de #204 y #205 (hecho por Javi el 30/11; reportado, sin captura; el asistente no vio la pantalla).**
- Es posterior al merge: #204 (`1176af0`) y #205 (`80ede7a`) entraron el 27/11.
- Sobre `fab2773` (rama local, sin push): `767fe2d` y `950916b` sobre `develop` `bda2692`. **No se repitió sobre el `develop` actual**, y la demo ya tenía aplicados scripts posteriores a esa base (13 y 16, `b339557`; 17, `62ff2a1`).
- **Demo, que es compartida:** `marcar_en_negro_demo.sql` aplicado por Javi por DBeaver el 30/11. Solo `DEMO-07` queda en negro. Por lectura, volver a correrlo no cambia filas.
- **#204, tres PDF:** presupuesto de Fazio → `DEMO-07` con «Revisar»; ETMAN → sin proveedor (esperado: `DEMO-06` no tiene CUIT en la demo; va en el script de demo aparte); factura A de Fazio → formato no reconocido (hallazgo ya declarado).
- **#205, nota de crédito de proveedor, compras registradas y notas de crédito registradas:** todo bien. **No registrado:** el código de artículo usado en la nota de crédito, y si Expoyer mostró facturas o el aviso de que no tiene. **Sin verificar:** Firefox y Safari.
- **Sin verificar:** los importes contra los PDF; los datos de `lacentral`. **Sin hacer:** el script de demo aparte (ETMAN y Fazio blanco).
### 01/12/2026 · lector de la factura A de Fazio (D-S7-32): verificadores APTO, PR listo para review

- **Hecho** (rama `fix/fco-factura-a-fazio`, desde `7d908f2`): `fcbdb30` (pruebas en rojo) y `680da80` (`LeerFazioFacturaA` en `LayoutsPdf.cs`), `db43853` (más pruebas) y `caf28c4` (limpieza). Cierra el hallazgo «no hay layout para la factura A de Fazio» del 27/11. Sin cambios de esquema, de caso de uso ni de pantalla. **PR en borrador** contra `develop` desde esa rama (Javi autorizó push y PR el 01/12), sin merge.
- **D-S7-32 · 01/12/2026 (Javi):** en la factura A de Fazio el costo sale del **P.Lista con los tres descuentos**, no de la columna Neto, y el descuento por plazo de la condición de venta **no se carga**. D-S6-17 («P. Final») sigue valiendo solo para el presupuesto.
- **Qué lee:** tipo (código `1` → A, `6` → B), número, fecha de emisión, líneas, percepción de IIBB, sucursal sugerida y **solo el CUIT del emisor**. Sin vencimiento (el del texto es el del CAE).
- **Qué queda «Revisar»:** la línea cuyo cálculo no da la columna Neto, con IVA distinto de 21,00 o con más de tres descuentos; las dos percepciones si Subtotal + 21 % + IIBB no da el total o el pie no se reconoce; todas las líneas si su suma no da el Subtotal (una línea que no se leyó).
- **Conocido, sin decidir:** el sistema redondea el costo unitario antes de multiplicar (`CostoUnitario`) y Fazio no: en el PDF real, el total del sistema queda 2 centavos arriba del impreso.
- **Límite:** de la descripción se toma el primer renglón, como en los otros lectores. Hay un solo PDF real de este layout (una hoja, sin percepción de IIBB).
- **Pruebas:** lectura de PDF, `FacturasCompra` y notas de crédito sin PostgreSQL, 329/329, sobre `caf28c4`. PDF real por el lector, fuera del repo: 3 líneas, nada para revisar. Suite completa del backend sobre `50eb81b` (12:13–12:35, rol `lacentral_javi`, build 0/0): `Con error! - Con error:     2, Superado:   918, Omitido:     0, Total:   920, Duración: 20 m 49 s`. Las 2 son del alta de artículo (`CodigoDeOtroArticulo_ConflictoInformandoCual` y `Post_CodigoDeOtroArticulo_409InformandoCual`), ya rojas en `develop` desde el #208 y corregidas en el #217, abierto; repetidas filtradas, fallan igual.
- **Verificadores (02/12):** `verificador-tdd` **APTO** sobre `7d908f2..caf28c4`: 18 mutaciones, ninguna sobrevive salvo la M7b, equivalente (tolerancia de 0,02 a 0,025 con importes en centavos). `auditor-persistencia` **APTO**: el diff no toca persistencia (`LayoutsPdf.cs` es un lector de PDF sin base). Declarado: `db43853` entró después de la producción (sus pruebas no tienen rojo previo verificable); 2 de los 20 rojos de `fcbdb30` son `NullReferenceException` y no fallos de aserción (`LecturaPdfTests.cs:364` y `:387`); `LeerFazioFacturaA` recibe un parámetro `string? _` sin usar; el verificador no comparó el hash `50eb81b` con el HEAD, lo comprobé yo: `git diff --stat 50eb81b..7e003a0` solo toca `docs/sprint07/BITACORA.md` y `docs/sprint07/ESTADO.md`. Las 2 rojas de la suite son heredadas de `develop` y las corrige el #217, sin mergear.
- **Falta antes del merge:** el recorrido DoD 10 en `lacentral_demo` con la factura A real (lo hace Javi; puede mostrar el proveedor sin asignar si el CUIT de la fila 00037 de la demo no coincide), la suite sobre el HEAD final (solo documentación) y review.

**01/12/2026 · rediseño «Mostrador» del frontend (pedido por Javi), claro y oscuro: PR en borrador contra `develop`, sin merge.**
- Rama `feature/rediseño-frontend` desde `develop` `7d908f2`. Solo frontend y documentación. Commit y PR pedidos por Javi el 01/12.
- La corrida de la suite de frontend sobre el último commit, con su hash, va en el cuerpo del PR. Solo Chromium. `ng build` completa con una advertencia: inicial 507 kB contra un presupuesto de 500 kB.
- Recorrido en Chrome headless con una API inventada en memoria, sin base: 112 combinaciones de pantalla, tamaño y tema.
- **Recorrido contra `lacentral_demo` (DoD 10), 01/12, hecho por Javi y reportado («Sí, todo bien»):** el total de una factura cargada a mano coincidió y las demás pantallas funcionaron; el asistente no vio la pantalla. La factura A de Fazio da «formato no reconocido», hallazgo ya declarado.
- **Logo (01/12):** puesto el original, recortado de la pieza con panal que pasó Javi. Posterior al recorrido contra la demo.
- **`verificador-tdd` (02/12):** ronda 1 NO APTO (`7d908f2..c4c85e8`, 17 mutaciones; sobrevivieron M15, M12 y M16: la guarda `if (!panel.open) return;`, el `height` del logo y el `removeEventListener` al destruir). Ronda 2 APTO sobre `5b24062..883aabb`: tres pruebas de caracterización (la producción ya era correcta; eran huecos de cobertura, por eso no hay rojo previo), 7 mutaciones, ninguna sobrevive. Suite de frontend sobre `883aabb`: `TOTAL: 445 SUCCESS`. `ng build`: inicial 507,42 kB contra 500 kB, igual que antes. Sigue declarado: las pruebas del rediseño (`98c09b1`) se escribieron después del código y el orden test→producción no es verificable. `auditor-persistencia`: no aplica.
- **Merge de `develop` `b0a570b` en la rama (02/12):** conflictos solo de documentación. La suite de frontend dio 1 rojo de 468: «Vincular catálogo» y «Comparador de precios» entraron sin ícono de menú. Arreglado en `db9cc4d`; sobre ese commit `TOTAL: 468 SUCCESS`, `ng build` 523,71 kB contra 500 kB (advertencia). Ese commit no pasó por `verificador-tdd`. Las pantallas nuevas de `develop` no se revisaron a la vista con este diseño. Backend sin correr (según el #229, `develop` no compila desde el #223).
- **Falta:** review y merge.
- **Sin hacer:** Firefox y Safari, favicon, `fondo-hex.jpg`.
- No incluye los PR abiertos: al mergear el #214 y el resto hay que sumarles este diseño.


**27/11/2026 · #206 (base_completa con el CHECK de la D10) listo.** Los dos verificadores dieron APTO y la suite sobre `737e4d4` dio 865/865. Deuda C7-06 sin cambios.

**26/11/2026 · `base_completa.sql` con el CHECK de baja de la D10.**
- Rama `fix/base-completa-check-baja` desde `develop`: los 4 `*_baja_coherente` iguales a los de las bases vivas, aviso de
  esquema histórico en el encabezado y `BaseCompletaPostgreSqlTests`. El resto del desfase es deuda (C7-06), sin hacer.
### 29/11/2026 · P7-01 respondida · 027 destrabada (D-S7-26)

Sergio, vía Javi, el 29/11/2026: «Hoy para corregirlo hay que anularla y hacerla nuevamente. Estaría bueno que tenga ambas opciones, para toda la factura y artículo por artículo, ya que quizá hay artículos que sí van a X sucursal. Puede quedar en negativo, lo corrige el admin.»

- **D-S7-26 · 29/11/2026:**
  - **Qué se corrige:** la «ubicación de ingreso» es la sucursal de destino, la interpretación (a).
  - **Cómo:** de dos formas, toda la factura a una sucursal o línea por línea.
  - **Stock:** se mueve, de la sucursal de antes a la nueva. Puede quedar en negativo, como en la anulación (028 CA-003).
  - **Quién:** solo ADMINISTRADOR; un OPERADOR recibe 403.
- **Reestimación:** la 027 pasa de 2 a 5 SP. Además de guardar, mueve stock y tiene dos modos, permisos, el rechazo de lo que no es el destino y una pantalla. El sprint se estira, no se recorta (Santi, 29/11).
- **Sin esquema:** no hay script 18. La línea ya tiene `sucursal_id` (D9), `stock` es por sucursal, y la factura se bloquea contra las notas como en la anulación (D-S6-22).
- **P7-02 sigue abierta:** Javi no sabe lo de la nota de crédito, así que la 058 sigue bloqueada.

### 29/11/2026 · cierre del Sprint 7: PR abiertos, sin merge de este lado

Orden de merge, por pila (cada PR apilado sobre el anterior):
- pila A: #207 → #208 → #210 → #211 → #212;
- pila B: #207 → #209 → #215 (el #215 se apiló sobre el #209 el 29/11, `c5f0249`, para resolver su conflicto en las pruebas de anulación);
- pila C: #213 → #214.

**29/11/2026 · cambio de orden (Santi):** los verificadores van ANTES de los merges, y no se mergea nada sin APTO. Una suite completa por pila, sobre su punta, anotada en el cuerpo de cada PR con el hash, la línea literal y el conteo. Después, los verificadores de cada PR, de a uno y acotados a sus commits. #202 MERGED; #206 OPEN.

| PR | HU | Rama | Estado | Falta |
|---|---|---|---|---|
| #207 | re-scaffold del 13 | `chore/rescaffold-13` | listo | merge |
| #208 | script 16, D-S7-19, re-scaffold del 16 | `chore/rescaffold-16` | listo (PG 46 en verde) | verificadores con el hash de la suite final |
| #209 | 028 CA-002 y 016 CA-004 (D-S7-03) | `feature/028-costo-previo` | listo (PG 96 en verde) | verificadores |
| #210 | 053 | `feature/126-candidatos-vinculacion` | listo (PG en verde) | verificadores |
| #211 | 054a | `feature/127-vincular` | listo (PG 15/16 sobre `46e0d49`; la del reloj corregida en `79625ed`, 1/1) | verificadores |
| #212 | 054b y script 17 | `feature/127-desvincular` | borrador | el 17 aplicado (Santi), re-scaffold, escribir la copia y el código por línea, filtros de retirados, PG |
| #213 | 030 (API del comparador) | `feature/030-comparador-api` | listo (PG 4/4 sobre `15aa392`) | filtro de retirados al juntarse con #212, verificadores |
| #214 | 050, 032, 033, 034 (pantalla) | `feature/050-comparador-pantalla` | listo | DoD 10 en el navegador, verificador-tdd |
| #215 | #195 (D-S7-04) | `feature/195-anulacion-un-admin` | listo (PG 424/424 sobre `d867e1d`) | verificadores |

Suite completa: una sola vez al final, con todo mergeado (Santi, 29/11). Los verificadores se invocan después de esa suite, con su hash, acotados a cada PR.

### 27/11/2026 noche · lo escrito en la franja de Javi y lo que falta correr contra la base

Ni el 13 ni el 16 están aplicados en `lacentral_test` ni en `lacentral_demo` (consulta de solo lectura de las 18:42). Orden: el 13 en test, después en demo, después en la real con respaldo. Después el 16, fuera de la franja de Javi. Los bloques fish están en la bitácora, en «PARA SANTI · 25/11/2026 · script 13 en las tres bases» (rama `feature/s7-script-13`) y en «PARA SANTI · 25/11/2026 · script 16 en las tres bases» (rama `feature/127-vinculacion-esquema`). Durante la franja nada tocó una base: solo se corrieron unitarias (`Base!=PostgreSQL`) y el frontend.

| Rama (sin PR) | Lo que quedó escrito | Corrido | Falta correr |
|---|---|---|---|
| `feature/030-comparador-api` | 050 CA-003: la fila informa si la última corrida **terminada** del scrape de su proveedor quedó en FAILED (una RUNNING no cuenta). | Unitarias 9/9 | PG `CA003_050_LaUltimaCorridaTerminadaFallida…`, la suite completa, los verificadores y el PR |
| `feature/050-comparador-pantalla` | 050 CA-003 en pantalla: el aviso «Falló la última consulta: precio del dd/mm/aaaa». La 034 ya estaba (link «Abrir sitio» con su spec). | Frontend 428/428 | Suite, verificadores, PR (después del 030) |
| `feature/028-costo-previo` (desde el 13) | 028 CA-002 y 016 CA-004: la regla del costo al anular (D-S7-03) como función pura, `CostoAlAnular.Decidir`. | Unitarias 7/7 | 3 PG en `CostoPrevioPostgreSqlTests`. Antes hay que cablear `FacturaCompraRepositorio` (guardar `costo_previo` y `costo_previo_guardado`, y que `AnularConEfectosAsync` use la regla), y eso requiere el re-scaffold del 13 |
| `feature/195-anulacion-un-admin` (desde el 13) | D-S7-04: anula un ADMINISTRADOR solo, con motivo; un OPERADOR recibe 403; sin doble certificación (se borró `DobleCertificacion`). El frontend pide solo el motivo. | Unitarias 568/568, frontend 415/415 | PG y HTTP de la anulación de facturas y de notas (la de notas, recién con el 13 aplicado: `ncc_anulacion_coherente` todavía exige autorizante) |
| `chore/rescaffold-16` (desde `feature/127-vinculacion-esquema`) | D-S7-19 completa sin el scaffold. El retiro es `DELETE …/codigos/{proveedorId}?codigo=…` y borra solo ese código. Alta y modificación chocan por (proveedor, código) con el puerto `ObtenerDuenioCodigoProveedorAsync`; el código interno sigue global. El manejador traduce `codigo_alt_proveedor_codigo_unico`. La ficha distingue dos códigos del mismo proveedor (antes daba NG0955). | Unitarias 582/582, frontend 420/420 | Aplicar el 16, re-scaffold, PG de `ModificarArticuloPostgreSqlTests` (retiro de uno de dos, carrera por par), `RestriccionesUnicasPostgreSqlTests`, `ModificarArticuloApiPostgreSqlTests`, la suite, los verificadores y el PR |

Decisiones técnicas (D-S7-13):
- **D-S7-21 · 27/11/2026:** la regla del costo al anular es una función pura del caso de uso. El cableado en el repositorio espera al re-scaffold del 13, para no escribir contra columnas que el modelo todavía no tiene.
- **D-S7-22 · 27/11/2026:** el código del retiro viaja en la query string y no en la ruta, porque hay códigos con «/». El caso de uso lo normaliza y compara la clave.

La 032 y la 033 siguen esperando la compuerta C1 (L2 todavía no existe en el esquema): no se escribieron.

**25/11/2026 · script 16 (vinculación, D-S7-06 y D-S7-07).**
- **`feature/127-vinculacion-esquema`:** el 16 cambia la unicidad de `articulo_codigo_alternativo` a (`proveedor_id`, `codigo`) y agrega quién vinculó y cuándo. Tiene 8 pruebas PostgreSQL. Lo aplica Santi en las tres bases; el bloque fish está en la bitácora.
- **Técnico (25/11):** la ficha del artículo sigue con un código por proveedor; los códigos extra entran por la vinculación. El PR del re-scaffold del 16 cambia el mapa de `ManejadorExcepcionesGlobal` y `Modificar_ElCodigoChocaEnElMotor…`. Hasta ese PR, con el 16 aplicado en `lacentral_test`, esas dos pruebas dan rojo.
- **Después del 16:** la 053 (candidatos, umbral 0,3) y la 054 (vincular). La C6 queda abierta (D-S7-11).
**27/11/2026 · #202 (script 13) listo para review de Javi.**
- `develop` mergeado (`a05158a`). `auditor-persistencia` ronda 1 NO APTO (dos seeds de pruebas con facturas ANULADA sin quién anuló, que romperían con el 13 aplicado); arreglo `7fd6f8a`, solo pruebas; ronda 2 **APTO**. `verificador-tdd` APTO desde la ronda 2 del 25/11 (`a23c8fb`); `7fd6f8a` no toca producción ni las pruebas del 13.
- Suite completa sobre `7fd6f8a`: `Superado: 879, Total: 879, Duración: 27 m 27 s`.
- **Orden para aplicar en las bases:** primero el 13 (test, demo, real con backup), cuando quieras. El 16 después del 13, nunca de 21:00 a 24:00 de un día en que Javi tenga `lacentral_test`, y solo cuando su PR esté abierto: aplicado en test deja dos pruebas en rojo hasta el re-scaffold del 16.

**25/11/2026 · arranque del Sprint 7 · script 13.**
- **Bitácora nueva:** `docs/sprint07/BITACORA.md` (lo anterior del Sprint 7 está en la del Sprint 6).
- **#201 (re-scaffold del 14) sigue abierto:** no se toca `Proveedor` hasta que entre. Fix E2 y Fix F.3–F.5 son de Javi; los workflows de n8n y el scrape, de Santi (fuera del repo).
- **Script 13** en `feature/s7-script-13`: ensayado, con pruebas, en PR (ver la fila E13). Espera que Santi lo aplique en las tres bases; después, re-scaffold en PR aparte, y recién ahí la 028 y la 016 (D-S7-03) y el #195 (D-S7-04) en código.
- **Sigue:** la 053 y la 054 (vinculación automática por código, después candidatos por pg_trgm). La 054 tiene el CA3 contra la D2 sin decidir: se pregunta antes de construirla.
**27/11/2026 · Fix «Enter sobre un código exacto lo elige» (Javi): PR #205 abierto contra `develop`, esperando revisión de Santi. Tarea terminada de este lado.** *(Mergeado el 27/11, `80ede7a`; ver el bloque del 01/12.)*
- Rama `fix/enter-codigo-exacto` (merges de `develop`: `de068fd` y `5be5732`; al día con `bda2692`). Solo frontend, sin backend ni esquema. Bitácora: `docs/sprint06/BITACORA.md`, bloque del 25/11.
- Commits: `cca1741` (la regla pasa a `compartido/`, sin cambio de comportamiento; su spec es de caracterización), `591a4d4` (specs en rojo) y `0676f4f` (Enter elige en la NCA, compras registradas y notas registradas); `7708097` (rojo) y `59f21ba` (la NCA no agrega dos veces un artículo sin origen).
- Sobre `59f21ba` (26/11): suite de frontend `TOTAL: 408 SUCCESS`, solo Chromium; `ng build` sin advertencias; las dos pruebas de backend del orden «exacto primero», contra `lacentral_test`: 2/2 (no es la suite de backend).
- **27/11 · `verificador-tdd`:** ronda 1 NO APTO (4 mutaciones sin cubrir), arreglado solo con pruebas en `60ccf7e`; ronda 2 **APTO**. Suite de frontend sobre `60ccf7e`: `TOTAL: 417 SUCCESS`, solo Chromium; `ng build` sin advertencias.
- **27/11 · doble Enter en el proveedor de la NCA** (pedido por Javi): `b171fd9` (rojo) y `d01c064` (guarda). `verificador-tdd`: ronda 3 NO APTO (sobrevivía la mutación M4, la guarda comparando por referencia en lugar de por id, porque el spec devolvía el mismo objeto), arreglado en `b1ddce0`, solo pruebas; reverificación **APTO**. Suite de frontend sobre `b1ddce0`: `TOTAL: 419 SUCCESS`, solo Chromium; `ng build` sin advertencias.
- **Deuda de este fix (no bloqueante):** `quitarLinea` y `cambiarProveedor` no limpian el aviso de repetido de la NCA. Por lectura, sin probar: dos búsquedas de proveedor que respondan en orden inverso dejan el primero; las facturas de un proveedor que lleguen tarde se muestran bajo el elegido después.
- **Anterior a este fix:** la NCA no tiene botón para reintentar las facturas (se reintenta con «Cambiar»); en la factura de compra un segundo Enter vuelve a proponer el comprobante habitual.
- **Para el cuerpo del PR, comportamiento que cambia aparte del Enter** (confirmado por Javi, 26/11): en la NCA el clic tampoco agrega dos veces un artículo mientras la primera línea no tiene origen.
- **A confirmar (sin implementar):** normalizar los códigos de proveedor a 5 dígitos; control de repetido al **cambiar el origen** de una línea en la NCA.
- **Sin verificar:** el recorrido en el navegador (no figura en la bitácora). **Hecho el 30/11.**
- **Abierto:** revisión de Santi del #205, sin merge de este lado (`auditor-persistencia` no aplica); el recorrido de DoD 10 en el navegador contra `lacentral_demo`; el conflicto en este archivo entre #204 y #205, que se resuelve mergeando `develop` en la rama que entre segunda y conservando los dos bloques. *(Cerrado: #204 y #205 mergeados el 27/11; recorrido hecho el 30/11.)*
**27/11/2026 · Fix E2: PR #204 abierto, esperando revisión de Santi. Cerrado de nuestro lado.** *(Mergeado el 27/11, `1176af0`; ver el bloque del 01/12.)*
- **PR #204** (`fix/proveedor-razon-social-exacta` → `develop`), abierto el 27/11, sin merge. Código en `2d008a0`, script de demo en `782a871` y después solo documentación. Verificadores dados por válidos por Javi (detalle en «Fix E2 · implementado según la D-S7-12»).
- **Suite completa sobre `ec3d0ee`** (27/11, 10:35–10:53, pedida por Javi): `Correctas! - Con error:     0, Superado:   864, Omitido:     0, Total:   864, Duración: 17 m 38 s`. Build limpio 0/0; 0 conexiones de otros roles en las muestras de antes y durante.
- **Deuda:**
  - `marcar_en_negro_demo.sql` sin aplicar (lo aplica Javi o Santi). **Aplicado el 30/11.**
  - Recorrido de DoD 10 con PDF reales contra `lacentral_demo`, pendiente. **Hecho el 30/11.**
  - Issue de la factura A de Fazio sin abrir (lo decide Javi).
  - Alta en negro: la app no puede dar de alta ni marcar un proveedor en negro.
- El nombre del titular de «cuenta y orden» y los CUIT no entran al repo.

**25/11/2026 · el 14 aplicado en las tres bases y su re-scaffold en PR.**
- **#197 (script 14, Fix F) mergeado (`54569b8`)** antes que el #200; el #200 se destrabó con merge de `develop` y está mergeado (`07fd8e7`).
- **El 14 está aplicado** (Santi, 25/11) en `public` de `lacentral_test`, en `lacentral_demo` y en `lacentral`, con «14: TODO OK.» en las tres. Backup de la real antes: `~/dev/TESIS/backups/lacentral-antes-14.dump`.
- **Re-scaffold del 14** en `chore/rescaffold-14` (`99d6320`) contra `public` de `lacentral_test`: solo `VencimientoModo` y `VencimientoDias` en `Proveedor` y su configuración en `LaCentralDbContext.cs` (+18 líneas, sin cambios de finales de línea). **PR #201.** Suite completa sobre `4064b1e`: **858/858**, 0 advertencias. Sin verificadores (no hay lógica nueva).
- **Sigue:** Fix F.3–F.5 (usar el vencimiento por proveedor), que esperaba el 14 aplicado y este re-scaffold.

**24/11/2026 (tarde) · el #198 entró por el #199.**
- **El #198 se mergeó a una rama muerta (24/11/2026):** lo mergearon contra `docs/sprint06-cierre-correcciones` (`8521ae7`),
  cuando el #193 ya había entrado a `develop`, así que sus commits no llegaron a `develop`. Entran por el #199:
  `origin/docs/sprint07-apertura` mergeada en `feature/128-catalogo-scrape` (`e0f68d5`, sin rebase) y el #199
  retargeteado a `develop`. `git log origin/develop..HEAD` trae los commits del #198.
- **El 12 ya está aplicado** (Santi, 24/11) en `public` de `lacentral_test` y en `lacentral_demo`. El rol `lacentral_n8n`
  ya tiene clave (no se anota). Suite completa sobre `e0f68d5` contra `public` de `lacentral_test`: **858/858**, 0
  advertencias (40 más que la anterior porque entró el Fix E, #196, desde `develop`).
- **#199 mergeado (`0633b3b`).** Re-scaffold contra `public`: 0 diferencias de modelo (`chore/rescaffold-12`, suite 858/858 sobre `f353c36`). Santi tiene el bloque fish de lo que sigue.
- **Falta (Santi, con el bloque fish del 24/11):** el 12 en `lacentral` (con backup antes) y borrar `nc057_fuente`, `c2_fuente` y
  `c2_ensayo_e6807bae` de `lacentral_test`.

**24/11/2026 · C2 en PR (#128, `feature/128-catalogo-scrape`).**
- Script 12, `docs/sprint07/CONTRATO-N8N.md` (las siete sentencias de n8n, de una línea), proforma 055 v2.0. Suite
  completa sobre `d57efa0` contra la copia descartable `c2_ensayo_e6807bae`: **818/818**, 0 advertencias.
  `verificador-tdd` APTO en la ronda 3 (rondas 1 y 2 NO APTO, arreglado solo en test); `auditor-persistencia` APTO en la
  ronda 2 (la 1 encontró que un e) tardío vencía lo leído por una corrida nueva; arreglado con rojo antes).
- **Espera a Santi:** aplicar el 12 (bitácora, «PARA SANTI · 23/11 · script 12»: `c2_fuente` en `lacentral_test`,
  `public` de `lacentral_demo`, clave de `lacentral_n8n`) y armar el workflow con el contrato. Después del merge: el 12
  en `public` de `lacentral_test` y en `lacentral`, re-scaffold contra `public` (tiene que dar 0 diferencias), y se
  borran `c2_fuente` y `c2_ensayo_e6807bae`.
- **Sigue (orden del pedido del 23/11):** D-S7-04 (#195) y D-S7-03 (#9, #23) con el script 13, en borrador en
  `feature/s7-script-13` (`f944258`, sin ejecutar ni probar; exige el 12); después la 058 (#194), que espera la P7-02 y
  el script 15.
- **Numeración (D-S7-05, Santi, 24/11):** 12 = C2 (#199), 13 = anulación, 14 = Fix F (#197, renumerado en `3eef61b`),
  15 = alícuotas.
- **Esperan a personas:** cierre del Sprint 6 (detalle del recorrido de Javi); re-aprobación del #193 (Javi; review
  respondido el 24/11) y merge de #193 → #198 → #199; CA3 de la 054 contra la D2 (equipo); P7-01, P7-02 y P7-03 (Sergio).

---

## Fix E2 · implementado según la D-S7-12 · 26/11/2026

- **La spec del Fix E2 («razón social exacta primero») queda superada por la D-S7-12.** Los bloques anteriores que la describen (`docs/sprint06/ESTADO.md`, 24/11 y 25/11) no se tocan: valen como historia, no como regla vigente.
- **Regla vigente** (`fix/proveedor-razon-social-exacta`, commits `ea6b734`, `8632734` y `00710c0`): elegido a mano > CUIT de un proveedor cargado (un CUIT de proveedor de baja no se reemplaza) > si ningún CUIT del texto pertenece a un proveedor cargado **y el comprobante leído no es A**, el único proveedor ACTIVO con `cuit_simulado = true` cuya razón social contiene el término del layout, siempre «Revisar»; con 0 o 2 o más, nada. Sin cambios de esquema ni de frontend.
- **«No es A» incluye el tipo no reconocido** (código de ARCA que el lector no traduce): hoy se asigna. A confirmar.
- **Datos:** los pares blanco/negro de `cuit_simulado` se verificaron **solo en `lacentral_test`** (25/11, solo lectura). **`lacentral` (la real) está sin verificar.**
- **Demo:** `backend/db/demo/marcar_en_negro_demo.sql` marca **solo a Fazio** (`DEMO-07`) desde `782a871` (cambio de Javi, 26/11/2026: salen Expoyer y ETMAN, este se decide aparte); **sin aplicar** (lo aplica Javi o Santi). Un PDF de ETMAN no asigna proveedor por razón social. *(Aplicado el 30/11; ver el bloque del 01/12.)*
- **Deuda (va también en el cuerpo del PR):** un proveedor en negro no se puede dar de alta ni marcar desde la app: la app no escribe `cuit_simulado` y queda en `false`; hoy se corrige por SQL.
- **PR #204** abierto el 27/11, esperando revisión de Santi; sin merge. Verificadores corridos: ver abajo. *(Mergeado el 27/11.)*
- **Ronda posterior al APTO (26/11/2026):** `f71533e` (prueba de caracterización: `ActualizarAsync` no toca `cuit_simulado`) y `2d008a0` (salen dos cláusulas inalcanzables que ya estaban en `develop`). Suite completa sobre `2d008a0`: `Con error! - Con error:    95, Superado:   769, Omitido:     0, Total:   864, Duración: 1 h 17 m` (89 de Npgsql y 6 «transient failure», #190); reintento de los 95: `Correctas! - Con error:     0, Superado:    95, Omitido:     0, Total:    95`.
- **Verificadores:** ronda 1, `verificador-tdd` y `auditor-persistencia` APTO. Ronda 2, `verificador-tdd` APTO sobre `f71533e` y `2d008a0`; `auditor-persistencia` sin bloqueantes sobre `782a871`.
- **Deuda:** el tipo `string` no impide una razón social vacía en un layout nuevo; hay que sumarlo a `CadaLayoutAportaSuRazonSocial`.
- **Deuda de la demo:** `lacentral_demo` ya tiene `00037` «NESTOR FAZIO S.A.», activo y con CUIT (sin comprobar que sea el real); por esa fila, volver a correr `sembrar_proveedores_pdf.sql` cortaría (deducido, sin ejecutar), y su comentario describe la regla anterior.
- **Compartida:** los tres esquemas `pr110_test_*` de `lacentral_javi` que quedaron huérfanos tras la suite del 26/11 (`959576…`, `9f995e…`, `ef4770…`) **se borraron el 27/11, 3 de 3**. Quedan en `lacentral_test` los de `lacentral_santi`: `demo_ensayo_c3` y tres `pr110_test_*` (`2264c6…`, `691bc5…`, `7c31ee…`), **a resolver por Santi**.
- **27/11/2026 · decisiones de Javi:** valen los verificadores del 26/11 (no se relanzan); ningún CUIT entra al repo (es público).
- **27/11/2026 · reintento repetido** de los 95, sobre los binarios de `2d008a0` y sin conexiones de otros roles antes ni después: `Correctas! - Con error:     0, Superado:    95, Omitido:     0, Total:    95, Duración: 7 m 42 s`.
- **27/11/2026 · tres PDF reales por el lector** (`LectorTextoPdf` y `LayoutsPdf`, sin base ni caso de uso completo): presupuesto de Fazio → «Fazio» (texto fijo del layout), tipo B, toma el CUIT del cliente (BOSAC); en `lacentral_demo` ningún proveedor lo tiene (0 de 10, solo lectura). Factura de ETMAN → «ETMAN», tipo A, `descuento4` para revisar. **Factura A de Fazio → ningún layout la reconoce.**
- **Hallazgo fuera de alcance (no se arregla en este PR):** no hay layout para la factura A de Fazio, solo el del presupuesto. El texto sí se extrae; al escribirlo, el CUIT del proveedor es el primero y el de «cuenta y orden», el último. Issue propuesto, sin abrir: lo decide Javi.
- **Sin verificar:** si algún proveedor de `lacentral` tiene el CUIT del cliente (BOSAC no tiene que estar cargado como proveedor); si alguna base tiene los CUIT de esos emisores; importes y percepciones contra los PDF; el recorrido de DoD 10 en `lacentral_demo`. *(El recorrido en `lacentral_demo` se hizo el 30/11.)*
- **Verificación sobre `187ba6a` (26/11/2026):** suite completa `Con error! - Con error:    42, Superado:   821, Omitido:     0, Total:   863, Duración: 1 h 36 m` (los 42, de conexión a la base, #190); reintento filtrado de los 42: 34 superados y 8 fallos; segundo reintento de esos 8: `Correctas! - Con error: 0, Superado: 8, Total: 8`. `dotnet build --no-incremental` en una carpeta de salida limpia: 0 advertencias, 0 errores.
- **Script de demo (`bb87162`, reemplazado por `782a871`: solo Fazio):** aprobado por Javi; **fuera de la corrida de la suite** (commit posterior, ninguna prueba lo ejecuta) y **sin ejecutar**: lo aplica Javi o Santi. Va así declarado en el cuerpo del PR.
- **Deuda (script de demo aparte, no va en este PR):** sembrar los gemelos en blanco con CUIT real (Fazio y Expoyer) y ETMAN, según los PDFs de Javi.
- **Confirmado por Javi (26/11/2026):** un comprobante de tipo no reconocido (`null`) se asigna; la regla es «no es A». Reemplaza el «A confirmar» de más arriba.
- **Riesgo (va en el cuerpo del PR):** un código de ARCA que el lector no traduce, en una factura A real de un proveedor cuyo CUIT no está cargado, caería a la cuenta en negro, con «Revisar».
- **Tipos que traduce el lector de facturas de compra:** ETMAN `01` → A, `06` → B; Expoyer `1` → A, `6` → B; Fazio, siempre B (presupuesto, no lee código). Cualquier otro código, o un código que no se encuentra, da `null`.
