# Sistema visual · La Central

> **Regla permanente del frontend.** Toda pantalla, componente o cambio visual de
> `frontend/` se hace con este sistema: colores, tipografía, espaciado, fondos, íconos,
> estados y animaciones. No se inventan valores nuevos.
>
> - **Dirección vigente: «Mostrador»** (`docs/diseno/SPEC-MOSTRADOR-CLAUDE-CODE.md`, pedido de Javi
>   del 01/12/2026, con tema claro y oscuro). Donde difiera de las capturas o del prototipo, manda
>   este documento (norma aprobada por Javi el 01/12/2026). Las 13 capturas de `docs/diseno/referencias/` y el prototipo quedan como
>   referencia de textos y de composición de las pantallas.
> - **Implementación:** los tokens viven en `frontend/src/styles.css`. Un componente usa
>   `var(--token)`, **nunca** un color, tamaño o duración escrito a mano.
> - **Cambiar este documento** (un token nuevo, otra variante de botón) lo aprueba Javi
>   antes de implementarlo, y se cambia en el mismo commit que el código.

---

## 1 · Principios · son requisito, no gusto

El sistema que reemplazamos es *"una cosa llena de botones por todos lados"*, y el personal
aprende en el momento porque no hay manuales. Cada pantalla tiene que poder usarse sin que
nadie la explique:

1. **Una sola acción principal por pantalla.** Un solo botón `primario` visible a la vez.
   El resto, `secundario` o en un menú.
2. **Lo importante, primero y grande.** El dato que decide (precio, existencia, estado)
   se lee sin buscarlo.
3. **Cada dato con su fecha** cuando puede estar viejo (costos, precios de proveedor).
4. **Lo seguro separado de lo probable.** Coincidencias exactas arriba, aproximaciones abajo.
5. **Nunca un cero que no es cero.** Sin dato es "Sin costo" o el motivo que manda la API,
   nunca `$ 0,00`. Un vacío es un estado vacío con mensaje, nunca una tabla vacía.
6. **Lo destructivo pide confirmación** en un modal propio, nunca `window.confirm`.
7. **El frontend no decide reglas de negocio.** Muestra lo que devuelve la API. Ocultar una
   acción según el rol no es autorizar: el backend sigue mandando.

---

## 2 · Color · temas claro y oscuro

Un solo juego de nombres. El claro está en `:root` y el oscuro lo redefine en
`:root[data-tema='oscuro']`. El atributo lo pone `diseno/tema.ts`: arranca con el tema del sistema,
el botón del encabezado y del acceso lo alterna, y la elección se guarda en el navegador.

| Token | Claro | Oscuro | Uso |
|---|---|---|---|
| `--rojo` | `#c91d18` | igual | Botón primario, módulo activo, filete |
| `--rojo-osc` | `#a51713` | igual | Relleno del primario al apoyar el cursor |
| `--rojo-tinte` | `#fceceb` | `#3b2022` | Selección suave, aviso de error, hover de botones blancos |
| `--rojo-borde` | `#e3a6a2` | `#9a4a47` | Borde de `peligro-borde` y foco de botones blancos |
| `--rojo-foco` | `rgba(201,29,24,.45)` | `rgba(255,128,120,.75)` | Contorno de foco (3 px) |
| `--enlace` | `#c91d18` | `#ff958f` | Texto rojo: enlaces, `peligro-borde`, campo inválido |
| `--peligro` / `--peligro-osc` | `#a91c16` / `#7c110d` | `#b3221c` / `#8c1712` | Botón `peligro` |
| `--error-texto` | `#7d1410` | `#ffbab5` | Texto del aviso de error |
| `--tinta` | `#202124` | `#ececee` | Texto principal |
| `--texto-2` | `#5b5c62` | `#b9bbc3` | Texto secundario |
| `--texto-3` | `#6b6c73` | `#a2a4ad` | Ayudas |
| `--grafito` | `#252529` | `#0f1012` | Menú lateral y barra superior angosta |
| `--fondo` | `#f5f6f8` | `#17181b` | Fondo de la aplicación |
| `--superficie` / `--superficie-2` | `#ffffff` / `#f8f9fa` | `#202126` / `#25262c` | Tarjetas, modales, tablas / filas alternas |
| `--chip` | `#eef0f3` | `#2f3138` | Chips de código, hover de filas, aviso info |
| `--linea` / `--linea-2` | `#d9dce2` / `#c3c7cf` | `#373942` / `#4d505a` | Separadores / borde del botón secundario |
| `--borde-campo` | `#888c96` | `#777a85` | Borde de campos (contraste de control) |
| `--aviso-fondo` / `--aviso-texto` / `--aviso-chip` | `#fcf4e7` / `#6b4a0e` / `#f8ead2` | `#342a12` / `#f2d28c` / `#4b3b16` | Alertas |
| `--ok-fondo` / `--ok-texto` | `#e8f3ec` / `#1e6a3b` | `#163121` / `#95dbab` | Éxito, estado Activo |
| `--deshab-fondo` / `--deshab-texto` | `#e7e7ea` / `#8b8c92` | `#2d2e34` / `#7f818a` | Deshabilitado |
| `--blanco` | `#ffffff` | igual | Texto sobre rojo y grafito |
| `--texto-lateral` / `--lateral-hover` | `#c9cad0` / blanco 8 % | igual | Menú lateral |
| `--sombra` / `--sombra-suave` | negro 35 % / 8 % | negro 60 % / 40 % | Modales / tarjetas |
| `--borde-oscuro` | blanco 32 % | igual | Borde de botones sobre grafito |
| `--velo` / `--velo-menu` | negro 24 % / 55 % | 55 % / 65 % | Detrás del modal / del panel de menú |
| `--fondo-hex-respaldo` | `#2b2b2e` | igual | Fondo del acceso (§5) |
| `--grosor-foco` | `3px` | igual | Contorno de foco |
| `--dur-giro` | `800ms` | igual | Una vuelta del indicador de carga |

Reglas:
- **El rojo del logo viene en la imagen** y no se recolorea; la interfaz usa `--rojo` (blanco
  encima: ~5,8:1, AA). El texto rojo usa `--enlace`, que cambia con el tema.
- **Rojo = marca y acción**, no decoración. Para errores se usa el aviso de error.
- Un valor negativo (por ejemplo, stock) se marca con el estilo de error.
- Un color nuevo se define en los dos temas. `botones.spec.ts` mide el contraste AA en ambos.

---

## 3 · Tipografía

| Token | Familia | Uso |
|---|---|---|
| `--f-titulo` | *Barlow Semi Condensed*, `'Arial Narrow', Arial, sans-serif` | Títulos `h1`–`h3`, 700 |
| `--f-texto` | *Noto Sans*, `system-ui, 'Segoe UI', Roboto, Arial, sans-serif` | Todo el texto |
| `--f-mono` | *JetBrains Mono*, `ui-monospace, Consolas, 'Courier New', monospace` | Códigos (interno, de proveedor), números de comprobante |

Pesos que existen: Barlow 500, 600 y 700; Noto Sans 400, 500, 600;
JetBrains Mono 400, 500. **No se usan otros.**

| Elemento | Tamaño | Notas |
|---|---|---|
| Texto base (`body`) | 14 px / 1.5 | `-webkit-font-smoothing: antialiased`. Campos: 16 px hasta 760 px |
| `h1` | 30 px / 1.15 (26 px hasta 760 px) | Uno por pantalla |
| `h2` | 19 px (17 px dentro de tarjeta) | |
| Tabla | 13.5 px | |
| Etiqueta de campo, aviso | 13 px | |
| Ayuda, metadato, fecha | 12.5 px | |
| Chip, etiqueta de estado | 11.5–12 px | |
| Título de la pantalla de acceso | `clamp(34px, 4.3vw, 52px)` | Solo ahí |

Títulos con `letter-spacing: .005em` y `text-wrap: balance`. Las fuentes se cargan como se decidió en la Fase 1 del rediseño
(ver `docs/sprint04/ESTADO.md`), **siempre** con la pila de respaldo.

**Números:** montos con `Intl.NumberFormat('es-AR', { minimumFractionDigits: 2, maximumFractionDigits: 2 })`
(el pipe `number` de Angular con locale `es-AR` es equivalente). El frontend formatea, no
redondea por su cuenta ni recalcula.

---

## 4 · Espaciado, bordes y layout

- **Escala de espacios:** 4, 6, 8, 10, 12, 14, 16, 18, 20, 24, 32 px.
- **Radios:** 6 px en botones, campos, chips y avisos; 8 px en tarjetas y modales.
- **Tarjeta:** cabecera `18px 22px`, cuerpo `22px 24px`, pie `14px 22px` (16 px hasta 760 px).
- **Ancho máximo del contenido:** 1440 px; formularios y fichas, 1020 px (`.ancho-form`).
- **Cortes:** 1200 px (marco) y 760 px (celular: una columna, 16 px de margen, controles de 44 px;
  también con puntero táctil). **Ninguna pantalla tiene desplazamiento horizontal.** Una tabla
  ancha se desplaza **dentro de su caja** (`.tabla-caja`), nunca la página.

### Marco y navegación

- **Desde 1200 px:** menú lateral fijo de 256 px sobre `--grafito`, marca compacta arriba, cada
  módulo con ícono y nombre completo; el activo, en `--rojo` con `aria-current`. Barra superior
  clara de 60 px con usuario, rol, botón de tema y Salir.
- **Debajo de 1200 px:** barra superior sobre grafito con «Abrir menú», marca, usuario y rol, tema y
  Salir. El menú es un `<dialog>` modal: se cierra al elegir destino, con Escape, con «Cerrar menú»
  o tocando el fondo; bloquea el scroll. Al cerrar a mano el foco vuelve al botón; al navegar, va al
  título de la pantalla.
- Hay **un solo** `<nav>`: el mismo `<dialog>` es la barra fija en escritorio.
- «Saltar al contenido» es el primer elemento enfocable.
- Un título por pantalla (el del módulo). Las tarjetas llevan nombres de sección, no lo repiten.
- La acción «Nuevo …» de un listado va arriba de la búsqueda, secundaria.
- Antes de la primera búsqueda el listado muestra qué hacer; durante la carga lo dice; «sin
  resultados» solo con la respuesta.

---

## 5 · Fondos

- **Aplicación:** `--fondo` liso.
- **Hexagonal:** solo en la pantalla de acceso. **Pendiente:** `public/fondo-hex.jpg` no está en el
  repositorio; se ve el color de respaldo. Es el panal de la
  imagen de marca de La Central: hexágonos en relieve, grises oscuros (de `#131313` a `#4e4c52`),
  con luz que aclara hacia abajo. Imagen estática `public/fondo-hex.jpg` (1600×1100, JPEG,
  < 250 KB) con color de respaldo `#2b2b2e`. **No** se dibuja con canvas ni JavaScript.
  Sobre el panal, el texto va en blanco y con peso alto, como en la imagen de marca.
- Detrás del modal: velo `--velo`, sobre la pantalla, que sigue a la vista.
- No se agregan degradados, imágenes ni texturas que no estén en las referencias.

---

## 6 · Íconos y marca

- **Íconos:** SVG en línea, `viewBox="0 0 24 24"`, `fill="none"`, `stroke="currentColor"`,
  `stroke-width="1.8"`, puntas y uniones redondeadas, `aria-hidden="true"` y
  `focusable="false"`. Toman el color del texto. **Sin librerías de íconos.**
- Un botón que es solo ícono lleva `aria-label`.
- **Marca:** el logo original, «REPUESTOS» arriba y «LA CENTRAL» abajo, con la «C» roja.
  `public/logo-la-central.png` es un recorte de la pieza con panal que pasó Javi (01/12/2026):
  los mismos píxeles sin el fondo, nada redibujado. Va en un solo componente, `diseno/marca.ts`,
  con dos variantes: completa (acceso) y compacta (marco). Es blanco y rojo: **solo sobre fondo
  oscuro**. No se estira ni se recolorea, y ninguna pantalla dibuja su propia versión. Si aparece
  el archivo vectorial o transparente del diseñador, reemplaza a este recorte.

---

## 7 · Botones

Alto 40 px, 44 px en celular y puntero táctil (`chico`: 32 px / 44 px, `padding: 0 12px`, 13 px). Un `button` **sin clase es
`secundario`**: el `primario` se declara con la clase `.primario` (§1, una sola acción
principal). Variantes:

| Variante | Reposo | Relleno al apoyar el cursor |
|---|---|---|
| `primario` | `--rojo`, texto blanco | `--rojo-osc` |
| `peligro` | `--peligro`, texto blanco | `--peligro-osc` |
| `secundario` | `--superficie`, borde `--linea-2`, texto `--tinta` | `--rojo-tinte` |
| `peligro-borde` | `--superficie`, borde `--rojo-borde`, texto `--rojo` | `--rojo-tinte` |
| `oscuro` (sobre grafito) | transparente, borde `--borde-oscuro`, texto blanco | `--rojo` |

**Cuándo `peligro` y cuándo `peligro-borde`:** el relleno sólido `peligro` se usa una sola vez,
en el punto sin retorno. El botón de la pantalla que abre el diálogo no compromete nada todavía,
así que es `peligro-borde`; el de confirmar dentro del modal sí, así que es `peligro`. Dentro del
modal confirmar es la única acción, así que puede ir sólido sin competir con nada (§1.1).

Comportamiento, igual en todas:
1. Al apoyar el cursor, una capa (`::before`) entra **desde el borde superior** y llena el
   botón: `transform: scaleY(0 → 1)`, `transform-origin: top`, `var(--dur-relleno)` (300 ms),
   `var(--ease)` (`cubic-bezier(.4,0,.2,1)`). Al salir, se retrae hacia arriba.
2. Texto e ícono siempre encima: `isolation: isolate` en el botón, `z-index: -1` en la capa.
   El color del texto no cambia durante la transición.
3. `:focus-visible`: la misma capa más `outline: var(--grosor-foco) solid var(--rojo-foco); outline-offset: 2px`.
4. Al presionar: se oscurece, **sin moverse ni cambiar de tamaño**.
5. **Cargando:** conserva el ancho, indicador giratorio (`@keyframes girar`), texto
   "Guardando…" (o el que corresponda), `disabled`, `aria-busy="true"`, sin doble envío.
6. **Deshabilitado:** `--deshab-fondo` / `--deshab-texto`, sin capa, `cursor: not-allowed`.

---

## 8 · Componentes de base

Se usan los que existen en `compartido/` o las clases globales de `styles.css`. Antes de
crear uno nuevo, buscá si ya está.

| Componente | Reglas |
|---|---|
| Campo | Etiqueta arriba (13 px), 8 px de separación, ayuda debajo en `--texto-3`, error debajo como aviso de error. Etiqueta asociada con `for`/`id`. |
| Tarjeta | §4. Cabecera con título y, como mucho, una acción. |
| Tabla | 13.5 px, encabezado fijo dentro de la caja, filas alternas con `--superficie-2`. |
| Aviso | `info` (`--chip`), `alerta` (`--aviso-*`), `error` (`--rojo-tinte` / `--error-texto`), `ok` (`--ok-fondo`). Padding `12px 16px`, radio 3 px, con ícono. |
| Etiqueta de estado | Activo (`--ok-*`) / Inactivo (`--deshab-*`). Texto, no solo color. |
| Chip de código | `--f-mono`, fondo `--chip`. |
| Estado vacío | Ícono, una frase que diga qué pasó y, si aplica, una acción. Nunca una tabla vacía. |
| Modal | Ancho por defecto 560 px, cabecera `22px 26px 20px`, cuerpo `24px 26px`. Escape cierra, el foco queda atrapado adentro y vuelve al botón que lo abrió. |
| Aviso flotante (toast) | Ancho `min(420px, calc(100vw - 40px))`, aparece con `subir` y se puede cerrar. Éxito, información y alerta se van solos a los `--dur-aviso`; **un error no se va solo**, queda hasta que el usuario lo cierra (el operador puede estar atendiendo a un cliente). **Un aviso nuevo reemplaza al anterior, no se suma**: tres intentos fallidos dejan un solo cartel, el último, y el aviso nuevo dura su tiempo completo. **Un aviso que repite el texto se vuelve a anunciar**: la región viva se vacía y se escribe en el ciclo siguiente (no se agrega un contador invisible, que el lector de pantalla leería). |

---

## 9 · Animación

| Qué | Duración | Detalle |
|---|---|---|
| Relleno de botón | 300 ms | `var(--ease)`, §7 |
| Modal | 200–220 ms | opacidad + `translateY(10px) scale(.985) → none` |
| Contenido que aparece | `aparecer` | opacidad + `translateY(8px) → none` |
| Toast | `subir` | opacidad + `translateY(10px) → none` |
| Panel de menú | 220 ms | opacidad + `translateX(-16px) → none` |
| Toast a la vista | `--dur-aviso` (5 s) | Éxito, información y alerta. El error no se va solo (§8). |
| Carga | `girar`, `--dur-giro` (800 ms) | `rotate(360deg)` en bucle |

- **`prefers-reduced-motion: reduce`** elimina transiciones y el giro. Es obligatorio en todo
  componente con movimiento.
- No hay otras animaciones: nada de rebotes, parallax ni transiciones de página.

---

## 10 · Accesibilidad mínima

- Contraste AA en texto. El rojo y el grafito sobre blanco, y el blanco sobre ellos, cumplen.
- Todo lo que se hace con el mouse se hace con el teclado, con foco visible.
- El ítem activo del menú lleva `aria-current="page"`.
- Los errores y avisos se anuncian (`role="alert"` o `aria-live`), no solo se pintan.
- El estado no se comunica solo con color: va con texto o ícono.

---

## 11 · Lo que NO se hace

- Librerías de UI, CSS o íconos: Angular Material, Tailwind, Bootstrap, Font Awesome, etc.
- Colores, tamaños o duraciones fuera de estos tokens.
- Copiar del prototipo su JavaScript, sus datos o sus reglas de negocio.
- Recalcular o redondear precios y stock en el cliente.
- Más de un botón `primario` visible a la vez.

---

## 12 · Cómo se verifica

Al cerrar una pantalla:
- captura al lado de su referencia de `docs/diseno/referencias/`;
- sin desplazamiento horizontal a 1024, 768 y 480 px;
- recorrida con teclado (Tab, Escape en modales);
- con movimiento reducido, sin transiciones;
- `grep` de colores hexadecimales en los componentes nuevos: no debería haber ninguno fuera
  de `styles.css`.
