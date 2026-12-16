# Propuesta · índices para «Vincular catálogo» (RNF-002)

**Estado: propuesta para que decida el equipo. No se aplicó en ninguna base y el script NO está en `backend/db/rescaffold/`.** Lo que se puede decir de rendimiento sale de las mediciones que ya hizo el equipo; **el `EXPLAIN` antes/después no se midió** (ver «Qué falta medir»).

## 1 · El problema
- `proveedor_articulo` tiene **230.092 filas** en `lacentral_demo`.
- Tras #261, la búsqueda de «Vincular catálogo» tarda **~8 s las exactas y 11–17 s las aproximadas** (medido por el equipo en la demo). El requisito RNF-002 es **2 s**.
- La API corta cada una de las dos consultas a los 30 s; una búsqueda legítima puede llegar a ~60 s en el peor caso (y choca con el tiempo de espera global del frontend; ver el comentario de revisión en #258).

## 2 · Qué consultas se hacen
Las dos viven en `CatalogoCandidatosRepositorio` (#261). Ambas leen `proveedor_articulo pa` unida a `proveedor` (activo) y, por `LEFT JOIN`, a `articulo_codigo_alternativo`, con `NOT pa.vencido`.

**a) Exactas** (`BuscarExactasAsync`): la clave del texto buscado contra cuatro columnas **normalizadas fila por fila**:

```sql
@clave IN (N(pa.codigo), N(pa.numero_original), N(pa.codigo_barras), N(pa.nombre))
-- N(x) = regexp_replace(translate(upper(x), 'ÁÉÍÓÚÜÑáéíóúüñ', 'AEIOUUNAEIOUUN'), '[^A-Z0-9]', '', 'g')
```
Como `N(...)` se calcula sobre cada fila, ningún índice sirve hoy: es un recorrido completo del catálogo (el comentario del código dice «bajar de ahí pide índices de expresión»). Ya se mitigó con paralelismo (de 15 s a 8 s).

**b) Aproximadas** (`BuscarAproximadasAsync`): dos ramas unidas:
1. `n.nombre % t`: **usa** `ix_proveedor_articulo_nombre_trgm` (GIN `gin_trgm_ops`, ya existe).
2. `similarity(n.numero_original, t) >= @umbral`: **no puede usar ningún índice** (la función sobre la columna no es un operador indexable) y recorre todo el catálogo. Es la parte más probable del 11–17 s. El comentario del código lo dice: «numero_original no tiene índice».

## 3 · Borrador del script (no aplicar)

```sql
-- BORRADOR · decide el equipo · no aplicado en ninguna base.
-- Requiere pg_trgm (ya instalada: la usa ix_proveedor_articulo_nombre_trgm).
-- CONCURRENTLY: no bloquea las escrituras, pero no corre dentro de una transacción.

-- (a) Exactas: índices de expresión con LA MISMA expresión que usa la consulta.
--     PostgreSQL solo los usa si el texto de la expresión coincide y el predicado parcial
--     (NOT vencido) también; por eso se repite tal cual.
CREATE INDEX CONCURRENTLY ix_pa_clave_codigo
    ON proveedor_articulo ((regexp_replace(translate(upper(codigo), 'ÁÉÍÓÚÜÑáéíóúüñ', 'AEIOUUNAEIOUUN'), '[^A-Z0-9]', '', 'g')))
    WHERE NOT vencido;

CREATE INDEX CONCURRENTLY ix_pa_clave_numero_original
    ON proveedor_articulo ((regexp_replace(translate(upper(numero_original), 'ÁÉÍÓÚÜÑáéíóúüñ', 'AEIOUUNAEIOUUN'), '[^A-Z0-9]', '', 'g')))
    WHERE NOT vencido AND numero_original IS NOT NULL;

CREATE INDEX CONCURRENTLY ix_pa_clave_codigo_barras
    ON proveedor_articulo ((regexp_replace(translate(upper(codigo_barras), 'ÁÉÍÓÚÜÑáéíóúüñ', 'AEIOUUNAEIOUUN'), '[^A-Z0-9]', '', 'g')))
    WHERE NOT vencido AND codigo_barras IS NOT NULL;

CREATE INDEX CONCURRENTLY ix_pa_clave_nombre
    ON proveedor_articulo ((regexp_replace(translate(upper(nombre), 'ÁÉÍÓÚÜÑáéíóúüñ', 'AEIOUUNAEIOUUN'), '[^A-Z0-9]', '', 'g')))
    WHERE NOT vencido;

-- (b) Aproximadas por número original: trigramas sobre la columna.
CREATE INDEX CONCURRENTLY ix_pa_numero_original_trgm
    ON proveedor_articulo USING gin (numero_original gin_trgm_ops)
    WHERE numero_original IS NOT NULL;

ANALYZE proveedor_articulo;
```

### Qué hay que cambiar en el código para que (b) sirva (no es parte del script)
`similarity(n.numero_original, t) >= @umbral` no usa el índice. Hay que escribirlo con el operador, como ya se hace con el nombre: `n.numero_original % t` (el umbral ya se fija con `pg_trgm.similarity_threshold` en la transacción). Es un cambio chico en `SqlAproximadas` con su test, y **hay que verificar que devuelva las mismas filas** (el operador `%` usa `>=` el umbral, igual que el filtro actual, pero conviene comprobarlo con un test).

### Cuidados
- **(a) depende de que el planificador use `BitmapOr`** sobre los cuatro índices al reescribir `@clave IN (e1,…,e4)` como cuatro igualdades. Es lo esperable, pero **se confirma con `EXPLAIN`** antes de proponer el script como definitivo.
- Las funciones `upper`, `translate` y `regexp_replace` son `IMMUTABLE`, así que se pueden indexar. Si en algún entorno cambia el locale de la base, los índices de expresión con `upper()` se reconstruyen (REINDEX).
- Peso: cinco índices sobre 230 mil filas, con texto largo en `nombre`. **No medí el tamaño**; hay que ver el `pg_relation_size` después de crearlos en una copia.
- Costo de escritura: la importación y el scrape escriben `proveedor_articulo`; cada índice suma trabajo a esas cargas. Medir una corrida del scrape antes y después.
- El script de re-scaffold del esquema (`backend/db/rescaffold/`) es **Database First**: si el equipo lo aprueba, va como un script numerado nuevo, con su re-scaffold, **y no antes**.

## 4 · Qué falta medir (no se midió)
Esta propuesta se redactó en una sesión sin acceso a `lacentral_demo` ni a `lacentral_test`, así que **no hay `EXPLAIN` propio**. Lo que sigue es el procedimiento para que lo corra quien tenga acceso, **solo lectura** (`EXPLAIN ANALYZE` de un `SELECT` no escribe; igual, en `lacentral_demo`, nunca en `lacentral`):

```sql
-- Antes (sin los índices). Reemplazar 'XXX' por una clave real, por ejemplo la de un código exacto.
EXPLAIN (ANALYZE, BUFFERS)
SELECT pa.id
  FROM proveedor_articulo pa
  JOIN proveedor p ON p.id = pa.proveedor_id AND p.activo
 WHERE NOT pa.vencido
   AND 'XXX' IN (
        regexp_replace(translate(upper(pa.codigo), 'ÁÉÍÓÚÜÑáéíóúüñ', 'AEIOUUNAEIOUUN'), '[^A-Z0-9]', '', 'g'),
        regexp_replace(translate(upper(pa.numero_original), 'ÁÉÍÓÚÜÑáéíóúüñ', 'AEIOUUNAEIOUUN'), '[^A-Z0-9]', '', 'g'),
        regexp_replace(translate(upper(pa.codigo_barras), 'ÁÉÍÓÚÜÑáéíóúüñ', 'AEIOUUNAEIOUUN'), '[^A-Z0-9]', '', 'g'),
        regexp_replace(translate(upper(pa.nombre), 'ÁÉÍÓÚÜÑáéíóúüñ', 'AEIOUUNAEIOUUN'), '[^A-Z0-9]', '', 'g'));
```
El «después» necesita los índices creados, o sea **escribir** en el esquema: se hace **en una copia** de la demo (o en `lacentral_test`) que el equipo autorice, no en `lacentral_demo` ni `lacentral`.

| Consulta | Antes (ms) | Después (ms) | Plan después (BitmapOr / Seq Scan) |
|---|---|---|---|
| Exactas, clave de un código | `__` | `__` | `__` |
| Exactas, clave sin resultados | `__` | `__` | `__` |
| Aproximadas, texto de nombre | `__` | `__` | `__` |
| Aproximadas, número original | `__` | `__` | `__` |

## 5 · Para decidir (equipo)
1. ¿Se aprueba el script (a) y (b)? Si sí: script numerado nuevo en `backend/db/rescaffold/` con re-scaffold.
2. ¿Se acepta el cambio de `SqlAproximadas` a `%`?
3. Si con los índices la búsqueda sigue sobre los 2 s: ¿se replantea el RNF-002 para este caso o se cambia el enfoque (por ejemplo, una columna de clave normalizada materializada y mantenida por la carga del catálogo)? Esa alternativa cambia el modelo de datos y no se propone acá.
