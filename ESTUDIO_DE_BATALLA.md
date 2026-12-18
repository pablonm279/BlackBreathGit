# Estudio de Batalla

Herramienta para montar cualquier batalla de Black Breath a mano, jugarla tal cual es en el juego, cambiar todo en vivo y grabarla para redes. Incluye un modo automático para que un agente grabe, edite y deje listos los videos.

## Cómo abrirlo

En Unity, menú **Tools > Estudio de Batalla**:

| Opción | Qué hace |
|---|---|
| Abrir Estudio (montaje) | Abre `ES-Campaña`, entra en Play y muestra el panel de montaje |
| Abrir escena guardada... | Igual, con un montaje ya cargado |
| Lanzar escena y grabar... | Arma esa batalla, la graba entera y vuelve al panel al terminar |
| Abrir carpeta del Estudio | `Documentos/Black Breath Estudio` (escenas, videos, publicaciones) |
| Construir build del Estudio (Windows) | Copia del juego con el Estudio, para los agentes. No cambia la plataforma ni los ajustes |

El Estudio arranca una campaña descartable: **no guarda partidas, no toca el tutorial, no manda métricas** y al terminar la batalla no vuelve al mapa. Fuera del Estudio el juego no cambia: el código solo se compila en el editor y en el build del Estudio (define `ESTUDIO_BATALLA`).

## Teclas

| Tecla | Acción |
|---|---|
| **F8** | Muestra u oculta el panel |
| **F7** | Empieza o corta la grabación |
| **Mayús+F7** | Marca "momento bueno" (el editor automático lo prioriza) |
| **Pausa** | Congela el tiempo |

Mientras el puntero está sobre el panel, el campo de batalla no recibe clics.

## Panel de montaje (antes de la batalla)

- **Escenario**: zona (Bosque, Paso, Nedukazal), subterráneo, los 12 climas, inicio normal / emboscada / despliegue manual / defensa de caravana, fondo fijo o al azar, quitar obstáculos, saltar la intro, semilla (repite la misma batalla), ronda de refuerzos, recargas iniciales (apagadas por defecto: todas las habilidades listas desde el primer turno), velocidad.
- **Héroes** (hasta 4): clase, nivel, apariencia, nombre, columna y fila, vida inicial, todas las habilidades o solo las elegidas, sin recarga.
- **Enemigos**: catálogo completo armado desde las facciones de cada zona, con buscador. Para cada uno: columna, fila, vida, o entrada como refuerzo.
- **Milicia**: lanceros y ballesteros, con posición. Los maneja la IA aliada del juego.
- **Control**: autopiloto de héroes, suerte de héroes y enemigos (normal / siempre 20 / siempre 1) y **guion** (paso a paso: actor, habilidad, objetivo, dado forzado, movimiento previo).
- **Grabación**: grabar automáticamente, desde la intro o el primer turno, 24/30/60 fps, cuánta interfaz se ve, tiempo máximo, cerrar al terminar.
- **Escenas**: guardar, cargar y lanzar montajes (`Documentos/Black Breath Estudio/Escenas/*.json`).

## Panel en vivo (F8 durante la batalla)

- **General**: grabar, marcar momento, pausa y velocidades (0,25x a 2x), interfaz (todo / sin paneles / nada), suerte por bando, "próxima tirada crítica / fallo" para quien juega, autopiloto, cambiar el fondo, quitar obstáculos, Repetir, Montaje, Salir.
- **Unidades**: lista de todos; para la elegida: curar, matar, quitar, vida, ±AP, recargas a 0, Valentía al máximo, próxima tirada, estados (sangrado, veneno, ardiendo, aturdido, congelado, evasión, escudado, invulnerable) y mover a cualquier casilla.
- **Aparecer**: enemigo del catálogo, héroe nuevo o miliciano en la casilla que elijas. Lo que aparece en plena batalla actúa al final de la ronda.
- **Cámara**: zoom, desplazamiento y seguir a quien juega, sumado a la cámara del juego.

## Situaciones de campaña

Arriba del montaje hay un selector **Batalla / Campaña**. En Campaña, el Estudio arranca una campaña nueva generada en la zona elegida y deja la caravana en el mapa, libre: viajás con clic como en el juego, sin combates forzados. **▶ Lanzar campaña** la prepara (cada lanzamiento genera un mapa nuevo; la semilla repite el mismo).

Pestañas del montaje:

- **Situación**: zona, clima (y si queda fijo aunque el juego vuelva a tirar), hora (amanecer, mediodía, atardecer, noche, madrugada o exacta), permitir peleas, mostrar todos los caminos, semilla y velocidad. Nedukazal es siempre de noche.
- **Caravana**: usar tus héroes (los mismos editores que en batalla) o la caravana al azar del juego, y recursos (civiles, esperanza, suministros, materiales, bueyes, oro; -1 deja lo del juego).
- **Viaje**: pasos en orden, que se ejecutan cuando la caravana está quieta:
  - **Viajar**: destino `auto`, `columna,fila` de un nodo vecino o `tipo:N`. Antes de salir, el destino puede convertirse en otro tipo de nodo (batalla, élite, evento, claro, asentamiento, recursos, puesto comercial, campamento, ataque a la caravana, santuario, salvamento), y ya se ve así en el mapa. Si se elige un evento, sale al llegar (el destino pasa a ser nodo de evento si hace falta).
  - **Evento**: abre ese evento en el acto.
  - **Clima**, **Hora** y **Esperar** (segundos).
  - **Viaje automático**: sin pasos pendientes, la caravana elige caminos sola (evita asentamientos, puestos, campamentos y santuarios porque abren pantallas que hay que manejar a mano).
  - **Decisiones en eventos**: «Decido yo», «Siempre A», «Siempre B» o «Al azar». El piloto deja leer el evento, elige, espera la tirada y aprieta «Continuar».
  - Abajo está la lista de todos los eventos con su número.

Sin peleas, el juego pasa de largo las batallas y emboscadas de los nodos y no descuenta esperanza ni suministros (es su modo de prueba). Las batallas que abre un evento (p. ej. «Defender» en «Civiles en apuros») se descartan solas. Con peleas, la batalla se prepara y se juega como en el juego (el panel en vivo de batalla aparece solo) y al terminar se vuelve al mapa.

Panel en vivo (F8) en el mapa:

- **General**: grabar, marcar, pausa y velocidad (hasta 3x para viajes), interfaz (todo / **solo eventos** / nada), clima en vivo y fijo, hora, permitir peleas, mostrar caminos, Repetir, Montaje, Terminar, Salir.
- **Viaje**: viaje automático, decisiones en eventos, «destino como» (tipo de nodo) y la lista de vecinos con **Convertir** y **Viajar**.
- **Eventos**: buscador con todos los eventos y los botones **Ahora** y **Al llegar**.
- **Cámara**: zoom y desplazamiento; «seguir» sigue a la caravana.

Si la escena graba, la grabación termina al cumplirse los pasos (más los segundos extra), al llegar al máximo de segundos o con **Terminar**. Los marcadores de campaña son `viaje`, `llegada`, `evento` (con el título), `eleccion`, `clima` y `batalla`. Para editar clips con eventos conviene el estilo `marco` (por defecto) o `--formato horizontal`: un panel de evento no entra en un recorte vertical. `--estilo recorte` queda bien en viajes, porque sigue a la caravana.

Ejemplos: `05_campania_paso_tormenta.json` (guion: hielo quebradizo de noche, claro y amanecer) y `06_campania_nedukazal_automatico.json` (viaje automático).

## Grabación

- Graba en tiempo real a fps fijos, con el audio del juego. Si el juego va más lento, repite cuadros para que el video dure lo mismo que la acción.
- Resultado en `Documentos/Black Breath Estudio/Videos/`: `<escena>_<fecha>.mp4`, `.wav` y `_marcadores.json`, con cada turno, habilidad, crítico, muerte, ronda, aparición y victoria con su segundo exacto y su posición en pantalla.
- Graba al tamaño de la ventana de juego. En el editor, poner la vista Game en 1920x1080 antes de grabar; el build del Estudio ya abre a 1920x1080.
- Necesita ffmpeg para armar el MP4. Lo busca en la variable `ESTUDIO_FFMPEG`, en `Documentos/Black Breath Estudio/ffmpeg.txt`, en el PATH y en `C:\Program Files\Krita (x64)\bin\ffmpeg.exe`. Sin ffmpeg quedan los cuadros JPG sueltos.

## Edición automática

```powershell
python tools/estudio-batalla/editar_video.py "<video crudo>.mp4" --titulo "La Duelista no perdona" --subtitulo "Un crítico y se acabó"
```

Elige los mejores momentos por los marcadores, pone en cámara lenta el golpe más fuerte, arma un vertical 1080x1920 (video entero sobre fondo desenfocado, o `--estilo recorte` siguiendo la acción), agrega título, subtítulo y cierre "BLACK BREATH · Wishlist en Steam", y deja portada y texto sugerido. También `--formato cuadrado|horizontal`, `--duracion`, `--musica` y `--solo-plan`. Necesita Pillow (`pip install pillow`).

## Estado (2026-12-18)

Probado de punta a punta en una copia aislada del proyecto (`D:\EstudioBatallaSandbox`) y en el build:

- Montaje, lanzamiento, cambio de zona (Paso), tormenta de nieve, milicianos, autopiloto, guion, fin de batalla, grabación con audio y armado del MP4: funcionan.
- Aparecer enemigo, miliciano y héroe en plena batalla, y mover unidades: funcionan (entran al orden de turnos y juegan).
- Build del Estudio: `D:\BlackBreathEstudio\Build\BlackBreathEstudio.exe` (7 GB, por eso en D:). `Documentos/Black Breath Estudio/build.txt` dice dónde está; el menú y `ciclo_agente.ps1` lo leen.
- En `Publicaciones/Pendientes` quedaron dos videos de muestra hechos por el ciclo completo. En `Rechazados`, dos intentos fallidos de las pruebas.
- Situaciones de campaña (agregadas el 2026-12-18 a la mañana): probadas en el editor del sandbox con grabación (guion en el Paso con tormenta y evento forzado, viaje automático por Nedukazal) y con la prueba de capturas del panel. Se repitió la regresión del modo batalla (guion de Partir y prueba del panel): sin cambios.
- Todavía no probado: el panel con mouse y teclado de verdad (solo con capturas automáticas), la publicación en Instagram (falta la cuenta) y la tarea programada cada 2 días (no se creó).

Observado durante las pruebas (del juego, no del Estudio; no se tocó):

- La reacción Riposte de la Duelista tiró `NullReferenceException` en `Habilidad.TiradaAtaque` (desde `Estocada.EjecutarRiposteContra`) una vez en el build. `Estocada.cs` y `Habilidad.cs` tienen cambios sin commitear de otro trabajo.
- La IA enemiga a veces registra «supero el tiempo limite al ejecutar ...»; pasa también sin grabar.
- Un `dado: "critico"` fuerza un 20, que casi siempre es crítico pero puede fallar contra algunas defensas.
- Los nombres en los marcadores y textos salen en el idioma guardado del juego (inglés en esta PC). El Estudio no lo cambia para no pisar la preferencia del juego.

## Modo automático (agentes)

```powershell
BlackBreathEstudio.exe -estudio "<escena>.json" -estudio-auto -estudio-grabar -estudio-salir -screen-width 1920 -screen-height 1080 -screen-fullscreen 0
```

Arma la batalla, la juega con el autopiloto (y el guion si lo hay), graba, escribe los marcadores, arma el MP4 y se cierra. `tools/estudio-batalla/ciclo_agente.ps1` hace todo el ciclo: grabar, editar y dejar la publicación en `Publicaciones/Pendientes/` para que la apruebes.

## Pruebas automáticas (para agentes o después de cambios grandes)

Con Unity cerrado sobre ese proyecto (y sin `-batchmode`, porque el juego tiene que dibujar):

```powershell
& "C:\Program Files\Unity\Hub\Editor\6000.3.20f1\Editor\Unity.exe" -projectPath . -executeMethod EstudioEjecucionEditor.Ejecutar -estudioEscena "<escena>.json"
```

Graba la escena en el editor y cierra Unity al terminar (sirve si no hay build).

```powershell
& "C:\Program Files\Unity\Hub\Editor\6000.3.20f1\Editor\Unity.exe" -projectPath . -executeMethod EstudioPruebaPanel.Ejecutar -estudioEscena "<escena>.json" -estudioCapturas "<carpeta>"
```

Recorre el panel, lanza la batalla, hace aparecer un enemigo, un miliciano y un héroe, mueve una unidad, juega con autopiloto y guarda capturas de cada pantalla. El informe sale en el log como `[Estudio] Prueba de panel`.

```powershell
& "C:\Program Files\Unity\Hub\Editor\6000.3.20f1\Editor\Unity.exe" -projectPath . -executeMethod EstudioPruebaCampania.Ejecutar -estudioEscena "<escena de campaña>.json" -estudioCapturas "<carpeta>"
```

Lo mismo para campaña: montaje, lanzamiento, nodo convertido, viaje con evento forzado, piloto de eventos, clima y hora en vivo, evento al instante e interfaz «solo eventos». Deja `informe_campania.txt` en la carpeta de capturas.

## Agente de redes

- Instrucciones para el agente: [tools/estudio-batalla/AGENTE_REDES.md](tools/estudio-batalla/AGENTE_REDES.md).
- Publicación: `tools/estudio-batalla/publicar_instagram.py` sube como Reel solo lo que muevas a `Publicaciones/Aprobados/`. Necesita una cuenta profesional de Instagram ligada a una página de Facebook, una app de Meta con `instagram_content_publish` y el token en `Documentos/Black Breath Estudio/instagram.json` (nunca en el repo). Probar primero con `--probar`.

## Archivos

| Ruta | Contenido |
|---|---|
| `Assets/Scripts/Estudio/` | Todo el Estudio (runtime). `ModoEstudio.cs` es lo único que llama el juego |
| `Assets/Scripts/Estudio/EstudioCampania.cs` | Situaciones de campaña: preparación, pasos de viaje, piloto de eventos |
| `Assets/Editor/Estudio/EstudioBatallaMenu.cs` | Menú y build |
| `tools/estudio-batalla/` | Escenas de ejemplo, edición, publicación, ciclo del agente, ganchos |

Ganchos de una línea en el juego (todos terminan en `// Estudio de Batalla`, y `aplicar_ganchos.py --verificar` dice si están): `AdministradorEscenas.FinDeBatalla`, `SaveGameService.TryWriteSaveFile`, `SaveSlots.TryWritePreview`, `RuntimeAnalytics.EnsureProviderReady`, `CampaignManager.ConfigurarEstadoTutorialNuevaCampania`, `SuerteCombate.AjustarD20YaTirado`, `BattleManager.ReforzarFocoCamaraImpacto` y `CatalogoEventosCampania.TryObtenerEventoAleatorio` (evento forzado de campaña). Lo demás usa métodos públicos o reflexión (`EstudioReflexion`): si el juego renombra un método privado, el Estudio avisa por consola en lugar de romper la compilación.

## Límites conocidos

- Los enemigos no se pueden manejar a mano: usan la IA del juego (sus habilidades son de IA). Sí se controla dónde están, su vida, sus estados y sus tiradas.
- El autopiloto de héroes es simple: prioriza curar si alguien está bajo de vida y si no la habilidad hostil más cara, y avanza si no llega. Para una jugada exacta, usar guion.
- En batalla, el clima se elige al armarla; cambiarlo en vivo no está soportado (en campaña sí).
- En campaña, el piloto solo maneja eventos: asentamientos, puestos comerciales, campamentos, santuarios y la preparación de batallas con peleas se manejan a mano.
- Cambiar la hora adelanta el reloj sin consumir raciones ni mover el Aliento Negro.
- La pausa congela `Time.timeScale`; algunos retrasos del juego en tiempo real pueden seguir corriendo.
- La grabación es en tiempo real: en una PC lenta se repiten cuadros (el video no se acelera ni se desfasa del audio).
