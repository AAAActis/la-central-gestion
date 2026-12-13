# BITÁCORA · Sprint 7

Se agrega, nunca se reescribe. Formato y reglas: `CLAUDE.md`, «Bitácora de tarea». Lo del
Sprint 7 anterior al 25/11/2026 (C2, el 12, el 14 y sus re-scaffolds) está en
`docs/sprint06/BITACORA.md`.

## 25/11/2026 · Arranque del Sprint 7: script 13, 053/054, comparador, compras

**Instrucción recibida (verbatim):**
> Arrancamos el Sprint 7. Leé primero docs/sprint07/ESTADO.md y el último bloque «en curso» de la bitácora, y hacé el fetch y la comparación con develop como dice CLAUDE.md. Fijate si el #201 (re-scaffold del 14) ya está mergeado; si no, avisame y no toques Proveedor hasta que entre.
>
> CONTEXTO NUEVO (no está en el repo):
> - Scrape de Expoyer corrido en lacentral_demo con el workflow de n8n que usa las 7 sentencias del CONTRATO-N8N: corrida 2 en SUCCESS, 103.478 filas en proveedor_articulo (proveedor_id 7 en la demo), 46.538 con stock, 0 sin costo, 0 vencidos. Precios validados contra factura: precio_neto = lista × (1−61,08%) × (1−15%). Autocor (proveedor_id 10 en la demo, CUIT 30-70832509-7) lo estoy terminando yo.
> - Los workflows de n8n, el scrape y sus credenciales los manejo yo por fuera: no los toques ni los documentes como hechos en el repo.
> - Javi tiene el Fix E2 (proveedor sin CUIT: exacta primero, posible uso de proveedor.cuit_simulado) y el Fix F F.3 a F.5 (vencimiento por proveedor). No toques esas áreas.
>
> ORDEN DE TRABAJO (un PR por HU, desde develop, como siempre):
> 1. Script 13 (anulación con costo previo y un solo administrador, D-S7-03 y D-S7-04), que está en borrador en feature/s7-script-13 sin ejecutar ni probar. Probalo en un esquema de ensayo de lacentral_test, escribí las pruebas PostgreSQL de sus CHECK, y abrí PR. Pasame el bloque fish para aplicarlo en las tres bases (test, demo, real con backup), y después de que lo aplique hacé el re-scaffold en PR aparte.
> 2. HU 053 (candidatos de vinculación por aproximación, pg_trgm) y HU 054 (vincular un artículo de proveedor al catálogo propio). Primero la vinculación automática por código: si proveedor_articulo.codigo coincide con un articulo_codigo_alternativo del mismo proveedor, se vincula solo. Lo que no coincida pasa a candidatos por parecido de nombre y número original, y lo confirma el operador. Usá los datos reales de Expoyer en la demo para la prueba manual del entregable.
> 3. Comparador: HU 030, 032, 033, 034 y la pantalla HU 050. La HU 031 (consulta a los sitios) queda cubierta por los scrapes de n8n: documentá en su PR qué parte hace n8n y qué parte el sistema, sin inventar lo que no está.
> 4. Compras: HU 026, 027, 028 (la 028 necesita el 13 aplicado) y HU 016.
>
> REGLAS:
> - Antes de cada HU, si un criterio de aceptación no se puede cumplir con lo decidido, o falta una regla de negocio, PARÁ y preguntame con una pregunta corta. No inventes reglas.
> - PRs chicos. Si una HU pasa de unas 300 líneas, partila en dos PR con sentido propio.
> - Verificadores: una vez por PR, al cerrar la HU, con el alcance acotado a sus commits y con el hash, la línea y el conteo de la suite si ya la corriste. auditor-persistencia solo si toca backend o el esquema.
> - No mergees nada vos: cuando un PR esté listo, avisame con su número, el resumen de CA y la suite, y seguí con la siguiente HU desde develop.
> - Bitácora y ESTADO como dice CLAUDE.md, antes de cada push.

**Plan:**
1. Arranque: leer ESTADO y el último bloque «en curso»; fetch y comparación con `develop`; estado del #201.
2. Script 13 en `feature/s7-script-13` (con `develop` mergeado): corregir el borrador, ensayarlo en un esquema descartable de `lacentral_test` (copia de `public` con el método de `backend/db/pruebas/`), pruebas PostgreSQL de sus CHECK contra esa copia, guarda de datos previos (anuladas sin usuario), PR. Bloque fish para Santi (test, demo y real con backup).
3. Al aplicarse el 13: re-scaffold en PR aparte.
4. 053/054, comparador y compras, en ese orden. Antes de cada HU, revisar sus CA contra lo decidido; si falta una regla, parar y preguntar.

**Estado:** en curso
- 1) Arranque. `origin/develop` = `07fd8e7` (#200). **El #201 sigue abierto**: no se toca `Proveedor` hasta que entre. El último bloque «en curso» de `docs/sprint06/BITACORA.md` (23/11, «C2 con los datos reales del primer scrape») ya está cumplido: C2 entró con el #199 (`0633b3b`). No se retoma. Worktrees: solo el principal.
- 2) `feature/s7-script-13` con `origin/develop` mergeado (`0cb0de7`, merge sin conflicto; la rama solo traía el SQL del 13). Error en el borrador: el paso 2 hace `pg_get_constraintdef((SELECT FROM pg_constraint …))`, sin `oid`. No hay `psql` en esta máquina: el ensayo corre los SQL con un programa descartable de .NET (Npgsql) en el scratchpad.
- Corrección: el borrador SÍ tiene `SELECT oid` en el paso 2. Lo de la línea anterior salió de una lectura comprimida del archivo, no del archivo; no hay tal error. Ensayo en `s13_ensayo_246121ce` (`lacentral_test`, `lacentral_santi`; copia con `backend/db/pruebas/nc057_fuente_{copia,entrar}.sql` y el nombre reemplazado): `copia creada (33 tablas)`; el 13: `13: TODO OK.`; el 13 otra vez: solo `13: TODO OK.` (idempotente). Datos (solo lectura): en `lacentral_test`, `public` no tiene facturas de compra; en `lacentral_demo` hay 18, todas ACTIVA. La real no se lee desde acá: se agrega al 13 una guarda que corta si hay facturas ANULADA sin `usuario_anulacion_id` (sin ella, `fc_anulacion_con_usuario` fallaría con un 23514 sin explicación).
- Pruebas: `Script13PostgreSqlTests` (11, `[PostgreSqlFact]`; cada una corre el archivo del 13 tal cual sobre su esquema aislado). Rojo `2b3e9d5`, contra el borrador: `Con error: 1, Superado: 10, Total: 11`; la que falla es `ConFacturaAnuladaSinUsuario_ElScriptCortaSinAplicarNada`, por aserción (`Expected: "P0001"`, `Actual: "23514"`: el ADD CONSTRAINT revienta sin explicar). Las otras 10 pasan contra el borrador porque esos CHECK ya estaban escritos (caracterización). Producción `0d4ec50` (guarda + encabezado): `Correctas! - Con error: 0, Superado: 11, Total: 11`.
- Esquema de ensayo `s13_ensayo_246121ce` borrado (`borrado.sql` con el nombre reemplazado: «drop cascades to 34 other objects», `public: 33 tablas`). No toqué `demo_ensayo_c3` ni los tres `pr110_test_*` que hay en `lacentral_test`, porque no son míos.

### PARA SANTI · 25/11/2026 · script 13 en las tres bases

Desde la raíz del repo, en fish. Cada paso tiene que terminar con `NOTICE:  13: TODO OK.`; si uno falla, no sigas. El 13 es una sola transacción: si corta, no deja nada a medias.

1 · `lacentral_test` (`public`):

```fish
cd ~/dev/TESIS/la-central-gestion
git fetch origin
git show origin/feature/s7-script-13:backend/db/rescaffold/13_Anulacion_Costo_Previo_Un_Administrador.sql | ssh atiz@arch docker exec -i lacentral_db psql -U lacentral -d lacentral_test -v ON_ERROR_STOP=1
```

2 · `lacentral_demo`:

```fish
git show origin/feature/s7-script-13:backend/db/rescaffold/13_Anulacion_Costo_Previo_Un_Administrador.sql | ssh atiz@arch docker exec -i lacentral_db psql -U lacentral -d lacentral_demo -v ON_ERROR_STOP=1
```

3 · `lacentral` (la real), con backup antes. Tiene que decir `backup OK` antes de aplicar:

```fish
mkdir -p ~/dev/TESIS/backups
ssh atiz@arch docker exec lacentral_db pg_dump -U lacentral -Fc lacentral > ~/dev/TESIS/backups/lacentral-antes-13.dump
and test -s ~/dev/TESIS/backups/lacentral-antes-13.dump
and echo "backup OK"
and git show origin/feature/s7-script-13:backend/db/rescaffold/13_Anulacion_Costo_Previo_Un_Administrador.sql | ssh atiz@arch docker exec -i lacentral_db psql -U lacentral -d lacentral -v ON_ERROR_STOP=1
```

Si en alguna base corta con «13: hay N facturas de compra anuladas sin usuario_anulacion_id», no se aplicó nada: hay que decidir quién figura como el que las anuló. Esa decisión es del equipo; no la invento.
- Suite completa sobre `68745d6`, contra `public` de `lacentral_test` (`dotnet build --no-incremental`: 0 errores, 0 advertencias; `dotnet test --no-build`): `Correctas! - Con error:     0, Superado:   869, Omitido:     0, Total:   869, Duración: 7 m 44 s - LaCentral.Tests.dll (net10.0)`. Son 858 + las 11 del 13, con cero `[FAIL]`. Push y PR a continuación; este commit es solo docs y queda fuera de la corrida.
- PR **#202** abierto. `verificador-tdd` en curso, con alcance `f944258`, `2b3e9d5` y `0d4ec50` y la suite de `68745d6` (869). El `auditor-persistencia` va después: no corren dos a la vez.
- Revisión previa de la 053 y la 054:
  - `proveedor_articulo` no tiene `articulo_id`, y `articulo_codigo_alternativo` (`articulo_id`, `proveedor_id`, `codigo`) no guarda usuario ni fecha. El CA1 de la 054 pide asentarlos, así que la vinculación necesita un script nuevo.
  - El CA3 de la 054 (dos códigos del mismo proveedor para el mismo artículo) choca con la D2 (un código vigente por proveedor y artículo). El ESTADO ya lo marcaba como decisión del equipo.
  - La 053 no tiene umbral de parecido: la compuerta C6 (medición sobre 50 artículos) no está hecha.

**BLOQUEADO EN:** la 054 y el umbral de la 053, que dependen de Santi o del equipo: el CA3 contra la D2, dónde se guarda la vinculación y el umbral de pg_trgm. Mientras tanto, los verificadores del #202.
- Respuestas de Santi (25/11/2026), verbatim, a las tres preguntas:
  > (CA3 vs D2) Vale el CA3. Decisión de Santi, 25/11/2026: la D2 se afloja así. Un artículo propio puede tener varios códigos del mismo proveedor (por ejemplo, la misma bomba en dos marcas, cada una con su código). Lo que se mantiene es la unicidad de (proveedor_id, codigo): cada código de un proveedor apunta a un solo artículo, así la factura de compra sigue identificando el artículo sin ambigüedad. En el comparador cada código aparece como su propia fila, con su marca, precio y stock; el CA4 informa el máximo de stock entre ellas. Registralo como decisión con fecha en el ESTADO y actualizá la D2 donde esté escrita.
  >
  > Esquema: para vincular no hace falta articulo_id en proveedor_articulo. El vínculo es articulo_codigo_alternativo (proveedor_id, codigo, articulo_id), y proveedor_articulo se cruza con él por (proveedor_id, codigo). Vincular un producto del scrape es crear ese código alternativo, así la vinculación automática por código sale gratis y no se duplica el dato. Si la D2 hoy está implementada como un índice único por (proveedor_id, articulo_id) vigente, se reemplaza por el de (proveedor_id, codigo). Si los CA de la 054 piden saber quién vinculó y cuándo, agregá usuario_id y fecha a articulo_codigo_alternativo. Todo cambio de esquema va en un script nuevo, el 15, con su PR, y me pasás el bloque fish para aplicarlo en las tres bases.
  >
  > (Vinculación) Código alternativo (Recomendado).
  >
  > (Umbral 053) Mido y propongo.
- Choque de numeración: la D-S7-05 reserva el 15 para las alícuotas (D-S7-02, #194). Se lo señalo a Santi. Hasta que conteste, el script de la vinculación queda sin número.
- La D2 en el esquema: `articulo_codigo_alternativo` tiene `un_codigo_por_proveedor` UNIQUE (`articulo_id`, `proveedor_id`), que es lo que se reemplaza por (`proveedor_id`, `codigo`), y `codigo_unico_global` UNIQUE (`codigo`) solo. Este último impide que dos proveedores compartan un código, y Santi nombró únicamente la unicidad (`proveedor_id`, `codigo`). No está decidido si el global queda.

**BLOQUEADO EN:** dos respuestas de Santi: el número del script de la vinculación (el 15 es de alícuotas según la D-S7-05) y si `codigo_unico_global` queda o se reemplaza por (`proveedor_id`, `codigo`). Mientras tanto, los verificadores del #202 y la medición C6 (solo lectura sobre la demo).
- Respuestas de Santi (25/11/2026): el script de la vinculación es el **16** (el 15 sigue siendo de alícuotas, como dice la D-S7-05), y `codigo_unico_global` se **reemplaza por UNIQUE (`proveedor_id`, `codigo`)**: el mismo texto de código puede estar en dos proveedores.
- C6, datos disponibles (solo lectura, 25/11):
  - `lacentral_demo`: 31 artículos activos y códigos alternativos solo de los proveedores 1 a 5, ninguno de Expoyer (7). `lacentral_santi` no tiene SELECT sobre `proveedor_articulo` (42501).
  - `lacentral_test` (`public`): 2.644 artículos activos, sin códigos alternativos y sin filas en `proveedor_articulo`. pg_trgm 1.6 en `public`.
  - Así no hay 50 artículos propios para cruzar contra el scrape de Expoyer.

**BLOQUEADO EN:** C6, a la espera de que Santi elija cómo se accede a los datos. Sigo con el script 16, que ya está decidido.
- Respuesta de Santi sobre la C6 y reglas del día (25/11/2026), verbatim:
  > Postergá la C6: construí la 053 con el umbral configurable en 0,3 y dejá la medición pendiente en el ESTADO; se mide cuando el scrape corra contra la base real (articulos reales + catálogo juntos). No pidas GRANT ni toques permisos.
  >
  > De acá en adelante, para no frenar: las decisiones TÉCNICAS las tomás vos (esquema, índices, tipos, nombres, qué script, cómo se arma una pantalla, valores por defecto configurables), las registrás con fecha en el ESTADO y seguís. Solo parás por: (a) una regla de NEGOCIO que no esté escrita ni se deduzca de las D vigentes, (b) un cambio que exija tocar datos reales de lacentral, o (c) criterios de aceptación que se contradigan entre sí. Si tenés varias preguntas de negocio, juntalas y me las hacés todas juntas al final de la HU, no de a una.
  >
  > Reglas ya decididas hoy (25/11/2026), registralas:
  > - D2 revisada: un artículo puede tener varios códigos del mismo proveedor; la unicidad es UNIQUE(proveedor_id, codigo), no global.
  > - La vinculación es la fila de articulo_codigo_alternativo, con usuario_id y fecha (script 16). n8n no toca esa tabla.
  > - Vinculación automática: si proveedor_articulo (proveedor_id, codigo) ya existe en articulo_codigo_alternativo, está vinculado.
  > - Comparador: una fila por código vinculado, con marca, precio neto, precio de lista, estado de stock e imagen; ordenado por precio neto. CA4: estado de stock máximo entre las filas del mismo proveedor.
  > - Precio que se compara: precio_neto (costo sin IVA). El precio de lista se muestra pero no se compara.
  > - Productos vencidos (vencido = true) no aparecen en el comparador ni como candidatos.
  > - Para la prueba manual del entregable usá la demo: si necesitás vincular artículos de la demo con códigos de Expoyer o Autocor, cargalos por la pantalla o con un script de siembra de la demo, nunca en lacentral.
- Con eso, la C6 queda postergada: umbral configurable en 0,3. Desde ahora tomo yo las decisiones técnicas y las registro en el ESTADO (memoria `decisiones-tecnicas-sin-preguntar`). Las reglas del día van al ESTADO como D-S7-06 a D-S7-11, en el PR del 16.
- Paso 2a (053/054, esquema): rama `feature/127-vinculacion-esquema` desde `origin/develop` (`07fd8e7`).
  - Script 16 (`16_Vinculacion_Codigo_Proveedor.sql`): crea UNIQUE (`proveedor_id`, `codigo`) `codigo_alt_proveedor_codigo_unico` y borra `codigo_unico_global`, `un_codigo_por_proveedor` y `ix_codigo_alt_proveedor` (los índices son índices, no restricciones). Agrega `usuario_id` y `fecha_vinculacion`, con el CHECK `aca_vinculacion_coherente` (los dos o ninguno). Idempotente; requiere el 12.
  - Decisiones técnicas: la ficha del artículo (alta y modificación) sigue con un código por proveedor, como hoy, y los códigos extra del mismo proveedor entran por la vinculación de la 054. Los mensajes del manejador y `Modificar_ElCodigoChocaEnElMotor…` (que dependen de `codigo_unico_global`) se cambian en el PR del re-scaffold, porque `RestriccionesUnicasPostgreSqlTests` exige que cada nombre del mapa exista en la base. Entre la aplicación del 16 y ese PR, esas dos pruebas quedan en rojo.
  - Pruebas `Script16PostgreSqlTests` (8), con el 16 en esqueleto (BEGIN/COMMIT vacíos) para el rojo.
- Rojo `0e28343` (el 16 en esqueleto): `Con error: 8, Superado: 0, Total: 8`, cada una por su razón (23505 `codigo_unico_global` y `un_codigo_por_proveedor`, 42703 `usuario_id`, nombre del índice, aviso ausente). En `f8aef6d` (el 16 real) las 8 fallaron con 2BP01: `codigo_unico_global` y `un_codigo_por_proveedor` son **restricciones** UNIQUE, no índices sueltos. Lo de «son índices» de más arriba salió de una consulta a `pg_constraint` que había fallado (42725), y yo lo leí como que no había restricciones. Corregido: el 16 borra la restricción (o el índice, si alguna base lo tuviera suelto) y el único nuevo también es una restricción. `Correctas! - Con error: 0, Superado: 8, Total: 8`.
- Decisiones del 25/11 en el ESTADO como D-S7-06 a D-S7-12. Además, la tabla del tablero (#127) y el «Pendiente del equipo» del CA3 quedan cerrados por la D-S7-06. La D2 se actualizó en `CLAUDE.md`, `docs/ONBOARDING-AGENTE.md` y `docs/sprint04/METODO-VINCULACION.md`.

### PARA SANTI · 25/11/2026 · script 16 en las tres bases

Va después del 13, aunque no depende de él (los dos requieren solo el 12). Desde la raíz del repo, en fish. Cada paso tiene que terminar con `NOTICE:  16: TODO OK.`; si uno falla, no sigas. Es una sola transacción.

1 · `lacentral_test` (`public`):

```fish
cd ~/dev/TESIS/la-central-gestion
git fetch origin
git show origin/feature/127-vinculacion-esquema:backend/db/rescaffold/16_Vinculacion_Codigo_Proveedor.sql | ssh atiz@arch docker exec -i lacentral_db psql -U lacentral -d lacentral_test -v ON_ERROR_STOP=1
```

2 · `lacentral_demo`:

```fish
git show origin/feature/127-vinculacion-esquema:backend/db/rescaffold/16_Vinculacion_Codigo_Proveedor.sql | ssh atiz@arch docker exec -i lacentral_db psql -U lacentral -d lacentral_demo -v ON_ERROR_STOP=1
```

3 · `lacentral` (la real), con backup antes. Tiene que decir `backup OK` antes de aplicar:

```fish
mkdir -p ~/dev/TESIS/backups
ssh atiz@arch docker exec lacentral_db pg_dump -U lacentral -Fc lacentral > ~/dev/TESIS/backups/lacentral-antes-16.dump
and test -s ~/dev/TESIS/backups/lacentral-antes-16.dump
and echo "backup OK"
and git show origin/feature/127-vinculacion-esquema:backend/db/rescaffold/16_Vinculacion_Codigo_Proveedor.sql | ssh atiz@arch docker exec -i lacentral_db psql -U lacentral -d lacentral -v ON_ERROR_STOP=1
```

Al aplicarlo en `lacentral_test`, dos pruebas dan rojo hasta el PR del re-scaffold del 16: `RestriccionesUnicasPostgreSqlTests` (el mapa del manejador nombra `codigo_unico_global` y `un_codigo_por_proveedor`) y `Modificar_ElCodigoChocaEnElMotorDespuesDeActualizarLosDatos_NoQuedaNada` (choca por la unicidad global). Conviene aplicarlo cuando yo pueda abrir ese PR enseguida.
- 25/11 · Renumeración: el #203 (reparto, desde `develop`) usa la D-S7-12 para la decisión de Javi (factura sin CUIT). En esta rama, la «decisiones técnicas del asistente», que la línea de arriba contaba como D-S7-12, pasa a **D-S7-13**. Nueva **D-S7-14**: el 16 queda sin `normalizar_busqueda`, porque la vinculación automática es igualdad exacta por `(proveedor_id, codigo)`. La suite sobre `e71b546` no vale: 64 errores de conexión, base saturada, ver el bloque del #202. Esta rama corre la suite cuando termine la ronda 2 del verificador del #202, para no cargar la base dos veces a la vez.
- 25/11 · Suite completa sobre `e71b546` (rama del 16): 64 con error / 802 / 866, 2 h; los 64 son de conexión (43 «Exception while reading from stream», 9 transitorios, 5 timeout, 4 «Failed to connect», 1 transacción desechada), ninguna aserción. La base estaba saturada; la corrida no vale y el 16 todavía cambia (normalizar_busqueda).
- 25/11 · verificador-tdd #202 ronda 1: **NO APTO**. Sobreviven M7/M8 (nota ACTIVA con motivo/fecha/anulador), M14 (ANULADA sin motivo), M11 (guarda que corta por cualquier ANULADA) y M15 (requisito del 12 desactivado). Se arregla con pruebas.
- 25/11 · `a23c8fb` test(db): 4 pruebas nuevas en Script13PostgreSqlTests (NotaActivaConRastroDeAnulacion, NotaAnuladaSinMotivoOSinFecha, ConFacturaAnuladaConUsuario_ElScriptSeAplica, SinScript12_ElScriptCortaSinAplicarNada). Filtrado: 15/15 (7 min). Sigue: suite completa y ronda 2 del verificador solo sobre `a23c8fb`.
- 25/11 · Suite completa sobre `2331ee1`: `Con error! - Con error:     3, Superado:   870, Omitido:     0, Total:   873, Duración: 58 m 16 s`. Los 3 fallos son timeouts de Npgsql («The operation has timed out» y «Exception while reading from stream»), sin ninguna aserción, en clases que no tocan el 13: FacturasCompraApi `Post_SinFechaDeEmision_400YNoEscribe`, ProveedorDetalleApi `Modificar_SinTipoHabitualEnElCuerpo…` y ClienteRepositorio `DosCiclos…`. Corridos filtrados dan `Correctas! - Con error: 0, Superado: 4, Total: 4` (un nombre matchea dos pruebas). 873 = 869 + 4 nuevas.
- PR #202 actualizado (push de `a23c8fb` y de este commit de docs). `verificador-tdd` ronda 2, acotado a `a23c8fb`.
- 25/11 · `verificador-tdd` #202 ronda 2 (solo `a23c8fb`): **APTO**. M7, M8a, M8b, M14, M14b, M11 y M15 quedan muertas, cada una con su prueba en rojo. El verificador no tomó mi corrida (hash `2331ee1` ≠ HEAD, y con 3 timeouts) y corrió la suite una vez sobre `78bb15a`: `Correctas! - Con error:     0, Superado:   873, Omitido:     0, Total:   873, Duración: 55 m 2 s - LaCentral.Tests.dll (net10.0)`. El cambio de rama del árbol principal que notó fue mío (pasé a la del 16). Sigue el `auditor-persistencia`.

## 25/11/2026 · Reparto del Sprint 7 en develop (PR solo de docs)

**Instrucción recibida (verbatim):**
> Necesito el reparto del Sprint 7 en develop YA, para que el Claude de Javi lo lea. Desde develop, rama docs/sprint07-reparto, un PR solo de docs (sin suite ni verificadores, declaralo):
> - En docs/sprint07/ESTADO.md, arriba del tablero, una sección «Reparto · 25/11/2026» con dos listas:
>   · Santi (su Claude): script 13 (#202), script 16 y vinculación (053 #126, 054 #127), comparador (030 #16, 031 #18 en lo que toca al sistema, 032 #19, 033 #20, 034 #35, 050 #52), compras (026, 027 #34, 028 #9, 016 #23, #195). Scrapes y workflows de n8n (fuera del repo).
>   · Javi (su Claude): Fix E2 (proveedor sin CUIT) y Fix F F.3–F.5 (vencimiento por proveedor, usa las columnas del 14 / #201). Y la 058 (#194, alícuotas, script 15) cuando Sergio conteste la P7-02.
>   · Regla: nadie toca lo del otro. ESTADO y bitácora: cada uno agrega sus bloques, nunca reescribe los del otro; conflictos con merge conservando los dos lados. Scripts: 13 y 16 son de Santi, 14 y 15 de Javi; si uno necesita tocar una tabla del script del otro, avisa antes.
> - Decisión de negocio de Javi, 25/11/2026 (registrala con fecha, D-S7-12): «una factura sin CUIT es remito o presupuesto: compra en negro». Para el Fix E2 queda sugerido usar proveedor.cuit_simulado (la única coincidencia por nombre con cuit_simulado = true, con «Revisar»); lo decide e implementa Javi.
> - En docs/sprint07/BITACORA.md, un bloque nuevo con la instrucción verbatim y «Estado: terminada».
> Abrí el PR, pasame el número y seguí con lo tuyo.

**Plan:**
1. Rama `docs/sprint07-reparto` desde `origin/develop` (`07fd8e7`), en un worktree aparte: el árbol principal corre la suite del #202.
2. En el `ESTADO`: la sección «Reparto · 25/11/2026» arriba del tablero y la fila D-S7-12.
3. Abrir este bloque, hacer el push y abrir el PR, sin suite ni verificadores.

- `docs/sprint07/BITACORA.md` no existía en `develop`; se crea con la misma cabecera que en `feature/s7-script-13`. Al mergear esa rama habrá un conflicto add/add, que se resuelve conservando los dos lados.
- En `feature/127-vinculacion-esquema`, la fila D-S7-12 era otra decisión técnica de Santi. Pasa a D-S7-13 en esa rama: el número D-S7-12 queda para la decisión de Javi.

**Estado:** terminada. Queda abierto que Santi mergee el PR.

## 26/11/2026 · base_completa.sql con el CHECK de la D10 (punto 2 del bloque del 26/11 en `feature/s7-script-13`)

La instrucción verbatim y el plan están en el bloque «26/11/2026 · #202 sin conflicto y auditor; base_completa.sql…» de la bitácora de `feature/s7-script-13` (#202). Este bloque es el rastro del punto 2, en `fix/base-completa-check-baja` desde `origin/develop` (`bda2692`).

**Estado:** en curso
- Prueba `BaseCompletaPostgreSqlTests` (sin commit todavía): corre solo la parte de tablas de la PARTE A (entre `CREATE EXTENSION … pg_trgm;` y `CREATE SCHEMA staging;`; corta si ese tramo tiene DROP, TRUNCATE, SCHEMA, `public.` o search_path) en un esquema `bc_prueba_*` dentro de una transacción que se revierte, y compara `pg_constraint` contra `public` de `lacentral_test`. Rojo: `Con error: 1, Superado: 0, Total: 1`, **112 restricciones distintas**. Solo 4 son las del aviso de Javi (`usuario`, `cliente`, `proveedor`, `articulo` `*_baja_coherente`, estrictos en el archivo, D10 en la base). Las otras 108 son todo lo que agregaron los scripts 01 a 14 y el archivo (v3.0, 26/08/2026) no tiene: tablas `nota_credito_compra*`, `articulo_precio_modalidad`, `proveedor_articulo*`, `scrape_corrida`, los cuatro `*_historial_baja`, `provincia` y direcciones, la PK de `factura_compra_detalle` con `sucursal_id`; y sobra `articulo_margen`.

**BLOQUEADO EN:** Santi: «igual a lo que corre en las bases» es reescribir la PARTE A entera (los 12 scripts adentro, PR grande) y deja la PARTE B/C de importación apuntando a columnas que ya no existen; o se arreglan los 4 CHECK de baja y la prueba compara solo esos.
- Respuesta de Santi (26/11/2026), verbatim:
  > Solo los 4 CHECK de baja, en un PR chico, con la prueba acotada a esos 4 y a la PK. Además, en el encabezado de base_completa.sql poné un aviso visible: «Esquema v3.0 del 26/08/2026, histórico. El esquema vigente es este archivo más los scripts 01 a 14 de backend/db/rescaffold/, en orden. No armar una base solo con este archivo.» El desfase completo va como deuda en el ESTADO, con la propuesta de regenerar la PARTE A desde pg_dump --schema-only de public al cerrar el Sprint 7 (no a mano) y marcar la PARTE C como histórica. Esa regeneración no se hace ahora.
- Lectura técnica: «la PK» = la PK de cada una de esas cuatro tablas (`usuario_pkey`, `cliente_pkey`, `proveedor_pkey`, `articulo_pkey`). La de `factura_compra_detalle` (que también difiere) queda en la deuda con las otras 107.
- Rojo `0564466` (prueba acotada): `Con error: 1, Superado: 0, Total: 1`, «4 restricciones distintas», las 4 `*_baja_coherente`; las 4 PK coinciden.
- Producción `6f36ac9`: los 4 CHECK a la D10 y el aviso del encabezado. Filtrado: `Correctas! - Con error: 0, Superado: 1, Total: 1`. Deuda del desfase completo en el ESTADO (C7-06) y PRÓXIMA SESIÓN. Sigue: suite completa cuando termine la del auditor del #202 (no se carga la base dos veces a la vez), PR y verificadores.
- 3) Consulta de esquemas de `lacentral_test` (dueño, tablas, tamaño; `BEGIN READ ONLY … ROLLBACK`) entregada a Santi en la respuesta. No la corrí ni borré nada.

## 26/11/2026 · Cola autónoma: #202, base_completa, script 16, 053/054, comparador, compras

**Instrucción recibida (verbatim):**
> Seguí trabajando solo con esta cola, en este orden, sin esperarme entre una tarea y otra:
>
> 1) #202: cuando el auditor-persistencia dé su resultado, si es NO APTO arreglalo (hasta 3 rondas, como dice CLAUDE.md). Con los dos APTO, dejá el PR listo y anotalo en el ESTADO. No lo mergeo yo hasta que vuelva.
> 2) base_completa.sql: suite completa (cuando no haya otra corriendo), push, PR y verificadores con el alcance acotado a sus commits.
> 3) Script 16 (vinculación: UNIQUE(proveedor_id, codigo), usuario_id y fecha_vinculacion en articulo_codigo_alternativo) con sus pruebas PostgreSQL y PR. Dejá el bloque fish para aplicarlo en las tres bases en la bitácora, en una sección «PARA SANTI», y seguí.
> 4) 053 y 054 sobre la rama del 16 (PR apilado, con la base declarada en el cuerpo; cuando el 16 entre a develop, retargeteás). Vinculación automática por código primero, después candidatos con pg_trgm (umbral configurable en 0,3, C6 pendiente), con su pantalla.
> 5) Comparador: 030, 032, 033, 034 y la pantalla 050, con las reglas D-S7-06 a D-S7-11. La 031 solo documentada.
> 6) Compras: 016 y 028 (D-S7-03) y #195 (D-S7-04) recién cuando yo haya aplicado el 13; si todavía no, saltealas y seguí. La 027 sigue bloqueada por la P7-01: no la toques.
>
> Reglas para no frenar:
> - Nunca dos suites completas a la vez ni mientras corra un verificador: mientras una corre, avanzá escribiendo código o pruebas de la tarea siguiente, sin correr nada contra la base.
> - Decisiones técnicas: las tomás vos y las registrás con fecha en el ESTADO.
> - Solo parás por (a) una regla de negocio que no esté escrita, (b) algo que toque datos reales de lacentral, o (c) CA contradictorios. Si te pasa, NO te quedes esperando: anotá la pregunta en una sección «PREGUNTAS PARA SANTI» del ESTADO y seguí con la tarea siguiente de la cola.
> - Todo lo que necesite mis manos (aplicar scripts, merges) va a «PARA SANTI» en la bitácora, con el bloque fish listo, y seguís.
> - Si un verificador da NO APTO, lo arreglás vos (hasta 3 rondas), como dice CLAUDE.md.
> - Al final de cada tarea: bitácora y ESTADO actualizados, y una línea con el número de PR.
>
> Cuando vuelva, quiero un resumen de: PRs abiertos con su estado de verificadores, bloques PARA SANTI pendientes y PREGUNTAS PARA SANTI.

**Plan:**
1. #202: esperar el resultado del auditor (en curso sobre `fe5ed3e`); NO APTO → arreglo, hasta 3 rondas. APTO → ESTADO.
2. `fix/base-completa-check-baja`: suite completa cuando termine la del auditor; push, PR, `verificador-tdd` y `auditor-persistencia` de a uno, acotados a `0564466..6f36ac9`.
3. Script 16: ya está en `feature/127-vinculacion-esquema` (rojo `0e28343`, verde `f8aef6d`/`bd33193`, 8/8 filtradas, bloque fish en la bitácora de esa rama). Falta: merge de `develop`, suite, PR, verificadores.
4. 053/054 apilados sobre la rama del 16. 5. Comparador. 6. Compras, solo si el 13 está aplicado.
Mientras corre una suite o un verificador: solo escribir código o pruebas, nada contra la base.

**Estado:** en curso
## 26/11/2026 · Script 16 a PR (punto 3 de la cola autónoma del 26/11)

La instrucción verbatim está en el bloque «26/11/2026 · Cola autónoma…» de la bitácora de `fix/base-completa-check-baja`. Este es el rastro del punto 3, en `feature/127-vinculacion-esquema`.

**Estado:** en curso
- Merge de `origin/develop` (`bda2692`): conflictos solo en docs (bitácora add/add, y en ESTADO las decisiones y PRÓXIMA SESIÓN). Se conservan los dos lados; la D-S7-12 de Javi queda entre la D-S7-11 y la D-S7-13. El código que entró (re-scaffold del 14, `Proveedor`) no se solapa con el 16.
- Mientras corre la suite del auditor del #202 (sin nada contra la base), escrito y commiteado, con su rojo en esqueleto:
  - 053 en `feature/126-candidatos-vinculacion` (sobre esta rama): rojo `725aee7` (unitarias 10/10 en rojo), rojo de pantalla `7b3fc58` (4 en rojo; «con texto vacío no consulta» pasa contra el esqueleto), verde de pantalla `0c79ee8` (frontend 387/387), producción `848714a` (unitarias 10/10). **Falta correr** `CandidatosApiPostgreSqlTests` (9), en rojo sobre `725aee7` y en verde.
  - Comparador en `feature/030-comparador` (sobre esta rama): rojo `02b91f3` (unitarias 8/8 en rojo), producción `2613307` (8/8), rojo de pantalla `cc1a4b6` (8 en rojo), verde `430a603` (frontend 390/390), 031 documentada `6b3d522`. **Falta correr** `ComparadorApiPostgreSqlTests` (3).
  - 054: no se escribe todavía. Necesita el 16 aplicado y su re-scaffold (`UsuarioId` y `FechaVinculacion` en el modelo, y `codigo_alt_proveedor_codigo_unico` en el mapa del manejador). D-S7-17: se parte en 054a y 054b.
- ESTADO: D-S7-15 a D-S7-17 y la sección «PREGUNTAS PARA SANTI» (PS-01 a PS-05).

## 26/11/2026 17:25 · Retomar tras el reinicio: auditor del #202 y la cola

**Instrucción recibida (verbatim):**
> Se reinició la máquina en medio del trabajo: el auditor-persistencia del #202 estaba corriendo su suite completa sobre fe5ed3e y se cortó. Retomá según CLAUDE.md:
> 1) Leé el último bloque «en curso» de la bitácora y hacé el fetch y la comparación con develop.
> 2) Revisá los worktrees: git worktree list. Si quedó el del auditor u otro tuyo, sacalo con git worktree remove (sin --force; si dice que está sucio, avisame qué tiene) y después git worktree prune. Fijate también que no hayan quedado esquemas de ensayo a medias en lacentral_test (solo listalos, no borres nada que no sea tuyo).
> 3) Volvé a invocar el auditor-persistencia del #202 con el alcance acotado a sus commits. La suite de la ronda anterior no terminó, así que esta invocación la corre de nuevo (una sola vez).
> 4) Seguí con la cola que te dejé (base_completa, script 16, 053/054, comparador, compras) con las mismas reglas: no parar por lo técnico, PREGUNTAS PARA SANTI y PARA SANTI en el ESTADO y la bitácora, y seguir.

**Plan:**
1. Bitácora leída. Fetch: `origin/develop` no trae commits nuevos (`HEAD..origin/develop` vacío).
2. Worktrees y esquemas sobrantes de `lacentral_test`.
3. `auditor-persistencia` del #202 sobre `fe5ed3e`, acotado a `f944258`, `2b3e9d5`, `0d4ec50` y `a23c8fb`. Corre la suite él.
4. Cola: base_completa → 16 → 053/054 → comparador → compras (si el 13 está aplicado).

**Estado:** en curso
- Worktree del auditor (`…/3472cf08…/scratchpad/auditor-wt-5646dca3`, `fe5ed3e`): figuraba `prunable` porque el reinicio borró el scratchpad. `git worktree remove` y `git worktree prune -v` lo sacaron; queda solo el principal.
- `lacentral_test` a las 17:22 (reinicio de esta máquina 16:57:31). Esquemas fuera de `public`: `demo_ensayo_c3` (26 tablas), `staging` (3) y diez `pr110_test_*` (33 tablas c/u). De esos, `2264c6cc…` y `691bc549…` son de la corrida cortada del auditor: tienen sesión desde 100.88.21.29 (esta máquina), abierta antes del reinicio. Los otros ocho no tienen sesión que los identifique: `046097d2…`, `3856de7c…`, `3e568313…`, `7c31ee4a…`, `959576f5…`, `9f995e95…`, `e6221f80…`, `ef4770ee…`. De esos, `959576f5…`, `9f995e95…` y `ef4770ee…` tienen sesión desde 100.89.21.64 (otro equipo), con 17 sesiones `idle in transaction` desde las 15:08 y un `DROP SCHEMA "pr110_test_959576f5…"` trabado desde las 16:04 por la pid 163340, que es de esa misma máquina. No borré nada: el clasificador de permisos rechazó el `pg_terminate_backend` de mis sesiones fantasma y el `DROP` de mis dos esquemas. Las sesiones fantasma (12) se caen solas cuando venza el keepalive de TCP.
- `auditor-persistencia` del #202 relanzado sobre `fe5ed3e`, acotado a `f944258`, `2b3e9d5`, `0d4ec50` y `a23c8fb`; corre él la suite (una vez). Mientras tanto, solo código sin base.
- 054a (vincular) escrita mientras corre el auditor del #202, en `feature/127-vincular` (sobre `feature/126-candidatos-vinculacion`, con merge de la rama del 16 para los docs). No corre nada contra la base: el 16 no está aplicado en ninguna base (consultado a las 17:30: `codigo_unico_global` sigue y no hay `usuario_id`) y la base está ocupada por el auditor.
  - Caso de uso: rojo `c215055` (9/9 en rojo, `NotImplementedException`), producción `b9255b0` (`VincularFilaCatalogoUseCaseTests` 9/9).
  - HTTP contra PostgreSQL: prueba `7f9fa36` (`VinculacionApiPostgreSqlTests`, 5), producción `ea01c8a` (endpoint, repositorio en SQL, DI). **Falta correrla**: el rojo sobre `7f9fa36` (tiene que dar 404 por la ruta que falta) y el verde, con el 16 aplicado en `public` de `lacentral_test`.
  - Pantalla: rojo `c5dc79f` (3 en rojo, 5 de la 053 en verde), producción `62f21dd` (8/8; frontend completo 390/390).
  - Falta de la 054a: el CA5 (alta y vínculo en una operación). D-S7-18 en el ESTADO.
- Compras (016, 028, #195): se saltean, el 13 no está aplicado en ninguna base (no hay `costo_previo` en `factura_compra_detalle` de `lacentral_test`).
- 054a CA5 (alta y vínculo en una operación): rojo `998dc4b`→ caso de uso rojo en `…` (ver log: `test(catalogo): 054a CA5 · alta y vínculo…`, 3/3 en rojo), producción `def614a` (`LaCentral.Tests.Catalogo` 22/22), prueba HTTP `998dc4b` (2 más en `VinculacionApiPostgreSqlTests`, ahora 7) y endpoint `ad41244`; pantalla rojo y verde en los dos últimos commits de frontend (391/391). La composición reusa `CrearArticuloUseCase` dentro de una unidad de trabajo exterior: si la vinculación falla, el alta se descarta. **Falta correr** `VinculacionApiPostgreSqlTests` (7), en rojo sobre `7f9fa36`/`998dc4b` y en verde, con el 16 aplicado.
- Corrección de la línea anterior: el rojo del caso de uso del CA5 es `e6d4a57` (no `998dc4b`, que es la prueba HTTP); la pantalla del CA5 es rojo `f7e6e35` (1 en rojo) y verde `854314e`.
- D-S7-19 en el ESTADO: deuda para el PR del re-scaffold del 16. El retiro de la ficha borra todos los códigos del proveedor, y la validación de conflictos sigue siendo global. No se puede dar mientras el 16 no esté aplicado.

## 27/11/2026 18:40 · Retomar el Sprint 7: #202, reviews de Javi, base_completa, 16, 053/054a, comparador, compras

**Instrucción recibida (verbatim):**
> Retomamos el Sprint 7. Primero hacé lo que dice CLAUDE.md al arrancar: bitácora (bloque nuevo con esta instrucción verbatim), leé el último bloque «en curso», git fetch y comparación con develop, y git worktree list (sacá los tuyos antes de cualquier verificador).
>
> CONTEXTO NUEVO (no está en el repo):
> - Los 4 scrapes están corridos en lacentral_demo, todos en SUCCESS y con 0 vencidos:
>   · Expoyer: proveedor_id 7, corrida 2, 103.478 productos.
>   · Autocor: proveedor_id 10, corrida 7, 54.657 productos.
>   · Fazio (NESTOR FAZIO S.A.): proveedor_id 11, corrida 12, 38.098 productos.
>   · ETMAN: corrida 13, 32.707 productos. Leé el proveedor_id con un SELECT sobre scrape_corrida (solo lectura). En ETMAN, precio_neto = «Lista Venta 2» (el costo con los descuentos de su factura) y precio_lista = «Precio Etman». Hay códigos de ETMAN que se repiten entre marcas: en esos casos el código lleva la marca agregada, así que no van a coincidir con el código de la factura. Tenelo en cuenta en la 053/054: van por candidatos, no por vinculación automática.
> - Podés anotar en el ESTADO que la demo tiene catálogo de los 4 proveedores, con estos números. Los workflows de n8n y sus credenciales no se documentan ni se tocan: son míos, por fuera.
> - Ya hay datos para la prueba manual del entregable del Sprint 7 sobre la demo (comparador con 4 proveedores).
>
> COORDINACIÓN CON JAVI (importante):
> - HOY de 21:00 a 24:00 lacentral_test es de Javi: nada contra PostgreSQL en esa franja, ni suites ni tests [PostgreSqlFact] ni verificadores que corran la suite. En esas horas programá y corré solo las unitarias.
> - Javi pidió (#190) medir conexiones mientras corre una suite. Cuando corras tu próxima suite completa (antes de las 21 o después de las 24), tomá 3 o 4 muestras de pg_stat_activity (count por datname y state) durante la corrida y dejá el resultado como comentario en el #190.
> - Javi subió PRs. Hacé gh pr list y revisá los suyos (al menos el #204, Fix E2, y el #205, Enter exacto): leé el diff, compilá y corré filtrado lo que tocan. No corras la suite completa por los PRs de él. Dejá la review en GitHub (aprobación u observaciones concretas). Orden de merge sugerido: primero el #204 y después el #205, con merge commit. No mergees vos: avisame.
>
> PR PENDIENTE #202 (script 13, mío): tiene que quedar bien. Mergeá origin/develop (sin rebase; conflictos de docs conservando los dos lados). Terminá el auditor-persistencia, acotado a sus commits, y si da NO APTO arreglalo según CLAUDE.md. Cuando los dos verificadores estén en APTO, pedile review a Javi en el PR y avisame.
>
> RITMO DE PRUEBAS (no quiero que estés 2 horas testeando, quiero que labures):
> - Mientras programás: solo unitarias filtradas (dotnet test --filter "Base!=PostgreSQL" o por clase, con --no-build). Son segundos.
> - Las de PostgreSQL: solo las de la clase que tocaste, filtradas, y nunca en la franja de Javi.
> - La suite completa: una sola vez por PR, justo antes de abrirlo, sobre el último commit. A los verificadores pasales siempre el hash, la línea literal y el conteo, para que no la repitan.
> - Nunca dos suites a la vez (ni tuyas ni con Javi). Si una falla, corré filtrado lo que falló y la completa una sola vez al final.
> - Los recorridos e2e y la prueba manual del entregable van al final del sprint, no por HU.
> - Mientras corre una suite o un verificador, seguí escribiendo código de la siguiente HU sin tocar la base.
>
> COLA DE TRABAJO (un PR por HU, desde develop, como siempre):
> 1. #202 y las reviews de Javi (lo de arriba).
> 2. El PR de base_completa que quedó de la cola anterior: cerralo y abrilo.
> 3. Script 16 (feature/127-vinculacion-esquema): que quede en PR listo. Fijate si el 13 y el 16 ya están aplicados en las bases (consulta de solo lectura). Si no lo están, dejame los bloques fish en «PARA SANTI» (están en la bitácora) y decime en qué orden los aplico.
> 4. 053 y 054a (ramas ya escritas): correr lo que falta contra PostgreSQL cuando el 16 esté aplicado, verificadores y PR. 054b espera PS-01 y PS-02.
> 5. Comparador: 030, 032, 033, 034 y 050 (feature/030-comparador). La 031 como ya quedó documentada.
> 6. Compras: 016, 028 y #195, cuando el 13 esté aplicado. La 027 sigue bloqueada por la P7-01.
>
> REGLAS:
> - Las decisiones técnicas las tomás vos y las registrás con fecha en el ESTADO (D-S7-13). Parás solo por una regla de negocio que falta, por datos reales de lacentral o por CA contradictorios. Las preguntas de negocio las juntás en «PREGUNTAS PARA SANTI», todas juntas al final de la HU, y seguís con lo que no depende de ellas.
> - PRs chicos: si una HU pasa de unas 300 líneas, partila.
> - No mergees nada. Cuando un PR esté listo, avisame con su número, el resumen de CA y la suite, y seguí con la siguiente HU.
> - Nada contra lacentral (la real). Nada de TRUNCATE ni DROP fuera de tus esquemas de prueba.
> - Bitácora mientras pasa y ESTADO como dice CLAUDE.md, antes de cada push.

**Plan:**
1. Arranque: fetch y comparación con `develop`, worktrees.
2. Reviews de Javi (#204, #205).
3. #202: merge de `origin/develop`, suite completa una vez (con muestras de `pg_stat_activity` para el #190), auditor acotado, review a Javi.
4. base_completa → PR. 5. Script 16 → PR y estado de las bases. 6. 053/054a. 7. Comparador. 8. Compras si el 13 está aplicado.
5. Franja 21:00–24:00: nada contra PostgreSQL.

**Estado:** en curso
- 1) 18:40. `origin/develop` = `80ede7a`: entraron el #204 (`1176af0`) y el #205 (`80ede7a`), **ya mergeados en GitHub** (13:56 y 15:40). No hay review que dejar antes del merge. Worktree sobrante `…/b376b47f…/scratchpad/auditor-bcf0975a` (`fe5ed3e`, limpio): es del auditor del #202 de la sesión anterior, que no dejó resultado en la bitácora.
- 2) Reviews de Javi: el #204 y el #205 ya estaban mergeados en `develop` cuando arrancó la sesión. No quedó review previa que dejar. Lo que tocan quedó cubierto por las suites de hoy, que ya los incluyen: 879 en el #202 y 865 en el #206.
- 18:42: ni el 13 ni el 16 están aplicados en `lacentral_test` ni en `lacentral_demo`. Lo consulté en modo solo lectura: no hay `costo_previo` ni `usuario_id`, y sigue `codigo_unico_global`. `lacentral_santi` no puede leer `scrape_corrida` ni `proveedor_articulo` en la demo (42501). El `proveedor_id` de ETMAN sale de `proveedor`: es el 8, «ETMAN Repuestos (demo)», sin confirmar contra la corrida.
- 3) **#202 listo**: `auditor-persistencia` NO APTO en la ronda 1, arreglo `7fd6f8a` y APTO en la ronda 2. Suite 879/879 sobre `7fd6f8a`. Review pedida a Javi (Jotelsooon). Muestras de conexiones en el #190.
- 4) **#206 (base_completa) listo**: suite 865/865 sobre `737e4d4`, `verificador-tdd` APTO y `auditor-persistencia` APTO.
- 5) Script 16: merge de `develop` (`533d3f9`) y el catálogo de los 4 proveedores en el ESTADO. **Falta:** la suite, el PR y los verificadores. El borrador del cuerpo está en el scratchpad.
- 6) Comparador, D-S7-20: sale de la pila del 16 y va en dos ramas desde `develop`. `feature/030-comparador-api` tiene unitarias 8/8 y `ComparadorApiPostgreSqlTests` con rojo y verde 3/3. `feature/050-comparador-pantalla` tiene frontend 427/427. **Falta:** la suite completa, los PR y los verificadores.
- 053 y 054a, y compras: siguen esperando que se apliquen el 16 y el 13.
- 20:35: entra la franja de Javi (21:00–24:00). No corro nada contra PostgreSQL.
**BLOQUEADO EN:** depende de Santi: aplicar el 13 en las tres bases (bloque fish en la bitácora de `feature/s7-script-13`) y después el 16. Lo que sigue en la base son la suite del 16 y la del 030, una por vez, después de las 24:00 o mañana.

## 27/11/2026 20:40 · Franja de Javi: comparador, compras sobre el 13 y preparación del re-scaffold del 16, sin base

**Instrucción recibida (verbatim):**
> Bien lo del #202, el #206 y el #190. No pares por la franja de Javi: de 21:00 a 24:00 seguí programando sin tocar ninguna base (nada de [PostgreSqlFact], suites ni verificadores), solo unitarias filtradas con "Base!=PostgreSQL".
>
> Mientras tanto:
> 1. Comparador (030, 032, 033, 034, 050): dejá terminado todo el código y las unitarias. Las de PostgreSQL quedan escritas para correrlas cuando vuelva la base.
> 2. Compras (016, 028, #195) sobre el 13: escribí casos de uso y unitarias. Lo que necesita el 13 aplicado queda escrito y anotado como «falta correr».
> 3. Preparalo todo para el re-scaffold del 16 (mapa del manejador, el retiro por (proveedor_id, codigo) y los conflictos por proveedor de la D-S7-19). Así, cuando yo aplique el 16, es correr y abrir el PR.
> 4. Decime si el 13 y el 16 ya están aplicados en alguna base. Si no lo están, pasame el orden y los bloques fish. Los aplico mañana temprano en lacentral_test, o esta noche después de las 24, cuando Javi termine.
>
> Antes de parar, dejá la bitácora y el ESTADO al día con qué quedó escrito y qué falta correr contra la base. No mergees nada.

**Plan:**
1. Comparador: contrastar los CA de 030, 032, 033, 034 y 050 contra lo escrito en `feature/030-comparador-api` y `feature/050-comparador-pantalla`, y completar lo que falte, con unitarias.
2. Compras sobre el 13: casos de uso y unitarias de la 016, la 028 y el #195 en una rama desde `feature/s7-script-13`. La persistencia queda escrita y anotada como «falta correr».
3. Re-scaffold del 16, todo menos el scaffold: mapa del manejador, retiro por (`proveedor_id`, `codigo`) y conflictos por proveedor (D-S7-19), en una rama desde `feature/127-vincular`. Pruebas PostgreSQL escritas y sin correr.
4. Estado del 13 y del 16 en las bases (ya consultado a las 18:42; no se vuelve a tocar la base en la franja) y bloques fish.
5. ESTADO y bitácora con lo escrito y lo que falta correr.

**Estado:** terminada
- 1) Comparador. Contra los CA: la 030 y la 050 estaban completas salvo el CA-003 de la 050. Se agregó en `feature/030-comparador-api` (`c7ee297` rojo, `449f3c5` verde, unitarias 9/9; la PG está escrita y falta correrla) y en `feature/050-comparador-pantalla` (`b5fd6d4` rojo, `505c231` verde, frontend 428/428, y `a8142ad` docs en HU-031-COBERTURA). La 034 ya estaba (`comparador.spec.ts` «CA-001/CA-002 (034)»). La 032 y la 033 esperan la compuerta C1 (todavía no hay L2): no se escribieron.
- 2) Compras sobre el 13. `feature/028-costo-previo`: `0c3474f` rojo (6/7), `d4768b7` verde (7/7), `5e33ed3` con 3 PG escritas. **Falta correr:** necesitan el 13 aplicado y el cableado del repositorio después de su re-scaffold (D-S7-21). `feature/195-anulacion-un-admin`: `d25cb96` rojo (4), `88801e2` verde (unitarias 568/568), `df6c8d7` rojo de frontend (8), `bfbaa36` verde (415/415). **Falta correr:** las PG y HTTP de la anulación; la de notas, con el 13 aplicado. La 016 entra por el CA-004 de la misma regla del costo: nada más de la 016 depende del 13.
- 3) Re-scaffold del 16, en `chore/rescaffold-16`. Se sacó de `feature/127-vinculacion-esquema` y no de `feature/127-vincular`, como decía el plan, porque el script 16 está en esa rama. Retiro por (proveedor, código): `33d66c4` rojo (5), `eb3a6ea` verde. Conflictos por proveedor: `95ffc7b` rojo (4), `2f78345` verde; una prueba se ajustó en el verde y se comprobó que da rojo contra el esqueleto. Manejador: `b156079`. Frontend: `eb0ba73` rojo (NG0955 y sin código), `e92d736` verde (420/420). HTTP: `4f4f88a`. Unitarias 582/582. **Falta correr:** aplicar el 16 y hacer el re-scaffold; después las PG de `ModificarArticuloPostgreSqlTests`, `RestriccionesUnicasPostgreSqlTests` y `ModificarArticuloApiPostgreSqlTests`, y por último la suite, los verificadores y el PR.
- 4) El 13 y el 16 no están aplicados en ninguna base (consulta de las 18:42; no se repitió en la franja). El orden y los bloques fish están en las secciones «PARA SANTI · 25/11/2026» del 13 y del 16.
- 5) ESTADO: subsección «27/11/2026 noche», en esta rama y en las cinco de código, con las decisiones D-S7-21 y D-S7-22. Se pushean las seis ramas sin PR y sin merge.
- Abierto: todo lo marcado «falta correr», con las suites de a una (16 y 030 primero); los verificadores y los PR. En la franja de Javi no se tocó ninguna base.
## 26/11/2026 · #202 sin conflicto y auditor; base_completa.sql con el CHECK de la D10; consulta de esquemas

**Instrucción recibida (verbatim):**
> 1) #202: quedó con conflicto tras el merge del #203 (bitácora del Sprint 7, add/add). Mergeá origin/develop en feature/s7-script-13 conservando los dos lados y terminá el auditor-persistencia. Avisame cuando esté sin conflicto y con los dos verificadores en APTO.
> 2) Javi avisó que base_completa.sql tiene el CHECK de baja estricto, y las bases vivas tienen el de la D10 (activo OR (motivo IS NOT NULL AND fecha IS NOT NULL)). Arreglalo en un PR aparte desde develop: que base_completa.sql quede igual a lo que corre en las bases, con una prueba que arme el esquema desde ese archivo y compare las restricciones contra public de lacentral_test.
> 3) Pasame una consulta de solo lectura para listar los esquemas de lacentral_test con su dueño y su tamaño, para decidir cuáles borrar. No borres nada vos.

**Plan:**
1. `feature/s7-script-13`: merge de `origin/develop` (`bda2692`) conservando los dos lados en BITACORA y ESTADO; push; `auditor-persistencia` acotado a los commits del 13, con la suite de `78bb15a` (873) — el merge solo trae docs y el re-scaffold del 14, que ya tiene su suite en el #201.
2. Rama desde `develop` para `base_completa.sql`: prueba PostgreSQL que arma un esquema desde el archivo y compara las restricciones CHECK contra `public` (rojo), corregir el archivo (verde), suite, PR, verificadores.
3. Consulta de solo lectura de esquemas con dueño y tamaño, en la respuesta.

**Estado:** en curso
- 1) Merge de `origin/develop` en `feature/s7-script-13`: conflictos add/add en `docs/sprint07/BITACORA.md` (bloque del 13 + bloque del reparto de Javi) y de contenido en `ESTADO.md` (PRÓXIMA SESIÓN): se conservan los dos lados, sin marcadores. Lo demás que entró (`Proveedor.cs`, `LaCentralDbContext.cs`, bitácora del Sprint 6) no se solapa con el 13.
## 25/11/2026 · Fix E2 · plan con `proveedor.cuit_simulado` (D-S7-12)

**Instrucción recibida (verbatim):**
> Decisión de Javi, 25/11/2026 (D-S7-12): el Fix E2 va por proveedor.cuit_simulado. Regla: si el PDF no trae CUIT, entre los proveedores ACTIVOS que coinciden por razón social, se asigna el único con cuit_simulado = true, siempre con «Revisar». Con 0 o con 2 o más, no se asigna nada. Con CUIT en el PDF, nada cambia. Esto REEMPLAZA la regla «razón social exacta primero» en el camino sin CUIT. Antes de seguir: git fetch --all --prune y un solo git merge origin/develop (entraron #203 = 0e9a531 y #201 = bda2692; el reparto está en docs/sprint07/ESTADO.md, sección «Reparto · 25/11/2026»). Leela. Lo de Santi (053, 054, comparador, compras, scripts 13 y 16, n8n) NO se toca. AHORA SOLO UN PLAN, SIN TOCAR CÓDIGO: 1. Verificá en lacentral_test (SOLO esa base; nunca lacentral ni lacentral_demo) que cuit_simulado esté bien cargado: cuántos proveedores lo tienen en true, cuáles son los pares blanco/negro, y si hay algún proveedor sin CUIT real en false que pudiera quedar mal clasificado. Solo lecturas. 2. Decime qué commits y tests del E2 actuales se reemplazan o se reusan (BuscarActivosPorRazonSocialExactaAsync, ProveedorRazonSocialExactaTests, ProveedorRazonSocialExactaPostgreSqlTests, el cambio en InterpretarFacturaPdfUseCase) y cómo sería la consulta nueva. 3. Listá los casos de prueba de la regla (0, 1 y 2+ coincidencias con cuit_simulado, activo/inactivo, PDF con CUIT sin cambios) y qué va en Moq y qué en PostgreSQL real. 4. Preguntas que la regla no deje cerradas. Sin código, sin commits de producción, sin push. Registralo en la bitácora.

**Plan:** 1. Merge de `origin/develop` y lectura del reparto. 2. Lecturas en `lacentral_test`. 3. Reuso, consulta y casos. 4. Preguntas. Sin código.

**Estado:** terminada
- Merge de `origin/develop` (`bda2692`) en `ffe1f4e`; conflicto solo en la bitácora del sprint 6, conservados los dos lados (HEAD primero), 52 `**Estado:**` y 52 `##`. El reparto deja a Javi el Fix E2, el F.3 a F.5 y la 058; nada de Santi se toca.
- `lacentral_test.public`, solo lectura (`transaction_read_only = on`, rol `lacentral_javi`): 124 proveedores; `cuit_simulado = true`: 48 (47 activos); `false` activos: 76; ninguno sin CUIT. Pares por nombre contenido (6), cada uno con exactamente uno en `true`: AUTORECAMBI X/AUTORECAMBI, CROMOSOL/CROMOSOL SAICF, EXPOYER/EXPOYER S.A., FAZIO/NESTOR FAZIO S.A., FIATCAR/FIATCAR DE LEONARDO…, FUSION/FUSION SRL. «ETMAN» solo coincide con CACHO ETMAN (22, `true`). Sin sospechosos por las heurísticas usadas (sin CUIT en `false`; «X» suelta en `false`; forma societaria en `true`). No se consultaron `lacentral` ni `lacentral_demo`.
- Hallazgos: la app no escribe `cuit_simulado` (un proveedor dado de alta por el sistema queda en `false`); la siembra de la demo pone `false` a ETMAN y Fazio; el lector junta todos los CUIT del texto, incluido el de la empresa.
- Plan entregado a Javi.
**BLOQUEADO EN:** respuestas de Javi (qué es «PDF sin CUIT», CUIT no registrado, demo, alta de proveedores en negro) y OK del plan.
- Plan aprobado por Javi con ajustes (bloque siguiente).

## 26/11/2026 · Fix E2 · implementación con `proveedor.cuit_simulado`

**Instrucción recibida (verbatim):**
> Plan aprobado, con ajustes. Respuestas: 1. «Sin CUIT» = ningún CUIT del texto pertenece a un proveedor cargado (lo de hoy). 2. La regla se aplica SOLO si el comprobante leído no es A. Verificá antes que el tipo esté disponible en el punto donde se decide; si no lo está, pará y avisame, sin agregar lectura de PDF. 3. Demo: leé lacentral_demo (solo lectura) para ver ETMAN, Fazio y Expoyer. Prepará un script idempotente que pase a true lo que corresponda. NO lo apliques: lo aplica Javi o Santi. 4. Alta de un proveedor en negro desde la app: fuera de este fix. Anotalo como deuda en el ESTADO y en el cuerpo del PR (hoy se corrige por SQL). Cambio al plan: renombrá el método a BuscarActivosEnNegroPorRazonSocialAsync (puerto, repositorio, llamador y mocks), para que el nombre diga el filtro. Autorizado: TDD con el rojo por aserción en un commit propio y la producción en otro, commits nuevos sin rebase, bitácora en docs/sprint07/BITACORA.md (se agrega, no se reescribe). Un bloque nuevo en el ESTADO que diga que la spec del Fix E2 («exacta primero») queda superada por D-S7-12, sin tocar los bloques viejos. Tests filtrados en el bucle. Al cerrar, suite completa UNA vez sobre el último commit, desde backend/, con línea literal, conteo y hash. Sin push, sin PR y sin verificadores todavía (los worktrees extra siguen vivos). Declará que los datos de cuit_simulado valen para lacentral_test y que la real está sin verificar.

**Plan:** 1. Verificar el tipo. 2. Commit de renombre (sin cambio de conducta). 3. Pruebas en rojo. 4. Producción. 5. Demo (solo lectura) y script sin aplicar. 6. ESTADO y bitácora. 7. Suite completa una vez.

**Estado:** terminada
- El tipo está disponible donde se decide: `ComprobanteLeido.TipoComprobante` (`"A"`, `"B"` o `null` si el código de ARCA no se reconoce); no hace falta leer nada nuevo del PDF. `origin/develop` sin commits nuevos.
- Commits: renombre `ea6b734` (sin cambio de conducta, compila); pruebas `8632734`, en rojo sobre ese commit: `Con error: 4, Superado: 52, Total: 56`, las 4 por aserción (2 Moq de factura A, 2 PostgreSQL). Una primera corrida mostró `Total: 54` sin las 2 de PostgreSQL nuevas (causa no determinada; se recompiló y se repitió) y no cuenta. Se borraron las dos clases de «exacta primero» y las pruebas de CUIT y de cada layout pasaron a comprobantes B.
- Producción `00710c0`: filtrado `Correctas! - Con error: 0, Superado: 56, Total: 56`. Graphify actualizado.
- `lacentral_demo`, solo lectura (`ro=on`): 9 proveedores; ETMAN (8), Fazio (9) y Expoyer (7) activos, sin CUIT y en `false`; hay además AUTOCOR SRL (10, con CUIT, `false`). Script `backend/db/demo/marcar_en_negro_demo.sql` escrito y **sin ejecutar** en ninguna base; sin commitear.
- Los datos de `cuit_simulado` valen para `lacentral_test`; `lacentral` está sin verificar.
- ESTADO del sprint 7: bloque nuevo (spec superada por la D-S7-12, regla vigente, deuda del alta en negro).
- Orden de Javi (26/11/2026): no repetir la suite; reintento filtrado (#190); `dotnet build --no-incremental` sin tests; mutaciones del tipo solo en clases Moq y revertir; script aprobado en commit propio sin ejecutarlo; deuda de Expoyer en la demo (decisión de Javi, no refleja la real).
- Suite completa sobre `187ba6a`: `Con error! - Con error:    42, Superado:   821, Omitido:     0, Total:   863, Duración: 1 h 36 m - LaCentral.Tests.dll (net10.0)`. 863 = 871 − 13 de «exacta primero» + 5 nuevos. Los 42: 29 `NpgsqlException` y 13 `InvalidOperationException` por fallo transitorio; ninguno de las clases del fix. Antes de la suite la compilación fue incremental.
- Reintento filtrado por nombre de los 42: `Con error: 8, Superado: 34, Total: 42` (7 de conexión y `NotasCreditoCompraApiPostgreSqlTests.Post_Devolucion_201ConIdYLocation_YQuedaEscritaConElUsuarioDelToken`, que esperaba 201 y recibió 500; la salida no muestra la causa). Segundo reintento de esos 8: `Correctas! - Con error: 0, Superado: 8, Total: 8`.
- `dotnet build --no-incremental` en `bin` falló con 4 errores de copia: un `LaCentral.Api` (PID 51212, ajeno a esta tarea, no se tocó) tiene las DLL bloqueadas. Repetido con `--artifacts-path` en una carpeta nueva: `Compilación correcta. 0 Advertencia(s) 0 Errores`.
- Mutaciones sobre la condición del tipo (52 pruebas Moq; base 52/52): `== "B"` mata 1 (`UnComprobanteDeTipoNoReconocido_…`); `== null` mata 5 (los tres `CadaLayout…`, `RazonSocialUnica_…`, `LaBusquedaPorRazonSocial_PideAlMenosDos…`). Revertidas sin commitear.
- Script y nota del README en `bb87162`; no ejecutado. Sin push, PR ni verificadores.

**Estado de la tarea:** implementación y verificación local hechas; quedan push, PR y verificadores.

## 26/11/2026 · Fix E2 · confirmación del tipo no reconocido

**Instrucción recibida (verbatim):**
> 1. Confirmado: un comprobante de tipo no reconocido (null) se asigna. La regla es «no es A». Declaralo como riesgo en el PR: un código de ARCA que el lector no traduce, en una factura A real de un proveedor cuyo CUIT no está cargado, caería a la cuenta en negro, con «Revisar». 2. Mostrame la lista de códigos de comprobante que el lector traduce a "A" y a "B", para el cuerpo del PR. 3. Sin push, sin PR, sin verificadores todavía.

**Plan:** 1. Leer los códigos en `LayoutsPdf`. 2. Anotar la confirmación y el riesgo en el ESTADO. Sin código.

**Estado:** terminada
- `LayoutsPdf.cs`: ETMAN `Nro.: (\d{2})` con `01` → A y `06` → B; Expoyer «Código N… (\d{1,2})» con `1` → A y `6` → B; Fazio fija `"B"`. Resto o sin coincidencia → `null`.
- ESTADO: confirmación, riesgo para el PR y lista de códigos. Sin commit. Quedan push, PR y verificadores.

## 26/11/2026 · Fix E2 · verificadores

**Instrucción recibida (verbatim):**
> Ya hay un solo worktree. Antes de nada: git fetch --all --prune y git log --oneline HEAD..origin/develop; si develop trajo algo, avisame antes de seguir. 1) verificador-tdd, UNA vez, acotado a los commits ea6b734, 8632734 y 00710c0 (lo que se revisa es el diff neto contra develop). Pasale: Hash 187ba6a. Línea literal: Con error! - Con error: 42, Superado: 821, Omitido: 0, Total: 863, Duración: 1 h 36 m - LaCentral.Tests.dll (net10.0). Los 42 fallos son de infraestructura (#190: 29 Npgsql y 13 de «transient failure»); ninguno de las clases del fix. Reintento filtrado: 42 → 8 con error → 8/8 verdes. build --no-incremental: 0 advertencias, 0 errores (en carpeta aparte). Mutaciones sobre la condición != "A": falla 1 con == "B" y 5 con == null. Si decide correr la suite de nuevo, que la corra. 2) auditor-persistencia, UNA vez, con el mismo alcance MÁS bb87162 (el script de demo: idempotencia, guarda de base, filas que toca). Mismos datos de la suite. Ante un NO APTO: se arregla (solo producción y tests), y se verifica solo lo arreglado, hasta 3 rondas, sin tocar la definición del verificador ni el cuerpo del PR. Sin push ni PR hasta que ambos den APTO y yo lo autorice. Mostrame cada veredicto completo.

**Plan:** 1. Fetch y comparar. 2. `verificador-tdd`. 3. `auditor-persistencia`. 4. Veredictos.

**Estado:** terminada
- `git fetch --all --prune`: `HEAD..origin/develop` vacío (`origin/develop` = `bda2692`). Un solo worktree.
- `verificador-tdd`: **APTO** sobre `ea6b734`, `8632734`, `00710c0` (HEAD `9fb0f70`). Rojo reproducido en `8632734`: 4 con error, 52 superados, 56 en total. Mutaciones: ninguna sobreviviente (U1–U7, R1–R4). Suite completa corrida por él sobre `9fb0f70`: `Con error! - Con error:     2, Superado:   861, Omitido:     0, Total:   863, Duración: 1 h 14 m` (2 de infraestructura, #190); reintento de los 2: 2/2. `build --no-incremental`: 0 advertencias, 0 errores. Worktree borrado; `git worktree list` muestra solo el principal. Hallazgos no bloqueantes: caracterización del tipo no reconocido (declarar en el PR); `proveedorId is null` y `razonSocial` no vacía parecen cláusulas no alcanzables (decide el equipo).
- `git fetch` antes del auditor: `HEAD..origin/develop` vacío.
- `auditor-persistencia`: **APTO** sobre los mismos commits más `bb87162`, sin bloqueantes. No corrió pruebas propias (usó la suite de `9fb0f70`). No bloqueantes, los dos en `marcar_en_negro_demo.sql` y hoy no alcanzables: la verificación final cuenta uno por término y no que sean DEMO-06, DEMO-07 y `00035`; `ILIKE` no normaliza acentos y la app sí. Nota: el README de demo (sección 4) y `sembrar_proveedores_pdf.sql` describen la regla anterior. Ensayó el script en un esquema propio de `lacentral_test` (guarda reescrita solo en su copia), borrado al terminar; `lacentral_demo` solo lectura.
- Encontró 5 esquemas `pr110_test_*` en `lacentral_test` que no son suyos (4 de `lacentral_javi`, 1 de `lacentral_santi`), origen desconocido. No se borraron.
- Limpieza: `git worktree list` muestra solo el principal, HEAD `9fb0f70`, `HEAD..origin/develop` vacío.
- **Abierto:** push y PR; ESTADO y esta bitácora sin commit; decidir los no bloqueantes.
- **BLOQUEADO EN:** autorización de Javi para push y PR.
- Corrección: el ESTADO **no** está sin commit (entró en `9fb0f70`); sin commit está solo esta bitácora. Falta una actualización **nueva** del ESTADO (los dos veredictos, la suite de `9fb0f70` con su reintento, el PR) antes del push y en el mismo push. La instrucción de este bloque (correr los verificadores y mostrar los veredictos) terminó; push y PR van en un bloque nuevo.
- Revisadas las cláusulas del hallazgo 3: sin layout reconocido el caso de uso corta en L33-34, y los tres layouts pasan un literal en `RazonSocial`; `proveedorId is null` está implicado por `!cuitConocido`. Ninguna de las dos es alcanzable en producción. Sin cambios: decide Javi.

## 26/11/2026 14:42 · Fix E2 · ronda posterior al APTO

**Instrucción recibida (verbatim):**
> Antes de decidir, pegame el veredicto COMPLETO de verificador-tdd, no solo las
> dos cláusulas.
> Autorizado, en este orden, commits nuevos, sin rebase, sin push:
> 1. Borrá las dos cláusulas inalcanzables de InterpretarFacturaPdfUseCase.cs:62
>    (reescribiendo el patrón de RazonSocial, que hoy descarta el nulo del
>    tipo). Dejá el test que demuestra que ese caso no puede ocurrir. Un test
>    de PostgreSQL que fije que ActualizarAsync no toca cuit_simulado (primero
>    en rojo si es posible; si ya pasa, caracterización, declaralo).
> 2. Tests filtrados en el bucle; suite completa UNA vez sobre el último commit,
>    con la base libre. Línea literal, conteo, hash. Reintento filtrado solo de
>    lo que falle por #190.
> 3. verificador-tdd acotado SOLO a los commits de esta ronda, con la suite.
> 4. Después: arreglá la verificación del script (los tres pares con activo
>    AND cuit_simulado, y la misma normalización de acentos que producción) y
>    la nota del README. Reproducí los escenarios 4, 5 y 7 del auditor en un
>    esquema temporal propio antes de commitear. auditor-persistencia acotado a
>    ESE commit.
> 5. Esquemas huérfanos: borrá los cuatro pr110_test_* del rol lacentral_javi,
>    por nombre exacto, solo si no hay conexiones activas. NO toques el de
>    lacentral_santi ni demo_ensayo_c3.
> Mostrame cada resultado. Sin push ni PR hasta mi OK.

**Plan:** 1. Veredicto completo en el chat. 2. Cláusulas y pruebas. 3. Filtradas y suite. 4. `verificador-tdd`. 5. Script y README de demo, ensayo y `auditor-persistencia`. 6. Esquemas huérfanos.

**Estado:** terminada
- `git fetch --all --prune`: `HEAD..origin/develop` vacío. HEAD `9fb0f70`, un solo worktree. Veredicto del `verificador-tdd` pegado completo en el chat.
- Paso 2 (pruebas), commit `f71533e`: `Actualizar_NoTocaCuitSimulado_NiEnTrueNiEnFalse` en PostgreSQL, **caracterización** (pasa sobre el código actual, 1/1). Discrimina: `ActualizarAsync` escribiendo `false` → 1/1 con error; escribiendo `true` → 1/1 con error; revertidas.
- Paso 2 (producción), commit `2d008a0`: sin `proveedorId is null`; `ComprobanteLeido.RazonSocial` pasa a `string` sin valor por defecto. `build --no-incremental` 0/0; Moq y PDF 92/92. Mutaciones: sin `!cuitConocido` → 2 en rojo (`ElCuitManda_...`, `UnCuitQueEsDeUnProveedorInactivo_...`); layout con razón social vacía: ETMAN 2, Fazio 3, Expoyer 1 en rojo; revertidas.
- Filtrado PostgreSQL sobre `2d008a0`: 19 pruebas, 10 verdes (las 6 de `ProveedorPostgreSqlTests` y las 4 de `ProveedorSucursalPdfPostgreSqlTests`) y 9 de `CatalogoProveedorPostgreSqlTests` (entraron por el nombre) con `FileNotFoundException` de `docs/sprint07/CONTRATO-N8N.md`: compilé con `--artifacts-path` fuera del repo. En `bin` la prueba sin base de esas 9 pasa 1/1; las 8 restantes las cubre la suite. La API ajena ya no corre.
- Base libre antes de la suite: 0 sesiones ajenas en `lacentral_test`; esquemas `pr110_test_*`: los mismos 5. Suite completa sobre `2d008a0` lanzada.


## 26/11/2026 16:02 · Fix E2 · cierre de la ronda y cuerpo del PR

**Instrucción recibida (verbatim):**
> Cuando termine la suite sobre 2d008a0:
> 1. Mostrame dónde se usa ComprobanteLeido fuera de UseCases (Api, DTOs,
>    frontend). Si RazonSocial llega a un contrato expuesto, pará y avisame.
> 2. verificador-tdd acotado SOLO a f71533e y 2d008a0; pasale la línea de esa
>    suite y aclarale que las 9 de CatalogoProveedor del filtrado fallaron por
>    compilar fuera del repo.
> 3. Después, el arreglo del script y el auditor sobre ese commit, y los 4
>    esquemas pr110_test_* de lacentral_javi.
> 4. Cuerpo del PR: declará (a) el test de caracterización del tipo no
>    reconocido y el de ActualizarAsync, (b) la limpieza de las cláusulas
>    preexistentes como cambio aparte, con su motivo, (c) que 00710c0 toca dos
>    archivos de prueba para compilar, (d) las dos corridas de la suite con sus
>    fallos de #190 y reintentos, (e) la deuda del alta en negro.
> Sin push ni PR hasta mi OK.

**Plan:** 1. Usos de `ComprobanteLeido` (solo lectura, no toca la base ni la suite). 2. Esperar la suite. 3. `verificador-tdd`. 4. Script y README de demo, ensayo, commit y `auditor-persistencia`. 5. Cuatro esquemas. 6. Cuerpo del PR (borrador, sin abrirlo). Continúa el bloque anterior, que se cierra junto con este.

**Estado:** terminada
- Paso 1: `ComprobanteLeido` fuera de `UseCases` solo en `backend/LaCentral.Tests/FacturasCompra/LecturaPdfTests.cs:21`. `Api` y `frontend/src`: sin referencias. `POST /api/facturas-compra/pdf` devuelve `FacturaPdfInterpretada`, sin razón social (igual que la interfaz de `api.ts`). No llega a un contrato expuesto: se sigue. Las dos cláusulas retiradas ya estaban en `origin/develop`.
- **BLOQUEADO EN:** el fin de la suite completa sobre `2d008a0` (en segundo plano).

## 26/11/2026 16:20 · Fix E2 · el script de demo queda solo con Fazio

**Instrucción recibida (verbatim):**
> Cambio de Javi sobre marcar_en_negro_demo.sql: queda SOLO Fazio (DEMO-07).
> Sacá Expoyer (trabaja solo en negro; el blanco se resuelve por CUIT y no se
> marca) y sacá ETMAN (se decide aparte). Actualizá el encabezado, el README, el
> término de la verificación final y la línea del ESTADO que decía «Expoyer se
> marca en negro por decisión de Javi»: bloque NUEVO en la bitácora que lo
> revierta, sin reescribir el viejo. La verificación final con los pares
> (codigo, razon_social) y la normalización de acentos se arregla igual.
> Anotá como deuda, para un script de demo aparte: los gemelos en blanco con CUIT
> real (Fazio, Expoyer) y ETMAN, según los PDFs de Javi. No va en este PR.

**Plan:** Entra en el paso del script, después del `verificador-tdd`: 1. Script, README y ESTADO solo con Fazio. 2. Ensayo en esquema propio (escenarios 4, 5 y 7, este con un nombre acentuado de Fazio). 3. Deuda en el ESTADO y en el cuerpo del PR.

**Estado:** terminada
- **Revierte** la decisión anterior de que Expoyer se marca en negro en `lacentral_demo`: desde hoy el script marca solo a Fazio (`DEMO-07`). Expoyer y ETMAN salen. Los bloques anteriores no se tocan.
- (bloque «cierre de la ronda») Suite completa sobre `2d008a0` (14:56–16:14): `Con error! - Con error:    95, Superado:   769, Omitido:     0, Total:   864, Duración: 1 h 17 m`. Los 95 son de infraestructura (#190): 89 `NpgsqlException`/timeout y 6 «transient failure»; ninguna aserción.
- **Corrección:** el «0 sesiones ajenas» anterior a la suite no vale. La consulta filtraba por `backend_type`, que PostgreSQL oculta para sesiones de otros roles. Sin ese filtro (16:2x) hay 9 sesiones de `lacentral_santi`, 2 con nombre de esquema de prueba y un esquema suyo con 20 candados. No se sabe si estaba corriendo pruebas durante la suite.
- Esquemas nuevos de `lacentral_javi` que no estaban antes de la suite, sin candados: `pr110_test_959576f5a2e94cd8b7672947a4edb9ea`, `pr110_test_9f995e9519264abc8e01c6037ea15eb3`, `pr110_test_ef4770ee9a5b40d8a365e102c526810f`. No están entre los cuatro autorizados: no se borran.
- **BLOQUEADO EN:** una ventana con la base libre (Santi la está usando). El reintento de los 95 métodos fallidos queda en segundo plano y arranca solo tras dos chequeos seguidos sin pruebas ajenas (tope: 60 chequeos).
- Reintento filtrado de los 95 métodos sobre `2d008a0` (19:14–19:38, tras dos chequeos libres a las 19:11 y 19:14): `Correctas! - Con error:     0, Superado:    95, Omitido:     0, Total:    95, Duración: 23 m 54 s`. Al terminar, 0 sesiones y 0 candados ajenos visibles; sin esquemas nuevos.
- **Corrección de horas:** la lectura de los fallos y el chequeo de las sesiones de Santi fueron hacia las 18:41, no «16:2x»; el bloque «el script de demo queda solo con Fazio» tampoco se abrió a las 16:20 sino hacia las 18:40.
- Antes del verificador: `git fetch --all --prune`, `HEAD..origin/develop` vacío; un solo worktree; HEAD `2d008a0`. `verificador-tdd` lanzado sobre `f71533e` y `2d008a0`.
- `verificador-tdd` sobre `f71533e` y `2d008a0`: **APTO**. Caracterización 1/1 sobre `f71533e`; 8 mutaciones del diff, ninguna sobrevive; reprodujo las declaradas; `build --no-incremental` 0/0; no repitió la suite (usó la de `2d008a0` y su reintento). No bloqueante: `string` no impide una razón social vacía; hoy no es alcanzable, y un cuarto layout sin su caso de prueba no tendría esa protección. Worktree borrado.
- (bloque «solo Fazio») `782a871`: script y README de demo, solo con Fazio. Ensayo en un esquema propio `e2_ensayo_1543243c` de `lacentral_test` (guarda reescrita solo en memoria), releyendo con conexión nueva; borrado al terminar. Script anterior: los escenarios 5 («Nafazio» en negro con el objetivo renombrado) y 7 («Fázio Sur») terminaban en OK; el 4 ya cortaba. Script nuevo: los 10 casos (1 a 9 y 5b) como se esperaba; cambia solo `DEMO-07` en la primera corrida y nada en la segunda. El 7 se adaptó de Expoyer a Fazio. No se aplicó a `lacentral_demo`.
- ESTADO (sin commit): script solo con Fazio y la deuda de los gemelos en blanco y ETMAN, en lugar de la línea de Expoyer.
- `sembrar_proveedores_pdf.sql` (líneas 10-11) todavía describe la regla anterior a la D-S7-12: no se tocó, no estaba en el pedido.
- `auditor-persistencia` lanzado sobre `782a871` (HEAD), con la suite de `2d008a0` y su reintento; declarado que el commit del script queda fuera de esa corrida.
- **BLOQUEADO EN:** el veredicto del `auditor-persistencia` (en segundo plano).
- `auditor-persistencia` sobre `782a871`: **persistencia verificada contra el motor real, sin hallazgos bloqueantes**. Ensayo propio de 16 casos en `aud_e2_cb082bf1` (borrado), `fallos=0`; paridad con `BuscarActivosEnNegroPorRazonSocialAsync` sobre 12 nombres; `lacentral_demo` solo SELECT (10 proveedores, 0 activos en negro: ninguna versión del script está aplicada). No corrió la suite sobre `782a871`. No bloqueantes: (1) en la demo existe `00037 «NESTOR FAZIO S.A.»`, con CUIT y sin marcar; (2) deducido, sin ejecutar: por esa fila, volver a correr `sembrar_proveedores_pdf.sql` cortaría; (3) el README no dice la consecuencia para un PDF de Expoyer. Worktree borrado.
- Paso de esquemas: los cuatro autorizados, por nombre exacto, con chequeo de conexiones.
- Esquemas: borrados los cuatro autorizados por nombre exacto, en una transacción (antes: 4/4 propios, 0 sesiones con esos nombres, 0 candados, 0 otras sesiones de mi rol; 536 relaciones adentro; 8885 objetos de afuera controlados, 0 faltantes). Releído con conexión nueva: quedan `demo_ensayo_c3`, tres `pr110_test_*` de `lacentral_santi`, `staging` y los tres nuevos de `lacentral_javi` (no autorizados).
- `graphify update .`: 4521 nodos, 13663 aristas. ESTADO al día (sin commit). Cuerpo del PR redactado en el scratchpad de la sesión (`pr/cuerpo-pr.md`), sin abrir el PR.
- Cierre de los tres bloques de hoy (14:42, 16:02 y el del script de demo). **Abierto:** commit de ESTADO y bitácora, push y PR (sin merge); la suite completa no corrió sobre `782a871`; tres esquemas huérfanos nuevos de `lacentral_javi`.
- **BLOQUEADO EN:** el OK de Javi para commitear los documentos, pushear y abrir el PR.
- Revisión final: `git diff --stat 2d008a0 HEAD` toca solo `backend/db/demo/` (2 archivos, sin `.cs` ni `.csproj`). `git blame` en `origin/develop`: las líneas de producción que cambian son de los commits del Fix E (`c3e1d93`, `6ce13f3`). ESTADO: PRÓXIMA SESIÓN del 26/11 y `bb87162` marcado como reemplazado.

## 27/11/2026 09:16 · estado del reintento y actividad de la base

**Instrucción recibida (verbatim):**
> Probemos ahora. Antes de lanzar nada, mostrame el estado: qué quedó del
> reintento que esperaba en segundo plano (si corrió, su línea literal), y
> si hay procesos tuyos vivos.
> Después revisá la actividad de otros roles en lacentral_test SIN el filtro que
> ocultaba sesiones ajenas: cuántas conexiones hay y de qué rol. Si hay sesiones
> de lacentral_santi con consultas activas, no lances nada y decímelo; si solo
> hay conexiones inactivas o ninguna, lanzá el reintento filtrado de los 95
> fallos de la suite sobre 2d008a0.
> Pasame la línea literal y, si algo falla, solo los nombres de lo que falló
> (no las trazas).
> Sin push, sin PR, sin verificadores todavía.

**Plan:** 1. Log del reintento anterior y procesos vivos. 2. Actividad sin filtrar. 3. Reintento según corresponda. Solo lecturas hasta decidir.

**Estado:** terminada
- Estado: el reintento anterior corrió el 26/11 (19:14–19:38) sobre `2d008a0`: `Correctas! - Con error:     0, Superado:    95, Omitido:     0, Total:    95, Duración: 23 m 54 s`. Sin procesos `dotnet`, `testhost` ni `bash` vivos. Actividad sin filtrar (09:16:54–09:17:55, cuatro muestras): 0 conexiones de cualquier rol.
- Reintento relanzado por pedido: los mismos 95 métodos, `--no-build` sobre los binarios del build de `2d008a0` (26/11 14:55); `2d008a0..HEAD` solo toca `backend/db/demo/`. Chequeo previo: `lacentral_santi` sin conexiones. Log nuevo `reintento2.log`.
- **BLOQUEADO EN:** el fin del reintento en segundo plano.
- Reintento relanzado (27/11, 09:19–09:27), mismos 95 métodos sobre los binarios de `2d008a0`: `Correctas! - Con error:     0, Superado:    95, Omitido:     0, Total:    95, Duración: 7 m 42 s`. Antes y después: `lacentral_santi` sin conexiones.
- **Abierto:** sin cambios; falta el OK de Javi para commitear los documentos, pushear y abrir el PR, y decidir si la suite se declara o se repite.

## 27/11/2026 09:29 · verificaciones, commit docs y cuerpo del PR

**Instrucción recibida (verbatim):**
> No hay OK de push todavía. Faltan dos verificaciones, en este orden:
> 1. Mostrame git log --oneline -10 y git diff --stat 2d008a0..HEAD, y el
>    contenido final del script de demo, con el resultado del ensayo de los
>    escenarios 4, 5 y 7 en esquema temporal propio.
> 2. Invocá verificador-tdd UNA vez, acotado SOLO a f71533e y 2d008a0. Pasale:
>    - Suite sobre 2d008a0: Con error! - Con error: 95, Superado: 769, Omitido:
>      0, Total: 864, Duración: 1 h 17 m (los 95 de #190, base ocupada).
>    - Reintento de esos 95 sobre los mismos binarios, con la base libre (0
>      conexiones de otros roles antes y después): Correctas! - Con error: 0,
>      Superado: 95, Total: 95, Duración: 7 m 42 s.
>    - 2d008a0..HEAD solo toca backend/db/demo/.
>    - Mutaciones y build limpio de 2d008a0.
> 3. Después, auditor-persistencia acotado SOLO al commit del script (782a871 y
>    los del arreglo).
> 4. Cuando ambos den APTO: ESTADO y bitácora en un commit docs, y redactame el
>    cuerpo del PR para que yo lo lea ANTES de pushear.
> Si alguno da NO APTO: se arregla y se verifica solo lo arreglado, hasta 3 rondas.
> Sin push ni PR.

**Plan:** 1. Fetch y comparar. 2. Commits, diff, script y ensayo. 3. Verificadores: comprobar primero qué ya corrió sobre estos commits. 4. Commit docs. 5. Cuerpo del PR.

**Estado:** terminada
- `git fetch --all --prune`: `HEAD..origin/develop` vacío. HEAD `782a871`, un solo worktree, `backend/` limpio. Mostrados `git log --oneline -10`, `git diff --stat 2d008a0..HEAD` (solo `backend/db/demo/`), el script del commit y el ensayo del 26/11 (blob `a028eb89`, el mismo que se ensayó).
- Verificadores: no se relanzan sin confirmación. Ya corrieron el 26/11 sobre el alcance pedido: `verificador-tdd` APTO sobre `f71533e` y `2d008a0` (HEAD `2d008a0`); `auditor-persistencia` «verificada contra el motor real», sin bloqueantes, sobre `782a871`, que sigue siendo HEAD. No hay commits de arreglo. La regla del repo es no invocarlos dos veces sobre el mismo HEAD.
- **BLOQUEADO EN:** que Javi decida si valen esos veredictos (y sigue el commit de docs y el cuerpo del PR) o se relanzan los dos.

## 27/11/2026 10:13 · tres PDF reales por el lector, antes del cuerpo del PR

**Instrucción recibida (verbatim):**
> Autorizado: dar por válidos los verificadores del 26/11 (tdd sobre f71533e y 2d008a0; auditor sobre 782a871). No se relanzan.
>
> Antes del cuerpo del PR, un paso nuevo, solo lectura y sin base: pasá por el reader (el mismo que usa InterpretarFacturaPdfUseCase) estos tres PDFs reales y pegame, por cada uno, RazonSocial, Cuit y TipoComprobante tal como los extrae:
> 1. Presupuesto_49108.pdf (Fazio, negro). Imprime solo el CUIT del cliente BOSAC S.A.S. ([CUIT del cliente (BOSAC)]) y ningún nombre de proveedor; el encabezado es "***".
> 2. Factura_A000100099753.pdf (Nestor Fazio SA, A). Imprime CUIT [CUIT de la SA] arriba y, al pie, "por cuenta y orden de el titular (CUIT [CUIT del titular])".
> 3. 10713-VT-FA0137-26150.pdf (ETMAN / MULTIORIGINAL PARTS S.A., A). CUIT [CUIT de ETMAN]; el cliente es el mismo BOSAC.
> Los PDFs están en la carpeta de Javi; si no los ves, avisá y los pasa él.
>
> Qué quiero saber:
> a) Si en el presupuesto el reader toma el CUIT de BOSAC como CUIT del proveedor, y qué RazonSocial saca (si saca la del cliente, la regla busca "BOSAC").
> b) Qué CUIT toma en la factura de Fazio (el primero o el de cuenta y orden).
> c) Si los tres dan el TipoComprobante esperado (B, A, A).
> No cambies código por esto. Si el resultado muestra un problema, reportalo y paramos ahí.
>
> Después: commit de docs (ESTADO.md antes del push, bitácora append-only) y el cuerpo del PR para que Javi lo lea ANTES de pushear. En "sin verificar" declará lo que salga de este paso, y que el recorrido con PDFs reales sobre lacentral_demo (DoD 10) está pendiente. Sin push ni PR hasta el OK de Javi.

**Plan:** 1. Fetch y comparar. 2. Lector real sobre los tres PDF, sin base, desde un script en el scratchpad (los PDF no se copian al repo). 3. Reportar; si hay un problema, parar. 4. Si no, commit de docs y cuerpo del PR.

**Estado:** terminada
- Decisión de Javi: valen los verificadores del 26/11; no se relanzan. Se levanta el bloqueo del bloque anterior.
- Lector real (`LectorTextoPdf` + `LayoutsPdf.Leer`, sin base, script en el scratchpad; los PDF no se copiaron): `Presupuesto_49108.pdf` → razón social «Fazio» (fija del layout), un solo CUIT (el del cliente), tipo B, 2 líneas. `Factura_A000100099753.pdf` → **ningún layout lo reconoce** (`null`): sin razón social, CUIT ni tipo. `10713-VT-FA0137-26150.pdf` → «ETMAN», dos CUIT (ETMAN y el cliente, en ese orden), tipo A, 1 línea.
- `LayoutsPdf` y `LectorTextoPdf` no cambian en este PR: la falta del layout de la factura A de Fazio es previa.
- **BLOQUEADO EN:** problema en el punto (c); la instrucción manda parar. Falta que Javi decida si sigue el commit de docs y el cuerpo del PR declarándolo, y qué se hace con los CUIT reales del bloque (el repo es público).

## 27/11/2026 10:22 · enmascarar CUIT, commit docs, cuerpo del PR y consulta en la demo

**Instrucción recibida (verbatim):**
> Respuestas:
> 1. Los CUIT se enmascaran en la bitácora (antes del primer commit) y en el cuerpo del PR: referirse a ellos como "CUIT de la SA", "CUIT del cliente (BOSAC)", "CUIT del titular", con una nota en la bitácora "(CUIT omitidos: repo público)". Ningún CUIT, ni de empresa ni de persona, entra al repo.
> 2. La factura A de Fazio sin layout NO se arregla en este PR. Declaralo en el PR como hallazgo fuera de alcance: no hay layout para la factura A de Fazio (solo el del presupuesto); el texto sí se extrae; al escribirlo, cuidar que el CUIT del proveedor es el primero y el de "cuenta y orden" es el último. Proponé el texto de un issue aparte; no lo abras, lo decide Javi.
> 3. Seguí: commit de docs (ESTADO.md antes del push, bitácora append-only), y el cuerpo del PR para que Javi lo lea antes de pushear. En el cuerpo, declará lo que salió de los PDFs: presupuesto de Fazio OK (razón social fija del layout, tipo B, el CUIT de BOSAC se toma pero no coincide con ningún proveedor); ETMAN OK (tipo A, descuento4 para revisar); Fazio A no reconocida. En "sin verificar": si algún proveedor tiene esos CUIT (condición: BOSAC no cargado como proveedor), importes y percepciones contra los PDF, y el recorrido de DoD 10 sobre lacentral_demo.
> 4. Chequeo de solo lectura en lacentral_demo, SELECT únicamente: ¿existe algún proveedor con el CUIT de BOSAC? Reportá cantidad, sin mostrar el CUIT. En lacentral (real) no consultes nada.
> Sin push ni PR hasta el OK de Javi.

**Plan:** 1. Enmascarar. 2. La consulta del punto 4 primero, porque el cuerpo del PR afirma algo que depende de ella. 3. ESTADO y bitácora. 4. Cuerpo del PR y texto del issue. 5. Commit de docs.

**Estado:** terminada
- (CUIT omitidos: repo público) Por decisión de Javi se reemplazaron los CUIT del bloque «tres PDF reales», antes del primer commit; es el único cambio sobre esas líneas.
- Punto 4: un `SELECT` en `lacentral_demo`, sesión de solo lectura verificada: 10 proveedores, 2 con CUIT, **0 con el CUIT del cliente (BOSAC)**. `lacentral` no se consultó.
- Escaneo de patrones de CUIT (con y sin guiones) en las líneas agregadas por la rama, los mensajes de commit y los cambios sin commitear: ninguno.
- La factura A de Fazio queda como hallazgo fuera de alcance; el issue se propone sin abrirlo. ESTADO actualizado.
- Cuerpo del PR actualizado y texto del issue de la factura A de Fazio, los dos en el scratchpad de la sesión (`pr/cuerpo-pr.md`, `pr/issue-factura-a-fazio.md`); el PR y el issue no se abrieron. Sin patrones de CUIT en ellos, en la bitácora ni en el ESTADO.
- La suite completa no se repitió sobre el HEAD: se declara en el cuerpo del PR la de `2d008a0` con sus reintentos.
- Commit de docs: ESTADO y esta bitácora. Cierra los bloques «verificaciones, commit docs y cuerpo del PR», «tres PDF reales por el lector» y este.
- **Abierto:** push y PR (sin merge); decidir el issue; recorrido de DoD 10 en `lacentral_demo`.
- **BLOQUEADO EN:** el OK de Javi para pushear y abrir el PR, después de leer el cuerpo.

## 27/11/2026 10:30 · ajustes al cuerpo del PR y nombre del titular, antes del push

**Instrucción recibida (verbatim):**
> Javi aprueba el cuerpo del PR con tres ajustes, antes de pushear:
> 1. En "Demo": cambiá "ETMAN y Expoyer se eligen a mano" por "ETMAN y Expoyer se resuelven por CUIT si están cargados, o se eligen a mano".
> 2. Grep en toda la rama (diff y mensajes de commit) y en el cuerpo del PR e issue por el nombre completo de la persona titular del "por cuenta y orden" (el que aparece en el pie de la factura de Fazio). Reportá solo la cantidad de coincidencias, sin pegar el nombre. Si hay alguna, reemplazala por "el titular" y recommiteá solo docs.
> 3. Antes de pushear: git fetch --all --prune y git log --oneline HEAD..origin/develop. Si trae commits, aplicá la regla de la sección 3 del CLAUDE.md.
> Suite: Javi va a intentar una ventana con la base libre. Hasta que él te diga "corré la suite", no la corras. Si te dice que no hay ventana, pusheás con lo declarado.
> Con el OK de Javi: push de la rama y PR con este cuerpo, que cierra con la línea de atribución de siempre. NO abras el issue de la factura A de Fazio; lo decide Javi.

**Plan:** 1. Fetch y comparar. 2. Frase de la demo. 3. Contar el nombre, reemplazar y recommitear docs. 4. Esperar el OK de Javi (suite o push).

**Estado:** terminada
- `git fetch --all --prune`: `HEAD..origin/develop` vacío (`bda2692`); la rama no está en el remoto.
- Cuerpo del PR: ajustada la frase de «Demo».
- (nombre del titular reemplazado por «el titular»: repo público) 1 coincidencia en la rama, en el bloque «tres PDF reales», dentro del commit de docs sin pushear; 0 en mensajes de commit, cuerpo del PR e issue. Se rehizo ese commit (`--amend`) para que no quede en la historia que se publica.
- **Abierto:** la suite (solo si Javi pide correrla), push y PR sin merge; el issue lo decide Javi.
- **BLOQUEADO EN:** Javi: ventana para la suite u OK para pushear con lo declarado.

## 27/11/2026 10:33 · suite completa sobre ec3d0ee en la ventana

**Instrucción recibida (verbatim):**
> Corré la suite

**Plan:** 1. Fetch y comparar. 2. Comprobar que la base esté libre, sin filtrar sesiones ajenas. 3. `build --no-incremental` y suite completa sobre `ec3d0ee`. 4. Reintento filtrado solo de lo que falle por #190. 5. Cuerpo del PR, ESTADO y esta bitácora. El push espera el OK de Javi.

**Estado:** terminada
- `git fetch --all --prune`: `HEAD..origin/develop` vacío; HEAD `ec3d0ee`, un solo worktree, sin procesos `dotnet` vivos.
- Base antes de lanzar (10:33:49–10:34:49, cuatro muestras sin filtrar): 0 conexiones de cualquier rol.
- `build --no-incremental` y suite completa lanzados sobre `ec3d0ee` en segundo plano, con una muestra de actividad de otros roles cada 10 minutos.
- **BLOQUEADO EN:** el fin de la suite.
- Suite completa sobre `ec3d0ee` (27/11, 10:35–10:53): `Correctas! - Con error:     0, Superado:   864, Omitido:     0, Total:   864, Duración: 17 m 38 s`. `build --no-incremental`: 0 advertencias, 0 errores. Sin reintentos.
- Otros roles durante la corrida (10:35, 10:45, 10:53): 0 conexiones, 0 en transacción. Sin esquemas de prueba nuevos al terminar. `HEAD..origin/develop` vacío.
- Cuerpo del PR y ESTADO actualizados; commit de docs aparte, posterior a la corrida.
- **Abierto:** push y PR sin merge; decidir el issue; recorrido de DoD 10.
- **BLOQUEADO EN:** el OK de Javi para pushear y abrir el PR.

## 27/11/2026 10:55 · push y PR del Fix E2

**Instrucción recibida (verbatim):**
> OK de Javi: repetí el fetch (git log --oneline HEAD..origin/develop). Si viene vacío, push de fix/proveedor-razon-social-exacta y abrí el PR contra develop con el cuerpo actual (cita ec3d0ee y 447e17c, cierra con la línea de atribución). Sin merge. NO abras el issue de la factura A de Fazio. Si develop trae commits, aplicá la sección 3 del CLAUDE.md y parás a reportar antes de pushear.
> Cuando esté abierto, pasame el número y el link del PR, y anotá en la bitácora el número de PR (el ESTADO ya está actualizado antes del push; si necesitás cambiarlo por el número, hacelo en un commit docs aparte antes del push o decime y lo dejamos como deuda).

**Plan:** 1. Fetch; si develop trae commits, parar. 2. Revisar lo que se publica y pushear `447e17c`. 3. PR contra `develop`. 4. Número del PR en esta bitácora. Sin merge y sin issue.

**Estado:** terminada
- `git fetch --all --prune` y `git log --oneline HEAD..origin/develop`: vacío (`bda2692`). Escaneo previo de lo publicado: sin CUIT, sin el nombre del titular y sin claves.
- Push de `447e17c` (22 commits sobre `develop`) y **PR #204** contra `develop`: https://github.com/AAAActis/la-central-gestion/pull/204 . Abierto, sin merge ni auto-merge, `MERGEABLE`, revisión requerida, sin checks de CI informados. El cuerpo publicado es el archivo aprobado. El issue de la factura A de Fazio no se abrió.
- Esta anotación queda sin commitear, posterior al push.
- **Deuda:** el ESTADO publicado todavía dice que el push y el PR esperan el OK de Javi y no nombra el #204; se corrige en un commit de docs cuando Javi lo autorice.
- **Abierto:** revisión y merge del #204 (no es de este asistente); commit de docs con el número; decidir el issue; recorrido de DoD 10 en `lacentral_demo`.

## 27/11/2026 10:57 · cierre del Fix E2: docs en el PR #204 y esquemas huérfanos

**Instrucción recibida (verbatim):**
> Autorizado, en este orden:
> 1. Commit de docs (ESTADO.md y BITACORA.md): el ESTADO publicado todavía dice que el push y el PR esperan OK y no nombra el #204; corregilo (PR #204 abierto el 27/11, esperando revisión de Santi; Fix E2 cerrado de nuestro lado; deuda: script de demo sin aplicar, DoD 10 pendiente, issue Fazio A sin abrir, alta en negro). Bitácora: el número del PR y el cierre de la tarea (Estado: terminada, con lo que queda abierto). Sin CUIT ni nombre del titular. Push de ese commit y sumalo al PR: es solo documentación, no relances verificadores ni suite; dejá una línea en el PR (comentario) diciendo qué commit docs se agregó.
> 2. Borrá los tres esquemas pr110_test_* huérfanos de lacentral_javi, SOLO en lacentral_test: primero listalos con su dueño, confirmá que el dueño es lacentral_javi y que no hay conexiones de otros roles, y borralos por nombre exacto (DROP SCHEMA ... CASCADE, uno por uno, sin comodines). Pegame el antes y el después.
> 3. Después parás. La rama de Enter la sigo yo.

**Plan:** 1. Fetch y comparar. 2. ESTADO y bitácora. 3. Commit, push y comentario en el #204. 4. Los tres esquemas. 5. Parar.

**Estado:** terminada
- `git fetch --all --prune`: `HEAD..origin/develop` vacío. #204 abierto en `447e17c`, sin revisiones ni comentarios.
- Fix E2: **PR #204** (https://github.com/AAAActis/la-central-gestion/pull/204), abierto el 27/11, esperando revisión de Santi; cerrado de nuestro lado. ESTADO corregido. Este commit es solo documentación: no se relanzan verificadores ni suite.
- **Abierto:** revisión y merge del #204; `marcar_en_negro_demo.sql` sin aplicar; DoD 10 pendiente; issue de la factura A de Fazio sin abrir; alta en negro; borrado de los tres esquemas huérfanos, autorizado, que se ejecuta después de este commit.
- Commit de docs `3763e15` pusheado al #204 y comentario dejado en el PR (https://github.com/AAAActis/la-central-gestion/pull/204#issuecomment-7220174143). Antes: sin CUIT ni nombre del titular, `HEAD..origin/develop` vacío.
- Esquemas en `lacentral_test`: borrados uno por uno y por nombre exacto `pr110_test_959576f5a2e94cd8b7672947a4edb9ea`, `pr110_test_9f995e9519264abc8e01c6037ea15eb3` y `pr110_test_ef4770ee9a5b40d8a365e102c526810f`. Antes: los tres de `lacentral_javi`, 0 conexiones de otros roles y 0 candados. Después, releído con conexión nueva: quedan `demo_ensayo_c3`, tres `pr110_test_*` de `lacentral_santi` y `staging`. Esta anotación es posterior al commit y queda sin commitear.

## 27/11/2026 11:00 · último commit de docs del Fix E2 y paso a la rama de Enter

**Instrucción recibida (verbatim):**
> Un último commit de docs en fix/proveedor-razon-social-exacta: corregí el ESTADO (los esquemas huérfanos de lacentral_javi YA se borraron, 3 de 3, el 27/11; quedan los de lacentral_santi: demo_ensayo_c3 y tres pr110_test_*, a resolver por Santi) y commiteá las anotaciones pendientes de la bitácora (push, comentario del PR, borrado). Sin CUIT ni nombre del titular. Push al PR (solo documentación, sin verificadores ni suite). Dejá el árbol limpio: git status debe mostrar solo .codex/ y AGENTS.md sin versionar. Pegame ese git status y el hash.
> Después, sin tocar nada más, seguí con la rama de Enter en esta misma carpeta:
> 1. git worktree list (debe haber solo el principal).
> 2. git fetch --all --prune; git log --oneline HEAD..origin/develop. Si develop trae commits, cruzalos con lo que toca la rama de Enter (git diff --name-only) y reportá antes de mergear (sección 3 del CLAUDE.md).
> 3. git checkout fix/enter-codigo-exacto; git branch --unset-upstream. Si el checkout se queja, parás y me pegás el error.
> 4. Leé el último bloque en curso de la bitácora de esa rama, actualizá su ESTADO.md ANTES del push, y pegame git log --oneline origin/develop..HEAD y git diff --stat contra develop.
> Sin push ni verificadores todavía: te digo cuándo.

**Plan:** 1. ESTADO y bitácora, commit y push al #204. 2. Los cuatro pasos de la rama de Enter, que se registran en la bitácora de esa rama.

**Estado:** terminada
- ESTADO corregido: los tres esquemas de `lacentral_javi` figuran como borrados y los de `lacentral_santi` como pendientes de Santi. Va en este commit junto con las anotaciones del push, el comentario y el borrado. Solo documentación: sin verificadores ni suite.
- **Abierto en esta rama:** revisión y merge del #204. La segunda parte de la instrucción sigue en la bitácora de `fix/enter-codigo-exacto`.

## 27/11/2026 · base_completa a PR (punto 2 de la cola del 27/11)

La instrucción verbatim está en el bloque «27/11/2026 18:40 · Retomar el Sprint 7…» de la bitácora de `feature/127-vincular`.

**Estado:** terminada
- Cerrado el 30/11/2026: el #206 se mergeó en `develop` (`7d908f2`).
- Merge de `origin/develop` (`80ede7a`) → `737e4d4`, solo conflictos de docs (se conservan los dos lados).
- Suite completa sobre `737e4d4` (19:59–20:23): `Correctas! - Con error:     0, Superado:   865, Omitido:     0, Total:   865, Duración: 27 m 27 s - LaCentral.Tests.dll (net10.0)`. Son las 864 de `develop` más `BaseCompletaPostgreSqlTests`. Este commit es solo docs y queda fuera de la corrida.
- Push y PR. `verificador-tdd` acotado a `0564466..6f36ac9`, con corte a las 20:55 (la franja de Javi empieza a las 21:00). El `auditor-persistencia` va después de las 24:00 o mañana.
- PR **#206** abierto. `verificador-tdd` (acotado a `0564466..6f36ac9`, con la suite de `737e4d4`): **APTO**. Rojo reproducido por aserción («4 restricciones distintas») y 9 mutaciones del SQL, todas muertas; 11 corridas filtradas, todas antes de las 20:26.
- `auditor-persistencia` (mismo alcance): **APTO**. 1 corrida filtrada a las 20:28; `public` de `lacentral_test` tiene los 4 CHECK de la D10. Sin hallazgos bloqueantes. Vio tres esquemas `pr110_test_*` huérfanos (`7c31ee4a…`, `691bc549…`, `2264c6cc…`) y no los borró.
- 27/11/2026 noche: lo de esta rama está registrado en el bloque «27/11/2026 20:40 · Franja de Javi» de `feature/127-vincular`, y lo que falta correr, en el ESTADO («27/11/2026 noche»).

## 29/11/2026 12:18 · respuestas de Santi (PS-01 a PS-05, C1), 13 y 16 aplicados, PostgreSQL pendientes y PR

**Instrucción recibida (verbatim):**
> Respuestas de Santi (29/11/2026), registralas con fecha en el ESTADO y cerrá las PS que correspondan:
> - PS-01: el OPERADOR puede desvincular desde la pantalla de vinculación (CA10). El retiro desde la ficha del artículo (HU-ART-03) sigue siendo solo del ADMINISTRADOR. Actualizá la regla de permisos de CLAUDE.md para que diga las dos cosas.
> - PS-02: un código retirado no se vuelve a vincular a otro artículo. La unicidad del 16 queda como está, sin índice parcial. Con esto escribí la 054b y el script 17.
> - PS-04: vale el mensaje que pusiste.
> - PS-03 y PS-05: el negocio sí tiene facturas de venta y pedidos de compra; lo que no existe todavía es su HU en el sistema. Buscalas en el backlog y en docs/PLAN-SPRINTS-6-7-8.md. Si están en otro sprint, el CA-002 de la 033 y la mitad del CA4 de la 054 se declaran NO verificados en el PR, con la HU y el sprint donde se cumplen. Si no están en ningún lado, avisame.
> - C1 / L2: es una decisión técnica tuya (D-S7-13). La vista Venta usa la modalidad Lista, que ya existe (D-S7-16), sin script nuevo. Tarjeta3/6 no se tocan: su tasa sigue sin definir (D1). Cerrá la C1 con eso y escribí la 032 y la 033.
>
> Ya pasó la franja de Javi. Ahora aplico el 13 y el 16 en lacentral_test y en lacentral_demo; en la real, cuando estén mergeados el #202 y el PR del 16. Cuando te avise, en este orden:
> 1. Corré las PostgreSQL que quedaron escritas: 053, 054a, comparador, 028 y #195.
> 2. Abrí el PR del re-scaffold del 13 y el de chore/rescaffold-16.
> 3. Abrí los PR de las seis ramas de anoche, cada uno con su suite completa (una por PR) y sus verificadores, con el alcance acotado.
> No mergees nada.

> Ya están aplicados el 13 y el 16 en lacentral_test (public) y en lacentral_demo, los dos con «TODO OK.» (Santi, 29/11/2026). En la real todavía no: se aplican cuando estén mergeados el #202 y el PR del 16. Registralo en el ESTADO y seguí con el plan: corré las PostgreSQL que quedaron escritas, abrí los PR de los re-scaffolds del 13 y del 16, y después los PR de las ramas de anoche. Una suite completa por PR y verificadores con el alcance acotado. No mergees nada.

**Plan:**
1. ESTADO: respuestas del 29/11, PS cerradas, C1 cerrada (D-S7-23), el 13 y el 16 aplicados en test y demo. CLAUDE.md: regla de permisos con las dos cosas.
2. Buscar factura de venta y pedido de compra en el backlog y en el plan.
3. Re-scaffold del 13 (`chore/rescaffold-13`, desde `develop`): scaffold, suite y PR.
4. `chore/rescaffold-16`: merge de `develop`, scaffold, PostgreSQL escritas, suite, verificadores y PR.
5. PostgreSQL escritas de 053, 054a, comparador, 028 y #195; cada rama con su suite, sus verificadores acotados y su PR.
6. 054b con el script 17; 032 y 033.
Sin merge.

**Estado:** en curso
- 2) Factura de venta: HU-FVE-01 (021, #28), en el Sprint 8 según `docs/PLAN-SPRINTS-6-7-8.md` y `docs/historias/INDICE.md`. Pedido de compra: no figura en ninguna proforma, ni en el índice, ni en el plan (grep de «pedido» en `docs/`). Se le avisa a Santi; la mitad del CA4 de la 054 queda NO verificada hasta que exista su HU.

## 27/11/2026 · Comparador desde develop (030 API y 050 pantalla)

La instrucción verbatim está en el bloque «27/11/2026 18:40 · Retomar el Sprint 7…» de la bitácora de `feature/127-vincular`. Este es el rastro del punto 5 de esa cola.

**Estado:** en curso
- D-S7-20: el comparador sale de la pila del 16. `feature/030-comparador-api` desde `origin/develop` (`80ede7a`) con `02b91f3` → `80923b7` (rojo) y `2613307` → `441b4a4` (producción), por cherry-pick sin conflictos. Build 0 errores, 0 advertencias; `Comparador&Base!=PostgreSQL`: `Correctas! - Con error: 0, Superado: 8, Total: 8`.
- `feature/050-comparador-pantalla` sobre la anterior, con `cc1a4b6`, `430a603` y `6b3d522` (`173a979`, `a9f83d6`, `83a1644`). Frontend completo: `TOTAL: 427 SUCCESS` (solo Chromium).
- **Falta:** `ComparadorApiPostgreSqlTests` (3), en rojo sobre el commit de prueba y en verde; suite completa; PR y verificadores. Nada contra la base de 21:00 a 24:00 (franja de Javi).
- `ComparadorApiPostgreSqlTests` (3), rojo sobre `80923b7` (20:29): `Con error! - Con error:     3, Superado:     0, Omitido:     0, Total:     3`, por aserción (`Collections differ`, filas esperadas y `Actual: []`; mensaje esperado y `Actual: null`). Verde sobre `9a39ec9` (20:32): `Correctas! - Con error:     0, Superado:     3, Omitido:     0, Total:     3, Duración: 1 m 13 s`.
- **Falta:** suite completa (unos 28 min; no entra antes de las 21:00, franja de Javi hasta las 24:00), push, PR y verificadores. Borrador del cuerpo del PR en el scratchpad de la sesión del 27/11.
- 27/11/2026 noche: lo de esta rama está registrado en el bloque «27/11/2026 20:40 · Franja de Javi» de `feature/127-vincular`, y lo que falta correr, en el ESTADO («27/11/2026 noche»).
## 27/11/2026 · #202: merge de develop, suite y auditor

La instrucción verbatim está en el bloque «27/11/2026 18:40 · Retomar el Sprint 7…» de la bitácora de `feature/127-vincular`. Este es el rastro del punto 1 de esa cola en `feature/s7-script-13`.

**Estado:** terminada
- Cerrado el 30/11/2026: el #202 se mergeó en `develop` el 28/11 (`dd02015`).
- Merge de `origin/develop` (`80ede7a`: #204 y #205) → `a05158a`. Conflictos solo en `BITACORA.md` y `ESTADO.md` (PRÓXIMA SESIÓN); se conservan los dos lados. Lo que entró (Fix E2, Enter exacto) no toca el 13.
- Suite completa sobre `a05158a` (`dotnet build`: 0 errores; `dotnet test --no-build`, 18:42–19:10): `Correctas! - Con error:     0, Superado:   879, Omitido:     0, Total:   879, Duración: 28 m 14 s - LaCentral.Tests.dll (net10.0)`. 873 + las 6 que trajo `develop`. Muestras de `pg_stat_activity` durante la corrida, en el #190 (comentario 7229100324).
- Este commit es solo bitácora y queda fuera de la corrida.
- `auditor-persistencia` (ronda 1, acotado a `f944258`, `2b3e9d5`, `0d4ec50`, `a23c8fb`, con la suite de `a05158a`; no corrió nada): **NO APTO.** `ConsultarFacturasCompraPostgreSqlTests.cs:31-36` y `RegistrarFacturaCompraPostgreSqlTests.cs:648-654` siembran facturas ANULADA sin `UsuarioAnulacionId`. Pasan hoy porque `public` no tiene el 13; con el 13 aplicado, el fixture clona `fc_anulacion_con_usuario` y dan 23514. La misma forma de fila ya está probada contra el motor en `FacturaAnuladaSinQuienAnulo_LaRechazaLaBase`, que espera ese rechazo. Lo que está bien según el auditor: no hay Ids sembrados, todo se relee con una conexión nueva, los CHECK coinciden con lo que escribe producción, la atomicidad está probada y `PostgreSqlSeguridadTests` sigue intacto.
- Arreglo `7fd6f8a` (solo pruebas): los dos seeds ponen quién anuló (`UsuarioAnulacionId`), que ya hoy es válido. Filtrado `ConsultarFacturasCompraPostgreSqlTests|RegistrarFacturaCompraPostgreSqlTests`: `Correctas! - Con error:     0, Superado:    32, Omitido:     0, Total:    32, Duración: 11 m 37 s`. No hay rojo previo que mostrar en `public`: el rojo depende de que el 13 esté aplicado, y ya lo muestra la prueba citada.
- Suite completa sobre `7fd6f8a` (19:27–19:54): `Correctas! - Con error:     0, Superado:   879, Omitido:     0, Total:   879, Duración: 27 m 27 s - LaCentral.Tests.dll (net10.0)`. Reemplaza a la de `a05158a`. Auditor, ronda 2, acotada a `7fd6f8a`.
- `auditor-persistencia` ronda 2 (solo `7fd6f8a`, sin corridas propias): **APTO**. Sin hallazgos nuevos; ningún otro seed siembra una ANULADA sin quién anuló.
- ESTADO: PRÓXIMA SESIÓN con el #202 listo y el orden de aplicación (13 antes que 16). Review pedida a Javi en el #202.
- 27/11/2026 noche: lo de esta rama está registrado en el bloque «27/11/2026 20:40 · Franja de Javi» de `feature/127-vincular`, y lo que falta correr, en el ESTADO («27/11/2026 noche»).
- 1) ESTADO y `CLAUDE.md` en `b339557` (esta rama): respuestas del 29/11, PS-01/02/04/05 cerradas, PS-03 abierta (pedido de compra sin HU), C1 cerrada por la D-S7-23, el 13 y el 16 aplicados en test y demo.
- Esquema `public` de `lacentral_test` contra `lacentral_demo` (solo lectura): 270 columnas, 357 restricciones y 78 índices, sin diferencias.
- 3) `chore/rescaffold-13` desde `develop` (`dd02015`): scaffold en `61f805f`. Solo lo del 13 (+25 −3 en 4 archivos: `CostoPrevio`, `CostoPrevioGuardado` y comentarios de `usuario_autorizacion_id`); lo del 16 se dejó afuera. Build 0/0. Suite completa en curso.
- 4) `chore/rescaffold-16`: merge de `develop` (`685682b`, conflictos solo en docs; se conservan los dos lados) y de `chore/rescaffold-13` (`6e071ca`). El PR del 16 depende del del 13. Scaffold en `c83032a` (+29 −6 en 3 archivos: unicidad (`proveedor_id`, `codigo`), `UsuarioId` y `FechaVinculacion`). Unitarias 582/582. Las PostgreSQL esperan el fin de la suite del 13.
- 5) 028: en `feature/028-costo-previo`, merge de `develop` y de `chore/rescaffold-13`; cableado de `FacturaCompraRepositorio` con `CostoAlAnular` escrito y sin commitear (unitarias 584/584), a la espera del rojo de `CostoPrevioPostgreSqlTests` contra la base.
- 6) 032 y 033: ya estaban implementadas en `feature/050-comparador-pantalla` (vistas Compra y Venta). Faltaba el spec del 032 CA-001: `6b75969` (frontend 429/429; da rojo con la columna Lista mutada). El PR de la 050 cubre la 032 y la 033; el CA-002 de la 033 queda NO verificado (021, Sprint 8).

## 29/11/2026 12:33 · PS-03 cerrada (D-S7-24), CA4 de la 054 reescrito, 054b y script 17

**Instrucción recibida (verbatim):**
> PS-03: no se crea HU de pedido de compra. No hay ningún RF que lo cubra y el alcance pactado deja afuera los módulos no mencionados. Registralo como decisión D-S7-24: "Pedido de compra fuera del alcance de la tesis; queda para post-tesis (junto al Sprint 9 de devoluciones)".
> Reescribí el CA4 de la 054 quitando "un pedido de compra no puede exceder ese máximo": que quede solo la parte verificable dentro del alcance (lo que hoy hace el sistema con ese máximo). No lo marques como NO verificado: el RNF-017 pide una prueba por criterio, así que el criterio tiene que poder probarse.
> Lo del CA-002 de la 033 con referencia a HU-FVE-01 (Sprint 8) está bien así; cuando se haga la 021 se verifica.
> Lo de la 054b (marcar el código como retirado si figura en una factura y copiar nombre y código del proveedor en la factura) va bien, seguí.
> Avisame cuando esté el script 17 y te lo aplico.

**Plan:**
1. ESTADO: D-S7-24, PS-03 cerrada, CA4 de la 054 nuevo (el texto viejo queda citado).
2. Issue #127: CA4 reescrito (la 054 no tiene proforma en `docs/historias/`; sus CA están en el issue).
3. Script 17 (retiro y copia del proveedor en la factura), ensayado; aviso a Santi.
4. 054b sobre el 17. Sigue en paralelo lo del bloque anterior (suites y PR).

**Estado:** en curso
- 1) ESTADO: D-S7-24, PS-03 cerrada y CA4 nuevo (`8e16a90`); D-S7-25 para el diseño de la 054b. 2) Issue #127: CA4 reescrito (`gh issue edit`), sin «pedido de compra».
- 3) Rama `feature/127-desvincular` (desde `feature/127-vincular`, con `chore/rescaffold-16` mergeado en `f452474`). Script 17 y `Script17PostgreSqlTests` (6) en `75359b2`. Sin trigger y con las copias NULL-ables: el fixture clona con `LIKE`, que no copia triggers, y un NOT NULL rompería las siembras de otras ramas antes del merge. **Falta correr** las 6 PG (se corren al terminar la suite del 13) y avisar a Santi.
- 4) 054b: rojo `10fa515` (8 unitarias por esqueleto + 2 de PS-02 por aserción), producción `47d5b70` (`DesvincularCodigoUseCase`; vincular un retirado es Conflicto). Unitarias 614/614. **Falta**, con el 17 aplicado y re-scaffold: el repositorio (borrar, retirar, figura en factura), filtrar retirados en `ArticuloRepositorio`, `FacturaCompraRepositorio` (compras y copia del proveedor, CA9), candidatos y comparador (está en `feature/030-comparador-api`: el filtro entra cuando las dos ramas se junten), el endpoint con OPERADOR (CA10), la pantalla, y las PG/HTTP.

## 29/11/2026 12:45 · cerrar el Sprint 7: tabla de HU, PR en borrador, código del proveedor por línea en el 17

**Instrucción recibida (verbatim):**
> Quiero cerrar el Sprint 7 completo. Primero haceme una tabla con TODAS las HU del Sprint 7 (según la columna Sprint del catálogo): HU, estado (hecha / en curso / sin empezar), rama, si tiene PR y qué le falta.
>
> Después, para no quedarte esperando la suite:
> 1) Mientras corre la suite del 13, seguí con lo que no necesita la base: el resto de la 054b (endpoint para OPERADOR, pantalla, filtros de los retirados) y cualquier HU del sprint sin empezar.
> 2) Subí las ramas y abrí los PR como borrador apenas compilen y pasen las unitarias, cada uno con su lista de qué falta verificar contra la base. Se pasan a "listos" cuando den verde las PostgreSQL.
> 3) Línea de factura de compra: agregá al script 17 la columna con el código del proveedor con que se compró cada línea (que la llene el registro de la factura, incluida la carga por PDF). Con eso la regla de «el código figura en una factura» deja de ser aproximada: CA7/CA8 de la 054b tienen que usar esa columna. Para las líneas viejas, sin código, mantené la regla aproximada como respaldo.
> 4) Cuando el 17 tenga sus pruebas en verde, pasámelo y lo aplico.
> 5) La suite completa corrémela UNA sola vez al final, con todo mergeado; por PR alcanzan las unitarias y las PostgreSQL de lo que toca cada uno.
> El sprint está cerrado cuando todas sus HU están mergeadas en develop, con cada criterio de aceptación con su prueba y un entregable visible para mostrarle a Sergio.

**Plan:**
1. Tabla de las HU con `Sprint vigente` = Sprint 7 en `docs/historias/INDICE.md`, más la 053 y la 054 (sin proforma; Sprint 7 por la D-PL-05).
2. Script 17: `factura_compra_detalle.codigo_proveedor` y sus pruebas. CA7/CA8: el código de la línea; las líneas sin código usan la regla aproximada.
3. 054b sin base: endpoint (ADMINISTRADOR y OPERADOR), pantalla, contrato del código por línea en el registro (pantalla y PDF).
4. Push y PR en borrador por rama, apilados donde una rama contiene a otra, con lo que falta verificar contra la base.
5. Con la suite del 13 terminada: PostgreSQL del 17; aviso a Santi; después las PostgreSQL de cada PR y pasarlos a listos.
6. Suite completa una sola vez al final, con todo mergeado (instrucción de Santi del 29/11; reemplaza para este cierre la suite por PR de la Política de pruebas).
Sin merge de este lado.

**Estado:** en curso
- Suite completa sobre `61f805f` (`chore/rescaffold-13`), 12:22–12:46: `Con error! - Con error:     3, Superado:   876, Omitido:     0, Total:   879, Duración: 24 m`. Build 0 advertencias. Las 3: `RestriccionesUnicasPostgreSqlTests.CadaRestriccionReconocida_ExisteComoIndiceUnicoEnElEsquemaReal`, `ArticuloBusquedaPostgreSqlTests.BusquedaReal_…UnicidadD2` y `ModificarArticuloPostgreSqlTests.Modificar_ElCodigoChocaEnElMotor…`: esperan la unicidad de antes del 16 (ya aplicado en test); las arregla el PR del 16 (D-S7-19). Ninguna toca el 13.
- 2) Script 17 con `factura_compra_detalle.codigo_proveedor` (`a349081`). `Script17PostgreSqlTests`: `Correctas! - Con error: 0, Superado: 7, Total: 7` (2 m 30 s), sobre esquema aislado. `feature/127-desvincular` pusheada.

### PARA SANTI · 29/11/2026 · script 17 en test y demo

Cada paso tiene que terminar con `NOTICE:  17: TODO OK.`; si uno falla, no sigas. Es una sola transacción e idempotente. No rompe nada de lo que ya corre: las columnas nuevas admiten NULL. En la real, cuando esté mergeado el PR de la 054b, con backup antes (mismo bloque que el 16, con `-antes-17.dump`).

```fish
cd ~/dev/TESIS/la-central-gestion
git fetch origin
git show origin/feature/127-desvincular:backend/db/rescaffold/17_Retiro_Codigo_Y_Copia_Proveedor.sql | ssh atiz@arch docker exec -i lacentral_db psql -U lacentral -d lacentral_test -v ON_ERROR_STOP=1
git show origin/feature/127-desvincular:backend/db/rescaffold/17_Retiro_Codigo_Y_Copia_Proveedor.sql | ssh atiz@arch docker exec -i lacentral_db psql -U lacentral -d lacentral_demo -v ON_ERROR_STOP=1
```
- PG del 16 (filtro de `ModificarArticulo`, `RestriccionesUnicas`, `ModificarArticuloApi`, `ArticuloBusqueda`, `Script16`, `ManejoGlobalExcepciones`) sobre `9983412`: `Con error: 3, Superado: 42, Total: 45`. Las 3 suponían la unicidad global (D-S7-06); se corrigieron solo en pruebas en `52d013f`, con una nueva (el mismo código de otro proveedor entra): 4/4. **#207** (13, listo) y **#208** (16, listo, sobre #207).
- 028: rojo contra la base sobre `366e0a4` (sin cableado): 2/3 por aserción. `413af14` actualiza la expectativa de `Anular_Revierte…` a la v1.2 (sin costo previo → null); `b290b4f`, cableado. PG filtradas: 95/96, la vieja corregida 1/1. **#209** (listo, sobre #207).
- 054b sin base: endpoint `DELETE /api/catalogo/vinculaciones` (`47254d5` HTTP, `65577c9`), repositorio en SQL (exacta por `codigo_proveedor`, respaldo por artículo), pantalla (rojo y verde, 433/433), código por línea en el registro (`2e65710` rojo, `7a88886`) y en el PDF (frontend 435/435). Unitarias 618/618.
- Ramas apiladas y PR en borrador: **#210** (053, sobre #208), **#211** (054a, sobre #210), **#212** (054b, sobre #211), **#213** (030, sobre `develop`), **#214** (050 con 032/033/034, sobre #213). En cada una: merge de su base (conflictos solo en docs, se conservan los dos lados), build, unitarias y push.
- El 17 todavía no está aplicado en test ni en demo (consulta de solo lectura, 13:20).
- #195: pruebas contra la base sobre `d867e1d` (filtro de facturas, notas, Script13, historial y normalización): `Correctas! - Con error: 0, Superado: 424, Total: 424, 15 m 13 s`. Push y **#215** (listo, sobre #207).
- En segundo plano y en serie: `ComparadorApiPostgreSqlTests` (#213), y después `CandidatosApi` y `VinculacionApi` (#210 y #211) sobre `feature/127-vincular`. Salidas en `scratchpad/t030.txt` y `t054a.txt`.
- `ComparadorApiPostgreSqlTests` sobre `15aa392`: 4/4. `CandidatosApi` y `VinculacionApi` sobre `46e0d49`: `Con error: 1, Superado: 15, Total: 16`. La que falló (`CA1_CA10_ElOperadorVincula…`) comparaba `now()` de la base con el reloj local, y la netbook va ~2 min atrás (consulta de `now()`: 16:35:11 contra 16:37:05 local). Se corrigió solo la prueba en `79625ed` (antes y después del reloj de la base): 1/1; con la mutación `now() - 1 min` en producción, rojo. Merge en la 054b (`4087720`). **#210, #211, #213 y #214 pasan a listos.**

## 29/11/2026 14:05 · verificadores antes de los merges, suite por pila

**Instrucción recibida (verbatim):**
> Cambio de orden: los verificadores van ANTES de los merges, no después. Yo no mergeo nada que no tenga APTO.
>
> 1. Pasame de nuevo el bloque fish del script 17, listo para pegar (rama y archivo exactos, test y demo). Lo aplico y te aviso.
> 2. Una suite completa por pila de ramas, sobre la punta (que incluye a las de abajo):
>    - pila A: la punta de #207 → #208 → #210 → #211 → #212 (cuando esté el 17 aplicado y el #212 terminado);
>    - pila B: #209 y #215 (sobre #207);
>    - pila C: #214 (sobre #213).
>    En el cuerpo de cada PR anotá sobre qué hash y qué pila corrió, con la línea literal y el conteo.
> 3. Con esos números, verificador-tdd y auditor-persistencia de cada PR, acotados a sus commits (el auditor solo si toca backend o el esquema; el #214 es de pantalla, no aplica). De a uno, nunca dos a la vez. Sacá los worktrees antes.
> 4. Cuando todos estén en APTO, me pasás la lista de merges en orden. Recién ahí mergeo.
> 5. Decime también en qué PR quedaron la 032 y la 033, y si el #202 y el #206 ya están mergeados.
> Bitácora y ESTADO antes de cada push. No mergees nada.

**Plan:**
1. Bloque fish del 17 y respuesta del punto 5 (#202 MERGED; #206 OPEN; 032 y 033 en #214).
2. Pila C: suite completa sobre la punta de #214 (`f936620`). Pila B: #209 y #215 son hermanas sobre #207; si se juntan sin conflicto, una suite sobre un merge local de las dos (no se pushea) y se anotan los dos HEAD; si no, una por rama.
3. Las suites de a una (la netbook no aguanta dos).
4. Sacar los worktrees y correr los verificadores de a uno: #214 (solo verificador-tdd), #213, #209, #215.
5. Pila A cuando Santi aplique el 17 y el #212 esté terminado: re-scaffold, escritura, filtros, suite sobre la punta y verificadores de #207, #208, #210, #211 y #212.
6. Lista de merges en orden cuando todos den APTO.

**Estado:** en curso
- Punto 5: #202 MERGED en `develop` (`dd02015`); #206 (fix de `base_completa.sql`, CHECK de baja de la D10) sigue OPEN. La 032 y la 033 están en el **#214**.
- Pila B: #209 y #215 eran hermanas sobre #207 y chocaban en `AnularFacturaCompraPostgreSqlTests`. Merge de `feature/028-costo-previo` en `feature/195-anulacion-un-admin` (`c5f0249`): se juntaron las dos expectativas, y `CostoPrevioPostgreSqlTests` anula con la sesión del ADMINISTRADOR (D-S7-04). Unitarias 575/575; las dos clases contra la base, 15/15. Push, y el #215 pasa a tener base `feature/028-costo-previo`. Pila B = #207 → #209 → #215.
- Suites completas en segundo plano y en serie: pila C sobre `f936620` (`scratchpad/suiteC.txt`), después pila B sobre `c5f0249` (`suiteB.txt`).
- 29/11 · Santi aplicó el 17 en `lacentral_demo`; en `lacentral_test` lo aplica cuando terminen las suites de las pilas C y B. Antes de los verificadores hay que frenar y avisarle «test libre». Dice que el #206 está mergeado, pero GitHub lo muestra OPEN y `origin/develop` sigue en `dd02015` (fetch de las 14:40): todavía no hay nada que mergear.

## 29/11/2026 15:00 · 027 destrabada (P7-01) · corregir el destino de una factura de compra

**Instrucción recibida (verbatim):**
> Respuesta de la P7-01 (Sergio vía Javi, 29/11/2026), registrala con fecha en el ESTADO y destrabá la 027:
> «Hoy para corregirlo hay que anularla y hacerla nuevamente. Estaría bueno que tenga ambas opciones, para toda la factura y artículo por artículo, ya que quizá hay artículos que sí van a X sucursal. Puede quedar en negativo, lo corrige el admin.»
> O sea: interpretación (a), la ubicación de ingreso es la sucursal de destino. Se corrige de las dos formas: toda la factura a una sucursal, o línea por línea. Mueve el stock, que puede quedar en negativo como en la anulación (028 CA-003). Solo ADMINISTRADOR (403 para OPERADOR).
> - Reestimá la 027 (ya no son 2 SP) y anotalo en el tablero. El sprint se estira, no se recorta.
> - Antes que el Sprint 8, la 027 tiene prioridad: es lo único del 7 que quedaba sin escribir. Escribila mientras corren las suites: código y unitarias, y las PostgreSQL escritas como «falta correr». Si necesita esquema, es el script 18 y me pasás el bloque fish.
> - La P7-02 sigue abierta (Javi no sabe lo de la nota de crédito): la 058 sigue bloqueada.
> - Lo del #206 está bien como lo planteaste: merge de develop después de las suites.

**Plan:**
1. ESTADO: P7-01 cerrada con fecha (D-S7-26); 027 reestimada de 2 a 5 SP; P7-02 abierta. Proforma 027 v1.1 con los CA nuevos.
2. Rama `feature/034-corregir-destino` desde `origin/develop` (pila D, aparte: no invalida la suite de la B que corre ahora).
3. TDD: unitarias del caso de uso (rojo, verde). Después HTTP y PostgreSQL escritas, sin correr («falta correr»). Después la pantalla (rojo, verde).
4. Sin esquema: la línea ya tiene `sucursal_id`, `stock` es por sucursal, y el bloqueo de la factura contra las notas existe (D-S6-22). No hay script 18.
5. Push y PR en borrador.

**Estado:** en curso
- 027, hecho antes del corte: unitarias del caso de uso `757d44c` rojo (23/23) y `bcea43d` verde; HTTP contra PostgreSQL escritas `b53ef94` (FALTA CORRER); repositorio y `PUT …/destino` `c9dc86c`; consulta del destino `cfe22c9` rojo (5/5).
- **30/11 · retomo tras el corte.** El corte vació el scratchpad: se perdieron los worktrees, las salidas de las suites de las pilas C y B (no llegaron al resumen: **se vuelven a correr**) y la implementación sin commitear de la consulta del destino. Rehecha: merge de `origin/develop` en la rama (`04675c6`), pruebas HTTP del GET `ebdc86f` (FALTA CORRER) y `517a0f0` (caso de uso, repositorio, `GET …/destino`). Unitarias 610/610.
- `origin/develop` trae **#207 y #208 mergeados** (29/11, 19:42 y 19:44). El **#206 sigue OPEN**. Toca mergear `develop` en las tres pilas (sin rebase) y cambiar la base del #209 y del #210 a `develop`. Las suites se corren después, sobre las puntas nuevas.
- Pilas al día con `develop` (#207 y #208), sin rebase. Los conflictos fueron solo en docs y se conservaron los dos lados.
  - **Pila B:** 028 `43a6178` y 195 `d429ccc`. El #209 pasa a base `develop`.
  - **Pila C:** 030 `1e2dab0` y 050 `d7677f7`. Frontend 430/430.
  - **Pila A:** 053 `d78974d` (el #210 pasa a base `develop`), 054a `cbdb6c5` y 054b `877413a`. Unitarias 618/618.
- Suites completas en serie, en segundo plano: pila C sobre `d7677f7` y después pila B sobre `d429ccc`. Las salidas quedan en `docs/sprint07/suites/` de la copia principal, sin versionar (excluidas en `.git/info/exclude`), para que sobrevivan a otro corte.
- 027, pantalla: `ddb975f` rojo (6/7: la del OPERADOR pasa sin botón, es la negativa) y `aeeea5a` verde. Frontend 427/427.

## 30/11/2026 · novedades de Santi: #207/#208 mergeados por Javi, 13 y 16 en la real, #206 mergeado

**Instrucción recibida (verbatim):**
> Novedades (Santi, 30/11/2026). Registralas en el ESTADO y en la bitácora, y seguí:
>
> 1. El #207 y el #208 los aprobó y mergeó Javi a propósito. No se revierte nada.
>    - #207 es re-scaffold puro: sin verificadores, como el #201. Declaralo en el ESTADO.
>    - #208 tiene lógica: después de los verificadores de las pilas, corré verificador-tdd y auditor-persistencia acotados a los commits del #208 que no son re-scaffold. Usá la suite de una pila cuya punta lo contenga (pasales hash, línea literal y conteo). Si da NO APTO, el arreglo va en un PR nuevo desde develop.
>
> 2. El 13 y el 16 ya están aplicados en lacentral (la real), con backup antes (~/dev/TESIS/backups/lacentral-antes-13-16.dump), los dos con «TODO OK.». El 17 en la real va cuando se mergee el #212.
>
> 3. El #206 tenía conflicto en BITACORA.md y ESTADO.md. Lo resolví en GitHub con «Accept both» en todos los bloques y lo mergeé. Revisá esos dos archivos en develop: que no queden marcadores de conflicto ni nada roto. No reescribas bloques viejos: si hay algo para ordenar, va en un bloque nuevo. Cuando terminen las suites en curso, traé develop a las pilas (merge, sin rebase).
>
> 4. Javi aprobó todos los PR, pero no se mergea nada sin APTO. Orden:
>    suites de las pilas C y B → me avisás «test libre» → yo aplico el 17 en lacentral_test → verificadores de a uno → terminás el #212 → me pasás la lista de merges en orden.
>
> 5. La 027 (#216) va bien, seguí con ella mientras corren las suites (código y unitarias, PostgreSQL escritas como «falta correr»).
>
> No mergees nada.

**Plan:**
1. Revisar BITACORA y ESTADO en `develop` después del #206.
2. Merge de `develop` en las pilas.
3. Suites de C y B. Después «test libre».
4. Verificadores de las pilas, de a uno.
5. Verificadores del #208, acotados a sus commits que no son re-scaffold.
6. Terminar el #212.
7. Lista de merges.

**Avance:**
- Suites C y B del 30/11, sobre `d7677f7` y `d429ccc`: las dos dieron `Con error: 2` (C `Superado: 905, Total: 907`; B `Superado: 893, Total: 895`). Son las mismas 2 en las dos: `CrearArticuloPostgreSqlTests.CodigoDeOtroArticulo_ConflictoInformandoCual` y `ArticulosApiPostgreSqlTests.Post_CodigoDeOtroArticulo_409InformandoCual`. Daban rojo en `develop` desde el #208, porque esperaban la unicidad global que sacó la D-S7-06. Se corrigió solo en pruebas: **#217** (`c7a9a99`, rama `fix/pruebas-alta-d-s7-06`), 24/24 filtradas. Mergeado en la base de cada pila.
- Revisión de `develop` (`7d908f2`) después del #206:
  - Sin marcadores de conflicto en BITACORA ni en ESTADO, y sin encabezados duplicados.
  - El «Accept both» dejó tres bloques del #206 (26/11 y 27/11) **después** de los del 29/11. No es cronológico, pero no rompe nada. La regla de retomar («el último bloque en curso») sigue apuntando al de la 027.
  - Se cerraron como «terminada» los bloques del #202 (mergeado el 28/11) y de base_completa (#206, mergeado). Solo se tocó su línea de Estado.
- Merge de `develop` en las pilas, sin rebase. Conflicto solo en el ESTADO de la 027, resuelto conservando los dos lados.
  - Pila B: 028 `c96bcaa`, 195 `7e6baa2`.
  - Pila C: 030 `e2077c2`, 050 `45141b2`.
  - Pila A: 053 `89782a3`, 054a `c8f7550`, 054b `ae97de7`.
  - 027: `2be94cd`.
  - #217: `520bca6`.

**Estado:** en curso
- Suites completas sobre las puntas con `develop` (#206) y con el #217:
  - Pila C, sobre `45141b2`: `Correctas! - Con error: 0, Superado: 909, Omitido: 0, Total: 909, Duración: 7 m 53 s`.
  - Pila B, sobre `7e6baa2`: `Correctas! - Con error: 0, Superado: 897, Omitido: 0, Total: 897, Duración: 7 m 52 s`.
- **BLOQUEADO EN:** aplicar el 17 en `lacentral_test` (Santi). Le avisé «test libre» el 30/11. Después siguen los verificadores de C y B, el #208, el #212, el #216 y la lista de merges.
- Guion para Sergio: «6305» no está en los 4 catálogos (Fazio y Autocor no tienen el rodamiento). Le pedí a Santi la consulta de 6PK1200, VKPC86305 y 6205-2RS.

## 30/11/2026 · el 17 en test, P7-02 respondida, la 058 y el 15 pasan a mí · cerrar el código del Sprint 7

**Instrucción recibida (verbatim):**
> El 17 ya está aplicado en lacentral_test con «17: TODO OK.» (Santi, 30/11/2026). Seguí de corrido hasta terminar el código del Sprint 7. Registrá todo esto en el ESTADO y la bitácora.
>
> 1. P7-02 respondida (Sergio, 30/11/2026), verbatim: «Si la nota de crédito es por una devolución va a tener el mismo IVA y las mismas retenciones que tenía en la factura; si es un descuento o una bonificación, el IVA es del 21 % siempre.» «Retenciones» = las percepciones de la factura (D8). Cerrá la P7-02 y destrabá la E15.
>
> 2. Cambio de reparto (Santi, 30/11/2026): la 058 (#194) y el script 15 los hacés vos, no Javi. Anotalo como decisión con fecha en el ESTADO (reparto). Yo le aviso a Javi. Script 15 con su ensayo y sus pruebas PostgreSQL. Cuando esté verde, me pasás el bloque fish para test y demo y esperás solo eso. Mientras lo aplico, seguí con lo demás. La 058 en su propia rama desde develop, con su PR (partila en dos si pasa de unas 300 líneas).
>
> 3. Orden, sin esperarme salvo para aplicar el 15:
>    a. Verificadores de las pilas C y B, de a uno y acotados, con las suites que ya tenés: C sobre 45141b2 (909/909) y B sobre 7e6baa2 (897/897). #214 (solo verificador-tdd), #213, #209 y #215. Después el #208 con los 12 commits que listaste y la suite de la B.
>    b. #212 (054b): re-scaffold del 17, repositorio, filtro de retirados (candidatos y comparador), PostgreSQL, suite de la pila A sobre la punta (una vez) y verificadores de #210, #211 y #212.
>    c. #216 (027): sus 11 HTTP contra PostgreSQL, suite sobre su punta y verificadores.
>    d. #217: anotá en su cuerpo qué suite lo cubre.
>    e. 058 con el 15, como en el punto 2.
>    Cada NO APTO lo arreglás vos y re-verificás solo los commits del arreglo, hasta 3 rondas. Solo parás por un cambio de esquema que no esté decidido o por una regla de negocio que falte.
>
> 4. Repuesto del guion: la correa Poly-V 6PK1200, LC-000017. Está en los cuatro catálogos de la demo:
>    - Expoyer: F000KR9838 (Bosch, 6781,55, HAY)
>    - Autocor: 448V483 (Dayco, 8036,70, HAY)
>    - Fazio: DEXPV06PK1200 (DEX, 6376,63, HAY)
>    - ETMAN: 6PK1200 (SKF, 8666,43, sin estado de stock)
>    En el guion: primero vincular LC-000017 desde la pantalla de candidatos con una fila de cada proveedor, y después comparar (Compra y Venta, link al sitio).
>
> 5. Al final, un solo mensaje con:
>    - la lista de merges en orden, pila por pila, cada PR con su APTO y su suite;
>    - el guion de prueba manual sobre lacentral_demo para hacer con Sergio, paso a paso y con datos reales:
>      - vincular y comparar LC-000017;
>      - desvincular un código;
>      - registrar una factura nueva y anularla como ADMINISTRADOR (vuelve el costo);
>      - corregir la sucursal de destino;
>      - una factura con líneas al 21 % y al 10,5 %, una nota de crédito por devolución y otra por bonificación.
>
> Bitácora y ESTADO antes de cada push. No mergees nada.

**Plan:**
1. ESTADO: el 17 en test, P7-02 cerrada (D-S7-27), reparto de la 058 y el 15 (D-S7-28).
2. Sacar los worktrees y correr los verificadores de C y B de a uno: #214 tdd, #213, #209, #215. Después el #208, con sus 12 commits.
3. Mientras corren los verificadores, en la copia principal (sin worktrees, por la R1): el script 15 con su ensayo y sus pruebas PostgreSQL. Después, el bloque fish a Santi.
4. Terminar el #212: re-scaffold del 17, escritura, filtros, PostgreSQL, suite de la pila A y sus verificadores.
5. #216: sus HTTP contra la base, la suite y los verificadores.
6. Anotar en el #217 qué suite lo cubre.
7. La 058 sobre el 15: rama propia, uno o dos PR.
8. Mensaje final: la lista de merges y el guion.

**Estado:** en curso
- 01/12 · #216: el verificador acotado a `d062fd2..59c2312` se cortó sin veredicto (no cuenta); su worktree tenía aplicada la mutación `>` → `>=` de la guarda nueva. La revertí y saqué el worktree sin `--force`. Ninguna prueba cubría el borde: test `CA001_SiLaSumaDaJustoLaCantidadMaximaDeUnaLinea_LasJunta`, rojo contra `>=` (1 fallo) y verde contra producción (CorregirDestinoFacturaCompra 42/42). Commit `1d428bd`. Suite completa sobre `1d428bd` en curso.
- 01/12 · Suite completa sobre `1d428bd`: `Correctas! - Con error: 0, Superado: 991, Omitido: 0, Total: 991, Duración: 8 m 36 s`. Relanzo el verificador acotado a `d062fd2..1d428bd`.
- 02/12 · Verificador ronda 4 del #216 (`d062fd2..1d428bd`): NO APTO, sobrevivió M3 (tope → `1_000_000_000m`). Test `CA001_SiLaSumaPasaPorUnMilesimoLaCantidadMaximaDeUnaLinea_EsInvalido_YNoEscribe`, rojo contra M3 (1 fallo) y CorregirDestinoFacturaCompra 43/43 en verde. Commit `0704d92`. Suite completa en curso.
- 02/12 · Suite completa sobre `0704d92`: `Correctas! - Con error: 0, Superado: 992, Omitido: 0, Total: 992, Duración: 8 m 43 s`. Verificador ronda 5 acotado a `0704d92`.
- 02/12 · #216: verificador ronda 5 APTO (M3 muere con `0704d92`); auditor ronda 2 APTO sobre `d062fd2..0704d92`. Cuerpo del PR actualizado, fuera de borrador, ESTADO al día. **#216 listo para mergear.**
- Docs del bloque en `feature/034-corregir-destino` (`ad886c4`). Worktrees sacados antes de los verificadores (R1).
- **verificador-tdd #214: NO APTO, ronda 1.** Rojos válidos y 13 de 16 mutaciones en rojo. Sobreviven tres, todas en `comparador.ts`:
  - M1 (`:88`): la columna Lista con `precioNeto` en la condición. El proveedor que publica un solo precio lo pierde.
  - M13 (`:154`): el error de `elegir` se traga.
  - M15 (`:140`): la guarda de búsqueda vacía.
  - Se arreglan en la 050 y se re-verifican solo los commits del arreglo.
- **Script 15** (`feature/194-script-15`, desde `develop`):
  - Decisión técnica **D-S7-29**: la alícuota va en columnas `NUMERIC(5,2)` que admiten NULL, con CHECK 0..100, sin tabla catálogo. El fixture aborta si `public` tiene una tabla que el modelo no conoce, y un catálogo dejaría sin pruebas PostgreSQL a toda rama sin el re-scaffold. La lista que se ofrece sale de `Iva:Alicuotas` (CA-001).
  - `b484046` rojo (9/9, «15: falta alguna columna alicuota_iva») y `1a815d7` verde, `Script15PostgreSql` 9/9.
  - Ensayo sobre una copia con datos de `public` de `lacentral_test`, en `s15_ensayo_e3b6d13f`: 2644 artículos, todos en 21,00 %, 0 sin alícuota; la segunda pasada solo da «TODO OK.»; esquema borrado. Esa copia no tiene facturas ni notas.
- **BLOQUEADO EN:** aplicar el 15 en test y demo (Santi). Mientras tanto sigo con el arreglo del #214 y los demás verificadores.

## 30/11/2026 · el 15 aplicado, D-S7-29 aprobada · terminar en código el Sprint 7 de corrido

**Instrucción recibida (verbatim):**
> El 15 está aplicado en lacentral_test y lacentral_demo, los dos con «15: TODO OK.» (Santi, 30/11/2026). El 17 también está en test. En la real, el 15 y el 17 van cuando se mergeen sus PR, con backup.
>
> D-S7-29 (alícuotas en configuración, sin tabla): aprobada.
>
> Desde ahora seguí de corrido hasta terminar en CÓDIGO todo el Sprint 7, sin esperarme. Ya no hay nada que dependa de mí ni de Sergio:
> 1. #214: arreglá las 3 mutaciones que sobrevivieron y re-verificá solo esos commits.
> 2. Verificadores de las pilas C y B (#213, #209, #215) y del #208, con las suites que ya tenés.
> 3. #212 (054b) completo: re-scaffold del 17, repositorio, filtro de retirados, PostgreSQL, suite de la pila A y verificadores de #210, #211 y #212.
> 4. #216 (027): HTTP contra PostgreSQL, suite y verificadores.
> 5. 058 completa sobre el 15:
>    - re-scaffold;
>    - alícuota por defecto del artículo y desplegable por línea de la factura;
>    - IVA discriminado y sumado por alícuota en el total;
>    - nota de crédito por devolución con la alícuota y las percepciones de cada línea original;
>    - nota de crédito por bonificación siempre al 21 %;
>    - lectores de PDF y control del neto de Expoyer sin el 21 % fijo;
>    - pantallas.
>    PR propio (o dos si pasa de unas 300 líneas), con su suite y sus verificadores.
> 6. Cada NO APTO lo arreglás vos, hasta 3 rondas, re-verificando solo el arreglo. Nunca dos suites ni dos verificadores a la vez.
> Solo parás por una regla de negocio que falte o por un cambio de esquema no decidido. Si aparece una, anotala en PREGUNTAS PARA SANTI y seguí con lo demás.
>
> Al final, un solo mensaje con la lista de merges en orden (cada PR con su APTO y su suite) y el guion de prueba manual para Sergio sobre lacentral_demo, como te lo pedí antes (LC-000017 con los 4 proveedores incluido).
> Bitácora y ESTADO antes de cada push. No mergees nada.

**Plan:**
1. #214: tests en rojo para M1, M13 y M15, y su arreglo si hace falta. Re-verificar solo esos commits.
2. Verificadores, de a uno: #213 (corriendo), #209, #215 y #208.
3. #212: re-scaffold del 17, escritura, filtros, PostgreSQL, suite A y verificadores de #210, #211 y #212.
4. #216: HTTP contra PostgreSQL, suite y verificadores.
5. 058 sobre el 15, en uno o dos PR, con su suite y sus verificadores.
6. Mensaje final.

**Estado:** en curso
- Del bloque anterior: el «BLOQUEADO EN: aplicar el 15» se resolvió. El 15 está en test y en demo (Santi, 30/11/2026), y D-S7-29 quedó aprobada.
- **#214, ronda 1 del arreglo.** `3ba3279` (test, caracterización) mata M1, M13 y M15. Probé cada mutación a mano: con cada una, «TOTAL: 1 FAILED, 11 SUCCESS». Frontend completo: 432/432.
- **verificador-tdd #213: NO APTO, ronda 1.** Sobreviven cuatro mutaciones:
  - M1: sin excluir las corridas RUNNING.
  - M2: sin `!Vencido`.
  - M16: el controlador con `AllowAnonymous`.
  - M17: el JOIN sin el proveedor.

  El arreglo es `4f225a7` (solo tests): una corrida RUNNING de Norte posterior a su FAILED, la fila vencida vinculada al mismo artículo (D2 revisada), `BS-1` también en Norte, y `SinSesion_401`. Con cada mutación hay rojo (1, 3, 1 y 3 fallos). `ComparadorApi` da 5/5. Mergeado en la 050 como `29f6bc1`.
- **#212 (054b):**
  - `43435f4`: re-scaffold del 17. Le saqué las columnas `alicuota_iva`, porque son del 15 y esta rama no lo lleva.
  - `7381fd4`: rojo, 3/3 por aserción. También arregla el helper `FacturarAsync`, al que le faltaba `fecha_imputacion`.
  - `501680a`: verde.
    - El código retirado ya no aparece en la búsqueda ni entre los códigos del resultado, y tampoco resuelve compras.
    - El registro guarda `codigo_proveedor` y la copia del proveedor, y el historial muestra esa copia (CA9).
  - `VinculacionApi`: 15/15. Unitarias: 618/618.
- **Suite de la pila A sobre `501680a`:** `Correctas! - Con error: 0, Superado: 963, Omitido: 0, Total: 963, Duración: 8 m 41 s`. Frontend: 435/435.
- **Filtro de retirados en el comparador:** el código está en la pila C (#213), que no tiene el re-scaffold del 17. Va en un PR aparte, `fix/comparador-retirados`, sobre el #212 y el #214, y se mergea al final (D-S7-30).
- **058 en `feature/194-alicuotas-iva`, que sale de `feature/194-script-15`:**
  - `fd026af`: re-scaffold del 15. Le saqué lo del 17, porque la rama sale de `develop`.
  - Partida en tres PR:
    - 058a: artículo, factura y totales.
    - 058b: nota de crédito y PDF.
    - 058c: pantallas.
  - Las pruebas de la 058a ya están escritas: las unitarias dan rojo (15 por aserción) y las de PostgreSQL esperan a que la base quede libre.
- **Re-verificaciones (ronda 2), las dos APTO:**
  - #214, alcance `3ba3279`: las 3 mutaciones mueren y el test sigue en verde sin ellas.
  - #213, alcance `4f225a7`: las 4 mutaciones mueren y el test sigue en verde sin ellas.
- **058b, verde en `8d88da0`:**
  - Unitarias 608/608.
  - Contra PostgreSQL, 117 pruebas sobre la nota de crédito y el PDF: 115 en verde y 2 en rojo. Las 2 rojas comparaban el registro `CompradoYDevuelto` entero, que ahora trae 2 campos más. Las ajusté a artículo, comprado y devuelto: 12/12.
- **058c**, en `feature/194-alicuotas-pantallas`: `63378f5` rojo (11 specs, todas por aserción) y `56a8046` verde. Frontend 431/431.
- **PS-06 en el ESTADO:** las percepciones de una devolución parcial. Mientras no se conteste, se cargan a mano.
- **`fix/comparador-retirados` (solo local, sin push):**
  - `07d9316`: merge del #214 sobre el #212. Resolví los conflictos dejando los dos módulos: vinculación y comparador. Frontend 447/447.
  - `CA8_054b_UnCodigoRetirado_NoApareceEnElComparador`: el test está commiteado, pero todavía no lo vi en rojo.
  - Falta el filtro `c.FechaRetiro == null` en `ComparadorRepositorio`.
- **#213 y #214:** les agregué al cuerpo la ronda 2 (APTO) y la suite C.
- **BLOQUEADO EN:** se alcanzó el límite de uso de la sesión. El `verificador-tdd` del #209 quedó en curso; su resultado se lee al retomar.
  - **Pendiente:**
    - el veredicto del #209;
    - el rojo y el verde del comparador de retirados;
    - la suite completa de la 058b + 058c;
    - los PR de la 058a, la 058b y la 058c;
    - los verificadores de #215, #208, #210–#212, #216, la 058 y `fix/comparador-retirados`;
    - el `auditor-persistencia` del #213;
    - #216: sus pruebas HTTP contra PostgreSQL y su suite;
    - el mensaje final con el guion para Sergio.

## 01/12/2026 · retomar tras el corte por límite de uso · cola del 30/11

**Instrucción recibida (verbatim):**
> Se cortó por límite de tokens. Retomá sin rehacer nada de lo que ya figura hecho:
> 1. Leé el último bloque «en curso» de docs/sprint07/BITACORA.md y la PRÓXIMA SESIÓN del ESTADO. Ahí está dónde quedaste.
> 2. git fetch --all --prune y la comparación con origin/develop. Si entró algo, mergealo en las ramas que lo necesiten, sin rebase.
> 3. git worktree list: sacá los que hayan quedado (git worktree remove, sin --force) y git worktree prune.
> 4. Si una suite o un verificador quedó cortado sin su resumen final, ese no cuenta: se corre de nuevo, una sola vez.
>
> Lo que ya está y no cambia:
> - El 13 y el 16 están en las tres bases. El 15 y el 17, en lacentral_test y lacentral_demo.
> - D-S7-29 aprobada (alícuotas en configuración).
> - P7-02 respondida: la 058 es tuya.
> - Repuesto del guion: LC-000017, la correa 6PK1200, con Expoyer F000KR9838, Autocor 448V483, Fazio DEXPV06PK1200 y ETMAN 6PK1200.
> - Suites ya válidas: pila C sobre 45141b2 (909/909) y pila B sobre 7e6baa2 (897/897), si sus puntas no cambiaron.
>
> Seguí la cola del 30/11 desde donde quedó: #214 (3 mutaciones) → verificadores de #213, #209, #215 y #208 → #212 (054b) completo → #216 (027) → 058 sobre el 15. Cada NO APTO lo arreglás vos y re-verificás solo el arreglo, hasta 3 rondas. Nunca dos suites ni dos verificadores a la vez.
>
> Para que no se vuelva a cortar: graphify antes de abrir archivos, salidas largas filtradas (grep/tail), y no vuelvas a leer lo que ya está en la bitácora.
>
> Primero pasame en 5 líneas en qué estado encontraste todo, y seguí sin esperarme. Al final, un solo mensaje con la lista de merges en orden (cada PR con su APTO y su suite) y el guion para Sergio. Bitácora y ESTADO antes de cada push. No mergees nada.

**Plan:**
1. Verificador del #209 (el del 30/11 quedó cortado, no cuenta), después #215.
2. `auditor-persistencia` del #213.
3. `fix/comparador-retirados`: rojo, filtro, verde, PR.
4. #212: verificadores de #210, #211 y #212.
5. #216: HTTP contra PostgreSQL, suite y verificadores.
6. 058: suite de la 058c, PR de 058a/b/c y verificadores.
7. Mensaje final.

**Estado:** terminada
- Retomado. `develop` en `7d908f2`, ninguna rama de la cola le debe commits. #207 y #208 ya mergeados (el verificador del #208 no aplica). Sin worktrees extra.

## 01/12/2026 · aviso por PR listo, en vez de lista al final

**Instrucción recibida (verbatim):**
> No esperes al final para la lista de merges: cada vez que un PR quede en APTO y el de abajo de su pila ya esté en develop, avisame en una línea «#NNN listo para mergear» y seguí trabajando. Yo lo mergeo en el momento. Cuando yo mergee, traé develop a las ramas que siguen (merge, sin rebase); si eso cambia la punta de una pila, no relances la suite por eso: la suite final de cada PR es la del último commit antes del merge.

**Plan:** 1. Al quedar un PR con sus verificadores APTO y su base en develop, aviso «#NNN listo para mergear». 2. Tras cada merge de Santi: `git merge origin/develop` en las ramas que siguen, sin relanzar suites. 3. Sigue la cola del bloque anterior.

**Estado:** terminada
- Por ahora ninguno listo: #213 tiene `verificador-tdd` APTO pero le falta el `auditor-persistencia` (toca backend).
- **verificador-tdd #209: NO APTO, ronda 1.** Sobrevive M14: `FacturaCompraRepositorio.cs:220` (rama `else` de `CambiaCosto`) escribiendo `UltimoProveedorId = null`. Caso alcanzable: costo cambiado a mano después de la factura y registro anterior válido de otro proveedor. Suite completa sobre `c96bcaa`: 901/906, 5 fallos por timeout de base saturada (fuera del diff, pasan filtrados 6/6); no cuenta como verde. Arreglo: test PostgreSQL F1 de P1, F2 de P2, costo a mano, anular F2 → `UltimoProveedorId == P1`.
- **#209 arreglo ronda 1:** `63046ce` (solo test) mata M14: con la mutación «Con error: 1, Superado: 3, Total: 4» (Expected 1, Actual null); sin ella 4/4. Suite completa sobre `63046ce`: `Correctas! - Con error: 0, Superado: 907, Omitido: 0, Total: 907, Duración: 8 m 7 s`. Re-verificación ronda 2 lanzada, alcance `63046ce`.
- **#209 ronda 2 (alcance `63046ce`): verificador-tdd APTO.** M14 muere (Expected 1, Actual null en `CostoPrevioPostgreSqlTests.cs:155`) y el test es verde sin ella. `auditor-persistencia` del #209 lanzado.
- **#209 auditor-persistencia: APTO.** Observaciones no bloqueantes, anotadas como deuda C7-07 en el ESTADO: costo previo leído sin bloqueo (dos facturas simultáneas del mismo artículo) y anulación que lee y escribe el costo en dos sentencias. 3 esquemas `pr110_test_*` huérfanos en lacentral_test, de corridas viejas: no los borro. **#209 avisado como listo para mergear.**
- **#213:** la suite C (`45141b2`) no es ancestro de su punta, así que corrí la completa sobre `4f225a7`: `Correctas! - Con error: 0, Superado: 910, Omitido: 0, Total: 910, Duración: 8 m 39 s`. `auditor-persistencia` del #213 lanzado.
- **#213 auditor-persistencia: APTO.** No bloqueantes: desempate por Id en la última corrida y `btrim` solo de espacios en el JOIN. **#213 avisado como listo para mergear.** #214 es solo frontend (auditor no aplica); queda listo cuando el #213 esté en develop.
- **#215 verificador-tdd: APTO** (alcance d25cb96, 88801e2, df6c8d7, bfbaa36). 14 mutaciones, todas muertas. Suite backend 897/897 sobre `7e6baa2`; frontend «TOTAL: 416 SUCCESS» sobre `7e6baa2`. `auditor-persistencia` del #215 lanzado.
- **#215 auditor-persistencia: APTO.** Queda listo cuando el #209 esté en develop. Sigue la pila A: suite sobre la punta del #210 (`89782a3`), que no tiene una propia.
- **#210:** suite completa sobre `89782a3`: `Correctas! - Con error: 0, Superado: 915, Omitido: 0, Total: 915, Duración: 7 m 57 s`. `verificador-tdd` del #210 lanzado.
- **#210 verificador-tdd: NO APTO, ronda 1.** Sobreviven M8 (`BuscarCandidatosUseCase.cs:51` `&&`→`||` en el mensaje), M15 (sin `translate` de acentos del lado del catálogo), M16 (sin `codigo_barras` en el IN de exactas), M17 (sin `similarity` sobre `numero_original`), M20 (sin `[Authorize]` en `CatalogoController`). Frontend sobre `89782a3`: 425/425. Arreglo: tests que los maten.
- **#210 arreglo ronda 1:** `3da9e89` (solo tests). Cada mutación da rojo: M8 2 fallos, M15/M16/M17 1 cada una (aserciones distintas del test nuevo de CA2), M20 1 (`SinSesion_Es401`); sin mutaciones 23/23. Suite completa sobre `3da9e89`: `Correctas! - Con error: 0, Superado: 919, Omitido: 0, Total: 919, Duración: 8 m 41 s`. Ronda 2 lanzada, alcance `3da9e89`.
- **#210 ronda 2 (alcance `3da9e89`): verificador-tdd APTO.** Las 5 mueren por aserción (líneas 103, 258, 259, 260 y 270). Son tests de caracterización: en el PR van como excepción verificada por mutación, no como rojo. `auditor-persistencia` del #210 lanzado.
- **#210 auditor-persistencia: APTO. #210 avisado como listo para mergear.**
- **#211:** merge del #210 (`3da9e89`) en su rama → `98b1efd`, pusheado. Suites sobre `98b1efd`: backend `Correctas! - Con error: 0, Superado: 938, Omitido: 0, Total: 938, Duración: 8 m 25 s`; frontend `TOTAL: 429 SUCCESS`. `verificador-tdd` del #211 lanzado.
- **#211 verificador-tdd: NO APTO, ronda 1.** Sobreviven en `CatalogoVinculacionRepositorio.cs`: :43 sin `ON CONFLICT ... DO NOTHING` (carrera CA6 solo con Moq), :34 sin `ProveedorId` en el Where (mismo código en dos proveedores, D2), :21 `p.activo` → `true` (proveedor de baja solo con Moq). Arreglo: pruebas PostgreSQL sobre el repositorio y HTTP del proveedor de baja.
- **#211 arreglo ronda 1:** `fde4dcf` (solo tests): carrera CA6 contra la base en el repositorio, D2 (mismo código en otro proveedor) y CA9 (proveedor de baja) por HTTP. Cada mutación da rojo por aserción; sin ellas 10/10. Suite completa sobre `fde4dcf`: `Correctas! - Con error: 0, Superado: 941, Omitido: 0, Total: 941, Duración: 8 m 17 s`. Ronda 2 lanzada, alcance `fde4dcf`.
- **#211 ronda 2 (alcance `fde4dcf`): verificador-tdd APTO.** Las 3 mueren por aserción (:234, :198 y :214). `auditor-persistencia` del #211 lanzado.
- **#211 auditor-persistencia: APTO.** Listo cuando el #210 esté en develop. Sigue el #212: merge del #211 y suites.
- **#212:** merge del #211 (`fde4dcf`) → `d046d11`, pusheado. Suites sobre `d046d11`: backend `Correctas! - Con error: 0, Superado: 970, Omitido: 0, Total: 970, Duración: 8 m 45 s`; frontend `TOTAL: 435 SUCCESS`. `verificador-tdd` del #212 lanzado.
- **#212 verificador-tdd: NO APTO, ronda 1.** Sobrevive M9: `CatalogoVinculacionRepositorio.cs:56` `f.proveedor_id = @proveedor` → `true` (una factura de otro proveedor con el mismo código haría retirar en vez de borrar, D2). Rojo de `10fa515` por stub (no declarado). Arreglo: test PostgreSQL con factura de otro proveedor.
- **#212 arreglo ronda 1:** `323e32f` (solo test): factura de otro proveedor con el mismo código → desvincular borra. Con M9: `Assert.False() Failure` (1/19); sin M9 19/19. Suite completa sobre `323e32f`: `Correctas! - Con error: 0, Superado: 971, Omitido: 0, Total: 971, Duración: 8 m 43 s`. Ronda 2 lanzada, alcance `323e32f`.
- **#212 ronda 2 (alcance `323e32f`): verificador-tdd APTO.** M9 muere por aserción (`:384`). Nit sin arreglar, para no relanzar la suite: el comentario de CA8 quedó encima del test de D2. `auditor-persistencia` del #212 lanzado.
- **#212 auditor-persistencia: APTO.** Cuerpo actualizado y PR fuera de borrador. Listo cuando #210 y #211 estén en develop. Deuda C7-08: carrera en desvincular, ficha que muestra retirados, RetirarCodigoAsync que puede borrar un retirado.
- **`fix/comparador-retirados` → PR #221.** Merge del #212 (`323e32f`) → `c17d008`. Rojo de `b97a330` observado por aserción (aparece `BS-RET`, 1/15). Fix `15a6ed5` (`c.FechaRetiro == null`): 15/15. Suites sobre `15a6ed5`: backend `Correctas! - Con error: 0, Superado: 986, Omitido: 0, Total: 986, Duración: 9 m 13 s`; frontend `TOTAL: 447 SUCCESS`. `verificador-tdd` del #221 lanzado.

## 01/12/2026 · merges de Santi (#209–#213), verificación de develop, #215, #214, #221, 027, 058 y el 17 en la real

**Instrucción recibida (verbatim):**
> Mergeé en develop, con merge commit: #209, #210, #211, #212 y #213. No mergeé el #214 ni el #215.
>
> - En el #213 hubo conflicto en Program.cs (registros del comparador contra los de candidatos de la 053). Lo resolví en GitHub conservando los dos bloques, sin compilar.
> - El #215 tiene conflicto en CostoPrevioPostgreSqlTests, en el EjecutarAsync de la anulación: el #209 trae `factura ?? e.F1` con usuario y clave de la jefa, y el #215 solo el motivo (D-S7-04). No lo resolví.
>
> Ahora:
> 1. Compilá develop y corré filtrado lo del comparador, candidatos, vinculación y desvinculación (053, 054a, 054b, 030), para confirmar que el merge de Program.cs y los demás quedaron bien. Si algo falla, el arreglo va en un PR desde develop.
> 2. #215: merge de origin/develop en feature/195-anulacion-un-admin (sin rebase). Dejá `factura ?? e.F1` con el request solo con el motivo, anulando con la sesión del ADMINISTRADOR, y sacá lo que quede sin usar. Compilá, corré filtrado CostoPrevioPostgreSqlTests y AnularFacturaCompraPostgreSqlTests, pusheá y retargeteá el #215 a develop si todavía apunta a feature/028-costo-previo. Avisame «#215 listo para mergear».
> 3. #214: traé develop, terminá la re-verificación del arreglo de su NO APTO y avisame «#214 listo para mergear».
> 4. fix/comparador-retirados: traé develop (ya tiene el #212 y el #213) y abrí su PR cuando estén sus suites.
> 5. Seguí con la 027 (#216) y la 058.
> 6. El #212 ya está en develop: pasame el bloque fish para aplicar el 17 en lacentral (la real), con backup antes.
>
> Registrá los merges en el ESTADO y la bitácora. No mergees nada.

**Plan:**
1. Esperar el verificador del #221 (no correr la base en paralelo). Compilar `origin/develop`, filtrado Comparador|Candidatos|Vinculacion.
2. #215: merge de develop, resolver CostoPrevioPostgreSqlTests a sesión de ADMINISTRADOR + motivo, filtrado, push, retarget.
3. #214: merge de develop; su re-verificación ya dio APTO (ronda 2, `3ba3279`), solo falta confirmar que nada cambió.
4. #221 (ya abierto): merge de develop, suites si cambia el código.
5. #216 y 058.
6. Bloque fish del 17 en la real.

**Estado:** terminada
- Merges de Santi en develop (01/12): #209, #210, #211, #212 y #213. El #213 con conflicto en `Program.cs` resuelto en GitHub sin compilar. #214 y #215 sin mergear. El #221 ya estaba abierto (antes de esta instrucción), con suites 986/986 y 447/447 sobre `15a6ed5`.
- **HALLAZGO:** #211 y #212 figuran MERGED, pero en sus bases apiladas (`feature/126-candidatos-vinculacion` ← #211, `2a6d82a`; `feature/127-vincular` ← #212, `3ca2e53`), no en develop. `fde4dcf` y `323e32f` no son ancestros de `origin/develop` (`97b7ed8`). Develop no tiene la 054a, la 054b ni el re-scaffold del 17. Avisado a Santi. Plan: merge de develop en `feature/127-vincular` y PR `feature/127-vincular → develop`. El bloque del 17 en la real espera a ese merge.
- **`feature/127-vincular`:** merge de develop → `6b8886f`. Conflicto en `FacturaCompraRepositorio.cs`: la copia del proveedor (054b) y el costo previo (#209). Van los dos. Compila. Sin push todavía: falta la suite.
- **#215:** merge de develop → `1846538`. `CostoPrevioPostgreSqlTests` anula con la sesión del ADMINISTRADOR, con `factura ?? e.F1` y solo el motivo. Saqué `ClaveJefa` del archivo. Compila. Faltan las pruebas filtradas, que esperan a que la base quede libre.
- **#214:** merge de develop → `6a233f6`. Conflictos en `modulos.ts`, `api.ts`, `app.spec.ts` y `acceso.spec.ts` contra la 053: quedaron los dos módulos. Frontend `TOTAL: 437 SUCCESS`. Lo pusheé y lo retargeteé a develop. Con la ronda 2 APTO de antes, **lo avisé como listo para mergear**.
- **#221:** `verificador-tdd` APTO (alcance `b97a330`, `15a6ed5`; 8 mutaciones muertas).
- **Develop compilado y filtrado:** `97b7ed8` compila. El filtro Comparador|Candidatos|Vincul|Desvincul da `Correctas! - Con error: 0, Superado: 39, Total: 39`. El merge de `Program.cs` del #213 quedó bien. La 054a y la 054b no están en develop (ver arriba).
- **#215:** filtrado `CostoPrevioPostgreSqlTests` + `AnularFacturaCompraPostgreSqlTests` sobre `1846538`: `Correctas! - Con error: 0, Superado: 16, Total: 16`. Pusheado y retargeteado a develop. **Avisado como listo para mergear.**
- **PR #222, `feature/127-vincular → develop`:** lleva la 054a y la 054b a develop. Suites sobre `6b8886f`: backend `Correctas! - Con error: 0, Superado: 996, Omitido: 0, Total: 996, Duración: 8 m 43 s`; frontend `TOTAL: 435 SUCCESS`. Sus verificadores son los del #211 y el #212 (APTO). Este PR solo agrega la resolución del conflicto, que junta dos bloques. **Avisado como listo para mergear.**
- **#221:** merge de develop → `4d158e9`. En `Program.cs` dejé HEAD, porque el comparador ya venía registrado. `FacturaCompraRepositorio` quedó como en `6b8886f`. Suites sobre `4d158e9`: backend `Correctas! - Con error: 0, Superado: 997, Omitido: 0, Total: 997, Duración: 9 m 12 s`; frontend `TOTAL: 447 SUCCESS`. `auditor-persistencia` lanzado.
- **Bloque fish del 17 en la real:** en el ESTADO, en «PRÓXIMA SESIÓN». Se corre después de mergear el #222, porque lee el script de `origin/develop`.
- **#221 auditor-persistencia: APTO.** Listo cuando el #222 y el #214 estén en develop.
- **#216 (027):** merge de develop → `9a75f81`, sin conflictos. Filtrado CorregirDestino contra PostgreSQL: 34/34 (antes «falta correr»). Suites sobre `9a75f81`: backend `Correctas! - Con error: 0, Superado: 983, Omitido: 0, Total: 983, Duración: 8 m 41 s`; frontend `TOTAL: 432 SUCCESS`. Pusheado. `verificador-tdd` del #216 lanzado.
- **Suite de la pila C sobre `29f6bc1`** (contiene los arreglos de #213 y #214): `Correctas! - Con error: 0, Superado: 910, Omitido: 0, Total: 910, Duración: 7 m 40 s`. Frontend sobre `3ba3279`, el mismo frontend: 432/432.
- **058a** en `feature/194-alicuotas-iva`, con el script 15:
  - **Primer par:** `99f58e7` rojo (15 unitarias y 4 contra PostgreSQL, todas por aserción) y `3c819f1` verde.
  - **Segundo par:** `a3bf591` rojo y `24f0bc7` verde. Totales de la factura registrada, `GET /api/facturas-compra/{id}/totales`.
  - Dos fallas que corregí en la producción:
    - la ficha HTTP usa su propio DTO;
    - la configuración se leía antes de que el host la armara, y ahora se lee al resolver el servicio.
  - `f4c4414`: merge del #217.
  - **Suite completa sobre `f4c4414`:** `Correctas! - Con error: 0, Superado: 929, Omitido: 0, Total: 929, Duración: 8 m 23 s`.
- **058b** en `feature/194-alicuotas-nc`, sobre la 058a: `dc57311` rojo (7 unitarias y 3 contra PostgreSQL, todas por aserción).
- **#216 verificador-tdd: NO APTO, ronda 1.** Sobreviven tres mutaciones: la comparación de los descuentos 2, 3 y 4 al juntar líneas; `resta == 0 || suma == 0`, el stock que no entra; y `lineas != 2`.
- **#216, arreglo de la ronda 1:**
  - `b536eed` (tests): los casos de los descuentos y el del stock en el máximo de la sucursal nueva.
  - `86211b0` (test): dos correcciones a la vez mueven el stock una sola vez. Si se leen las líneas antes del bloqueo, da rojo las 3 veces (409).
  - `8275351`: borra la guarda `lineas != 2`, inalcanzable por el bloqueo de la factura (D-S6-22).
  - Cada mutación da rojo por aserción.
  - Suite completa sobre `8275351`: `Correctas! - Con error: 0, Superado: 988, Omitido: 0, Total: 988, Duración: 8 m 37 s`.
  - Ronda 2 lanzada.
- **058:** merge de develop en `feature/194-script-15` (`14af779`) y en la 058a (`e6d0434`); 058a → 058b (`8bec276`); 058b → 058c (`e637dd8`). El único conflicto fue en esta bitácora, y quedaron las dos versiones. Las tres compilan. Pusheadas. Faltan sus suites y sus PR.
- **#216, ronda 2 (alcance b536eed..8275351): APTO.** Fuera de alcance sobrevivió M6: la mitad `resta == 0`, que se alcanza con el stock de origen cerca de −1e9 (CA-006 permite negativos). La arreglo igual, como si fuera parte de la ronda 1. `fb7ceda` (test): con M6, 1/14 por aserción (esperaba BadRequest, vino NoContent). Suite sobre `fb7ceda`: `Correctas! - Con error: 0, Superado: 989, Omitido: 0, Total: 989, Duración: 8 m 35 s`. Ronda 3 lanzada, con alcance `fb7ceda`.
- **#216, ronda 3 (alcance `fb7ceda`): verificador-tdd APTO.** M6 muere por aserción en la línea 226. `auditor-persistencia` del #216 lanzado.
- **#216 auditor-persistencia: NO APTO.** Al juntar dos líneas grandes, la cantidad sumada no entra en `cantidad NUMERIC(12,3)`: 22003 y la API devuelve 500. Arreglo: `d062fd2` (test, rojo: 500 en lugar de 400) y `59c2312` (validación en `Planificar`). Filtrado 41/41. Suite sobre `59c2312`: `Correctas! - Con error: 0, Superado: 990, Omitido: 0, Total: 990, Duración: 8 m 31 s`. Pusheado. Verificador lanzado sobre esos dos commits; el auditor se re-verifica después. Riesgo anotado para la 058: `MismasCondiciones` tiene que comparar `alicuota_iva` cuando la 027 y la 058 se junten.
- 02/12 · 058a: suite completa sobre `e6d0434`: `Correctas! - Con error: 0, Superado: 977, Omitido: 0, Total: 977, Duración: 8 m 39 s`. PR #223 → develop (trae el #217). Lanzo verificador-tdd acotado a los commits propios de la 058a.
- 02/12 · Verificador #223 ronda 1: NO APTO, sobrevivieron S1 (CHECK del script: el esquema aislado ya trae el 15), M11 (sin [Authorize] en IvaController), M15 y M16 (percepciones municipal y ganancias). `b1b81c7`: tests; cada mutación, más las variantes de S1 en fcd y nccd, da rojo; Script15|ConsultarTotales|AlicuotasIvaApi 17/17 contra producción. `69fc7a0`: refactor de no bloqueantes (summary de Calculo, 21m → AlicuotasIva.General), AlicuotasIvaApi|FacturasCompraApi 30/30. Suite completa en curso.
- 02/12 · Suite completa sobre `69fc7a0`: `Correctas! - Con error: 0, Superado: 977, Omitido: 0, Total: 977, Duración: 8 m 44 s`. Verificador ronda 2 acotado a `b1b81c7..69fc7a0`.
- 02/12 · Verificador #223 ronda 2: NO APTO. S1, M11, M15 y M16 mueren, pero sobrevivió M17 (`?? General` → `?? 0m` en ObtenerParaTotalesAsync). Es alcanzable: la columna admite NULL y se lee al 21 % (D-S7-29). Test `CA004_UnaLineaSinAlicuotaEnLaBase_SeLeeAl21`, rojo contra M17 (1 fallo), AlicuotasIvaApi 6/6 en verde; de paso, sin los warnings CS8604. Commit `02d92f6`. Suite completa en curso.
- 02/12 · Suite completa sobre `02d92f6`: `Correctas! - Con error: 0, Superado: 978, Omitido: 0, Total: 978, Duración: 8 m 38 s`. Verificador ronda 3 acotado a `02d92f6`.
- 02/12 · #223: auditor APTO, sin bloqueantes (observaciones como deuda en ESTADO). `c7a9a99` (#217) ya está en develop, así que el #223 no depende de nada pendiente. Cuerpo y ESTADO actualizados. **#223 listo para mergear.** Sigue la suite de la 058b.
- 02/12 · 058b: merge de la 058a con los arreglos (`7528b27`, sin conflictos). Suite completa: `Correctas! - Con error: 0, Superado: 988, Omitido: 0, Total: 988, Duración: 8 m 35 s`. PR sobre la 058a (#223).
- 02/12 · Verificador #224 ronda 1: NO APTO, sobrevivieron M3 (ajuste del último centavo), M4 (sin costo, todo al 21), M6 (la alícuota de la factura más reciente), M7 (línea sin alícuota → 21) y M15 (alícuotas de la configuración en el PDF). Test `b635603`: cada una da rojo (1 fallo); en verde, RegistrarNotaCredito|InterpretarNotaCreditoPdf 64/64 y NotaCreditoAlicuotasApi 4/4. Suite completa en curso.
- 02/12 · Suite completa sobre `b635603`: `Correctas! - Con error: 0, Superado: 992, Omitido: 0, Total: 992, Duración: 8 m 38 s`. Verificador ronda 2 acotado a `b635603`.
- 02/12 · #224: verificador ronda 2 APTO; auditor APTO, sin bloqueantes (cierra la O2 del #223). Pregunta para el equipo, en el cuerpo del PR: «la factura más reciente» hoy es la de id mayor, no la de fecha de emisión. Listo cuando el #223 esté en develop. Sigue la 058c.
- 02/12 · 058c: merge de la 058b (`269d8cc`; la bitácora chocaba y se quedaron los dos lados). Backend `Correctas! - Con error: 0, Superado: 992, Omitido: 0, Total: 992, Duración: 8 m 43 s`; frontend `TOTAL: 436 SUCCESS` (Chromium). PR sobre la 058b (#224); auditor no aplica, porque solo toca frontend.
- 02/12 · Verificador #225 ronda 1 (retomado después del límite de uso; el worktree estaba limpio): NO APTO. Sobrevivieron M13 (la ficha proponía 21 en vez de la del artículo), M17 (el error de la lista de alícuotas), M6 (la línea resuelta después no quedaba para revisar) y M8 (una alícuota no configurada se perdía del desplegable). `fabc340`: specs; cada mutación da 1 FAILED. Frontend completo sobre `fabc340`: `TOTAL: 438 SUCCESS`. El backend no cambió desde `269d8cc` (992/992). Verificador ronda 2 acotado a `fabc340`.
- 02/12 · Verificador #225 ronda 2: APTO en `fabc340`, pero quedó viva fuera de alcance la mutación de `errorAlicuota.set(null)` en cambiarAlicuota (código del PR, alcanzable). Spec extendido: al reintentar se va el error; rojo contra la mutación (1 FAILED), articulos 27/27. Commit `b46d886`. Frontend completo: `TOTAL: 438 SUCCESS`. Verificador ronda 3 acotado a `b46d886`.
- 02/12 · #225: verificador ronda 3 APTO (`b46d886`). Cuerpo del PR y ESTADO actualizados. La pila de la 058 está completa y APTO: #223 → #224 → #225.
- 02/12 · Cierre de los tres bloques del 01/12. La cola del 30/11 está terminada.
  - Quedan abiertos:
    - mergear, en el orden del mensaje final: #222, #214, #221, #215, #216, #223, #224 y #225;
    - el #217 se cierra o se mergea: su código ya está en develop;
    - aplicar los scripts 15 y 17 en `lacentral` (la base real) con backup, ANTES de desplegar;
    - borrar 3 esquemas `pr110_test_*` huérfanos de `lacentral_test`;
    - el GRANT de `nota_credito_compra_detalle` en `lacentral_demo`;
    - la pregunta de la «factura más reciente» del #224;
    - recorrer el guion de Sergio en `lacentral_demo`.
  - Deuda: C7-07, C7-08, la validación de `Iva:Alicuotas` y el alta de artículo con la alícuota en NULL.

## 02/12/2026 · revisar los PR de Javi (#218, #219, #220), choques y orden de merge

**Instrucción recibida (verbatim):**
> Estado: mergeé #214 y #215. Javi tiene que aprobar #222, #221, #216 y #223 (y después #224 y #225). El #217 lo cierro.
>
> Revisá los tres PR de Javi y decime si los apruebo:
> - #218 (docs, DoD 10 de #204 y #205)
> - #219 (rediseño «Mostrador», tema claro y oscuro)
> - #220 (029, lector de la factura A de Fazio)
> Para cada uno: leé el diff, compilá y corré filtrado solo lo que toca (frontend solo si toca frontend), sin suite completa. Dejá la review en GitHub (aprobación u observaciones concretas). Decime con qué PR míos chocan (#219 contra #221 y #225, y #220 contra #224, sobre todo) y en qué orden conviene mergear todo junto para tener menos conflictos. Si alguno de los míos tiene que adaptarse después de un merge de Javi, hacelo en tu rama. No mergees nada.

**Plan:**
1. Fetch; traer develop (#214, #215) a las ramas que siguen, sin relanzar suites.
2. Para #218, #219 y #220: leer el diff, compilar y correr filtrado lo que toca, y dejar la review en GitHub.
3. Choques: merge de prueba de cada PR de Javi contra los míos (#219 con #221 y #225, #220 con #224, más el resto).
4. Orden de merge recomendado; adaptar mis ramas si hace falta.
5. Registrar en bitácora y ESTADO. No mergear.

**Estado:** terminada
- 02/12 · develop (#214, #215) llevado a mis ramas, sin relanzar suites:
  - #222 `5252c5e`.
  - #221 `a7f380a`: en `api.ts` quedó lo nuestro (`retirado` y `Desvinculacion`); `tsc` limpio.
  - #216 `9e9852a`: conflicto de comentario en `compras-registradas.ts` (028 D-S7-04 + 027); FE compras-registradas 28/28; CorregirDestino|AnularFacturaCompra|CostoPrevio 76/76.
  - #223 `f954d76`, #224 `5a50ded`, #225 `007469d`: compila backend y `tsc`.
  - Todo pusheado.
- 02/12 · Reviews en GitHub:
  - **#218 APROBADO**: solo docs, de solo agregar.
  - **#220 APROBADO**:
    - HEAD `4e6b6f5`: compila; PDF 132/132.
    - #224 + #220 en un worktree: compila, 135/135.
    - Observación: con la 058, la columna IVA de Fazio A tiene que dar la alícuota de la línea. Lo adapto yo en la 058b después de su merge.
  - **#219 CAMBIOS PEDIDOS**:
    - develop + #219 (`ae78d37`): 1 FAILED de 458, porque `vinculacion` y `comparador` (del #214) no tienen `icono`.
    - Observaciones: presupuesto 507 contra 500 kB; specs sin rojo previo.
- 02/12 · Choques:
  - #219 × #225: 5 bloques, en `articulos.ts`, `compras-registradas.ts` (2) y `factura-compra.ts` (2).
  - #219 × #216: 1 bloque, en `compras-registradas.ts`.
  - #219 × #221 y #219 × #222: limpio.
  - #220 × #224: solo docs en texto; la columna IVA queda para adaptar.
  - Todos contra todos: la bitácora y el ESTADO.
- 02/12 · Orden recomendado: #218 → #222 → #221 → #220 → #219 (con los íconos) → #216 → #223 → #224 → #225. Después de cada merge de Javi adapto mis ramas: el 027 y la 058c al #219, la 058b al #220.
- 02/12 · Tarea terminada. Abierto: Javi arregla el #219 (íconos); adaptar el 027 y la 058c al #219, y la 058b al #220, cuando entren. Ninguna suite completa en esta tarea, como se pidió.

## 02/12/2026 · cerrar en código lo que queda del Sprint 7

**Instrucción recibida (verbatim):**
> Cerrá en código todo lo que queda del Sprint 7 sin esperarme. No esperes a que yo mergee para empezar: prepará cada cosa ahora sobre las ramas de las que depende (con merge local de lo que haga falta, sin rebase) y, cuando entre su base a develop, traé develop y retargeteá.
>
> 1. 058 · la devolución toma la alícuota de la línea de la factura sobre la que se hace la nota de crédito (Sergio: «el mismo IVA que tenía en la factura»). Si la nota no referencia factura, la de fecha de emisión más reciente. Rama sobre la 058b (#224). Registrá la decisión con fecha.
> 2. 027 + 058 · corregir el destino no junta en una línea artículos con alícuotas distintas. Rama sobre la 058c (#225) con la 027 (#216) mergeada.
> 3. 029 + 058 · la factura A de Fazio toma la alícuota de la columna IVA de cada línea del PDF. Rama sobre la 058b con el #220 de Javi mergeado.
> 4. #219 · cuando Javi agregue los íconos, adaptá el #216 y el #225 a su diseño. Mientras tanto, dejá preparada la adaptación contra la rama del #219 tal como está.
> 5. Permiso de la demo: fijate con qué usuario se conecta la app contra lacentral_demo. Si no puede leer nota_credito_compra_detalle, pasame el GRANT exacto, solo para la demo y lo mínimo.
>
> Para cada uno: TDD (rojo por la razón correcta, después verde), unitarias y PostgreSQL filtradas mientras trabajás, una suite sobre la punta antes de pasarlo a listo y verificadores acotados a sus commits. Cada NO APTO lo arreglás vos, hasta 3 rondas. Nunca dos suites ni dos verificadores a la vez.
>
> Avisame «#NNN listo para mergear» de a uno, cuando su base ya esté en develop. Cuando yo te diga que está todo mergeado, corré una sola suite completa sobre develop (backend y frontend) y pasame el número.
>
> Al final, un solo mensaje con:
> - qué quedó y en qué PR;
> - el guion para Sergio actualizado;
> - qué tengo que aplicar en la real y cuándo.
> Bitácora y ESTADO antes de cada push. No mergees nada.

**Plan:**
1. Rama `feature/194-alicuota-devolucion` sobre la 058b: alícuota de la línea de la factura referenciada (si hay varias, la de emisión más reciente); sin factura, la de emisión más reciente del proveedor. Decisión con fecha.
2. Rama `feature/034-058-alicuota-junta` sobre la 058c + 027: `MismasCondiciones` compara la alícuota.
3. Rama `feature/194-fazio-a-alicuota` sobre la 058b + #220: la columna IVA de la línea da la alícuota.
4. Ramas de adaptación al #219 del 027 y de la 058c, preparadas contra la rama del #219 actual.
5. Usuario de la app contra `lacentral_demo` y GRANT mínimo, si falta.
6. Para cada uno: TDD, filtradas, suite sobre la punta, verificadores, PR. Avisos de listo. Suite final de develop cuando Santi avise.

**Estado:** en curso

## 27/11/2026 · rama descartable para el recorrido de DoD 10 (#204 y #205)

**Instrucción recibida (verbatim):**
> Lo del #205 está bien, y E2 vio algo que yo había pasado por alto. El no bloqueante de las respuestas en orden inverso sí lo introduce este PR, porque en `develop` el Enter del proveedor solo listaba. El cuerpo lo declara sin decir que no lo introduce, que es lo correcto. Es raro en la práctica (dos búsquedas que respondan al revés) y está declarado, así que lo acepto.
> Una precisión sobre la última línea del reporte, que dice que si aparece un conflicto lo resuelve y pushea sin preguntar. Eso está bien para el conflicto previsto en `docs/sprint07/ESTADO.md`, conservando ambos bloques. Si el conflicto es en cualquier otro archivo, o si el resultado no es obvio, E2 tiene que parar y preguntar. Con #204 y #205 abiertos al mismo tiempo, el más probable de ese conflicto es ESTADO.md y nada más.
> Siguiente bloque, tuyo: la rama descartable para el recorrido. Es lo que cierra el punto 10 de la Definición de Terminado para los dos PRs. Hay que correr el código de ambos a la vez, y para eso se arma una rama local que nunca se pushea. Desde la carpeta principal, con el árbol limpio (solo `.codex/` y `AGENTS.md` sin versionar):
>
> ```bash
> git fetch --all --prune
> git checkout -b prueba/recorrido-204-205 origin/develop
> git merge origin/fix/proveedor-razon-social-exacta
> git merge origin/fix/enter-codigo-exacto
> ```
>
> El segundo merge va a chocar en `docs/sprint07/ESTADO.md`. En esta rama no importa cuál versión quede, porque es descartable:
>
> ```bash
> git checkout --ours docs/sprint07/ESTADO.md
> git add docs/sprint07/ESTADO.md
> git commit --no-edit
> git status
> git log --oneline -3
> ```
>
> Si hay conflicto en cualquier otro archivo, parás y me lo pegás. Esa señal importa, porque nada más debería chocar.
> Pegame el `git status` y el `git log --oneline -3`. El paso siguiente es levantar el backend contra `lacentral_demo` y el frontend desde esa rama, y aplicar el script de demo. Ese script va por DBeaver, conectado a `lacentral_demo` y no a otra base, y lo hacemos juntos.

**Pendiente:** pasar este bloque a la bitácora en una rama real (no se escribió en el repo para dejar el árbol limpio; la rama de prueba es descartable).

## 30/11/2026 10:49 · quitar el upstream, compilar las dos ramas juntas y preparar el entorno

**Instrucción recibida (verbatim):**
> La rama quedó bien armada: `backend/` es el del #204, `frontend/` es el del #205, solo chocó el ESTADO.md, y no hay nada pusheado ni marcadores de conflicto. Lo del `--amend`, la bitácora fuera del repo y la regla de Auto-fix me parecen razonables para una rama descartable. Que la instrucción quede verbatim en el archivo temporal y pase a una rama real al terminar cubre lo que pide el CLAUDE.md.
> Un paso corto para cerrar la puerta que E2 mencionó: la rama sigue a `origin/develop` y no debería.
>
> ```bash
> git branch --unset-upstream
> ```
>
> Siguiente bloque: compilar las dos ramas juntas y levantar el entorno. Esa combinación todavía no se compiló nunca. Desde `backend/`:
>
> ```bash
> dotnet build
> ```
>
> Esperá 0 errores. Si aparece alguno, pegámelo: sería un choque entre #204 y #205 que ninguna rama vio sola, aunque no debería haber ninguno, porque tocan carpetas distintas.
> Después levantás backend y frontend como lo venías haciendo para la demo, pero desde esta rama. Antes de arrancar el backend, confirmá que su cadena de conexión apunta a `lacentral_demo`. El script de demo se protege solo, pero la aplicación no, y en el recorrido vas a escribir filas.
> Si no recordás el comando exacto de la demo (backend en el puerto 5181 contra `lacentral_demo`, y el frontend), pedíselo a E2 sin que lo ejecute:
>
> ```text
> Pasame, sin ejecutarlos, los comandos exactos para levantar desde esta carpeta (rama prueba/recorrido-204-205): el backend contra lacentral_demo en el puerto 5181, y el frontend. Decime también de dónde sale la cadena de conexión y cómo comprobar, antes de arrancar, que apunta a lacentral_demo y no a lacentral.
> ```
>
> Cuando el build dé 0/0 y tengas la demo arriba, pasame la confirmación. El paso siguiente es aplicar el script de Fazio con DBeaver y empezar el recorrido con los PDFs.

- `git branch --unset-upstream` hecho; sin upstream. `dotnet build --no-incremental` sobre `fab2773`: 0 advertencias, 0 errores. `ng build`: exit 0, sin avisos.
- Conexión: `appsettings.json` trae `ConnectionStrings:Postgres` y `Jwt:Key` vacías; sin user-secrets ni `ConnectionStrings__Postgres`. Se pasaron los comandos sin ejecutarlos; no se levantó nada ni se consultó ninguna base.

## 30/11/2026 12:03 · arranque del entorno

**Instrucción recibida (verbatim):**
> Levantalos vos

**Plan:** backend en el 5181 contra `lacentral_demo` (cadena derivada de `LACENTRAL_TEST_PG`, con guarda), frontend en el 4200, comprobar sin escribir filas.
- Arriba: backend `backend-demo` en el 5181 («Backend contra: Database=lacentral_demo») y frontend `frontend-demo` en el 4200. `/` 200; `/api/proveedores` sin sesión 401, directo y por el proxy. No se inició sesión ni se escribió nada. Se creó `.claude/launch.json` (sin versionar, sin claves): borrarlo al bajar el entorno.

## 30/11/2026 12:21 · script de Fazio con DBeaver

**Instrucción recibida (verbatim):**
> Sí, vamos

**Plan:** guiar a Javi: comprobar la base, foto previa, ejecutar el script entero y foto posterior. Lo ejecuta Javi; este asistente no escribe en la base.

- El primer editor estaba en `lacentral_test` (solo `select current_database()`). Javi creó en DBeaver la conexión `lacentral_demo`: primero quedó mal el usuario y después el campo Database.
- Foto previa (pegada por Javi): 00035, 00037, DEMO-06 y DEMO-07 activos, ninguno con `cuit_simulado`; solo 00037 con CUIT. Coincide con la lectura del 26/11.
- Javi ejecutó `marcar_en_negro_demo.sql` desde DBeaver. Foto posterior: solo DEMO-07 pasó a `cuit_simulado = true`. El mensaje «TODO OK» no se pegó.

## 30/11/2026 22:26 · volver a levantar la demo

**Instrucción recibida (verbatim):**
> Sí, levantala

**Plan:** 1. levantar backend-demo y frontend-demo; 2. comprobar sin escribir filas; 3. preparar los pasos del recorrido.

- 30/11 22:27: backend-demo (Backend contra: Database=lacentral_demo) y frontend-demo arriba; /api/proveedores 401 directo y por el proxy, / 200. Los tres PDF del 27/11 siguen en Descargas. Preparados los pasos de la parte 1 (PDF, sin confirmar ninguna factura).

**BLOQUEADO EN:** que Javi inicie sesión y cargue los tres PDF.

## 30/11/2026 22:38 · resultado de la parte 1 (PDF)

**Instrucción recibida (verbatim):**
> anda bien

- Reporte de Javi, sin detalle por PDF. Falta que confirme que los tres salieron como se esperaba (incluido «Es este») antes de darlo por registrado.
- Plan: pasarle los pasos de la parte 2 (Enter, #205).

## 30/11/2026 22:39 · parte 1 confirmada (#204)

**Instrucción recibida (verbatim):**
> Sí, los tres

Reporte de Javi (el asistente no vio la pantalla): los tres PDF salieron como en la tabla, contra lacentral_demo, sobre prueba/recorrido-204-205 (fab2773). Se pidió no confirmar ninguna factura.
1. Presupuesto_49108.pdf: Fazio (demo) DEMO-07 con Revisar; Es este lo quita; tipo B, 2 líneas, número para revisar.
2. 10713-VT-FA0137-26150.pdf: tipo A, sin proveedor, 1 línea, descuento 4 para revisar.
3. Factura_A000100099753.pdf: error, formato no reconocido.

**BLOQUEADO EN:** resultados de la parte 2 (Enter, #205), de Javi.

## 01/12/2026 09:28 · registro y cierre del recorrido de DoD 10 (#204 y #205)

**Instrucción recibida (verbatim):**
> OK de Javi para cerrar el recorrido, todo en este pedido. Javi se va a las 10:30 y no vuelve a contestar antes, así que no preguntes salvo por lo que se indica abajo.
>
> 1. Salí de prueba/recorrido-204-205 y cambiá de rama en la carpeta principal. NO borres la rama de prueba.
> 2. En cada rama (fix/proveedor-razon-social-exacta y fix/enter-codigo-exacto): git fetch --all --prune y git log --oneline HEAD..origin/develop. Si develop trae commits: cruzalos con lo que toca la rama; si no se solapan, git merge origin/develop; si solo chocan en docs/sprint07/ESTADO.md, conservá ambos bloques y seguí; ante cualquier otro conflicto, parás en esa rama y me lo pegás.
> 3. Commits de docs (bitácora y ESTADO): preparación, script aplicado y parte 1 del recorrido en #204; parte 2 en #205. Qué dice cada uno: lo que Javi reportó (vos no viste la pantalla): #204 con los tres PDF: presupuesto de Fazio asignado a DEMO-07 con «Revisar»; ETMAN sin proveedor (esperado: no hay proveedor con su CUIT en la demo, va en el script de demo aparte); factura A de Fazio sin formato reconocido (el hallazgo ya declarado). Script aplicado en lacentral_demo: solo DEMO-07 queda en negro; la demo es compartida y ahora tiene ese cambio. #205: nota de crédito, compras registradas y notas registradas, todo bien. Lo que Javi no entregó (código de artículo de A6 a A8; si Expoyer mostró facturas o el aviso en A1) va como "no registrado", no lo inventes. Sin CUIT ni nombres de personas. Antes de cada commit, grep de eso.
> 4. Push de esos commits (solo documentación: sin verificadores ni suite) y edición de los dos cuerpos de PR con gh pr edit: el punto 10 de la Definición de Terminado pasa a "recorrido hecho por Javi el 1/12/2026 contra lacentral_demo, reportado, sin captura"; en #204 el script pasa de "sin aplicar" a "aplicado en lacentral_demo"; en "Sin verificar" dejá lo que sigue sin verificar (Firefox y Safari en #205, datos de lacentral y importes contra los PDF en #204, el script de demo aparte con ETMAN y Fazio blanco, que no se hizo). Un comentario en cada PR que nombre el commit nuevo.
> 5. Dejá el árbol limpio y pegame un resumen corto: rama actual, hashes pusheados, git status, y los dos PR con su mergeabilidad.

**Plan:** los pasos 1 a 5 de la instrucción, con el cambio de abajo.

- **Lo que entró y cambia el plan:** #204 y #205 están mergeados en `develop` desde el 27/11 (`1176af0` y `80ede7a`, aprobados). Un commit en esas ramas ya no llega a `develop`. En su lugar: dos commits en `docs/recorrido-dod10-204-205`, local, desde `origin/develop` (`7d908f2`). Sin push, sin PR nuevo y sin comentarios hasta el OK. Los cuerpos de los dos PR sí se editan.
- **Fecha del recorrido:** la instrucción dice 1/12; los registros de arriba lo ubican el 30/11 a la noche (hora local). Se escribe 30/11.
- **ETMAN:** que no haya proveedor con su CUIT en la demo no se consultó; `DEMO-06` no tiene CUIT (foto previa) y la app no asignó ninguno.
- **Base probada:** `fab2773` es el código de #204 (`767fe2d`) y #205 (`950916b`) sobre `develop` `bda2692`. No se repitió sobre el `develop` actual, y la demo ya tenía scripts posteriores a esa base (13 y 16, `b339557`; 17, `62ff2a1`).
- Los bloques del 27/11 y 30/11 de arriba se escribieron fuera del repo, para no ensuciar la rama de prueba, y se copian ahora. La parte 2 está en `docs/sprint06/BITACORA.md`.

**Estado:** terminada

- Commits locales en `docs/recorrido-dod10-204-205`, sin push: `d61d48b` (#204: preparación, script y parte 1) y `77b40b3` (#205: parte 2). Búsqueda de CUIT y del nombre del titular en lo agregado antes de cada uno: 0 coincidencias.
- Cuerpos de #204 y #205 editados con `gh pr edit` y releídos: iguales a lo enviado. Los dos figuran `MERGED` (27/11), `APPROVED`; la mergeabilidad ya no aplica (`UNKNOWN`).
- Sin comentarios en los PR: el commit que nombrarían no está en GitHub.
- Apareció sin versionar `docs/diseno/SPEC-MOSTRADOR-CLAUDE-CODE.md` (01/12 09:28). No es de esta tarea: no se tocó.

**BLOQUEADO EN:** OK de Javi para pushear la rama de docs, abrir el PR contra `develop` y comentar en #204 y #205.

**Instrucción recibida (verbatim), 01/12/2026 09:40:**
> Autorizado: (1) en docs/recorrido-dod10-204-205, antes del push, marcá la bitácora de esta tarea como "Estado: terminada" (reescribiendo solo esa línea) y dejá qué queda abierto: script de demo aparte (ETMAN y Fazio blanco), issue de la factura A de Fazio sin abrir, esquemas huérfanos de lacentral_santi, y la fecha del recorrido (30/11, a confirmar por Javi); (2) git fetch --all --prune y git log --oneline HEAD..origin/develop; si develop trae commits, aplicá la sección 3 del CLAUDE.md; (3) push de la rama y PR contra develop, solo documentación (sin verificadores ni suite; declaralo en el cuerpo), citando #204 y #205 mergeados; cierra con la línea de atribución. NO comentes en #204 ni #205. NO agregues docs/diseno/SPEC-MOSTRADOR-CLAUDE-CODE.md: no es de esta tarea. Antes de pushear: git diff --stat origin/develop...HEAD debe mostrar solo docs/sprint07/ y docs/sprint06/ si corresponde; si ves otra cosa, parás. Sin CUIT ni nombres de personas. Pegame el link del PR y el git status final. No borres la rama de prueba.

- Llegó el OK: push y PR de documentación; sin comentarios en #204 ni en #205.
- `git fetch --all --prune`: `develop` no trae commits que la rama no tenga.
- **Queda abierto:**
  - El script de demo aparte (ETMAN y Fazio blanco): sin hacer.
  - El issue de la factura A de Fazio: sin abrir.
  - Los esquemas huérfanos de `lacentral_santi` en `lacentral_test` (`demo_ensayo_c3` y tres `pr110_test_*`), según los registros anteriores; no se volvió a consultar la base.
  - La fecha del recorrido: 30/11, a confirmar por Javi.
- 02/12 · Entraron #222 y #218. Llevé develop a #221 (`0531a31`), #216 (`a1731c1`), 058a (`8a4b17f`), 058b y 058c. En la bitácora y el ESTADO quedaron los dos lados.
  - **El merge de develop en la 058a no dio conflicto de texto, pero dejó código roto, y lo pusheé antes de compilar.** Los dos lados agregaban un parámetro al final de la misma línea: la alícuota (058) y el código de proveedor (054b, #222).
  - Arreglos:
    - 058a, `7f85f80`: el record, el controlador y el repositorio. RegistrarFacturaCompra|AlicuotasIva|Vinculacion|FacturasCompraApi 173/173.
    - 058c, `1754306`: propiedades repetidas en `factura-compra.ts`. FE factura-compra|articulos|compras-registradas|nota-credito|vinculacion 215/215.
  - El 027 y el #221 compilan, en backend y en `tsc`.
  - Pendiente: al juntar líneas, el 027 pierde el `codigo_proveedor` de la línea de origen (con el #222 en develop). Se arregla en el #216: no se juntan líneas con distinto código, igual que con distinta alícuota (punto 2).
- 02/12 · **#226:** suite sobre `36e2286`: backend 1036/1036, FE 443/443. Ronda 1 del verificador: NO APTO, sobrevivían M2 y M3 (el desempate por Id no tenía test). Test `6a21d14` con dos facturas del mismo día: pasa sin mutación y da rojo con M2 y M3 («Expected: 21 / Actual: 10,50»).
- 02/12 · **#226: verificador APTO (ronda 2), auditor APTO.** Fuera de borrador; espera el #224.
- 02/12 · **#227:** suite sobre `31a2363`: backend 1062/1062, FE 443/443. Ronda 1 del verificador: NO APTO, sobrevivía M12 (ningún test inyectaba otra configuración de alícuotas). Test `8f7346c`, con [21, 10,5, 27] y un PDF al 27,00: pasa sin mutación y da rojo con M12. Comentarios viejos («el PDF no discrimina») corregidos.
- 02/12 · **#227: verificador APTO (ronda 2); el auditor no aplica.** Fuera de borrador; espera el #224 y el #220.
- 02/12 · Avance de «cerrar en código el Sprint 7» (el bloque está en la rama de la 058c; en esta rama van las líneas):
  - **#216 (027) + 054b:** al corregir el destino, no se juntan líneas con distinto código del proveedor (si se juntaran, se perdería uno). Rojo `690df7b` (3 rojos por aserción), verde `2844044`; CorregirDestinoFacturaCompra 47/47. **Suite sobre `2844044`: backend 1039/1039, FE 450/450.**
  - **Punto 1 (D-S7-33)**, `feature/194-alicuota-devolucion` sobre la 058b. Rojo `fa298dc`: tomaba la alícuota de la factura cargada última, no la de emisión más reciente. Verde `bb7d7ff`. NotaCreditoAlicuotas|RegistrarNotaCreditoCompra 59/59. Sin código para la «nota sin factura»: CA-001 la rechaza (`SinFacturas_Invalido`).
  - **Punto 3**, `feature/194-fazio-a-alicuota` sobre la 058b con #220 mergeado (`c024d6b`). Rojo `559f5c8`, verde `3a306ab`; PDF 147/147.
  - **Punto 2**, `feature/034-058-alicuota-junta` sobre la 058c con 027 mergeado (`e626d54`, conflicto en `compras-registradas.ts` resuelto: Totales + Corregir destino + Anular; FE 30/30). Rojo y verde: `b8f5d0d` y `644bf4e`; CorregirDestino 51/51.
  - **Punto 4 (preparado contra el #219 `e6484eb`, sin íconos todavía):**
    - `feature/034-adapta-219` (`d6509db`): 1 conflicto resuelto con `chico`, `peligro-borde` y `sin-seleccion`. FE compras-registradas + app: 63 pasan; 1 falla, el de los íconos del #219.
    - `feature/194-pantallas-adapta-219` (`8749285`): 5 conflictos resueltos; FE articulos|compras-registradas|factura-compra 150/150.
  - **Punto 5:** la app se conecta a `lacentral_demo` con `lacentral_santi` (`LACENTRAL_DEMO_PG`). Consulta de solo lectura: el rol no tiene ningún permiso sobre `nota_credito_compra`, `nota_credito_compra_factura` ni `nota_credito_compra_detalle` (dueño `lacentral`, script 11). Tampoco sobre `proveedor_articulo` ni `scrape_corrida` (script 12), que lee el comparador. GRANT mínimo en el ESTADO.
- 02/12 · **El #223 entró a develop (`b0a570b`, 18:47) con `8a4b17f`, el merge roto: develop no compila** (CS1002 en `RegistrarFacturaCompra.cs`). El arreglo `7f85f80` llegó a la rama después.
  - Abrí el **#229** (`feature/194-alicuotas-iva` → develop), con solo `7f85f80`; filtrado 173/173, la suite va después del verificador del #216.
  - Retargeteé el #224 a develop.
  - Abrí en borrador: #226 (punto 1, base 058b), #227 (punto 3, base 058b + #220) y #228 (punto 2, base 058c + 027).
  - Verificador del #216 lanzado sobre `690df7b`..`2844044`, con la suite de `2844044`.
- 02/12 · **#216:**
  - Ronda 1 del verificador: NO APTO, sobrevivía U5: el destino sin código hacía de comodín.
  - Test `f4180f0`: InlineData("C-1", null). Con U5 aplicada da rojo; sin ella, CorregirDestino 48/48.
  - Develop con el arreglo del #229 (`82c61ca`, docs unidos).
  - Nit de Javi: summary de CorregirDestino sobre su acción.
  - Filtrado CorregirDestino|AlicuotasIva|RegistrarFacturaCompra 173/173.
  - Suite completa: la corrida sobre `f4180f0` se cortó, porque iba a quedar vieja; se corre sobre el HEAD.
- 02/12 · #224 con develop (`5eaf2d1`) y #225 con el #224 (`7fee3ce`). Compilan backend y `tsc`.
- 02/12 · **#216 suite completa sobre `55fee7a`: backend 1074/1074, FE 450/450.** Ronda 2 del verificador sobre `f4180f0` y `ab6bc60`.
- 02/12 · **#216: verificador APTO (ronda 2) y auditor APTO.** Listo para mergear; trae el arreglo del #229. El auditor marcó, fuera de alcance, que al juntar líneas se pierde la alícuota: es el punto 2, resuelto en el #228.
- 02/12 · Review de Javi: #221 y #216 aprobados; #229 es prioridad. **En la real ya están el 13, el 16, el 17 y el 15** (Santi, 02/12, con backup).
  - **#221:** traje develop con el arreglo del #229 (`origin/feature/194-alicuotas-iva`, porque develop solo no compila). Merge `d33e3ad`, sin conflictos acá: `Program.cs` quedó con lo de los dos lados. Compila; Comparador|Candidatos|Vincula 83/83; `tsc` limpio; FE comparador|vinculacion 25/25.
- 02/12 · Entraron el **#221 y el #229** (develop `a090078` compila).
  - Develop llevado a #216 (`bc1e480`), #224 (`4f9cde7`) y #225 (`d43ea61`), y de ahí a #226, #227 y #228. Todos compilan backend y `tsc`. Sin suites, como se pidió.
  - **#219:** Javi agregó los íconos (`db9cc4d`). Adaptaciones actualizadas: `feature/034-adapta-219` (`416dd31`, FE 181/181) y `feature/194-pantallas-adapta-219` (`fc4e78f`, FE 186/186).
  - develop + #219: FE 468/468; `ng build` 523,71 kB contra 500 (warning).
  - **#219 aprobado en GitHub.**

## 01/12/2026 11:06 · lector de la factura A de Fazio en la carga desde PDF (HU-FCO-05 / 029)

**Instrucción recibida (verbatim; solo se enmascaran el nombre del PDF real, que lleva su número de comprobante, y las rutas personales):**
> Background (from the session that started this one):
> La Central Repuestos: sistema de gestión (.NET + Angular + PostgreSQL), repositorio público compartido por tres personas. El 01/12/2026, recorriendo el frontend contra lacentral_demo, Javi cargó una factura A de Fazio y la API no reconoció el formato. Es un hallazgo ya declarado en el ESTADO («no hay layout para la factura A de Fazio, solo el del presupuesto»), con un issue todavía sin abrir. Se trabaja aparte del rediseño del frontend.
>
> Task:
> Agregá el lector de la factura A de Fazio a la carga de facturas de compra desde PDF (HU-FCO-05 / 029). Hoy la API responde «El sistema no reconoce el formato de este comprobante» porque ningún lector la reconoce.
>
> Dónde: `backend/LaCentral.UseCases/FacturasCompra/LayoutsPdf.cs` (hoy `LeerEtman`, `LeerFazio` —solo el presupuesto, encabezado «Remito P. Lista % Desc. P. Final Total»— y `LeerExpoyer`; un layout nuevo es un método más), `InterpretarFacturaPdfUseCase.cs`, y las pruebas de `backend/LaCentral.Tests/FacturasCompra/` (`PdfSintetico.cs`).
>
> Formato de la factura A, visto en un PDF real que tiene Javi en su carpeta Descargas (`[ruta y nombre enmascarados]`; leelo, no lo copies al repo):
> - Encabezado de columnas: «Código Cant Remito Detalle IVA P.Lista Dto. Neto Total».
> - Letra A; número «Factura Nº» con formato 0000-00000000; «Fecha» dd/mm/aaaa.
> - Números en formato argentino (5.956,62).
> - Cada línea: código del proveedor, cantidad, remito con su fecha (partido en dos renglones), detalle (puede seguir en varios renglones), IVA 21,00, precio de lista unitario, descuentos sucesivos combinados (28+10+5), neto unitario y total de línea.
> - Después de la tabla: «Total N artículos.» y un pie con Subtotal, 21%, IIBB y Total.
> - En el texto hay más de un CUIT: el del emisor aparece primero; el del cliente y el de «Vendida por cuenta y orden de» no son el del proveedor (el último es el de «cuenta y orden»).
> El orden del texto que saca el extractor del backend (`backend/LaCentral.Api/Pdf/LectorTextoPdf.cs`) puede no coincidir con el visual: verificalo sobre el texto extraído antes de escribir las expresiones.
>
> Antes de implementar: revisá en `docs/sprint06/ESTADO.md` las reglas vigentes de proveedor, comprobante en negro (D-S6-17) y descuentos. La pantalla dice que la factura A se copia tal cual; confirmá con Javi si el costo sale de P.Lista con los tres descuentos o de la columna Neto. Si la regla de negocio no está escrita, preguntá.
>
> Restricciones: el repositorio es público: ningún CUIT, nombre de persona, cliente, domicilio ni número de comprobante real en código, pruebas, bitácora, commits o PR; usá datos sintéticos. Sin cambios de esquema. Seguí `CLAUDE.md` (bitácora, TDD, pruebas filtradas, Result<T>).
>
> Rama propia desde `origin/develop` actualizado. No mezclar con `feature/rediseño-frontend`. Commit, push y PR solo con OK de Javi.
>
> Hecho cuando: un PDF sintético con ese layout se interpreta (número, fecha, tipo A, líneas con cantidad, precio y tres descuentos, IIBB), lo que no se puede afirmar queda en ParaRevisar, el presupuesto de Fazio, ETMAN y Expoyer siguen pasando, y las pruebas que lo respaldan quedan anotadas.
>
> Shared notes folder for this group of sessions (outside the repo; read siblings' notes there, leave hand-over notes or large findings there instead of pasting them into messages): [ruta enmascarada]

**Plan:**
1. Rama desde `origin/develop`, reglas vigentes y texto que saca el extractor del backend sobre el PDF real.
2. Confirmar con Javi de dónde sale el costo.
3. TDD: PDF sintético y pruebas en rojo, después `LeerFazioFacturaA` (verde), pruebas filtradas.

**Estado:** en curso

- Paso 1: rama `fix/fco-factura-a-fazio` desde `origin/develop` (`7d908f2`). Ningún PR abierto toca `LayoutsPdf.cs` ni `InterpretarFacturaPdfUseCase.cs`. El texto real se extrajo con `LectorTextoPdf` fuera del repo: cada línea de artículo sale en un renglón con sus importes; la fecha del remito y la continuación del detalle, en los siguientes. La fecha de «CAE … Vencimiento» no es la del pago.
- Reglas escritas: D-S6-17 es solo del presupuesto (B); no hay regla de costo para la factura A de Fazio, ni de descuento por condición de venta. La frase «el A se copia tal cual» de la pantalla se refiere al número, no a los importes.

**BLOQUEADO EN:** Javi · de dónde sale el costo de la línea (P.Lista con los tres descuentos, o la columna Neto), si el descuento de la condición de venta se propone como cuarto descuento, y OK para commitear en local.
- 01/12/2026 · **Respuesta de Javi** (relevada por la sesión de origen): costo = **P.Lista con los tres descuentos**, **sin** el 5 % de la condición de venta, y **commits locales sin push**. La propuesta que vio incluía marcar la línea para revisar si ese cálculo no da la columna Neto. Sin OK para push ni PR. Sobre los centavos del redondeo no se decidió nada (queda como está). Paso 2 cerrado.
- Paso 3, rojo: `fcbdb30`, `LecturaPdfTests` + `ProveedorYSucursalEnPdfTests`: `Con error:    22, Superado:    81, Total:   103`; las 22 nuevas, porque ningún lector reconocía el layout (15 «El layout no se reconoció», 5 «El sistema no reconoce el formato…», 2 referencias nulas sobre el lector ausente).
- Paso 3, verde: `680da80` (`LeerFazioFacturaA`); las mismas dos clases: `Correctas! - Con error:     0, Superado:   103, Total:   103`. Filtro `FullyQualifiedName~FacturasCompra&Base!=PostgreSQL`: `Correctas! - Con error:     0, Superado:   251, Total:   251`.
- PDF real por `LectorTextoPdf` y `LayoutsPdf`, fuera del repo (sin base ni caso de uso): tipo A, número y fecha leídos, 3 líneas con tres descuentos, IIBB 0,00, un solo CUIT, sucursal sugerida, nada para revisar.
- Sin correr: suite completa (no hay PR), pruebas PostgreSQL (el cambio no toca persistencia), `verificador-tdd`, `auditor-persistencia` y el recorrido en `lacentral_demo`. `ESTADO.md` actualizado.

**BLOQUEADO EN:** Javi · OK para push y PR.
- 01/12/2026 · antes del PR: `db43853` agrega tres pruebas (sin código de comprobante, límite del redondeo del Subtotal, redondeo del neto). Cada mutación en el lector (tipo A por defecto, tolerancia sin el centavo del Subtotal, neto al par) dio `Con error:     1, Superado:   105, Total:   106`; sin mutación, 106/106. Queda sin matar la tolerancia con `Count + 2`, que con tres líneas y centavos no se distingue.
- `caf28c4`: sale el anclaje `(?m)^` de la fecha de emisión, que no protegía nada. Filtro de `FacturasCompra`, `NotasCreditoCompra` y `NotaCreditoPdf` sin PostgreSQL: `Correctas! - Con error:     0, Superado:   329, Total:   329`. Las pruebas PostgreSQL que usan `PdfSintetico` quedan para la suite completa.
- Regla del costo registrada como **D-S7-32** en el `ESTADO`, bajo «PRÓXIMA SESIÓN» (el último número en las ramas era D-S7-31).
- Para el PR: los verificadores abortan (R1) si hay worktrees además del principal; hoy hay dos (este y el del rediseño del frontend). Lo ordena Javi.

## 01/12/2026 12:13 · push y PR del lector de la factura A de Fazio

**Instrucción recibida (verbatim):**
> Sí, preparar el PR

Responde a «¿Autorizás el push y el PR?» sobre la rama `fix/fco-factura-a-fazio`.

**Plan:**
1. `fetch` y comparación con `origin/develop`.
2. Suite completa sobre el último commit con código.
3. Verificadores, o declararlos pendientes.
4. `ESTADO` y bitácora, push, PR contra `develop`.

**Estado:** en curso

- Paso 1: `origin/develop` sin commits nuevos (`7d908f2`). `LACENTRAL_TEST_PG` usa el rol `lacentral_javi`, contra `lacentral_test`.
- Paso 3: los dos verificadores abortan (R1) si existe un worktree además del principal. Hay dos: el de esta sesión y el del rediseño del frontend, que está en uso; no se saca ninguno. **No se corren**: quedan pendientes y declarados en el PR.
- Paso 2: suite completa del backend sobre `50eb81b` (12:13–12:35): build `--no-incremental` 0 advertencias, 0 errores; `Con error! - Con error:     2, Superado:   918, Omitido:     0, Total:   920, Duración: 20 m 49 s`. Fallan `CrearArticuloPostgreSqlTests.CodigoDeOtroArticulo_ConflictoInformandoCual` y `ArticulosApiPostgreSqlTests.Post_CodigoDeOtroArticulo_409InformandoCual`: rojas en `develop` desde el #208, las corrige el #217 (abierto). Filtradas: `Con error:     2, Total:     2`. No se arreglan acá.
- Paso 4: `ESTADO` actualizado; push y PR en borrador contra `develop`, a continuación.

**BLOQUEADO EN:** Javi · sacar los worktrees para correr los verificadores, y el recorrido en `lacentral_demo`.

## 02/12/2026 · #220 a listo tras los verificadores

**Instrucción recibida (verbatim):**
> PARTE 2 · #220 (los dos verificadores dieron APTO). 1. git checkout --detach origin/fix/fco-factura-a-fazio; antes comprobá con git diff --stat 50eb81b..HEAD que después de 50eb81b solo hay documentación; si hay otra cosa, bloqueo. 2. Solo documentación, sin tocar código ni pruebas: ESTADO.md (reemplazar «Falta antes del merge: los verificadores» por lo que corresponda) y bitácora con los veredictos [...]. 3. Push (git push origin HEAD:fix/fco-factura-a-fazio, nunca force), gh pr edit 220 con lo mismo, y gh pr ready 220. En «Sin verificar» del #220 dejá: el recorrido DoD 10 en lacentral_demo con la factura A real (lo hace Javi; puede mostrar el proveedor sin asignar si el CUIT de la fila 00037 de la demo no coincide) y la suite sobre el HEAD final solo documentación.

**Plan:**
1. Comprobar que después de `50eb81b` solo hay documentación.
2. `ESTADO.md` y bitácora con los veredictos y lo declarado.
3. Push, cuerpo del PR y `gh pr ready 220`.

- 02/12 · Paso 1: `git diff --stat 50eb81b..7e003a0` toca solo `docs/sprint07/BITACORA.md` y `docs/sprint07/ESTADO.md` (26 inserciones, 3 borrados); ningún archivo fuera de `docs/`. El verificador no había comparado ese hash con el HEAD: queda comprobado.
- 02/12 · `verificador-tdd` APTO sobre `7d908f2..caf28c4`: 18 mutaciones, 22 corridas filtradas, ninguna sobrevive salvo la M7b, equivalente. `auditor-persistencia` APTO: el diff no toca persistencia.
- 02/12 · Declarado: `db43853` entró después de la producción (sin rojo previo verificable); 2 de los 20 rojos de `fcbdb30` son `NullReferenceException` (`LecturaPdfTests.cs:364` y `:387`); `LeerFazioFacturaA` recibe `string? _` sin usar; las 2 rojas de la suite son heredadas de `develop` y las corrige el #217 (sin mergear). El verificador aceptó la suite por los tres datos pasados y no corrió la suite completa.
- 02/12 · ESTADO.md actualizado antes del push; sigue: push, cuerpo del PR y `gh pr ready 220`.
**Estado:** terminada
- Quedó abierto: recorrido DoD 10 en `lacentral_demo` con la factura A real (Javi); suite sobre el HEAD final, solo documentación; review y merge.

## 03/12/2026 00:23 · conflictos con develop en #219 y #220 (líneas del #220)

El bloque de la tarea, con la instrucción verbatim y su estado, está en la rama del #219 (`feature/rediseño-frontend`).

- 03/12 · #220: `git merge --no-commit --no-ff origin/develop` (`9adc67a`) en un worktree temporal. Conflictos solo en `BITACORA.md` y `ESTADO.md` (los dos lados); `LayoutsPdf.cs` se combinó solo. `dotnet build`: 0 errores, 1 advertencia (CS8631 en `VinculacionApiPostgreSqlTests.cs:430`, archivo que este PR no toca). `dotnet test --filter "FullyQualifiedName~Pdf|FullyQualifiedName~Fazio"` con `lacentral_javi`: `Con error: 0, Superado: 162, Omitido: 0, Total: 162`. La alícuota de la columna IVA de Fazio no entra acá: es el #227.
**BLOQUEADO EN:** confirmación de Javi para commitear el merge y pushear.
- 03/12 · Javi confirmó commit y push. #220: merge commit y push sin force.

## 01/12/2026 09:44 · rama para el rediseño del frontend

**Instrucción recibida (verbatim):**
> git status
> git checkout develop
> git pull
> git checkout -b feature/rediseño-frontend

**Plan:**
1. Correr los cuatro comandos desde el worktree `frontend-f0e8b2`.

**Estado:** terminada

- Árbol limpio; `develop` por fast-forward a `7d908f2`; rama `feature/rediseño-frontend` creada desde ahí, sin push.
- Esta bitácora se escribió después de los comandos, para que quedara en la rama nueva y no ensuciara el checkout.
- Quedó abierto: el alcance del rediseño no está definido.

## 01/12/2026 09:46 · rediseño «Mostrador» del frontend, claro y oscuro

**Instrucción recibida (verbatim):**
> Implementá el rediseño «Mostrador» siguiendo:
> docs/diseno/SPEC-MOSTRADOR-CLAUDE-CODE.md
>
> Usá las imágenes adjuntas y el frontend actual como referencia visual.
> Revisá las instrucciones del repositorio antes de editar.
>
> Completá el rediseño de todas las pantallas existentes,
> conservando sus funciones y reglas. No modifiques el backend.
> No hagas commit, push ni despliegue.
>
> Que tenga version clara y oscura.

Adjunto: una sola imagen (logo «Repuestos La Central» sobre panal). Los mockups que menciona la spec no llegaron.
El spec está sin versionar en el checkout principal (no en esta rama).

**Plan:**
1. Reconocimiento: graphify, inventario de pantallas y línea base de pruebas y build.
2. Tokens (claro y oscuro), marco con menú lateral y panel móvil, logo, selector de tema.
3. Componentes compartidos.
4. Pantallas: artículos, terceros, facturas, notas de crédito, listados, acceso.
5. Pruebas, build, recorrido visual en los anchos de la spec, graphify update.
6. SISTEMA-VISUAL.md y ESTADO.md. Sin commit ni push.

**Estado:** terminada

- Línea base sobre `7d908f2` (01/12): `ng test` ChromeHeadless `TOTAL: 420 SUCCESS`; `ng build` completa, inicial 494.68 kB.
- Decisiones: un solo `<nav>` dentro de un `<dialog>` nativo (menú fijo desde 1200 px, panel modal debajo); tema por atributo `data-tema`, con el del sistema como valor inicial; logo provisorio (la imagen adjunta es la pieza compuesta que la spec prohíbe usar como logo); foco al `h1` después de navegar desde el panel.

## 01/12/2026 10:17 · rediseño «Mostrador»: resultado

- Implementado en el árbol de trabajo sobre `7d908f2`, sin commit ni push: tokens claro y oscuro, menú lateral y panel móvil, `diseno/tema.ts`, listado, formularios y las siete pantallas más el acceso. Backend sin cambios.
- `ng test` ChromeHeadless: `TOTAL: 441 SUCCESS` (base 420). Pruebas reescritas por cambio pedido: la marca del módulo activo (antes raya inferior) y la ubicación de «Nuevo artículo».
- `ng build` completa con advertencia: inicial 508 kB, presupuesto 500 kB.
- Recorrido en Chrome headless contra una API inventada en memoria (sin base): 112 combinaciones sin desborde, sin botones cortados y con un solo h1; sin excepciones.
- Inventario de plantillas contra HEAD (413 elementos: campos, acciones, condiciones, enlaces, botones): ninguno quitado.
- Documentación: SISTEMA-VISUAL.md, ESTADO.md, README de `app/`; spec copiado a `docs/diseno/`. `graphify update .` hecho.
- Quedó abierto: recorrido contra `lacentral_demo`, Firefox y Safari, logo definitivo, `public/fondo-hex.jpg` (no está en el repo), mockups que la spec menciona y no llegaron.
- 01/12 10:27 · «Dar de baja» (artículos y terceros) pasa a `peligro-borde` (SISTEMA-VISUAL §7). Sobre el árbol final: `TOTAL: 441 SUCCESS`, build 508.20 kB con la misma advertencia, recorrido 112 sin problemas. Javi preguntó qué reglas se puso el asistente solo: se responde en la entrega.
- **BLOQUEADO EN:** aprobación de Javi de las normas agregadas a SISTEMA-VISUAL.md y recorrido DoD 10 contra `lacentral_demo`.
- 01/12 10:37 · Javi aprueba las seis normas agregadas a SISTEMA-VISUAL.md («Sí, las apruebo»); queda anotado en el documento.
- **BLOQUEADO EN:** recorrido DoD 10 del rediseño contra `lacentral_demo` (depende de Javi).

## 01/12/2026 10:45 · recorrido DoD 10 del rediseño contra lacentral_demo

**Instrucción recibida (verbatim):**
> Sí, pude ingresar

**Plan:**
1. Javi recorre las pantallas solo con consultas (frontend y API levantados desde el worktree) y reporta.
2. Anotar el resultado y corregir lo que sea del rediseño.

**Estado:** terminada

- Ingreso correcto (reportado por Javi; el asistente no vio la pantalla).
- **BLOQUEADO EN:** el resultado del recorrido (depende de Javi).
- 01/12 11:00 · Factura de compra, carga de PDF, tema oscuro (captura de Javi): «El sistema no reconoce el formato de este comprobante». El mensaje sale del backend (`InterpretarFacturaPdfUseCase.cs:34`) cuando ningún lector reconoce el texto (ETMAN, Fazio presupuesto, Expoyer). El rediseño no toca backend ni `api.ts`. El aviso se ve bien. Falta saber qué PDF era.
- **BLOQUEADO EN:** qué PDF era y el resto del recorrido (depende de Javi).
- 01/12 11:01 · Javi adjunta el PDF: factura A de Fazio. Su encabezado de columnas («Código Cant Remito Detalle IVA P.Lista Dto. Neto Total») no es el del presupuesto que reconoce `LeerFazio`, así que el aviso es el esperado (hallazgo ya declarado). No es del rediseño. El PDF no se copia al repo.
- **BLOQUEADO EN:** el resto del recorrido (depende de Javi).
- 01/12 11:02 · Javi, a «¿Te dio ese total y funcionaron las demás pantallas?»: «Sí, todo bien». Reportado por Javi; el asistente no vio la pantalla (solo la captura del aviso del PDF). Contra `lacentral_demo`, frontend de esta rama sin commit.
- Quedó abierto: commit y PR (sin pedir todavía), Firefox y Safari, logo definitivo, `fondo-hex.jpg`, lector de la factura A de Fazio (sesión aparte).

## 01/12/2026 11:03 · logo original en lugar de la marca provisoria

**Instrucción recibida (verbatim):**
> para el frontend tambien me gustaria que cambiemos el logo hoy aparce asi en todos lados, pero el original es la segunda imagen, que tiene el panla de fonod

(Dos adjuntos: la marca provisoria y la pieza original con panal.)

**Plan:**
1. Recortar el logo de la pieza original (píxeles del original, sin redibujar).
2. `diseno/marca.ts` pasa a usar esa imagen.
3. Pruebas, capturas, SISTEMA-VISUAL.md.

**Estado:** terminada
- 01/12 11:10 · Logo original puesto en `diseno/marca.ts` (`public/logo-la-central.png`, recorte de la pieza con panal; se quita la fuente itálica que solo usaba la marca anterior). Sobre el árbol final: `TOTAL: 443 SUCCESS`, build 507.42 kB con la advertencia de siempre, recorrido 112 sin problemas.
- Quedó abierto: commit (sin respuesta), favicon (sigue el anterior), `fondo-hex.jpg`, Firefox y Safari.
- 01/12 12:13 · Javi pregunta qué le falta al rediseño (autorizó push y PR solo a la rama de Fazio).
- **BLOQUEADO EN:** OK de Javi para commit, push y PR del rediseño.

## 01/12/2026 12:15 · commit, push y PR del rediseño

**Instrucción recibida (verbatim):**
> sí, hacé commit, push y PR

**Plan:**
1. Traer `develop` y revisar que no entren datos sensibles.
2. ESTADO, commits y suite de frontend sobre el último commit.
3. Push y PR en borrador contra `develop`.

**Estado:** terminada

- 01/12 12:16 · Commits `98c09b1` y `c4c85e8`; sobre `c4c85e8` la suite de frontend dio `TOTAL: 443 SUCCESS`; push y PR #219 en borrador contra `develop`.
- Quedó abierto: `verificador-tdd`, review y merge, Firefox y Safari, favicon, `fondo-hex.jpg`. Este commit solo toca la bitácora.

## 01/12/2026 12:41 · correr los verificadores del #219 y del #220

**Instrucción recibida (verbatim):**
> coordiná con la otra sesión y corré los verificadores

**Plan:**
1. Leer las reglas de aislamiento y coordinar con la sesión de la factura A de Fazio.
2. Quitar los worktrees sin perder nada (R1), anotando cómo restaurarlos.
3. `verificador-tdd` sobre el #219; `verificador-tdd` y `auditor-persistencia` sobre el #220, de a uno.
4. Restaurar los worktrees y anotar los resultados.

**Estado:** en curso
- 01/12 12:44 · Datos para restaurar: `.claude/worktrees/frontend-f0e8b2` en `feature/rediseño-frontend` (0cfbcf0); `.claude/worktrees/vigilant-mayer-93b622` en `fix/fco-factura-a-fazio` (7e003a0). Copiados fuera del repo los dos `settings.local.json`. Se pierden y se regeneran: `node_modules`, `bin`, `obj`, `graphify-out`.
- Pedidos a la sesión de Fazio los datos del #220 y que no use su worktree. No se quitó nada.
- **BLOQUEADO EN:** Javi cierra `ng serve` (4200) y la API (5181), que corren desde este worktree, y autoriza pasar esta sesión a la carpeta principal; y la respuesta de la sesión de Fazio.
- 01/12 12:45 · La sesión de Fazio contesta: #220 en `7e003a0`, limpio y subido; no corre verificadores ni escribe en su worktree. Suite del backend sobre `50eb81b`: «Con error! - Con error:     2, Superado:   918, Omitido:     0, Total:   920, Duración: 20 m 49 s - LaCentral.Tests.dll (net10.0)» (las 2 son las que corrige el #217). Después de `50eb81b` solo hay documentación: se verificará `7d908f2..50eb81b` y se declara el commit excluido.
- **BLOQUEADO EN:** Javi cierra los dos servidores y autoriza mover la sesión y quitar los worktrees.
- 01/12 12:47 · Javi autoriza («Sí, te autorizo») mover esta sesión y quitar los worktrees. `git worktree remove` sobre el de Fazio dio «Permission denied» al borrar la carpeta (la otra sesión la tiene como directorio): quedó desregistrado y vacío. Se restauró en la misma ruta en `7e003a0`, limpio, con su `settings.local.json`. No se tocó este worktree ni la carpeta principal; no se corrió ningún verificador.
- **BLOQUEADO EN:** OK de Javi para archivar la sesión de Fazio, que libera su worktree.
- 01/12 12:50 · Javi autoriza archivar la sesión de Fazio («Sí, archivala»). Archivada; su worktree seguía registrado y, ya liberado, `git worktree remove` sin `--force` lo quitó (exit 0). Rama `fix/fco-factura-a-fazio` en `7e003a0`, subida.
- Sigue: mover esta sesión a la carpeta principal, quitar este worktree sin `--force` y correr de a uno: `verificador-tdd` del #219 (`7d908f2..c4c85e8`, 443/443 sobre `c4c85e8`; los commits posteriores son solo bitácora), `verificador-tdd` y `auditor-persistencia` del #220 (`7d908f2..50eb81b`, 918/920 sobre `50eb81b`). Antes de las del backend, comprobar que el rol de `LACENTRAL_TEST_PG` sea `lacentral_tests` o `lacentral_javi`. Después: restaurar con `git worktree add` y `npm ci`.
- 01/12 12:50 · No se puede mover esta sesión: la app responde que corre en un worktree aislado. Desde acá no se puede quitar este worktree sin dejar la sesión sin carpeta. Ningún verificador corrido. Propuesta: una sesión nueva en la carpeta principal (sin worktree) archiva esta, quita este worktree sin `--force` y sigue el orden anotado arriba.
- **BLOQUEADO EN:** OK de Javi para abrir esa sesión y archivar esta.
- 01/12 12:51 · Javi autoriza («Sí, abrí esa sesión») una sesión nueva en la carpeta principal que archive esta y corra los verificadores. El resultado y la restauración los anota esa sesión.

## 02/12/2026 · #219 ronda 2 de 3 del verificador-tdd y #220 a listo

**Instrucción recibida (verbatim):**
> Javi autoriza todo lo de abajo y no va a contestar preguntas: decidí con el CLAUDE.md. Solo parás ante un bloqueo real (lo anotás en la bitácora como BLOQUEADO EN y me lo reportás); en cualquier otro caso seguí. [...] PARTE 1 · #219, ronda 2 de 3 (NO APTO de la ronda 1: M15, M12, M16 sobrevivieron). Prohibido: aflojar el criterio del verificador, reescribir el cuerpo del PR para que el hallazgo deje de aplicar, o declarar como excepción algo que se puede arreglar. Por eso se arreglan LOS TRES, no solo M15. [...] PARTE 2 · #220 (los dos verificadores dieron APTO): solo documentación, push, `gh pr edit 220`, `gh pr ready 220`. CIERRE: no mergear nada; no tocar #217, #218 ni PR de otras personas.

**Plan:**
1. Ronda 1 (NO APTO): `verificador-tdd` sobre `7d908f2..c4c85e8`: sobrevivieron M15 (guarda `if (!panel.open) return;` de `pulsarEnPanel`, foco que salta en escritorio), M12 (`height` del `<img>` del logo) y M16 (listener `change` del `MediaQueryList` que no se quita al destruir `App`).
2. Commit de test de M15 (caracterización: la guarda ya existe), mostrando el rojo bajo la mutación.
3. Commit de test de M12 (`width` y `height` contra las dimensiones naturales del logo), mostrando el rojo bajo la mutación.
4. M16: commit de test en rojo y, aparte, commit de producción que quita el listener al destruir.
5. Suite completa de frontend una vez y `ng build`; `verificador-tdd` acotado a los commits de esta ronda.
6. Con APTO: ESTADO.md y bitácora antes del push; push; cuerpo del PR; `gh pr ready 219`.

**Estado:** terminada
- 02/12 · Esta rama se trabaja desde un clon temporal fuera del repo: la carpeta principal no puede pasar a esta rama sin pisar un archivo sin seguimiento que no se debe tocar (`docs/diseno/SPEC-MOSTRADOR-CLAUDE-CODE.md`, versionado acá).
- 02/12 · Ronda 1: NO APTO, 17 mutaciones en 18 corridas filtradas (línea base 55 SUCCESS); sobrevivieron M15, M12 y M16. Orden test→producción no verificable: `98c09b1` trae pruebas y producción juntas, como declara el PR.
- 02/12 · Commits de la ronda 2: `269c12d` (M15), `6865d68` (M12), `883aabb` (M16), los tres de solo prueba y de caracterización: la producción ya hacía lo correcto. Rojo bajo la mutación: M15 1 FAILED y 34 SUCCESS; M12 2 FAILED; M16 1 FAILED y 35 SUCCESS. Suite de frontend sobre `883aabb`: `TOTAL: 445 SUCCESS`. `ng build`: inicial 507,42 kB contra 500 kB (igual que en la ronda 1).
- 02/12 · Ronda 2: `verificador-tdd` APTO sobre `5b24062..883aabb`, 7 mutaciones, ninguna sobrevive. No bloqueantes: el test de M16 fallaría con TypeError (no por aserción) si la app no registrara ningún listener; el de M12 exige actualizar `marca.ts` si cambia la resolución del PNG. Solo ChromeHeadless.
- 02/12 · ESTADO.md actualizado antes del push; sigue: push, cuerpo del PR y `gh pr ready 219`.
- Quedó abierto: review y merge del #219, Firefox y Safari, favicon, `fondo-hex.jpg`; el recorrido con el logo contra `lacentral_demo`. La parte del #220 de esta tarea se anota en su rama.

## 02/12/2026 · merge de `develop` en el #219 antes de mergearlo

**Instrucción recibida (verbatim, parte que toca a esta rama):**
> HALLAZGO 1: `develop` avanzó 69 commits desde la base que se verificó. [...] Recomendación: antes de mergear #219, mergear `develop` en su rama (nunca rebase) y correr la suite de frontend una vez sobre ese resultado. Si falla algo, filtrado sobre lo que falló. Eso es lo que pide la política de pruebas cuando cambia el HEAD. #220 con un merge de `develop` alcanza.

**Plan:**
1. Mergear `origin/develop` (`b0a570b`) en la rama; conflictos solo de documentación, conservando los dos lados.
2. Suite de frontend una vez sobre el merge y `ng build`.
3. `ESTADO` y bitácora, push sin force y nota en el PR.

**Estado:** terminada
- 02/12 · `origin/develop` está en `b0a570b`, más adelante que lo visto en el aviso. Conflictos de texto solo en `docs/sprint07/ESTADO.md` y `BITACORA.md`: se conservan los dos bloques. El código se combinó solo.
- 02/12 · Según el #229, `develop` no compila en backend desde el #223; esta rama no toca backend y acá no se compila.
- 02/12 · Merge `01b1d2e`; suite de frontend: `TOTAL: 1 FAILED, 467 SUCCESS` (app.spec, «cada módulo del menú lleva su ícono»: Vincular catálogo y Comparador de precios sin ícono). Arreglo `db9cc4d`; filtrado `TOTAL: 36 SUCCESS`; completa sobre `db9cc4d`: `TOTAL: 468 SUCCESS`; `ng build` 523,71 kB contra 500 kB.
- Quedó abierto: `db9cc4d` sin `verificador-tdd`; revisión visual de las pantallas nuevas con el diseño; review y merge.

## 03/12/2026 00:23 · conflictos con develop en #219 y #220

**Instrucción recibida (verbatim; el pegado llegó cortado en «(nunca»):**
> CONTEXTO
> Repo la-central-gestion, Sprint 7, cierre de código. Seguí CLAUDE.md y AGENTS.md
> (bitácora, ESTADO, SIN rebase, merge commit, sin suite completa de backend por una review).
> Ya está en develop: #221, #229, #216, #222, #223, #224.
> Tengo que resolver el conflicto con develop en dos PRs míos. No hagas force-push.
> No toques ramas de Santi. Si hay conflicto de código en una rama que no es mía, avisame.
>
> PASO 0 · INSPECCIÓN
> - git status (hay untracked: .codex/, AGENTS.md, docs/diseno/SPEC-MOSTRADOR-CLAUDE-CODE.md: preservarlos).
> - git fetch origin
> - Averiguá las ramas: gh pr view 219 --json headRefName ; gh pr view 220 --json headRefName
>
> TAREA 1 · #219 (rediseño «Mostrador», tema claro/oscuro, logo)
> 1. git checkout <rama-219>   (git checkout, no git switch)
> 2. git merge origin/develop   (merge commit, sin rebase)
> 3. El conflicto es en frontend/.../compras-registradas.ts por la 027.
>    Hay una resolución ya hecha en origin/feature/034-adapta-219 (develop + #219, frontend 181/181).
>    Podés mergear esa rama (git merge origin/feature/034-adapta-219) o usarla de referencia.
>    Conservar en la celda de acciones: Totales, Corregir destino y Anular, con el diseño Mostrador.
> 4. Conflictos en docs/sprint07/BITACORA.md y ESTADO.md: conservar los dos lados.
> 5. Verificar: frontend completo, ChromeHeadless (ng test --watch=false --browsers=ChromeHeadless).
>    Esperado: todo en verde. Anotar el total. Observación no bloqueante: el bundle pesa
>    523,71 kB contra un presupuesto de 500 kB (no lo cambies, solo reportalo).
> 6. Agregá una línea a la BITACORA con el resultado. Mostrame el diff y el resultado ANTES de pushear.
>
> TAREA 2 · #220 (029, lector de la factura A de Fazio desde PDF, 6 archivos)
> 1. git checkout <rama-220>
> 2. git merge origin/develop
> 3. Resolvé conflictos conservando los dos lados donde sean docs; si hay conflicto de código,
>    leé primero qué trae develop (#223/#224/#229 tocaron LayoutsPdf, IFacturaCompraRepositorio,
>    InterpretarFacturaPdfUseCase y LineaPdfInterpretada, que ahora tiene AlicuotaIva) y
>    mantené la firma nueva de develop, sumando lo de Fazio.
> 4. dotnet build (sin errores ni warnings nuevos).
> 5. Correr SOLO lo filtrado de lectura de PDF: dotnet test --filter "FullyQualifiedName~Pdf"
>    (y las clases de Fazio). No correr la suite completa.
> 6. BITACORA: una línea con el resultado. Mostrame el diff y los resultados ANTES de pushear.
>
> REGLAS
> - No commitear ni pushear sin que yo lo confirme; cuando confirme, git push (nunca

**Plan:**
1. #219: `git merge --no-commit --no-ff origin/develop`, resolver con `feature/034-adapta-219` de referencia, docs con los dos lados, frontend completo y `ng build`.
2. #220: lo mismo en un worktree temporal (así los dos merges quedan sin commitear a la vez), `dotnet build` y pruebas filtradas de PDF.
3. Mostrar diff y resultados; commit y push solo con confirmación.

**Estado:** terminada
- 03/12 · #219: `git merge --no-commit --no-ff origin/develop` (`9adc67a`). `compras-registradas.ts` tomado de `feature/034-adapta-219` (`frontend/` queda igual a esa rama): Corregir destino y Anular con el diseño Mostrador. «Totales» no va: es de la 058c (#225), que no está en develop. Docs con los dos lados. Frontend completo sobre el merge sin commitear: `TOTAL: 475 SUCCESS`; `ng build`: 527,82 kB contra 500 kB (warning, sin cambiarlo).
**BLOQUEADO EN:** confirmación de Javi para commitear el merge y pushear.
- 03/12 · Javi confirmó commit y push. #219: merge commit y push sin force. Quedó abierto: «Totales» entra con el #225; revisión visual en el navegador.

## 03/12/2026 · merge de develop con el #220 en el #219

**Instrucción recibida (verbatim):**
> git fetch origin
> git checkout feature/rediseño-frontend
> git merge origin/develop

**Plan:** 1. Los tres comandos. 2. Conflictos de docs con los dos lados.

**Estado:** terminada
- 03/12 · `origin/develop` en `89385de` (merge del #220). Conflictos solo en `BITACORA.md` y `ESTADO.md`, resueltos con los dos lados; sin cambios en `frontend/`.
**BLOQUEADO EN:** confirmación de Javi para commitear el merge y pushear.
- 03/12 · Javi confirmó commit y push, sin volver a correr pruebas (el código del #219 no cambió y el del #220 ya pasó en su PR). Revisados los documentos del sprint: sin marcadores de conflicto. Quedó abierto: Javi verifica el #219 en GitHub y lo mergea.

## 03/12/2026 00:38 · cierre del código del Sprint 7: #225 a #228 a develop

**Instrucción recibida (verbatim; solo el patrón del `grep` va descrito entre corchetes, para que ese mismo `grep` no se encuentre a sí mismo):**
> SPEC · CIERRE DEL CÓDIGO DEL SPRINT 7 (La Central) · 03/12/2026
>
> QUIÉN Y QUÉ
> Soy Javi. Ayudame a dejar sin conflictos y con base develop los PRs #225, #226, #227 y
> #228, en ese orden, para que yo los apruebe y mergee desde GitHub. Santi no interviene:
> si hay conflicto de código en sus ramas, lo resolvemos nosotros (yo lo pedí). Si un
> conflicto de BACKEND no es trivial, parate y avisame antes de seguir.
>
> REGLAS (CLAUDE.md y AGENTS.md mandan; si chocan con esto, avisame)
> - Merge de develop en la rama, SIN rebase. Merge commit. NUNCA force-push.
> - No commitear ni pushear hasta que yo confirme, mostrándome antes diff y resultados.
> - Arquitectura Core-Driven y Database First: no editar entidades scaffolded, sin migraciones.
> - Nunca tocar ni probar contra la base real `lacentral`. Sin credenciales en repo ni chat.
> - No correr la suite completa de backend; solo lo filtrado que toque cada PR.
> - Preservar mis cambios locales (untracked: AGENTS.md, .codex/).
> - Conflictos en BITACORA.md y ESTADO.md: conservar los dos lados, y agregar una línea
>   mía en cada uno con el resultado.
>
> ESTADO DE PARTIDA
> Ya están en develop: #216, #219 (rediseño Mostrador), #220, #221, #222, #223, #224, #229.
> Pendientes y su base actual:
> - #225 · 058c pantallas de alícuotas (rama feature/194-alicuotas-pantallas):
>   base vieja feature/194-alicuotas-nc.
> - #226 · D-S7-33, la devolución toma la alícuota de la línea de la factura:
>   base vieja (sobre #224).
> - #227 · 029+058, Fazio A toma la alícuota de la columna IVA: sobre #224 y #220.
> - #228 · 027+058, corregir destino no junta líneas con alícuotas ni códigos distintos:
>   base vieja (sobre #225).
> Referencia de Santi ya resuelta para el choque con #219:
> origin/feature/194-pantallas-adapta-219 (frontend 186/186) y origin/feature/034-adapta-219.
>
> PASO 0 · INSPECCIÓN (una vez)
> 1. git status; git fetch origin.
> 2. Si docs/diseno/SPEC-MOSTRADOR-CLAUDE-CODE.md está sin trackear, borrarla antes del
>    pull en develop (ahora viene trackeada con el mismo contenido).
> 3. git checkout develop; git pull. Confirmar que incluye #219 y #220.
> 4. Ramas de cada PR: gh pr view <N> --json headRefName,baseRefName,mergeable
>    (para #225, #226, #227 y #228).
>
> POR CADA PR, EN ORDEN #225 → #226 → #227 → #228
> (esperar mi aviso de que el anterior está mergeado antes de pasar al siguiente)
> 1. git checkout <rama>; git merge origin/develop.
> 2. Resolver:
>    - Frontend (#225, #228): para articulos.ts, compras-registradas.ts y factura-compra.ts
>      tomar como referencia origin/feature/194-pantallas-adapta-219 y verificar a mano que
>      queden: Totales, Corregir destino y Anular en la celda de acciones con el diseño
>      Mostrador (secundario chico / peligro-borde chico), desplegable de alícuota por línea,
>      IVA discriminado por alícuota en los totales, ficha del artículo con su alícuota, y
>      el ícono de menú de «Vincular catálogo» y «Comparador de precios».
>    - Backend (#226, #227, #228): mantener las firmas nuevas de develop (la línea de factura
>      lleva alícuota y código de proveedor; LineaPdfInterpretada con AlicuotaIva) y sumar
>      lo propio del PR. Que UseCases siga sin depender de Api ni Data.
>    - Docs: conservar los dos lados. Comprobar con:
>      grep -rn [patrón de los marcadores de conflicto] docs/sprint07/  (no debe devolver nada)
> 3. Verificar:
>    - dotnet build sin errores ni warnings nuevos.
>    - Backend: solo lo filtrado que toca el PR (#226: nota de crédito/alícuotas;
>      #227: lectura de PDF y Fazio; #228: corregir destino y alícuotas), con usuario de
>      lacentral_test, nunca lacentral.
>    - Frontend (#225 y #228, o si el PR toca frontend/): ng test --watch=false
>      --browsers=ChromeHeadless completo. Anotar el total.
>    - ng build: reportar el tamaño del bundle (hoy 527,82 kB contra 500 kB: solo warning,
>      no tocar el presupuesto).
> 4. Mostrarme: archivos modificados, diff de lo resuelto a mano, resultados de cada
>    verificación y lo que NO se verificó. Esperar mi OK.
> 5. Con mi OK: commit del merge, git push origin <rama> (sin force) y cambiar la base del PR
>    a develop en GitHub (gh pr edit <N> --base develop). Confirmar con gh pr view que quede
>    MERGEABLE/CLEAN. No mergear: lo reviso, apruebo y mergeo yo desde el navegador.
> 6. Avisarme y esperar a que el PR esté mergeado. Después, volver a develop, git pull y
>    seguir con el próximo.
>
> AL TERMINAR CADA PR, INFORMAR
> - Commit del merge y rama pusheada.
> - Resultado de cada verificación (número exacto) y lo no verificado.
> - Si el PR volvió a chocar con develop en docs por el merge del anterior.
>
> AL FINAL DE TODO
> - git checkout develop; git pull; restaurar mi entorno (untracked como al principio).
> - Lista de qué quedó mergeado y qué sigue pendiente del Sprint 7.

**Plan:** paso 0; por cada PR, `git merge --no-commit --no-ff origin/develop`, resolver, verificar, mostrar y esperar el OK; commit, push y base `develop`.

**Estado:** terminada
- 03/12 · Paso 0: `develop` en `aa646ec` (con #219 y #220).
- 03/12 · #225: `git merge --no-commit --no-ff origin/develop` (`aa646ec`). `articulos.ts`, `compras-registradas.ts` y `factura-compra.ts` tomados de `feature/194-pantallas-adapta-219` (`frontend/` queda igual a esa rama). `ESTADO.md` con los dos lados; sin marcadores. `backend/` igual a `develop`; `dotnet build`: 0 errores, la advertencia CS8631 que ya está en `develop`. Frontend completo: `TOTAL: 488 SUCCESS`. `ng build`: 533,59 kB contra 500 (warning).
**BLOQUEADO EN:** OK de Javi para commitear, pushear el #225 y pasarlo a base `develop`.
- 03/12 · Javi confirmó commit y push del #225; el PR pasa a base `develop`. No lo mergeo yo.
**BLOQUEADO EN:** que Javi apruebe y mergee el #225, para seguir con el #226.
- 03/12 · El #225 quedó mergeado (`f1806fb`). Lo que sigue (#226 a #228) va en el bloque de abajo, que trae otra instrucción.

## 03/12/2026 00:44 · #226, #227 y #228 de corrido

**Instrucción recibida (verbatim):**
> Dale con #226, #227 y #228 de corrido, sin esperar mi OK entre pasos. Esta noche
> tenés mi autorización para commitear, pushear (nunca force) y cambiar la base de cada
> PR a develop con `gh pr edit <N> --base develop`. #225 ya está mergeado en develop
> (f1806fb). Yo (la otra sesión) apruebo y mergeo cada uno desde GitHub a medida que lo
> dejes MERGEABLE/CLEAN, con chequeos programados cada ~30 min.
>
> Orden estricto: #226 → #227 → #228. Para cada uno:
> 1. git fetch origin; git checkout <rama>; git merge origin/develop (sin rebase).
> 2. Resolver igual que antes: docs conservando los dos lados; frontend (#228) con
>    feature/194-pantallas-adapta-219 como referencia; backend manteniendo las firmas de
>    develop (línea de factura con alícuota y código de proveedor; LineaPdfInterpretada
>    con AlicuotaIva) y sumando lo propio del PR.
> 3. Verificar: dotnet build; lo filtrado que toque el PR (#226 nota de crédito/alícuotas,
>    #227 PDF/Fazio, #228 corregir destino y alícuotas) contra lacentral_test; frontend
>    completo solo si cambió frontend/. Nunca la base `lacentral` ni suite completa.
> 4. grep de marcadores de conflicto en docs/sprint07/ = vacío. Línea en BITACORA y ESTADO.
> 5. Commit del merge, push, cambiar base a develop, confirmar MERGEABLE/CLEAN con gh pr view.
> 6. Esperar a que el PR esté MERGEADO (gh pr view <N> --json state, cada 5 min) antes del
>    siguiente. Si pasan más de 90 min sin merge, parate y dejá el aviso en la bitácora.
>
> PARATE Y NO SIGAS (dejalo anotado en la bitácora y en tu mensaje final) si:
> - hay un conflicto de BACKEND que no sea trivial;
> - una verificación falla y no la podés arreglar a la primera;
> - algo pide tocar `lacentral`, credenciales o hacer force-push.
>
> AL FINAL: git checkout develop; git pull; restaurar mi entorno (untracked: AGENTS.md,
> .codex/). Dejame un resumen: qué quedó mergeado, qué verificaciones corriste (números
> exactos), qué no se verificó y qué queda pendiente del Sprint 7.

**Plan:** por cada PR, en orden: merge sin commitear, docs, build y filtradas, commit, push, base `develop`, esperar el merge. Al final, `develop` y resumen.

**Estado:** en curso
- 03/12 · #226: merge de `develop` (`f1806fb`). Conflicto solo en `BITACORA.md` (los dos lados). `dotnet build`: 0 errores, la advertencia CS8631 que ya está en `develop`. `NotaCredito|Alicuota` contra `lacentral_test`: `Con error: 0, Superado: 133, Total: 133`. Sin cambios en `frontend/`. Commit, push y base `develop`.
- 03/12 · #226 mergeado (`12c37d5`). #227: merge de `develop`; conflictos solo en docs. En la bitácora el bloque del lector de Fazio venía en los dos lados (ya entró con el #220): queda una sola vez, más las dos líneas del #227. `dotnet build`: 0 errores, la advertencia CS8631 de `develop`. `Pdf|Fazio` contra `lacentral_test`: `Con error: 0, Superado: 165, Total: 165`. Sin cambios en `frontend/`; `UseCases` sin referencias.
- 02/12 · **#228:** primera suite sobre `a11bc99`: 5 fallos de 1092 en clases ajenas (ArticulosApi, ComparadorApi, VinculacionApi, PoolLimpieza, PrecioModalidad), de 30 a 39 s cada uno, en 47 min: lentitud de la base de la netbook. Filtrados, 5/5 en 7 s. **Segunda corrida completa: backend 1092/1092 (9 m 44 s); FE 463/463 (de la primera).** Sigue el verificador.
- 02/12 · **#228:** ronda 1 del verificador: NO APTO, sobrevivía M10 (la línea sin alícuota tomaba la del destino). Test `0b9bd3e` con InlineData(null, 10.5): pasa sin mutación (36/36) y da rojo con M10.
- 02/12 · **#228: verificador APTO (ronda 2), auditor APTO.** Fuera de borrador; espera el #216 y el #225.
- 02/12 · **El #216 entró a develop (`643ee0d`).** Develop llevado a mis ramas, sin suites:
  - 058b `324bc6c`.
  - 058c `00b44d3`, con conflicto en `compras-registradas.ts` (058c contra 027). Resuelto con el archivo ya resuelto del #228: Totales + Corregir destino + Anular. FE compras-registradas 30/30.
  - #226 `7242a2a`, #227 `701db19`, #228 `b9b9c72`. Todos compilan backend y `tsc`.
  - El #219 ahora choca con develop en `compras-registradas.ts`.
    - Resolución en `feature/034-adapta-219` (`25777dd`, FE 181/181), avisada a Javi en el #219.
    - `feature/194-pantallas-adapta-219` (`e207491`) junta 058c + 027 + #219: FE 193/193.
- 03/12 · #227 mergeado (`208eac2`). #228: merge de `develop`; conflictos solo en docs. Los docs quedan como en `develop` más las líneas propias de la rama (unir los dos lados del conflicto repetía bloques). `dotnet build`: 0 errores, la advertencia CS8631 de `develop`. `CorregirDestino|Alicuota` contra `lacentral_test`: `Con error: 0, Superado: 99, Total: 99`. Sin cambios en `frontend/`; `UseCases` sin referencias.

## 03/12/2026 · verificar develop: spec sin versionar, pull, build, suite y recorrido de pantallas

**Instrucción recibida (verbatim):**
> En `C:\Users\javie\la-central-gestion`:
> 1. Borrá `docs/diseno/SPEC-MOSTRADOR-CLAUDE-CODE.md`, que está sin versionar, antes del `git pull` en develop.
> 2. Hacé `git pull` en develop, compilá el backend y corré la suite completa. Yo no pude compilar ni correr tests porque en tu VM no hay dotnet.
> 3. Mirá en el navegador las pantallas rediseñadas y la celda de acciones de compras registradas (Totales, Corregir destino, Anular). Tampoco las vi.
> Listo cuando: el archivo está borrado, develop actualizado, informás el hash probado con la línea literal del resumen de la compilación y de la suite, y qué viste en cada pantalla (con capturas si sirve). Informe corto: QUÉ HICE / EVIDENCIA / QUÉ FALTA / PREGUNTAS.

**Plan:** 1. verificar y borrar el spec. 2. pull en develop. 3. build y suite completa (backend y frontend). 4. recorrido en el navegador contra `lacentral_demo`. 5. informe.

**Estado:** terminada
- 03/12 · El spec NO está sin versionar: en `develop` está trackeado (blob `6d25a08`, igual al del disco, commit `c4c85e8`). No se borró.
- 03/12 · `git fetch --all --prune` y `git pull --ff-only` en `develop`: `Already up to date`, HEAD `b168760`. Sin procesos `testhost` ni `dotnet`; sin cambios versionados (solo `.codex/` y `AGENTS.md` sin seguimiento).
- 03/12 · `dotnet build` sobre `b168760`: `Compilación correcta.`, 1 advertencia (CS8631), 0 errores. Frontend: `TOTAL: 488 SUCCESS`.
- 03/12 · Suite completa sobre `b168760`, **en rojo**: `Con error! - Con error:   185, Superado:   939, Omitido:     0, Total:  1124, Duración: 21 m 13 s`. 179 «Failed to connect» y 5 «Exception while reading from stream» (timeouts); 1 `Assert.NotNull` en `CreacionCortadaAMitadDeCamino`, porque la conexión no llegó a abrirse (inferido: el test no llegó a crear el esquema). Después el servidor volvió a aceptar TCP (5/5). Relanzadas filtradas las 25 clases que fallaron.
- 03/12 · Filtradas las 25 clases que fallaron: `Correctas! - Con error:     0, Superado:   212, Omitido:     0, Total:   212, Duración: 15 m 44 s`. Lanzada la corrida completa final.
- 03/12 · Suite completa final sobre `b168760`: `Correctas! - Con error:     0, Superado:  1124, Omitido:     0, Total:  1124, Duración: 25 m 24 s`.
- 03/12 · API (`Backend contra: Database=lacentral_demo`, :5181) y frontend (:4200) de `b168760` arriba. Visto solo el ingreso, en tema oscuro y claro, con logo. `/fondo-hex.jpg` da 404 (ya anotado como faltante). Se creó `.claude/launch.json` (sin versionar, sin claves) en el worktree de la sesión.

**BLOQUEADO EN:** que Javi inicie sesión en el panel del navegador (la clave de la demo no está en el repo ni en esta máquina) para recorrer las pantallas y compras registradas.
- 03/12 · Recorrido contra `lacentral_demo` con `operador.demo` (sesión iniciada por Javi), tema claro; compras y comparador también en oscuro. Artículos y ficha (`LC-000021`, alícuota 21 %, «Cambiar alícuota»); compras registradas (18 filas, Totales y Anular; Totales de `0137-00025630`: neto 121.066,88, IVA 21 % 25.424,04, percepciones 6.860,40, total 153.351,32; Anular abre el modal y se cerró con Esc); factura de compra con dos líneas sin guardar (10,5 % sobre 2.000 = 210; 21 % sobre 1.000 = 210; total 3.420); clientes, proveedores, nota de crédito, notas registradas (1 fila), vinculación, comparador (`LC-000021`: «Sin proveedores»), íconos del menú. Todas las llamadas /api en 200. No se registró, anuló ni modificó nada.
- 03/12 · Observado, sin tocar: «Corregir destino» no aparece para operador (es solo de ADMINISTRADOR en el código); el panel de totales sale debajo de la tabla, fuera de la vista; la tabla de líneas de la factura pide desplazamiento horizontal a 1366 px; elegir proveedor volvió el tipo a «Elegí»; los textos «A · suma 21 % de IVA» y, en nota de crédito, «se suma 21 % de IVA» conviven con la alícuota por línea.

**BLOQUEADO EN:** que Javi entre con `admin.demo` para ver «Corregir destino».
- 03/12 · Con `admin.demo` (sesión iniciada por Javi), a 1366 px: la celda de acciones muestra Totales, Corregir destino y Anular en una línea, sin desborde de la tabla. «Corregir destino» de `0137-00025630` abre el modal con «Toda la factura a», las dos líneas con su destino, el aviso de stock, Guardar y Cancelar; cerrado con Esc, sin guardar (última llamada: `GET /api/facturas-compra/18/destino` 200). En este modal los botones van a la izquierda y «Guardar» primero; en «Anular», a la derecha y «Cancelar» primero.
- 03/12 · Entorno bajado: API y frontend detenidos, `.claude/launch.json` del worktree borrado.
- 03/12 · Quedó abierto: Firefox y Safari; esquemas `pr110_test_*` que el corte de la primera corrida pueda haber dejado en `lacentral_test` (sin revisar); las observaciones del recorrido; este cambio de la bitácora, sin commit.

## 03/12/2026 · correcciones del cierre del Sprint 7 (observaciones del recorrido)

**Instrucción recibida (verbatim):**
> OK para corregir las observaciones 1 a 6. Ejecutá la spec que sigue (te la pego abajo) con
> estas aclaraciones de lo que ya viste en el recorrido:
>
> 1) Bitácora: tenés mi OK para commitear el docs/sprint07/BITACORA.md que quedó modificado,
> pero SOLO en una rama aparte: `docs/sprint07-cierre-recorrido`, salida de develop, con
> Conventional Commit `docs(sprint07): ...`. Sin push todavía. Hacelo primero, para que las
> ramas de las correcciones salgan de develop limpio y no arrastren ese cambio.
> 2) Esquemas huérfanos: revisá en lacentral_test si quedaron esquemas `pr110_test_*` del corte
> de conexión. Solo listalos (nombre y antigüedad). NO borres nada; decido yo.
> 3) La compra con emisión en 2066 (número «a 999 96999») en lacentral_demo: pasame la consulta
> para ubicarla y decirte qué hacer. No la modifiques.
> 4) Observación 5: ya viste el comportamiento. Confirmame en el informe si el tipo se pisaba
> también cuando el proveedor SÍ tenía tipo habitual, o solo cuando no lo tenía.
> 5) Al terminar cada rama, informe: archivos, tests rojo->verde, resultados y lo no verificado.
> Sin commit ni push de las correcciones hasta mi OK.
>
> SPEC · Correcciones del cierre del Sprint 7 (observaciones del recorrido en navegador)
> Reglas de siempre (CLAUDE.md): rama desde develop, sin rebase, sin --force, sin commit ni push sin mi OK, merge commit, nada contra la base `lacentral`, TDD en backend o lógica. Bitácora y ESTADO al día.
> RAMAS: fix/s7-observaciones-front -> obs. 1 a 5 (solo frontend). feature/factura-fecha-emision-futura -> obs. 6 (backend + mensaje en pantalla). Preguntame el número de issue/HU o proponé crear uno; no inventes el número.
> OBS. 4: la opción «A · suma 21 % de IVA», su ayuda y «se suma 21 % de IVA» de la nota de crédito: reescribir para que no afirmen 21 % fijo (D-S7-29/D-S7-27).
> OBS. 5: Decisión mía: solo proponer el tipo si está vacío y el proveedor tiene habitual. No tocar la rama desdePdf. Revisá cambiarTipo (99- del B). Tests: vacío+habitual propone; ya elegido no se pisa; sin habitual no borra.
> OBS. 1: alinear el modal «Corregir destino» a la convención mayoritaria de botones; no tocar los demás; mostrar la convención.
> OBS. 2: que al apretar «Totales» el panel entre en la vista (scrollIntoView) o se muestre arriba. Proponé la opción antes de implementarla.
> OBS. 3: reducir anchos/padding antes de agregar scroll; si no entra legible, scroll contenido en la tabla, y decirlo. No sacar columnas.
> OBS. 6: rechazar FechaEmision posterior a hoy, sin tolerancia, con Result Invalido y mensaje claro, sin excepciones. «Hoy»: el reloj que ya exista en UseCases; si no hay, decime antes de crear una abstracción; ojo con la zona horaria de Argentina. Tests: hoy ok; ayer ok; mañana Invalido; 2066 Invalido; no persiste nada; integración contra lacentral_test si hay una que extender. Frontend: el 400 en errorRegistro y el campo fecha marcado. REPORTAR (no decidir) imputación, PDF, nota de crédito y corregir destino. El dato de la demo no se corrige: pasar la consulta.
> VERIFICACIÓN: compilar (0 errores), filtradas de lo tocado + frontend completo. Suite completa de backend solo en la rama del backend y una vez, al final. Recorrido contra lacentral_demo sin guardar correcciones ni anulaciones reales. Informe final: archivos, rojo->verde, resultados y lo no verificado. Sin commit ni push hasta mi OK.

**Plan:** 1. commit de la bitácora en `docs/sprint07-cierre-recorrido`. 2. leer código, tests y reloj. 3. listar esquemas y consulta 2066. 4. obs. 4 y 5. 5. obs. 1 y 3, propuesta de la 2. 6. obs. 6 con TDD (en el worktree de la sesión). 7. compilar, pruebas, navegador. 8. informe.

**Estado:** terminada
- 03/12 · `git fetch`: `origin/develop` sin commits nuevos. Bitácora anterior commiteada en `docs/sprint07-cierre-recorrido` (sin push). Ramas `fix/s7-observaciones-front` (carpeta principal) y `feature/factura-fecha-emision-futura` (worktree de la sesión), las dos desde `develop` `b168760`.
- 03/12 · Preguntas respondidas por Javi: obs. 2 con `scrollIntoView`; «hoy» = fecha de `DateTime.UtcNow` menos 3 h, sin abstracción nueva; obs. 6 sin issue: redactar uno.
- 03/12 · `lacentral_test` (solo lectura, `lacentral_javi`): quedan 3 esquemas `pr110_test_*` y `demo_ensayo_c3`, los cuatro de `lacentral_santi`; las corridas de hoy usaron `lacentral_javi`, así que ninguno es del corte. Sin fecha de creación (`track_commit_timestamp` off, `pg_stat_file` sin permiso). No se borró nada. `lacentral_demo`: la compra de 2066 es `factura_compra.id` 16 (Expoyer, manual, `operador.demo`, 1 línea, registrada el 10/11). No se modificó.
- 03/12 · Obs. 4 y 5 (`fix/s7-observaciones-front`): textos sin 21 % fijo; el habitual se propone solo con el tipo vacío. Rojo 3 FAILED, 99 SUCCESS. Obs. 1 y 2: «Cancelar» y «Guardar» al final; el panel de totales entra en la vista. Rojo 2 FAILED, 30 SUCCESS; verde en compras, factura y nota de crédito: `TOTAL: 186 SUCCESS`. Sin commit.
- 03/12 · Obs. 6 (`feature/factura-fecha-emision-futura`, worktree de la sesión): rojo backend `Con error: 3, Superado: 15, Total: 18` (la futura se registraba, 201); verde filtradas `Correctas! - Con error:     0, Superado:   185, Total:   185`; build 0 errores. Pantalla: rojo 2 FAILED; frontend completo de esa rama `TOTAL: 492 SUCCESS`. Falta la suite completa de backend. Sin commit.

**BLOQUEADO EN:** que Javi inicie sesión en `localhost:4200` para medir la obs. 3 y hacer el recorrido.
- 03/12 · Javi inició sesión (`admin.demo`). Obs. 3: la tabla de líneas de factura pasa de 1182 a 982 px a 1366 px (entra sin scroll, con valores largos y etiquetas «Revisar»); estilos solo en `table.lineas.compra`, sin flechas en sus campos numéricos; ninguna columna sacada. El Edit sobre la carpeta principal quedó bloqueado por la sesión: la rama de front pasó al worktree por stash.
- 03/12 · Recorrido contra `lacentral_demo`, sin guardar nada: obs. 1 (modal cerrado con «Cancelar»), obs. 2 (panel a la vista), obs. 4 (textos nuevos), obs. 5 (sin habitual no borra B ni 99; los dos casos con habitual, simulados en el componente: ningún proveedor de demo tiene habitual), obs. 6 (`POST /calculo` 400, mensaje y campo Emisión marcado).
- 03/12 · Suites: frontend en la rama de front `TOTAL: 492 SUCCESS`; backend completa en la rama de la fecha (`b168760` + cambios sin commitear) `Correctas! - Con error:     0, Superado:  1129, Omitido:     0, Total:  1129, Duración: 21 m 1 s`.
- 03/12 · La regla de emisión futura NO alcanza: fecha de imputación (sin tope), nota de crédito (sin control), corregir destino (no toca fechas). El PDF registra por el mismo caso de uso, así que sí.

**BLOQUEADO EN:** el OK de Javi para commitear y pushear las dos ramas y para crear el issue de la obs. 6.

## 03/12/2026 · commits, issue de la obs. 6 y tres pedidos antes del informe final

**Instrucción recibida (verbatim):**
> commitea las dos ramas y creá el issue

> Va bien. Todavía no cierra nada hasta que llegue el informe final. Antes de eso, hay tres cosas para pedirle a ese chat.
> 1. Obs. 5, los casos simulados. Ningún proveedor de la demo tiene tipo habitual, así que la prueba en el navegador no los cubre. Por eso los tests del spec del componente tienen que cubrir los tres casos: tipo vacío con habitual propone, tipo ya elegido no se pisa, y proveedor sin habitual no borra. Que en el informe diga cuáles tests son y que pasaron de rojo a verde. En la pantalla solo vio el tercer caso. La pregunta que le hice, si antes se pisaba también con tipo habitual, no la respondió.
> 2. Stash. La bitácora y la rama de front quedaron guardadas en un stash. Eso es frágil, porque un `git stash clear` o un `drop` los pierde. Pedile que no los deje así: primero que commitee la bitácora en `docs/sprint07-cierre-recorrido` y después que commitee el front en `fix/s7-observaciones-front`, siempre desde develop y sin push. Esas son las ramas de la spec y quedan para tu OK. Después recién se descarta el stash.
> 3. Obs. 3, el CSS. Quitar las flechas de los campos numéricos de esa tabla está bien, pero tiene que estar acotado a esa tabla y no ser un estilo global. Que lo confirme en el diff. Es la única observación que cambia comportamiento de entrada del usuario.
> En la obs. 6 vio el 400 al pedir el total, pero falta verlo en el registro real. El informe final tiene que traer:
> * Los tests rojo→verde del caso de uso: hoy, ayer, mañana y 2066.
> * Qué reloj usó para «hoy», y cómo resolvió la zona horaria de Argentina.
> * Si la regla corresponde también a la fecha de imputación, al flujo de PDF, a la nota de crédito y a corregir destino. Eso lo reporta, no lo decide.
> * La consulta que ubica la compra de 2066 en `lacentral_demo`, sin modificarla.
> Cuando termine la suite completa del backend, pasame la línea final (`Correctas! - Con error: 0, Superado: N, Total: N`), el informe y los links de los PRs. Los reviso como siempre: primero el de front y después el de la fecha de emisión.

**Plan:** 1. issue. 2. commits en las tres ramas, sin push. 3. comprobar que los tests de la obs. 5 discriminan y que el CSS está acotado. 4. ver el registro real con emisión futura. 5. informe; push y PR solo con el OK.

**Estado:** terminada
- 03/12 · `git fetch`: `origin/develop` sin commits nuevos. Issue #230 creado. Commits sin push: front `6579c53`, fecha `436d2ba`; la bitácora y el ESTADO van en `docs/sprint07-cierre-recorrido`. No quedan cambios solo en stash.
- 03/12 · Obs. 5: tests discriminan. Sin la propuesta: `TOTAL: 5 FAILED, 34 SUCCESS` (incluye «propone B y precarga 99»); con el código de `develop`: `TOTAL: 3 FAILED, 36 SUCCESS` (los dos de no pisar/no borrar y el de cambiar de proveedor); restaurado: 39 SUCCESS. Obs. 3: todos los selectores nuevos de las flechas empiezan en `table.lineas.compra`, clase que solo lleva la tabla de factura de compra.

**BLOQUEADO EN:** que Javi inicie sesión en `localhost:4200` para ver el rechazo en el registro real (obs. 6).
- 03/12 · Javi inició sesión. Obs. 6 en el registro real (rama de la fecha, `lacentral_demo`): formulario cargado en pantalla con emisión 22/04/2066 y `confirmar()` invocado desde la consola, porque «Confirmar y registrar» no aparece si el total fue rechazado. `POST /api/facturas-compra` 400, mensaje y campo marcado; lectura posterior: 0 facturas con el número de prueba y la única futura sigue siendo la id 16.
- 03/12 · Mutación `>` a `>=` en el caso de uso: `Con error: 1, Superado: 92, Total: 93` (cae `EmisionDeHoyOAyer_Registra(dias: 0)`); restaurado 93/93.

**BLOQUEADO EN:** el OK de Javi para pushear las tres ramas y abrir los PR.

## 03/12/2026 · push, verificador-tdd en la rama de la fecha y PR

**Instrucción recibida (verbatim):**
> Sí, pusheá. Antes de abrir el PR de la fecha, corré el `verificador-tdd` sobre esa rama. Es una regla de negocio nueva y es el tipo de cambio donde una mutación puede sobrevivir. El `auditor-persistencia` no hace falta, porque la regla está en el caso de uso y no toca repositorios.
> Orden sugerido de los PR contra develop:
> 1. Front (`6579c53`).
> 2. Fecha (`436d2ba`), con `Closes #230` si ese issue corresponde a esta regla.
> 3. Docs al final, porque registra lo que se mergeó.
> Las tres ramas salen de develop, así que no deberían pisarse. Si el PR de docs toca `BITACORA.md` o `ESTADO.md` después de que entren los otros, puede aparecer el conflicto de siempre en esos dos archivos. Se resuelve conservando los dos lados.
> Sobre el informe, para tener en cuenta:
> * MEDIO, el reloj. `DateTime.UtcNow.AddHours(-3)` funciona hoy, pero el borde de las 21 a las 24 h no se puede probar con hora fija. .NET 10 trae `TimeProvider` en la librería base, sin paquetes nuevos, así que usarlo no rompe la regla de que UseCases no dependa de nada. Se registra explícito en `Program.cs`, y en los tests se usa un reloj falso. Es un cambio chico y conviene hacerlo antes del PR. Si preferís dejarlo, anotalo como deuda en #230. La decisión es tuya.
> * Fecha de imputación y nota de crédito. No les agregues la regla por inercia. Una imputación contable futura puede ser legítima y la fecha de la nota de crédito no está definida en ninguna HU. Conviene preguntárselo a Santi, o a Sergio vía Santi, y dejarlo en #230 como pregunta abierta.
> * Flujo de PDF. Ya queda cubierto porque pasa por el mismo caso de uso. Si el PDF trae una fecha futura por error de lectura, el operador va a recibir el 400 al confirmar; probá que el mensaje se entienda en ese flujo.
> * Compra de 2066 (id 16). Es de la demo. No la anules desde la pantalla, porque anular mueve stock y costo. Si te molesta para la defensa, corregí `fecha_emision` con un `UPDATE` a mano, solo sobre `lacentral_demo`; si no, dejala. Después de cualquier cambio, ejecutá la consulta de nuevo para confirmar que no queda ninguna con emisión futura.
> * Obs. 5, las pruebas. Está bien que el primer caso (tipo vacío con habitual) no haya pasado de rojo a verde: ya funcionaba, y mostrar que falla si se rompe la propuesta cubre lo mismo. Las pruebas del caso con habitual en pantalla siguen siendo simuladas, así que el review va a pivotar sobre los tests del componente.
> Después del push, pasame los links de los PR y los reviso en ese orden.

**Plan:** 1. fetch y push del front, PR. 2. `TimeProvider` con TDD y test del flujo PDF en la rama de la fecha. 3. suite completa y `verificador-tdd`. 4. push y PR de fecha y docs. 5. pregunta abierta en #230. La compra de 2066 se deja como está.

**Estado:** terminada
- 03/12 · `git fetch`: `origin/develop` sin commits nuevos. Reloj: se pasa a `TimeProvider`.
- 03/12 · Front pusheado: PR #231 (`6579c53`).
- 03/12 · Rama de la fecha: `TimeProvider` (`6d404ce` en rojo, 4 de 96; `7256528`, 96/96), test del flujo PDF (`5532668`). Suite 1132/1132. `verificador-tdd` ronda 1: NO APTO, dos mutaciones vivas (botón sin rehabilitar tras el 400; guarda fuera del cálculo del total). `268e7eb`, solo tests: suite `Con error: 0, Superado: 1133, Total: 1133`, FE 495/495. Ronda 2: APTO. Corrido sobre un clon local aislado (R1 aborta con el worktree de la sesión). PR #232, `Closes #230`.
- 03/12 · #230: comentadas las preguntas abiertas (imputación y nota de crédito). La compra de 2066 de `lacentral_demo` se deja como está.
- 03/12 · PR de docs: este. Queda abierto: review y merge de #231, #232 y este, en ese orden.

## 04/12/2026 14:30 · fixes de la auditoría del 04/12 (SPEC-FIXES-AUDITORIA-2026-12-04), noche sin Lauti

**Instrucción recibida (verbatim):**
> Soy Lauti. Trabajá toda la noche sin esperarme: no voy a estar hasta mañana. Seguí CLAUDE.md al pie de la letra (bitácora con esta instrucción verbatim, ESTADO antes de cada push, política de pruebas, verificadores, un PR por tema, nada de rebase).
>
> TAREA: resolver docs/sprint07/SPEC-FIXES-AUDITORIA-2026-12-04.md (base auditada develop @ b168760). Leelo entero primero. Orden: T1 → F1 → F2 → F3 → F4 → F5 → F6 → sección 4 (docs).
>
> REGLAS DE ESTA NOCHE:
> 1. Antes de cada tarea: git fetch y comparación con origin/develop. Rama fix/… (o chore/… para T1) desde develop actualizado. Un PR por ítem; F6 un PR por tema o anotado como deuda en el ESTADO si no vale un PR.
> 2. Cada bug se reproduce primero con una prueba en rojo por un camino real, en un commit aparte. Si no se reproduce, no se arregla: anotalo en la bitácora y seguí con el siguiente.
> 3. Lo que toque persistencia: PostgreSQL real y relectura con un contexto nuevo. Sin cambios de esquema, sin migraciones, sin tocar LaCentral.Data/Models/.
> 4. Pruebas: unitarias y PostgreSQL filtradas mientras trabajás. Suite completa una sola vez por PR, sobre su último commit. Antes de la suite completa, fijate que nadie más esté corriendo contra lacentral_test (sesiones activas de otras máquinas); si hay, esperá y mientras tanto seguí escribiendo código de la tarea siguiente. Nunca dos suites ni dos verificadores a la vez.
> 5. Verificadores: al cerrar cada PR, verificador-tdd y, si toca backend, auditor-persistencia, acotados a los commits del PR y con hash, línea literal y conteo de la suite. Sacá los worktrees antes. Cada NO APTO lo arreglás vos, hasta 3 rondas.
> 6. NO mergees nada. Los PR quedan listos para que los revisen Santi o Javi.
> 7. T1: escribí backend/db/demo/sembrar_comparador_demo.sql y su sección del README con todas las reglas del spec, pero NO lo apliques: lo aplica Santi o Javi con el rol dueño. Lo mismo el GRANT del Paso 0. Dejá los dos en una sección «PARA SANTI» de la bitácora, con el bloque fish listo para pegar (su máquina usa fish y entra a la base con: ssh atiz@arch docker exec -i lacentral_db psql -U lacentral -d lacentral_demo -v ON_ERROR_STOP=1). Nunca nada contra lacentral ni lacentral_test fuera de los esquemas de prueba.
> 8. Sección 3 (D1 a D5): NO se programa. Juntá las preguntas en «PREGUNTAS PARA SANTI» del ESTADO, cortas y de negocio, y seguí.
> 9. Si algo te bloquea (permisos, base caída, una regla que falta), escribí BLOQUEADO EN en la bitácora y pasá a la tarea siguiente. No te quedes esperando.
> 10. Para ahorrar contexto: graphify antes de abrir archivos, salidas largas filtradas, no releas lo que ya está en la bitácora.
> 11. Si lacentral_test no responde (la Arch está offline en Tailscale), no te frenes: hacé primero lo que no necesita base (F4, F5, la parte de pantalla del F2, el script de la T1, las unitarias de F1 y F3) y dejá las pruebas PostgreSQL escritas y anotadas como «falta correr». Cada media hora probá de nuevo la conexión; cuando vuelva, corré lo pendiente en orden. Los PR que dependan de pruebas contra la base quedan en borrador hasta que pasen.
>
> AL TERMINAR, un solo mensaje con: cada ítem del spec y su estado (PR número, APTO, suite; o «no se reprodujo»; o deuda), los bloques PARA SANTI pendientes y las PREGUNTAS PARA SANTI.

**Plan:**
1. T1 `chore/demo-comparador-mock`: script `sembrar_comparador_demo.sql` + README, sin aplicar; GRANT y bloque fish en «PARA SANTI».
2. F1 `fix/costo-al-anular-compra-posterior`: rojo (unitaria + PostgreSQL A/B), fix en `CostoAlAnular` y repositorio.
3. F2 `fix/validacion-terceros`: rojos HTTP por fila de la tabla, validación en casos de uso, `maximo` en el formulario.
4. F3 `fix/buscar-cliente-cuit-sin-guiones`: rojo PostgreSQL, CUIT canónico; revisar proveedores.
5. F4 `fix/comparador-pedido-viejo`: spec con respuestas invertidas, cancelar el anterior (y `cargarFicha()`).
6. F5 `fix/factura-compra-ficha-error`: spec alta 2xx + ficha en error.
7. F6: un PR por tema o deuda en el ESTADO.
8. Sección 4 (docs) y «PREGUNTAS PARA SANTI» (D1–D5) en el ESTADO.

**Estado:** en curso
- 14:30 · Bloque anterior «03/12/2026 00:44 · #226, #227 y #228» sigue «en curso» aunque los tres están en `develop` (`b168760`); el spec pide confirmarlo con quien lo abrió: no lo cierro.
- 14:30 · `git fetch`: `origin/develop` = `b168760`, sin commits nuevos. Sin worktrees extra.
- **BLOQUEADO EN:** la Arch figura `offline, last seen 1h ago` en `tailscale status`: sin `lacentral_test`. Sigo con lo que no necesita base (regla 11) y pruebo la conexión cada media hora.
- **BLOQUEADO EN:** no hay `gh` en esta máquina (ni en el PATH ni en `Program Files`): puedo pushear ramas pero no abrir PRs. Dejo cada rama pusheada con su cuerpo de PR en `docs/sprint07/prs/<ítem>.md` (un archivo por rama, para que no choquen); abrirlos depende de Lauti, Santi o Javi.
- 14:45 · Docker Desktop de esta máquina arrancado: PostgreSQL 18 local descartable (`pg_noche_t1`, puerto 55432, base `lacentral_demo` LOCAL, no la del equipo) con `base_completa.sql` + 01 a 17 (el 03 corta como corresponde: no hay columnas fantasma). Sirve para probar SQL sin la Arch; no reemplaza a `lacentral_test`.
- 15:20 · **T1** (`chore/demo-comparador-mock`): `backend/db/demo/sembrar_comparador_demo.sql`, `medir_comparador_demo.sql` y la sección 5 del README. NO aplicado en la demo (regla 7). En la base local, con una siembra que imita `sembrar_demo.cs` (mismos nombres, proveedores y patrón de códigos, más un proveedor «real» con LC-000017 vinculado): la primera corrida deja 53 filas y el NOTICE de los 6 casos; la segunda, `diff` vacío de `proveedor_articulo`, `scrape_corrida`, historial, códigos y URL. Guardas probadas: base `postgres` → «solo corre en lacentral_demo»; sensor vinculado a un catálogo → corta. La prueba local encontró dos errores del script antes del commit (`vencido` NULL para artículos sin caso; `CASE … THEN` dentro de un `IF` de PL/pgSQL).
- 15:20 · **T1 · medición local** (no es la demo): 100.000 renglones en un proveedor, LC-000017 con 4 códigos → `Execution Time: 68.887 ms`, `Buffers: shared hit=20398`. El plan entra por `proveedor_id` y filtra `upper(btrim(codigo))` renglón por renglón: recorre el catálogo entero del proveedor por cada código. En la netbook y con caché fría va a ser peor. Lo decide el equipo (índice por expresión = cambio de esquema).

### PARA SANTI · T1 (04/12/2026) · aplicar en `lacentral_demo` con el rol dueño

Nada de esto se aplicó. Desde la raíz del repo, en fish, con la rama pusheada (`git fetch` antes). Los tres van **solo** contra `lacentral_demo`; el script tiene guarda.

```fish
git fetch origin

# 1. GRANT del Paso 0 (la app de la demo corre como lacentral_santi; ESTADO, «Permiso de la demo»)
echo "GRANT SELECT ON proveedor_articulo, scrape_corrida TO lacentral_santi;" | ssh atiz@arch docker exec -i lacentral_db psql -U lacentral -d lacentral_demo -v ON_ERROR_STOP=1

# 2. Datos del comparador: dos veces. La primera termina en «TODO OK» con la lista de casos;
#    la segunda tiene que dar el mismo NOTICE sin insertar nada.
git show origin/chore/demo-comparador-mock:backend/db/demo/sembrar_comparador_demo.sql | ssh atiz@arch docker exec -i lacentral_db psql -U lacentral -d lacentral_demo -v ON_ERROR_STOP=1
git show origin/chore/demo-comparador-mock:backend/db/demo/sembrar_comparador_demo.sql | ssh atiz@arch docker exec -i lacentral_db psql -U lacentral -d lacentral_demo -v ON_ERROR_STOP=1

# 3. Medición (solo lectura, termina en ROLLBACK). Pasame «Execution Time» y las líneas de Buffers.
git show origin/chore/demo-comparador-mock:backend/db/demo/medir_comparador_demo.sql | ssh atiz@arch docker exec -i lacentral_db psql -U lacentral -d lacentral_demo -v ON_ERROR_STOP=1
```

Después: recorrer en el navegador la tabla de la sección 5 del README, en vista Compra y Venta, y anotar qué se vio.
- 14:39 · Las pruebas `[PostgreSqlFact]` corren contra una `lacentral_test` LOCAL (mismo esquema 01 a 17, en el contenedor descartable) con `LACENTRAL_TEST_PG` solo en el comando: `CatalogoProveedorPostgreSqlTests|PostgreSqlSeguridadTests` 17/17. Uso eso para ver rojos y verdes; **los conteos que valen para los PR son los de la Arch** y quedan «falta correr» hasta que vuelva.
- 14:39 · **Corrección:** las horas «14:45» y «15:20» de las líneas de T1 de arriba están mal (las estimé en vez de leer el reloj); todo eso pasó entre 14:30 y 14:38. Desde acá, cada hora sale de `date`. La Arch sigue `offline, last seen 1h ago`; `origin/develop` sin cambios.
- 14:41 · **F1** (`fix/costo-al-anular-compra-posterior`): reproducido. `CA002_Anular_SiHayUnaCompraPosteriorValidaAlMismoCosto_QuedaElActualYElProveedorDeLaPosterior` (PostgreSQL, caso de uso y repositorios reales, relectura con contexto nuevo) en rojo contra la base local: `Expected: 100 / Actual: 50,00`. Falta correrla en la Arch.
- 14:42 · **F1** arreglo: `CostoAlAnular.Decidir` no cambia el costo si `HayCompraPosterior` (solo con costo previo guardado; las líneas anteriores al 13 siguen como v1.1, con test). El repositorio lo calcula: registro no anulado de otra factura posterior por (`fecha`, `id`). Dos unitarias nuevas. `FacturasCompra|NotasCreditoCompra` contra la base LOCAL: `Con error: 0, Superado: 480, Total: 480`. Falta: Arch, suite, verificadores.
- 14:46 · **F2** (`fix/validacion-terceros`): reproducido. `TercerosValidacionApiPostgreSqlTests` (HTTP con `WebApplicationFactory` y PostgreSQL, relectura con contexto nuevo), una o más por fila de la tabla del spec: contra la base LOCAL `Con error: 17, Superado: 0, Total: 17`, las 17 con `Actual: InternalServerError`. Pantalla: `terceros.spec.ts` «F2 · cada teléfono…» rojo, `Expected -1 to be 60` / `-1 to be 120`. Falta correr las HTTP en la Arch.
- 14:55 · **F2** arreglo: `ValidacionTerceros` (UseCases/Comun) con los límites de la base, llamada desde alta y modificación de clientes y proveedores; condición fiscal contra la lista del CHECK en `ClienteValidaciones`; `maximo` 60/120 en teléfonos y direcciones y `maxlength` en los ítems multivaluados del formulario compartido. Fixtures que usaban datos que la base rechaza (`30111111118`, `Responsable Inscripto`, `RI`) pasados al formato real. Base LOCAL: `Cliente|Proveedor|Terceros|CicloCompleto` `Con error: 0, Superado: 328, Total: 328`; FE terceros + formulario `TOTAL: 36 SUCCESS`.
- 14:56 · **F2:** el primer push (`ca6f87f`) salió sin el commit de ESTADO (faltaba la carpeta `prs/` en esta rama y el commit de docs falló). Contra la regla «ESTADO antes del push»; lo corrijo en el push siguiente, con ESTADO y cuerpo del PR.
- 14:57 · **F3** (`fix/buscar-cuit-sin-guiones`): reproducido en clientes **y en proveedores** (`ProveedorRepositorio.BuscarAsync` con `porCuit` tiene el mismo `== texto`). `BusquedaPorCuitPostgreSqlTests` contra la base LOCAL: `Con error: 2, Total: 2`, `«27314159265»: 0 resultado(s)` en los dos.
- 14:57 · **F3** arreglo: los dos repositorios arman `NN-NNNNNNNN-N` con los 11 dígitos y comparan contra eso; los datos no se tocan. Base LOCAL: `Busqueda|ClienteRepositorio|ProveedorRepositorio|ConsultarCliente|ConsultarProveedores|CicloCompleto` `Con error: 0, Superado: 48, Total: 48`.
- 14:59 · **F4** (`fix/comparador-pedido-viejo`): reproducido. Comparador: `Expected $[0] = 50 to equal 60` y `'500.00' to contain '600'` (precios de A bajo B). Artículos (`cargarFicha`): ficha e historial quedan de LC-000007 tras abrir LC-000008. FE `TOTAL: 2 FAILED, 19 SUCCESS`.
- 15:00 · **F4** arreglo `5dd69de`: comparador y `cargarFicha` guardan la suscripción y la cancelan al elegir otro (patrón de `compartido/listado.ts`). FE comparador + artículos `TOTAL: 41 SUCCESS`. **Suite FE completa sobre `5dd69de`: `TOTAL: 490 SUCCESS`.** Backend sin cambios: no se corre (no aplica).
- 15:01 · **F5** (`fix/factura-compra-ficha-error`): reproducido. `factura-compra-fco06.spec.ts`: alta 2xx + ficha 500 → sigue el formulario, `Expected true to be false` en `registrando`, sin «registrada»; ficha 500 al elegir artículo → `Expected undefined to be truthy` (ningún aviso).
- 15:02 · **F5** arreglo `e5a69ea`: al responder el alta se muestra «registrada» y se libera `registrando`; las fichas se leen aparte con error visible (`role="alert"`). `elegirArticulo()` informa el error de la ficha. FE factura-compra `TOTAL: 102 SUCCESS`. **Suite FE completa sobre `e5a69ea`: `TOTAL: 490 SUCCESS`.** Backend sin cambios.
- 15:03 · **F6 · URL** (`fix/url-referencia-solo-http`): reproducido con unitarias de los casos de uso (Moq: es lógica de validación, no persistencia): `javascript:`, `file:` y `ftp:` pasan en alta y modificación. `Con error: 6, Superado: 11, Total: 17`.
- 15:04 · **F6 · URL** arreglo `01d6dff`: `Proveedor.EsUrlReferenciaValida` (absoluta y http/https), usada en alta y modificación. `Base!=PostgreSQL&Proveedor` `Con error: 0, Superado: 144, Total: 144`. Toca backend: suite completa y auditor cuando vuelva la Arch.
- 15:04 · **F6 · RestablecerContrasena ignora el bool:** NO se reproduce. `UsuarioRepositorio.ActualizarAsync` devuelve `false` solo si la fila desapareció entre la lectura y la escritura, y no hay borrado de usuarios en `Data` ni en `Api` (la baja es lógica; `grep` sin `Remove`/`ExecuteDelete`/`DELETE` sobre usuario). Sin camino real, no se arregla (regla 2). Rama local descartada sin commits.
- 15:04 · **F4: verificador-tdd APTO** (ronda 1). Rojo por aserción en `f025617`; 8 mutaciones sobre `5dd69de`, las 8 muertas; aceptó la suite FE 490/490. Su aviso del árbol principal en otra rama era esta sesión trabajando en F6, no otra persona.
- 15:05 · **Sección 4 y sección 3** (`chore/docs-auditoria-2026-12-04`): ESTADO «PRÓXIMA SESIÓN» sin la cola ya mergeada (todo de #216 a #229 está en `b168760`); `CLAUDE.md` «Estado del sprint» apunta a `docs/sprint07/ESTADO.md`; «PREGUNTAS PARA SANTI · 04/12» (D1 a D5, medición de T1, bloque abierto del 03/12) y «Deuda · F6» en el ESTADO. El bloque del 03/12 00:44 NO se cerró: queda como pregunta.
- 15:11 · **F5 · verificador ronda 1: NO APTO.** Sobrevivía M3 (las fichas del `update` reemplazadas por `[]`): ningún test miraba la tabla después de registrar. Arreglo `b0c24f6`: test del camino de éxito que afirma la fila con la ficha de la API. Con M3 aplicada a mano: `Expected undefined to contain 'A1'`, `TOTAL: 1 FAILED, 39 SUCCESS`; revertida. **Suite FE completa sobre `b0c24f6`: `TOTAL: 491 SUCCESS`.** M10 y M11 (guardas viejas de `elegirArticulo`, solo reindentadas) quedan como deuda en el ESTADO.
- 15:13 · **F5: verificador-tdd APTO (ronda 2).** M3 muerta con el test de `b0c24f6` (`Expected 0 to be 1`, `'A1'`, `'85,50'`); aceptó la suite FE 491/491. Señaló sin bloquear que ninguna aserción mira el `sucursalId` de la fila registrada.
- 16:07 · Arch de vuelta a las 15:35 (sondeo); `pg_stat_activity` sin otras sesiones en `lacentral_test`. **F1 contra la Arch:** filtradas `FacturasCompra|NotasCreditoCompra` `Con error: 0, Superado: 480, Total: 480` (7 m 26 s). **Suite completa sobre `3eb208d`: `Correctas! - Con error:     0, Superado:  1127, Omitido:     0, Total:  1127, Duración: 22 m 23 s`.**
- 16:32 · **Revisión pedida por Lauti: la bitácora es de solo agregar.** `git diff --numstat develop origin/<rama>` en las 8 ramas: 0 líneas borradas en todas, y un solo hunk `@@ -2022,0 +2023,N @@` (todo agregado después del final de `develop`). El «+65 −81» que vio Lauti era la diferencia entre las fotos del bloque al cambiar de rama (F5 llevaba 81 líneas agregadas, F1 65), no una reescritura. No se tocó ningún bloque viejo.
- 16:32 · `gh` instalado por Lauti. **PR abiertos contra `develop`:** T1 #234 (borrador), F1 #235 (borrador), F2 #236 (borrador), F3 #237 (borrador), F4 #238, F5 #239, F6·URL #240 (borrador), docs #241. Los borradores pasan a listos cuando tengan suite en la Arch y verificadores APTO.
- 17:13 · **F1 · verificador ronda 1: NO APTO.** Sobrevivían M5 (sin `!h.Anulado`) y M9 (sin `h.ArticuloId == articuloId`) en la consulta `hayPosterior`; también M6 y M11 (desempate por id), y M10 era redundante. Tests `3fb4762` (PostgreSQL): compra posterior anulada, de otro artículo, misma fecha (id mayor) y fecha anterior con id mayor (fechas reescritas como en `sembrar_demo.cs`). Aplicadas a mano contra la base local, M5, M9, M6 y M11 dan `Con error: 1, Total: 9` cada una; revertidas. `5517507`: se saca la condición redundante `h.FacturaCompraId != anulacion.FacturaId` (M10).
- 17:13 · Una primera suite sobre `5517507` dio `Con error: 402` en 3 s: le saqué por error `LACENTRAL_TEST_PG` al shell (`unset`) y las PostgreSQL no tenían conexión. No vale y no se reporta. **Suite completa sobre `5517507`, contra la Arch: `Correctas! - Con error:     0, Superado:  1131, Omitido:     0, Total:  1131, Duración: 23 m 9 s`.**
- 18:44 · **F1 · verificador ronda 2: NO APTO.** Murieron M5, M9, M6 y M11; sobrevivía M12 (`h.Fecha > f.Fecha` → `>=`): faltaba «misma fecha, id menor → no es posterior». Test `c8fc3f0`; con M12 a mano contra la base local, `Con error: 1, Total: 10`; revertida. Señaló, sin bloquear, intermitencia de `CostoPrevioPostgreSqlTests` contra la Arch.
- 18:44 · Suite sobre `c8fc3f0`: `Con error: 1, Total: 1132` en `ArticuloRepositorioTests.Detalle_ExistenciaNegativa…`, por `53300: too many connections for role "lacentral_lauti"` (límite del rol: 10; `pg_stat_activity` sin otras sesiones). Filtrada, `ArticuloRepositorioTests` 10/10. **Suite completa repetida una vez sobre `c8fc3f0`: `Correctas! - Con error:     0, Superado:  1132, Omitido:     0, Total:  1132, Duración: 23 m 52 s`.**
- 18:52 · **F1: verificador-tdd APTO (ronda 3).** M12 muerta con `c8fc3f0` (`Expected: 100 / Actual: 120,00`); aceptó la suite 1132/1132. Sigue el auditor.
- 18:53 · **F1: auditor-persistencia APTO.** Sin hallazgos (ids generados, relectura con contexto nuevo, sin InMemory, la consulta nueva corre en la misma unidad de trabajo después de marcar anulado el historial). **#235 fuera de borrador: listo para review.**
- 19:26 · **F2 contra la Arch:** filtradas `Cliente|Proveedor|Terceros|CicloCompleto` `Con error: 0, Superado: 328, Total: 328` (7 m 2 s). **Suite backend sobre `b548b23`: `Correctas! - Con error:     0, Superado:  1156, Omitido:     0, Total:  1156, Duración: 24 m 33 s`. Suite FE completa sobre `b548b23`: `TOTAL: 489 SUCCESS`.** Siguen verificador y auditor.
- 20:13 · **F2 · verificador ronda 1: NO APTO.** Sobrevivían: sin ancla `^` en el CUIT, `{8}` → `{7,8}`, y sacar `EXENTO` de la lista. Tests `197d962`: CUIT con texto delante y con 7 dígitos, y las cinco condiciones del CHECK aceptadas; con cada mutación a mano, `Con error: 1, Total: 22`; revertidas. El verificador marcó además que en .NET `$` acepta un salto de línea final y el CHECK no: probado por HTTP, **no llega a la base** (el alta lo corta el DTO de 13; la modificación, el largo de `ClienteValidaciones`; proveedor recorta el CUIT). No se toca producción; queda el test HTTP que lo demuestra (`ModificarCliente_ConCuitYSaltoDeLineaFinal_Es400YNoCambia`).
- 20:13 · **Suite backend sobre `197d962`: `Correctas! - Con error:     0, Superado:  1164, Omitido:     0, Total:  1164, Duración: 24 m 11 s`.** `197d962` no toca `frontend/`: vale la FE 489/489 (y el verificador la corrió sobre `27dfbfa`, mismo frontend: 489).
- 20:16 · **F2: verificador-tdd APTO (ronda 2).** Las tres de la ronda 1 murieron; además mutó el largo de 13 de `ClienteValidaciones` (→ 999) y el test del salto de línea dio 500: confirma que esa guarda es la que lo corta. No bloqueante: `\z` en lugar de `$` cerraría el agujero en origen (anotado como deuda). Sigue el auditor.
- 20:46 · **F2 · auditor-persistencia: NO APTO.** (1) CUIT de cliente vacío o en blanco: se guardaba `""` y `cliente_cuit_formato` lo rechaza (23514, 500); la pantalla manda `null`, por API llega. (2) Menor: `Proveedor_ConTelefonoODireccionMuyLargos_Es400` sin relectura. Rojo `4de528b` (HTTP+PostgreSQL, `""` y `"   "` en alta y modificación: `Actual: InternalServerError`), con la relectura agregada. Arreglo `07ac52d`: en blanco se guarda NULL en alta y modificación de cliente, como el alta de proveedor. Local `Cliente|Proveedor|Terceros|CicloCompleto` 338/338.
- 20:46 · **Suite backend sobre `07ac52d`: `Correctas! - Con error:     0, Superado:  1166, Omitido:     0, Total:  1166, Duración: 23 m 49 s`.** Sin cambios de frontend.
- 22:57 · **F2 · verificador sobre el arreglo del auditor: NO APTO.** C1–C4 y M1–M4 murieron; sobrevivían C5/M5 (`Cuit = null` en alta / modificación): ningún test afirmaba que un CUIT válido llegue a `cuit_cuil`. Test `1596ffa` (HTTP+PostgreSQL, alta y modificación con CUIT válido, relectura); con C5 y M5 a mano contra la base local, `Con error: 1, Total: 1` cada una; revertidas.
- 22:57 · Suites sobre `1596ffa`: la primera, `Con error: 1, Total: 1167` (`PostgreSqlPruebasLimpiezaTests`, 53300); filtrada 8/8. La segunda, `Con error: 2` (`Fco05_PostDesdePdf_201…` y un caso de `Proveedor_ConTelefono…`, los dos 53300: el rol `lacentral_lauti` tiene límite 10 y la suite corre con 5 hilos); filtrados 5/5. **Final, con `-- xUnit.MaxParallelThreads=3` (solo por línea de comandos, sin tocar el repo): `Correctas! - Con error:     0, Superado:  1167, Omitido:     0, Total:  1167, Duración: 41 m 20 s`.** Propuesta para el equipo: subir el límite de conexiones del rol de tests o bajar `maxParallelThreads`.
- 23:00 · **F2: verificador-tdd APTO** sobre el arreglo del auditor (C5 y M5 muertas con `1596ffa`; C1–C5 y M1–M5, todas). Sigue el auditor, ronda 2.
- 23:01 · **F2: auditor-persistencia APTO (ronda 2).** Los dos hallazgos cerrados. Sin probar (no bloquea): modificar un cliente con CUIT a uno en blanco para borrarlo. **#236 fuera de borrador: listo para review.**
- 05/12 00:28 · **F3 contra la Arch:** filtradas `Busqueda|ClienteRepositorio|ProveedorRepositorio|ConsultarCliente|ConsultarProveedores|CicloCompleto` `Con error: 0, Superado: 48, Total: 48`. Suite completa sobre `3822160` (3 hilos): `Con error: 3, Total: 1126`, los tres `Timeout during reading attempt` al mismo tiempo, en clases ajenas; filtrados 3/3. Suite final: `Con error: 8, Total: 1126`, los ocho otra vez `Timeout during reading attempt`, ajenos a F3; filtrados `Superado: 11, Total: 11`. `pg_stat_activity` sin otras sesiones en `lacentral_test` (la netbook comparte recursos con otros contenedores).
- **BLOQUEADO EN:** suite completa de F3: la Arch da timeouts de lectura cada vez más seguido (3 y después 8 por corrida). No es el código (todo lo que falla pasa filtrado), pero sin una corrida completa en verde no hay número para el PR. Dejo un único reintento en 30 min con `-- xUnit.MaxParallelThreads=2`; si vuelve a fallar por timeouts, F3, F6·URL y T1 quedan en borrador y lo decide el equipo (¿bajar `maxParallelThreads` o subir el límite del rol?).
- 05/12 02:03 · Reintento de la suite de F3 (00:58–02:02, `-- xUnit.MaxParallelThreads=2`): `Con error: 10, Superado: 1116, Total: 1126, Duración: 1 h 4 m`; 9 `Timeout during reading attempt` y 1 transitorio, todos en clases ajenas a F3. Con menos hilos empeoró: la Arch está degradada.
- **BLOQUEADO EN:** suites completas contra `lacentral_test`: la Arch no sostiene una corrida completa (3, 8 y 10 timeouts seguidos). Quedan en **borrador**: F3 #237 (filtradas 48/48 en la Arch; falta suite y verificadores), F6·URL #240 (unitarias 144/144; falta suite y verificadores) y T1 #234 (sin código: falta aplicarlo en la demo, «PARA SANTI · T1»). Depende de que la Arch se estabilice (Santi) o de que el equipo baje `maxParallelThreads` / suba el límite de conexiones del rol `lacentral_lauti` (hoy 10).

## 11/12/2026 17:10 · F3 (#237): suite, verificadores y fuera de borrador (Santi, con Claude)

## 11/12/2026 16:40 · F6 (#240): evidencia, test de la modificación y verificadores (Santi, con Claude)

**Instrucción recibida (verbatim):**
> si primero revisate los pr de javi y lauti que estan ahi colgados, de javi revisalos y si estan bien aprobalos, si les falta algo hacele el commit y aprobalos fijate si aca podes hacer el /code review externo ese asi automatizazmos mas el proceso, verifcate esos PR y los del lauti como borrador intenta que salgan andando t ambien son fixes

**Plan:**
1. Suite completa sobre `bb710fe` (0 commits detrás de `develop`).
2. `/code-review`, `verificador-tdd` y `auditor-persistencia` acotados a `79f7580`, `d0a2b07` y lo que sume.
3. Cuerpo del PR y pasarlo a Ready.

**Estado:** terminada

- Suite completa sobre `bb710fe`, en un PostgreSQL 18 descartable (no la Arch: `base_completa` parte A + scripts 01, 02, 04 y 07 a 17): `Passed! - Failed: 0, Passed: 1177, Total: 1177`.
- `/code-review`: sin bugs. Observaciones menores: la rama CUIT se toma con 11 dígitos aunque el texto tenga letras, y `char.IsDigit` acepta dígitos no ASCII.
- **verificador-tdd, ronda 1: NO APTO.** Rojo real (2 por aserción). C1–C4 y P1–P4 muertas; sobrevivían C5 y P5 (comparar ignorando el dígito verificador).
- `9e2adde` · el test suma un vecino `27-31415926-3`: con C5 o P5, `«27-31415926-5»: 2 resultado(s) (CUIT-1, CUIT-3)`. Suite completa sobre `9e2adde`: `Passed! - Failed: 0, Passed: 1177, Total: 1177`.
- **verificador-tdd, ronda 2 (solo `9e2adde`): APTO.** C5 y P5 mueren.
- **auditor-persistencia: APTO.** Relectura con contexto nuevo, sin Ids a mano, CHECK de formato y UNIQUE verificados en la base.
- Abierto: re-review de Javi.
1. Suite completa sobre `42893d9` (ya trae el #236 de F2: el cruce del punto 4 de Javi está resuelto, 0 commits detrás de `develop`).
2. `/code-review` del diff.
3. Test de caracterización: la modificación acepta http/https.
4. Suite completa sobre el último commit, `verificador-tdd` y `auditor-persistencia` acotados al PR.

**Estado:** terminada

- Suite completa sobre `42893d9`, en un PostgreSQL 18 descartable (no la Arch: `base_completa` parte A + scripts 01, 02, 04 y 07 a 17): `Passed! - Failed: 0, Passed: 1183, Total: 1183`.
- `/code-review`: sin bugs bloqueantes. Falta el caso válido en la modificación (se suma ahora). Queda como pregunta: si en `lacentral` hay URLs guardadas que no son http/https, ese proveedor no se puede modificar sin vaciarlas.
- `48677e8` · test de caracterización `Ejecutar_UrlHttpOHttps_Actualiza` (2 casos). Suite completa sobre `48677e8`: `Passed! - Failed: 0, Passed: 1185, Total: 1185`.
- **verificador-tdd APTO** (`c6234e3`, `01d6dff`, `48677e8`): rojo real de 6 unitarias por aserción; 10 mutaciones, ninguna viva (M8 la mata `48677e8`). No repitió la suite: usó la de arriba.
- **auditor-persistencia: no aplica** (guarda de dominio con Moq; no toca repositorios ni esquema). Anota que `base_completa.sql:544` dice que ningún proveedor tiene URL cargada: la regla nueva no traba a nadie en la modificación.
- Abierto: `Ejecutar_UrlHttpOHttps_Registra` (alta) pasó en el commit rojo, es caracterización. Falta re-review de Javi.

## 11/12/2026 16:52 · CI: suites completas en cada PR (Santi, con Claude)

**Instrucción recibida (verbatim):**
> armate las CI o las actions para correr esas pruebas me parece bien, si tiene costo adicional el claude review no, prefiero que corramos manualmente el /code review de aca

**Plan:**
1. `scripts/armar-base-test.sh`: arma el esquema vigente en una base de pruebas vacía (parte A de `base_completa.sql` + rescaffold, sin el 03, el 05 ni `*_deshacer`). Tiene guarda: corta si la base no es `test_*` o `*_test`.
2. `.github/workflows/pruebas.yml`: backend contra un `postgres:18` del runner y frontend en ChromeHeadless, en cada PR y push a `develop` y `main`.
3. PR contra `develop`. El review sigue siendo manual, con `/code-review`; sin bot pago.

**Estado:** terminada

- Script probado en un PostgreSQL 18 local, con una base `ci_test` vacía: 33 tablas en `public`. Suite backend contra esa base: `Passed! - Failed: 0, Passed: 1175, Total: 1175`. La guarda corta con `PGDATABASE=lacentral` (exit 1).
- 11/12 22:35 · Javi aprobó el #242. Merge de `origin/develop` en la rama (conflicto solo en esta bitácora: se conservaron los dos lados). Workflow verde en GitHub sobre `1f72ebb` (backend 1175/1175, frontend 494/494). Abierto: nada.

## 11/12/2026 17:15 · 034 v1.1: «Abrir sitio» lleva a la página del artículo (Santi, con Claude)

**Instrucción recibida (verbatim):**
> anda bien el comparador, el tema que no lleva a ningun lado los links, yo habia hecho scrapes estaria bueno qeu lleve al lugar que corresponda

Opción elegida por Santi (tarjeta de decisión, 11/12 17:11): «Ficha del artículo (URL del scrape)». Las otras eran una plantilla de búsqueda por proveedor y cargar solo `url_referencia`.

**Plan:**
1. Spec: `docs/sprint07/SPEC-034-URL-PRODUCTO.md`.
2. `Script18PostgreSqlTests` en rojo → script 18 (`proveedor_articulo.url_producto` + CHECK http/https).
3. Aplicar el 18 en una `lacentral_test` local y hacer el re-scaffold.
4. Test de API en rojo → repositorio, DTO y caso de uso.
5. Test de pantalla en rojo → «Abrir sitio» con `urlProducto` y, si no hay, `urlReferencia`.
6. Contrato de n8n (`$20`), README del rescaffold, proforma 034 v1.1, ESTADO.
7. Suite completa, `/code-review`, verificadores y PR contra `develop`.

**Estado:** terminada
- Paso 2a: tests en rojo. `Script18PostgreSqlTests` 5/5 rojos por `FileNotFoundException` (falta el 18). `CatalogoProveedorPostgreSqlTests` con `$20`: 1 rojo de 10, `42703 column "url_producto" does not exist`; los otros 9 pasan con 20 parámetros. Spec ajustada: una URL no http/https desde n8n queda NULL y el renglón entra igual (antes decía 23514 y se perdía el precio).
- Paso 2b: `18_Url_Producto_Catalogo.sql` + `$20` en b) del contrato (NULL si no es http/https). Aplicado en `la_central_test` local: «18: TODO OK.». Filtrado Script18 + CatalogoProveedor: 15/15.
- Rojo: una URL de más de 1000 caracteres tira el renglón entero (`22001 value too long`), 1 rojo en CA004_034.
- Verde: b) guarda NULL una URL de más de 1000 caracteres. CatalogoProveedor 10/10.
- Paso 3: re-scaffold contra `la_central_test` local con el 18. Del diff solo quedan `ProveedorArticulo.UrlProducto` y su mapeo en `LaCentralDbContext.cs`; el resto era ruido de mi base local (orden y espacios) y se descartó.
- Paso 4a: `CA004_034_CadaFilaTraeLaUrlDeSuArticulo_YSinUrlVieneNull` en rojo: `KeyNotFoundException` (la fila no trae `urlProducto`).
- Paso 4b: `urlProducto` en repositorio, `FilaCatalogoVinculada`, `FilaComparadorDto` y caso de uso. Filtrado `~Comparador`: 16/16.
- Paso 5a: spec CA-004 (034 v1.1) en rojo: 1 FAILED de 510; espera la ficha y llega `https://sur.example/` (y `null` para Norte).
- Paso 5b: «Abrir sitio» usa `urlProducto || urlReferencia`. Spec del comparador 14/14.
- Paso 6: proforma 034 v1.1 (CA-004 y fila de control de cambios), README del rescaffold (fila del 18), ESTADO (D-S7-34 y lo que falta). El contrato `$20` ya estaba en el paso 2b.
- /code-review (medium) sobre `c93cd489..08d1ab4f`: 2 importantes y 4 menores. Arreglo 1: `UrlProducto` obligatorio en `FilaCatalogoVinculada` (sin default, junto a `UrlReferencia`). Rojo: `Script18` sin CHECK verificado por regla (1) y b) con saltos de línea / espacio interno (1); `Script18` ahora corre los ALTER desde cero y prueba la guarda del 12.
- Verde: el 18 verifica la regla del CHECK con `pg_get_constraintdef`; b) recorta espacios, tabs y saltos de línea con `btrim(…, E' \t\r\n')` y exige `^https?://[^[:space:]]+$`. ESTADO corregido: el 18 va ANTES del merge (si no, 42703 y fixture roto). Filtrado Script18 + CatalogoProveedor: 17/17.
- verificador-tdd ronda 1 (`c93cd489..7954a896`): NO APTO. Vivas: M4 (`18_…sql:67`, saco el LIKE de la regla) y M15 (b) `<= 1000` → `<= 999`). Rojo: CHECK con otra regla, 2 de 4 casos pasan la verificación (`~` y `ftp`); borde de 1000 caracteres, caracterización (verde).
- Verde: la verificación del 18 compara la regla exacta (`pg_get_constraintdef`). Script18 10/10; reaplicado en `la_central_test` local: «18: TODO OK.».
- verificador-tdd ronda 2 (`7954a896..1c2363b3`): NO APTO. M4 muerta; viva `<= 1000` → `<= 1001`. Test E-3 (1001 caracteres → NULL, renglón entra), caracterización; con la mutante `<= 1001` da rojo (comprobado y revertido).
- verificador-tdd ronda 3 (`1c2363b3..9a6bcbe9`): **APTO** (`<= 1001` muere por E-3). auditor-persistencia sobre `c93cd489..9a6bcbe9`: **APTO**; su observación (DROP sin calificar en `SinElScript12_SeCorta`) arreglada en `24f21a8b`, solo test, Script18 10/10.
- Paso 7: suite completa sobre `24f21a8b`: backend `Passed!  - Failed: 0, Passed: 1196, Skipped: 0, Total: 1196`; frontend 510/510 sobre `7954a896` (después no cambió `frontend/`). `/code-review` medium: 2 importantes y 4 menores, todos arreglados. PR contra develop.
- Queda abierto: Santi aplica el 18 en `lacentral_test`, `lacentral_demo` y `lacentral` ANTES del merge; después, `$20` en los workflows de n8n. Pregunta: de qué campo sale la URL del artículo en cada scrape.
- 11/12 22:40 · Merge de `origin/develop` (trae el CI del #242); conflicto solo en esta bitácora, se conservan los dos lados.

## 11/12/2026 19:55 · Corrida de scrape colgada en RUNNING (Santi, con Claude)

**Instrucción recibida (verbatim):**
> duplicate key value violates unique constraint "ux_scrape_corrida_en_curso"
> Key (proveedor_id, estado)=(10, RUNNING) already exists. en autocor, como la cancelo y inciio la otra, si hay cosas que arreglar arreglalas, ya corri el 18 yo

**Plan:**
1. Test en rojo en `CatalogoProveedorPostgreSqlTests`: una corrida RUNNING de más de 6 horas se cierra FAILED con una sentencia nueva h) y deja abrir otra; una reciente no se toca.
2. Sentencia h) en `CONTRATO-N8N.md` (antes de a), en el flujo).
3. Los 4 scrapes de n8n con el nodo h) antes de «a) Abrir corrida» (archivos en la carpeta del proyecto, fuera del repo).
4. Suite completa, `/code-review`, verificadores, PR contra `develop`.

**Estado:** terminada
- Paso 1: test en rojo. `CorridaColgada_…` → `KeyNotFoundException: h`; `Contrato_TieneLasOchoSentencias_…` → falta h. 2 de 11.
- Paso 2: sentencia h) en `CONTRATO-N8N.md` (paso 4 del flujo, antes de a)). CatalogoProveedor 11/11.
- Paso 3: nodo «h) Cerrar corrida colgada» entre el login y «a) Abrir corrida» en los 4 scrapes (`n8n-programados/*programado*.json`, fuera del repo).
- (Las horas de esta bitácora en este bloque son de Córdoba; la línea «22:40» del bloque del 034 estaba en UTC: eran las 19:40.) /code-review medium sobre `origin/develop..9518c8fe`: 2 importantes (h) puede cerrar una corrida viva de más de 6 h; no hay cómo cancelar a mano una de menos de 6 h) y 4 menores. Rojo: `CorridaDeMasDeSeisHoras_QueSigueRegistrando_NoSeCierra` (esperaba 0, cerró 1).
- Verde: h) exige además que no haya historial en los últimos 30 minutos; el primer test ahora también envejece el historial de la colgada (con historial recién escrito ya no es «colgada»). Contrato: receta para cancelar a mano y nota del proveedor dado de baja. ESTADO: D-S7-35. CatalogoProveedor 12/12.
- verificador-tdd ronda 1 (`54083bcb..279e24ad`): NO APTO, vivas M6 (sin filtro de estado), M7 (sin filtro de proveedor), M14 (ventana de 30 min sin correlación) y M15 (id de ejecución en el mensaje). Tests de caracterización: corrida vieja ya cerrada del mismo proveedor, colgada de otro proveedor, historial reciente de otro proveedor y mensaje completo. Las 4 mutantes mueren (comprobado y revertido).
- verificador-tdd ronda 2 (`279e24ad..b4b26bec`): **APTO** (M6, M7, M14 y M15 mueren). auditor-persistencia (`54083bcb..b4b26bec`): **APTO**; además comprobó con `SET LOCAL ROLE lacentral_n8n` + EXPLAIN que el rol de n8n puede correr h). Suite completa sobre `b4b26bec`: 1210/1210. PR contra develop.
- Abierto: Santi importa los 4 scrapes con el nodo h) (carpeta del proyecto `n8n-programados`). Hasta el merge el SQL de h) vive en esos archivos; es el mismo del contrato.

## 12/12/2026 21:50 (Córdoba) · Cierre técnico del Sprint 7: queda solo el recorrido de Javi con Sergio

**Instrucción recibida (verbatim):**
> las pruebas se las dejamos a javi con el padre arranca con el 8 y decime que necesitas para que dejemos cerado el 7 que solo falten las pruebasd

> el de autocor, ahora pongo publish en todos menos en los subflojs para que se ejecuten todos los dias solos? o que? podemos cerrar ya el 7?

**Plan:**
1. Dejar los cuatro scrapes de n8n en SUCCESS sobre `lacentral_demo` (fuera del repo).
2. ESTADO: cierre técnico, lo que falta (#244 y el recorrido DoD 10) y la lista de qué recorrer con Sergio.
3. PR de docs contra `develop`.

**Estado:** terminada
- Paso 1: SUCCESS en `lacentral_demo` (salida de «¿Bajó todo?» que pasó Santi): Expoyer corrida 21 (103.919), Fazio 28 (38.065), ETMAN 29 (32.650, 139 vencidos), Autocor 32 (55 páginas, 54.850 recibidos, 54.850 guardados, 5 vencidos). Autocor fallaba por un producto de la página 29 que rompía el upsert b); el subflujo ahora deja vacío lo que no entra en la columna y nombra el producto si b) falla. Workflows en la carpeta del proyecto, fuera del repo (traen credenciales de los portales).
- Paso 2: ESTADO, «PRÓXIMA SESIÓN», bloque «12/12 · CIERRE TÉCNICO DEL SPRINT 7» con los 8 pasos del recorrido DoD 10 y los issues que cierra el PR a `main`.
- Paso 3: PR de docs contra `develop` (`docs/sprint07-cierre`). Solo documentación: sin suite ni verificadores.
- Queda abierto: approve del #244; recorrido de Javi con Sergio en `lacentral_demo` y lo que diga Sergio en el ESTADO; después, PR `develop` → `main` «Sprint 7 · cierre».
- 13/12 · Merge de `origin/develop` en `docs/sprint07-cierre` (trae el #244, que aprobó y mergeó Javi). Hubo conflicto en el ESTADO y en esta bitácora; se conservaron los dos lados. En el ESTADO, el #244 figura como mergeado.
