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

## 13/12/2026 · B1 a B4 del Sprint 8, sin frenar (Javi, con Claude)

**Instrucción recibida (verbatim):**
> Respuesta a tu pregunta: apilá la 046b sobre feature/046a-codigo-original-marca. Estoy mergeando la cadena de PRs en paralelo y no hace falta que esperes.
>
> Además: no puedo estar pendiente de vos, así que trabajá solo y sin frenar a pedirme OK entre pasos. Con la spec en mano (SPEC-SPRINT8-JAVI-CLAUDE-CODE.md), avanzá en orden con B1, B2, B3 y B4, un PR por bloque. Si un bloque se apoya en otro que todavía no está mergeado, apilalo sobre la rama anterior y aclará la base en el cuerpo del PR.
>
> Qué podés hacer sin preguntarme:
> - Crear las ramas (git checkout -b), hacer commits (Conventional Commits, test en rojo antes del de producción) y pushear esas ramas de trabajo.
> - Abrir los PRs. Un PR por bloque, con los CA uno por uno, la corrida de pruebas y qué quedó sin verificar.
> - Escribir en docs/sprint08/BITACORA.md y actualizar ESTADO.md antes de cada push.
> - Aplicar sin consultar las decisiones ya tomadas (D-S8-01 a D-S8-03, provisorias incluidas).
>
> Límites que siguen valiendo sin excepción:
> - No mergees nada, ni pushees a develop o main, y nunca --force.
> - No pongas connection strings, passwords ni tokens en archivos, commits ni mensajes. No pruebes contra la base lacentral.
> - No cambies arquitectura, alcance ni modelo de datos. Si falta una decisión de negocio (P8-01, P8-03, etc.), no la resuelvas: dejá la provisoria, anotala en el PR como «para decidir» y seguí con lo que sí puedas.
> - Si algo te bloquea de verdad (develop roto, tests rojos que no son tuyos, conflicto grande), no te quedes esperando: anotalo en la bitácora, dejalo para el final y pasá al siguiente bloque.
>
> Cuando termines (o te quedes sin nada que puedas avanzar solo), dejame un resumen corto: qué PRs abriste, qué verificaciones corriste y su resultado, qué decisiones quedan abiertas y qué te bloqueó.

**Plan:**
1. B1 · 046b sobre `feature/046a-codigo-original-marca`; B2, B3 y B4 apiladas en línea, cada una sobre la anterior.
2. Por bloque: tests en rojo, producción, suite completa, `/code-review`, verificadores, ESTADO, push y PR.
3. Se trabaja en un clon aparte: el checkout principal tiene cambios sin commitear y worktrees de otras sesiones (R1 de los verificadores), y no se tocan.

**Estado:** en curso
- B1 · rama `feature/046b-pantalla-articulos-original-marca`. Rojo `8fd7c80` (tests y esqueleto: tipos, inputs y campos de edición): `TOTAL: 9 FAILED, 32 SUCCESS` en las specs de Artículos, por aserción. Producción `ec45a00`: 41/41, suite 622/622, `ng build` verde (avisos previos: presupuesto 582,6 kB y NG8102 en `transferencias.ts`).
- B1 · `/code-review`: 1 hallazgo (la ayuda del buscador no nombraba original ni marca), arreglado test primero (`3c9c976`, `346ab02`). Suite 623/623.
- B1 · verificador-tdd (Sonnet) sobre `21ba275..346ab02`: **NO APTO**, 1 mutante vivo de 17 (marca en blanco en el alta sin test). `e487e62` (solo test): con la mutación `1 FAILED, 13 SUCCESS`, restaurado suite 623/623. Ronda 2 sobre `346ab02..e487e62`: **APTO**. Auditor no aplica (solo frontend).
- B1 · queda sin verificar: el recorrido manual en `lacentral_demo`.

## 14/12/2026 · Proveedor por código en el alta de artículo y búsqueda de proveedores por código

**Instrucción recibida (verbatim):**
> SPEC · Alta de artículo: proveedor por código, y búsqueda de proveedores por código
> Para Claude Code. Repo `la-central-gestion`.
> Cómo trabajar
>
> * Trabajá solo, sin pedirme permisos entre bloques. Podés crear la rama (`git checkout -b`, no `git switch`), commitear (Conventional Commits, test en rojo antes de la producción), pushear tu rama y abrir el PR. Un bloque a la vez.
> * Base de la rama: la pantalla de Artículos la está cambiando el PR #256 (046b, original y marca, todavía sin mergear) en el mismo formulario. Apilá tu rama sobre `feature/046b-pantalla-articulos-original-marca` (`git checkout feature/046b-pantalla-articulos-original-marca`, `git pull`, `git checkout -b fix/ui-articulo-proveedor-por-codigo`) y aclará la base en el cuerpo del PR. Si al empezar el #256 ya está mergeado en `develop`, salí de `develop`.
> * Límites que siguen valiendo: no mergear nada, nada de `--force`, no probar contra `lacentral` (la real), sin connection strings ni secretos en archivos, commits ni mensajes, sin tocar el modelo de datos (si algo pide script SQL o índice, no lo apliques: dejalo escrito en el PR como decisión pendiente). Core-Driven (UseCases no depende de nada), Database First, Result<T>, sin MediatR.
> * Antes de editar: `git status`, estructura, archivos relacionados, implementaciones parecidas. No pises cambios locales que no sean tuyos (hay 35 líneas sin commitear de `docs/sprint07/BITACORA.md`: no van en tus commits).
> * Anotá la tarea en `docs/sprint08/BITACORA.md` y actualizá `ESTADO.md` antes de cada push.
> * Al terminar, avisame con el link del PR en el formato de siempre: qué hiciste, evidencia (tests y totales de backend y front, recorrido a mano) y qué no se verificó.
>
> Problema 1 · Alta (y edición) de artículo: el proveedor se pide por ID, no por código
> Lo que vio Javi probando en `lacentral_demo`, en «Códigos de proveedor» del formulario de artículo:
>
> * Puso `00035`, que es el código de Expoyer, y la pantalla dijo que el ID del proveedor no existe.
> * Puso `00003`, que es el código de Autocor, y el artículo quedó asociado a OTRO proveedor.
>
> Causa más probable (a verificar leyendo el código): el campo de proveedor del formulario es el ID numérico de la tabla (`proveedorId: Number(c.proveedorId)` en `articulos.ts`), no el código de negocio. `00003` se convierte en el número 3 y coincide con el proveedor que tiene ese ID, que no es Autocor; `00035` pasa a 35 y no existe. Esto es grave porque asocia un código de proveedor al proveedor equivocado sin avisar.
> Qué se espera
>
> 1. El usuario elige el proveedor buscándolo (por código, por razón social), no escribiendo un ID. Un selector con búsqueda (como el de cliente en factura de venta), que muestre código y razón social de cada opción y mande el `proveedorId` correcto a la API. El usuario no debería ver ni escribir nunca el ID interno.
> 2. Buscar `3`, `03`, `00003` o `Autocor` encuentra a Autocor; buscar `35`, `00035` o `Expoyer` encuentra a Expoyer. Con coincidencia exacta de código (ignorando ceros a la izquierda cuando es numérico) primero, igual que el cliente en #261.
> 3. Que el proveedor elegido se vea (código y razón social) antes de guardar, y que en la ficha se siga viendo por su razón social como hoy.
> 4. En la API: si llega un `proveedorId` que no existe, el mensaje tiene que ser claro (hoy dice «el ID del proveedor no existe», que nombra un concepto que el usuario no ve). No cambiar el contrato de la API salvo que sea imprescindible; si lo es, parar y avisarme.
> 5. Aplica al alta y a la edición («Agregar códigos de proveedor»), que usan el mismo patrón.
>
> Dónde va cada cosa
>
> * La búsqueda de proveedores por código ya existe en el servidor para la pantalla de Proveedores (primero el código exacto ignorando ceros, según la lectura de #261). Reutilizala; no dupliques la lógica en el componente. Si el selector necesita un endpoint de lista liviano que hoy no existe, proponelo en el PR; no agregues tablas ni índices.
> * Componente reutilizable si ya hay uno parecido (selector de cliente en factura de venta, `app-listado`); no inventes una segunda forma de elegir un tercero.
>
> Tests (en rojo primero)
> Frontend:
>
> * Elegir el proveedor desde el selector manda el `proveedorId` correcto, no el número escrito.
> * Buscar por `00003` y por `3` ofrece a Autocor; por `00035`, a Expoyer.
> * Sin proveedor elegido no se puede agregar el código, con un aviso.
> * El mismo comportamiento en la edición. Backend (solo si lo tocás): `proveedorId` inexistente → 400/404 con mensaje claro; un proveedor existente se asocia al que corresponde.
>
> Criterios de aceptación
>
> * CA-1: poner el código de Expoyer (`00035`) o buscarlo por nombre asocia el código de proveedor a Expoyer.
> * CA-2: poner el de Autocor (`00003`) lo asocia a Autocor y a nadie más.
> * CA-3: nadie escribe un ID interno; no queda posibilidad de asociar al proveedor equivocado por un número.
> * CA-4: tests nuevos en rojo antes y en verde después; sin regresiones.
>
> Datos ya cargados mal
> Revisá (solo lectura, `lacentral_demo`/`lacentral_test`, nunca `lacentral`) si quedaron códigos de proveedor asociados al proveedor equivocado por este error (los que Javi creó probando `00003`). No los corrijas por tu cuenta: listá los artículos afectados en el PR y decidimos.
> Problema 2 · Buscar proveedores por código
> En la búsqueda de proveedores (pantalla de Proveedores, y el selector del Problema 1) tiene que poder buscarse por código, no solo por razón social o CUIT.
> Qué se espera
>
> 1. Verificá primero qué hace hoy: la lectura de #261 indicó que el servidor de proveedores ya prioriza el código exacto ignorando ceros. Si es así, el problema puede ser solo de la pantalla (ayuda que dice «Razón social (aproximada) o CUIT exacto», o la pantalla que no deja buscar con ese texto). Reproducilo contra la demo antes de cambiar nada y reportá qué encontraste.
> 2. Si el servidor ya lo hace: corregí la pantalla (ayuda, y que el texto llegue a la API). Si no lo hace: copiá el criterio de #261 para clientes (exacto → empiezan igual → razón social), sin índice nuevo.
> 3. Buscar `3`, `03` y `00003` trae primero a Autocor; códigos con letras, tal cual, sin distinguir mayúsculas.
>
> Tests
> Backend/Front según donde esté la causa, con el mismo estilo de `BusquedaClientePorCodigoPostgreSqlTests` y los tests de la pantalla de terceros de #261.
> Criterios de aceptación
>
> * CA-1: en la pantalla de Proveedores, buscar por código encuentra al proveedor, con el exacto primero.
> * CA-2: la ayuda de la pantalla dice que se puede buscar por código.
> * CA-3: el selector del Problema 1 usa la misma búsqueda.
>
> Cierre
>
> 1. Compilar; correr tests de lo tocado; suite completa del backend si se tocó backend, y del front. Pasar totales.
> 2. Recorrido en el navegador contra `lacentral_demo` (solo lectura donde se pueda): alta de artículo con `00035` y `00003` a mano, y búsqueda de proveedores. Decime qué usuario y clave de prueba usaste sin escribir credenciales en archivos.
> 3. Verificadores (verificador-tdd, y auditor-persistencia si tocaste backend) sobre el commit final. Si abortan por worktrees de otras sesiones, avisame.
> 4. PR contra su base (aclará cuál). Lo aprueba Santi o Lauti; no lo mergees.

**Plan:** 1. Rama sobre la 046b. 2. Reproducir en la demo. 3. Tests en rojo. 4. Producción (selector y búsqueda). 5. Suites y recorrido. 6. Datos mal cargados (solo lectura). 7. Verificadores, ESTADO, push y PR.

**Estado:** terminada
- 14/12 · Rama `fix/ui-articulo-proveedor-por-codigo` sobre `f97a736` (#256, sin mergear). Las 35 líneas sin commitear de la bitácora del sprint 7 quedaron en `stash@{0}` (copia en el scratchpad); se devuelven al final en `fix/ui-cliente-codigo-y-vincular-buscar`.
- 14/12 · Problema 2 reproducido en `lacentral_demo` (solo lectura): con `porCuit=true` (lo que manda la pantalla) `3`, `00003` y `35` daban 0 resultados; con `porCuit=false` encontraban. Problema 1: en la demo el Id 3 es DEMO-03, AUTOCOR es el 10.
- 14/12 · Datos mal cargados (no se corrigió nada): LC-000034, código `342I142` (está en el catálogo de AUTOCOR) asociado a DEMO-03. Dudoso: LC-000017, código `000017` cargado a mano en DEMO-01. `lacentral_test.public`: ninguno.
- 14/12 · Rojo `019ad1e` (front `13 FAILED, 623 SUCCESS`; backend 3 de 104) y `bf916df`. Producción `238fce9`: front `636 SUCCESS`. Suite backend: `Con error: 5, Superado: 1438, Total: 1443` (2 tests viejos exigían el Id en el mensaje; 2 de FCO-06 caían porque agregué «empiezan igual»; `CA003` conocido, lo arregla el #260).
- 14/12 · Corregido: sin nivel «empiezan igual» (HU-FCO-06 CA-003) y los 2 tests viejos con el mensaje nuevo. Filtrado Proveedor/Artículos/BusquedaPor: `332/332`. `graphify update` hecho.
- 15/12 · `verificador-tdd` ronda 1 sobre `f97a736..52d24ce`: **NO APTO** (7 mutaciones vivas, sin error de producción). Arreglo `54e52d9` (solo tests).
- 15/12 · Ronda 2 sobre `54e52d9`: **NO APTO** (1 viva: filtrar por proveedor en vez de por código). Arreglo `819c828` y `ac94a77` (solo tests).
- 15/12 · Ronda 3 sobre `819c828..ac94a77`: **APTO** (front `644 SUCCESS`).
- 15/12 · Suite backend sobre `ac94a77`: `Con error: 1, Superado: 1440, Total: 1441` (`CA003`, conocido, #260).
- 15/12 · Recorrido en navegador sin hacer: la demo pide login y la clave no está en esta máquina.
- 15/12 · `auditor-persistencia` sobre `f97a736..ac94a77`: sin hallazgos.
- 15/12 · PR #262 abierto contra `feature/046b-pantalla-articulos-original-marca`, sin mergear.
- **BLOQUEADO EN:** recorrido en `lacentral_demo`: Javi tiene que iniciar sesión (`admin.demo`) en el panel del navegador. Después, devolver `stash@{0}` en `fix/ui-cliente-codigo-y-vincular-buscar`.
- 15/12 · Recorrido hecho en el navegador contra `lacentral_demo` (API y `ng serve` locales sobre la rama del PR; sesión `admin.demo` abierta por Javi, sin credenciales en archivos). Proveedores: `3`, `03` y `00003` traen solo AUTOCOR SRL (00003); `00035` trae Expoyer; la ayuda dice «Código, razón social (aproximada) o CUIT exacto.». Alta de artículo: `00035` + Enter elige Expoyer (00035); `99999` muestra «No hay proveedores activos para «99999».»; `00003` + Enter elige AUTOCOR SRL (00003). Guardado con los dos proveedores: LC-000038 con `PR262-EXP` en Expoyer y `PR262-AUT` en AUTOCOR.
- 15/12 · LC-000038 «PRUEBA PR262 borrar» dado de baja por la pantalla (motivo «Artículo de prueba del recorrido del PR 262»): queda inactivo en la demo con su historial de baja. Sin recorrer a mano: edición de artículo, búsqueda con letras, Firefox y Safari.
- 15/12 · `stash@{0}` devuelto: las 35 líneas de `docs/sprint07/BITACORA.md` de Javi volvieron a `fix/ui-cliente-codigo-y-vincular-buscar`.

## 15/12 · Corregir LC-000034 (código `342I142` en el proveedor equivocado)

**Instrucción recibida (verbatim):**
> Corregir LC-000034

**Plan:** 1. Cargar `342I142` con AUTOCOR por el selector. 2. Retirar el de Casa del Rodamiento Sur. 3. Releer lo guardado.

**Estado:** terminada
- 15/12 · Paso 1 rechazado con 409: «El código 342I142 ya pertenece al artículo LC-000035 (AARTICULO DE PRUEBA)». No se movió nada. Javi decidió retirar el código.
- 15/12 · Retirado `342I142` de Casa del Rodamiento Sur en `LC-000034`, por la pantalla, sesión `admin.demo`. Recargado y vuelto a buscar: el artículo figura sin códigos de proveedor. Queda abierto: `LC-000017` (`000017` en DEMO-01).
- 16/12 · `LC-000017` revisado (solo lectura): `000017` en DEMO-01 es el número interno del artículo y no sigue el formato `AC-…` del proveedor. Javi aprobó retirarlo; **no se hizo**: la base (máquina `arch`) estaba offline. Cuerpo del PR #262 actualizado.

## 16/12 · Base del #256 a `develop` y notas de base

**Instrucción recibida (verbatim):**
> Sí, cambiá la base del #256 a `develop`. Después:
>
> 1. Verificá que el diff del #256 quede solo con lo suyo (046b), sin arrastrar commits de la 046a, que ya está en `develop`.
> 2. Dejá #257, #258, #259 y #262 apilados como están: cada uno cambia su base a `develop` recién cuando el anterior se mergee.
> 3. En el cuerpo del #256, #257, #258 y #262, corregí la nota de la base («apilado sobre…») para que no confunda a Santi.
> 4. No mergees ni apruebes nada.
>
> Cuando termines, pasame el orden final de merge que le vas a dar a Santi.

**Plan:** 1. Cambiar la base. 2. Verificar el diff. 3. Corregir las notas. 4. Pasar el orden.

**Estado:** terminada
- 16/12 · #256 con base `develop`: 6 commits de la 046b y 5 archivos, mergeable; sin chequeos de CI. Notas de base corregidas en #256, #257, #258 y #262. Nada mergeado ni aprobado.
