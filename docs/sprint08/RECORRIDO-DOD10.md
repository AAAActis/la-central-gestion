# Recorrido DoD 10 · Sprint 8 · guion para Javi y Sergio

**Para qué sirve.** El Sprint 8 no se cierra hasta que su entregable se recorre a mano en el navegador contra `lacentral_demo` y queda anotado qué se probó (CLAUDE.md §1, punto 10 de la Definición de Terminado). Este guion es la lista de lo que hay que probar. **No está ejecutado**: lo hacen Javi y Sergio.

**Entregable del sprint (la línea que se prueba).** Una persona puede entrar al sistema, registrar y consultar ventas con descuento de stock, anularlas, transferir stock entre sucursales, cargar artículos con código original y marca, y vincular el catálogo de los proveedores, sobre `lacentral_demo`.

## Antes de empezar
- Base: **`lacentral_demo`** y nunca `lacentral`. Quien prepare el entorno confirma a qué base apunta la API antes de la primera venta (este recorrido **escribe**: ventas, stock, un artículo, vínculos).
- Dos usuarios: uno **ADMINISTRADOR** y uno **OPERADOR**. Anotar cuáles se usaron (sin contraseñas en este archivo).
- Código a probar: las ramas deben estar en `develop` (#256 a #262 y los de la cadena). Anotar el commit de `develop` que se probó: `______________`.
- Los datos de ejemplo de abajo son **ejemplos**: si el código no existe en la demo, usar uno equivalente y anotarlo en la columna «Qué se probó». Con `[A]`, `[B]`… se nombra lo que hay que elegir de la demo.
- Cómo leer la tabla: **Resultado esperado** es lo que tiene que pasar; **Qué se probó / qué dijo Sergio** se completa a mano (OK / falla / duda, y con qué dato).

## Decisiones provisorias que este recorrido está probando
Tomadas el 12/12/2026 (D-S8-03, Santi) para no frenar el sprint; **revisables al final**, y este recorrido es donde Sergio las confirma o las cambia. Si alguna cambia, se ajusta el código después.

| Id | Qué se supuso | Se prueba en |
|---|---|---|
| P8-01 | El precio de la línea sale de la modalidad que corresponde al medio de cobro (EFECTIVO y TRANSFERENCIA → Efectivo/Transferencia; el resto → Lista) y el vendedor lo puede cambiar. Sin descuentos por línea. | 1.3, 1.4 |
| P8-02 | Cambiar la salida de una venta ya registrada **mueve el stock** (vuelve a la vieja y se descuenta de la nueva). | 2.3 |
| P8-03 | El número de factura de venta se **carga a mano** (viene del comprobante fiscal emitido en otro sistema). | 1.2 |
| P8-04 | Anula una venta **solo un ADMINISTRADOR**, con motivo obligatorio; queda quién la anuló. | 2.5, 2.6 |
| P8-05 | La transferencia **no admite negativo** en el origen. | 3.2 |

---

## 1 · Factura de venta (menú «Factura de venta»)

| # | Paso | Datos de ejemplo | Resultado esperado | Qué se probó / qué dijo Sergio |
|---|---|---|---|---|
| 1.1 | Anotar el stock **antes**: abrir el artículo `[A]` en «Artículos» y copiar la existencia de cada sucursal. | `[A]` = un artículo con stock en Fragueiro (≥ 5) | Queda anotado: Fragueiro `__`, San Vicente `__`. | |
| 1.2 | En «Datos del comprobante» cargar el número **a mano** (P8-03), la fecha y el medio de cobro. | Número `TEST-0001` (anotar el que se use) | El sistema no inventa el número; acepta el que se escribe. Un número ya usado por otra factura **activa** se rechaza con un aviso claro (una factura anulada libera su número). | |
| 1.3 | Buscar el cliente escribiendo **`1`** y apretando **Enter**. | `1` | Se elige directo **Consumidor Final** (búsqueda exacta por código, sin lista intermedia). | |
| 1.4 | Elegir medio de cobro **EFECTIVO**, buscar el artículo `[A]` y agregarlo (cantidad 2). Mirar el precio propuesto (P8-01). Después cambiar el medio a **TARJETA DE DEBITO** con una línea nueva. | cantidad 2 | EFECTIVO propone el precio de efectivo/transferencia (Lista − 10 %); TARJETA DE DEBITO propone el de Lista. El precio se puede **cambiar a mano** en la línea. Sin campo de descuento. | |
| 1.5 | Elegir la «Salida» (Fragueiro). Si el artículo tiene stock en la **otra sucursal**, mirar el aviso. | Salida: Fragueiro | Aparece el aviso de disponibilidad de la otra sucursal (San Vicente) sin impedir la venta. | |
| 1.6 | Revisar que **no se pida ubicación** en la factura. | — | La venta no pide ni muestra «ubicación de depósito» (eso se carga desde la ficha del artículo). | |
| 1.7 | «Registrar la venta». | — | «Factura … registrada». El total es el esperado (cantidad × precio). | |
| 1.8 | Volver a «Artículos» y mirar el stock de `[A]`. | — | Fragueiro bajó exactamente la cantidad vendida (2); San Vicente igual. | |
| 1.9 | Vender **más de lo que hay** de un artículo. | cantidad mayor al stock | **Se registra** y el stock de la sucursal de salida **queda negativo** (regla vigente de la 021: la venta no se frena por falta de stock; la transferencia sí, ver 3.2). **Preguntarle a Sergio si es lo que quiere**: si prefiere frenar la venta sin stock, es una decisión nueva. | |
| 1.10 | El mismo artículo dos veces en la misma factura. | `[A]` dos veces | Se rechaza nombrando al artículo (un artículo aparece una sola vez por factura). | |

## 2 · Ventas registradas (menú «Ventas registradas»)

| # | Paso | Datos de ejemplo | Resultado esperado | Qué se probó / qué dijo Sergio |
|---|---|---|---|---|
| 2.1 | Buscar por cliente (código o nombre) y por número. | `1`; `TEST-0001` | Aparece la factura de 1.7. Buscar por rango de fechas también la trae. | |
| 2.2 | «Detalle» de la factura. | — | Líneas, precios, total, medio de cobro, salida y usuario. | |
| 2.3 | «Modificar»: cambiar la **salida** a San Vicente, y cargar **orden de compra** y **móvil** (P8-02). | OC `OC-123`, móvil `M-7` | Guarda. **El stock se mueve**: vuelve a Fragueiro lo vendido y se descuenta de San Vicente. Verificarlo en «Artículos». No deja cambiar cliente, artículos ni precios. | |
| 2.4 | Modificar una factura **anulada** (después de 2.5). | — | No se puede: «La factura … está anulada: no se puede modificar». | |
| 2.5 | Con el usuario **ADMINISTRADOR**: «Anular», con motivo (P8-04). | Motivo `Prueba del recorrido` | Pide el motivo (obligatorio: sin motivo no deja). Se anula; el detalle dice «Anulada el … : motivo»; se muestra **el stock devuelto**. | |
| 2.6 | Verificar el stock tras anular y entrar con el usuario **OPERADOR**. | — | El stock de `[A]` volvió al valor de 1.1. El OPERADOR **no ve el botón «Anular»** (y, si la API se llama igual, la rechaza). | |
| 2.7 | Anular dos veces la misma factura (otra pestaña o refrescando). | — | La segunda vez da «La factura … ya está anulada»; el stock no se devuelve dos veces. | |

## 3 · Transferencia de stock (menú «Transferencia de stock»)

| # | Paso | Datos de ejemplo | Resultado esperado | Qué se probó / qué dijo Sergio |
|---|---|---|---|---|
| 3.1 | Pasar 1 unidad de `[A]` de **Fragueiro a San Vicente**. | cantidad 1 | «Transferencia … registrada». En «Artículos»: Fragueiro −1, San Vicente +1; el total del artículo no cambia. | |
| 3.2 | Intentar pasar **más de lo que hay en el origen** (P8-05). | cantidad mayor a la existencia de Fragueiro | Se rechaza con un aviso claro; **ninguna sucursal queda en negativo**. | |
| 3.3 | Origen y destino iguales. | — | Se rechaza. | |

## 4 · Artículos (menú «Artículos»)

| # | Paso | Datos de ejemplo | Resultado esperado | Qué se probó / qué dijo Sergio |
|---|---|---|---|---|
| 4.1 | **Alta** con nombre, **código original** y **marca**, y un código de proveedor. | Nombre `Filtro de prueba`, original `W 712/75`, marca `Mann` | Se crea con código interno `LC-…`. La ficha muestra original y marca. | |
| 4.2 | Elegir el proveedor **por código o por nombre** (#262), sin conocer su Id. | Escribir un código `PRV-…` y, aparte, parte de una razón social | La lista propone el proveedor en los dos casos; se elige y se guarda con el proveedor correcto. **Verificar en la ficha que el código quedó con el proveedor elegido** (el error que hubo antes asociaba mal). | |
| 4.3 | Buscar por **código original** (con otros separadores: `W71275`) y por **marca**. | `W71275`; `Mann` | Aparece el artículo de 4.1 en ambas búsquedas. | |
| 4.4 | **Editar** original y marca: cambiar el original; después **dejar el campo vacío** y guardar. | — | Cambiar → se actualiza. Vaciar → se **borra** (queda «sin cargar»). No tocar el campo → no cambia nada. | |
| 4.5 | **Último proveedor en la ficha** (#263). Abrir un artículo que se haya comprado, y uno que nunca. | un artículo con compras `[B]`; el de 4.1 | `[B]`: «Último proveedor: PRV-… · Razón social». El de 4.1: «sin compras» (nunca «null»). Si el proveedor está dado de baja, se ve solo la razón social. | |
| 4.6 | Ubicación por sucursal desde la ficha. | `A-12` | Se guarda; la factura de venta no la pide. | |

## 5 · Vincular catálogo (menú «Vincular catálogo»)

> La búsqueda tarda hoy **11 a 17 s** en la demo (230.092 filas), contra el objetivo de 2 s (RNF-002). **Anotar el tiempo de cada búsqueda**: es el dato para decidir los índices (ver `PROPUESTA-INDICES-VINCULAR.md`).

| # | Paso | Datos de ejemplo | Resultado esperado | Tiempo | Qué se probó / qué dijo Sergio |
|---|---|---|---|---|---|
| 5.1 | Campo **«Repuesto»** con un código exacto de un proveedor y «Buscar». | un código `[C]` real | Primero las coincidencias exactas; se ve «Buscando…» mientras tarda. | `__ s` | |
| 5.2 | Búsqueda por **nombre aproximado**. | `filtro aceite` | Exactas arriba y aproximadas debajo, de mayor a menor parecido. | `__ s` | |
| 5.3 | Buscar con el campo **vacío**. | — | Aviso «Escribí un código, número original o nombre para buscar.» | — | |
| 5.4 | Vincular una fila a un artículo propio (buscar el artículo por código interno, de proveedor o nombre). | `[A]` | Queda vinculada; en la ficha del artículo aparece el código del proveedor. | | |
| 5.5 | Desvincular. | la de 5.4 | Se desvincula; la fila vuelve a estar disponible. | | |
| 5.6 | Si una búsqueda pasa el minuto: ver los avisos. | — | Mensaje «La búsqueda tardó demasiado…». **Anotar** si aparece además «No hay conexión con el servidor» con «Reintentar» (conocido: ver el comentario de la revisión en #258). | | |

## 6 · Inicio de sesión y avisos (040 y 051)

| # | Paso | Resultado esperado | Qué se probó / qué dijo Sergio |
|---|---|---|---|
| 6.1 | Ingresar con usuario y clave correctos. | Entra y abre el primer módulo habilitado. | |
| 6.2 | Clave incorrecta. | Mensaje claro, sin detalles técnicos. | |
| 6.3 | Con la **API detenida** (la baja quien prepare el entorno), intentar ingresar. | «No hay conexión con el servidor. Probá de nuevo.» **Sin** puertos, trazas ni «500». | |
| 6.4 | Con la API detenida a mitad de una consulta (por ejemplo «Ventas registradas»): aviso con **«Reintentar»**; levantar la API y apretar. | El aviso aparece; al reintentar, la consulta sale sin perder lo escrito. | |
| 6.5 | Con la API detenida, **registrar** algo (una venta). | No se reintenta solo; el aviso dice que se revise si quedó guardada antes de reintentar. | |
| 6.6 | Confirmaciones: retirar un código de proveedor (ADMINISTRADOR) en la ficha; guardar la alícuota. | Pide confirmación antes de retirar; los guardados muestran un aviso de éxito. | |

## 7 · Clientes y Proveedores por código

| # | Paso | Datos de ejemplo | Resultado esperado | Qué se probó / qué dijo Sergio |
|---|---|---|---|---|
| 7.1 | «Clientes»: buscar por **código**. | el de Consumidor Final (`1`) y otro `[D]` | Lo encuentra por el código; la ayuda del buscador lo dice. | |
| 7.2 | «Proveedores»: buscar por **código**, por razón social aproximada y por CUIT exacto. | `PRV-…`, una parte del nombre, un CUIT | Los tres métodos encuentran al proveedor; la ayuda dice «Código, razón social (aproximada) o CUIT exacto.». | |

---

## Cierre del recorrido
- [ ] Todo lo de arriba tiene su columna completa.
- [ ] Lo que falló o dudó Sergio está en una lista aparte con el paso: `______________`.
- [ ] Las provisorias P8-01 a P8-05: confirmada / cambia (cuál y cómo): `______________`.
- [ ] Tiempos de Vincular (5.1, 5.2): `____ s`, `____ s`.
- [ ] Quién lo hizo y cuándo: `______________`.

**Limpieza de la demo.** Las ventas, transferencia y artículo de prueba quedan en `lacentral_demo`. Lo que se anula se ve anulado; lo demás no se borra desde acá. Qué hacer con esos datos lo decide el equipo.
