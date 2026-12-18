# AGENTS.md

## Proyecto

- Motor: Unity `6000.3.20f1`
- Solucion principal: `GDD - Untitled.sln`
- Scripts de juego: `Assets/Scripts`
- Ensamblados: no hay `asmdef` propios en `Assets`; el codigo compila en `Assembly-CSharp`

## Escenas principales

- `Assets/Scenes/ES-MenuPrincipal.unity`
- `Assets/Scenes/ES-Campaña.unity`
- `Assets/Scenes/ES-Batallas.unity` (deshabilitada en `EditorBuildSettings.asset`)

## Mapa rapido

- `Assets/Scripts/Campania`: flujo y UI de campaña
- `Assets/Scripts/Clases`: clases jugables y contenido asociado
- `Assets/Scripts/Habilidades`: habilidades compartidas, IA y trampas
- `Assets/Scripts/UI`: widgets y efectos de interfaz de batalla
- `Assets/Prefabs`: prefabs principales
- `Assets/Scenes`: escenas del proyecto
- `Assets/Resources`: assets cargados por ruta
- `Assets/Editor`: tooling de editor
- `tools`: scripts utilitarios para chequeos locales

## Alertas del repo

- El worktree puede estar sucio con frecuencia. Revisar `git status --short` antes de editar.
- Existe una carpeta anidada `GDD - Untitled/` con una copia parcial vieja del proyecto. Evitar editar ahi salvo pedido explicito.
- Hay mucho contenido serializado de Unity (`.prefab`, `.unity`, `.asset`). No tocarlo si la tarea puede resolverse solo en C#.
- El proyecto usa nombres y textos en espanol. Mantener UTF-8 y revisar acentos al editar.

## Chequeos utiles

- Resumen del proyecto: `powershell -ExecutionPolicy Bypass -File tools/project-summary.ps1`
- Mojibake/encoding (solo al preparar o realizar un commit): `powershell -ExecutionPolicy Bypass -File tools/check-mojibake.ps1 -Root Assets`
- Dependencias prohibidas en runtime: `powershell -ExecutionPolicy Bypass -File tools/check-runtime-deps.ps1`
- Archivos modificados: `git status --short`
- Buscar scripts: `rg --files Assets/Scripts`
- Buscar referencias: `rg -n "NombreSimbolo" Assets/Scripts Assets/Prefabs Assets/Scenes`

## Git hooks y encoding

- Hay un hook en `.githooks/pre-commit` que bloquea commits con UTF-8 invalido o mojibake.
- El chequeo manual de mojibake/encoding queda suspendido durante tareas normales. Ejecutarlo unicamente al preparar o realizar un commit.
- `.editorconfig` exige `charset = utf-8`, `insert_final_newline = true` y trim de whitespace para la mayoria de archivos.

## Convenciones practicas para automatizacion

- Priorizar cambios en C# antes que ediciones manuales sobre prefabs o escenas.
- Cuando un cambio afecte UI o contenido serializado, validar primero el script fuente relacionado.
- Si aparece una referencia duplicada entre `Assets/...` y `GDD - Untitled/Assets/...`, tomar `Assets/...` como fuente primaria salvo evidencia en contra.

## Auditor de Arte de Black Breath (solo unidades)

- **Tinta de alto contraste.** Desde el primer boceto, las únicas referencias de acabado son Duelista 1, Caballero 1 y Caballero 2 pelirrojo. Abrir Duelista1.png, Caballero1.png y Caballero2.png de `tools/auditor-arte/referencias` en Unity. La referencia de estilo es la ilustración entintada con sombras fuertes de Darkest Dungeon 1 y 2. Paleta libre. Ni Alabardero ni Duelista 2 fijan el estilo. Conservar los tres modelos elegidos. Descartar la propuesta canosa.
- El auditor evalúa trazo, sombras, textura, luces, definición y pertenencia al conjunto a escala común. Exigir masas negras conectadas y planos de luz recortados. Si se ve semirrealista, modelado en degradados o sin sombras gráficas, CORREGIR y rehacer la ilustración. Comprobar la escena y el original antes de atribuir el problema al dibujo. Ante falta de evidencia, PENDIENTE. Registrar `--conjunto` con las tres variantes y altura en px. En la revisión general de estilo, cambiar solo imágenes. Respetar movimientos, tiempos, mallas, pivotes, índices y demás trabajo de animación en curso.
- **La definición también tiene poder de veto.** Desde la primera propuesta, exigir un quinto criterio documentado de nitidez. En cada corrección comparar el original, la versión anterior y la nueva en la misma pose o cuadro, a tamaño nativo y a escala de combate. Si se pierden rasgos, se funden planos, aparece desenfoque o se fuerza la nitidez con halos o ruido, devolver CORREGIR al autor aunque el estilo haya mejorado. Sin comparación suficiente, PENDIENTE. Para animaciones comprobar también el movimiento. Registrar la evidencia en el dictamen y, si hay ficha, en `--definicion`.
- **Animación con poder de veto para unidades nuevas y cambios de movimiento.** Seguir el apartado «Animaciones de unidades» de la guía. Antes de producir, inventariar desde el juego los estados, habilidades, reacciones y variantes aplicables a cada apariencia. Comparar cada acción completa en movimiento con la Duelista vigente en Unity. Exigir un gesto propio y reconocible por acción y situación distinta, sincronización y transiciones correctas. Una acción ausente, genérica, repetida o de menor calidad exige CORREGIR. Sin prueba suficiente, PENDIENTE. La aprobación de una ilustración no cubre el movimiento. Registrar el dictamen de animación por caso y adjuntarlo a la ficha con `--animacion` cuando corresponda.
- «Proponeme una imagen para hacer un dragón» activa el auditor desde el primer boceto. Para toda unidad, incluso nueva, revisar cada propuesta visual y variante antes de mostrársela a Pablo en el chat o en una galería. Presentar solo versiones con APROBADO del auditor para esa propuesta, aunque no vayan a Unity ni a Git. Si la unidad todavía no existe, usar una comparable del juego.
- Para crear o cambiar el aspecto de una unidad jugable, aliada o enemiga, incluso propuestas, retratos de unidad, poses y animaciones, leer [AUDITOR_DE_ARTE.md](AUDITOR_DE_ARTE.md) antes de producir. Abrir las tres referencias vigentes y la apariencia del objetivo.
- El coordinador debe convocar a un subagente independiente llamado `auditor_arte`, enviarle las referencias y cada versión, devolver las correcciones al autor original y reenviar hasta obtener APROBADO. El propio auditor no delega. Si falta revisión, mantener la pieza PENDIENTE. Incluir la ficha de los archivos aprobados según la guía al preparar un commit.
- No aplicar el auditor a nada más. En pedidos mixtos limitarlo a las unidades. UI, iconos, objetos, fondos, escenarios, efectos independientes, sonido y lógica sin cambios visuales quedan fuera.

## Auditor de interfaz de Black Breath

Para revisar menús, HUD, ventanas, ayudas y efectos de UI, seguir [AUDITOR_DE_INTERFAZ.md](AUDITOR_DE_INTERFAZ.md). El auditor de interfaz es independiente del de arte. En las auditorías de UI, el coordinador encarga a `auditor_interfaz` la revisión visual independiente. Usar Unity MCP sin controlar el escritorio. Leer los informes y devolver cada CORREGIR al autor con evidencia. Tras el arreglo repetir el lote y comparar antes y después. No aprobar una pantalla sin pruebas de los estados aplicables ni confundir una captura con una revisión del movimiento.

## Auditor VFX de Black Breath

Para efectos visuales de habilidades, ataques y reacciones de combate, seguir [AUDITOR_DE_VFX.md](AUDITOR_DE_VFX.md). El implementador corrige y el Auditor VFX independiente revisa cada correccion. Usar la Purificadora vigente como referencia y exigir evidencia en movimiento antes de aprobar.

## Actualizacion visual y animaciones de unidades

- Ante cualquier pedido de actualizar visualmente o animar una unidad, leer completo [ACTUALIZACION_VISUAL_UNIDADES.md](ACTUALIZACION_VISUAL_UNIDADES.md) antes de generar assets o editar codigo.
- Seguir ese procedimiento en orden y sus criterios de aceptacion. Es el resultado aprobado para Caballero apariencia 1 y Driada Quemada, incluido el ajuste final de escala y bordes del idle.
- Aplicarlo tambien cuando el usuario diga simplemente "actualiza esta unidad" en contexto de arte o animaciones. No aplicarlo a pedidos exclusivamente de balance o logica.
- Mantener las decisiones aprobadas salvo que el usuario pida cambiarlas; no volver a proponer caminata ni sprites nuevos de dano. Calibrar las medidas para cada unidad como indica el documento.

## Flujo para cambios chicos

- Trabajar en modo clinico: tocar lo minimo indispensable para resolver el pedido.
- Para pedidos puntuales y chicos, aplicar parche minimo sobre el bloque exacto.
- No hacer refactors, limpiezas, renombres, reordenamientos ni mover codigo salvo pedido explicito.
- Si el archivo ya tiene cambios previos, tocar solo las lineas necesarias para la tarea. Evitar reescrituras amplias.
- Si la tarea queda resuelta quitando una llamada, condicion o valor puntual, preferir eso antes que una limpieza estructural.
- Despues de editar, revisar el cambio puntual con `git diff -- <archivo>`.
- Si existe una validacion rapida aplicable, correr solo una verificacion acotada antes de cerrar.

## Tags de combate y modificadores "contra tag"

- Los tags de combate son `Unidad.tags` (strings en el prefab de la unidad), no `GameObject.tag`.
- Los modificadores de equipo "contra tag" (arma: +Ataque y +% daño; armadura: -% daño recibido) eligen el tag de la lista central `Assets/Scripts/Equipo/Procedural/TagsCombate.cs` (`TagsCombate.Todos`).
- AL AGREGAR UN TAG NUEVO A UNA UNIDAD: agregarlo tambien a `TagsCombate.Todos`. Si se olvida, el editor avisa (consola al abrir/cambiar prefabs, aviso en el selector de tag y menu `Tools/Modificadores de Equipo/Verificar tags de unidades`).
- Configuracion manual: campo `modificadoresEquipo` en prefabs de `Arma` y `Armadura` (modificador + nivel T1-T4 + tag). Las armas procedurales eligen tag al azar de la misma lista.

## Eventos de nodo y Bitacora

- Antes de agregar o modificar un evento de nodo o descanso, leer y aplicar [EVENTOS_CAMPANIA.md](EVENTOS_CAMPANIA.md). Cada decisión debe mostrar su desenlace. Subrayar los estados de la caravana con ayuda al pasar el puntero y permitir cambiar de héroe sano solo cuando la tarea sea delegable. Comprobar ambas ramas y los cuatro idiomas.
- Al llegar a un Nodo de Evento, la Bitacora anota una oracion breve y propia de ese evento (no depende de lo que se elija despues). Viven en `Assets/Scripts/Campania/Bitacora/BitacoraLlegadaEventos.cs`, en ES/EN/PT/ZH.
- AL AGREGAR UN EVENTO DE NODO NUEVO (`TipoOrigenEventoCampania.Nodo` en `CatalogoEventosCampania.cs`): agregar tambien su linea en `BitacoraLlegadaEventos.cs` en los 4 idiomas. Si falta, la Bitacora usa la linea generica ("punto de interes") y el Editor avisa por consola.

## Proteccion del tutorial

- El tutorial actualmente funciona y debe tratarse como un flujo protegido del proyecto.
- El tutorial no es intocable: se pueden aplicar mejoras pertinentes con una regresión del tramo afectado. Verificar pasos, objetivos, resaltados (targets), bloqueos y avance; ajustar lo necesario dentro del alcance sin quitar excepciones específicas ni trasladar cambios automáticamente.
- Tener siempre presente su integridad al analizar, implementar y validar cualquier cambio.
- Ante cada cambio grande, revisar explicitamente que no rompa el tutorial ni sus dependencias, estados, secuencias o UI asociada.
- Si no es posible validar el tutorial de forma completa, indicar con claridad que aspecto quedo sin comprobar y el riesgo potencial antes de cerrar la tarea.

## Linux y Steam Deck

- El build de Linux x86_64 es el mismo que corre en Steam Deck. Guia completa (build, Steamworks, Steam Cloud, Steam Input y pruebas): [STEAM_DECK_LINUX.md](STEAM_DECK_LINUX.md).
- Compilar y verificar desde `Tools > Linux - Steam Deck` (`Assets/Editor/LinuxSteamDeckBuild.cs`); no cambia la plataforma activa.
- Deteccion de plataforma: `PlataformaRuntime.EsSteamDeck` / `EsLinuxPlayer`. Ajustes solo para Deck van ahi o en `LinuxDeckRuntime`, nunca cambiando defaults de Windows.
- Los Canvas raiz de escena se normalizan en runtime a 1920x1080 con `ScreenMatchMode.Expand` (`VisualPolishRuntime`). Al disenar UI, anclar a bordes y no asumir que el lienzo mide exactamente 1920 de ancho o 1080 de alto: en 16:10 sobra alto y en ultrawide sobra ancho.
- Mando nativo (Input System en modo "Both", `Assets/Scripts/Sistema/Mando/`): el codigo nuevo lee el puntero con `EntradaPuntero.Posicion` / `GetMouseButton*` / `Scroll` (no `Input.mousePosition` ni `Input.GetMouseButton*`), Escape con `EntradaMando.EscapeDown()` y los atajos con `Hotkeys.Down/Held`. Asi el cursor virtual del mando y B funcionan solos. Con mouse, `EntradaPuntero` devuelve exactamente lo mismo que `Input`.
- No asignar `Camera.eventMask` desde el juego: el modo mando lo pone en 0 mientras emula los `OnMouse*` y lo restaura al volver al mouse.
- Si una UI nueva muestra el nombre de una tecla de atajo, agregarle el glifo del mando con `IconoGlifoMando.Asignar(texto, EntradaMando.GlifoDeAccion(accion))`; los iconos salen de `Assets/Resources/GlifosMando/` (generados con `tools/glifos-mando/generar_glifos.py`).
- Los textos que nombran el mouse o una tecla ("Haz clic", "Right-click", "tecla C", "Mantén Shift"...) se adaptan solos al mando al dibujarse (`TextoMando.cs`, reglas en los 4 idiomas); si se escribe una frase nueva con otra redacción, agregar la regla ahí. No asignar `textPreprocessor` a textos TMP: lo usa ese sistema.
- Botones del mando en ventanas: si una ventana nueva tiene una accion principal (Continuar, Confirmar...), un boton de cerrar o una decision, agregar su control a `ReglasAtajosMando.cs` (Y = accion principal, B = cerrar, cruceta = opciones, LB / RB = pestañas) por el nombre de su GameObject. Si se renombra un control que esta en esa lista, actualizarla (si no, simplemente pierde el atajo). Para pestañas que se cambian por codigo, `CicloPestanasMando.Procesar`. Una pantalla que use un boton del mando para otra cosa debe reservarlo con `EntradaMando.ReservarGlifo` para que no dispare su atajo normal.
- Proporciones de pantalla: las camaras usan un sensor 16:9 con ajuste Overscan (`AjusteAspectoPantalla`). Para calcular algo con el campo visual (tamaño de un plano que cubre la pantalla, margenes de paneo) usar `AjusteAspectoPantalla.FovVerticalEfectivo(camara)`, no `camara.fieldOfView`. Los lienzos nuevos de pantalla deben usar `CanvasScaler` con referencia 1920x1080 y `ScreenMatchMode.Expand`; los fondos de pantalla completa, anclados estirados (0,0)-(1,1) o con tamaño fijo sin hijos (se agrandan solos en ultrawide).
- No usar `sortingOrder` 32767 ni calcular "mayor orden + 1" sin tope: `Canvas.sortingOrder` es de 16 bits y se desborda (ver `btnPersonaje.cs`).

## Cinemáticas de Black Breath

Para crear, corregir, localizar o integrar un video narrativo, leer primero [la guía de producción de cinemáticas](<C:/Users/Pablo/Documents/ChatGPT/Black Breath/Intro/CINEMATICAS.md>). Abrir las pinturas de referencia y el montaje vigente de la región comparable. Mantener las reglas de auditoría de unidades.
