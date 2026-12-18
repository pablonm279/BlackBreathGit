# Linux y Steam Deck — compatibilidad, build y pruebas

Estado al 05/12/2026. El juego compila como **Linux x86_64 nativo** (Mono, Vulkan con OpenGLCore de respaldo) y el mismo binario es el que corre en Steam Deck. No hay APIs exclusivas de Windows en el código, ni plugins nativos propios, ni fuentes del sistema: todo lo que usa el juego viaja dentro del build.

## Qué hace el juego en Linux / Steam Deck

Ya existía (agosto 2026):

- `PlataformaRuntime` detecta Steam Deck (variable `SteamDeck=1` que pone Steam, o modelo Jupiter/Galileo). Funciona también si se corre el build de Windows por Proton.
- `LinuxDeckRuntime`, solo en Linux/Deck: en el **primer arranque del Deck** deja calidad Media, vSync activo, límite de 60 FPS y audio en segundo plano apagado (ahorra batería). Nunca pisa lo que el jugador ya eligió. Guarda PlayerPrefs al perder foco y al salir, y escribe en el `Player.log` una línea `[Plataforma]` con GPU, API gráfica, resolución, Hz y calidad.
- En el Deck OLED (90 Hz) el vSync usa intervalo 2 → 45 FPS estables. En el LCD (60 Hz), 60 FPS.
- Cursor de alto contraste propio para el Deck (`Resources/CursorVisualConfigSteamDeck.asset`).
- Guardado atómico (`.tmp` + `File.Replace`, con respaldo `.bak`), con `fsync`, compatible con Linux.

Agregado en esta pasada:

| Cambio | Archivo | Efecto en 16:9 (PC actual) |
|---|---|---|
| Los Canvas raíz de cada escena escalan con `ScreenMatchMode.Expand` (referencia 1920×1080) en vez de `Match 0.5`. En 16:10 la UI ya no se aprieta a lo ancho (antes el lienzo quedaba en ~1821 px y lo pensado para 1920 se pisaba en los costados); en ultrawide ya no se recorta arriba/abajo. | `Scripts/Visual/VisualPolishRuntime.cs` | Ninguno: en 16:9 la escala es matemáticamente idéntica. |
| En Steam Deck, la escala de texto **inicial** pasa de 95 % a 110 % (pantalla de 7"). Si el jugador ya movió el control, se respeta. "Restablecer" en Accesibilidad vuelve al valor de la plataforma. | `Scripts/UI/EscaladoFuentesGlobal.cs`, `Scripts/Sistema/AccessibilitySettings.cs` | Ninguno. |
| La lista de resoluciones incluye siempre la resolución nativa de la pantalla, aunque no sea "típica" (1366×768, 2256×1504, 2880×1800…). Se agrega al final para no correr los índices ya guardados. Antes, en esas pantallas, el primer arranque bajaba a 1280×720. | `OpcionesCargarPlayerPrefsUI.cs` | Ninguno si la nativa ya estaba en la lista (1920×1080, 2560×1440, etc.). |
| En Steam Deck, el campo del epitafio avisa "(STEAM + X abre el teclado)" en los 4 idiomas. | `Scripts/Campania/Heridas/AvisoMuerteUI.cs` | Ninguno. |
| **Guardado de seguridad en Steam Deck** (el sistema congela el juego al suspender sin avisarle). Autoguarda en el slot automático: cada 5 minutos si no hubo otro autoguardado (cuenta también los del propio juego: pre/post batalla, descanso, asentamiento), cuando la batería baja de 15 % y de 5 % descargando, y al perder el foco si el sistema lo informa (con 60 s de enfriamiento). Solo guarda cuando el juego ya lo permite: nunca en batalla, en el tutorial, en viaje, con un combate pendiente ni con menús abiertos. Los slots manuales no se tocan. La batería se lee de `/sys/class/power_supply` en Linux nativo y de Unity bajo Proton. | `Scripts/Sistema/LinuxDeckRuntime.cs` | Ninguno: solo se activa en Steam Deck. |
| **Perfil gráfico del Deck:** calidad Media con texturas en resolución completa. En 1280×800, la mitad de resolución de Media se ve borrosa, y en el Deck las texturas cuestan memoria (le sobra), no FPS. Si el jugador elige otra cosa en *Texturas*, se respeta. | `Scripts/Visual/GraphicsQuality.cs` | Ninguno: solo en Steam Deck. |
| **Ajuste automático de rendimiento en el Deck:** si el juego no llega a sus FPS de forma sostenida, baja un detalle por vez y nunca sube nada solo. El orden es partículas en Baja, sombras en Baja, sin bloom y sin sombras. Mide solo jugando y con el juego en foco, sin contar las cargas ni los 10 s posteriores a cargar o a cambiar algo. Baja un detalle si en dos ventanas seguidas de 20 s más del 15 % de los cuadros tardan más de 1,35 veces lo que permite el objetivo (60 o 45 FPS). Los cambios quedan como ajustes del jugador (Opciones los muestra y el preset pasa a "Personalizado"). Si el jugador toca cualquier opción gráfica, el ajuste automático se apaga para siempre en ese Deck. | `Scripts/Sistema/AjusteRendimientoSteamDeck.cs` | Ninguno: solo en Steam Deck. |
| **Menos trabajo de procesador en el Deck:** el retoque visual de la UI (`UIGlobalTheme`) revisa la escena cada 0,9 s. En cada pasada volvía a evaluar desde cero miles de textos e imágenes que siempre descarta (textos flotantes, retratos, íconos), armando la ruta de jerarquía de cada uno. En el Deck recuerda esos descartes (solo los que dependen de la estructura, no del tamaño) y busca sin ordenar: mismo resultado, sin el tironcito periódico. La búsqueda de botones para los atajos del mando también se aligeró en todas las plataformas: revisa solo lo visible, salvo una pasada completa al cargar cada escena. | `Scripts/UI/UIGlobalTheme.cs`, `Scripts/Sistema/Mando/ReglasAtajosMando.cs` | Ninguno (`UIGlobalTheme` cambia solo en el Deck). |
| Menú de editor `Tools > Linux - Steam Deck` para verificar y compilar sin cambiar la plataforma activa. | `Editor/LinuxSteamDeckBuild.cs` | Solo editor. |

Si alguna vez hace falta volver al comportamiento anterior de los Canvas, el componente `VisualPolishRuntime` tiene el campo `expandCanvasesForAnyAspect`.

## Soporte nativo de mando (híbrido)

El juego lee el mando directamente (Xbox, PlayStation, el mando del Deck por Steam Input o cualquier mando que Unity reconozca como gamepad). El enfoque es **híbrido**: un cursor virtual para todo lo que hoy se hace con el mouse, más atajos directos para las acciones frecuentes. No hay que tocar ninguna escena ni prefab: todo se crea solo al arrancar.

| Control | Acción |
|---|---|
| Stick izquierdo | Mueve el cursor. Respuesta progresiva: preciso con poca inclinación, acelera si se mantiene a fondo, y frena un poco sobre botones y objetos interactuables. |
| A | Clic izquierdo (seleccionar, usar, arrastrar si se mantiene) |
| X | Clic derecho (cancelar habilidad, menús contextuales, nodos del mapa) |
| B | Escape: cancelar, volver. Si hay una ventana con su X / Volver a la vista, cierra esa sola (el inventario y no todo Personajes, Herrería y no Séquitos) |
| Start / Menú | Escape (abre Opciones si no hay nada que cerrar) |
| Stick derecho | Mover la cámara |
| RT / LT | Rueda del mouse arriba / abajo: zoom, listas con scroll, páginas del registro |
| LB / RB | Anterior / siguiente: página de la Bitácora y del registro, personaje (menú de Personajes abierto) o pestaña de Opciones |
| Y en una ventana | Acción principal de la ventana abierta: Continuar, Comenzar batalla, Confirmar descanso, Aceptar, Grabar epitafio, Siguiente del tutorial… (sin ventana, su atajo de siempre) |
| Cruceta en una decisión | Eventos, campamento en el camino, Sí / No, ofrendas del santuario, personaje para un nodo, lugares del asentamiento: ↑ → ↓ ← eligen la opción marcada al lado de cada botón |
| Cruceta ← / → en la Bitácora | Pestaña anterior / siguiente (LB / RB siguen pasando los días) |
| LB / RB en Mercaderes y Curanderos | Pestañas Comprar / Vender y Pociones / Ungüentos |
| **Batalla:** Y | Terminar turno (y saltar la intro de la batalla) |
| **Batalla:** cruceta ↑ → ↓ ← | Habilidades 1–4 |
| **Batalla:** RB + cruceta | Habilidades 5–8 |
| **Batalla, apuntando:** cruceta (y RB + cruceta) | Objetivo marcado arriba de cada unidad: la 1.ª pulsación apunta (se ve la probabilidad), la 2.ª o A confirma |
| **Batalla:** LB (mantener) | Previsualizar hostiles |
| **Batalla:** Vista (⧉) | Vista táctica |
| **Batalla:** R3 / L3 | Información enemiga / Modo rápido |
| **Campaña:** Y | Personajes |
| **Campaña:** cruceta ↑ → ↓ ← | Mejoras / Séquitos / Descansar / Manual |
| **Campaña:** cruceta ← / → con Personajes abierto | Personaje anterior / siguiente (en vez de Manual / Séquitos) |
| **Campaña:** Vista (⧉) | Abrir / cerrar la Bitácora |

Cómo funciona, para quien toque el código:

- Se agregó el paquete **Input System 1.20.2** (el que Unity publica para 6000.3) y *Active Input Handling* pasó a **Both**. Todo el código existente con `Input` sigue funcionando igual; el código nuevo del mando está entre `#if ENABLE_INPUT_SYSTEM`. La primera vez que se abra el proyecto, Unity descarga el paquete y recompila (si el editor ya estaba abierto, reiniciarlo).
- `Assets/Scripts/Sistema/Mando/`: `EntradaMando` (estado del mando, cursor virtual y atajos), `EntradaPuntero` (lectura única del puntero), `EntradaPunteroBaseInput` (lo que lee el EventSystem), `EmuladorOnMouseMando` (los `OnMouse*` de colliders), `ControladorEntradaMando` y `CursorVirtualMando` (el cursor dibujado).
- Las lecturas de mouse del juego (76 en 26 archivos) pasaron de `Input.mousePosition` / `GetMouseButton*` / `mouseScrollDelta` a `EntradaPuntero`, y los Escape de batalla, campaña, pre-partida, personajes y Bitácora a `EntradaMando.EscapeDown()`. Sin mando, devuelven exactamente lo mismo que antes.
- Los atajos del mando se suman en `Hotkeys.Down/Held`, así que respetan los mismos bloqueos que el teclado (tutorial, escritura de texto, asignación de teclas, menús abiertos). No se pueden reasignar.
- **Cambio de modo automático.** Mover el stick izquierdo o apretar A/X activa el cursor virtual en el mismo lugar donde estaba el del sistema, que se oculta. Mover el mouse, hacer clic o usar la rueda vuelve al mouse al instante. Los demás botones del mando (Y, cruceta, gatillos…) funcionan sin cambiar de modo, así que también sirven jugando con mouse o con el trackpad del Deck.
- Mientras se usa el mando, el EventSystem ignora la navegación clásica del Input Manager (ejes "Horizontal/Vertical", "Submit/Cancel", que también leen el joystick). Si no, A volvería a "apretar" el último botón seleccionado.
- El cursor virtual usa las mismas texturas que `CursorVisualManager` (normal, interactivo, presionado, alerta), así que en el Deck se ve el cursor de alto contraste. Si un día no hubiera textura, dibuja una flecha blanca con borde negro.

**Glifos de botones en pantalla.** Mientras el jugador usa el mando, los atajos de teclado que muestra la UI se reemplazan por el ícono del botón del mando. Al tocar el teclado o el mouse vuelve el texto original, que nunca se modifica: solo se oculta.

- Dónde: el atajo de cada botón de habilidad (cruceta para 1–4 y "RB + cruceta" para 5–8; la 9 y la 0 siguen mostrando la tecla); las etiquetas `(Hotkey: "C")`, `"R"`, `"I"` y `"M"` de la campaña; y el panel *Opciones › Accesos rápidos*. Con un mando conectado, ese panel muestra el botón del mando al lado de cada acción y agrega una sección "Mando" con los controles fijos: cursor, clic, clic derecho, cancelar, opciones, zoom y páginas.
- Tres juegos de íconos, según el mando: **Steam Deck** (A/B/X/Y, L1/R1, L2/R2, L3/R3), **Xbox / genérico** (A/B/X/Y de colores, LB/RB, LT/RT, LS/RS) y **PlayStation** (✕ ○ □ △, L1/R1…). En el Deck se usan siempre los del Deck, y siempre visibles: el trackpad llega como mouse y los botones traseros pueden llegar como teclas, pero siguen siendo el mando del jugador.
- Los íconos están en `Assets/Resources/GlifosMando/` (tres PNG de 1024×512, una celda de 128 px por botón) y se dibujan con `tools/glifos-mando/generar_glifos.py` (Python + Pillow; la fuente es DejaVu Sans Bold, de licencia libre). Para cambiar el estilo, editar el script y volver a generarlos; el orden de las celdas es el del enum `GlifoMando`.
- Código: `GlifosMando` (familia según el mando y recorte de sprites), `IconoGlifoMando` (componente que se pone sobre un texto de atajo), `EntradaMando.MostrarGlifos` y `EntradaMando.GlifoDeAccion`. Para mostrar un glifo en un texto nuevo: `IconoGlifoMando.Asignar(texto, EntradaMando.GlifoDeAccion(accion))`.

**Insignias en los botones y ayudas junto al cursor.** Con el mando en uso, algunos botones de la interfaz muestran en su esquina el botón del mando que hace lo mismo: Terminar turno (Y / △), Modo rápido (L3), Información enemiga (R3), Mejoras (cruceta ↑), Séquitos (cruceta →), Acampar (cruceta ↓), Bitácora (Vista), Opciones (Menú), el botón de Personajes (LB y RB a los lados), las pestañas de Opciones (LB / RB) y la X de cerrar de la Bitácora y de Séquitos (B / ○). Además, cuando el cursor del mando pasa sobre algo que se puede usar, aparece la A (✕ en PlayStation) junto a la punta; si además admite clic derecho (nodos del mapa, objetos en venta, equipo, actividades), también la X (□), y mientras se apunta una habilidad, la B (○) para cancelar. Componente: `InsigniaGlifoMando`; la lista de botones está en `ControladorEntradaMando.InsigniasEscena`. Solo se marcan botones cuyo atajo de mando hace exactamente lo mismo.

**Elegir sin mover el cursor.** En los eventos de campaña (y sus variantes de nodo de recursos y claro) cada opción muestra a su izquierda una flecha de la cruceta: ↑ la primera, → la segunda (con un solo botón, "Continuar", es ↑). Al apuntar una habilidad en combate, cada objetivo posible muestra arriba su botón (cruceta y, del 5.º al 8.º, RB + cruceta), ordenados como se leen en pantalla: la primera pulsación lleva el cursor ahí (se ve la probabilidad, como al pasar el mouse) y la segunda, o A, confirma; B cancela. En los dos casos la elección es un clic real del cursor sobre el botón o la unidad, con los mismos sonidos, bloqueos del tutorial y reglas que con el mouse. Mientras esas ventanas están abiertas, la cruceta no dispara sus atajos normales. Código: `AtajosOpcionesMando` (ventanas de decisión; se engancha al `EventosAdmin` y busca los `BotonEventoCampania` que crea en ejecución) y `ObjetivosMandoBatalla` (marcas de objetivo).

**Un botón del mando para cada ventana.** Además de los atajos fijos, cada ventana tiene sus botones marcados con el glifo correspondiente, siempre con la misma lógica: **Y** hace la acción principal (Continuar en las presentaciones de zona, victoria, derrota y lore; Comenzar y terminar batalla; Confirmar descanso; Aceptar en los nodos con personajes; Continuar en el asentamiento arrasado; Grabar epitafio; Siguiente en el tutorial; Continuar partida en el menú principal; Comenzar en la elección de zona). **B** cierra la ventana de arriba con su propia X / Volver / Salir. La **cruceta** elige opciones y, en la elección de zona, mueve las flechas. **LB / RB** cambian de pestaña. Como en los eventos, cada uno es un clic real del cursor y solo actúa si ese clic llegaría al botón: una ventana tapada por otra no responde, y el tutorial bloquea lo mismo que con el mouse. Cuando el botón actúa, no dispara su atajo de siempre en ese momento (Y no abre Personajes mientras confirma un descanso). El glifo aparece solo cuando ese botón se puede usar. También se pueden saltar los logos del arranque con A, B o Start. La lista completa está en `ReglasAtajosMando.cs`; el mecanismo, en `AtajoBotonMando` y, para las pestañas de la Bitácora, `CicloPestanasMando`.

**Velocidad del cursor y vibración.** En *Opciones › Accesos rápidos › Mando* hay una fila "Velocidad del cursor" con − / + (de 50 % a 200 %, de a 25 %) y otra "Vibración" (Sí / No). Un pulso muy corto confirma cada uso con A o X sobre algo interactuable y cada objetivo marcado. Se guardan en PlayerPrefs (`mando_velocidad_cursor`, `mando_vibracion`). La vibración se corta al salir del juego o al perder el foco.

**Textos que nombran el mouse o el teclado.** Con el mando en uso, toda frase del juego que habla de clics, del botón derecho, del mouse o de una tecla se muestra con el ícono del botón equivalente, en los cuatro idiomas. Ejemplos: "Haz clic sobre el nodo marcado" pasa a "Presiona Ⓐ sobre el nodo marcado"; "Right-click the selected Node" a "Press Ⓧ on the selected Node"; "Cierra el menú con la tecla "C"" a "… con Ⓨ"; "(Ver: Mantén Shift)" a "(Ver: Mantén L1)"; "点击箭头以继续" a "用Ⓐ选择箭头以继续"; "Pasá el mouse" a "Pasá el cursor".

- Cubre el tutorial (campaña y combate), los tooltips del tutorial, el Manual, las ventanas de Herrería, Mercaderes e Inventario, los eventos de sobrecarga, el tooltip de exploración de nodos, el de "Melee disponible", el ungüento de cicatrices, las camillas y las listas viejas de controles. Se pasaron las 89 reglas por los ~17 000 textos del juego (tutorial, tooltips, catálogo chino, escenas, `TRADU.cs` y textos de código): cambian 164 frases, todas las que nombran mouse o teclas, y ninguna fuera de lugar.
- El texto guardado no se toca nunca: la sustitución se hace al dibujar (`ITextPreprocessor` de TextMeshPro). `TRADU.cs`, el catálogo chino y cualquier código que lea `.text` siguen viendo el original, y al volver al teclado reaparece tal cual. Por eso no hizo falta tocar `TRADU.cs`.
- Los íconos dentro del texto salen de los mismos PNG: `GlifosTMP` arma un sprite asset por familia al arrancar y lo agrega como respaldo del sprite asset por defecto de TMP (EmojiOne), así funcionan también en textos que ya usan íconos de recursos o de combate. Miden un 15 % más que la letra. Si algo fallara, en lugar del ícono se escribe el nombre del botón entre corchetes, por ejemplo "[A]".
- Las reglas están en `TextoMando.cs`, ordenadas de la frase más específica a la más genérica. Si se agrega un texto nuevo que nombra el mouse o una tecla con otra redacción, se agrega una regla ahí. Para revisar la redacción sin abrir Unity: `python tools/glifos-mando/probar_reglas.py Assets/Scripts/Sistema/Mando/TextoMando.cs < textos.txt` (una frase por línea; marca con `*` las que cambian).

**Teclado en pantalla automático.** En el Steam Deck, al entrar al campo del epitafio (o a cualquier campo de texto) se abre solo el teclado de Steam, ubicado para no tapar el campo, y se cierra al salir. Usa los enlaces `steam://open/keyboard` y `steam://close/keyboard`, los mismos que usa SDL en el Deck, así que no hace falta integrar el SDK de Steamworks (`TecladoPantallaSteamDeck.cs`). El aviso "(STEAM + X abre el teclado)" sigue en el campo como respaldo.

## Cómo compilar

1. En Unity Hub, a la instalación `6000.3.20f1` agregarle el módulo **Linux Build Support (Mono)**. El backend de Standalone es Mono, así que no hace falta el toolchain de IL2CPP.
2. En el editor: `Tools > Linux - Steam Deck > Verificar preparacion`. Tiene que decir "Todo listo".
3. `Tools > Linux - Steam Deck > Build Linux x86_64 (release)`. Sale en `Builds/Linux/Release/TheBlackBreath.x86_64` (la carpeta `Builds/` ya está en `.gitignore`). La primera vez tarda más porque compila los shaders para Vulkan.
4. Para probar con logs y profiler, usar la variante `(development)`.

Desde línea de comandos:

```
Unity.exe -batchmode -quit -projectPath "C:\UnityProyectosNOborrar\GDD - Untitled" -executeMethod LinuxSteamDeckBuild.BuildReleaseCli -logFile build-linux.log
```

El preprocesador de build existente (`CampaignDebugZonesBuild`) corre igual que en Windows.

## Configuración en Steamworks

**Depot y lanzamiento.** Crear un depot de Linux con el contenido de `Builds/Linux/Release/`. En *Installation > General*, agregar una opción de lanzamiento: ejecutable `TheBlackBreath.x86_64`, sistema operativo **Linux + SteamOS**. Con un depot nativo, el Deck usa el build de Linux y no Proton. Si está disponible en la configuración de lanzamiento, conviene elegir *Steam Linux Runtime 3.0 (sniper)* para el build nativo.

**Steam Cloud (Auto-Cloud).** Las partidas viven en `Application.persistentDataPath`, que cambia según el sistema:

- Windows: `%USERPROFILE%\AppData\LocalLow\Silverland Games\The Black Breath\`
- Linux / Deck: `~/.config/unity3d/Silverland Games/The Black Breath/`

Configuración sugerida:

- Root: `WinAppDataLocalLow`, subdirectorio `Silverland Games/The Black Breath`, patrones `campaign_save*.json`, `campaign_save*.json.bak` y `campaign_save*.preview.jpg`, OS: todos.
- Root override: root original `WinAppDataLocalLow`, OS `Linux`, nuevo root `LinuxHome`, agregar/reemplazar ruta `.config/unity3d`.

No sincronizar `*.tmp`, `*.corrupt`, `*.recovery` ni la carpeta `Metrics/` (analítica local). El JSON de guardado es independiente del idioma del sistema (`JsonUtility`), así que una partida de Windows abre bien en el Deck y viceversa. Las opciones (PlayerPrefs) no viajan por la nube: en Linux se guardan aparte, en `~/.config/unity3d/Silverland Games/The Black Breath/prefs`.

**Configuración de Steam Input recomendada** (publicarla como configuración oficial desde el Deck). Desde que el juego lee el mando de forma nativa, la base es la plantilla **"Mando con trackpad como mouse"** (*Gamepad with Mouse Trackpad*): los botones, sticks y gatillos llegan al juego como mando y el mapeo de la sección anterior funciona tal cual. Encima de eso:

| Control | Acción | Asignación en Steam Input |
|---|---|---|
| Trackpad derecho | Cursor del sistema (el juego pasa solo a modo mouse) | Mouse (viene en la plantilla) |
| Clic del trackpad derecho | Clic izquierdo | Clic izquierdo (viene en la plantilla) |
| Pantalla táctil | Tocar = clic | Mouse (viene en la plantilla) |
| Trackpad izquierdo (menú táctil) | Habilidades 9 y 0, personajes 1–7 | Teclas 1 … 0 |
| L4 / R4 | Guardado rápido / Carga rápida | F5 / F9 |
| L5 | Manual (en batalla la cruceta izquierda es la habilidad 4) | H |

No asignar teclas a A, B, X, Y, la cruceta, los sticks, los gatillos ni los bumpers: el juego ya los lee como mando y quedarían duplicados. En Steamworks, declarar **soporte completo de mando**: todo el juego se maneja con el mando y la UI muestra los botones del mando.

## Pruebas antes de publicar

**Linux de escritorio** (cualquier distro con Vulkan):
- Arranca a resolución nativa y pantalla completa. En Opciones aparece la nativa aunque sea poco común; ventana / pantalla completa / sin bordes alternan bien.
- Campaña nueva **con el tutorial completo** (flujo protegido), al menos una batalla, guardado manual en dos slots con vista previa, cargar, salir y volver a cargar.
- Idioma chino: los caracteres se ven (la fuente CJK va dentro del build).
- `Player.log` sin excepciones; la línea `[Plataforma]` muestra `API=Vulkan`.

**Mando (Windows con un mando de Xbox o PlayStation, Linux de escritorio y Deck):**
- Sin tocar el mando, el juego tiene que comportarse exactamente igual que antes con mouse y teclado (es la regresión más importante).
- Mover el stick izquierdo: aparece el cursor virtual donde estaba el del mouse y el del sistema desaparece. Mover el mouse: vuelve el del sistema al instante.
- Con el cursor virtual: hover y tooltips en botones, unidades, casillas y nodos del mapa; clic con A en todos ellos; arrastrar ítems manteniendo A; clic derecho con X en ítems a la venta, ranuras de equipo, actividades y nodos.
- B cierra ventanas y cancela la habilidad activa; Start abre Opciones; en el campo de epitafio, B lo cierra.
- Batalla: Y termina el turno y salta la intro (el aviso "ESPACIO: Saltar intro" muestra el ícono de Y), la cruceta usa las habilidades 1–4 (RB + cruceta, 5–8), LB mantenido previsualiza hostiles, Vista alterna la vista táctica, R3 y L3 información enemiga y modo rápido. El stick derecho mueve la cámara y RT/LT hacen zoom.
- Campaña: Y abre Personajes, la cruceta abre Mejoras / Séquitos / Descansar / Manual, LB/RB pasan páginas en la Bitácora y el registro. Con Personajes abierto, LB/RB y la cruceta ← / → cambian de personaje sin abrir el Manual ni Séquitos. Vista abre la Bitácora. En Opciones, LB/RB cambian de pestaña.
- Ventanas con mando: con cada una abierta, apretar Y, B y la cruceta, y ver que hagan lo marcado y nada más. Ventanas: presentación de zona, preparar y terminar batalla, descanso (Y confirma, B cierra), nodo con personajes, santuario, asentamiento, Bitácora (← → pestañas, B cierra), inventario dentro de Personajes (B cierra solo el inventario), Herrería, Mercaderes (LB/RB), Curanderos (LB/RB), confirmaciones Sí/No, Opciones (B vuelve), menú principal (Y continúa, elección de zona), últimas palabras (Y graba). Con una ventana tapada por otra, sus botones no deben responder ni mostrar glifo.
- Eventos: cada opción tiene su flecha al lado y la cruceta la elige; probar un evento de dos opciones, uno de "Continuar", un nodo de recursos y un claro. Con un evento abierto, la cruceta no debe abrir Mejoras ni Séquitos por detrás.
- Objetivos: apuntar un ataque con varios enemigos, una curación sobre aliados y una habilidad con más de 4 objetivos (RB + cruceta). Revisar que las marcas queden arriba de cada unidad también con la cámara movida o con zoom.
- Glifos: al mover el stick o apretar un botón, los atajos de los botones de habilidad y las etiquetas `(Hotkey: …)` de la campaña pasan a íconos; al tocar una tecla o mover el mouse vuelven las teclas (en el Deck quedan siempre los íconos). Con un mando de PlayStation por USB en Windows tienen que aparecer ✕ ○ □ △. En *Opciones › Accesos rápidos*, con un mando conectado, aparecen la columna de botones y la sección "Mando"; sin mando el panel queda igual que antes.
- **Tutorial completo con mando** (flujo protegido): los atajos del mando respetan los mismos bloqueos que el teclado, pero los textos del tutorial nombran teclas (por ejemplo "2" para la segunda habilidad, que con mando es la cruceta derecha).
- Textos con mando: en el tutorial, las instrucciones amarillas tienen que mostrar íconos (Ⓐ, Ⓧ, Ⓨ, cruceta) en lugar de "clic", "botón derecho" o "tecla C"; en el Manual, la página de Movimiento y la de Exploración Activa; en Herrería y Mercaderes, la línea de ayuda de abajo. Al tocar el teclado vuelven las palabras originales. Probarlo en español, inglés, portugués y chino.
- Teclado en pantalla (Deck): en "Últimas palabras", al hacer foco en el epitafio se abre el teclado de Steam sin tocar STEAM + X, y se cierra al confirmar o cancelar.
- En el Deck, confirmar que la cruceta responde (hay reportes de Unity sobre la cruceta del Deck vía Steam Input en algunas versiones del Input System). Si fallara, el resto del mando sigue funcionando y las habilidades quedan en el menú táctil.

**Steam Deck, Modo Juego, con la configuración de Steam Input:**
- Primer arranque: calidad Media con texturas completas, texto al 110 %, 60 FPS (LCD) o 45 FPS (OLED), cursor de alto contraste. La línea `[Plataforma]` del `Player.log` muestra texturas, partículas, sombras, bloom y si el ajuste automático está activo.
- Ajuste automático: jugar una batalla grande y el mapa con clima. Si el juego no llega a sus FPS, en el log aparecen líneas `[Rendimiento] ajuste automatico: …`. Lo ideal es que no aparezca ninguna con la calidad por defecto; si aparecen, anotar cuáles y en qué momento del juego. Al tocar una opción gráfica tiene que aparecer `ajuste automatico apagado`.
- Revisar que nada se pise ni se corte en 1280×800: menú principal, HUD de campaña, mapa, Bitácora / Manual, ventanas de Mercaderes, Herrería e Inventario, HUD de batalla y barra de turnos, tooltips cerca de los bordes, **tutorial completo** (globos y resaltados).
- Escribir un epitafio con STEAM + X.
- Suspender y reanudar en campaña y en batalla.
- Guardado de seguridad: jugar más de 5 minutos en el mapa sin guardar y buscar en el `Player.log` la línea `Autosave de campania completado (seguridad periodica Steam Deck)`. Cerrar el juego a la fuerza y comprobar que "Continuar" retoma desde ahí. Con la batería por debajo de 15 % y desenchufado, debe aparecer `(bateria baja …)`. Durante una batalla o un viaje no tiene que aparecer ninguna de esas líneas.
- Conectado a un TV de 1080p y de 4K: la UI se acomoda sola.

**Correcciones posteriores:** el cursor del mando se dibujaba al tamaño de la imagen original (enorme); ahora mide ~40 px a 1080p (un 25 % más en el Deck), como el del sistema. El mouse tiene que moverse más de 6 px para sacar del modo mando (antes 3), y el cursor del sistema se vuelve a ocultar si otro script lo muestra. Los paneles de Jugabilidad y Accesibilidad de Opciones podían seguir suscritos a sus eventos después de destruidos (si nunca se habían abierto) y daban `MissingReferenceException` al cargar una batalla; ahora se desuscriben solos.

**Corrección de esta pasada:** el Canvas del cursor virtual usaba el orden máximo (32767) y la lista desplegable de actividades del retrato calcula "el mayor orden + 1": se desbordaba y quedaba detrás de la barra de personajes. Ahora el Canvas del cursor se apaga mientras no se usa el mando, y la lista ignora ese Canvas y nunca pasa de 32766 (`btnPersonaje.cs`, `CursorVirtualMando.cs`).

**Regresión en Windows 16:9:** la UI y las cámaras tienen que verse exactamente igual que antes. Para el resto de las proporciones, ver la sección *Resoluciones y proporciones de pantalla*.

## Resoluciones y proporciones de pantalla (06/12/2026)

Todo está pensado para que en **16:9 se vea exactamente igual que antes** y que el resto de las proporciones se adapte.

| Proporción | Ejemplos | Qué cambia |
|---|---|---|
| 16:9 | 1280×720, 1366×768, 1536×864, 1600×900, 1920×1080, 2560×1440, 3840×2160 | Nada. En 1440p y 4K la interfaz escala igual que en 1080p (más nítida). |
| 16:10 | 1280×800 (Steam Deck), 1440×900, 1680×1050, 1920×1200, 2560×1600, 2880×1800 | La interfaz usa el alto extra sin apretarse. Las cámaras muestran el **mismo ancho que en 16:9** y un poco más arriba y abajo: antes se recortaban los costados, y en batalla podían quedar afuera casillas de los bordes. |
| 21:9 y 32:9 (ultrawide) | 2560×1080, 3440×1440, 3840×1600, 5120×2160, 3840×1080, 5120×1440 | La interfaz no se recorta arriba ni abajo, y los elementos pegados a los bordes van a los bordes. Las cámaras muestran más a los costados (como antes). Los fondos del menú principal, que miden 2200×1200 y dejaban bandas vacías a los costados, se agrandan lo justo para cubrir la pantalla con el mismo margen que usa el parallax. |
| 4:3 y 5:4 | 1600×1200, 1280×1024 | Igual que 16:10, pero más marcado: mismo ancho visible que 16:9 y más alto. |

Qué se hizo:

- **Lista de resoluciones** (*Opciones › Gráficos*): se sumaron 1366×768 y 1536×864 (muy comunes en notebooks; la segunda es 1920×1080 con la escala de Windows al 125 %), 2880×1800, 1600×1200 y 1280×1024. Siguen apareciendo solo las que el monitor admite, más la resolución nativa si no está en la lista.
- **La resolución elegida se guarda por su valor** (`res_ancho` / `res_alto`) y no por su posición en la lista. Así, agregar resoluciones nunca le cambia la suya a nadie. La primera vez, el índice viejo (`res_index`) se traduce con la lista anterior.
- **Cámaras** (`AjusteAspectoPantalla.cs`): cada cámara en perspectiva que dibuja en pantalla pasa a usar un "sensor" 16:9 con ajuste *Overscan* de Unity. Es un cambio solo de proyección: en 16:9 la imagen es idéntica, y todo lo que convierte entre pantalla y mundo (clics, marcas sobre las unidades, tooltips) sigue alineado. Las cuentas que dependen del campo visual (el horizonte del Paso del Viento Helado, el diorama de batalla y los márgenes de paneo de la cámara de campaña) ahora usan `AjusteAspectoPantalla.FovVerticalEfectivo`. Código nuevo que calcule algo con `camera.fieldOfView` debe usar esa función.
- **Fondos de tamaño fijo** (`CubrirPantallaFondo.cs`): al cargar cada escena se buscan imágenes sin hijos que cubran la pantalla de referencia con tamaño fijo (no estiradas). Se agrandan solo si la pantalla es más ancha o más alta que 16:9, conservando el margen que les sobra en 16:9. Las que están dentro de listas con scroll, máscaras o layouts no se tocan.
- **Lienzos creados por código**: el cartel de habilidad enemiga, el destello de pantalla, la secuencia de exploración y el indicador de paso del tiempo usaban "Match 0,5". Ahora usan *Expand*, como el resto: igual en 16:9 y sin recortes en otras proporciones. El popup de términos (el que aparece al pasar el cursor sobre una palabra resaltada) tenía tamaño fijo en píxeles y en 4K se veía a la mitad; ahora escala como el resto de la interfaz.
- **Paneo por borde de la cámara de campaña**: la franja del borde de la pantalla que mueve la cámara medía 16 píxeles en cualquier resolución (finita en 4K). Ahora mide lo mismo que en 1080p, proporcional a la pantalla.

Para probar: en el editor, la vista *Game* permite elegir proporciones (agregar 2560×1080, 3440×1440, 5120×1440, 1920×1200, 1280×800 y 1600×1200). En cada una, revisar el menú principal (que los fondos cubran todo al mover el mouse), la elección de zona, el mapa de campaña (sobre todo en los extremos del mapa en ultrawide, que no se vea el vacío fuera del terreno), una batalla (que se vean todas las casillas en 16:10 y 4:3, y que el diorama de fondo cubra arriba y abajo), los tooltips cerca de los bordes y las ventanas de Bitácora, Mercaderes e Inventario.

## Auditoría de UI a 1280×800 (05/12/2026, segunda pasada)

**Prefabs instanciados en ejecución.** Se revisaron los 102 prefabs de UI, unidades, enemigos y proyectiles (`Prefabs/`, más los de UI en `Resources/` y en la raíz de `Assets/`), y una muestra de 6 VFX de habilidades de `Resources/VFX`. Los VFX comparten plantilla y todos usan Canvas de mundo; los prefabs de `Resources/ObjetosMapa` son decorado 3D del mapa. Ninguno trae un Canvas de pantalla con escalado propio: los paneles de pantalla viven en las escenas (cubiertos por el modo Expand) y los que se instancian, como el banter o los botones de habilidad, se insertan dentro de esos Canvas. Las barras de vida, el texto flotante y los íconos de estado van en Canvas de mundo 3D, a los que la resolución no afecta. Los paneles armados por código usan `Expand` o son elementos chicos y centrados.

Único detalle, sin efecto visible: `Prefabs/Casilla.prefab` tiene 3 Canvas de pantalla vacíos (uno bajo `VistaTactica`, apagado). No dibujan nada; se pueden borrar en una limpieza futura.

**Tamaño de texto.** Se midieron los 895 textos de pantalla de las escenas, multiplicando el tamaño de fuente por la escala de los objetos padres, la escala del lienzo en el Deck (0,667) y el texto inicial del Deck (110 %). La mediana queda en **13 px**, y el 93 % supera los 10 px. Por debajo del mínimo recomendado por Valve (9 px) quedan solo estos:

| px en Deck | Dónde | Notas |
|---|---|---|
| 5,7 | Campaña › `ContenedorBatalla/Canvas/Tooltip Costomov/textotooltip` | Autoajuste con mínimo bajo; solo se achica con textos largos. |
| 7,3 | Campaña › `ContenedorBatalla/Canvas/txtBattleStart` | Tamaño 10; probablemente la animación lo agranda. Verificar en el Deck. |
| 7,6 | Campaña › `V2-BarraPersonajes/…/V2-PersonajesInfo/Actividades/txtActividades` | Tamaño 10. |
| 8,1 | Campaña › `ContenedorBatalla/Canvas/TooltipBatalla - ArrancaActivo/textotooltip` | Autoajuste, mínimo 14 × escala. |
| 8,2 | Campaña › `ContenedorCampaña/Canvas/V2-Sequitos/Hotkey` | Etiqueta "(Hotkey: M)". |
| 8,2 | `Resources/GOBanter.prefab` › `Texto` | Autoajuste: 12,7 px como máximo, 8,2 px solo con frases largas. |
| 8,4 | Campaña › `UIMenuNodoPersonaje/Séquito Explicación` | Autoajuste. |
| 8,4 | Campaña › `V2-PersonajesInfo/Echar` y `…/Equipo` | Botones de 11–12. |
| 8,5 | Menú principal › `Fondo Disc/btDiscord/Text (TMP)` | Autoajuste. |
| 8,6 | Campaña › `BarraSuperior/Suministros/txtDescansos` | 32 × escala 0,37. |
| 8,8 | Campaña › `UIMenuNodoPersonaje/Flechas/Elige`, `V2Bitacora/Entrada1` | Tamaños 10–11. |
| 7,7–8,8 | `Prefabs/BotonHabilidad.prefab` › `Text (TMP)`, `-SubirNivel/Ultimo/Elige` | Depende de la escala de la barra donde se insertan. |

En los paneles de Opciones armados por código (Gráficos, Jugabilidad, Accesibilidad, Atajos y Guardado), las notas al pie usan 10 px dentro de un contenedor con escala 1,15: dan **8,4 px** en el Deck. Las etiquetas de 11–12 px quedan en 9,3–10,1 px.

**Decisión: no se tocó nada de esto.** Subir el texto inicial del Deck de 110 % a 115 % solo bajaría los casos de 13 a 10. Un "mínimo forzado" automático podría hacer que textos en cajas de tamaño fijo se corten o salten de línea. Si se quiere pulir, conviene subir a mano, en el editor, el tamaño de los elementos de la tabla (por ejemplo de 10 a 12) y mirar cómo quedan en 1920×1080 y en 1280×800. Todos se pueden achicar en PC sin perder lectura.

## Perfilado de rendimiento en el Deck

**Medidor integrado (sin Profiler).** Lanzar el juego con la opción `-medir-rendimiento`: en Steam, *Propiedades > General > Opciones de lanzamiento* → `%command% -medir-rendimiento`. Sin esa opción el medidor no existe, en ninguna plataforma (`Scripts/Sistema/MedidorRendimiento.cs`). Con la opción activa, cada 30 segundos escribe en el `Player.log` una línea como esta (valores de ejemplo):

```
[Rendimiento] contexto=batalla; escena=ES-Campaña; FPS=58.7; ms prom=17.0 p95=19.8 max=41.2; tirones>33ms=3 >50ms=0; CPU principal=9.1 render=4.0 GPU=14.2 ms; memoria Unity=1650 MB mono=210 MB GC=4; calidad=1 vSync=1 1280x800
```

Los valores de CPU y GPU solo aparecen si en *Player Settings > Other Settings* se activa **Frame Timing Stats** para ese build de medición. Sirven para saber dónde está el cuello de botella: si la GPU se acerca al presupuesto, conviene bajar efectos; si el hilo principal se acerca, el problema está en scripts o física. En Linux / Deck, el log está en `~/.config/unity3d/Silverland Games/The Black Breath/Player.log`; desde el Modo Escritorio se puede copiar a un pendrive o por la red.

**Presupuesto por cuadro.** Deck LCD a 60 FPS: 16,7 ms. Deck OLED a 45 FPS (vSync 2): 22,2 ms. La referencia útil es el **p95**: si queda por debajo del presupuesto, la experiencia es estable; el promedio solo no alcanza para saberlo. Los tirones de más de 50 ms son los que se notan.

**Qué jugar mientras se mide** (unos 2 o 3 minutos de cada uno, en calidad Media, que es la que viene por defecto en el Deck):
1. Menú principal, que tiene partículas.
2. Mapa de campaña en Bosque Ardiente y en Paso del Viento Helado: niebla de guerra, clima y fuego.
3. Viaje de la caravana entre nodos.
4. Batalla grande (8 a 16 unidades) con habilidades de área y VFX.
5. Bitácora y Manual abiertos.
6. Tormenta de nieve y Aliento Negro, si aparecen.

**Ajuste automático.** En el Deck, el juego baja solo un detalle por vez si no llega a sus FPS (ver la tabla del principio). Cada cambio deja en el log una línea `[Rendimiento] ajuste automatico: <qué bajó> (<porcentaje> de cuadros lentos, objetivo <FPS>)`. Para medir la calidad por defecto sin que se mueva nada, elegir *Media* en Opciones antes de medir: eso apaga el ajuste automático. Para volver a activarlo hay que borrar la clave `deck_ajuste_auto` de las preferencias (o el archivo `prefs`).

**Perillas existentes si no alcanza** (ninguna requiere código nuevo). La calidad *Baja* apaga HDR, bloom, AA y partículas del menú, reduce partículas y deja una de cada N luces de llama. Desde Opciones, sin cambiar de nivel, se pueden ajustar por separado AA, sombras, texturas, oclusión ambiental, bloom, profundidad de campo y partículas (`GraphicsQuality`). Como último recurso, el menú de rendimiento del Deck permite limitar los FPS (por ejemplo a 40 o 30) sin tocar el juego.

**Profiler completo, si hace falta ir más fondo.** Hacer un build `(development)` desde `Tools > Linux - Steam Deck`, copiarlo al Deck (con el *SteamOS Devkit Client* de Valve o a mano), lanzarlo y, con el Deck y la PC en la misma red, conectar desde *Window > Analysis > Profiler* eligiendo la IP del Deck. Hay que tener en cuenta que un build de desarrollo rinde algo peor que uno release.

## Límites conocidos y decisiones abiertas

- **Progreso dentro de una batalla.** El juego no permite guardar en medio de un combate, así que si el Deck se apaga suspendido durante una batalla, se retoma desde el autoguardado previo al combate. Es el mismo comportamiento que en PC.
- **"Verificado": lo que queda.** Del lado del código no queda nada pendiente de la lista de Valve: el juego se juega entero con mando, la UI y los textos muestran los botones del Deck, el texto es legible a 1280×800, el teclado en pantalla se abre solo y no hay launcher. Falta la parte práctica: compilar, pasar la lista de pruebas de arriba en un Deck real (tutorial completo con mando, en los cuatro idiomas) y pedir la revisión en Steamworks. Los atajos de las habilidades 9 y 0 y de cambiar de personaje siguen sin botón directo (quedan en el menú táctil del Deck) y los botones del mando no se pueden reasignar; ninguna de las dos cosas es requisito.
- **Teclado en pantalla bajo Proton.** El enlace `steam://open/keyboard` está probado por SDL en Linux nativo; si alguna vez se publica solo el build de Windows para el Deck (Proton), verificar que el teclado se abra igual. Tampoco hay atajos de mando para las habilidades 9 y 0 ni para cambiar de personaje (quedan en el menú táctil del Deck), y los botones del mando no se pueden reasignar.
- **Primer clic tras volver del mando al mouse.** Si se vuelve al mouse haciendo clic sin moverlo antes, ese primer clic no llega a los objetos del mundo (unidades, casillas, obstáculos); en la UI sí llega. En la práctica casi siempre se mueve el mouse antes de hacer clic.
- **Tooltips con pantalla táctil.** Todo el hover del juego depende solo de la posición del cursor (eventos de UI, `OnMouse*` y raycasts desde `EntradaPuntero.Posicion`), y ningún tooltip se cierra al hacer clic. Con la pantalla táctil mapeada a mouse en Steam Input, el toque lleva el cursor al dedo y lo deja ahí, así que el tooltip aparece al tocar y queda visible hasta tocar otra cosa. La contra es que el toque también hace clic: para leer el tooltip de una habilidad hay que seleccionarla, aunque se cancela con B o L2. Verificarlo en el Deck; con el trackpad funciona como en PC.
- **GameAnalytics.** Si en `Resources/GameAnalytics/Settings` no hay claves para Linux, el juego sigue con el registro local y lo informa una sola vez en el log. Si se cargan claves para Linux, probar que el SDK 8.0.1 inicialice en el Deck.
- **Graphics Jobs** está activo para Linux en Player Settings. Si en el Deck aparecen cuelgues o artefactos raros con Vulkan, es lo primero que conviene apagar para Linux.
- **Ultrawide en los extremos del mapa.** En 21:9 y 32:9 la cámara de campaña muestra más a los costados (como antes de esta pasada). Si en los extremos del mapa se ve el vacío fuera del terreno, habría que limitar el paneo según el ancho visible, o recortar el campo visual horizontal para proporciones mayores a 21:9. En super-ultrawide (32:9), la interfaz va de punta a punta de la pantalla: no hay opción para concentrarla en el centro. Agregarla implica mover todos los paneles de la escena a un contenedor 16:9, con riesgo para el código que los busca por ruta.
- **Valores de partida, no medidos.** El perfil del Deck (Media con texturas completas) y los umbrales del ajuste automático son una base razonable para el hardware del Deck, pero no se midieron en uno real. Si el medidor muestra que la calidad por defecto ya baja detalles en partes comunes del juego, conviene ajustar el preset del Deck en `GraphicsQuality` (por ejemplo, partículas en Baja de entrada) en lugar de depender del ajuste automático.
- **Precompilación de shaders.** En Linux, Steam precompila los shaders de Vulkan de los juegos nativos (*Shader Pre-Caching*, activo por defecto en el Deck). Los primeros minutos de la primera partida pueden tener tirones mientras se arma esa caché, y después desaparecen. No conviene juzgar el rendimiento por la primera sesión.
- **45 FPS en el Deck OLED** es una decisión de batería y estabilidad: el juego es por turnos. Si se prefiere 90 FPS, cambiar `LinuxDeckRuntime.ResolverVSyncCount`.
- La validación en esta pasada fue de código: no había compilador de C# disponible, así que **el primer paso es abrir el proyecto en Unity y confirmar que compila** (en especial `Assets/Scripts/Sistema/Mando/` con el paquete recién agregado). Tampoco se ejecutó en un Deck real: la lista de arriba es la validación pendiente, y el tutorial en 16:10 es el punto con más riesgo de diferencias visuales.
