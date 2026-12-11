# C3 · `lacentral_demo`

Base para mostrarle el sistema a Sergio. **Datos inventados**: 5 proveedores, 30 artículos con
2 a 4 códigos de proveedor cada uno, y 15 facturas de compra entre agosto y octubre de 2026, con
el mismo artículo comprado a proveedores distintos, a precios distintos y en fechas distintas.

Hoy la demo tiene **8 proveedores**: los 5 de `sembrar_demo.cs` (`DEMO-01` a `DEMO-05`), Expoyer
(`00035`, cargado a mano por el equipo, sin sufijo «(demo)») y ETMAN y Fazio, del complemento de
la sección 4 (`DEMO-06` y `DEMO-07`).

No se demuestra sobre `lacentral_test` (los tests crean y borran esquemas ahí) ni sobre
`lacentral` (datos reales de la empresa).

## 1 · Crear la base (lo hace el equipo, una vez)

El rol de desarrollo no tiene `CREATEDB` ni `CONNECT` sobre `lacentral`. Con un rol que sí:

```sql
CREATE DATABASE lacentral_demo;
-- dentro de lacentral_demo:
--   la PARTE A de ../base_completa.sql (sin la PARTE B ni la C: no se importa Multisoft),
--   ../rescaffold/01 a 04, en orden,
--   y el 07 SOLO cuando el código que se demuestra tenga el re-scaffold del 07.
GRANT CONNECT ON DATABASE lacentral_demo TO <rol de desarrollo>;
```

El esquema de la base tiene que ser el mismo que el código que corre contra ella.

## 2 · Levantar la API contra la base de demo

```fish
set -x ConnectionStrings__Postgres "<cadena de lacentral_demo>"
set -x Jwt__Key (head -c 48 /dev/urandom | base64)
dotnet run --project backend/LaCentral.Api --urls http://localhost:5181
```

## 3 · Sembrar

```fish
set -x LACENTRAL_DEMO_PG "<cadena de lacentral_demo>"
set -x LACENTRAL_DEMO_CLAVE "<clave de los usuarios de demo>"   # no va al repo
dotnet run backend/db/demo/sembrar_demo.cs
```

- Corre una sola vez y sobre una base vacía: si encuentra proveedores, artículos o usuarios, aborta.
- Escribe solo en `lacentral_demo` (la otra excepción es un ensayo: un esquema `demo_ensayo_*`
  dentro de `lacentral_test`).
- Usuarios: `admin.demo` (ADMINISTRADOR, Fragueiro) y `operador.demo` (OPERADOR, San Vicente),
  los dos con `LACENTRAL_DEMO_CLAVE`.
- Proveedores, artículos y compras entran **por la API**: el stock, el costo vigente, el historial
  y los precios por modalidad salen de los casos de uso reales. Por SQL van solo los usuarios y la
  fecha de registro de cada compra (la API estampa «ahora»).

## 4 · Complemento: proveedores para el reconocimiento por razón social (Fix E, #196)

Se corre **después** de `sembrar_demo.cs`, con SQL contra `lacentral_demo`. No hay `psql` en todas las
máquinas: se aplicó con un `.cs` de una sola vez que ejecuta el archivo con Npgsql.

`sembrar_proveedores_pdf.sql` agrega `DEMO-06` «ETMAN Repuestos (demo)» y `DEMO-07` «Fazio (demo)»:
activos y **sin CUIT**, para que ningún CUIT del PDF los ubique. Desde el Fix E2 (D-S7-12) eso no
alcanza: por razón social solo se busca entre los proveedores en negro (ver 4 bis). Hoy se marca
solo Fazio; **un PDF de ETMAN no asigna proveedor por razón social y hay que elegirlo a mano**.

- **SQL directo**, excepción a «por la API» de la sección 3: son dos filas sin CUIT, hechas
  a propósito para probar el reconocimiento por razón social del Fix E.
- **Solo `lacentral_demo`**: tiene una guarda que corta con una excepción si `current_database()`
  es otra. No tocar `lacentral` ni `lacentral_test`.
- **Idempotente por `codigo`** (`ON CONFLICT (codigo) DO NOTHING`) y una sola transacción, con
  verificación final: exactamente un ETMAN y un Fazio activos.
- Expoyer ya está en la demo; no se siembra.

### 4 bis · Marcarlos en negro (Fix E2, D-S7-12)

Después del anterior, `marcar_en_negro_demo.sql` pone `cuit_simulado = true` **solo en `DEMO-07`
«Fazio (demo)»**. Sin eso, un PDF de Fazio sin CUIT conocido no lo reconoce; una factura A no se asigna
nunca por razón social. No marca a ETMAN ni a Expoyer, y no desmarca nada.
Solo `lacentral_demo` (tiene guarda), idempotente; lo aplica Javi o Santi.

## 5 · Datos del comparador (T1 del spec de la auditoría del 04/12/2026)

`sembrar_comparador_demo.sql` carga filas de catálogo **inventadas** para `DEMO-01` a `DEMO-05`, así el
comparador tiene qué mostrar para los artículos de `sembrar_demo.cs` (sus códigos `AC-…`, `RM…`, etc.
no están en ningún catálogo real). Lo aplica Javi o Santi con el rol dueño. **Nunca** en `lacentral`
ni en `lacentral_test`: tiene guarda.

**Antes de aplicarlo:**

- La demo tiene que tener los scripts 12, 15, 16 y 17 y `sembrar_demo.cs` corrido.
- El rol con el que corre la app necesita leer el catálogo; sin eso el comparador da 500 (42501) y
  estos datos no cambian nada. GRANT mínimo, solo en `lacentral_demo`:
  `GRANT SELECT ON proveedor_articulo, scrape_corrida TO <rol de la app>;`

**Qué hace:**

- Solo `DEMO-01` a `DEMO-05`. No toca los proveedores que scrapea n8n (Expoyer, Autocor, Fazio,
  ETMAN): su próximo cierre de corrida marcaría vencidas las filas mockeadas.
- Una corrida `SUCCESS` por proveedor, con su `proveedor_articulo_historial` (`cantidad_items` =
  filas del historial), y una fila de catálogo por cada código vigente, copiado tal cual de
  `articulo_codigo_alternativo`. **Excluye** el «Sensor de oxígeno (sonda lambda)», LC-000017 y
  cualquier artículo que ya tenga vinculada una fila de un catálogo real.
- Sin ids ni códigos a mano: proveedores por `codigo`, artículos por `nombre`; corta si falta uno.
  Los dos códigos extra (el segundo del habitáculo en DEMO-04 y el retirado de las pastillas en
  DEMO-02) se derivan del sembrado, con sufijo `-2` y `-R`.
- Precios a partir de `articulo.precio_costo` (10.000 si es NULL), con un factor por proveedor;
  `precio_lista` = neto sin descuentos × 1,40. Nombres y marcas con «(demo)».
- `url_referencia` `https://example.com/demo-0x` en DEMO-01 a 04, solo si está NULL. DEMO-05 sin URL.
- Una transacción, idempotente: la segunda corrida no inserta ni cambia nada (las corridas se
  reconocen por `ejecucion_n8n` = `demo-comparador…`).

| Artículo | Armado | Qué se tiene que ver |
|---|---|---|
| Filtro de combustible diésel en línea | DEMO-02 a 05, netos distintos, `HAY`, `NO_HAY`, `A_CONFIRMAR` y NULL | orden por neto, diferencia, «Último comprado» (030 CA-002, 032) |
| Filtro de aire panel rectangular | DEMO-05 con `precio_neto` NULL | al final, «No informa precio bonificado» (032 CA-004) |
| Bujía de encendido níquel (juego x4) | DEMO-02 vencida y la más barata | no aparece (D-S7-10) |
| Filtro de habitáculo con carbón activado | dos códigos en DEMO-04, otra marca, stock 4 y 7 | dos filas del mismo proveedor; stock del proveedor 7, no 11 (054 CA4) |
| Pastillas de freno delanteras | código `-R` de DEMO-02 retirado por `admin.demo`, fila a mitad de precio | no aparece (D-S7-25) |
| Sensor de oxígeno (sonda lambda) | sin filas | «Sin proveedores» (030 CA-004) |
| Todas las de DEMO-03 | corrida `FAILED` posterior a la `SUCCESS` | «Falló la última consulta: precio del dd/mm/aaaa» (050 CA-003) |
| Todas las de DEMO-04 | corrida `RUNNING` posterior a la `SUCCESS` | sin aviso de falla (050 CA-003) |
| DEMO-01 a 04 / DEMO-05 | con URL / sin URL | «Abrir sitio» en unas sí y en otras no (034) |

La verificación final corta con excepción si algún caso no quedó así, o si LC-000017 o el sensor
quedan con filas de DEMO-0x; si el último proveedor del combustible no es DEMO-02 a 05 solo avisa
(depende de las compras de la demo). Al final lista artículo, código interno y caso.

Probado el 04/12/2026 en un PostgreSQL 18 local descartable (esquema de `base_completa.sql` + 01 a
17, siembra que imita `sembrar_demo.cs`): dos corridas, la segunda sin diferencias; las guardas de
base equivocada y de sensor vinculado cortan. **Falta** aplicarlo en la demo, recorrer la tabla en
el navegador (vistas Compra y Venta) y medir con `EXPLAIN (ANALYZE, BUFFERS)` la consulta del
comparador sobre LC-000017: el join aplica `upper(trim(…))` sobre `proveedor_articulo.codigo` y
puede recorrer los ~100.000 renglones de cada proveedor. Un índice por expresión es cambio de
esquema: lo decide el equipo.

## Ensayo del 04/11/2026

Sobre el esquema de `develop` (scripts 01 a 04), en `lacentral_test.demo_ensayo_c3`:
2 usuarios, 5 proveedores, 30 artículos, 90 códigos, 15 facturas, 180 líneas, 15 fechas
distintas. Cada artículo tiene de 2 a 4 compras a proveedores distintos y a precios distintos.
