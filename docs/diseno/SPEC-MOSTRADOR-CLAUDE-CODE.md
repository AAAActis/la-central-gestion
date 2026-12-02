# Spec para Claude Code: rediseño del frontend «Mostrador»

## Encargo y resultado esperado

Implementá el rediseño visual completo del frontend de La Central Repuestos, sistema interno de gestión de un comercio de repuestos de Córdoba, Argentina. La alternativa elegida por Javi es **01 · Mostrador**: menú lateral oscuro permanente en escritorio, contenido claro, búsqueda prioritaria y navegación desplegable en celular.

El pedido autoriza implementar el frontend. No te limites a proponer un plan. Reutilizá la aplicación existente y completá la implementación, las verificaciones y la documentación. No hagas commit, push, merge ni despliegue sin una instrucción explícita posterior.

Adjunto mockups de búsqueda en escritorio, factura de compra y celular. Son referencias visuales de composición; esta spec define el comportamiento. No reproduzcas posibles errores de texto, omisiones, tamaños o proporciones del generador de imágenes. Los mockups muestran estados iniciales, no todos los campos o acciones del sistema.

## 1. Alcance y límites

- Rediseñar el marco general, acceso, navegación, pantallas existentes, formularios, listados, fichas, modales, avisos y estados.
- Mantener funcionalidades, campos, filtros, validaciones, permisos, rutas, llamadas HTTP, interpretación de respuestas y reglas actuales.
- No reescribir desde cero, actualizar Angular ni sustituir componentes funcionales por maquetas.
- No modificar backend, esquema, contratos de API ni reglas de negocio. Si aparece una necesidad real fuera del frontend, explicarla como bloqueo puntual y continuar con el trabajo independiente.
- No agregar carrito, ventas, pedidos, estadísticas, indicadores, búsqueda por vehículo, notificaciones, favoritos, historial de consultas ni funciones sugeridas por los sitios de inspiración.
- No inventar precios, existencias, marcas, clientes, proveedores o datos de contacto. Los ejemplos de pruebas deben estar identificados como tales; nunca se integran como datos de producción.
- No agregar dependencias de producción para resolver cambios de estilo, iconos, menú o formularios que pueden hacerse con Angular y CSS existentes.
- Autocor y BSB solo aportan contexto del rubro. No copiar su layout, identidad, paleta ni componentes.

## 2. Reconocimiento obligatorio antes de editar

Leé AGENTS.md y las instrucciones aplicables. Leé `docs/sprint03/ESTADO.md`; contrastá fechas y alcance con documentación posterior disponible: no tomes referencias históricas como descripción automática del código actual.

Antes de buscar o leer código archivo por archivo, ejecutá `graphify query` sobre el frontend. Revisá `git status` y preservá cambios previos del usuario. Inventariá rutas, acciones, campos y estados reales por pantalla antes de cambiar plantillas. Usá ese inventario para verificar que no se pierdan funciones.

Base inspeccionada para esta spec (volver a comprobar al implementar):

| Elemento | Ubicación actual |
|---|---|
| Angular 20, scripts y herramientas de pruebas | `frontend/package.json` |
| Marco general y encabezado de pantalla | `frontend/src/app/app.ts` |
| Lista única de módulos y roles | `frontend/src/app/modulos.ts` |
| Rutas derivadas de los módulos | `frontend/src/app/app.routes.ts` |
| Acceso y sesión | `frontend/src/app/nucleo/` |
| Navegación | `frontend/src/app/diseno/menu.ts` |
| Marca provisoria | `frontend/src/app/diseno/marca.ts` |
| Componentes reutilizables y formularios | `frontend/src/app/compartido/` |
| Pantallas | `frontend/src/app/pantallas/` |
| Tokens, estilos y fuentes locales | `frontend/src/styles.css`, `frontend/public/fonts/` |
| Sistema visual existente | `docs/diseno/SISTEMA-VISUAL.md` |

No crees una lista paralela de módulos o permisos. Conservá `MODULOS_DEL_SISTEMA`, su inyección y el filtrado por sesión. Si conviene extraer HTML o CSS a archivos, hacelo sin reestructurar innecesariamente la lógica de negocio.

## 3. Dirección visual

Herramienta profesional de mostrador: clara, compacta, sobria y rápida de leer. Contenido alineado, tarjetas solo donde ayuden a agrupar información, sombras suaves y pocos elementos decorativos. Evitar grandes banners, slogans en pantallas operativas, brillos, degradados y fondos de panal detrás de campos o tablas.

### Tokens de color aprobados para la propuesta

| Uso | Valor |
|---|---|
| Acción primaria y selección | `#C91D18` |
| Acción primaria hover | `#A51713` |
| Menú lateral | `#252529` |
| Fondo general | `#F5F6F8` |
| Paneles | `#FFFFFF` |
| Texto principal | `#202124` |
| Texto secundario | `#5B5C62` |
| Bordes | `#D9DCE2` |
| Selección suave | `#FCECEB` |

Centralizá los valores en los tokens existentes; evitá duplicarlos en cada pantalla. Conservá tokens semánticos de éxito, aviso y error; ajustalos solo si hace falta para legibilidad. El rojo del logo pertenece a la marca y no debe recolorearse automáticamente al tono de los botones.

### Tipografía y medidas

Reutilizá las fuentes locales actuales: **Barlow Semi Condensed** para títulos, **Noto Sans** para contenido y **JetBrains Mono** para códigos cuando aporte legibilidad. Esta es una adaptación deliberada de la propuesta inicial que evita descargas y nuevas dependencias.

- Texto general: 14–16 px; campos en celular: 16 px.
- Título principal: aproximadamente 28–32 px en escritorio y 24–28 px en celular.
- Altura de controles: 40–44 px en escritorio; objetivos táctiles de al menos 44 px en celular.
- Espaciado consistente: múltiplos de 4 px, priorizando 8, 12, 16, 24 y 32 px.
- Radios discretos: 4–8 px; botones sin forma de píldora por defecto.
- No reducir el texto para hacer entrar contenido que necesita reorganizarse.

### Logo

Usá el logo original si hay un recurso adecuado disponible en el repo o adjunto. No lo redibujes con IA, no estires sus proporciones ni cambies la C roja. La imagen con panal es una pieza compuesta, no un logo transparente: no la pegues como un rectángulo enorme en el menú. Si falta un archivo adecuado, mantené encapsulada la marca provisoria existente y declaralo pendiente; no bloquees el resto del rediseño ni presentes esa reproducción como el logo definitivo.

## 4. Marco general y navegación

### Escritorio: ancho desde 1200 px

- Menú lateral de aproximadamente 248–264 px, oscuro, altura completa y desplazamiento propio si resulta necesario.
- Logo compacto arriba. Módulos debajo, con icono discreto y nombre completo. Los iconos acompañan al texto; no lo reemplazan. Usar recursos existentes o SVG locales accesibles.
- Entrada activa en rojo con texto blanco y `aria-current`. Estados hover y foco distinguibles.
- Área principal clara a la derecha, capaz de encogerse sin provocar desbordamiento del documento.
- Encabezado superior compacto de aproximadamente 56–64 px con usuario real, rol y Salir. Evitar repetir el título de la pantalla en varios niveles.
- Contenido con aproximadamente 24–32 px de separación exterior. Formularios con ancho cómodo; tablas pueden aprovechar el espacio disponible.
- Mantener una sola cabecera principal por pantalla. El título ya proviene del módulo actual: no duplicarlo en el primer panel.

### Tablet y celular: ancho inferior a 1200 px

- Sustituir el menú permanente por botón «Abrir menú» y panel lateral superpuesto. No usar una franja horizontal con siete enlaces.
- Encabezado con logo, botón de menú y acceso compacto a sesión/salida. Usuario y rol deben seguir siendo consultables sin inventar una pantalla de perfil.
- Cerrar panel al seleccionar destino, con Escape, con su botón de cierre o al pulsar el fondo exterior.
- En apertura: foco dentro del panel; mantener el foco en él mientras esté abierto, impedir interacción con el fondo y bloquear su scroll. Al cerrar manualmente, devolver foco al botón de apertura. Después de navegar, llevarlo al encabezado principal de la nueva pantalla.
- El panel debe permitir leer todos los nombres, incluso notas de crédito; sin recortes ni opciones inaccesibles.
- Al volver al layout de escritorio, retirar overlay, bloqueo de scroll y estado modal.
- En celular: separación exterior de 16 px y formularios en una columna. En tablet se pueden usar dos columnas cuando las etiquetas y campos entren cómodamente.
- Evitar scroll horizontal de toda la página. Tablas anchas: contenedor local con scroll y encabezados identificables; si se transforman en tarjetas, conservar todos los datos, acciones y relaciones entre etiquetas y valores.

### Destinos que deben conservarse

| Texto | Ruta actual |
|---|---|
| Artículos | `/articulos` |
| Clientes | `/clientes` |
| Proveedores | `/proveedores` |
| Factura de compra | `/factura-compra` |
| Compras registradas | `/compras-registradas` |
| Nota de crédito de proveedor | `/nota-credito-compra` |
| Notas de crédito registradas | `/notas-credito-registradas` |

Mantener la resolución inicial y las restricciones actuales por sesión. Para los roles actuales, Artículos sigue siendo la entrada principal; no fuerces esa ruta para futuros roles que no tengan permiso. Los permisos vienen de la sesión, nunca del cuerpo de una petición.

## 5. Pantallas

### Artículos: prioridad de la propuesta

1. Cabecera «Artículos», explicación breve y acción secundaria «Nuevo artículo» donde el permiso actual lo permita.
2. Panel de búsqueda compacto con etiqueta visible «Buscar artículos», campo ancho, botón principal «Buscar», opción «Incluir inactivos» y ayuda existente para `*`.
3. Conservar búsqueda por código interno, código de proveedor o nombre y el comportamiento real de alternativas. No modificar su semántica ni agregar búsqueda automática si hoy requiere confirmación.
4. Mantener envío con Enter sin duplicar peticiones; evitar envíos simultáneos durante carga.
5. Diferenciar estado inicial, carga, consulta sin coincidencias y error. No mostrar «sin resultados» antes de buscar.
6. Estado inicial sugerido: «Buscá un artículo para consultar su ficha». Mantener el área sobria y evitar una tarjeta gigante vacía.
7. Después de buscar, resultados inmediatamente debajo, con los campos reales existentes. No copiar columnas inventadas de un mockup ni agregar fotografías inexistentes.
8. Conservar alta, ficha, edición, códigos de proveedor, retiro explícito, baja, reactivación, precios y demás comportamientos realmente implementados, con sus permisos y confirmaciones.
9. Acción destructiva separada de las acciones ordinarias; la acción de mayor uso debe reconocerse primero.

### Clientes y Proveedores

Aplicar la misma estructura de búsqueda, listado, ficha y formulario a las vistas reales. Conservar todos los campos, contactos, direcciones, estados, bajas, reactivaciones y validaciones que existan. No eliminar campos por no aparecer en las capturas compartidas.

Reutilizar los componentes de terceros y formularios actuales; evitar divergencias visuales entre pantallas que comparten comportamiento.

### Factura de compra

- Cabecera única con descripción breve del destino por línea.
- Secciones claras: datos del comprobante y PDF; proveedor; artículos comprados; percepciones y resumen/acciones existentes.
- Mantener carga manual y desde PDF, revisión de datos detectados, estados y errores del procesamiento. Seleccionar archivo no equivale a guardar.
- No introducir un asistente por pasos ni ocultar campos obligatorios para imitar el mockup.
- Preservar tipo, número, emisión, vencimiento, imputación y su interpretación actual, incluidos defaults y reglas por proveedor. No recalcular reglas en un componente visual nuevo.
- Preservar cantidades, costos, descuentos, asignación de sucursal por línea, totales y confirmaciones realmente existentes.
- Percepciones: IVA, Ingresos Brutos, Municipal y Ganancias; conservar el nombre y la lógica. No denominarlas retenciones.
- Mantener todos los botones actuales, incluidos cálculo y registro cuando existan. El mockup puede no mostrar el pie de un formulario largo: eso no autoriza a quitarlo.
- No fijar una sucursal para toda la factura si el destino corresponde a cada línea.

### Notas de crédito de proveedor

Preservar el comportamiento real de bonificación/devolución, PDF, proveedor, número, fecha, clase, importes, percepciones, comprobantes vinculados, cálculo, registro y cualquier validación/alerta existente. No reinterpretar las reglas financieras a partir de los textos resumidos de una captura.

### Compras y notas de crédito registradas

Conservar filtros, listados, detalle, paginación y acciones existentes. Destacar los criterios activos sin agregar filtros nuevos. Mantener confirmaciones y permisos de anulación si existen. Aplicar formatos y estados visuales coherentes con Artículos.

### Acceso y sesión

Diseño coherente con Mostrador: formulario claro y marca sobre grafito. En celular, formulario en una columna; reducir presentación decorativa. Mantener login, mensajes de error, carga, manejo de token y vencimiento de sesión. No mostrar menú interno antes de autenticar ni usuarios/credenciales de ejemplo precargados como parte del rediseño.

## 6. Accesibilidad y comportamiento transversal

- Etiquetas persistentes asociadas a cada campo; placeholder solo como ejemplo o ayuda.
- Orden de tabulación lógico, foco visible, enlace para saltar al contenido y navegación por teclado.
- Contraste suficiente para texto, bordes funcionales y controles. No transmitir estado solo con color.
- Mensajes por campo junto al control; resumen general cuando corresponda. Mantener el valor ingresado ante un error recuperable.
- Estados de carga perceptibles y avisos accesibles sin leer repetidamente contenido innecesario.
- Respetar reducción de movimiento. Animaciones cortas y discretas.
- Preservar la infraestructura de modales y avisos existente; no multiplicar implementaciones paralelas.
- No ocultar información importante detrás de un tooltip disponible solo con hover.
- Respetar formato argentino ya implementado para números, pesos y fechas; no introducir moneda o cotización.

## 7. Estrategia de implementación

1. Reconocimiento e inventario funcional, revisión de instrucciones y registro de la línea base de build/pruebas.
2. Actualizar tokens, marco general, navegación responsive y marca; conservar rutas y sesión.
3. Aplicar el patrón a Artículos y todas sus vistas.
4. Extender a terceros, facturas, notas de crédito, listados y acceso.
5. Verificar recorridos, accesibilidad, escritorio/celular y ausencia de regresiones.
6. Actualizar documentación visual y memoria de fase aplicable. Si corresponde actualizar ESTADO.md, hacerlo sin sobrescribir historia, inventar merges o declarar pruebas no ejecutadas; antes de cualquier push autorizado.

No pedir aprobación por cada pantalla o ajuste reversible de CSS. Consultar solo ambigüedades funcionales que no puedan resolverse leyendo el código actual y la documentación vigente. Esta tarea no autoriza resolver deuda de negocio ni modificar la base.

## 8. Validación y criterios de aceptación

Desde `frontend/`, usar scripts y herramientas existentes:

```text
npm run build
npx ng test --watch=false --browsers=ChromeHeadless
```

Ejecutar con dependencias actuales; usar `npm ci` solo si es necesario y existe lockfile. No actualizar paquetes para sortear fallas ajenas al cambio.

- Navegación: los siete módulos siguen accesibles según permisos, tanto desde menú como desde URL directa. Activo correcto y sesión/salida preservadas.
- Menú móvil: abrir/cerrar, Escape, foco, navegación, scroll y cambio de breakpoint funcionan.
- Artículos: búsqueda por nombre/códigos, Enter, inactivos, alternativas con `*`, carga, vacío y error sin regresiones.
- Formularios y listados: todos los campos y acciones del inventario inicial permanecen; errores del servidor se muestran correctamente.
- PDF y comprobantes: conservar previsualización/revisión y confirmación explícita existentes; no escribir datos reales para demostrar el diseño.
- Pruebas nuevas enfocadas en comportamiento cambiado: menú, foco, rutas y formularios afectados. No crear pruebas que solo comparen clases CSS o congelen cada detalle visual.
- Verificar visualmente al menos 1440×900 y 1920×1080; tablet 1024×768 y 768×1024; celular 390×844 y ancho de 360 px. Comprobar zoom al 200 %, etiquetas largas, errores y formularios con contenido realista de prueba.
- No hay scroll horizontal del documento, controles cortados, superposiciones con modales, títulos duplicados o menús que bloqueen acciones.
- Respetar datos reales y barreras de seguridad del proyecto. No ejecutar suites destructivas ni apuntar al esquema principal. Si la verificación necesita escribir, usar únicamente el entorno de pruebas autorizado.
- Después de modificar código, ejecutar `graphify update .` desde la raíz; reportar si no puede completarse.

No hace falta modificar ni ejecutar pruebas de backend por un cambio exclusivamente visual. Si no se puede ejecutar una verificación por limitaciones del entorno, indicarlo explícitamente y no afirmar que pasó.

## 9. Entrega final de Claude Code

Entregar el frontend implementado y un resumen breve con:

- Qué cambió y archivos principales.
- Capturas reales del resultado en escritorio y celular, si las herramientas disponibles permiten obtenerlas.
- Build y pruebas ejecutadas con resultados reales.
- Recorridos verificados y limitaciones pendientes, incluido logo original si falta el recurso.
- Confirmación del alcance conservado, respaldada por el inventario y las verificaciones, no por una afirmación genérica.

No entregar solo una propuesta, una imagen, un frontend estático o una pantalla de Artículos aislada. Completar la aplicación visualmente y conservar su funcionamiento actual.
