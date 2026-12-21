# El Aliento Negro — control de cierre local (19/12/2026)

Este registro distingue **fuente local**, **compilación**, **prueba de juego** y **build entregada**. La raíz del proyecto activa es `C:\UnityProyectosNOborrar\GDD - Untitled`; la copia anidada y Git no son fuente para esta revisión. No se publica ni se reemplaza una build anterior.

| Cambio acordado | Estado y evidencia | Prueba que falta |
|---|---|---|
| Cinco raíces del Árbol de los Lamentos | Prefab y atlas propios: marrón oscuro, base gruesa, +12% de altura. El cargador ya admite su atlas compacto sin cambiar el de Raíz Maldita. Entrada separada en Estudio. Unity aislado ejecutó catálogo y spawn, mostró las cinco, verificó contacto del látigo a 0,45 s y raíz común intacta. | Estudio completo y encuentro 11 de campaña. |
| Bramido de Lamento del Bosque | MP3 elegido y recurso local coinciden byte por byte. Un disparo por lanzamiento, no por enemigo; sonido anterior de respaldo. | Escuchar la mezcla en combate. |
| Fondo del jefe y dos VFX del Árbol Maldito | Fondo instalado: 8 archivos verificados por contenido, con respaldo; campaña ID11 y Bosque/Fondo 3 de Estudio. Los otros dos instaladores son versiones del mismo VFX, no dos habilidades: raíces rechazado, espectral desde la calavera ya integrado. Se conservó la tirada de daño más nueva y no se corrieron. | Ver el encuadre y el VFX espectral en juego. |
| Luz Sagrada y altar | Fuente verificada: sol fijo con halo y escala sincronizados, tamaño ×0,60 y altura 0,948, mínimo de alcance 1,539; alcance ordinario intacto. Altar aplica y anuncia cuatro días. | Render en campaña, de día y de noche. |
| Signo de pregunta | Shader efectivo del nodo misterioso 3D: halo y reflejo 0,31; pulso 0,19. Nedukazal usa esa ruta. | Lectura en Nedukazal con Masacre. |
| Consejos | Arte, flecha/aro animado, Escape en tercera ronda con excepción de Táctico, sobrepeso revalidado y reinicio de avisos en accesibilidad comprobados en fuente. «Destroy obstacle» quedó sin cambiar por pedido. | Estados, lectura, controles y persistencia del reinicio en la build vigente. |
| Folio, precombate y nivel | Integración Folio en campaña y combate; AP rosa y pruebas aisladas de primer hover. Confirmación de nivel comprueba puntos asignables; tarjetas de precombate separan estados en la fuente. | Campaña, precombate con dos estados y ramas III→IV en build; 16:9/16:10. |
| Descanso y HUD | Feria +15, Artistas +5 aparte y cálculos de raciones/obras; pruebas previas de 7 casos. Contadores de recursos presentes. | Render/transiciones de HUD y avisos en partida. |
| Balance y habilidades | Sifón limpia la marca si el objetivo muere o se desactiva, sin tocar recompensa; Corte aplica Sangrado 4/4/5/6/5 y conserva la progresión de inmovilización; Luz Cegadora ×0,80 de daño sin tocar Llama Divina; umbrales futuros XP +12% conservando guardados; Persuasiva +10 puntos solo al orador. Encuentros: bandas por fase, apertura más suave, +2 nocturno en normales y refuerzos. Verificado en fuente. | Combate/campaña en ejecutable nuevo. |
| Herrería | Se corrigió un alcance sobrante: el +12% solo aplica a mejoras de arma, no a armaduras. Compra, cobro y beneficio no cambian fuera del aumento acordado. | Compilación consolidada y ver precio en interfaz. |
| F7 y miliciano sobre fuego | Diagnósticos, no se cambió la conducta: F7 alterna grabación y no modifica la velocidad del puntero en el código del Estudio; no se reprodujo la lentitud de Windows. La milicia puede entrar sobre una trampa si no hay casilla libre segura, pero no se reprodujo aquel caso. | Reproducir los casos; cambios de Windows o reglas nuevas requieren decisión aparte. |

## Build y aprobaciones
- Build autorizada: **Estudio de Batalla de Windows**, en una carpeta nueva. **Generada y arrancada** en `D:\BlackBreathEstudio\Build-Cierre-2026-12-19` (Unity reportó éxito: 2 min 47 s). Abrir `Abrir prueba del jefe.cmd` en esa carpeta. Carga el montaje nuevo `Jefe_Arbol_Fondo_y_Raices_Nuevas.json` con Fondo 3 y las cinco raíces del jefe, sin cambiar `Jefe_Arbol.json`.
- Build anterior del Estudio: `D:\BlackBreathEstudio\Build` (ensamblado previo a la corrección de raíces). La build pública no se modificó.
- No se publicó en Steam ni se tocó Git. Publicar, reemplazar la demo pública o cambiar ajustes del sistema no está autorizado por este cierre.
- Una compilación correcta no certifica lo que se ve. Para cerrar cada cambio, registrar punto de entrada, prueba reproducible, evidencia local, fecha y build exacta; si una prueba está bloqueada, registrar el bloqueo y no trasladar el diagnóstico al usuario sin explicarlo.

## Evidencia de la build del Estudio
- El ejecutable nuevo cargó el montaje, colocó una instancia de Árbol de los Lamentos y cinco de RaizLamentosJefe y llegó a «inicio de batalla» en Direct3D 11. No registró «Falta el atlas», «Enemigo desconocido» ni excepciones en esa prueba.
- La prueba automática de grabación con ventana oculta produjo un cuadro negro en la muestra inspeccionada: **no certifica encuadre ni mezcla**. El atlas marrón y el cuadro de contacto del látigo sí se documentaron antes en Unity aislado. La revisión visual del fondo en Estudio con ventana visible y del encuentro real de campaña queda abierta.
- Huella de Assembly-CSharp.dll (SHA-256): `F5BCCFE8D6FC3986FD829F8BE9FABF9C9B870D485F219318FA9558CFA00E91F5`.
- No generé una nueva build pública ni una nueva build de campaña en este turno. Que el Estudio compile y arranque no reemplaza una vuelta limpia de tutorial a jefe.

## Otras comprobaciones de regresión antes de publicar
- Tutorial completo protegido, de partida nueva a jefe; rendimiento en el equipo más lento. Ver especialmente capas de tooltips sobre AP, menú de descanso, caminos y entradas desde campaña. No aprobado para publicar con esta prueba.
- Espectros: revisar que sea visible la transparencia al iniciar combate, además de refuerzos; hay un diagnóstico de Animator previo, no confirmación de corrección en este cierre.
- Animaciones/VFX de unidades y cambios de mapa que vienen de otros encargos: esta build contiene la fuente local tal como estaba, pero no certifica esos cambios uno por uno. Revisarlos con su auditor y su escena antes de marcarlos como listos.



## Seguimiento del latigazo y de la build de captura

- El lanzador nuevo abre el ejecutable BlackBreathEstudio.exe en la misma carpeta Build-Cierre-2026-12-19; GUID de build: 03fbcc37819a47bdae0598595126a2ab. El atajo de siempre sigue apuntando a la build anterior.
- En la revisión de la build nueva, Pablo vio un recorte vertical del latigazo y señaló que Bosque Ardiente > Fondo 3 no muestra el arte esperado. El fondo alternativo sirvió solo para la captura; no valida el mapeo de Fondo 3 ni el fondo/suelo del encuentro de campaña. La mezcla del Lamento y la inclusión de la bufanda aprobada del Rufián espadachín en esta build todavía no están verificadas; el arte regenerado no está aprobado.
- El atlas corregido del latigazo se aplicó a la copia local después de pasar la prueba aislada en Unity 6000.3.20f1: 48 cuadros en orden y pivote centrado, contacto en cuadro 22 a 0,45 s, misma altura de apoyo y retorno a reposo; la raíz común permaneció separada. En el análisis de alfa el borde derecho pasó de hasta 107 píxeles de silueta a 0. Se sustituyeron solo p0.png, p1.png y clips.csv del jefe, con respaldo y manteniendo GUID, prefab y código. Los ejecutables anteriores no contienen este cambio. Falta comprobarlo en una batalla completa de una build posterior.

## Cierre posterior: Fondo 2, Opciones, guardado y Ladrón

- **Fondo del jefe:** la última decisión reemplaza la propuesta de fondo exclusivo para el encuentro 11. En campaña queda fijo el Fondo 2 del Estudio, incluido su frente original, sin retirar ese fondo de otras batallas ni repintar fondos. Se conservó la opción «Árbol de los Lamentos» en el Estudio, sin reordenar IDs de los montajes. La build de Estudio `D:\BlackBreathEstudio\Build-Cierre-Jefe-Fondo2-2026-12-19` (GUID `bff65d0d76e74fc69e9f945adc6fbb1c`) abrió con `Abrir jefe - Fondo 2.cmd` y llegó al inicio del combate: material y textura del Fondo 2, y cinco raíces. No confirma el encuadre visual, toda la animación en combate ni el audio. La build anterior y su acceso se conservaron.
- **Rufián:** cotejadas las 11 páginas del atlas vigente del Espadachín con el manifiesto aprobado del rig (con encastre D); coinciden. No se reemplazó ningún arte en este cierre.
- **Opciones:** ahora se reaplica el ajuste de sonido de fondo al arrancar y Restaurar devuelve la música al 60%, como una instalación limpia. 22 casos aislados aprobados y compilación Unity exitosa. No se alteraron presets de video ni preferencias reales para esas pruebas.
- **Guardado:** una versión anterior no revierte ni pisa una partida creada por una versión más nueva; si falla la recuperación, se conserva el temporal sano. El menú diferencia una versión incompatible de un archivo dañado en los cuatro idiomas. 15 casos sintéticos aprobados, incluyendo escritura bloqueada, esquema futuro distinto y recuperación; compilación Unity exitosa. No se usaron partidas reales.
- **Ladrón:** al estar Escondido, +2 Ataque como el Acechador; sin cambios en crítico, daño ni retiro del efecto. Bestiario actualizado en cuatro idiomas y compilación Unity exitosa.
- La build del jefe precede los cambios de Opciones, guardado y Ladrón. La revisión de navegación y del ciclo completo de campaña con un perfil aislado se registra por separado. No se cambió Git, Steam ni la demo pública.


## Silenciador de Kadryn: integración de lógica

- Estado Silenciado reutilizable e integrado: dos turnos del afectado, no se acumula; permite básicos e intrínsecas reales. Incluye ícono propio, indicador persistente, texto de bloqueo localizable y guardas en ejecución/IA.
- Código del Silenciador y susurro integrados en la copia local: 37 Vida, 14 Defensa, salvaciones Reflejos/Mental/Fortaleza +5/+2/+2, espada cortante 2d6+4; +2 Ataque al estar oculto. Daño adicional de espada desde sombras: +2 provisional, ajustable. Entra oculto salvo cuando lo embosca el jugador; al fallarle un ataque, se oculta y busca otra casilla libre de su lado con humo del Aliento. El Juramento usa salvación Mental 13, dos turnos de Silenciado al fallar y cuatro de recarga; agrega runa breve y un susurro original local.
- Los dos conjuntos de código compilaron juntos y luego compiló Unity tras aplicar la copia local. Pasaron 15 casos aislados del estado y nueve de la unidad. No entró el prefab de ensayo ni se cambió ningún pool de campaña. Todavía no se verificaron en combate real la runa, el ícono, la mezcla ni las animaciones.
- Alta en campaña y arte definitivo separados: presentar las tres propuestas solamente tras dictamen del Auditor, recibir la elección de Pablo y después validar la unidad completa. No publicar ni alterar la regla de élites.


## Verificación en Unity con perfil descartable

- Campaña, escena real cargada en el editor: el encuentro 11 resolvió FondoBosqueLamentos2 y FondoBosqueLamentos2Frente; el control con un encuentro normal devolvió Camino. Esto comprueba el material seleccionado, no el encuadre final en partida.
- Guardado con el servicio real de Unity: dos escrituras sintéticas, lectura de la segunda y recuperación de la primera desde el respaldo después de truncar el principal. Perfil y archivos de prueba separados de los reales.
- Opciones en Play: recorrido de Juego, Video y selector de modo, Audio, Controles, Accesibilidad, Idioma y Partidas. La prueba aislada omitió el splash (no compatible con su ejecución en lote), las capturas y los atajos de batalla. Aplicó Música al 31% y Restaurar+Aplicar la devolvió al 60%. No se certifica la persistencia real tras cerrar y relanzar, ni se evaluó la mezcla de audio. Los presets de rendimiento no se cambiaron.

- Una lectura del perfil descartable en Windows confirmó que Música quedó escrita en 60% fuera de la interfaz. No equivale a haber relanzado el juego.

## Variante C animada, habilitada en copia local

- Pablo eligió C. Los auditores de Arte y Animaciones aprobaron los cuadros y secuencias de las versiones finales en vista previa. Atlas de 328 cuadros (299 base y 29 de enlace), ocho páginas y diez clips: reposo, guardia, dos enlaces de guardia, espada, Juramento, esquiva, salto, daño y caída. No usa arte del Fanático.
- La copia descartable de Unity verificó el catálogo Estudio y tier 3, su atlas propio y ambos enlaces de guardia, contacto de espada y Juramento, sigilo inicial salvo emboscada del jugador, reubicación al fallarle un ataque, gasto de AP y salida del sigilo al pegar, dos turnos de Silenciado y cuatro de recarga con salvación mental. La prueba verificó rutas y cuadros cargados: batch no produjo captura ni permitió escuchar la mezcla. Queda pendiente comprobar el aspecto final de la caída/pausa, el humo y el audio a pantalla normal.
- El Silenciador C quedó aplicado con respaldo en la copia local, con bestiario y textos ES/EN/PT/ZH. Entra al grupo Vengadores genérico de Normal y Defensa de Caravana, no a Élite. Stats base: 37 Vida, Defensa 14, TS +5/+2/+2 y espada 2d6+4. El modificador de dificultad existente reduce la Defensa efectiva a 13 en ese ensayo; no se cambió. No se reemplazó ninguna build ni se publicó.

- Build de Estudio separada: D:\BlackBreathEstudio\Build-Silenciador-C-2026-12-19, GUID cb5bc1cd9df3477ab2e12146d5cccccc, lanzador Abrir prueba del Silenciador.cmd. Compiló en Windows. El intento de arranque oculto no llegó a desplegar unidades tras perder el foco; no certifica el combate de ese ejecutable. El ensayo funcional con PASS fue en la copia aislada de Unity.

## Silenciador C: espadazo y dash pulidos
- Integrados ocho archivos verificados. Se corrigio la union de la manga y el torso al atacar y se pulieron la preparacion y la recuperacion. El dash al ocultarse deja una estela en el origen sin alterar el teletransporte, la seleccion ni las reglas de combate. Se respeta movimiento reducido.
- Auditor de Arte y Auditor de Animaciones aprobaron la vista previa. Unity paso 55/55 en una copia de prueba, incluidos dash normal, reaccion a fallo, posicion, contacto y dano de espada, Juramento y silencio. Sin captura de juego ni validacion de audio en esta pasada.
- Estudio compilado aparte: D:\BlackBreathEstudio\Build-Silenciador-C-Pulido-2026-12-19\Abrir prueba del Silenciador.cmd. No reemplaza la build anterior. Sin Git ni Steam.

## Silenciador C V9: desplazamiento normal y contorno de la manga
- Reemplaza la revision anterior. El dash entre casillas usa impulso bajo como el Acechador y remata al llegar. El teletransporte reactivo conserva humo y sigilo, sin la estela de dash agregada antes. Velocidad, casillas y reglas sin cambios.
- Eliminada la punta oscura conectada al contorno bajo la manga en 18 cuadros de Golpe. Ambos auditores aprobaron la comparacion visual de la axila; contacto y tiempos intactos.
- Unity aislado: 58/58 pruebas. Recorrido de una y tres casillas, ataque inmediato, teletransporte y regresiones. Captura real del impulso; llegada comprobada por fotogramas del motor, sin video completo.
- Estudio compilado aparte: D:\BlackBreathEstudio\Build-Silenciador-C-Dash-Normal-2026-12-19\Abrir prueba del Silenciador.cmd. No se reemplazaron las builds anteriores ni se publico nada.
