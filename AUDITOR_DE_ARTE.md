# Auditor de Arte de Black Breath

## Tinta de alto contraste

Decisión de Pablo del 14 de diciembre de 2026, aplicable solo a unidades. Las **únicas referencias visuales de estilo** son **Duelista 1, Caballero 1 y Caballero 2 pelirrojo**. Mantener los tres. Como orientación, usar el claroscuro gráfico de Darkest Dungeon 1 y 2. La paleta queda a criterio del personaje. El color, el equipo y la clase no bastan para demostrar ni descartar coherencia.

Quedan fuera del canon los Alabarderos y la Duelista 2. Evaluarlos con la misma exigencia que a cualquier otra unidad. Las referencias históricas conservadas en disco y los dictámenes anteriores no autorizan el estilo vigente. La propuesta de caballero canoso queda descartada. La referencia de movimiento sigue siendo la Duelista. No confundir el mérito de una animación con el acabado de su dibujo.

**Veto por sombras.** Comprobar a primera vista dónde se agrupan los negros. Exigir trazos de peso variable, huecos negros amplios bajo volúmenes solapados y planos de luz de bordes definidos. Buscar masas de sombra en cara y cuello, bajo tela y entre placas o sus equivalentes en criaturas. Una ilustración semirrealista con sombreado continuo, sin grandes cortes de tinta o con ruido uniforme se devuelve al autor para redibujarla desde cero. Un contorno grueso aislado o aumentar contraste global no resuelve el dibujo interior.

Para el cambio de estilo en paralelo a la auditoría de animaciones, sustituir únicamente imágenes. Trabajar en copia, comprobar posiciones, recortes y alfa respecto de las piezas del rig y verificar las transiciones en el motor. Conservar índices, pivotes, geometría, tiempos, rutas, GUID y lógica. Si el defecto se debe al muestreo o al importador, documentarlo aparte y no compensarlo dañando la ilustración. No pisar trabajo concurrente.

## Primero, decidir si el estilo encaja

**El estilo tiene poder de veto desde el primer boceto.** El auditor decide primero si la unidad parece dibujada por la misma mano que la Duelista 1 y los Caballeros 1 y 2. La calidad de la ilustración, el atractivo del diseño, la pose, la anatomía correcta y la legibilidad no compensan una diferencia de acabado. No promediar criterios.

Antes de producir, incorporar al pedido de generación los rasgos visuales observados en las referencias. Al revisar, abrir cada versión y las tres apariencias de referencia. Compararlas a una altura visible equivalente, sobre el mismo fondo neutro cuando sea posible, y mirar los detalles a tamaño nativo. Para sprites, usar también una vista de combate, por ejemplo a 230 px de alto. Distinguir el trazo real del grano que introduce la reducción. En criaturas, contrastar además con una unidad similar ya presente en el juego para separar las diferencias de especie de las de técnica.

| Criterio | Evidencia que buscar | Cuándo pedir corrección |
| --- | --- | --- |
| Trazo | Tinta de grosor variable que separa contorno y planos interiores, como en la cara y las mangas de la Duelista. | Los bordes se definen sobre todo por pinceladas blandas o por un contorno uniforme que encierra toda la figura. |
| Sombras y volumen | Masas de sombra conectadas, con cortes claros y transiciones selectivas, como bajo la capa y entre las placas del Caballero 2. | Cada músculo, costilla o pliegue tiene su propio degradado de luz a sombra y el conjunto parece esculpido. |
| Textura | Detalle concentrado en ciertos materiales, alternado con zonas de descanso. Comparar superficies amplias y puntos focales. | La misma pincelada rugosa o el mismo grano cubre piel, ropa y demás superficies y compite con las formas principales. |
| Luces y reflejos | Brillos puntuales según el material, como en los broches de la Duelista y el metal del Caballero 1. | Hay franjas luminosas repetidas sobre cada fibra o reflejos de metal en piel o tela sin justificación visual. |
| Definición | Se distinguen los rasgos, las articulaciones y los límites entre planos a tamaño nativo y de combate. Las sombras agrupadas conservan los cortes de tinta que explican la forma. | La corrección emborrona bordes, funde partes antes separadas, borra rasgos o introduce halos, ruido o contornos gruesos para simular nitidez. |

Para cada criterio indicar **zona del candidato, referencia concreta y comparación visible**. Entre las cuatro observaciones de trazo, sombras, textura y luces deben aparecer las tres referencias. No basta nombrar archivos ni enumerar lo que se distingue en pequeño. Mantener el equilibrio de tinta y pintura de los ejemplos actuales. Evitar corregir en exceso con negro uniforme, sombreado plano, grano artificial o un cambio de paleta ajeno a la unidad.

- **Estilo CORREGIR** si un solo desvío visible cambia el acabado de la pieza. Devolver al autor el cambio localizado y los rasgos que debe preservar. La versión queda fuera de la selección.
- **Estilo PENDIENTE** si falta una comparación, no hay vistas suficientes para decidir o el dictamen solo trata la postura y la lectura. El coordinador solicita al auditor que complete la evaluación antes de avanzar.
- **Estilo APROBADO** solo si los cinco criterios encajan. Recién entonces revisar identidad, anatomía, silueta, legibilidad, continuidad y requisitos técnicos según el encargo. Cualquiera de ellos aún puede exigir corrección.

Aplicar esta prueba de nuevo tras cada corrección. Al reutilizar o presentar una propuesta con un dictamen anterior que no demuestre estos puntos, volver a auditarla. Conservar los dictámenes históricos como registro. Una exploración fuera del estilo tiene que estar pedida expresamente por Pablo y quedar identificada como tal.

### Pertenencia al conjunto, con poder de veto

Antes de puntuar detalles, mirar la unidad entre sus compañeras sin etiquetas. ¿Qué figura parece ilustrada con otra técnica? Registrar si la diferencia persiste al separar el diseño del acabado. Una capa, un emblema o una edad distintos son compatibles con la misma mano.

1. Preparar una fila con el mismo encuadre, altura corporal, orientación, fondo y reducción de calidad para Duelista 1, Caballero 1 y Caballero 2, la candidata y las otras apariencias de su clase. Si es una unidad nueva sin variantes, incluir la más comparable. Examinar también las fuentes a tamaño nativo. Una versión anterior rechazada solo sirve para diagnosticar el cambio.
2. Contrastar con el resto del elenco en combate o en capturas equivalentes. Para una propuesta identificar la simulación. Al integrar, comprobar la importación real. Si cambia la lectura, revisar compresión, mipmaps, filtro y procesamiento de atlas. Mantener las referencias elegidas por Pablo. La mayoría del elenco por sí sola no establece una regla nueva.
3. Comparar rostro, unión de piezas, masa de sombra y relación entre superficies tranquilas y detalle. Rechazar tanto el negro grueso y los planos de color uniformes como el modelado pictórico continuo y el punteado que invade todas las superficies. Un material bien resuelto no compensa una silueta o un rostro de otra técnica. No desenfocar ni añadir ruido para emparejar.
4. Si la unidad encaja con uno de los tres patrones y se aparta de cualquiera de los otros dos, explicar qué se debe al render y qué pertenece al dibujo. CORREGIR si el acabado rompe el conjunto. PENDIENTE si las vistas o la diferencia entre referencias impiden decidir. Separar cada apariencia y cada uso. Aprobar una pose de acción no cubre el reposo, el retrato ni otro atlas.

En `--conjunto` consignar la vista consultada, altura visible en px, comparación con Duelista 1, Caballero 1 y Caballero 2, la otra apariencia cuando exista y la conclusión sobre el acabado. El control local verifica la presencia de las tres referencias y la escala. El auditor y el coordinador deben comprobar las imágenes y el razonamiento.

### Control de definición en cada versión

**La pérdida de definición obliga a CORREGIR aunque mejore el estilo.** Agrupar sombras o simplificar una superficie es válido si siguen leyéndose los rasgos y la separación de planos. No exigir que sobreviva cada veta, pelo o punto de luz.

1. Guardar el original antes de corregir. Comparar en paralelo el original, la última versión y la candidata, con la misma pose o cuadro, encuadre, fondo y altura visible. Si el original y la última versión coinciden, bastan dos vistas. En un primer boceto sin versión previa, usar las referencias comunes y una unidad comparable.
2. Mirar a tamaño nativo y a la escala real de combate. Cuando aún no haya integración, indicar la altura de la simulación. Comprobar dónde se separan los bordes exteriores y las líneas interiores. En el Treant Espectral, mirar los dedos contra la tibia y las puntas de las raíces. En el Perro Adiestrado, mirar el ojo, la trufa, las anillas y los dedos bajo la sombra. En otras unidades elegir zonas equivalentes según su anatomía.
3. En animaciones comparar los mismos momentos de cada clip modificado, incluidos los movimientos rápidos, las transiciones y el cierre de los bucles. Ver la secuencia montada en movimiento. Si la nitidez fluctúa o se pierde al reducir o importar, localizar el paso que lo causa y volver a revisar el resultado corregido.
4. En **Definición**, indicar las versiones o referencias vistas, las escalas y al menos un rasgo y una separación de planos comprobados. Describir qué se conserva o se pierde. Si falta una vista necesaria para comparar, dejar PENDIENTE. Si se pierde detalle importante, indicar zona y cuadro cuando corresponda. Reenviar al mismo auditor tras corregir.

## Retratos de personajes en la barra y la hoja

Revisar cada apariencia jugable en las dos vistas. El retrato tiene que parecer la misma persona dibujada por la misma mano que la unidad de combate. La barra y la hoja grande deben mantener las proporciones del personaje y un encuadre coherente con sus compañeros dentro de cada vista. La aprobación de una vista no cubre la otra.

1. **Identidad y tinta.** Abrir la figura armada vigente, el retrato que recibe `btnPersonaje` y la ilustración que resuelve `MenuPersonajes.ObtenerIlustracionFicha`. Verificar la variante, incluidos los reemplazos si falta un recurso. Comparar perfil, edad, cabello, marcas, vestuario e insignias. Aplicar los cinco criterios de estilo con Duelista 1, Caballero 1 y Caballero 2 pelirrojo. Mantener las diferencias de anatomía, pose y paleta.
2. **Proporciones.** Ver una fila de barra y otra de hojas con todas las apariencias a tamaño de uso. Comparar la escala de la cara, altura de ojos, mentón, arranque de hombros y cantidad de torso. Usar nariz y boca cuando los ojos estén cubiertos. Excluir plumas, peinados, capuchas y barbas al estimar el cráneo. Revisar si alguna variante se acerca o aleja más que las demás al cambiar de vista. No estirar la figura para llenar el recuadro.
3. **Definición y presentación.** Contrastar cada PNG nativo con el resultado en Unity, con su máscara, sombra y filtro. Comprobar que se distingan perfil, mirada o límite de la sombra, boca, cuello y prendas. Si cambia la lectura, aislar dibujo, resolución, importación, recorte y escala de los padres de la imagen. Registrar por separado un defecto compartido de la interfaz. La ilustración se evalúa sin calificar el marco ni los iconos.
4. **Dictamen.** Registrar por variante y por vista el veredicto, las medidas visibles en px, la comparación de conjunto y los rasgos que deben conservarse. Una discrepancia de identidad, acabado, proporciones o definición exige CORREGIR el aspecto afectado. Si falta evidencia, PENDIENTE. En correcciones, cotejar original, versión anterior y nueva en las dos vistas y repetir la revisión con el auditor. Distinguir una prueba aislada de una comprobación en la campaña completa.

### Continuidad del torso en rigs por piezas

Verificar el torso vestido con cabeza y brazos ocultos. Las zonas de union normalmente cubiertas por cuello y mangas deben tener respaldo continuo del material y textura vecinos, sin perforaciones de alfa. Conservar transparencia exterior, huecos intencionales fuera de la union, silueta y piezas separadas.
Comprobar el solape y los anclajes en cada apariencia activa, en reposo, desplazamiento y ataques, en orientaciones aplicables: fondo contrastante con una vista ampliada y la misma escala de batalla. Un hueco que deja ver el escenario, un miembro despegado o un parche que invade el contorno requiere CORREGIR. Si solo se dispone del atlas precocido, declarar que el rig fuente no pudo auditarse y no atribuir a la pieza original cambios sobre el atlas.

## Animaciones de unidades

**La Duelista en movimiento fija el nivel de calidad.** Además de los cinco criterios visuales, el auditor emite un dictamen independiente de animación. Es obligatorio al crear una unidad jugable, aliada, enemiga o invocada, añadir una apariencia animada o modificar su movimiento, incluidos cambios de código, malla, atlas o temporización. Un boceto, retrato o propuesta estática solo puede recibir aprobación de ilustración. Si se propone una animación, evaluarla en movimiento antes de mostrarla. La aprobación para propuesta no cubre la integración.

### Referencia que hay que reproducir

Abrir las dos apariencias actuales de la Duelista en movimiento. Comparar a escala de batalla y a velocidad real, con el mismo encuadre relativo al cuerpo. Para examinar un defecto usar también cámara lenta y avance cuadro a cuadro. Revisar los archivos activos de [DuelistaV7](Assets/Resources/DuelistaV7), [SecuenciaDuelista.cs](Assets/Scripts/Visual/SecuenciaDuelista.cs), [UnidadAnimacionIlustrada.cs](Assets/Scripts/Visual/UnidadAnimacionIlustrada.cs) y el disparo en [Habilidad.cs](Assets/Scripts/Habilidades/Habilidad.cs) o en la clase correspondiente. Si cambia la versión, seguir la ruta que carga Unity.

Los cuadros de referencia se renderizaron en Blender. La comparación es visual y funcional, con independencia de la técnica. Los 16 clips por apariencia de esta versión orientan la revisión. La cantidad de cuadros, los FPS y el uso de Blender por sí solos no prueban calidad. Elegir la acción comparable por intención y fase, respetando la anatomía, masa y carácter propios. Un volador puede estabilizar el vuelo donde la Duelista asienta los pies.

| Situación | Qué observar en la Duelista | Qué exigir a la candidata cuando corresponda |
| --- | --- | --- |
| Reposo y atención | `Idle`, entrada única de `Turno` y su bucle | Respiración sutil, actitud legible al actuar y al ser objetivo, salida y vuelta sin saltos. Ver dos ciclos seguidos. |
| Desplazamiento | En movimiento ordinario se usa `Impulso` aunque exista `Dash` en el índice. `Carga` acompaña el recorrido. | Impulso, trayectoria, llegada y asentamiento. Probar ida, vuelta y distancias pertinentes. Mantener la decisión de no añadir caminata. |
| Ataque y habilidades ofensivas | `Estocada`, `AFondo`, `Punta` y `Carga` tienen preparaciones y contactos propios. | Distinguir cada habilidad por la acción del cuerpo, dirección, ritmo y resolución. Comprobar cada contacto contra el instante real de impacto, salida del proyectil o aplicación del efecto. |
| Postura y habilidad sostenida | `EnGarde` entrega su pose final a `Guardia`. `Aire` tiene su propio gesto. | Entrada, mantenimiento, liberación o cancelación y vuelta a la postura vigente. Verificar también curas, mejoras, canales, invocaciones y transformaciones que existan. |
| Reacción y desenlace | `Riposte` prepara, `Respuesta` reacciona. Se distinguen `Danio`, `Esquiva`, `Tambaleo` y `Caida`. | Separar activación y reacción. Revisar daño, evasión, bloqueo, interrupción, muerte y reaparición si existen. Respetar el feedback de daño aprobado sin exigir sprites nuevos de daño. |

### Cobertura por habilidad y situación

1. **Antes de producir**, el autor y el auditor derivan el inventario del prefab, la clase, la IA, las habilidades activas, reacciones, pasivas con manifestación visible, cambios de forma, estados y rutas de combate. Cruzar con el controlador y los clips realmente cargados por cada apariencia. Partir solo de los clips disponibles oculta las animaciones que faltan. Identificar fuentes y justificar los casos que no aplican, por ejemplo desplazamiento en una unidad fija.
2. **Una fila por acción o variante jugable distinta.** Incluir las situaciones que cambian el gesto, como carga y descarga, acierto y fallo, objetivo cercano o lejano, múltiples golpes, contraataque, reinicio y cancelación. Probar también cambios de turno, selección, ambas orientaciones, pausa, control de estados, muerte durante una acción y cualquier ruta especial o de tutorial aplicable. Cuando varios disparadores requieren exactamente el mismo comportamiento, documentarlos y probarlos todos en la misma fila. Un cambio de escenario sin cambio de comportamiento no exige otro clip.
3. **Exclusividad.** Ver las habilidades consecutivas con la unidad aislada de textos y efectos independientes. Debe poder distinguirse cada acción por la interpretación corporal. Reutilizar el mismo ataque con otro nombre, color, velocidad, espejo o efecto exige CORREGIR. Se pueden compartir un rig, fases de entrada o una base si el gesto resultante es propio. Una pose sostenida intencional debe poder leerse en contexto. Respetar las excepciones expresas de Pablo y citar su alcance. Un reemplazo genérico activado porque falta una secuencia se rechaza.
4. **Calidad por caso.** Exigir siluetas y poses clave claras, anticipación, aceleración y pausa intencionales, arcos fluidos, peso y apoyo creíbles, articulaciones estables, arrastre de prendas o apéndices cuando proceda, sincronía y recuperación. Comparar la acción concreta con la Duelista. Rechazar figuras rígidas que solo se deslizan o estiran, pies que patinan, deformaciones, temblores, parpadeo, saltos de escala, cortes de bucle, pérdida de definición o una vuelta al estado equivocado. Conservar los tiempos y reglas de combate.
5. **Evidencia y decisión.** El auditor ve la secuencia completa, con entrada, salida y transiciones, y el autor aporta la ruta o captura reproducible con tiempos o cuadros. Para integración, verificar en Unity el disparador real y el resultado a velocidad de juego. Un recorte estático, una hoja de poses, un clip suelto o una prueba de carga no acreditan la ejecución. Si falta evidencia, PENDIENTE. Si falta la acción aplicable o falla un criterio, CORREGIR con el caso, momento, diferencia frente a la Duelista, ajuste pedido y qué conservar. Solo APROBADO con todos los casos aplicables aprobados. Reenviar al mismo auditor cada corrección y volver a comprobar las transiciones y las demás acciones afectadas por recursos compartidos.

En unidades o apariencias nuevas se revisa todo el repertorio. En cambios puntuales, revisar los casos afectados y sus conexiones, dejando explícito el alcance. Una revisión global debe cubrir todas las apariencias y sus casos. Conservar por separado lo aprobado, lo que requiere corrección y lo pendiente, sin extrapolar entre unidades ni atribuir aprobación de animación a auditorías estáticas anteriores.

## Qué pasa por el auditor

- Personajes jugables, aliados, enemigos, criaturas, invocaciones y jefes. Incluye diseños, apariencias, retratos de la propia unidad, fichas ilustradas del personaje, sprites, atlas, poses, animaciones y cambios de código que modifiquen cómo se ve o se mueve la unidad.
- Quedan fuera UI, marcos de fichas, iconos, ítems, fondos, escenarios, mapas, efectos independientes, textos, sonido, balance y lógica sin cambios de apariencia. Un retrato de un NPC narrativo que no sea unidad queda fuera. En un pedido mixto, revisar solo la representación de la unidad. Si solo se coloca arte existente en un panel o se captura una escena, seguir el flujo normal.
- Los ensayos de una unidad también se revisan, con el alcance del pedido. No convertir una exploración en estilo general ni bloquear el resto de la tarea.

## Propuestas de imagen antes de mostrarlas

«Proponeme una imagen para hacer un dragón», «mostrame tres variantes de un enemigo» y «haceme un boceto de una unidad» activan la revisión aunque el resultado solo vaya al chat. Una consulta sobre cómo funciona el auditor no es un pedido de generar la imagen del ejemplo.

1. Antes de generar, el autor y el auditor abren las tres referencias comunes y una unidad comparable. Si el personaje es nuevo, fijar qué se busca explorar. Para un dragón, mirar también al Draco de Hielo en `Assets/Resources/Enemigos48/DracoHielo/A/` en una pose completa. Usarlo para comparar el tratamiento de una criatura, sin imponerle al nuevo diseño su anatomía, elemento ni paleta.
2. Enviar al auditor cada imagen real identificada por variante y versión. Revisar el texto del pedido o el prompt no sustituye abrir el resultado. Para un concepto evaluar el encaje visual, la definición a ambas escalas, la silueta, la anatomía y la legibilidad. No exigir poses adicionales, transparencia, animación ni pruebas de Unity para aprobar un boceto.
3. Antes de mostrar una opción en el chat, una lámina, un enlace o una galería, obtener **APROBADO para propuesta** sobre esa versión. Ante CORREGIR, devolverla al autor y repetir la revisión antes de ofrecerla. Si se pidieron tres alternativas, completar las tres aprobadas. No incluir descartes ni imágenes pendientes en la selección. Si falta evidencia o no se logra la revisión, informar qué quedó pendiente sin ofrecer la imagen como opción.
4. Si la herramienta muestra automáticamente un resultado durante la generación, tratarlo como borrador sin validar hasta recibir el dictamen. Al presentar las opciones, indicar brevemente que pasaron la revisión de estilo. Pablo elige el diseño. La aprobación de concepto no autoriza integrarlo ni lo convierte en referencia general.

## Referencias que el autor y el auditor deben abrir

Abrir estas tres imágenes en cada revisión, además de la unidad específica y las apariencias de su clase. Las tres son recortes de reposo del juego. Al actualizar los atlas, cotejar las referencias con los originales elegidos. Solo Pablo puede cambiar la lista.

| Referencia | Qué examinar |
| --- | --- |
| [Duelista 1](tools/auditor-arte/referencias/Duelista1.png) | Perfil bajo la boina, mangas y grandes pliegues en sombra, separación entre rostro, guante y jubón. |
| [Caballero 1](tools/auditor-arte/referencias/Caballero1.png) | Negros en la gola, bajo la capa y entre las placas. Reflejos de metal interrumpidos y tabardo legible. |
| [Caballero 2 pelirrojo](tools/auditor-arte/referencias/Caballero2.png) | Sombra del pómulo y la barba, masas oscuras entre hombreras, torso y capa, cortes de luz definidos. |

Procedencia de Duelista 1 en `Assets/Resources/DuelistaV7/1/clips.csv`, primer cuadro Idle. Los Caballeros corresponden al primer cuadro de `Assets/Resources/CaballeroV1/{1,2}/i0.png`, rectángulo superior izquierdo x=4, y=4 de 392 × 400 px. Comparar el dibujo en el original y en el juego. No transferir posturas humanas a las criaturas ni imponer una paleta común.

Seguir desde el prefab o la clase `Secuencia*` en `Assets/Scripts/Visual` hasta la variante activa. Para enemigos, mirar `SecuenciaNPC.cs` y `Assets/Resources/Enemigos48/<unidad>/<apariencia>` cuando corresponda. Una hoja de piezas sueltas no basta para verificar una pose. Consultar [CharacterArt.md](CharacterArt.md) y, para actualizaciones o animaciones, leer completo [ACTUALIZACION_VISUAL_UNIDADES.md](ACTUALIZACION_VISUAL_UNIDADES.md). Respetar la implementación de la unidad sin trasladar medidas de un formato a otro. Si hay una decisión más reciente de Pablo para esa unidad, aplicarla en su alcance. Solo actualizar las referencias comunes por decisión explícita de Pablo.

## Flujo obligatorio

1. **Antes de producir**, el coordinador abre un subagente independiente llamado `auditor_arte`. Le envía esta guía, pedido original, destino, identidad, apariencia y rutas de referencia. El auditor abre las imágenes por su cuenta y devuelve qué rasgos conservar y qué puede cambiar. El creador usa esas imágenes como referencia visual. Para unidades nuevas o movimiento, acordar antes el inventario de situaciones y habilidades del apartado de animaciones. En lotes, revisar primero un piloto.
2. **Antes de mostrar propuestas, entregar o integrar**, el autor envía al auditor cada versión identificada y las vistas del control de definición. En correcciones, incluir el original y la versión previa. Para animaciones, adjuntar inventario y pruebas de cada acción montada, con transiciones, cierre de bucle y comparación de escala y apoyo. Para una prueba en contexto usar una vista reversible. Para atlas, adjuntar el resultado armado. Una lámina puede cubrir un lote si permite revisar cada pieza. El piloto no cubre los demás resultados.
3. **Dictamen por pieza o versión.** El auditor responde con una de las tres opciones de abajo. El coordinador reenvía las observaciones al mismo agente creador, que corrige y reenvía al mismo auditor. Si el coordinador creó la pieza, él hace la corrección. El auditor compara siempre con las referencias fijas y comprueba que lo ya correcto siga intacto.
4. **Cierre.** Solo presentar como aprobada la versión revisada. Si cambia visualmente al integrarla, reenviar la vista en juego. Si el mismo rechazo persiste sin avance, plantear al usuario la diferencia específica. Si falta auditor, evidencia o acceso a archivos, conservar el borrador como pendiente. No autoaprobar ni inventar una verificación en Unity.

### Instrucción para el subagente

> Actuá como Auditor de Arte de Black Breath. Leé la versión vigente de AUDITOR_DE_ARTE.md y abrí las referencias comunes, las de la unidad y el candidato. Revisá exclusivamente la unidad. Empezá cada dictamen por la decisión de estilo de Tinta de alto contraste, comparación de conjunto frente a Duelista 1 y Caballeros 1 y 2 y cinco comparaciones concretas de trazo, sombras y volumen, textura, luces y definición. Aplicá el control de definición a ambas escalas y vetá la pérdida de nitidez incluso cuando el estilo mejore. Solo si pasa, evaluá el resto. Para unidades nuevas y movimiento, seguí «Animaciones de unidades». Contrastá el inventario real con lo reproducido y con la Duelista en movimiento. Emití dictamen separado por habilidad y situación, con evidencia y motivo de cualquier rechazo. Terminá con el dictamen de la pieza, las rutas vistas y los límites de la verificación. No crees otro auditor ni edites el arte. Solo podés escribir la ficha de una aprobación real cuando corresponda.

El coordinador debe leer las cinco comparaciones y el dictamen de conjunto. Si faltan, son genéricas o describen una diferencia de estilo o definición sin resolver, no aceptar un «APROBADO» como cierre. Pedir una nueva revisión al auditor y reenviar las correcciones al autor. Para animaciones debe cotejar también el inventario con los casos vistos y rechazar cualquier cierre con casos ausentes, genéricos o sin aprobar. Conservar el detalle en el registro de trabajo. Para el usuario basta el resultado breve, salvo que pida el análisis.

- **APROBADO**. Nombrar coincidencias verificables y aclarar si cubre ilustración, animación o integración. Registrar solo archivos efectivamente revisados.
- **CORREGIR**. Indicar dónde se ve la diferencia, con qué ejemplo se comparó, qué cambiar y qué preservar. Ejemplo para una variante hipotética de la Duelista 1 — «La capa tiene reflejos blancos continuos que la hacen parecer metal. Recuperá los pliegues oscuros y el bordó de la tela de Duelista1.png. Conservá la silueta y los broches».
- **PENDIENTE**. Detallar qué falta para decidir. Mantener aparte las sugerencias opcionales.

## Registro y control local de Git

El punto de partida del 14 de diciembre de 2026 está en `tools/auditor-arte/base-2026-12-14.json`. Contiene las rutas y hashes de 891 archivos de unidades que ya tenían cambios locales al activar el control. Pueden incorporarse tal como estaban, sin atribuirles una revisión retroactiva. Si cambia el contenido o la ruta, se exige ficha. No ampliar ni regenerar esta lista para trabajos posteriores.

Para propuestas fuera de Unity, dejar el dictamen junto al trabajo o en el hilo. Para archivos destinados a Git, el auditor revisa los archivos finales en disco y registra cada lote aprobado desde la raíz de Unity. El ejemplo usa campos a completar.

```powershell
python tools/auditor-arte/unidades.py registrar --auditor "<id del subagente>" --referencias "<rutas vistas>" --estilo APROBADO --trazo "<zona y comparación de tinta>" --sombras "<zona y comparación de volumen>" --textura "<zona y comparación de detalle>" --luces "<zona y comparación de reflejos>" --definicion "<versiones, escalas y rasgos que siguen separados>" --conjunto "<vista, altura en px, Duelista 1, Caballero 1 y Caballero 2 y otras apariencias>" --observaciones "<correcciones y alcance>" "<ruta exacta del archivo>" "<otra ruta revisada>"
```

Usar una ficha por versión o por conjunto de archivos de una misma pieza que comparten el dictamen. Separar las variantes. Reemplazar los campos entre ángulos por observaciones concretas y distintas. El control exige la aprobación expresa del estilo y los cinco campos más la prueba de conjunto, incluida la evidencia de definición. Una ficha anterior sin ellos requiere nueva revisión.

### Ficha de animación

Para movimiento, añadir `--animacion "ruta/al/informe.json"` al comando anterior antes de los archivos. Usar una copia de [animacion.ejemplo.json](tools/auditor-arte/animacion.ejemplo.json) por unidad, apariencia y versión. El ejemplo queda PENDIENTE hasta que el auditor revise la pieza. En el taller conservar el mismo contenido junto al trabajo, aunque no se use Git.

- Completar `fuentes` y `previstos` antes de evaluar los clips. En `previstos` anotar cada situación aplicable con un identificador único, por ejemplo `Riposte / activación` y `Riposte / respuesta`.
- En `casos`, repetir el bloque por cada identificador. En `movimiento` describir el gesto distintivo y la variante realmente ejecutada. Documentar la comparación con la Duelista, la calidad, la sincronía, las transiciones y la prueba, incluidos los tiempos o cuadros observados. Ante CORREGIR o PENDIENTE, añadir el motivo y conservar el informe para la siguiente revisión.
- El auditor solo registra APROBADO cuando el dictamen general y cada caso lo merecen. La ficha incorpora una copia del informe. El control local comprueba que no falten casos declarados, que no se repitan identificadores o descripciones de movimiento y que haya evidencia en cada campo. El auditor comprueba que el inventario sea completo y los gestos sean realmente diferentes.
- La ficha de animación se exige automáticamente para secuencias reconocidas en las rutas de unidades, incluidos índices, rigs, atlas de combate conocidos y archivos `.anim`. Los retratos e ilustraciones estáticas mantienen la revisión visual. Para unidades nuevas y cambios de movimiento por código u otras rutas, el coordinador exige el informe aunque el detector de archivos no los identifique. Una ficha visual anterior no acredita este apartado.

No pasar directorios enteros. Si el auditor solo dispone de lectura, el coordinador puede transcribir el dictamen explícito con su identificador, verificando que los archivos sean idénticos a los revisados. El comando genera una ficha JSON en `AuditoriaUnidades/` con rutas y hashes de Git. No agrega archivos al índice. Al preparar un commit autorizado, incluir la ficha junto a los archivos y ejecutar `python tools/auditor-arte/unidades.py verificar`. Una ficha vieja no cubre cambios posteriores. No emitir aprobaciones generales para trabajo preexistente.

El hook local comprueba altas y modificaciones de arte en las rutas de unidades reconocidas por `es_unidad` en [unidades.py](tools/auditor-arte/unidades.py). Incluye atlas, retratos, poses, índices de animación y rigs de las secuencias del juego. Para nuevas unidades preferir `Assets/Resources/Unidades/` o `Assets/Arte/Unidades/` cuando sea compatible con la carga. Si se crea otra ruta, extender el detector y sus pruebas. Los cambios visuales por código, prefabs, escenas o metadatos requieren revisión visual del resultado, pero estos archivos de usos múltiples se excluyen del bloqueo automático. El control comprueba la ficha y su correspondencia con el índice. No interpreta imágenes ni autentica al firmante.

La instalación local utiliza `core.hooksPath=.githooks` y Python 3.10 o posterior. Para probar el control en un repositorio temporal sin modificar el índice del proyecto, ejecutar `python tools/auditor-arte/prueba.py`.
