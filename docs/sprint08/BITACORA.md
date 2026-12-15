# Bitácora · Sprint 8

## 12/12/2026 19:30 · Abrir el Sprint 8 (Santi, con Claude)

**Instrucción recibida (verbatim):**
> las pruebas se las dejamos a javi con el padre arranca con el 8 y decime que necesitas para que dejemos cerado el 7 que solo falten las pruebasd

**Plan:**
1. Leer `docs/PLAN-SPRINTS-6-7-8.md`, `CLAUDE.md`, el ESTADO del 7 y las proformas del milestone «Sprint 8».
2. Relevar qué del esquema ya existe para venta, stock y transferencias.
3. Abrir `docs/sprint08/ESTADO.md` con entregable, tablero, compuertas, preguntas y orden propuesto.
4. Proponer el orden de las HU antes de programar.

**Estado:** terminada

- Pasos 1 y 2: plan, ESTADO del 7, proformas 019 a 024, 040, 046 a 048, 051, 052 y `base_completa.sql` +
  `rescaffold/07` leídos. Milestone «Sprint 8»: 13 issues abiertos. El esquema de venta, stock y transferencia ya
  existe (detalle en el ESTADO); no hay código de venta ni de stock.
- Paso 3: `docs/sprint08/ESTADO.md` en borrador, rama local `docs/sprint08-apertura`, sin push.

**BLOQUEADO EN:** OK del orden propuesto, decisión de C4 (equipo) y P8-01 a P8-05 (Sergio y equipo).
- 12/12 19:44 · C4 decidida por Santi (tarjeta de decisión): opción A, sumar `codigo_original` y `marca` sin tocar el código interno. Registrada como D-S8-01 en el ESTADO.
- 12/12 19:47 · Santi aprueba el orden (D-S8-02) y toma las propuestas de P8-02 a P8-05 y un supuesto para P8-01 como provisorias, revisables al final del sprint (D-S8-03). Paso 4 hecho.

- Abierto: P8-01 con Sergio (provisoria).

## 12/12/2026 19:50 · 021 · registro de factura de venta (Santi, con Claude)

**Instrucción recibida (verbatim):**
> toma tus propuestas y las dejamos anotadas, para que al ultimo del sprint 8 de ultima las cambiamos

(Con eso el orden queda aprobado y se arranca con la 021, que es lo primero del orden.)

**Plan:**
1. Spec de la 021 en `docs/sprint08/SPEC-021-REGISTRO-VENTA.md` (solo backend: la pantalla es la 048).
2. Tests en rojo: caso de uso (Moq), repositorio contra PostgreSQL (relee con contexto nuevo, atomicidad) y HTTP.
3. Entidad, puerto, caso de uso, repositorio, controlador y registro en `Program.cs`.
4. Suite completa, `/code-review`, verificador-tdd y auditor-persistencia.
5. ESTADO y PR contra `develop` cuando Santi lo pida.

**Estado:** terminada
- Paso 1: `SPEC-021-REGISTRO-VENTA.md` (R1 a R12, CA → pruebas).
- Paso 2: tests en rojo con el esqueleto (entidad, DTO, puerto, caso de uso y repositorio que tiran `NotImplementedException`, controlador y `Program.cs`). Filtrado `FacturasVenta|FacturaVenta`: `Failed: 52, Passed: 1, Total: 53`. El que pasa es `Post_SinSesion_401YNoEscribe` (lo frena la autenticación antes del caso de uso: caracterización). PostgreSQL 18 descartable en el contenedor, base armada con `scripts/armar-base-test.sh` (33 tablas).
- Paso 3: `34ffa9a` caso de uso, repositorio (upsert de stock con resta y piso de la columna) y controlador. Filtrado: `Passed: 53, Total: 53`.
- Paso 4a: suite completa sobre `34ffa9a` (PostgreSQL 18 descartable, parte A + rescaffold): `Passed!  - Failed:     0, Passed:  1261, Skipped:     0, Total:  1261`.
- `/code-review` medium sobre `origin/develop...34ffa9a`: 3 importantes y 1 menor. (1) `ConComprobanteFiscal = false` se guardaría `true` por `HasDefaultValue(true)`: **no se reprodujo**; el test contra PostgreSQL lo guarda `false` (queda como caracterización). (2) Deadlock con líneas en distinto orden: rojo por el orden real que anota un trigger, arreglado recorriendo por `ArticuloId`. (3) Línea `null` → 500: rojo, arreglado como 400. (4) `Location` sin GET: igual que en compras (no hay GET por id); queda para la 022.
- `81d1c0e`/`0fbcd0b`: rojo y arreglo. Suite completa sobre `0fbcd0b`: `Passed!  - Failed:     0, Passed:  1264, Skipped:     0, Total:  1264`.
- Corrección de la línea anterior: el commit rojo de los arreglos es `a25d83a` (no `81d1c0e`).
- verificador-tdd sobre `f7c1cee..0fbcd0b`: **APTO**, 22 mutaciones, ninguna viva. Aclara que 47 de los 52 rojos de `28a750b` son por el esqueleto (`NotImplementedException`), no por aserción, y que `UnaLineaNull_Invalido` fue rojo por la `NullReferenceException` del bug.
- auditor-persistencia sobre el mismo alcance: **APTO**. Observación: el test del piso de stock no probaba que se revierta una resta anterior (el orden por artículo hacía fallar primero la línea mala). `a4829b0`: el test ahora pone el piso en el artículo de Id mayor; con la unidad de trabajo mutada (sin transacción) da rojo (comprobado y revertido).
- Suite completa sobre `a4829b0`: `Passed!  - Failed:     0, Passed:  1264, Skipped:     0, Total:  1264`.
- Paso 5: ESTADO actualizado. PR sin abrir: espera el pedido de Santi.

**BLOQUEADO EN:** Santi pide abrir el PR contra `develop` (y 1 approve de Javi o Lauti).

## 12/12/2026 20:35 · 019 · descuento de stock por venta: aviso de la otra sucursal (Santi, con Claude)

**Instrucción recibida (verbatim):**
> hace asi un pr por cada hu no frenes

**Plan:**
1. Repaso de los CA de la 019 contra lo que ya hace la 021 (#245): CA-001, CA-002, CA-004 y CA-005 ya están cubiertos por la 021; falta el CA-003.
2. Spec corta del CA-003: consulta de disponibilidad al cargar la línea (`GET /api/stock/disponibilidad`).
3. Tests en rojo (Moq, PostgreSQL, HTTP), después producción.
4. Suite completa, `/code-review`, verificadores, ESTADO y PR apilado sobre el #245.

**Estado:** terminada
- Paso 1: de la 019, la 021 (#245) ya cubre CA-001 (resta en la salida), CA-002 y CA-004 (negativo permitido, la venta no se bloquea) y CA-005 (sin ubicación de salida → 400). Falta el CA-003: el aviso al cargar la línea.
- Paso 2 (decisión técnica, D-S7-13): `GET /api/stock/disponibilidad?articuloId&sucursalId&cantidad`, solo lectura, reusa la ficha del artículo (`IConsultaArticulosRepositorio`). Faltante = cantidad − max(existencia, 0). «La otra sucursal» = las que tienen el faltante ENTERO, nunca Reclamos. Espacio de nombres `Existencias` (`Stock` choca con el modelo `Stock`).
- Paso 3a: tests en rojo con el esqueleto. Filtrado `Disponibilidad`: `Failed: 16, Passed: 1, Total: 17` (14 por `NotImplementedException`, 2 HTTP por aserción; pasa el 401, caracterización).
- `f212adc` producción. Filtrado 17/17. Suite completa sobre `f212adc`: 1281/1281.
- `/code-review` medium sobre `92fe4b8...f212adc`: 4 menores. Arreglados con rojo (`d471930`, que además pasa la firma a nullable delegando en la lógica vieja) y arreglo (`0e48898`): cantidad que la venta no aceptaría, aviso con existencia negativa, parámetros faltantes → 400. El 4.º (la salida válida se decide distinto que en la venta) queda como está: las dos excluyen solo Reclamos.
- Suite completa sobre `0e48898`: 1285/1285. verificador-tdd ronda 1 (`92fe4b8..0e48898`): **NO APTO**, vivas L63 (`e.SucursalId != salidaId` → `true`) y L75 (`< 0m` → `<= 0m`). Rojo de `d34a343`: por esqueleto, no por aserción.
- `96d8eac`: 4 tests de caracterización (la salida no se ofrece a sí misma, aviso con 0, con decimales y sin artículo). Suite completa sobre `96d8eac`: `Passed!  - Failed:     0, Passed:  1289, Skipped:     0, Total:  1289`. verificador-tdd ronda 2 (`0e48898..96d8eac`): **APTO**. auditor-persistencia (`92fe4b8..96d8eac`): **APTO** (solo lectura).
- Paso 4: ESTADO al día, PR apilado sobre el #245.
- Abierto: nada de la 019; el CA-003 en pantalla va en la 048.

- (021) Santi pidió el PR: #245 contra `develop`, con Javi y Lauti de reviewers. CI verde (backend y frontend). Abierto: el approve.

## 12/12/2026 20:55 · 020 · transferencia entre sucursales (Santi, con Claude)

**Instrucción recibida (verbatim):**
> hace asi un pr por cada hu no frenes

**Plan:**
1. Spec corta: `POST /api/stock/transferencias`, reglas de la 020 y P8-05 (sin negativo en el origen, provisoria D-S8-03).
2. Tests en rojo (Moq, PostgreSQL con relectura, atomicidad y carrera del origen, HTTP con 405 para editar/borrar).
3. Entidad, puerto, caso de uso, repositorio, endpoint.
4. Suite completa, `/code-review`, verificadores, ESTADO y PR apilado sobre el #246.

**Estado:** terminada
- Paso 1 (decisiones técnicas, D-S7-13): `POST /api/stock/transferencias`. Reclamos vale como origen y destino (HU-FCO-07 CA-008: a Reclamos se llega por transferencia). Sin negativo en el origen (P8-05, provisoria): validación previa que informa la diferencia y, al escribir, `UPDATE … WHERE cantidad >= x` (si otra operación bajó el origen entretanto, Invalido y no queda nada). Las filas de stock se toman en orden (artículo, sucursal) para que dos transferencias opuestas no se traben. Sin edición ni borrado (CA-005).
- Paso 2: tests en rojo con el esqueleto. Filtrado `Transferencia`: `Failed: 28, Passed: 2, Total: 30` (25 por `NotImplementedException`; pasan el 401 y `EditarOBorrar_NoExiste`, caracterización: no hay rutas).
- Paso 3: `3688f44` caso de uso, repositorio y endpoint. En el mismo commit se ajustó la consulta del test de orden de bloqueo: un upsert dispara BEFORE INSERT y BEFORE UPDATE sobre la misma fila y la anotaba dos veces. Filtrado `Transferencia`: 30/30. Suite completa sobre `3688f44`: `Passed!  - Failed:     0, Passed:  1319, Skipped:     0, Total:  1319`.
- (021) Lo abierto del bloque de la 021 es el approve del #245; la línea quedó por error bajo el bloque de la 019 (señalado por el `/code-review`).
- `/code-review` medium sobre `06941a5...3688f44`: 6 menores. Arreglado: el test de orden ahora cubre dos artículos pedidos al revés y en los dos sentidos (sin el `OrderBy` da rojo: comprobado y revertido), en commit aparte; y estas líneas de bitácora. Se dejan como en compras y ventas (convención del repo): validar datos antes que la sesión, `Location` sin GET, y la FK de un usuario borrado con token vigente (500).
- verificador-tdd ronda 1 (`06941a5..b090d09`): **NO APTO**, viva `TransferenciaRepositorio.cs:87` (sin el `WHERE` del tope del destino sigue verde; el desborde 22003 llegaría como 500). Los 28 rojos de `cbe7693` son por el esqueleto (3 se ven como aserción, pero vienen de la `NotImplementedException`).
- verificador-tdd ronda 2 (`b090d09..667174c`): **APTO**; anota que el borde `<` → `<=` del tope no tenía test. Ajustado: el destino queda en 999.999.999 y la suma da justo 10^9 (con `<=` da rojo: comprobado y revertido).
- Suite completa sobre `cf74f81`: `Passed!  - Failed:     0, Passed:  1320, Skipped:     0, Total:  1320`. auditor-persistencia (`06941a5..cf74f81`): **APTO** (observación: no se probó un 40P01 con dos transacciones reales, solo el orden de las filas).
- Paso 4: ESTADO al día y PR apilado sobre el #246.
- Abierto: nada de la 020; la pantalla es la 047.

## 13/12/2026 · 024 · anulación de factura de venta (Santi, con Claude)

**Instrucción recibida (verbatim):**
> hace asi un pr por cada hu no frenes

**Plan:**
1. Spec corta: `POST /api/facturas-venta/{id}/anulacion`, como la anulación de compra (028); P8-04 provisoria (D-S8-03): solo ADMINISTRADOR, con motivo.
2. Tests en rojo (Moq, PostgreSQL con relectura, atomicidad CA-005 con trigger, doble anulación simultánea, HTTP).
3. Puerto, caso de uso, repositorio, endpoint.
4. Suite completa, `/code-review`, verificadores, ESTADO y PR apilado sobre el #247.

**Estado:** terminada
- Paso 1 (decisiones técnicas, D-S7-13): `POST /api/facturas-venta/{id}/anulacion` con `{ motivo }`, 204. Orden de guardas como la 028: sesión (401) → ADMINISTRADOR (403, P8-04) → motivo (400, CA-002) → existe (404) → activa (409, CA-004). Escritura en la unidad de trabajo: la cabecera pasa a ANULADA solo si sigue ACTIVA (dos anulaciones simultáneas no devuelven dos veces) y después se suma a la sucursal de salida la cantidad de cada línea, en orden de artículo (CA-001). Si la suma no entra en `stock.cantidad`, Invalido y no queda nada (CA-005). CA-003 lo resuelve el índice parcial (ya probado en la 021); acá se prueba el recorrido anular → registrar con el mismo número. CA-004 «modificarla» se cubre en la 023.
- Paso 2: tests en rojo con el esqueleto. Filtrado `AnularFacturaVenta|FacturasVentaApi`: `Failed: 26, Passed: 5, Total: 31` (las 4 de la 021 siguen verdes; pasa `Anular_SinSesion_401`, caracterización: lo frena el `[Authorize]`). Los rojos son por `NotImplementedException` (los HTTP, por el 500 que deja).
- Paso 3: `f2f06f3` caso de uso, repositorio y endpoint. Filtrado: 31/31. Suite completa sobre `f2f06f3`: `Passed!  - Failed:     0, Passed:  1347, Skipped:     0, Total:  1347`.
- `/code-review` medium sobre `6cac4fd...f2f06f3`: 3 menores. Arreglados: (1) la guarda de pedido nulo no era alcanzable (el binding de `[ApiController]` da 400 antes): se borró con su test de `null!` y queda `Anular_SinCuerpo_400` que lo demuestra; (2) sin fila de stock en la salida la anulación quedaba trabada: ahora es upsert como el registro, rojo `3c36294` (por aserción) y arreglo `8af1124`; (3) faltaba la línea del paso 3 (ya estaba escrita, sin commitear).
- Suite completa sobre `8af1124`: `Passed!  - Failed:     0, Passed:  1347, Skipped:     0, Total:  1347`.
- verificador-tdd (`6cac4fd..89c266b`): **APTO**, 17 mutaciones muertas. El rojo de `c8fb482` es por el esqueleto; el único rojo por aserción es el de `3c36294`. auditor-persistencia (mismo rango): **APTO**.
- Paso 4: ESTADO al día y PR apilado sobre el #247.
- Abierto: CA-004 «modificarla» se cubre en la 023; la pantalla es la 048.

## 13/12/2026 · 022 · consulta de facturas de venta (Santi, con Claude)

**Instrucción recibida (verbatim):**
> hace asi un pr por cada hu no frenes

**Plan:**
1. Spec corta: `GET /api/facturas-venta` (listado paginado, como la consulta de compra 026) y `GET /api/facturas-venta/{id}` (la factura con sus líneas: el `Location` de la 021 apunta ahí).
2. Tests en rojo (Moq, PostgreSQL con los filtros reales, HTTP).
3. DTOs, puerto, caso de uso, repositorio, endpoints.
4. Suite completa, `/code-review`, verificadores, ESTADO y PR apilado sobre el #248.

**Estado:** terminada
- Paso 1 (decisiones técnicas, D-S7-13): filtros opcionales y combinables `clienteId`, `numero` (exacto, sin espacios en los bordes), `desde`/`hasta` (fecha de la factura, inclusive), `pagina`/`tamanoPagina` (1..100). Orden: fecha más reciente primero, después Id. Cada fila trae cliente, sucursal de salida, medio de cobro, total (suma de los subtotales redondeados a 2, como la 021) y `anulada` (CA-005). Sin resultados → 200 con la página vacía; el mensaje «sin resultados» lo muestra la pantalla (048), como en compras. El detalle trae además OC, móvil, comprobante fiscal, motivo y fecha de anulación, y las líneas con código y nombre del artículo. Roles: ADMINISTRADOR y OPERADOR.
- Paso 2: tests en rojo con el esqueleto. Filtrado `ConsultarFacturasVenta|FacturasVentaApi`: `Failed: 33, Passed: 11, Total: 44` (29 por `NotImplementedException`, 4 HTTP por el 500 del esqueleto; pasan los 10 HTTP de la 021 y la 024 y `Consultas_SinSesion_401`, caracterización del `[Authorize]`).
- Paso 3: `30d5f30` DTOs, caso de uso, repositorio y endpoints. Filtrado: 44/44. Suite completa sobre `30d5f30`: `Passed!  - Failed:     0, Passed:  1381, Skipped:     0, Total:  1381`.
- `/code-review` medium sobre `017a8fe...30d5f30`: 3 menores, sin bugs. Arreglados: la línea del paso 3 (ya escrita, sin commitear) y el 403 que faltaba declarar en los dos GET (solo metadatos de OpenAPI). Queda como en compras: la ruta `{id}` sin `:int` (un id no numérico da 400, no 404).
- Suite completa sobre `5e14eda`: `Passed!  - Failed:     0, Passed:  1381, Skipped:     0, Total:  1381`. verificador-tdd (`017a8fe..5e14eda`): **APTO**, 22 mutaciones muertas; el rojo de `b527e9e` es por el esqueleto. auditor-persistencia (mismo rango): **APTO**.
- Paso 4: ESTADO al día y PR apilado sobre el #248.
- Abierto: el mensaje «sin resultados» y la consulta en pantalla van en la 048. Para el equipo: buscar por un número que tiene una anulada y una activa devuelve las dos (la anulada marcada); el CA-001 dice «exactamente una».

## 13/12/2026 · 023 · modificación acotada de factura de venta (Santi, con Claude)

**Instrucción recibida (verbatim):**
> hace asi un pr por cada hu no frenes

**Plan:**
1. Spec corta: `PUT /api/facturas-venta/{id}` con los datos administrativos; P8-02 provisoria (D-S8-03): cambiar la salida mueve el stock.
2. Tests en rojo (Moq, PostgreSQL con relectura, atomicidad, carrera con la anulación, HTTP).
3. Puerto, caso de uso, repositorio, endpoint.
4. Suite completa, `/code-review`, verificadores, ESTADO y PR apilado sobre el #250.

**Estado:** terminada
- Paso 1 (decisiones técnicas, D-S7-13): «ciertos datos administrativos» = sucursal de salida (CA-001), orden de compra y móvil. **Supuesto, para el equipo:** número, fecha, medio de cobro y comprobante fiscal no se tocan (se anula y se rehace, como el detalle). PUT reemplaza los tres: OC o móvil vacíos quedan en null. ADMINISTRADOR y OPERADOR (dato común). CA-002: si el pedido trae `lineas`, 400 («se anula y se vuelve a cargar»). CA-003: si trae un `clienteId` distinto del de la factura, 400; igual, se ignora. CA-004: anulada → 409. La factura se lee con `FOR UPDATE` dentro de la unidad de trabajo, así una anulación simultánea no se cruza con el movimiento de stock. P8-02: si cambia la salida, cada línea vuelve a la vieja y se descuenta de la nueva (puede quedar negativa, HU-STK-03), en orden (artículo, sucursal) como la transferencia; si no entra en la columna, Invalido y no queda nada.
- Paso 2: tests en rojo con el esqueleto. Filtrado `ModificarFacturaVenta|FacturasVentaApi`: `Failed: 30, Passed: 16, Total: 46` (26 por `NotImplementedException`; 3 HTTP por el 500 del esqueleto; la de atomicidad atrapa la `NotImplementedException` y falla al buscar «falla forzada»). Pasan los 15 HTTP anteriores y `Put_SinSesion_401` (caracterización del `[Authorize]`).
- Paso 3: `48e997c` caso de uso, repositorio y endpoint. En el mismo commit se arregló una relectura del test CA001 (proyectaba `ValueTuple.Create` dentro de la consulta y Npgsql no lo lee: falla de la prueba, no del código). Filtrado: 46/46. Suite completa sobre `48e997c`: `Passed!  - Failed:     0, Passed:  1412, Skipped:     0, Total:  1412`.
- `/code-review` medium sobre `79d3c11...c4302f4`: 1 importante y 5 menores. Arreglado el importante: un PUT con solo la salida borraba la OC y el móvil; ahora ausente (null) queda como está y vacío borra. Rojo por aserción `86a443a`, arreglo `42f8a89`. ESTADO se actualiza antes del push. Quedan, declarados en el PR: campos que el pedido no conoce (número, fecha, medio de cobro) se ignoran con 204, como en el resto de la API; la modificación no deja rastro de quién la hizo (pide columna nueva: lo decide el equipo); la salida válida se lee fuera del bloqueo (marcar una sucursal como Reclamos en medio no es un caso real); el test de la carrera usa una espera de 300 ms, como los de la 021 y la 024.
- Suite completa sobre `42f8a89`: `Passed!  - Failed:     0, Passed:  1414, Skipped:     0, Total:  1414`.
- verificador-tdd ronda 1 (`79d3c11..41fba3f`): **NO APTO**, viva `FacturaVentaRepositorio.cs:226` (la guarda de misma salida → `false` seguía verde: +x y −x dan neto cero). Alcanzable: con la fila en el tope, corregir solo la OC daba Invalido. `95ad923`: test con el stock en 999.999.999,999 y la misma salida (sin la guarda da rojo: comprobado y revertido).
- Suite completa sobre `95ad923`: `Passed!  - Failed:     0, Passed:  1415, Skipped:     0, Total:  1415`. verificador-tdd ronda 2 (`41fba3f..a5d462c`): **APTO**. auditor-persistencia (`79d3c11..a5d462c`): **APTO** (observa que la carrera inversa, modificación primero y anulación después, no tiene test; por análisis la anulación devuelve a la salida nueva).
- Paso 4: ESTADO al día y PR apilado sobre el #250.
- Abierto, para el equipo: qué otros datos administrativos se corrigen (hoy solo salida, OC y móvil) y si la modificación deja rastro de quién la hizo (pide columna). La pantalla va en la 048.

## 13/12/2026 · 048 · pantallas de facturas de venta (Santi, con Claude)

**Instrucción recibida (verbatim):**
> hace asi un pr por cada hu no frenes

**Plan:**
1. Partir la 048 (5 SP) en dos PR con sentido propio (CLAUDE.md, «PR chicos»): **048a** carga de la factura de venta (CA-001 a CA-004) y **048b** ventas registradas: consulta, anulación y modificación (CA-005, y la 022/023/024 en pantalla). El CA-005 de compra ya muestra el aviso de anulación en `compras-registradas`; se revisa en la 048b.
2. 048a: specs en rojo con la pantalla vacía, después la pantalla, siguiendo `docs/diseno/SISTEMA-VISUAL.md` y la mecánica de la factura de compra.
3. Suite de frontend, `/code-review`, verificador-tdd (sin auditor: no toca backend), ESTADO y PR apilado sobre el #251.

**Estado:** terminada
- Paso 1 (decisiones técnicas, D-S7-13): módulo nuevo «Factura de venta» (`/factura-venta`, ADMINISTRADOR y OPERADOR). Cliente por código o nombre (Enter sobre el código exacto elige). Número a mano (P8-03), fecha abreviada como en compras (arranca en hoy), salida (sin Reclamos; arranca en la de la sesión), medio de cobro (dominio de la 021), OC, móvil y comprobante fiscal. Artículo por nombre o código, con Enter exacto y coincidencias mientras se escribe (CA-002). Precio propuesto según el medio de cobro (P8-01, supuesto: EFECTIVO y TRANSFERENCIA → EfectivoTransferencia, el resto → Lista; editable). Subtotal y total en pantalla, redondeados como la API, sin campo editable (CA-001). Al cargar o cambiar la cantidad de una línea, `GET /api/stock/disponibilidad` y su aviso debajo de la línea; se puede seguir (CA-003). Sin líneas, «Registrar» no se habilita y no viaja nada (CA-004). Baseline de frontend: 510/510.
- Paso 2a: specs en rojo con el esqueleto (la pantalla existe con métodos vacíos y sin plantilla). `factura-venta.spec.ts`: `Executed 25 of 25 (25 FAILED)`, todas por aserción o por un pedido HTTP que no llega.
- Paso 2b: `5ae7cbd` pantalla, cliente de API y módulo. Los tres specs que enumeran el menú (`app.spec.ts` ×2, `acceso.spec.ts`) suman «Factura de venta», después de las notas de crédito. `factura-venta.spec.ts`: 25/25. Suite de frontend: `Executed 535 of 535 SUCCESS`. `ng build`: verde (el aviso de presupuesto del bundle ya estaba: 535,5 kB antes, 550,7 kB ahora).
- `/code-review` medium sobre `80c828f...5ae7cbd`: 4 importantes y 5 menores, todos arreglados. Importantes: una línea sin precio viajaba como $ 0 (venta gratis); Enter en cualquier campo enviaba el formulario; el redondeo en float podía dar un centavo menos que la API (0,015 × 1035 → 15,52 en vez de 15,53; ahora en enteros con BigInt); si la ficha no llegaba, la línea no consultaba la disponibilidad. Menores: sin salida mandaba la sucursal 0, la salida de la sesión fuera de las posibles quedaba oculta, «Cargar otra factura» no limpiaba todo, las sugerencias viejas quedaban al acortar el texto, y la línea del paso 2b (ya escrita). Rojo `93b786e` (10 por aserción, salvo el de Enter, que fallaba por un selector: `[name]` de NgModel no llega al DOM; se corrigió el selector en `a5dc5a6` y se comprobó el rojo por aserción sacando el arreglo y volviéndolo a poner). Arreglo `a5dc5a6`. `factura-venta.spec.ts`: 35/35. Suite de frontend: `Executed 545 of 545 SUCCESS`. `ng build` verde.
- Verificador-tdd ronda 1 sobre `623a1f5..7789adf`: NO APTO por dos mutantes vivos en `factura-venta.ts`: `if (this.errorFecha())` → `false` (ningún test registraba con una fecha mal tipeada) y `r.total` → `this.total()` (el total del stub coincidía con el de la pantalla). Además pide declarar en el PR que los specs del menú entraron en el mismo commit que `modulos.ts`, y que 20 de los 25 rojos iniciales se cortaban en helpers. `b5389a7`: dos tests de caracterización (fecha `31/02` no viaja y pide corregirla; el total informado es el de la API, 1.234,50). Cada uno se vio en rojo aplicando su mutante y en verde al restaurar producción. Suite de frontend sobre `b5389a7`: `Executed 547 of 547 SUCCESS`.
- Verificador-tdd ronda 2 sobre `7789adf..b5389a7`: **APTO**, 2 de 2 mutantes muertos por aserción (`spec.ts:518` y `:530-531`). ESTADO: fila de la 048 y PRÓXIMA SESIÓN. Se pushea la 048a y se abre su PR apilado sobre el #251; el bloque sigue en curso hasta la 048b.
- Cierre: la 048b siguió en su propio bloque (abajo); con los dos PR la 048 queda completa del lado del código.

## 13/12/2026 · 048b · ventas registradas y CA-005 (Santi, con Claude)

**Instrucción recibida (verbatim):**
> hace asi un pr por cada hu no frenes

**Plan:**
1. Rama `feature/048b-ventas-registradas` sobre la 048a (#252). Segunda y última parte de la 048 (bloque de arriba): consulta, anulación y modificación de ventas en pantalla, y el CA-005 («muestra el resultado de la reversión de existencias y precios») para la venta y para la compra.
2. Decisiones técnicas: pantalla nueva «Ventas registradas» (`/ventas-registradas`, ADMINISTRADOR y OPERADOR) con la mecánica de «Compras registradas». Filtros de la 022 (cliente, número, desde, hasta), detalle con líneas, «Modificar» (salida, OC y móvil, 023; las salidas posibles salen de la ficha del primer artículo, como en la carga, porque no hay endpoint de sucursales) y «Anular» solo para ADMINISTRADOR (P8-04; la API igual da 403). CA-005 venta: al anular, lo que volvió al stock de la salida, línea por línea, y que los precios no cambian (la venta no toca el costo). CA-005 compra: para el ADMINISTRADOR, las líneas que salieron del stock (`/destino`) y, de cada artículo, el costo y la Lista que quedaron (ficha después de anular).
3. Specs en rojo con la plantilla y los métodos vacíos (así el rojo es por aserción, no en un helper), los specs del menú incluidos; después producción.
4. Suite de frontend, `/code-review`, verificador-tdd (auditor no aplica), ESTADO y PR apilado sobre el #252.

**Estado:** terminada
- Paso 3 (rojo): specs `ventas-registradas.spec.ts` (23) y `compras-registradas-reversion.spec.ts` (6) contra el esqueleto (plantilla completa, métodos vacíos; tipos nuevos en `api.ts`), y los tres specs del menú con «Ventas registradas». `Executed 30 of 30 (27 FAILED)` en los dos archivos nuevos, todos por un pedido HTTP que no llega (`Expected one matching request … found none`), ninguno en un helper. Pasan con el esqueleto: «un OPERADOR no ve Anular» y «solo en las activas» (los resuelve la plantilla) y «a un OPERADOR no se le piden las líneas» (negativo). Specs del menú: 3 FAILED por aserción.
- `4c06e1a`: los specs nuevos con los providers de producción (importes en es-AR, como el de la carga) y las filas de precios leídas por celda; se volvió a ver el rojo contra el esqueleto (`Executed 30 of 30 (27 FAILED)`, mismos motivos). `753f28a` producción: pantalla «Ventas registradas», `facturasVenta`/`facturaVenta`/`modificarFacturaVenta`/`anularFacturaVenta` en `api.ts`, módulo en el menú, y la reversión en «Compras registradas». Suite de frontend: `Executed 577 of 577 SUCCESS`; `ng build` verde (aviso de presupuesto previo: 569,8 kB).
- `/code-review` medium sobre `6fafff2...753f28a`: 4 importantes, 1 preexistente y 3 menores. Arreglados: (1) compra: si se confirmaba antes de que llegaran las líneas de `/destino`, o fallaban, la reversión no aparecía sin decir por qué; ahora al ADMINISTRADOR el diálogo se abre cuando llegaron y, si fallaron, el aviso lo dice. (2) Un error al abrir «Modificar»/«Anular» o al buscar el cliente borraba el listado; ahora va en un aviso aparte. (4) Dos clics seguidos podían abrir el diálogo de la factura equivocada; la lectura anterior se cancela. (Preexistente) una búsqueda lenta pisaba la nueva; se cancela. (Menores) la fecha de anulación salía en ISO; la reversión de compra se identifica por id (el número se repite entre proveedores). Descartados: (3) «las salidas salen de la ficha y pueden faltar sucursales»: falso, la ficha trae toda sucursal (`ArticuloRepositorio.cs:298`, HU-STK-01 CA-002); por eso la guarda «la salida se ofrece aunque la ficha no la traiga» era inalcanzable y se borró con su test (CLAUDE.md). «Venta sin líneas»: la API no la permite (021 CA-004), no se agrega guarda. Rojo `4a4ae38` (12, todos por aserción), arreglo `3ed11a2`. Suite de frontend sobre `3ed11a2`: `Executed 580 of 580 SUCCESS`. `ng build` verde (570,4 kB).
- Corrección del conteo de la línea anterior: el rojo de `4a4ae38` fueron **9 tests** (10 expectativas), no 12 (lo midió el verificador y coincide con la corrida: `Executed 67 of 67 (9 FAILED)`).
- Verificador-tdd ronda 1 sobre `6fafff2..19f13e2`: **NO APTO**, 3 mutantes vivos de 20. m18 (`ventas-registradas.ts`, `reversion.set(null)` en `modificar()`): la reversión de una anulación quedaba junto al aviso de una modificación. m07 (`resultado.set(null)` en el error de `irA`): tras un error, la búsqueda nueva en vuelo volvía a mostrar la tabla vieja. m13 (`compras-registradas.ts`, guarda `lineasAAnular?.id === f.id`): alcanzable si con la anulación de A en vuelo se cancela el diálogo y se abre la de B. `5144410`: tests de m18 y m07 (caracterización: cada uno se vio en rojo aplicando su mutante y en verde al restaurar) y de m13 en rojo por aserción (`Expected undefined to contain 'A-5'`: con la guarda, A se quedaba sin reversión). `9c1d24c`: la anulación toma las líneas y el error de lectura al confirmar, así la reversión de A muestra las de A; la guarda ya no hace falta. Suite de frontend sobre `9c1d24c`: `Executed 583 of 583 SUCCESS`.
- Verificador-tdd ronda 2 sobre `19f13e2..9c1d24c`: **NO APTO**. m18, m07 y m13 muertos; sobrevivió c5: el aviso podía leer `this.errorLineas` (el de la anulación abierta después) en vez del capturado al confirmar. `7ea5970`: test de caracterización (fallan las líneas de A, con A en vuelo se abre B, el aviso de A sigue diciendo que no se pudieron leer); con c5 aplicado `Executed 43 of 43 (1 FAILED)`, restaurado 43/43. Suite de frontend sobre `7ea5970`: `Executed 584 of 584 SUCCESS`.
- Verificador-tdd ronda 3 sobre `adbcb9a..7ea5970`: **APTO** (c5 muerto por aserción en `compras-registradas-reversion.spec.ts:206`). ESTADO actualizado; push y PR apilado sobre el de la 048a. Queda abierto: el recorrido manual de las dos pantallas en `lacentral_demo` (Javi con Sergio) y P8-01/P8-04 provisorias.

## 13/12/2026 · 047 · pantalla de stock y transferencias (Santi, con Claude)

**Instrucción recibida (verbatim):**
> hace asi un pr por cada hu no frenes

**Plan:**
1. Rama `feature/047-pantalla-stock` sobre la 048b (#253). HU-UI-09 sobre la API de la 020 (`POST /api/stock/transferencias`).
2. Decisiones técnicas: módulo nuevo «Transferencia de stock» (`/transferencias`, ADMINISTRADOR y OPERADOR). Cada artículo agregado muestra su existencia en cada ubicación por separado y el total (CA-001), con las negativas marcadas con `td.error`, el estilo de valor negativo de `styles.css` (CA-002; la ficha de Artículos ya lo hace igual). Origen y destino salen de la ficha del primer artículo (toda ubicación, Reclamos incluido: la 020 lo admite); arrancan en la sucursal de la sesión y en la primera otra. Con origen igual a destino (CA-003) o una cantidad mayor que la del origen (CA-004, P8-05 sin negativo) se informa en pantalla (la diferencia, por línea) y «Transferir» no se habilita; la API vuelve a validar.
3. Specs en rojo con la plantilla y los métodos vacíos, menú incluido; producción; suite, `/code-review`, verificador-tdd (auditor no aplica), ESTADO y PR apilado sobre el #253.

**Estado:** terminada
- Paso 3 (rojo): `transferencias.spec.ts` (16) contra el esqueleto (plantilla completa, métodos vacíos; `faltante` devuelve null y `sePuedeTransferir` false; tipo `TransferenciaNueva` en `api.ts`) y los tres specs del menú con «Transferencia de stock». `Executed 59 of 59 (19 FAILED)`: los 16 nuevos por un pedido HTTP que no llega, los 3 del menú por aserción (`Expected $.length = 11 to equal 12`).
- `fc9db59` producción: pantalla «Transferencia de stock», `registrarTransferencia` en `api.ts`, módulo en el menú. Specs de la 047 y del menú: `Executed 59 of 59 SUCCESS`. Suite de frontend: `Executed 600 of 600 SUCCESS`; `ng build` verde (aviso de presupuesto previo: 579,6 kB).
- `/code-review` medium sobre `8d1e214...fc9db59`: 7 menores, 6 arreglados y 1 de proceso (faltaba esta línea de producción en la bitácora; agregada). (1) Con existencia negativa en el origen, el faltante de la pantalla no coincidía con el de la API (ahora cantidad − existencia, como `RegistrarTransferenciaUseCase`). (2) Tras un 400 el stock quedaba viejo; ahora se relee cada línea. (3) Más de 3 decimales o ≥ 1.000.000.000 habilitaba «Transferir»; ahora se avisa en la línea. (4) La ficha de una línea ya sacada devolvía origen y destino. (5) Una búsqueda vieja pisaba la nueva; se cancela. (6) Mientras se transfería se podían cambiar líneas y ubicaciones; quedan deshabilitadas. Rojo `ea958f5` (6 tests, por aserción), arreglo `018db42`; en el arreglo, el test «si la API la rechaza…» entrega la relectura de la ficha que ahora se pide.
- Al correr la suite, 1 de cada 4 corridas daba 5 FAILED en `compras-registradas.spec.ts`: el spec dependía del orden (bloque de abajo). Se arregló en la rama de la 048b (`d8cd64b`, #253) y entró acá con el merge `7296ed5`. Suite de frontend sobre `7296ed5`, 3 corridas seguidas: `Executed 605 of 605 SUCCESS`.
- Verificador-tdd ronda 1 sobre `8d1e214..018db42`: **NO APTO**, 4 mutantes vivos y 1 guarda inalcanzable, de 23. m04 (`sePuedeTransferir` sin `existencias !== null`: una segunda línea con cantidad y sin su ficha habilitaba), m16 (`< 0` → `<= 0` en la marca de existencia), m22 (búsqueda con la caja vacía), m23 (cada ficha volvía el origen a la sesión). `d059ceb`: 4 tests de caracterización, cada uno en rojo con su mutante y en verde al restaurar. La guarda inicial de `transferir()` era inalcanzable (solo la llama el botón, deshabilitado con la misma condición; lo prueban CA-003 y CA-004, que clickean el botón deshabilitado y no sale nada): se borra en `2b5a1d1`. Suite de frontend sobre `2b5a1d1`, 2 corridas: `Executed 609 of 609 SUCCESS`. Desde acá, por pedido del usuario, los verificadores corren con Sonnet.
- Verificador-tdd ronda 2 (Sonnet) sobre `4fe9c16..2b5a1d1`: **APTO**, los 4 mutantes muertos por aserción y el borrado de la guarda respaldado. ESTADO actualizado; push y PR apilado sobre el #253. Queda abierto: el recorrido manual en `lacentral_demo` y P8-05 provisoria.

## 13/12/2026 · 048b · test que fallaba según el orden de la suite (Santi, con Claude)

**Instrucción recibida (verbatim):**
> hace asi un pr por cada hu no frenes

**Plan:** 1. Arreglar el spec. 2. Correr la suite varias veces. 3. Push al #253.

**Estado:** terminada
- Al correr la suite de la 047, 1 de cada 4 corridas daba 5 FAILED en `compras-registradas.spec.ts` (los de anulación: «diálogo de anulación: Expected null not to be null»). Causa: ese spec no fijaba la sesión y tomaba la que otro spec dejó en `sessionStorage` (`SesionActual` la lee al crearse). Con un ADMINISTRADOR, desde la 048b el diálogo espera las líneas de `/destino`. Solo test: `d8cd64b` fija la sesión (ADMINISTRADOR, D-S7-04) y el helper entrega las líneas. Suite de frontend sobre `d8cd64b`, 4 corridas seguidas: `Executed 584 of 584 SUCCESS` las cuatro.

## 13/12/2026 · 19 + 046 · código original y marca del artículo (Santi, con Claude)

**Instrucción recibida (verbatim):**
> hace asi un pr por cada hu no frenes

**Plan:**
1. Dos PR con sentido propio (CLAUDE.md, «PR chicos»): **046a** esquema y API (script 19, re-scaffold, ficha, alta, modificación y búsqueda), apilado sobre el #254; **046b** la pantalla de Artículos.
2. Script 19 (C4, D-S8-01 opción A): `articulo.codigo_original` y `articulo.marca`, VARCHAR(60) NULL, con CHECK de texto no vacío. Supuestos para el equipo: largo 60 (el de los códigos de proveedor), sin unicidad (la marca distingue dos artículos con el mismo original), el original se guarda normalizado (`NormalizacionArticulo.Codigo`, Sergio: «original = clave normalizada») y la marca como se escribió.
3. API: la ficha devuelve los dos; alta y modificación los aceptan (ADMINISTRADOR y OPERADOR; en la modificación null = no cambia, "" = se borra, como la 023); la búsqueda encuentra por el original exacto (prioridad de código de proveedor) y por las palabras de la marca junto con las del nombre.
4. Tests rojos (Moq y PostgreSQL real), producción, suite completa, `/code-review`, verificador-tdd y auditor-persistencia (con Sonnet), ESTADO y PR.

**Estado:** terminada
- Paso 2: script 19 aplicado dos veces a `la_central_test` (public) en el contenedor: la primera agrega columnas y CHECK, la segunda solo verifica (`19: TODO OK.`, idempotente). Re-scaffold con `dotnet ef dbcontext scaffold … --schema public`: además de `Articulo`, el scaffold reescribía otros modelos solo por fines de línea y por un `<summary>` que faltaba en `FacturaCompraDetalle`; se dejaron como estaban, y en `Articulo.cs` y `LaCentralDbContext.cs` entraron solo las líneas nuevas, con los fines de línea de cada archivo. `dotnet build --no-incremental`: 0 errores (los warnings NU1903 de paquetes ya estaban).
- Rojo (commit siguiente): esqueleto que compila (`CambioTexto`, campos en entidad y DTO, puerto `ActualizarOriginalYMarcaAsync` que devuelve `Task`: corre en la misma transacción que `ActualizarDatosAsync`, que ya verificó y bloqueó la fila activa, así que un `false` sería inalcanzable) y 17 tests: 9 PostgreSQL (`CodigoOriginalMarcaPostgreSqlTests`) y 8 Moq (`CodigoOriginalMarcaUseCaseTests`). Corrida filtrada: `Failed: 14, Passed: 3, Total: 17`, los 14 por `Assert.Equal`. Los 3 verdes son de caminos que el esqueleto ya cumple (alta con blancos → null, CHECK del script 19 contra '   ', modificación sin original ni marca no escribe).
- Producción del caso de uso y el repositorio: `e7d69e6`. Corrida filtrada `CodigoOriginalMarca`: `Passed: 17, Total: 17`.
- Faltaba la capa HTTP (la API tiene sus propios DTO de alta y modificación). Rojo (commit siguiente): `CodigoOriginalMarcaApiPostgreSqlTests`, 2 tests por WebApplicationFactory; los 2 fallan por `Assert.Equal` (`Actual: (null, null)`: el controlador no pasa los campos).
- API: `847e7d2` pasa `CodigoOriginal` y `Marca` de los DTO HTTP al caso de uso (sin `MaxLength`: el largo se valida sobre el valor normalizado). Filtrada `CodigoOriginalMarca`: `Passed: 19, Total: 19`.
- La verificación del script 19 solo miraba el nombre de los CHECK (el 18 mira la regla). Rojo (commit siguiente): `Script19PostgreSqlTests`, idempotencia (verde) y 3 casos de un CHECK con el mismo nombre y otra regla: `Failed: 3` por `Assert.Throws() Failure: No exception was thrown`.
- Script 19: la verificación compara `pg_get_constraintdef` de cada CHECK con su regla (commit siguiente). Filtrada `Script19`: `Passed: 4, Total: 4`. Reaplicado a `la_central_test` public: `19: TODO OK.`
- Suite completa backend sobre `108187d`: `Passed!  - Failed:     0, Passed:  1438, Skipped:     0, Total:  1438, Duration: 2 m 2 s`. No se reporta como la del PR: entra un arreglo de la revisión.
- `/code-review medium 7114ef2..HEAD`, hallazgo verificado: la búsqueda encuentra por original y marca, pero el resultado no los trae; con el mismo original en dos artículos la lista no los distingue. Rojo (commit siguiente): `Busqueda_CadaResultadoTraeSuOriginalYSuMarca`, falla por `Assert.Equal() Failure: Collections differ` (vienen null).
- Arreglo (commit siguiente): `CrearPagina` proyecta `FilaPaginaArticulo` con original y marca, y `ArticuloResultadoBusquedaDto` los suma al final (opcionales). Filtrada `LaCentral.Tests.Articulos` + `BusquedaPaginada` + `CodigoOriginalMarca`: `Passed: 244, Total: 244`.
- Resto del `/code-review`, no arreglado: (dudoso) el original se recorta solo de espacios ' ', como todos los códigos y la búsqueda (`NormalizacionArticulo.Codigo`), y la marca con `Trim()`; (nit) la búsqueda aproximada sigue mirando nombre y código interno; (nit) sin guarda para «los dos cambios null» en el repositorio: es inalcanzable (el caso de uso no lo llama), CLAUDE.md la borra; (preexistente) el alta y la modificación todavía rechazan un segundo código del mismo proveedor, regla vieja de D2; (nit) en `Data/Models` entraron solo las líneas que generó el scaffold, sin el ruido de fines de línea.
- verificador-tdd (Sonnet), alcance 7114ef2..ee46684: **APTO** (18 mutaciones, 17 muertas). Sobrevivió M10: sacar `&& a.Activo` de `ActualizarOriginalYMarcaAsync`. Es inalcanzable (corre después de `ActualizarDatosAsync` en la misma transacción, que ya filtró por activo y bloqueó la fila), así que se borra (CLAUDE.md, guarda no alcanzable): commit siguiente, solo producción. Suite completa sobre ese commit: `Passed!  - Failed:     0, Passed:  1439, Skipped:     0, Total:  1439, Duration: 2 m 2 s`.
- auditor-persistencia (Sonnet), alcance 7114ef2..cb26bec: NO APTO por un hallazgo de atomicidad: faltaba un test que fuerce un fallo del motor después de escribir original y marca. Test agregado (commit siguiente, solo test): `Modificar_ElCodigoChocaEnElMotor_ElOriginalYLaMarcaNoCambian` en `ModificarArticuloPostgreSqlTests`. Pasa con la producción actual; discrimina: con `ActualizarOriginalYMarcaAsync` movido fuera de la unidad de trabajo falla (`Expected ("W712","Mann")`, `Actual ("OC 90","Mahle")`), mutación revertida. El resto del informe del auditor, sin hallazgos. Suite completa sobre ese commit: `Passed!  - Failed:     0, Passed:  1440, Skipped:     0, Total:  1440, Duration: 2 m 6 s`.
- ESTADO actualizado (fila 046 y «PARA JAVI»), push de `feature/046a-codigo-original-marca` y PR apilado sobre el #254. Queda abierto: 046b (pantalla de Artículos), aplicar el 19 en test, demo y producción.

## 13/12/2026 · Frenar el Sprint 8 y dejarle el traspaso a Javi (Santi, con Claude)

**Instrucción recibida (verbatim):**
> cuando termines lo ultimo que estas haciendo frena ahi, y deja anotado en algun lado para javi que es lo que el tiene que seguir haciendo, que falta para terminar el sprint 8, las decisioens que tomaste de negocio y las decisiones que va a tener que tomar el,d ejale basicamente en la bitacora y en el estado del sprint 8 todo lo necesario para que el pueda seguir trabajando

**Plan:**
1. Terminar la 046a (verificadores, ESTADO, PR) y no empezar la 046b.
2. Escribir en `docs/sprint08/ESTADO.md` la sección «PARA JAVI»: PRs apilados y cómo mergearlos, qué falta para cerrar el sprint, decisiones tomadas, supuestos de implementación y decisiones pendientes.
3. Dejar este bloque en la bitácora apuntando a esa sección.

**Estado:** terminada
- Paso 1: 046a terminada (bloque anterior). Paso 2: sección «PARA JAVI · cómo seguir el Sprint 8» en `docs/sprint08/ESTADO.md`, en el mismo push que la 046a.
- **Para Javi, al retomar:** leé «PARA JAVI» en el ESTADO. Próximo trabajo: 046b (pantalla de Artículos con original y marca), después 040, 051, #15 (012) y 052; y el recorrido DoD 10 del 8 sobre `lacentral_demo`. Antes de probar la 046a en una base, aplicá el script 19.
- **BLOQUEADO EN:** nada técnico. El sprint sigue cuando Javi lo retome; las provisorias P8-01 y P8-03 dependen de Sergio, y P8-02, P8-04, P8-05 y los supuestos de la 023 y la 046a, del equipo.
- PR #255 abierto (base `feature/047-pantalla-stock`), reviewers Javi y Lauti.
- 13/12 23:56 · Santi aplicó el script 19 en `lacentral_test`, `lacentral_demo` y `lacentral` (con backup antes), con `curl … | ssh atiz@arch docker exec -i lacentral_db psql …`; las tres terminaron en `19: TODO OK.` (informado por Santi). ESTADO actualizado: Javi no tiene que aplicar nada.

## 14/12/2026 · Fixes UI: cliente por código y «Buscando…» en Vincular catálogo

**Instrucción recibida (verbatim):**
> SPEC · Dos correcciones de UI (Factura de venta · Vincular catálogo)
> Para Claude Code. Repo `la-central-gestion`. Rama de trabajo desde `develop`: `git checkout develop` → `git pull` → `git checkout -b fix/ui-cliente-codigo-y-vincular-buscar` (usar `git checkout`, no `git switch`).
> Reglas de siempre: Core-Driven (UseCases no depende de nada), Database First (sin migraciones EF), Result<T>, sin MediatR, TDD (test en rojo antes de la producción), sin secretos ni cadenas de conexión en repo ni chat, nunca probar contra `lacentral` (real), sin commit ni push hasta el OK de Javi, nunca `--force`. Trabajar un bloque a la vez y reportar entre bloques.
> Estos dos puntos los encontró Javi probando a mano. Los síntomas están descritos por él; las causas de abajo son HIPÓTESIS: verificarlas leyendo el código antes de tocar nada. Si la causa real es otra, avisar.
> Antes de empezar (B0, solo lectura)
> 
> 1. `git status`, ramas, y confirmar que `develop` tiene mergeados #245 a #255.
> 2. Ubicar los archivos:
>    * Pantalla de factura de venta (Angular): `factura-venta.ts` y su template, el selector/buscador de cliente.
>    * Endpoint de búsqueda de clientes que usa ese selector (Api → caso de uso → repositorio).
>    * Pantalla «Vincular catálogo» (Angular): el selector de tipo con la opción «Repuesto» y el botón rojo de buscar, y el servicio/endpoint que dispara.
> 3. Reportar a Javi qué archivos son, cómo está hoy la búsqueda de clientes (¿en el servidor o filtra en el front? ¿con `LIKE '%x%'`, `StartsWith`, por código o por nombre?) y cómo se dispara la búsqueda en Vincular catálogo. No editar todavía.
> 
> B1 · Factura de venta: buscar cliente por código
> Problema
> Si existe el cliente con código `00001` (Consumidor Final) y en el campo de cliente se escribe `1`, no aparece, o no es lo primero, cuando hay otros clientes con códigos como `11`, `111`, `12`. Javi necesita que escribir `1` encuentre el `00001`.
> Qué se espera (a confirmar con Javi si la causa lo permite)
> 
> 1. Coincidencia exacta de código primero. El texto escrito se compara con el código del cliente en forma equivalente: se ignoran los ceros a la izquierda cuando ambos son numéricos (`1` ≡ `0001` ≡ `00001`). Esa coincidencia va primera en la lista, antes de las parciales (`11`, `111`, `12`…).
> 2. Las parciales siguen apareciendo debajo (búsqueda por contiene/empieza con, como hoy), no se eliminan.
> 3. Selección automática del Consumidor Final al escribir `1`. Decisión pedida por Javi: cuando lo escrito coincide exactamente con el código de UN cliente (equivalencia numérica), se selecciona solo, sin que Javi tenga que elegirlo de la lista. Si al escribir `1` hay coincidencia exacta, se auto-selecciona al confirmar con Enter o al salir del campo (blur). NO auto-seleccionar mientras se sigue tipeando (porque `1` es prefijo de `11` y pisaría lo que el usuario está escribiendo).
>    * Si hay 0 o más de una coincidencia exacta posible: no auto-seleccionar, mostrar la lista.
>    * Si el cliente seleccionado se borra o se cambia, el campo debe poder editarse de nuevo sin quedar trabado.
> 4. Mantener lo que ya funciona: buscar por nombre, por CUIT/documento si existe hoy, y los clientes dados de baja según la regla actual (no cambiarla).
> 
> Dónde va cada cosa (arquitectura)
> 
> * La normalización/equivalencia del código y el orden (exacta primero) son lógica de búsqueda: van en el caso de uso o en la consulta del repositorio, NO duplicadas en el componente. El componente solo muestra lo que devuelve la API y aplica la auto-selección sobre la respuesta.
> * Si hoy el front filtra la lista en memoria, no mover esa decisión a ciegas: reportar y proponer a Javi antes de cambiar de dónde se filtra.
> * Cuidado con comparar con `CAST` o con funciones sobre la columna que impidan usar índices; si el código es `VARCHAR`, comparar sin romper casos como `00001` vs `1A` (códigos no numéricos NO se normalizan, solo coinciden tal cual, sin distinguir mayúsculas).
> * No tocar el modelo de datos. Si hiciera falta un índice nuevo, parar y avisar.
> 
> Tests (TDD, en rojo primero)
> Backend (xUnit, PostgreSQL real de test, nunca `lacentral`):
> 
> * Existen `00001`, `11`, `111`, `12`: buscar `1` devuelve `00001` primero y luego las parciales.
> * Buscar `00001` y `0001` devuelve `00001` primero.
> * Código no numérico (`A1`): coincide tal cual, sin normalizar.
> * Búsqueda sin resultados, texto vacío o solo espacios: no rompe.
> * Cliente dado de baja: se comporta como hoy. Frontend:
> * Escribir `1` y confirmar (Enter/blur) con una coincidencia exacta: queda seleccionado el Consumidor Final.
> * Mientras se escribe `1` y se sigue con `1` → `11`, no se auto-selecciona antes de tiempo.
> * Con dos coincidencias exactas posibles: no auto-selecciona.
> * Cambiar el cliente después de la auto-selección funciona.
> 
> Criterios de aceptación
> 
> * CA-1: escribir `1` con `00001` existente lo encuentra primero, aunque haya `11`, `111`, `12`.
> * CA-2: al confirmar `1`, el Consumidor Final queda seleccionado sin otro clic.
> * CA-3: las parciales siguen apareciendo y la búsqueda por nombre no cambió.
> * CA-4: tests nuevos en rojo antes y en verde después; suite del módulo sin regresiones.
> 
> B2 · Vincular catálogo: el botón rojo de buscar queda «Buscando…» y no busca
> Problema
> En Vincular catálogo, al tocar el selector de arriba «Repuesto» y después el botón rojo de buscar, la pantalla queda trabada con el cartel «Buscando…» y no devuelve nada, ni resultados ni error.
> Hipótesis a verificar (en este orden)
> 
> 1. El indicador de carga se prende antes de la llamada y no se apaga en una rama: falta `finalize`/`finally`, o una excepción/respuesta vacía deja el flag `buscando = true`.
> 2. Con el selector en «Repuesto» (sin texto, o con un filtro que no se manda), la petición no sale o sale con parámetros inválidos y la UI espera una respuesta que nunca llega.
> 3. El valor del selector («Repuesto») no coincide con lo que espera el endpoint (enum/valor distinto) y la API responde 400/500 que el componente no maneja.
> 4. Si es una búsqueda que corre en servidor contra proveedores/n8n: timeout o contrato roto; en ese caso revisar el contrato API↔n8n sin cambiarlo.
> 
> Reproducir primero: abrir la pantalla, elegir «Repuesto», tocar buscar, mirar consola y red (status, payload, tiempo). Reportar a Javi lo que se vea antes de corregir.
> Qué se espera
> 
> 1. El botón buscar con «Repuesto» devuelve resultados o un mensaje claro de «sin resultados», nunca queda en «Buscando…» indefinido.
> 2. Ante cualquier error (400/500/timeout/respuesta vacía) el estado de carga se apaga y se muestra un mensaje de error comprensible, con posibilidad de reintentar.
> 3. El botón no permite doble clic mientras busca, pero se rehabilita al terminar (éxito o error).
> 4. Si buscar requiere un dato obligatorio (texto, filtro) y no está, la UI lo avisa en vez de lanzar la búsqueda.
> 5. Revisar si el mismo problema ocurre con las otras opciones del selector; si ocurre, corregirlo con la misma causa, sin ampliar alcance más allá del mismo bug.
> 
> Tests (TDD)
> Frontend:
> 
> * Búsqueda exitosa con «Repuesto»: se apaga el cargando y se muestran resultados.
> * Respuesta vacía: se apaga el cargando y aparece «sin resultados».
> * Error HTTP: se apaga el cargando y aparece el mensaje de error.
> * Sin dato obligatorio: no se dispara la búsqueda y se avisa. Backend (solo si la causa está ahí): test del caso que hoy falla, con su escenario negativo.
> 
> Criterios de aceptación
> 
> * CA-1: con «Repuesto», el botón rojo busca y muestra resultado o «sin resultados».
> * CA-2: ningún camino deja la pantalla en «Buscando…» para siempre.
> * CA-3: los errores se ven como mensaje, no como bloqueo.
> * CA-4: tests nuevos en rojo antes y en verde después.
> 
> Cierre (B3)
> 
> 1. Compilar backend y frontend; correr los tests de lo tocado y la suite completa del backend si se tocó backend (pasar totales).
> 2. Prueba manual guiada en `lacentral_demo` o `lacentral_test`, nunca `lacentral`: factura de venta con `1`, y Vincular catálogo con «Repuesto».
> 3. Reportar a Javi: archivos modificados, tests agregados, resultados y lo que NO se pudo verificar. Esperar su OK antes de commit.
> 4. Commits sugeridos (Conventional Commits), uno por bloque: `fix(ventas): buscar cliente por código con coincidencia exacta primero` y `fix(catalogo): el botón buscar de Vincular no queda trabado en Buscando`.
> 5. PR chico desde la rama a `develop`. Es PR de Javi: lo aprueba Santi o Lauti.
> 
> Decisiones abiertas (preguntar a Javi si la causa las toca)
> 
> * D1: ¿La auto-selección del `1` aplica solo al Consumidor Final o a cualquier cliente con coincidencia exacta? Propuesta de esta spec: a cualquier coincidencia exacta única.
> * D2: ¿Se confirma con Enter/blur o hay que autoseleccionar a los X ms de dejar de tipear? Propuesta: Enter/blur.

**Plan:** 1. B0 lectura y reporte. 2. B1 cliente por código (TDD). 3. B2 Vincular (reproducir, TDD). 4. B3 cierre, con OK de Javi antes de commit.

**Estado:** terminada

- `develop` @ `cfe654e` (#245 a #255 presentes; #249 no figura en los merges). Rama `fix/ui-cliente-codigo-y-vincular-buscar`. El spec de auditoría sin trackear era idéntico al de `origin`: movido al scratchpad.
- B0: `ClienteRepositorio.BuscarAsync` busca solo razón social o CUIT, nunca código. `Vinculacion.buscar()` apaga «Buscando…» en éxito y error; la causa del cuelgue no está reproducida.
- **BLOQUEADO EN:** OK de Javi para empezar B1.
- Corrección a la línea anterior: el #249 figura MERGEADO en GitHub (`gh pr view 249`). Los 35 renglones sin commitear de `docs/sprint07/BITACORA.md` (04/12) no van en los commits de estos fixes.
- 14/12 · OK de Javi: propuestas de B1 aprobadas; autorización para commitear, pushear la rama y abrir el PR, sin merge. Sigo sin esperar OK entre bloques.
- B1 hecho. Rojo: `BusquedaClientePorCodigo` esperaba `00001` y venía `X9`. Verde: filtro de clientes/terceros 139/139; front de terceros, factura de venta y ventas registradas 88/88.
  - Decisiones: exacto → empiezan igual → razón social (palabras, luego parecido). Solo dígitos: sin ceros a la izquierda; con letras: tal cual, sin mayúsculas. Entre las parciales no se ordena por código (igual que Proveedores: similitud e Id). Sin índice nuevo (unos 2100 clientes).
  - La auto-selección por Enter ya existía: sus tests de front nacen en verde (regresión). El único rojo de front es la ayuda de la pantalla de clientes, que ahora dice «Código, razón social…».
  - Borde conocido: el Enter del front (`exactoProveedor`) quita ceros también a códigos con letras; si existieran `A1` y `0A1`, lista en vez de elegir.
- B2 reproducido contra `lacentral_demo` (230.092 filas en `proveedor_articulo`; `lacentral_test` tiene 0), API local en solo lectura y token firmado con clave efímera.
  - Antes: 18,2 / 18,9 / 18,4 / 21,7 / 26,6 / 39,7 s (textos de 1 a 80 caracteres). La pantalla apagaba «Buscando…» solo cuando contestaba: no había cuelgue infinito, había demora.
  - Causa: dos barridos completos (exactas ~15 s con `regexp_replace` en 4 columnas; aproximadas ~13 s con `similarity` fila por fila).
  - Arreglo sin tocar esquema: aproximadas con `%` sobre `ix_proveedor_articulo_nombre_trgm`, sin filtro externo por umbral (PostgreSQL lo empujaba y calculaba las 230 mil filas); exactas en paralelo con `set_config` local a la transacción; pantalla con límite de 65 s y aviso con campo vacío.
  - Después: 17,4 (1 carácter) / 11,7 / 11,0 / 11,3 / 13,9 / 16,4 s. Resultados idénticos a la consulta vieja (ids, parecido y orden) en 4 búsquedas.
  - Descartado: prefiltro por regex (5 s, pero solo con 3+ caracteres) y `translate` en vez de `regexp_replace` (19 s).
  - **Pendiente del equipo:** bajar de ~8 s las exactas pide índices de expresión (script SQL).
  - No explica «sin resultados ni error» si Javi esperó minutos: con la consulta vieja, un texto largo daba 500 a los ~40 s con mensaje.
  - Rojos: front 2/15 (campo vacío y límite de espera). El test de umbral 0,2 es guarda y nace en verde. Verdes: vinculación 15/15; catálogo 68/68; candidatos 24/24.
- 14/12 · `develop` avanzó (#249, solo docs): mergeado en la rama (`c5a81e1`), sin solapamiento. Las líneas sin commitear de `docs/sprint07/BITACORA.md` siguen fuera.
- 14/12 · Suites sobre `8ea6391`: front `TOTAL: 617 SUCCESS`; backend `Con error: 1, Superado: 1443, Total: 1444`. El que falla es `CA003_DosAltasSimultaneasConElMismoNumero` (no toca este cambio; lo arregla el #260): con el test del #260 aplicado a mano y revertido, 1/1.
- 14/12 · Recorrido en navegador, solo lectura. `lacentral_test`: factura de venta `1` + Enter elige el código 1 sin listar, escribir no elige, `11` lista primero el 11; ventas registradas igual; Clientes lista 1 y después los que empiezan en 1, con la ayuda nueva. El Consumidor Final tiene código `1`, y `00001`/`0001` también lo traen primero. `lacentral_demo`: Vincular avisa con el campo vacío; «bomba de agua» muestra «Buscando…» y a los 16,6 s 50 filas.
- 14/12 · Verificadores NO corridos: su regla R1 aborta con otros worktrees, y hay dos de otras sesiones que no se borraron.
- Abierto: verificadores; índices de expresión para las exactas (script, decide el equipo); 2 procesos en paralelo por búsqueda en la netbook; choque de imports con el #258 en `vinculacion.ts`.
- 14/12 · PR #261 abierto contra `develop`, sin mergear.
- **BLOQUEADO EN:** verificadores del #261, por los worktrees de otras sesiones; decide Javi.

## 14/12/2026 · Review del #261 y espera del #260

**Instrucción recibida (verbatim):**
> Revisé el diff completo del #261. Mi opinión: APROBABLE, con 3 observaciones que no bloquean. Como es tu PR no lo puedo aprobar formalmente en GitHub, lo aprueba Santi o Lauti. Dejé la review acá para que no se pierda y, si querés, la posteo como comentario.
> Revisado, Javi.
> 
> 1. [CÓDIGO] Cliente por código (B1), correcto. Orden exacto → empiezan igual → razón social. Los ceros se ignoran solo con códigos numéricos, y con letras se compara tal cual. El test fuerza que la exacta tenga el Id más alto, así que el desempate por Id no puede subirla. Cubre `000`, bajas, `A1` contra `0A1` y paginación de tamaño 1. Con unos 2100 clientes, las subconsultas con `OR` no preocupan. La capa está bien: la lógica está en el repositorio y el componente solo aplica Enter sobre lo que devuelve la API.
> 2. [CÓDIGO] Vincular catálogo (B2), cambio de fondo sano. La causa que reprodujo es plausible: eran dos barridos completos de 230 mil filas y la pantalla esperaba 18 a 40 s. Que las aproximadas usen el índice trigram y que las dos consultas den lo mismo que antes, con el mismo orden, es buena evidencia. El límite de espera de 65 s cancela el pedido y el aviso con el campo vacío también está probado.
> 3. [CÓDIGO] Observaciones, no bloquean:
>    * MEDIO. Cada búsqueda del catálogo fuerza paralelismo (`parallel_setup_cost = 0`) y toma 2 procesos de PostgreSQL. En la netbook, con un scrape de n8n corriendo en el mismo servidor, esto puede competir. Lo declaró y es fácil de sacar, pero conviene decidirlo con Santi.
>    * BAJO. El operador `%` usa `>`, mientras que la consulta vieja usaba `>= umbral`. Solo cambia un parecido exactamente igual al umbral, pero conviene saberlo.
>    * BAJO. El umbral ahora va a `set_config('pg_trgm.similarity_threshold')`, que falla si el valor está fuera de 0 a 1. Antes un valor mal puesto no rompía. Vale verificar que la configuración lo valide.
> 4. [CÓDIGO] No cumple el requisito de velocidad. Bajó de 18–40 s a 11–17 s, y el RNF-002 pide 2 s. Para llegar hace falta un script con índices de expresión, y eso lo decide el equipo. Quedó declarado en el PR; que no se dé por cerrado.
> 5. [DOCS] Bitácora. Quedó pegada la spec entera (unas 100 líneas) y dos líneas «BLOQUEADO EN» contradictorias dentro de la misma entrada. Es un nit, pero en el ESTADO conviene dejar solo la última.
> 
> Sobre «Buscando…» infinito. No lo pudieron reproducir: era demora, no cuelgue. Si Javi lo vio quedarse minutos, la causa podría ser otra, así que habrá que volver a probarlo en la demo cuando esté mergeado.
> Tu pregunta: ¿esperamos al #260? Sí.
> 
> * El único test que falla es `CA003`, el que arregla el #260. No es de este cambio.
> * Pasale a la sesión del #260 que terminó: que cierre y remueva su worktree con `git worktree remove`. Probablemente una de las dos sesiones que traban los verificadores sea esa.
> * Después, que mergeen `develop` en #261, corran la suite completa y lancen los verificadores.
> * No hace falta frenar la review de Santi por eso: puede revisar #261 ahora y los verificadores se corren antes del merge.
> 
> Orden de merge sugerido: #260 primero, #261 después, y #258/#259 resolviendo los imports de `vinculacion.ts` y `BITACORA.md`.

**Plan:** 1. Estado del #260. 2. Comprobar las observaciones BAJO. 3. Avisar a la sesión del #260. 4. Cuando entre: merge de `develop`, suite completa y verificadores.

**Estado:** en curso

- #260 abierto (falta review). `develop` sin commits nuevos.
- BAJO `%`: descartada. Con el umbral igual al parecido (1, 0.625 y 0.42857143) `%` da verdadero: es `>=`, como antes. Solo lectura en la demo.
- BAJO umbral fuera de rango: descartada. `BuscarCandidatosUseCase` rechaza <= 0 o > 1 al construirse (`ConOpcionesFueraDeRango_NoSeConstruye`).
- MEDIO paralelismo: sin cambio, a decidir con Santi.
- Aviso enviado a la sesión dueña de `cool-mayer-49258e` para que saque su worktree. `intelligent-swanson-420bc7` no tiene sesión asociada: no se tocó.
- **BLOQUEADO EN:** merge del #260 (review de Santi o Lauti) y los dos worktrees.
- 14/12 · OK de Javi: se sacaron los worktrees `cool-mayer` e `intelligent-swanson` (copias de `.codex/`, `AGENTS.md` y `settings.local.json` en `Documents`). Ramas intactas.
- 14/12 · `verificador-tdd` ronda 1 sobre `cfe654e..8ea6391`: **NO APTO**. Sobrevivían 3 mutaciones (piso del límite de espera, parciales de códigos con letras, ayuda de proveedores) y el borde `A1`/`0A1` del cuerpo del PR estaba mal descripto.
- 14/12 · Arreglo: `351d250` (tests y rojo del borde, 1 FAILED de 10) y `3dabb65` (ceros solo en códigos numéricos). Las 3 mutaciones ahora ponen un test en rojo.
- 14/12 · `verificador-tdd` ronda 2 sobre `351d250`/`3dabb65`: **NO APTO** (sobrevivían quitar `$` y quitar `^` en la regla de ceros) y mostró que el arreglo cambiaba también a proveedores.
- 14/12 · Arreglo: `b38d3cd` (rojo de proveedores) y el commit siguiente (`exactoCliente` aparte; `exactoProveedor` como en `develop`). Front `TOTAL: 623 SUCCESS`.
- 14/12 · `auditor-persistencia` sobre `cfe654e..3dabb65`: persistencia **verificada**, sin bloqueantes. Avisa de 3 esquemas huérfanos `pr110_test_*` en la base de test (dueño `lacentral_santi`, sin tocar).
- 14/12 · `verificador-tdd` ronda 3 sobre `b38d3cd`/`eb2f9c2`: **NO APTO**. Mueren las 2 de la ronda 2 y proveedores queda igual que en `develop`. Sobreviven 3 mutaciones en las regex de ceros: `(?=\d+$)`→`(?=\d$)` (no hay caso de cliente `00035`/`35`), `(?=\d+$)`→`(?=\d*$)` y `/^0+(?=.)/`→`/^0+/` (ambas solo con texto vacío y código todo ceros). No encontró error en producción.
- 14/12 · Tres rondas sin APTO: **PARO** (regla de CLAUDE.md). Rondas: 1) límite de espera, parciales con letras, ayuda de proveedores y borde `A1`/`0A1`, arreglado en `351d250`/`3dabb65`; 2) `$` y `^` de la regla y efecto sobre proveedores, arreglado en `b38d3cd`/`eb2f9c2`; 3) las tres de arriba, sin arreglar.
- **BLOQUEADO EN:** decisión de Javi sobre los 3 casos de test que faltan y una cuarta ronda.
- 14/12 · OK de Javi: agregar los 3 casos y correr una cuarta ronda (excepción a las 3). Las 3 mutaciones de la ronda 3 ahora dan 1 FAILED de 14.
- 14/12 · `verificador-tdd` ronda 4 sobre `50cd984`: **NO APTO**. Mueren las 3 de la ronda 3; sobrevive quitar `^` en la regex de proveedores (`625 SUCCESS`): faltaría el caso `exactoProveedor([p('105')], '15')` = null. Sin error de producción. No se agrega sin OK.
- **BLOQUEADO EN:** decisión de Javi sobre ese caso de test.
- 14/12 · OK de Javi: sumar el caso «15 no elige al 105» y declararlo en el PR, sin otra ronda. `98258e2`: con la mutación da 1 FAILED de 15; front `TOTAL: 626 SUCCESS`.
