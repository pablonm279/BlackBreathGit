# Auditor de interfaz de Black Breath

El coordinador encarga la revisión a `auditor_interfaz`, independiente del autor. Su trabajo es comparar la interfaz renderizada en Unity, detectar fallos reproducibles y devolver al autor cada corrección con su evidencia. Revisa sólo interfaz. El arte y el movimiento de unidades siguen su propio procedimiento.

## Circuito obligatorio

1. Identificar los estados del encargo. Cubrir apertura, estado estable, uso, cierre, confirmación, error, vacío, datos largos, interacción y vuelta al menú anterior. Para inventariar ejecutar `python tools/auditor-interfaz/inventario.py` y revisar también los constructores en código. El CSV de Temp incluye prefabs y copias de recuperación. Usar las escenas vigentes como fuente y excluir las copias de los totales.
2. Usar el MCP oficial del proyecto sin manejar el escritorio. No iniciar durante un build, compilación o transición. No interrumpir un Play ajeno. No guardar escenas, cargar o sobrescribir partidas, decidir sobre telemetría ni modificar preferencias del jugador. Sin el estado necesario, documentar el caso como PENDIENTE.
3. Ejecutar el recorrido apropiado y abrir las imágenes completas del lote en `AuditoriaInterfaz/Capturas`. Revisar también CSV, muestras temporales y contexto. Un indicio geométrico pide inspección. Verificar máscaras, fondos, raycasts, paneles ocultos y estado del menú antes de atribuir un fallo al juego.
4. Registrar CORREGIR por pantalla con ruta del objeto, reproducción, causa, cambio solicitado y condición de aceptación. El coordinador lee `correcciones.json`, entrega cada encargo al autor del componente en el proyecto y conserva el lote. Corregir la fuente compartida cuando corresponda y no alterar el contenido para que encaje. No enviar nada a terceros.
5. Tras compilar, ejecutar `repetir LOTE`. Reabrir el informe y las imágenes de ambos lotes. Comprobar la corrección a igual resolución, escala, texto, idioma, calidad y estado. Revisar el resto de las vistas afectadas y repetir hasta resolver los fallos. Si sigue fallando, devolverlo a CORREGIR. Si falta prueba, conservar PENDIENTE y especificar cuál.
6. Sólo el auditor puede dictaminar APROBADO con evidencia de todos los criterios aplicables. Un recorrido FINALIZADO significa que terminó la captura. Ni el recuento de alertas ni la desaparición de un bloqueo aprueban la pantalla. El auditor no delega.

## Uso desde la raíz de Unity

El cliente local Python usa `.mcp.json`, abre el relay oficial por stdio y ejecuta `Unity_RunCommand` para iniciar el recorrido. No instala un servicio, no expone un puerto nuevo y se desconecta al recibir la respuesta. Unity continúa la prueba y escribe el estado en disco. Si la sesión aislada deniega el acceso a la tubería local, usar el permiso de ejecución del cliente MCP. No cambiar la seguridad de Unity.

```powershell
python tools/auditor-interfaz/probar.py
python tools/auditor-interfaz/auditar.py recorrer menu
python tools/auditor-interfaz/auditar.py recorrer integral
python tools/auditor-interfaz/auditar.py recorrer campania
python tools/auditor-interfaz/auditar.py recorrer observar
python tools/auditor-interfaz/auditar.py recorrer actual
python tools/auditor-interfaz/verificar_lote.py LOTE
python tools/auditor-interfaz/resumen.py LOTE_MENU LOTE_INTEGRAL
python tools/auditor-interfaz/auditar.py dictamen LOTE VISTA CORREGIR "Objeto, fallo observable, encargo al autor y prueba de aceptación"
python tools/auditor-interfaz/auditar.py repetir LOTE
python tools/auditor-interfaz/auditar.py dictamen LOTE_NUEVO VISTA PENDIENTE "Prueba del arreglo y verificaciones pendientes" --correccion-verificada
python tools/auditor-interfaz/auditar.py revisar LOTE_NUEVO --anterior LOTE
```

- **menu** requiere ES-MenuPrincipal en edición. Inicia su propio Play y lo cierra. Espera la intro, captura el aviso si aparece y separa su capa sin pulsar una respuesta. Revisa portada, créditos, confirmaciones, secciones y páginas de opciones, desplegable, restablecimiento sin confirmar y selección de regiones. Simula los extremos en el Canvas de opciones sin pulsar Aplicar. No constituye una prueba de persistencia.
- **campania** requiere Play en un mapa de prueba libre de tutorial y ventanas. Recorre mapa, mejoras, séquitos, personajes y las pestañas de bitácora. Cierra las ventanas visitadas y mantiene el Play existente. Usar sólo en una sesión dedicada a pruebas.
- **observar** registra por hasta 120 segundos o 60 cambios las pantallas que aparezcan en Play, incluso las nuevas, mediante componentes y controles activos. **actual** toma una muestra del estado abierto en Play. Ambos evitan pulsar acciones. Para ventanas contextuales reproducir primero la situación con las rutas de prueba del juego. Los cambios de texto sin cambio de controles pueden requerir una captura actual.
- **repetir** genera un lote nuevo y compara los casos. **revisar** reconstruye el informe sólo si faltó el análisis del lote. **dictamen** recibe el identificador de vista del informe, el estado y la justificación.
- Para cancelar una ejecución crear el archivo vacío `cancelar` en su carpeta. Confirmar el estado y verificar que se salió del Play propio. Ante interrupción revisar `error.txt`, consola y estado del editor. No continuar a ciegas.

El modo **integral** parte de ES-MenuPrincipal en edición. Entra en su propio Play, desvía los guardados a Temp/AuditoriaUI por lote, evita persistir presagios y prepara una campaña de ensayo. Visita el mapa, los libros, el descanso, el santuario, el comercio, la villa y los eventos. Por indicación de Pablo se excluyen formación, combate, su HUD y el informe de batalla de la revisión tanto visual como sonora. El recorrido termina antes de la formación. Se complementa con **menu** y con la observación de los estados contextuales. Verificar las imágenes, especialmente si un aviso tapa otra ventana. Una visita no acredita las ramas de tutorial, victoria, derrota o datos que no estaban disponibles.

El resumen HTML reúne las dos galerías y permite oír una referencia de cada gesto con la ganancia del juego. Antes de generarlo comprobar ambos lotes. Las muestras provienen de los WAV actuales del proyecto. El generador comprueba que sean distintos y que no estén vacíos ni lleguen al límite digital. La escucha de referencia es independiente del registro de Unity y de la mezcla con música y ambiente.

### Etapa de refinado

Para repetir con registro de movimiento y de la mezcla interna usar `python tools/auditor-interfaz/auditar.py repetir LOTE --medios`. También se admite `recorrer menu --medios` y `recorrer integral --medios`. Sólo funciona en Play iniciado por el auditor. Las tomas proceden de Game View y del AudioListener del juego. Si la cámara comparte objeto con una fuente, el ensayo separa el oyente en un hijo temporal en la misma posición para captar la mezcla. Se restaura al salir.

Abrir el enlace de cada vista en la galería. La reproducción respeta los intervalos de `movimiento/tiempos.tsv`. Cada tramo registra hasta 570 ms desde la acción, con límite de 4500 cuadros por lote y 2,5 millones de píxeles por cuadro para acotar el coste. La pista mono sirve para detectar superposiciones, silencios y diferencias de nivel. La sincronización es aproximada. Si falta el oyente, una toma se interrumpe o la animación dura más, indicar qué parte quedó sin evidencia. Para medir rendimiento usar otra pasada sin grabar.

- Examinar los dos primeros cuadros de cada página, incluso con texto al 82 %. Rechazar cambios de línea, de tamaño o de desplazamiento tras el primer dibujo. Verificar que los botones construidos en caliente arrancan con su color normal. Una ayuda puede animar su contenido manteniendo la superficie opaca.
- En Caravana probar las seis mejoras, la comparación con V y el regreso al nivel disponible. El foco debe recuperar la columna ofrecida y emitir Cierre. Consultar un nivel conserva el saldo. Encargar descuenta los materiales y cancelar antes de confirmar el descanso devuelve el precio original. El nivel cambia al finalizar el descanso. Rechazar cobros duplicados al cargar o al iniciar la obra, encargos sin saldo y devoluciones después de confirmar. Comprobar la prueba en memoria de `pagos.txt` en el recorrido integral.
- Alternar raciones dos veces y comprobar el estado, los días completos, las ayudas y la ausencia de mensajes contradictorios. Verificar las cinco tareas, una noche con y sin amanecer, Feria, escasez y seis obras ya pagadas con poco saldo disponible. La tarea de materiales debe explicar la recolección. Revisar salvamento con y sin disponibilidad y cancelar antes de salir. Los ensayos de vista previa nunca confirman el descanso.
- Conservar el valor del control de texto entre 80 % y 115 %. El factor de dibujo multiplica cada posición por 1,15 antes del ajuste de cada caja. Comprobar la legibilidad de raciones en ambos estados y con foco, sin tapar la fila superior ni reducir su área interactiva.
- Comparar el capítulo de mejoras y el pronóstico de escasez en español, inglés, portugués y chino. Las capturas `manual-idioma-*` y `descanso-idioma-*` cambian temporalmente el idioma en memoria sólo para refrescar estos paneles. No certifican el resto de la escena. Verificar la fecha de salida si se cruza la medianoche.
- Revisar el primer cuadro de cada diálogo y los siguientes a velocidad reducida. El fondo debe aislar de inmediato los textos y retratos de atrás, aunque todavía estén entrando los controles. Rechazar también si todos los botones se iluminan a la vez al activar la ventana sin interacción.
- En Taberna, distinguir encargo, pago y habilitación de la plaza. Cuando se ofrece encargar Tiendas, comprobar el saldo y cancelar. El evento especial de campamento del camino es independiente y hay que comprobar allí el efecto inmediato.
- En la bitácora comprobar Mapa, Civiles, Recursos, Mejoras y Heridas. La fila elegida debe permanecer completa en el índice. Las ayudas y avisos del mapa no pueden tapar etiquetas ni acciones. Comparar también la recuperación de foco al cambiar de sección rápidamente y los ajustes de reducción de movimiento y destellos.

## Criterios con veto

### Sonido de interacción

- En todos los menús y ventanas comprobar cada control habilitado. Hover de puntero y entrada de foco por teclado o mando usan **Roce**. Clic, aceptación y selección usan **Pulso**. Volver, cancelar, cerrar, la X, Escape y la orden equivalente del mando usan **Cierre**. Una vuelta sustituye al clic. Ruta y los efectos propios del mundo o de una página pueden acompañar transiciones sin sustituir estas respuestas.
- **CORREGIR** si falta un efecto, se duplica por hover y foco simultáneos, cambia de identidad o nivel entre menús, se corta al cerrar el panel, se oye al pasar por controles inactivos o se dispara sin fin durante un arrastre. Comprobar el canal de efectos, silencio, pausa y volumen elegido por el jugador. Diferenciar un canal silenciado de un clip ausente.
- Revisar cada archivo `.sonidos` como CSV. Incluye el estado de los clips, las respuestas que produciría el componente sin pulsar acciones, los enlaces de Button/Toggle y otras llamadas a AudioSource. El recuento incluye controles bajo velos. Verificar que el gesto llegue al objetivo real. Para controles propios, enlaces no comprobables (−1), posibles sonidos adicionales y acciones de cierre por atajo, exigir una prueba dirigida. Identificar también las ventanas que deban tener una salida y no la ofrezcan.
- Comparar con `audio.tsv`. Cada fila registra el cuadro y el contexto de la emisión real, el clip y el estado de la fuente de Unity. El contexto es el paso del recorrido, que puede incluir la pulsación que abre la pantalla siguiente. Una fuente activa no demuestra por sí sola el nivel de la mezcla ni lo que oyó el jugador. Sin escucha, mantener **PENDIENTE**. Al aprobar añadir `--audio "evidencia de escucha, gestos, controles personalizados y vuelta"` al dictamen. Conservar la prueba antes y después en el mismo contexto.
- Para controles nuevos usar `RespuestaSonoraUI.Vincular(boton,"Cierre")` si la acción de salida no es identificable por nombre. En rutas sin Selectable, emitir desde el manejador que acepta el gesto con `SonidoInterfaz.Pedir`. Mantener el sonido en la fuente común para que termine después de desactivar el menú.

### Confirmaciones simples

**CORREGIR** cuando una pregunta breve con una o dos acciones deja huecos evitables entre emblema, título, mensaje y botones, aunque nada se corte. Medir la tarjeta visible sin el velo del fondo. Rechazar si se puede compactar sensiblemente sin perder legibilidad, contenido ni área interactiva. Comprobar también el margen entre el borde y la fila de acciones.

Para los cuadros simples de Black Breath, el máximo es 16 % del área de diseño y 13 % para una pregunta de hasta 32 caracteres. Son límites internos de revisión, no objetivos que haya que llenar. Comparar con el área de referencia 1920 × 1080 proyectada mediante Expand y la escala de interfaz seleccionada. No penalizar la ampliación elegida por el jugador ni dar más margen por una pantalla ultrapanorámica.

El chequeo automático reconoce Panel, Tinta y Fondo de Confirmar, además de DialogoVilla. Mide confirmaciones con hasta dos bloques de texto y mensajes de hasta 100 caracteres y tres líneas. Para diálogos más complejos, nuevas jerarquías o traducciones largas, revisar el espacio manualmente. Probar primero menos relleno y una distribución más compacta. Si el texto no entra, permitir más líneas y justificar el tamaño adicional. Nunca reducir la escala del conjunto para pasar el control.

Referencia de rechazo en Primer viaje y Salir: 692 × 456 con una sola línea y dos botones. Verificar las variantes compactas con la misma fuente, el mismo texto y los mismos botones, incluido el foco del mando.

Cuando el auditor confirme que un rechazo concreto se resolvió en una repetición comparable, usar `--correccion-verificada`. El resumen distingue las correcciones verificadas de las aprobaciones completas. Revisar la apertura y cancelación de Salir en `audio.tsv`, el marcador de rasgo en las cuatro páginas del libro y los avisos durante la visita y en `asentamiento-regreso`.

### Distribución de información en menús de campaña

Para probar la falta de oro en el modo integral, el recorrido sitúa en la segunda fila la oferta de nombre más largo entre las que cuestan al menos 68. Antes de seleccionar esa fila ajusta el oro de la partida temporal para que falten 68 y registra los valores en `herreria-saldo.txt`. Tras la captura restaura el orden y el saldo. No realiza compras ni mejoras. Comprobar el faltante por diferencia y el botón bloqueado. El contenido de la oferta puede variar entre partidas.

El recorrido integral abre Recursos, consulta la ayuda de Herrería, pasa a Mejorar y abre Comprar. Si hay una segunda oferta, la selecciona sin confirmar operaciones. Comparar `comercio` con `comercio-ayuda` y `herreria-compra` con `herreria-seleccion`. Comprobar qué pasa con la unidad por lote, los precios, el saldo y el efecto principal. Si no hay una oferta bloqueada o de nombre largo, esa variante queda pendiente. Para detectar respuestas duplicadas, cruzar `comercio-voces.txt` con `audio.tsv` y los manejadores del mismo gesto. Una coincidencia temporal requiere comprobar qué activó cada fuente.

Antes de proponer una reducción, nombrar la decisión del jugador y señalar en la captura qué necesita ver a la vez. Usar estas preguntas en la revisión visual. La ocupación por sí sola no determina el dictamen.

- **Comparación.** ¿Puede elegir entre dos opciones mirando la misma fila o columna para el coste, la disponibilidad y la diferencia relevante? Verificarlo con elementos reales, incluidos uno bloqueado y uno con nombre largo. Registrar cuántas veces tuvo que cambiar de panel o abrir una ayuda.
- **Detalle.** ¿Qué debe verse de entrada, qué cambia con la selección y qué sólo hace falta al pedir una explicación? Mantener visibles los datos decisivos. Usar el foco de mando y el puntero para consultar información secundaria sin perder la selección. Si la ayuda repite la ficha o tapa los valores que se comparan, revisar su contenido y posición.
- **Contexto.** Con el menú y la ayuda abiertos, comprobar si sigue visible la parte del mapa, el inventario o la lista que explica la decisión. Comparar el área continua útil que queda y qué punto concreto se oculta. En el mapa, ensayar un panel lateral antes de centrar una consulta. La confirmación que exige una decisión puede ocupar el centro.
- **Estabilidad.** Comparar estados vacío, parcial y lleno. Reservar sitio si permite que las filas, las columnas o las acciones conserven su posición al cambiar de selección. Cuando una sección no existe en ese estado, probar a retirar el hueco y volver a medir. La región sin clima ni mecánica es un ejemplo.
- **Jerarquía.** Verificar si se distinguen selección, consecuencia y acción principal a tamaño de juego. Usar iconos reconocibles, cifras alineadas y contraste local. Recuperar espacio en bandas, marcos y rótulos repetidos antes de tocar tipografía o áreas de interacción.

Documentar la comparación a igual resolución, idioma y escala. Explicar la mejora concreta lograda y lo que debe conservarse. Estos criterios no imponen un porcentaje común a una tienda, una ficha de personaje y una confirmación.

### Revisión general

| Área | Qué comprobar y qué devolver al autor |
|---|---|
| Espacio y posición | Medir área útil y ocupada, anclas, simetría, alineación, márgenes y zonas de juego tapadas. Comparar una variante compacta con la original. Recuperar primero relleno, huecos y columnas sobredimensionadas. Conservar texto y áreas de clic. |
| Tipografía | Comparar funciones equivalentes. Medir glifos visibles en el PNG, no el valor TMP. Usar 18 px a 1080p en PC como referencia para texto informativo por defecto. Revisar también los títulos desproporcionados. Prohibir cortes, compresión y pérdida de contenido. |
| Contraste y acabado | Buscar al menos 4,5 a 1 en texto normal y 3 a 1 en texto grande o controles gráficos relevantes. Comprobar el fondo más adverso durante la animación. Revisar nitidez, paleta, iconos, bordes y coherencia con las mejores pantallas ya aprobadas. |
| Jerarquía y navegación | Identificar objetivo, acción principal, cierre, orden del foco y regreso. Verificar tooltip en cada borde, estados bloqueados, listas largas y desplazamiento. Validar interacción real con ratón, teclado y mando, sin clics a través de modales. |
| Movimiento | Revisar secuencia completa, pausa, interrupción, reapertura y cambio rápido. Como punto de partida local, foco en 100–180 ms y apertura en 180–300 ms. Justificar excepciones. Vetan saltos, destellos, acciones que esperan ornamentación y entradas que pierden el foco. |
| Partículas | Propósito visual claro, densidad apropiada, siluetas legibles, aparición y salida limpias, sin tapar texto. Probar calidad mínima y máxima, reducción de destellos y vaivén. Una imagen fija no acredita movimiento. |
| Rendimiento | Comparar tiempo de cuadro, memoria, reconstrucciones de Canvas y asignaciones con el Profiler al repetir aperturas. Medir sin la sobrecarga de captura. Revisar degradación, objetos acumulados y efectos activos tras cerrar. |
| Adaptación | Probar 4:3, 16:9, 16:10, 21:9 y 32:9, 720p, Deck 1280×800, 1080p y 4K. Cruzar interfaz 85/100/120 con texto 80/valor inicial/115 y ES, EN, PT-BR y chino. Repetir tras cambiar resolución y reiniciar. Documentar cualquier combinación sin probar. |

Referencias de legibilidad y contraste en [XAG 101](https://learn.microsoft.com/en-us/gaming/accessibility/xbox-accessibility-guidelines/101) y [XAG 102](https://learn.microsoft.com/en-us/gaming/accessibility/xbox-accessibility-guidelines/102). Para movimiento consultar [XAG 117](https://learn.microsoft.com/en-us/gaming/accessibility/xbox-accessibility-guidelines/117). El ajuste de proporciones sigue [Canvas Scaler de Unity](https://docs.unity3d.com/Packages/com.unity.ugui@2.0/manual/script-CanvasScaler.html).

## Cobertura que debe quedar explícita

Además de las rutas automáticas, mantener pendientes hasta obtener evidencia las variantes de inventario, equipo, libro, comercio, herrería, asentamiento y misiones, tutorial, mapa y avisos, región, eventos y resultados, campamento y descanso, reliquias, recursos, ayudas de campaña y desenlaces fuera de combate. El modo de observación permite medirlas sin forzar resultados de la partida. Registrar las variantes por su nombre y contexto. No equiparar el orden de dos capturas pasivas con identidad de pantalla.
