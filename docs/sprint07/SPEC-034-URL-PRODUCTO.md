# SPEC · 034 v1.1 · «Abrir sitio» lleva a la página del artículo en el proveedor

> 11/12/2026 · Santi, con Claude. Lo decidió Santi el 11/12/2026 (D-S7-34): el link del comparador lleva a la
> ficha del artículo en el sitio del proveedor, con la URL que trae el scrape. Hoy lleva a `proveedor.url_referencia`
> (la portada) o no aparece.

## Objetivo

Desde el comparador, que el vendedor caiga **en la página de ese repuesto** en el sitio del proveedor, no en la portada.
Así puede ver la ficha, el stock y el precio en la fuente sin tener que buscarlo de nuevo (034, «verificar la
información en la fuente»).

## Alcance

| Pieza | Cambio |
|---|---|
| Esquema | **Script 18:** `proveedor_articulo.url_producto VARCHAR(1000)` NULL, con CHECK `proveedor_articulo_url_producto_http`: NULL o `^https?://` (sin distinguir mayúsculas). Idempotente, una transacción y verificación final, como el 17. Lo aplica Santi en `lacentral_test`, `lacentral_demo` y `lacentral` (con backup). Re-scaffold después. |
| n8n | `CONTRATO-N8N.md` b): **`$20` = URL del artículo en el portal**. Va en el INSERT y en el `ON CONFLICT … DO UPDATE`: si un scrape no la manda, queda NULL. El workflow que use la sentencia vieja, de 19 parámetros, sigue funcionando y no toca la columna. |
| API | `GET /api/articulos/{id}/comparador`: cada fila suma `urlProducto` (la del renglón del catálogo). `urlReferencia` queda como está. |
| Pantalla | «Abrir sitio» apunta a `urlProducto` si la fila la tiene, y si no, a `urlReferencia`. Si no hay ninguna de las dos, no se muestra (034 CA-002). Sigue en otra pestaña con `noopener noreferrer` (CA-003). |
| Proforma | 034 v1.1: suma el CA-004. |

**Fuera de alcance:** armar la URL desde una plantilla por proveedor (la opción B, descartada el 11/12), y cambiar los
workflows de n8n, que están fuera del repo y los actualiza Santi.

## Reglas

- **034 CA-004 (nuevo):** dado que el renglón del catálogo tiene URL del artículo, cuando se muestra el comparador,
  «Abrir sitio» abre esa página. Si no la tiene, se comporta como CA-001 y CA-002 (la URL del proveedor o nada).
- La URL del artículo solo se guarda si es http o https. La sentencia b) guarda NULL cualquier otra (relativa,
  `javascript:`, `ftp:`) y el renglón entra igual, con su precio: una URL rota no puede costar el dato de precio.
  La base es la última barrera: un INSERT a mano con otro esquema lo rechaza (23514), igual que F6 con
  `url_referencia`. Angular igual neutraliza un `javascript:` en el `href`.
- Las dos filas de un mismo proveedor (054 CA4) pueden llevar a páginas distintas: la URL es por renglón, no por
  proveedor.

## Fuentes de datos

- `proveedor_articulo.url_producto` la escribe n8n en cada scrape. Expoyer: la ficha del producto en el portal
  (Santi confirma de qué campo sale o cómo se arma).
- `proveedor.url_referencia`: sigue siendo el respaldo.

## Errores

- Una URL sin http/https desde n8n no es un error: b) la guarda NULL y ese renglón cae al respaldo de CA-001.
  Lo mismo una de más de 1000 caracteres. Si el scrape arma URLs relativas (`/p/123`), el workflow las tiene que
  completar con el dominio antes de b).
- Una URL de otro esquema escrita fuera del contrato la rechaza la base (23514 `proveedor_articulo_url_producto_http`).

## Pruebas

1. `Script18PostgreSqlTests` (PostgreSQL real, corre el archivo tal cual):
   - se aplica dos veces y la segunda no cambia nada;
   - acepta http y https (también en mayúsculas) y NULL;
   - rechaza `javascript:`/`ftp:` con 23514 y el nombre de la restricción;
   - (en `CatalogoProveedorPostgreSqlTests`) la sentencia b) del contrato con `$20` la guarda, guarda NULL una
     relativa o `javascript:` sin perder el renglón, y un upsert sin URL la vacía.
2. `ComparadorApiPostgreSqlTests`: `urlProducto` viene por renglón; dos códigos del mismo proveedor traen cada uno su URL.
3. `comparador.spec.ts`: con `urlProducto`, el link va ahí; sin ella, a `urlReferencia`; sin ninguna, no hay link.
4. Suite completa backend y frontend; `verificador-tdd` y `auditor-persistencia` (toca esquema y repositorio).

## Criterios de aceptación

- 034 CA-001 a CA-003 siguen pasando.
- CA-004 con test de API y de pantalla.
- Script 18 aplicado en `lacentral_test` y re-scaffold sin otras diferencias de modelo.

## Preguntas abiertas (para Santi)

1. Expoyer: ¿de qué campo sale la URL de la ficha, o con qué patrón se arma (`…/producto/{internalCode}`)?
2. Autocor, Fazio y ETMAN: ¿sus scrapes tienen la URL de cada producto?
