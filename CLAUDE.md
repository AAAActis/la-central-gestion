# La Central · reglas del proyecto

Las rutas de este archivo son relativas a la raíz del repo (raíz de git y del grafo).
La solución .NET está en `backend/LaCentral.slnx`: `dotnet build` y `dotnet test` se
corren desde `backend/`.

## Graphify
Hay un grafo de conocimiento en `graphify-out/`. Para preguntas sobre el código,
`graphify query "<pregunta>"` ANTES de leer archivos de a uno o grepear.
`graphify path "A" "B"` para relaciones, `graphify explain "X"` para un concepto.
`graphify-out/GRAPH_REPORT.md` solo para revisión amplia de arquitectura.
Después de modificar código: `graphify update .` desde la raíz del repo.

## Arquitectura Core-Driven
- `LaCentral.Api` controladores, DTOs HTTP, seguridad, composition root
- `LaCentral.UseCases` entidades, casos de uso, puertos, Result<T>
- `LaCentral.Data` DbContext, modelos scaffoldeados, repositorios

REGLA DE ORO: `LaCentral.UseCases` NO referencia ningún otro proyecto. Su `.csproj`
(`backend/LaCentral.UseCases/LaCentral.UseCases.csproj`) no tiene un solo
`PackageReference`. Si para resolver algo hace falta agregarle una referencia, lo que
falta es un puerto.

El acoplamiento `Api → Data` existe SOLO en `backend/LaCentral.Api/Program.cs`. Ningún
controlador importa `LaCentral.Data`.

## Prohibiciones
- `dotnet ef migrations`. El esquema es Database First: script SQL (`backend/db/`) +
  re-scaffold.
- Editar archivos de `backend/LaCentral.Data/Models/` — son generados. El código manual
  va en `backend/LaCentral.Data/LaCentralDbContext.Personalizaciones.cs` (partial).
- Excepciones para flujo de negocio. Se usa `Result<T>` con
  `TipoError { Ninguno, NoEncontrado, Conflicto, Invalido, NoAutorizado, Prohibido }`.
  `NoAutorizado` (401): sin credenciales válidas o sin usuario en la sesión. `Prohibido`
  (403): la sesión es válida, pero su rol no permite la operación.
- Devolver entidades o modelos de persistencia desde la API. Solo DTOs, vía
  `MapeoResultado.AResultadoHttp()`.
- Sembrar Ids en los tests. Los genera la base: `GENERATED ALWAYS AS IDENTITY`.
  Un Id a mano da error 428C9 contra PostgreSQL.
- MediatR. Interfaces para casos de uso — solo para puertos de infraestructura.

## Pruebas
- Lógica de casos de uso y guardas → Moq.
- Mapeo de repositorio, índices, transacciones, CHECK constraints, atomicidad,
  búsqueda con pg_trgm → PostgreSQL REAL, vía
  `backend/LaCentral.Tests/Infraestructura/PostgreSqlPruebas.cs` y `[PostgreSqlFact]`.
- Recorridos HTTP → `WebApplicationFactory`.

Un mock prueba la lógica del caso de uso, NO prueba que la fila se escriba. InMemory no
implementa CHECK constraints, ni índices únicos parciales, ni columnas de identidad.
Este equipo perdió una semana por eso: dos bugs críticos pasaron con la suite en verde.
Todo lo que toque persistencia se verifica releyendo la fila CON UN CONTEXTO NUEVO.

## NO APTO de un subagente
Ante un NO APTO de un subagente, NO se para: se arregla y se vuelve a verificar, hasta 3
rondas. Lo único que se modifica es código de producción y tests.
PROHIBIDO, para llegar a APTO:
- cambiar la definición de un subagente o aflojar su criterio;
- reescribir el cuerpo del PR para que el hallazgo deje de aplicar;
- declarar como excepción algo que se puede arreglar;
- escribir un test que alcanza una rama con un doble absurdo en lugar de probar producción.

Después de 3 rondas sin APTO: PARÁS y reportás qué probaste en cada una.
SIGUEN PARANDO, como siempre: un NO APTO que exija cambiar el esquema de la base, o que
venga de criterios de aceptación contradictorios o de una regla de negocio que falta. Eso
lo decide el equipo.

Guarda sin test: si es ALCANZABLE en producción, test en rojo por un camino real, en un
commit separado del de producción. Si NO es alcanzable, se BORRA y queda el test que
demuestra que el caso no puede ocurrir por otra vía.

## Seguridad de datos
El contenedor de Tailscale tiene datos reales de la empresa: 124 proveedores y 2108
clientes. `PostgreSqlSeguridadTests` impide apuntar a la base principal: no lo
desactives ni lo eludas. Ningún `TRUNCATE` ni `DROP` fuera del esquema de pruebas.

## Decisiones de negocio vigentes
- D1 Precios por modalidad persistidos. Tres listas globales, iguales para todos los
  artículos (D13, 16/10/2026): L1 = Lista = costo × 1,50; L2 = costo × 1,40; L3 = Costo =
  × 1,00 (0 %). Efectivo = L1 − 10 % (lista × 0,90), también cuando la fila de Lista es
  manual (D14, 17/10/2026). Tarjeta3 y Tarjeta6 salen del sistema (D12, 16/10/2026;
  confirmado por Alfredo el 17/10/2026). Hasta la compuerta C1 del Sprint 7 (script de L2 y
  retiro de Tarjeta3/6, con re-scaffold) el esquema sigue con las seis de hoy —Lista,
  Tarjeta3, Tarjeta6, EfectivoTransferencia, Costo, CasoEspecial—, L2 todavía no existe y
  las tarjetas no tienen tasa: no inventar un número ni sumarles uso. Costo desconocido es
  null, nunca cero.
- D2 Un artículo puede tener varios códigos del mismo proveedor; cada código de un proveedor apunta a un solo artículo: UNIQUE (proveedor_id, codigo), sin unicidad global (D2 revisada, D-S7-06, Santi, 25/11/2026; script 16). Hasta el 25/11/2026 era «un código vigente por proveedor y artículo, más la unicidad global de códigos».
- D3 HU-FCO-01 antes que HU-ART-05.
- D7 Todo en pesos. Sin moneda ni cotización.
- D8 Son PERCEPCIONES: `factura_compra.percepcion_{iva, iibb, municipal, ganancias}`.
- D9 Destino de stock POR LÍNEA: `factura_compra_detalle.sucursal_id`.
- D10 Historial de baja en tablas 1:N con índice único parcial sobre la entidad
  `WHERE fecha_reactivacion IS NULL`. El CHECK es
  `activo OR (motivo IS NOT NULL AND fecha IS NOT NULL)`: una fila ACTIVA puede
  conservar motivo y fecha — es el rastro de su última baja (HU-CLI-05 CA-003).

## Permisos
Se leen de la sesión autenticada (`IContextoUsuario`), NUNCA del cuerpo de la petición.
- Alta y modificación de datos comunes: ADMINISTRADOR y OPERADOR.
- Cambiar el código interno de un artículo: SOLO ADMINISTRADOR.
- Retirar un código de proveedor desde la ficha del artículo (HU-ART-03): SOLO
  ADMINISTRADOR, operación explícita. Omitir un código en una modificación ordinaria NO
  lo elimina.
- Desvincular un código desde la pantalla de vinculación (054 CA10): ADMINISTRADOR y
  OPERADOR (PS-01, Santi, 29/11/2026).

## Frontend
**UI:** toda pantalla o componente de `frontend/` sigue `docs/diseno/SISTEMA-VISUAL.md`.
No se inventan colores, tamaños ni animaciones fuera de sus tokens.

Un spec NO afirma un valor de color (`toBe('#2d6cdf')`, `rgb(...)`): se rompe con cada cambio
de paleta y no verifica nada que importe. Afirma el comportamiento: que la clase esté aplicada,
que `aria-current` esté presente, que el activo se distinga del resto, que el botón quede
deshabilitado mientras carga.

La suite de frontend corre solo en Chromium (ChromeHeadless): verifica un motor. Lo que depende
del navegador —por ejemplo, que `<dialog>` devuelva el foco al cerrarse— no está probado en
Firefox ni en Safari.

## Idioma
Todo en español: clases, métodos, variables, mensajes, commits.

## Estado del sprint
`docs/sprint07/ESTADO.md` (el del sprint en curso) es la memoria entre fases. Leelo al empezar, actualizalo al
terminar cada fase. Si el contexto se pierde, ese archivo es la única fuente de verdad
sobre qué está hecho.

REGLA: ESTADO.md se actualiza ANTES del push de cada fase, nunca después, y va en el
mismo push: la tabla de fases, los PRs y merges, las decisiones con fecha, la deuda y
"PRÓXIMA SESIÓN". Ya quedó desactualizado tres veces; una sesión que lo lee mal rehace
trabajo hecho.

## Bitácora de tarea · obligatoria

Todo trabajo se registra en `docs/sprint<NN>/BITACORA.md` **mientras pasa**, no al final.
Es lo único que permite retomar una sesión cortada sin perder contexto.

**Al recibir una instrucción, antes de la primera acción**, agregá un bloque nuevo al final
del archivo:

```
## <fecha y hora> · <título corto de la tarea>

**Instrucción recibida (verbatim):**
> <la instrucción tal como llegó, sin resumir ni reordenar>

**Plan:** <los pasos, numerados>

**Estado:** en curso
```

**Después de cada paso terminado**, una línea bajo ese bloque: qué cambió y con qué
evidencia — commit, número de PR, conteo de tests. Nunca "listo" sin el dato que lo
respalda.

**Antes de parar, de preguntar algo o de quedarte bloqueado**, escribí la línea
`**BLOQUEADO EN:** <qué falta y de quién depende>` y recién entonces respondé.

**Al terminar la tarea**, cambiá `**Estado:** en curso` por `**Estado:** terminada` y
agregá qué quedó abierto.

### Reglas

- **Se agrega, nunca se reescribe.** La bitácora es rastro, no resumen. Un bloque viejo no
  se corrige: si algo cambió, va en un bloque nuevo.
- **La única línea de un bloque que se reescribe es su propio `**Estado:**`**, de "en curso"
  a "terminada". Todo lo demás del bloque es de solo agregar: si algo cambió, va en una línea
  nueva o en un bloque nuevo. Si el Estado se duplica en vez de reemplazarse, la próxima
  sesión lee el bloque como abierto y rehace trabajo.
- **Al arrancar o al retomar una sesión, lo PRIMERO que hacés es leer el último bloque con
  `**Estado:** en curso`.** Si hay uno, seguís desde ahí: no vuelvas a empezar ni rehagas
  lo que ya figura hecho.
- **La instrucción va verbatim** porque es lo que se pierde primero cuando se corta la
  sesión, y es lo único que no se puede reconstruir del repositorio.
- No reemplaza al `ESTADO.md`. El `ESTADO.md` es el estado del **sprint** y se actualiza
  antes de cada push; la bitácora es el estado de la **tarea en curso** y se actualiza
  mientras la tarea pasa.

## Política de pruebas · cuándo se corre qué

La suite completa tarda más de dos minutos, pega contra un PostgreSQL que corre en una
netbook compartida con otros siete contenedores, y cuando falla produce una traza por
fallo. Correrla en cada iteración es caro en tiempo, en carga y en contexto.

### En el bucle de trabajo · filtrado, siempre

```bash
dotnet test --filter "FullyQualifiedName~<NombreDeLaClase>" --no-build
```

El `~` es "contiene", así que sirve con el nombre de la clase o del namespace. `--no-build`
ahorra la compilación cuando ya compilaste.

**Qué entra en el filtro:** la clase que tocaste **y las que dependen de lo que tocaste** —
el caso de uso, su repositorio y el endpoint que lo expone. No se adivina: se mira qué
referencia lo que cambió (`graphify query` sirve para eso) y se filtra por el namespace que
los cubre a todos.

**Frontend:** `npx ng test --watch=false --browsers=ChromeHeadless`, y **solo si tocaste
`frontend/`**. Si el cambio es de backend, no se corre.

### La suite completa · solo en estos cuatro momentos

1. Antes de abrir un PR, o antes de actualizarlo con el último commit.
2. Después de un merge a `develop`, porque es el estado que hereda todo el mundo.
3. Cuando cambió el esquema de la base o un contrato compartido (un DTO, una interfaz de
   repositorio, un componente de `compartido/`).
4. Cuando la corrida filtrada dio verde pero el cambio toca algo transversal y no estás
   seguro de a quién más afecta.

Fuera de esos cuatro, no se corre entera.

### Dos reglas que ahorran la mayor parte del costo

- **Nunca dos veces por el mismo cambio.** El número que vale es el del último commit del
  PR: si corriste la suite y después commiteaste algo, la que cuenta es la de después, y la
  anterior no se reporta.
- **Si la suite completa falla, no la vuelvas a correr entera para ver si se arregló.**
  Corré filtrado sobre lo que falló hasta que esté en verde, y la completa **una sola vez**
  al final. Una corrida completa en rojo mete una traza por fallo en el contexto; dos
  corridas completas en rojo lo llenan.

### La separación por tipo de prueba

Las clases que usan `PostgreSqlPruebas` llevan `[Trait("Base", "PostgreSQL")]`. Con eso hay
dos comandos:

```bash
dotnet test --filter "Base!=PostgreSQL"    # unitarias puras: segundos, cero carga a la Arch
dotnet test                                # completa, en los cuatro momentos de arriba
```

El primero es el que se usa cuando el cambio no toca persistencia.

### Lo que no se negocia

Una prueba no ejecutada **no** es una prueba aprobada. Filtrar decide *cuándo* se corre
cada cosa, nunca *si* se corre: todo lo que el cambio afecta se prueba antes del PR, y el
conteo que queda escrito es el de una corrida real, no una estimación.

## 1 · El sprint se cierra por entregable, no por fecha

Un sprint termina cuando **su entregable se puede usar**, no cuando se cumple una fecha ni
cuando los tests están en verde.

El entregable de cada sprint se escribe al abrirlo, en `docs/sprint<NN>/ESTADO.md`, con esta
forma: *"al cerrar este sprint, una persona puede entrar al sistema y <hacer tal cosa>,
sobre `lacentral_demo`"*. Si eso no se puede escribir en una línea, el sprint no está
definido.

**El sprint no se cierra hasta que:**

1. El entregable se recorrió a mano en el navegador contra `lacentral_demo`, y quedó
   registrado qué se probó y con qué datos. Es el punto 10 de la Definición de Terminado.
2. El dueño lo usó, o está agendado que lo use, y lo que dijo quedó anotado en el `ESTADO`.

Las fechas del Product Backlog y del Plan de Acción son **estimaciones**, y así se rotulan.
No cierran ni abren un sprint.

**Un sprint entrega features completas, nunca dos a medias.** Una feature a medias no se
puede demostrar ni probar. Por eso:

- una feature nunca se parte entre dos sprints: si una sola no entra en uno, se avisa con el
  número de SP y lo decide el equipo, no se parte;
- las áreas grandes se llevan un sprint cada una; las chicas se agrupan, todas terminadas;
- si la suma de SP supera la capacidad, el sprint se estira (cierra por entregable, no por
  fecha), no se recorta.

Reparto vigente: `docs/PLAN-SPRINTS-6-7-8.md`.

---

## 2 · Un PR por historia de usuario

Cada HU va en su propia rama y su propio PR. No se agrupan dos HU en un PR, y no se parte
una HU en tres PR salvo que una dependencia obligue.

El cuerpo del PR lleva: los CA uno por uno con su estado, la corrida de pruebas que los
respalda, qué quedó sin verificar y por qué, y los cambios en código ajeno si hubo.

---

## 3 · Cuando un `pull` trae cambios en medio de una tarea

Trabajan tres personas con tres asistentes sobre el mismo repositorio. Que algo cambie bajo
tus pies no es la excepción: es lo normal.

**Antes de la primera acción de cada tarea, y de nuevo cada vez que vas a abrir un PR:**

```bash
git fetch --all --prune
git log --oneline HEAD..origin/develop
```

**Si `origin/develop` trae commits que no tenés**, no sigas de largo. Hacé esto, en orden:

1. Mirá qué archivos tocaron esos commits: `git diff --name-only HEAD...origin/develop`.
2. Cruzalo contra lo que vos estás tocando en esta tarea.
3. **Si no se solapan:** `git merge origin/develop`, una línea en la bitácora diciendo qué
   entró, y seguís.
4. **Si se solapan:** antes de resolver nada, escribí en la bitácora qué cambió, qué de tu
   plan queda inválido, y qué vas a hacer distinto. Después mergeá y ajustá. El plan
   corregido va a la bitácora, no en tu cabeza.
5. **Si lo que entró invalida una decisión de negocio de tu tarea** —no el código, la
   decisión—, **PARÁ y preguntá.** Ejemplo: entró un cambio de esquema que contradice el
   contrato que estabas implementando.

**Nunca rebasees una rama ya pusheada.** Va `git merge origin/develop`. Rebasear reescribe
historia publicada y rompe la copia de los demás.

Al retomar una sesión cortada, el `fetch` y la comparación son el **segundo** paso, después
de leer el último bloque de la bitácora con `Estado: en curso`.

---

## 4 · Cuándo se corre qué prueba

Esta sección complementa la política de pruebas y la aclara para el caso de varias HU en un
sprint.

**Durante la HU:** solo las pruebas de esa HU y de lo que depende de lo que tocó. Filtradas,
con `--no-build`. Segundos, no minutos.

**Cuándo se corre la suite completa lo define la Política de pruebas de este mismo archivo;
acá no se repite.** Una sola fuente. El motivo: el número que va en el cuerpo del PR tiene que
salir de una corrida completa sobre el último commit de ese PR, como exige el punto 10 de la
Definición de Terminado, y el número de una corrida filtrada no lo cumple.

**Si la suite completa falla, no la vuelvas a correr entera para ver si se arregló.**
Filtrado sobre lo que falló hasta que esté verde, y la completa **una sola vez** al final.
Una corrida en rojo mete una traza por fallo en el contexto.

---

## 5 · Cómo se invocan los dos verificadores

> Esta sección sí va en `CLAUDE.md`: es responsabilidad de quien los invoca, no de ellos.

Los dos subagentes ya están bien presupuestados: los dos corren la suite completa una sola
vez al final, los dos tienen techo de corridas filtradas y los dos acotan su alcance al diff
que se les da. **Lo que hace que salgan caros es cómo se los invoca.**

- **Una invocación por PR, al cerrar la HU.** Nunca durante el desarrollo, y nunca dos veces
  por el mismo HEAD.
- **Al invocarlos, acotales el alcance explícitamente** a los commits de la HU. Los dos
  respetan el alcance que se les pasa; si no se les pasa ninguno, revisan todo.
- **Decile al `verificador-tdd` si ya corriste la suite completa sobre ese mismo HEAD**, con
  tres datos: el hash del commit, la línea literal del resumen de la corrida y el conteo. Si
  falta alguno, la corre él. El `auditor-persistencia` ya tiene la regla de no repetirla en ese caso; el
  verificador la va a tener (ver §6). Entre los dos, la suite se corre **una vez**, no tres.
- **`auditor-persistencia` solo se invoca si el diff toca `backend/` o el esquema.** Si la HU
  es de frontend, no se invoca y en el PR se declara "no aplica".
- **Saca los worktrees ANTES de invocarlos.** La regla R1 de los dos los hace abortar si
  existe cualquier worktree que no sea el principal, y un aborto es una invocación tirada a
  la basura. `git worktree list`, sacá los tuyos con `git worktree remove` (sin `--force`, así
  git te avisa si alguno está sucio), y `git worktree prune`.
- **Si el PR se actualiza con commits que solo tocan documentación, no se relanzan.** Se
  declara en el cuerpo del PR qué commits quedaron fuera de la verificación y por qué.

## Ahorro de tokens · reglas de invocación

Cinco HU costaron unas 553.000 fichas en subagentes, repartidas en 9 invocaciones. El
desperdicio está identificado y es casi todo evitable.

### 1 · Al re-invocar un verificador, acotá el alcance

Un NO APTO se arregla y se vuelve a verificar. Pero **la segunda invocación solo mira los
commits del arreglo**, no el diff entero otra vez.

Al re-invocar, decile explícitamente: *"verificá solo los commits `<hash1>..<hash2>`, que
son el arreglo de las mutaciones que sobrevivieron. El resto ya lo verificaste en la ronda
anterior y dio APTO."*

Los dos agentes ya tienen la regla de respetar el alcance que se les pasa. Lo que falta es
pasárselo. Sin esto, la ronda 3 cuesta más que la ronda 1, que es lo que ya pasó en el #152.

### 2 · Pasale siempre el resultado de la suite con su hash

Cuando corriste la suite completa sobre el HEAD del PR, decíselo al invocarlo: el hash del
commit, la línea literal del resumen y el conteo. Con esos tres datos no la repite. Sin
ellos, la corre de nuevo: una corrida completa por invocación, a veces dos.

### 3 · El auditor solo si el diff toca backend o el esquema

En una HU de frontend no se invoca. Se declara "no aplica" en el cuerpo del PR y listo.

### 4 · PR chicos

Un diff de 500 líneas le cuesta al verificador unas 115.000 fichas; uno de 150, unas 40.000.
No es proporcional: crece más rápido que el tamaño. Una HU de 8 SP conviene partirla en dos
PR con sentido propio antes que mandar uno grande.

### 5 · Preguntale al grafo antes de abrir archivos

Para entender código existente, `graphify query "<pregunta>"` antes de leer archivos de a
uno. El grafo ya está construido. Abrir seis archivos para encontrar dónde se usa algo
cuesta mucho más que preguntarlo.

### 6 · Filtrado durante el trabajo

Ya está en la Política de pruebas y es donde está el volumen: durante la HU, pruebas
filtradas. La suite completa solo en los cuatro momentos que esa política define.

### 7 · No pegues salidas largas de vuelta

Si un comando devuelve cientos de líneas, filtralas antes de leerlas: `grep`, `tail`,
`--format`. Una suite en rojo con 148 fallos mete 148 trazas en el contexto; filtrá por el
nombre del test y mirá una.
