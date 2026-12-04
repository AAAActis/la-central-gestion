# Spec · fixes de la auditoría del 04/12/2026 y datos mockeados para el comparador

Para: Lauti y su Claude. Base auditada: `develop` @ `b168760`.

## 0 · Cómo trabajar

- Rigen el `CLAUDE.md` del repo (bitácora, política de pruebas, verificadores, un PR por tema) y el `docs/sprint07/ESTADO.md`. No se repiten acá.
- Una rama `fix/…` y un PR por ítem, saliendo de `develop` actualizado (`git checkout develop`, `git checkout -b fix/…`).
- **El backend se auditó solo por lectura**: no se compiló ni se corrieron pruebas (no había .NET disponible). El frontend pasa `tsc --noEmit` (app y spec); `ng test` no se corrió.
- Por eso, cada bug se reproduce primero con una **prueba en rojo por un camino real**, en un commit separado. Si no se reproduce, no se arregla: se anota en la bitácora y se avisa.
- Lo que toque persistencia: PostgreSQL real y relectura con un contexto nuevo.
- Sin cambios de esquema, sin migraciones, sin tocar `LaCentral.Data/Models/`.
- Los ítems de la sección 3 **no se programan** sin respuesta del equipo.
- Los números de línea son aproximados.

## Orden sugerido

1. T1 (datos del comparador), porque es independiente y sirve para probar.
2. F1, F2, F3, F4, F5.
3. Bajos (F6).
4. Sección 3, a medida que se decida.

---

## T1 · Datos mockeados para el comparador de `lacentral_demo`

Rama sugerida: `chore/demo-comparador-mock`.

### Situación

La demo ya tiene catálogos reales de 4 proveedores (Expoyer, Autocor, Fazio, ETMAN) cargados por n8n. Los 30 artículos sembrados por `sembrar_demo.cs` tienen códigos de `DEMO-01` a `DEMO-05` (`AC-…`, `RM…`, etc.) que no están en ningún catálogo, así que el comparador no tiene filas para ellos.

### Paso 0 · Verificar antes de escribir

- El rol con el que corre la app en la demo necesita `SELECT` en `proveedor_articulo` y `scrape_corrida`. El 02/12 `lacentral_santi` no lo tenía (ver `ESTADO.md`, «Permiso de la demo»). Sin eso el comparador da 500 (42501) y los datos no cambian nada. GRANT mínimo, solo en `lacentral_demo`, con el rol dueño:
  `GRANT SELECT ON proveedor_articulo, scrape_corrida TO <rol de la app>;`
- La demo tiene que tener aplicados los scripts que pide el código de `develop` (12, 15, 16 y 17 incluidos).

### Entregable

`backend/db/demo/sembrar_comparador_demo.sql`, más una sección en `backend/db/demo/README.md`.

Mismo patrón que `marcar_en_negro_demo.sql`:

- guarda `current_database() = 'lacentral_demo'`, si no, excepción;
- `ROLLBACK; BEGIN; … COMMIT;`, una sola transacción;
- idempotente: la segunda corrida no duplica ni cambia nada;
- verificación final con `RAISE EXCEPTION` si algún caso no quedó como corresponde, y un `RAISE NOTICE` que liste artículo, código interno y caso que prueba;
- lo aplica alguien con rol dueño (coordinar con Javi o Santi). **Nunca** en `lacentral` ni `lacentral_test`.

### Reglas de los datos

- Solo proveedores `DEMO-01` a `DEMO-05`. No tocar los que scrapea n8n: su próximo cierre de corrida marcaría vencidas las filas mockeadas.
- **Alcance:** filas de catálogo para todos los códigos vigentes de `DEMO-01` a `DEMO-05`, **excepto** los del «Sensor de oxígeno (sonda lambda)» y los de cualquier artículo que ya tenga vinculada una fila de un catálogo real, incluido LC-000017 (el repuesto del guion para Sergio). Las exclusiones mandan sobre las filas «Todas las de DEMO-0x» de la tabla. La verificación final corta si LC-000017 o el sensor quedan con alguna fila de `DEMO-0x`.
- Sin ids ni códigos escritos a mano: `INSERT … SELECT` desde `articulo_codigo_alternativo` (código copiado tal cual, `fecha_retiro IS NULL`), buscando proveedor por `codigo` y artículo por `nombre`. Cortar si no se encuentra. Los ids salen de `RETURNING`.
- Una corrida `SUCCESS` por proveedor (respetar `scrape_corrida_cierre_coherente`: `fin` y `cantidad_items`), y `ultima_corrida_id` del mismo proveedor (FK compuesta).
- Cargar también `proveedor_articulo_historial` para la corrida, así `cantidad_items` coincide.
- Precios inventados a partir de `articulo.precio_costo` (si es NULL, un valor fijo), con factor distinto por proveedor; `precio_lista` mayor que `precio_neto`. Nombres y marcas ficticios, con «(demo)».

### Casos a cubrir

| Artículo (nombre en la siembra) | Armado | Qué se tiene que ver | CA |
|---|---|---|---|
| Filtro de combustible diésel en línea | filas en DEMO-02, 03, 04 y 05, netos distintos, estados `HAY`, `NO_HAY`, `A_CONFIRMAR` y NULL | orden por neto, diferencia contra el más barato, «Último comprado» | 030 CA-002, 032 |
| Filtro de aire panel rectangular | la fila de DEMO-05 con `precio_neto` NULL | va al final, «No informa precio bonificado» | 032 CA-004 |
| Bujía de encendido níquel (juego x4) | la fila de DEMO-02 con `vencido = true` y el neto más bajo | no aparece | D-S7-10 |
| Filtro de habitáculo con carbón activado | segundo código en DEMO-04 (fila nueva en `articulo_codigo_alternativo`) con otra marca y otro stock | dos filas del mismo proveedor; el stock por proveedor es el máximo, no la suma | 054 CA4 |
| Pastillas de freno delanteras | un código extra en DEMO-02 ya retirado (`fecha_retiro` y `usuario_retiro_id` = `admin.demo`), con fila de catálogo barata | no aparece en el comparador | D-S7-25 |
| Sensor de oxígeno (sonda lambda) | sin filas de catálogo (verificar que nadie lo haya vinculado a un catálogo real) | mensaje «Sin proveedores» | 030 CA-004 |
| Todas las de DEMO-03 | una corrida `FAILED` posterior a la `SUCCESS` (con `fin`, `cantidad_items = 0` y `mensaje_error`) | «Falló la última consulta: precio del dd/mm/aaaa» | 050 CA-003 |
| Todas las de DEMO-04 | una corrida `RUNNING` posterior a la `SUCCESS` | sin aviso de falla | 050 CA-003 |
| DEMO-01 a 04 | `url_referencia` `https://example.com/…` solo si está NULL; DEMO-05 sin URL | «Abrir sitio» en unas sí y en otras no | 034 |

La URL va por SQL porque hoy la app no deja modificar un proveedor sin CUIT (ver D2).

### Verificación

Recorrer en el navegador cada fila de la tabla, en vista Compra y Venta, y anotar en la bitácora qué se vio. Correr el script dos veces. Además, medir con `EXPLAIN (ANALYZE, BUFFERS)` la consulta del comparador sobre un artículo vinculado a los catálogos grandes (por ejemplo LC-000017): el join aplica `Trim`/`ToUpper` sobre `proveedor_articulo.codigo`, así que puede recorrer los ~100.000 renglones de cada proveedor. **No está medido.** Si es lento, reportarlo: un índice por expresión es cambio de esquema y lo decide el equipo.

---

## F1 · ALTO · Anular una factura revierte el costo aunque haya una compra posterior válida

**Dónde:** `LaCentral.UseCases/FacturasCompra/CostoAlAnular.cs` y `FacturaCompraRepositorio.AnularConEfectosAsync` (~270-305).

**Problema:** con costo previo guardado, la regla solo compara `CostoActual == CostoPuestoPorLaFactura`. Escenario: costo 80; factura A a 100; factura B (posterior) a 100; se anula A. Por lectura, el costo vuelve a 80 con `ultimo_proveedor_id` = el de B.

**Esperado:** 028 CA-002 v1.2: si «lo cambió otra compra», queda el actual. Debe quedar 100.

**No es** el shortcut declarado (cambio a mano al mismo valor) ni la deuda C7-07 (falta de `FOR UPDATE`): la compra posterior sí se puede detectar en `articulo_historial_compra`.

**Fix propuesto:** el repositorio informa si existe un registro no anulado del artículo, de otra factura, posterior al de la anulada (por `Fecha`, `Id`); `Decidir` no cambia el costo en ese caso. `UltimoProveedorId` sigue saliendo del último registro válido. Recalcular precios como hoy.

**Pruebas:** unitarias en `CostoAlAnularTests` y una PostgreSQL con el escenario A/B. Mantener en verde: sin compra posterior vuelve el previo (incluido NULL); cambio a mano queda; líneas anteriores al script 13.

## F2 · MEDIO · Entradas no validadas que terminan en 500

**Dónde:** altas y modificaciones de clientes y proveedores; `ManejadorExcepcionesGlobal`; `pantallas/terceros/terceros.ts`.

| Caso | Alcanzable desde la pantalla |
|---|---|
| teléfono de más de 60 caracteres, o dirección de más de 120 (22001) | Sí: los campos multivaluados no tienen `maximo` |
| `PUT /api/proveedores/{id}` sin límites: razón social > 120, CUIT > 13, URL > 300 | Solo por API |
| CUIT con otro formato (CHECK `*_cuit_formato`, 23514) | Solo por API |
| cliente con condición fiscal fuera de la lista (CHECK `cliente_condicion_fiscal_valida`) | Solo por API |

**Fix:** validar en los casos de uso y devolver `Invalido` (400) con mensaje por campo; `maximo` en teléfonos y direcciones del formulario. No usar el manejador global como validación.

**Pruebas:** recorrido HTTP por cada fila de la tabla; spec del formulario.

## F3 · MEDIO · Buscar un cliente por CUIT sin guiones no encuentra nada

**Dónde:** `ClienteRepositorio.BuscarAsync` (~85-95).

**Problema:** con 11 dígitos entra por la rama de CUIT, pero compara `CuitCuil == texto`. La base guarda `NN-NNNNNNNN-N`, así que `NNNNNNNNNNN` da vacío. El comentario del código dice lo contrario («sin importar guiones»).

**Fix:** armar el formato canónico a partir de los 11 dígitos y comparar contra eso. Sin tocar los datos.

**Pruebas:** PostgreSQL: con guiones, sin guiones y con espacios devuelve exactamente uno (002 CA-002). Revisar si la búsqueda de proveedores tiene el mismo caso.

## F4 · MEDIO · El comparador puede mostrar los precios de otro artículo

**Dónde:** `pantallas/comparador/comparador.ts`, `elegir()`.

**Problema:** cada clic abre un `forkJoin` sin cancelar el anterior. Si se elige A y enseguida B, y la respuesta de A llega última, quedan los precios de A bajo el nombre de B.

**Fix:** cancelar el pedido anterior (`switchMap`, o `unsubscribe` como en `compartido/listado.ts`). El mismo patrón está en `articulos.ts` `cargarFicha()` (ficha e historial pueden quedar de artículos distintos).

**Pruebas:** spec con las respuestas en orden invertido.

## F5 · MEDIO · Registrar una factura puede quedar colgado después de guardarla

**Dónde:** `pantallas/factura-compra/factura-compra.ts`, `confirmar()`.

**Problema:** después de registrar, el `forkJoin` de fichas no maneja error. Si una ficha falla, `registrando` queda en `true` y nunca se muestra que la factura se guardó; el usuario puede creer que se perdió y volver a cargarla.

**Fix:** informar el éxito apenas responde el alta y tratar la lectura de fichas aparte, con su error visible. Revisar la suscripción a `ficha()` de `elegirArticulo()`, que tampoco maneja error.

**Pruebas:** spec con alta 2xx y ficha en error.

## F6 · BAJOS (un PR por tema, o se anotan como deuda)

- La nota de crédito pide solo las primeras 100 facturas del proveedor (`nota-credito-compra.ts`, `elegirProveedor`): las demás no se pueden elegir.
- `urlReferencia` acepta cualquier URI absoluta, incluso `javascript:`. Angular la neutraliza en el `href`, pero la API debería aceptar solo `http`/`https`.
- La regla «último administrador activo» se comprueba fuera de la transacción de la baja (carrera).
- `RestablecerContrasena` ignora el `bool` de `ActualizarAsync`.
- Los roles se comparan con números mágicos (1, 2) repetidos en varios archivos de Acceso y en `UsuarioRepositorio`.
- `?? 21m` literal en repositorios en lugar de la constante de alícuota general.

---

## 3 · PARAR y preguntar: necesitan decisión del equipo

### D1 · ALTO · Códigos retirados desde la ficha del artículo (deuda C7-08, «lo decide el equipo»)

- `ArticuloRepositorio.ObtenerDetallePorIdAsync` trae los códigos retirados y la ficha los lista igual que los vigentes, con botón «Retirar» (sin confirmación).
- `RetirarCodigoAsync` (HU-ART-03) hace `DELETE` sin mirar `FechaRetiro` ni facturas: borra códigos que figuran en una factura, incluso ya retirados, y después se pueden vincular a otro artículo (contra D-S7-25 y PS-02).
- No estaba anotado: un retirado cuenta para el «un código por proveedor» de la ficha (esa regla es decisión técnica y no se discute acá). No se puede cargar otro, y volver a cargar el mismo responde éxito sin hacer nada.

**Propuesta:** que el retiro desde la ficha aplique la misma regla que desvincular (D-S7-25), siguiendo solo para ADMINISTRADOR; que la ficha no liste los retirados (o los marque, sin botón); y que no cuenten para el límite. Falta definir qué pasa al recargar un código retirado en el mismo artículo.

### D2 · MEDIO · Un proveedor sin CUIT no se puede modificar

El alta admite CUIT vacío, pero la modificación lo exige (caso de uso y formulario). Esos proveedores (los «en negro») no pueden cambiar ni la URL (008 CA-003). Relacionado y ya anotado como deuda de la D-S7-12: la app no escribe `cuit_simulado`. Lo decide Javi.

### D3 · SEGURIDAD · El token sigue valiendo después de una baja

Un usuario dado de baja, con contraseña restablecida o con rol cambiado conserva el acceso hasta que vence el JWT (12 h). Arreglarlo implica revalidar contra la base en cada pedido (o versionar la sesión, con cambio de esquema): es decisión de arquitectura. No agregar bloqueo por intentos: 035 CA-004 lo excluye.

### D4 · Costo tomado de una factura anulada

Costo 80; factura A a 90; factura B a 100. Anular A (queda 100) y después B deja 90, que es el costo que puso A, ya anulada. ¿Corresponde 90 o 80?

### D5 · Redondeo (ya anotado, «sin decidir»)

El sistema redondea el costo unitario antes de multiplicar; en un PDF real de Fazio el total queda 2 centavos arriba del impreso.

---

## 4 · Documentación desactualizada (arreglar de paso, en un commit `docs`)

- `ESTADO.md`, «PRÓXIMA SESIÓN»: figura como pendiente lo que ya está mergeado (#225 a #228).
- `docs/sprint07/BITACORA.md`, bloque «03/12/2026 00:44 · #226, #227 y #228»: sigue «en curso». Confirmar con quien lo abrió antes de cerrarlo.
- `CLAUDE.md`, «Estado del sprint», apunta a `docs/sprint03/ESTADO.md`.
