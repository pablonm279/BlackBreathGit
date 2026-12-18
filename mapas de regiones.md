# Mapas de regiones

Guía de arte e implementación de la campaña de Black Breath · Revisada el 13 de diciembre de 2026 · Unity 6000.3.20f1

**Para sumar una región**, empezar por la [comparativa](#comparativa), seguir la [receta de integración](#receta-de-integración) y terminar con las [pruebas](#pruebas-de-aceptación). Para retocar una zona existente, ir a [Bosque](#bosque-ardiente), [Paso](#paso-viento-helado) o [Nedukazal](#nedukazal). Al final están los [valores de generación](#anexo-de-densidades) y el [diagnóstico](#diagnóstico-rápido).

Esta guía describe el estado de los scripts, prefabs y valores serializados de [ES-Campaña.unity](Assets/Scenes/ES-Campaña.unity). Los criterios de arte y las recomendaciones para la próxima región están indicados aparte. Las cantidades de generación son cupos o intentos. La densidad que llega a pantalla varía por semilla, rutas, rechazos, cámara y calidad. Los números usan punto decimal como el código.

### Acceso por tarea

| Quiero cambiar | Punto de entrada | Comprobación clave |
|---|---|---|
| Forma del terreno | [MapDecorator](Assets/MapDecorator.cs) y los sectores en la escena | Cota de nodos, apoyos, unión de mallas |
| Color y textura | `PrepararTerreno` del Bosque, `PrepararSuelo` del Paso o `Construir` de Nedukazal | Material final y texturas que realmente muestrea el shader |
| Camino o huellas | [Nodo](Assets/Scripts/Campania/Nodo.cs), [CaminoMesh](Assets/CaminoMesh.cs), [materiales](Assets/Scripts/Campania/MaterialesCaminosZona.cs) | [Caminos y adornos](#caminos-y-adornos) |
| Cantidad y tamaño de adornos | [AtributosZona](Assets/Scripts/Campania/AtributosZona.cs), generador de cada región y [densidades](#anexo-de-densidades) | Separación, huella y proporción respecto al carro |
| Visión, túneles y rutas ocultas | [MapaManager](Assets/Scripts/Campania/MapaManager.cs), [niebla](Assets/Scripts/Campania/NieblaGuerraCaravana.cs) y [CaminoSubterraneoFx](Assets/Scripts/Campania/CaminoSubterraneoFx.cs) | [Nodos y visibilidad](#nodos-recorrido-y-visibilidad) |
| Clima, cielo o sonido | [Tirada y presentación](#climas-iluminación-y-sonido) | Estado de campaña, hora y transición de entrada y salida |
| Coste gráfico | [Presupuestos de arte](#rendimiento-y-preparación-de-arte) | Misma cámara y condiciones en todas las comparaciones |

## Comparativa

Las tres regiones se juegan sobre **la misma escena de campaña**. Comparten escala de viaje, lectura de nodos y lenguaje de caminos. Cambian la silueta del horizonte, la distribución del espacio vacío, los materiales, el movimiento ambiental y las señales de peligro.

| Decisión | 1 · Bosque Ardiente | 2 · Paso Viento Helado | 3 · Nedukazal |
|---|---|---|---|
| Primera impresión | Bosque cerrado, carbonizado, vivo todavía | Desfiladero abierto, frío y azotado por el viento | Ciudad bajo una bóveda, sitiada y de escala monumental |
| Lo que más se repite | Árboles quemados en masas irregulares, ceniza y sotobosque | Nieve trabajada por el viento, maleza baja, pizarra y claros | Losas, pilares, arcos, fragmentos de piedra y polvo |
| Lo que se usa con medida | Árboles sanos, grandes rocas, almas y focos de luz | Árboles aislados, efigies, paños rojos, osamentas, vestigios | Guardianes, lámparas, estandartes, trepadores y luz roja |
| Vacío que hay que proteger | Aperturas en torno al viaje y a los incendios legibles | Cornisas, hielo, grieta y grandes tramos de nieve | Corredores, silueta de la caravana y paso bajo estructuras |
| Profundidad | Lomas, continuación del arbolado, franjas de humo, fuego y cielo | Cornisa, aldea, descenso al valle, bancos de bruma y cordillera | Varias filas de arquitectura, garganta, polvo y luz suspendida |
| Camino | Grava, tierra tostada, ceniza y rodadas | Nieve compactada, bordes nevados, piedra hacia aldeas | Calzada de losas, estados de paso y máscara de visión |
| Señal de juego | Perímetro real de incendios y nodos afectados | Rituales Kale’Tav, fuerza y clima extremo | Oscuridad y transición a Masacre |
| Técnica dominante | Láminas 2D ancladas al relieve, partículas y detalles de malla | Ilustraciones 2D con textura compartida, roca y detalles 3D puntuales | Geometría procedural agrupada, materiales compartidos y velos |

### Criterio de arte para conservar

- Componer a la distancia habitual de viaje, con el HUD y la niebla activos. Primero se tienen que distinguir caravana, nodo actual, destinos y bifurcaciones. Después el peligro y los hitos. El grano fino se evalúa al acercarse.
- Usar el ancho del carro y la distancia entre nodos como referencias. Un árbol adulto puede superar el techo de la caravana. Variar altura, ancho y silueta. Reservar la escala monumental para construcciones que tengan espacio y tratamiento de oclusión.
- En exteriores, preferir ilustraciones recortadas con pie bien ubicado, una sombra de contacto corta y elementos 3D puntuales que se beneficien del volumen. Mantener el acabado pintado, oscuro y de bordes orgánicos. Nedukazal aporta el ejemplo para interiores con arquitectura.
- Distribuir por familias y manchas. Combinar una masa dominante, una transición de tamaño medio y detalles pequeños. Dejar espacios tranquilos entre grupos. Una textura blanca u oscura se enriquece con variación de material, exposición y relieve antes de sumar más objetos.
- Reservar los acentos saturados y la luz propia para lo que debe llamar la atención. Comparar el rojo de una tela con una alerta, el cian de un alma con un marcador y una luz de fondo con un nodo activo. Evitar que un adorno parezca un destino o un vehículo interactivo.
- Animar lo que físicamente puede moverse. Probar con la racha máxima. Fijar raíces, piedra, soporte y nudo. Limitar el movimiento a copa, paño, humo o partículas. En un atlas, revisar también los triángulos vecinos del área móvil.

## Cómo se construye el mapa

Las rutas de esta guía parten de la raíz del proyecto. [Campania](Assets/Scripts/Campania) contiene la mayor parte de la lógica. [Resources](Assets/Resources) contiene los recursos cargados por nombre. Usar el árbol principal de `Assets/`. Existe una copia parcial antigua dentro del directorio anidado del proyecto.

### Orden de arranque, cambio y carga

1. [PrePartidaManager](Assets/Scripts/PrePartidaManager.cs) ofrece las regiones en `zonasCarrusel`. [CampaignManager](Assets/Scripts/Campania/CampaignManager.cs) consume la selección inicial, la alternativa de depuración o la configuración de tutorial. El tutorial puede imponer el Bosque.
2. [AtributosZona](Assets/Scripts/Campania/AtributosZona.cs) contiene `GenerarZona`, los tres constructores y sus corrutinas. Incrementa `FASE`. Con ID 0 sortea entre entradas de `ZonasEstado` a cero. La posición de la lista es `ID - 1`. Los estados son 0 disponible, 1 cruzada y 2 descartada. **ID y fase son independientes**.
3. El constructor asigna identidad, modificadores, umbrales de clima, UI, música y mecánica. Arranca la corrutina de decoración, que activa el contenedor regional, apaga los demás y asigna el `SunController` del **hijo 0**. La espera inicial de 0.5 s reales deja avanzar el armado del mapa. Respetar el fundido y `DecoracionZonaEnCurso`.
4. [MapDecorator](Assets/MapDecorator.cs) ejecuta `RegenerarRelieveParaZona` y [MapaManager](Assets/Scripts/Campania/MapaManager.cs) ejecuta `GenerarNodos`. La tirada inicial bloquea la ola de calor y pasa por `ForzarTiradaClima`. La decoración termina con el terreno y las rutas disponibles. Mantener este orden al modificar la carga.
5. Al completar la zona, `CampaignManager` la marca cruzada, llama a `ResetearYGenerarSiguienteZona`, reinicia los estados correspondientes y pide `GenerarZona(0)`. Revisar también `OnDerrotadoJefeZonaAsync`. **La campaña decide su final con FASE 3**. Añadir un cuarto destino al sorteo y alargar la partida a cuatro etapas son decisiones distintas.
6. Al cargar, seguir `CampaignManager.RestaurarZonaDesdeSave` y luego `RestaurarMapaDesdeSave`. Se reconstruyen zona, relieve, materiales, nodos y conexiones guardadas. En partidas de versión 4 o superior se recupera `reliefSeed`. El constructor distingue `restaurandoDesdeSave`. Evitar otra tirada de clima, cobro de efectos, alerta inicial o generación del grafo sobre la partida restaurada.

| ID | Constructor y nombre interno | Contenedor en la escena | Materiales / suministros / emboscada / exploración | Encuentro propio configurado |
|---|---|---|---|---|
| 1 | `ConstruirZonaBosqueAngustiante` · Bosque Angustiante | `ContenedorGameObjectsBosqueArdiente` | −10 / +5 / +15 / +5 | 70 |
| 2 | `ConstruirZonaPasoVientoHelado` · Paso Vientohelado | `ContenedorGameObjectsPasoHelado` | +10 / −15 / +10 / −10 | 70 |
| 3 | `ConstruirZonaNedukazal` · Nedukazal | `ContenedorGameObjectsNedukazal` | +20 / −25 / +20 / −25 | 85.6 |

Son campos base del constructor y de `chanceEncuentroPropio` en escena. Otros sistemas aplican sus propias condiciones. Conservar los nombres internos aunque los nombres localizados difieran.

### Terreno, coordenadas y semillas

- Inspeccionar juntos `TexturaTerreno`, `TexturaTerrenoExtension` y `TexturaBordeMapa`. Los dos primeros corresponden al plano principal y a `Terrenoextenso`. Los sectores son 1 norte, 2 centro, 3 sur, 4 oeste y 5 este. En generación, sector 0 usa el plano principal y `sectorno` excluye un sector.
- El plano está rotado y hay escalas no uniformes en la jerarquía. Calcular distancias horizontales en **XZ mundial** y altura en Y. Obtener los límites de los renderers o transformar las esquinas locales. Una unidad local del prefab no equivale necesariamente a un metro del mapa. Usar `MapaManager.ObtenerPasoMapa()` como medida relativa.
- `MapDecorator` conserva las mallas base, aplica el relieve en copias y actualiza los colliders. La escena usa frecuencias principal 0.065, secundaria 0.16 y deformación 0.035 con intensidad 1.1. La base mezcla ruido principal al 74%, secundario al 26% y un término de cresta. Primero se deforman las coordenadas y al final se suman las correcciones regionales. Amplitudes configuradas de Bosque 2.4, Paso 2.75 y Nedukazal 0. Para el Bosque se multiplica por 0.65, que da 1.56 antes de las correcciones locales. Son parámetros de ruido, no cotas finales.
- `TrySampleSurface` devuelve punto y normal. `AlinearTransformASuelo` sirve para apoyar objetos. Comprobar también extremos y laterales de cada huella. Si un shader o una malla visual desplaza el fondo, validar contra **la superficie que se dibuja**. No mover el collider de viaje para disimular un adorno flotante.
- La semilla explícita tiene prioridad. En generación nueva el Paso deriva su variante de la fase, mientras Bosque y Nedukazal incorporan una variante aleatoria. `GetReliefSeed()` es la referencia. La textura procedural mezcla `(ID * 73856093) ^ (FASE * 19349663) ^ reliefSeed`. En el Paso la parte de ID y fase puede cancelarse por cómo se construye la semilla. Verificar la variación observada antes de prometer un suelo distinto en cada partida.
- Para decoración nueva usar un `System.Random` local derivado de la semilla y una constante estable. Evitar consumir el azar de encuentros, rutas o clima. La distribución clásica también depende del orden de tandas y del nombre del prefab. Guardar la semilla del relieve por sí sola no garantiza cada brizna idéntica tras un cambio de versión.
- [AtributosZona](Assets/Scripts/Campania/AtributosZona.cs) también define `TexturaProceduralSueloZona`, configuraciones, caché y normales. Verificar la opción activa y el material final. En escena ambas configuraciones de exteriores llevan tamaño 2048, aunque el generador del Bosque está desactivado. Al agregar parámetros a una textura cacheada actualizar `GetCacheHash`.

### Nodos, recorrido y visibilidad

La escena tiene **52 instancias** de [Nodo.prefab](Assets/Prefabs/Campaña/Nodo.prefab). Origen (0,0), diez columnas X de 1 a 10 con cinco posiciones Y de 1 a 5 y extremo (11,10). Estas coordenadas son lógicas. Cada recorrido utiliza un subconjunto.

- [ContenedorDeNodos](Assets/Scripts/Campania/ContenedorDeNodos.cs) recolecta también los inactivos al reconstruir. [Nodo](Assets/Scripts/Campania/Nodo.cs) determina conexiones. `MapaManager` aplica perfiles, variación y apoyo, fuerza nodos y asentamientos, apaga los sobrantes, posiciona la caravana y actualiza visión e introducción. Si el origen ya tiró conexiones, puede reutilizar el mapa.
- Revisar en las instancias `ObligatorioEnZona` y `ProhibidoEnZona`. El Bosque obliga (2,3), (3,3), (4,3) y (5,3). Nedukazal obliga (4,1), (4,2), (4,5) y prohíbe (4,3), (4,4), (5,1), (5,3). En la escena revisada estas listas no especifican restricciones para el Paso. En YAML comprobar el tamaño efectivo de cada array, porque quedan valores viejos de índices fuera de rango.
- `MapaManager.RefrescarVisibilidadExploracion`, `ActualizarHintsCaminos` y el recorte durante el viaje gobiernan qué se revela. Preservar el mapa lineal y la introducción del tutorial, la cartografía, los destinos no adyacentes, la visión reducida en túneles y la exploración de asentamientos.
- [NieblaGuerraCaravana](Assets/Scripts/Campania/NieblaGuerraCaravana.cs) y [su render](Assets/Scripts/Campania/NieblaGuerraCaravanaRender.cs) componen la visión. Hay un historial de 192 × 128 y un recorte visual isométrico. Los caminos consumen `_CaminoVisionPantalla`, `_CaminoVisionSuavizado`, `_CaminoVisionActiva` y `_CaminoVisionDebug`. Los shaders son `NieblaGuerraCaravanaBosqueArdiente`, `NieblaGuerraCaravanaPasoVientoHelado` y `Boveda/Umbria`. El resto cae en la variante general.
- Distinguir niebla de guerra, bruma atmosférica, clima Niebla y Aliento Negro. Probarlos juntos. La luz de un efecto debe respetar el ocultamiento. Una ruta bajo tierra no debe pintar como explorada la superficie superior.

## Caminos y adornos

### Del nodo al píxel

1. `Nodo` traza la curva, sus variantes, sus estados y el ajuste al relieve. El `LineRenderer` contiene los puntos usados por el viaje. [CaminoMesh](Assets/CaminoMesh.cs) lee esos puntos, desactiva el dibujo de la línea y construye la cinta visible en `RebuildFromLine`. Respetar `useWorldSpace`. El suavizado, la irregularidad y el recorte de extremos de la malla deben dejar intactos los puntos lógicos.
2. [MaterialesCaminosZona](Assets/Scripts/Campania/MaterialesCaminosZona.cs) ofrece original, marcado, usado, pista, atajos subterráneo y de superficie, camino lento, camino a aldea y multiplicador de ancho. `Nodo.AplicarMaterialesZona` recupera los originales cuando falta una variante. Revisar ida, vuelta, selección, recorrido, pista parcial, continuación cortada por visión, aldea y atajos. `SetVisible`, `SetCulledByVision`, `SetVisibleParaDecoracion` y `SetEstadoRecorrido` tienen responsabilidades distintas.
3. **Dependencia fácil de pasar por alto**. `AtributosZona.ObtenerMaterialesCaminosZona` copia al Bosque desde el Paso los cuatro estados normales, la variante a aldea y el multiplicador 0.9. El valor 1 del contenedor del Bosque en la escena queda sustituido en ejecución. Los atajos y el camino lento se resuelven aparte.
4. El prefab de nodo tiene `lineWidth = 0.83`. `ObtenerAnchoVisualCamino` multiplica por 0.8 normal o 0.62 difícil, por 0.75 global y por el factor regional. Luego `BuildIntegratedRoad` usa una escala gráfica 2.185 con factor adicional 1.22 en Bosque y 1.12 en Paso. El resultado aún depende de bordes, UV, estado, transformación y perspectiva. Medir en pantalla junto al carro antes de ajustar otro multiplicador.
5. Con `usarReworkVisual` se usa la cinta integrada y se apagan las capas antiguas. `UsaEstiloCaminosPaso()` cubre **ambos exteriores**. `ConfigureReworkMaterial` configura [CaminoSueloRework.shader](Assets/Resources/CaminoSueloRework.shader). El centro y los bordes varían de forma estable. La cinta se estrecha en los extremos y toma muestras del relieve en las orillas. Probar curvas cerradas y pendientes de perfil para detectar recortes, flotación y parpadeo.
6. `SourceUsesVillageRoadAlbedo` reconoce aldeas por la **textura** del material fuente, incluida la regional. Mantenerla al crear variantes de estado. La piedra compartida usa `CaminoAsentamientoPiedra` y `CaminoAsentamientoPiedraNormal`. Los recursos base están en `Imagenes/Materials/CaminoSueloRework` y `Imagenes/Materials/caminopiedra`.
7. Nedukazal usa [Boveda/Calzada](Assets/Resources/Boveda/Calzada.shader) y `Boveda/Losas` en el camino integrado salvo nombres con `Subterraneo`. Usa el material fuente para estado, color y emisión. Los campos vacíos del perfil de escena se resuelven con el material original del nodo. Mantener el aviso a `AmbienteNedukazal.ComprobarRuta` incluso si aún está oculta.

### Cómo distribuir decoración sin revelar el mapa

- El sistema clásico de [MapDecorator](Assets/MapDecorator.cs) usa muestreo Poisson por tandas. `cantidad` limita colocaciones, `rOverride` separa candidatos, `kOverride` limita intentos y las distancias a nodo y camino son filtros adicionales. Un radio de distribución grande produce menos instancias. El tamaño físico se controla por separado. Un candidato puede quedar registrado y luego descartarse al instanciar.
- Cada tanda reinicia su cuadrícula. Para evitar que familias distintas coincidan, recolectar también lo ya colocado. Reservar el área de apoyo, la copa y la proyección oblicua de las siluetas altas. Para un tronco caído funciona mejor muestrear los extremos y varias secciones transversales que exigir un claro circular gigante.
- La escena tiene `margenCamino = 0.23`, `filtroCaminosInflar = 0.23` y `anchoCaminoMinWorld = 0.22`. `EsRellenoRemovible` clasifica por distancia menor a 0.15 o palabras del nombre como `arbol`, `tree`, `maleza`, `arbusto`, `bush` y `raiz`. Renombrar un prefab puede cambiar la limpieza.
- El relleno removible puede tapar caminos ocultos para que los claros no delaten la ruta futura. Al revelar el camino, `OcultarDecoracionRemovibleSobreCamino` limpia el tramo y avisa al sistema regional. Las piezas grandes se comprueban también contra rutas reservadas. Repetir el control al enderezar caminos a aldeas y al restaurar una partida.
- Usar una raíz regional para los adornos, sin colliders que intercepten clics o rayos del suelo. Copiar la capa apropiada del terreno. Calcular apoyos al terminar el escalado aleatorio. Limpiar objetos, mallas, texturas, luces auxiliares, eventos y parámetros globales al cambiar de región o regenerar.

## Bosque Ardiente

**Dirección visual.** Conservar la sensación de atravesar un bosque quemado. Troncos negros retorcidos, algunos árboles todavía vivos, terreno carbón con claros grises y ocres, naranjas localizados y cian verdoso muy escaso. Evitar una pared uniforme de árboles, pinos genéricos o un suelo de lava. En el fondo buscar varios planos con deriva relativa, humo, más arbolado, fuego distante y una franja de cielo. Los haces de luz aprobados son tenues, oblicuos, de arriba a la derecha hacia abajo a la izquierda.

- **Suelo.** El interruptor serializado `usarTexturaProceduralBosqueAngustiante` está a 0 aunque el inicializador del script diga otra cosa. [AmbienteBosqueArdiente](Assets/Scripts/Campania/AmbienteBosqueArdiente.cs) instala [BosqueArdienteSuelo](Assets/Resources/BosqueArdienteSuelo.shader) sobre principal y extensión. Parte de `BosqueArdienteAlbedoReal` y prioriza el par `BosqueArdienteSueloQuemado` y `BosqueArdienteSueloQuemadoNormal` cuando están ambos. Conserva el mismo origen espacial. El shader combina muestras de piedra y ceniza a escalas diferentes, estrías, bancos a sotavento y brasas localizadas. Hay elevación sur y un ajuste de crestas a la izquierda.
- **Senda.** Tierra y grava con `BosqueArdienteSenderoGrava` y su normal, `_BosqueCeniza = 1` y nieve 0. La ruta a una aldea se reconoce por piedra. El calor, la sombra y la ceniza deben mantener visible la bifurcación sin convertir el camino en una línea luminosa.
- **Vegetación.** [AdornosBosqueArdiente](Assets/Scripts/Campania/AdornosBosqueArdiente.cs) modula la aceptación por posición, densidad y salud del árbol. `FraccionArbolesBosque = 0.527` y `DensidadArbolesBosque = 0.90 × 0.90` forman parte del filtro. Revisar `EscalaArbol`, `AjustarAlturaArbol` y `AjustarApoyoFinal`. Hay una pasada tras [RandomizeScaleAnchorBottom](Assets/RandomizeScaleAnchorBottom.cs). Los recursos `BosqueArdienteArbolesCarbonizados`, `BosqueArdienteLindero`, `BosqueArdienteRobles` y `BosqueArdienteMatas` aportan variedad. Usar el shader ligero de árboles en las calidades correspondientes y conservar los pequeños puntos de roca.
- **Horizonte.** [FondoBosqueArdiente](Assets/Scripts/Campania/FondoBosqueArdiente.cs) vincula las crestas del suelo con la pared del fondo. `ProlongarBosque` va después de decorar y esperar un cuadro para que se asienten las escalas. El panorama, la nube animada y las luces escalonadas disimulan el final de la malla. Bajar el detalle del humo lejano antes de sacrificar la lectura del fuego cercano.
- **Fuego.** Separar las llamas decorativas, las espectrales y los incendios de campaña. El calor decorativo se refleja en una textura de 384 × 192. Las llamas usan `BosqueArdienteFuegoMapa`, alternativa `BosqueArdienteFuego`, hojas animadas de llama y humo, luces limitadas y revisiones de trazado. El efecto puede variar por calidad. El área peligrosa tiene que seguir coincidiendo con la mecánica.
- **Incendios jugables.** [FocosIncendioBosque](Assets/Scripts/Campania/FocosIncendioBosque.cs) controla 4–6 focos iniciales y hasta 8. Nacen apartados de nodos y caminos, crecen con las horas y pueden alcanzarlos. La lluvia frena el avance y `ReducirPorLluvia` reduce radio y crecimiento. Para leer el contorno usar la forma real, `RadioBorde` y `DentroDeAlgunFoco`. Sincronizar el dibujo con `Version`, los nodos incendiados, el guardado y la restauración. Conservar la comprobación de llegada y la interfaz de incendios.
- **Vida y clima.** Mantener las almas pequeñas, lentas, verde cian, con luz propia, cambios de ritmo, desvíos imprevistos y recorridos amplios. `AdornoFantasmas` es una referencia del sistema. El nombre de clima «Almas Danzantes» se conserva. El movimiento aprobado es errante. Diferenciar la presencia ambiental de la intensidad del clima 6, que protege de emboscadas. [BandadasBosqueArdiente](Assets/Scripts/Campania/BandadasBosqueArdiente.cs) también se reutiliza en el Paso.

## Paso Viento Helado

**Dirección visual.** Dejar respirar la nieve. Cortar el blanco con planos de pizarra, tundra, maleza seca, madera gris, paños rojos y restos puntuales. El viento se lee en la nieve rasante, la forma de las plantas y los tejidos. El valle y la cordillera tienen que seguir visibles detrás del borde.

- **Suelo y altura.** `CrearTexturaPasoVientoHelado` genera nieve y normales. Calcula dunas, crestas de viento y roca expuesta a baja frecuencia en una rejilla gruesa. Añade vetas, hielo y nieve fina a escala de texel. La proyección triplanar evita estirar la nieve sobre paredes. [AmbientePasoVientoHelado](Assets/Scripts/Campania/AmbientePasoVientoHelado.cs) prepara nieve mate y la variante [TerrenoExtension](Assets/Resources/PasoVientoHeladoTerrenoExtension.shader). Combina `PasoVientoHeladoNieve`, `PasoVientoHeladoPizarra`, `PasoVientoHeladoTundra`, `PasoVientoHeladoHielo` y grano normal según calidad. Diferenciar nieve plana, frente rocoso, placa de hielo y lago. El desplazamiento de profundidad de la extensión es 2.5 m y el muestreo favorece el principal hasta 1.65 m de diferencia.
- **Cornisas.** La caída sur se redondea y la norte serpentea con la semilla. La grieta de terreno utiliza `MarcadorGrieta`, cuyo eje puede estar girado. `PasaMargenCornisasPaso` reserva **3 m más el radio del objeto** y contempla transición, salientes vecinos y puntas. `RadioDecoracionPaso` mide esquinas de la malla, escala no uniforme del mapa y variación posterior. Para objetos nuevos aplicar este control a la huella completa. `PasaMargenCornisaFrontal` solo cubre el frente.
- **Aldea de fondo.** [FondoPasoVientoHelado](Assets/Scripts/Campania/FondoPasoVientoHelado.cs) adapta una copia subdividida de la extensión, desciende hacia el valle y apoya `ALDEAFONDO`. El collider conserva la superficie anterior. `SincronizarExtension` se ejecuta al crear el fondo y en `LateUpdate`. `QuedaSuspendido` tiene que ver la extensión final ya en la primera tanda de árboles. Probar especialmente la línea del horizonte al empezar con la caravana.
- **Caminos.** `PasoVientoHeladoSenderoNieve` y su normal para la huella normal. `_SnowAmount` vale 0.60 en sendero y 0.30 hacia aldea. La rodada se refuerza de 0.12 a 0.25 al recorrerla en ambos exteriores. Evitar que parezca asfalto sobre la nieve.
- **Adornos.** [Generador](Assets/Scripts/Campania/AdornosPasoVientoHelado.cs) y [naturaleza](Assets/Scripts/Campania/AdornosPasoVientoHelado.Naturaleza.cs) separan detalle de suelo, troncos y vestigios. Los atlas de 1254 × 1254 `PasoVientoHeladoReliquias` y `PasoVientoHeladoRestos` comparten tipos 0 efigie, 1 enebro, 2 cerco, 3 pizarra, 5 piedra votiva, 6 alerces, 7 osamenta. **El tipo 4, carreta rota, quedó fuera del reparto**. Mantener su celda y numeración para no desplazar los demás recortes.
- **Ajustes aprobados.** Las siete láminas usan escala 0.80 y tinte RGB 0.93 con alfa 1. Los claros se comprueban antes de reducir dibujo, proyección y sombra. No volver a multiplicar la escala en el prefab. Para añadir un tipo revisar `cortes`, `bases`, `ejes`, `tamanos`, selección de atlas, caché de siluetas y reparto. La piedra del estandarte queda rígida. En el tipo 5 la malla tiene columnas extra y el alfa de vértice da peso de viento únicamente al paño libre. La textura mantiene su propio alfa de recorte.
- **Límites visuales.** En la escena están apagados `generarManchasHieloPaso`, `generarRocasNevadasPaso` y `evitarAdornosSobreHieloPasoVientoHelado`. Está activa la opción para evitar el primer punto céntrico. `generarAfloramientos` parte apagado. El lago y las comprobaciones geométricas de la decoración adicional tienen su propio tratamiento.
- **Clima y mecánica.** [VientoPasoVientoHelado](Assets/Scripts/Campania/VientoPasoVientoHelado.cs) transmite `_PasoVientoGlobal`. [ClimasPasoVientoHelado](Assets/Scripts/Campania/ClimasPasoVientoHelado.cs) mezcla lluvia, nieve, niebla y aurora. `NivelTormenta` da 0.15 en despejado, 0.25 en nieve y 1 en tormenta. Son intensidades visuales. La aurora se ve mejor de noche. [KaleTavRituales](Assets/Scripts/Campania/KaleTavRituales.cs) mantiene fuerza de 1 a 4, aparición, resolución y maldición. [KaleTavCampaniaVisual](Assets/Scripts/Campania/KaleTavCampaniaVisual.cs) escucha eventos y reconstruye señales. Un adorno con tela roja debe diferenciarse de un ritual activo.

## Nedukazal

**Dirección visual.** La profundidad nace de la repetición de soportes, el tamaño de los guardianes, los planos de polvo y los espacios de circulación. Basalto, grises azulados y ceniza. La luz de los faroles recoge el suelo. El rojo pulsante, los ojos y el movimiento hostil ganan presencia durante la Masacre.

- **Entrada.** [AmbienteNedukazal](Assets/Scripts/Campania/AmbienteNedukazal.cs) es la fuente principal. `PrepararContenedor` conserva el sol y el objeto de clima con su audio, desactiva visuales anteriores y deja paso a `Construir`. Los campos históricos `Nedukazal_Escombro*`, edificios, maleza y aldea de `AtributosZona` no describen el reparto activo.
- **Suelo y arquitectura.** Plano jugable con amplitud de relieve 0. La altura se lee en los volúmenes. En [Boveda](Assets/Resources/Boveda), `Camara.shader` y `Losas.png` sirven al suelo, extensión y piedra con `_Tipo` 0, 1 y 2. `Velo` maneja polvo y exhalaciones. `Calzada` resuelve rutas y `Umbria` la niebla. `Publicar` agrupa mallas, usa índices de 32 bits y guarda datos por vértice en el segundo canal UV. Las piezas que necesitan fundido conservan control individual.
- **Asentamiento del conjunto.** Se reservan nodos con radio 1.22 y caminos iniciales con 0.7, incluidos los inactivos. La semilla del mapa se combina con 30981 para el conjunto, 19856 para la falla y 7043 para lámparas. Separar estas series permite retocar una familia sin redistribuir todas.
- **Falla.** `UbicarFalla` comprueba una cápsula contra nodos, segmentos, soportes y piezas importantes. Prueba otros ángulos y largos. Si no hay paso libre, limpia las mallas de la falla. `ComprobarRuta` solicita volver a probar cuando cambia una ruta. `RetirarSobreCamino` oculta soportes afectados y retira los rangos de vértices correspondientes al lote. `Update` agrupa los cambios pendientes y repinta.
- **Contacto y oclusión.** `Pintar` genera `_Huellas` en RGBA de 1024 × 512 para sombra, iluminación, corte y calor. El shader usa una cobertura de 102.4 × 51.2 unidades centrada en el área. Si cambia la escala, ajustar la escritura y la lectura juntas. En `LateUpdate`, `Visibilidad` evalúa la línea cámara–caravana y funde soportes o lámparas que molesten. Probar con la caravana quieta y en marcha.
- **Reglas.** La región excluye atajos y santuarios en `Nodo` y tiene tratamiento propio del Aliento Negro. `AtributosZona.MecanicaLucesNedukazal` está en `false` en esta revisión. Persisten campos y textos sobre antorchas. Distinguir esas referencias de la iluminación ambiental activa y del sistema de visión. `SunController.ConfigurarNedukazal` usa `EvaluarHora` para variar la luz bajo tierra.
- **Clima.** La Oscuridad es el estado normal. `AplicarClima` transmite `_Masacre` y `_Hora`. El ataque entra y sale gradualmente al cambiar el clima 9. Conservar señales reconocibles de día y noche, el audio y los efectos de campaña aunque se reduzca el detalle visual.

## Climas, iluminación y sonido

La tirada está en [MenuDescanso.TiradaClima](Assets/Scripts/Campania/MenuDescanso.cs). La interfaz y los identificadores están en `ClimaZonaCatalog`, dentro de [UIManagerContZonas.cs](Assets/UIManagerContZonas.cs). El valor publicado es `CampaignManager.intTipoClima`. Los sistemas de presentación leen ese estado. Al reaplicar visuales o restaurar una partida, evitar volver a conceder beneficios o penalizaciones.

| Región | Umbrales acumulados del constructor | Distribución base antes de excepciones |
|---|---|---|
| Bosque | 40, 60, 70, 70, 85, 100 | Sol 40%, calor 20%, lluvia 10%, nieve 0%, niebla 15%, almas 15% |
| Paso | 40, 40, 43, 75, 91, 100 | Sol 40%, calor 0%, lluvia 3%, nieve 32%, niebla 16%, aurora 9% si no salió tormenta |
| Nedukazal | 0, 0, 0, 0, 0, 60, 100 | Oscuridad 60%, Masacre 40% |

- Los IDs comunes son 1 sol, 2 calor, 3 lluvia, 4 nieve y 5 niebla. Los exclusivos son 6 almas, 7 aurora, 8 oscuridad, 9 Masacre y 10 tormenta de nieve. La tirada normal usa un entero de 0 a 99 con comparaciones estrictas `<`. Para otra región definir todos los umbrales, también los tramos de probabilidad cero.
- En el Paso la tormenta tiene tirada independiente previa de 20%, o 40% tras nieve. La tirada normal no encadena dos tormentas. Hay excepciones de tutorial y depuración. La tormenta restringe actividades a descansar o hacer guardia. Aurora concede 10 de esperanza y Masacre quita 10. En descanso, Almas fuerza a cero la probabilidad de ataque a la caravana y Masacre le suma 10 puntos antes de las demás excepciones. Revisar también [ClimaPreparacionBatalla](Assets/Scripts/Campania/ClimaPreparacionBatalla.cs), `EsActividadPermitidaPorClimaCampania`, los iconos, el registro de climas descubiertos y los efectos por unidad.
- **Diferencia existente.** Cuando no hay atributos activos de esa región, el catálogo del Bosque usa 40, 50, 60, 60, 80, 100. La partida usa la primera fila de la tabla. Antes de copiar probabilidades comprobar menú, partida y tutorial por separado. Esta revisión deja la diferencia documentada.
- [SunController](Assets/SunController.cs) recibe la hora de campaña. Mantener coherentes luz direccional, ambiente, cielo, emisión, sombras y bruma. El clima puede modificar cobertura y color sin alterar el reloj lógico. Para viento y humo compartir una dirección y una fase, con ritmos distintos según distancia.
- [MusicManager](Assets/MusicManager.cs) busca `idZona` en su lista y `AtributosZona` llama a `PlayCampania(ID)`. Revisar música de entrada, combate y retorno, bucles de clima y salida de la región. Si se sustituye un efecto visual de la escena, comprobar si su padre también controla audio.

## Anexo de densidades

Los dos primeros cuadros de esta sección se obtuvieron de las tandas de `GenerarAsyncCR` en `AtributosZona`. Los valores de una misma fila se corresponden por orden. El radio está en unidades de mundo antes de calidad. El sector 0 es general. Los cupos altos de árboles no equivalen a miles de objetos visibles.

| Bosque · familia | Cupos por tanda | Radio Poisson | Sector |
|---|---|---|---|
| Quemado 1 | 3590 / 1360 / 1460 | 0.48 / 0.90 / 0.48 | General salvo sur / general salvo sur / sur |
| Quemados 2 y 3 | 750 / 45 | 0.56 / 7.4 | General |
| Sanos | 17 / 38 | 3.90 / 2.1 | Centro / sur |
| Raíces y manchas | 100 / 85 | 4.8 / 10.8 | General |
| Piedras 1 y 2 | 105 / 12 | 5.8 / 10 | General |
| Llamas cálidas y espectrales decorativas | 27 / 3 | 3.4 / 7.33 | Centro |

En el Bosque cada tanda usa 20 intentos por punto. El detalle adicional de `AdornosBosqueArdiente` incluye, entre otros, grupos con `PickInt(18,29,40)`, intentos de vegetación `PickInt(390,700,1070)` y manchas de matas `PickInt(135,260,385)`. El presupuesto de luces de incendio usa 1/3/4 y el espectral 0/2/3 como valores de referencia de calidad. **Conservar la diferencia de frecuencia entre fuego cálido y espectral**.

| Paso · familia activa | Cupos por tanda | Radio Poisson |
|---|---|---|
| Quemado compartido / árboles 1 y 2 | 34 / 48 / 65 | 6.25 / 5.95 / 5.85 |
| Maleza 1, dos pasadas | 380 / 420 | 1.27 / 0.82 |
| Mancha de ceniza compartida | 60 | 10.8 |
| Piedras 1 y 2 | 85 / 68 | 8.8 / 10.8 |
| Grieta decorativa / aldea tribal | 4 / 10 | 15.8 / 9.8 |
| Efigie / símbolo pagano | 15 / 4 | 7.8 / 10.8 |

En el Paso estas tandas excluyen el sector 3. La maleza usa 30 intentos por punto y las demás 20. Los vestigios adicionales prueban cuadrículas de 10 × 4, 12 × 6 o 14 × 6, hasta 28 intentos por celda. Se limita a tres el número de troncos caídos nevados. `PintarApoyos` actualiza `_PasoContacto` a 512 × 256 en bajo y 1024 × 512 en los demás niveles. La efigie de prefab y la de atlas pertenecen a sistemas distintos. En el reparto del atlas predominan alerces, pizarra y enebros. Los claros y las exclusiones son parte de la composición.

| Nedukazal · generación propia | Referencia de implementación |
|---|---|
| Fondo | 3 filas de 19 posiciones, más las galerías transversales |
| Conjunto jugable | Hasta 5 guardianes iniciales si caben. Hasta 210 intentos de grupos, los primeros 60 priorizan bordes, con tope conjunto de 52 grupos |
| Luz | 5 posiciones de lámparas suspendidas, alternadas entre encendidas y apagadas |
| Ambiente | 920 elementos pequeños y 85 velos amplios incorporados a una malla. No equivalen a 1005 objetos de escena |

### Rendimiento y preparación de arte

- [GraphicsQuality](Assets/Scripts/Visual/GraphicsQuality.cs) tiene **cinco niveles**. `LegacyTier` los agrupa en bajo, medio y alto o superior. `Pick(bajo, medio, ultra)` interpola los niveles alto y muy alto al 50% y 80% entre medio y ultra. `PickInt` redondea. El aumento de radio Poisson por nivel es 15%, 8%, 4%, 1.6% y 0%. Evitar aplicar dos veces la reducción al mismo sistema.
- Para un adorno recortado preparar variaciones de silueta, base del pie, sombra separada y margen transparente suficiente entre celdas. Revisar filtrado, mipmaps, borde de alfa y sangrado sobre nieve y carbón. Comprobar que la normal se importe según cómo la lee su shader. Mantener el nombre y las mayúsculas exactas de cada ruta de `Resources.Load`, sin extensión, en especial para Linux y Steam Deck.
- Reutilizar materiales y mallas por familia. Distinguir material temporal de asset compartido. Evitar una instancia de material o una luz real por brizna, llama o alma. Usar mapas de contacto, sistemas agrupados y presupuestos de luces. Escalonar trabajo pesado en corrutinas. Recalcular máscaras cuando cambien rutas, grupos o clima, evitando búsquedas de escena en cada cuadro.
- En equipos modestos recortar primero sobreposición de humo, partículas lejanas, variaciones minúsculas y luces secundarias. Mantener señales, contornos de peligro y legibilidad. Medir CPU, GPU, memoria, asignaciones, llamadas de dibujo y tiempo hasta soltar el fundido con la misma semilla, calidad, zoom y clima. Las cantidades de la tabla no son mediciones de rendimiento.

## Receta de integración

### 1. Definir la región antes de producir recursos

Completar esta ficha en la nueva sección del documento. Si faltan decisiones de diseño, marcarlas como pendientes y conservar las reglas vigentes.

| Campo | Decisión que debe quedar registrada |
|---|---|
| Identidad | Nombre visible, clave interna, ID, tipo de encuentro, lugar en la campaña, mecánica y señal inequívoca |
| Comparación | Qué toma de cada región, qué deja fuera, silueta a distancia, material dominante y espacio vacío |
| Escala | Alturas junto al carro, tamaño de hito, radio de apoyo, proyección oblicua, ancho normal y difícil |
| Terreno | Perfil de relieve, agua o abismo, máscara de exclusión, extensión y unión con el horizonte |
| Biblioteca | Familia frecuente, secundaria y rara, variantes, atlas, pivotes, normales, sombras y partes móviles |
| Viaje | Nodos obligatorios/prohibidos, asentamientos, atajos, límites de visión, Aliento Negro y ruta al jefe |
| Clima | IDs, umbrales, excepciones, transiciones, día/noche, efectos de juego, sonido y perfil de batalla |
| Persistencia | Semillas, variables que se guardan, datos que se reconstruyen y comportamiento de partidas anteriores |
| Coste | Presupuestos por calidad, capturas comparables y mediciones de entrada, viaje y peor clima |

Hacer primero un tramo jugable con una bifurcación, una aldea, un peligro, una pendiente y la caravana. Validarlo con el HUD, de día y de noche. Una vez legible, extender el reparto al resto de la región.

### 2. Conectar la campaña

- [ ] Elegir un ID positivo estable. Si se agrega a las tres actuales y sigue libre, el siguiente es 4. Incorporarlo a `IdsZonaCampania` en [CatalogoEventosCampania](Assets/Scripts/Campania/CatalogoEventosCampania.cs), a las constantes de prepartida y a los selectores pertinentes. El 0 ya sirve para genérico o aleatorio según el contexto.
- [ ] Revisar `ZonasEstado` en la escena y en guardados. La escena actual contiene tres entradas. Los guardados con una lista existente la sustituyen completa. Definir si una campaña vieja admite el nuevo destino, cómo se completa su lista y si mantiene tres fases. Probar el final antes de modificar el límite.
- [ ] En `AtributosZona` agregar constructor, corrutina y referencias. Conectar **tanto** `GenerarZona` **como** `RestaurarZonaDesdeSave`, título, descripción, alertas, música, estado y limpieza. Desactivar el nuevo contenedor al entrar a cada región anterior y viceversa. Mantener el sol como primer hijo y verificar el estado de objetos compartidos.
- [ ] Agregar configuración de encuentros. `EncounterZoneType` empieza en 0 e incluye `Generico` y `Subterraneo`. Conservar todos los valores serializados existentes. Ampliar el enum con valor estable, `GetZoneTypeById`, `GetEncounterConfig`, etiquetas, tablas de encuentros propios y genéricos, élites, ataques y jefe. Revisar eventos zonales, zonas bloqueadas y condiciones de batalla.
- [ ] Revisar [PrePartidaManager](Assets/Scripts/PrePartidaManager.cs), `ZonaMecanicaTextos`, [PanelInformacionRegion](Assets/Scripts/Campania/PanelInformacionRegion.cs), [su ejemplo del Paso](Assets/Scripts/Campania/PanelInformacionRegion.Paso.cs), descripción de selección, iconos, tutorial, metaprogresión y desbloqueos. Comprobar versiones ES, EN, PT-BR y ZH-Hans. Respetar las restricciones de [AGENTS.md](AGENTS.md) sobre traducciones y contenido serializado.
- [ ] Agregar el perfil musical, las transiciones de sonido, la etiqueta de región en [SaveFileData](Assets/Scripts/SaveSystem/SaveFileData.cs) y `ZoneToken` en [RuntimeAnalytics](Assets/Scripts/Analytics/RuntimeAnalytics.cs). Si cambia el número de fases revisar también `PhaseToken` y las pantallas de victoria.

### 3. Construir el mapa y su presentación

- [ ] Elegir en `MapDecorator` semilla, amplitud, funciones locales y límites. Un ID nuevo sin caso propio cae en la amplitud genérica del Bosque. Configurar las dos superficies, sus materiales y el borde. Probar al menos tres semillas con los extremos del mapa visibles.
- [ ] Colocar el contenedor regional en la escena principal. Implementar un ambiente que se pueda preparar dos veces sin duplicar objetos. Añadir un generador de detalles si corresponde. Elegir vegetación y láminas de exteriores o geometría agrupada para un interior. Conservar un canal separado para las señales de la mecánica.
- [ ] Asignar `MaterialesCaminosZona` y conectarlo en `ObtenerMaterialesCaminosZona`. Decidir explícitamente qué partes de `CaminoMesh` se reutilizan. Verificar `UpdateDisplayMaterial`, `ConfigureReworkMaterial`, `ObtenerTinteBioma`, estados, restricciones, aviso de limpieza y ancho. No cambiar un predicado compartido sin repetir pruebas en los mapas afectados.
- [ ] Conectar la región al muestreo del suelo, las reservas iniciales y la retirada durante la exploración. Cambiar el adorno que invade una ruta antes de tocar la ruta. Un peligro real solo puede invadirla cuando lo determina la mecánica.
- [ ] Añadir fondo en planos o en volumen, transiciones de niebla, iluminación por hora, clima y audio. Definir si alcanza el shader de niebla general. Comprobar profundidad, visibilidad del convoy, historial y máscaras de caminos.
- [ ] Registrar las probabilidades y especiales en el constructor, `ClimaZonaCatalog` y `MenuDescanso.TiradaClima`. El catálogo devuelve una lista vacía si no reconoce el primer especial. Verificar los casos de sol, lluvia, niebla y extremos, incluso si su probabilidad es cero. Revisar guardado, widget, preparación de batalla, descanso y condiciones de aparición.
- [ ] Guardar únicamente el estado que deba persistir en `CampaignSaveData` y restaurarlo antes de reconstruir efectos derivados. Conservar compatibilidad con las conexiones guardadas en `MapSaveData`, `NodeSaveData` y `CaminoConexionSaveData`. Distinguir reinicio de mapa, retorno de batalla y carga de partida.
- [ ] Buscar supuestos de tres regiones en todo `Assets`. Revisar también comprobaciones directas de ID, bucles, listas por posición y casos por defecto. Estas búsquedas se pueden ejecutar desde la raíz con ripgrep en PowerShell.

```powershell
rg -n 'IdsZonaCampania|EncounterZoneType|zonasCarrusel|ZonasEstado|zonaFase|FASE\s*[<>]' Assets -g '*.cs'
rg -n 'GetZoneTypeById|GenerarZona\(|RestaurarZonaDesdeSave|ObtenerMaterialesCaminosZona|UsaEstiloCaminosPaso' Assets -g '*.cs'
rg -n 'scAtributosZona\.ID|zonaId\s*==|ClimaZonaCatalog|intTipoClima|ZoneToken|PhaseToken' Assets -g '*.cs'
rg -n 'ObligatorioEnZona|ProhibidoEnZona|alturaRelieve|caminoOriginal:|ZonasEstado:' 'Assets/Scenes/ES-Campaña.unity'
```

## Pruebas de aceptación

Para comparar dos versiones anotar región, fase, semilla de relieve, partida o ruta, hora, clima, calidad, cámara, zoom y resolución. Repetir con la misma partida cuando importe el trazado. Las vistas de ensayo aisladas sirven para medir geometría. La aceptación visual se hace en el mapa jugable.

| Prueba | Resultado esperado |
|---|---|
| Entrada y primer cuadro | Sin flashes de la zona anterior, agujeros, objetos suspendidos ni fundido trabado. Sol y música correctos |
| Viaje y escalas | La caravana sigue la curva, las ruedas apoyan, el camino sigue legible en pendiente, ningún adorno intercepta clics |
| Visión y exploración | Antes de revelar no se adivina una ruta por un corredor vacío. Al revelarla se despeja. Revisar pistas, asentamientos, retorno y túneles |
| Peligro regional | Bosque con y sin lluvia, llegada a nodo incendiado, ritual activo e interrumpido, tormenta, falla junto a una ruta nueva y Masacre |
| Cambio de zona | Probar las entradas desde las otras regiones. Ningún residuo de viento, clima, VFX, sol, niebla, música, materiales o controles de la anterior |
| Guardar y cargar | Mismos nodos, camino usado, posición, estado regional, clima, hora y semilla. Sin repetir beneficios, daños ni efectos de entrada |
| Tutorial y progresión | Origen, ruta lineal, controles, introducción, alertas y clima forzado. Ganar una zona, pasar a otra y terminar campaña |
| Lectura y coste | Día, noche y clima de máximo coste. Zoom mínimo y máximo, centro, borde norte, sur y ambos extremos. Comparar bajo y ultra y recorrer niveles intermedios |
| Pantallas y entrada | 16:9, 16:10 y ultrapanorámica. Probar ratón y mando. Usar el campo visual efectivo de [AjusteAspectoPantalla](Assets/Scripts/Visual/AjusteAspectoPantalla.cs) para calcular cobertura |

**Herramientas que ya existen.** En Play, [ValidacionAmbienteBosque](Assets/Editor/ValidacionAmbienteBosque.cs) ofrece `Tools → Campaña → Bosque Ardiente` para reaplicar o capturar. [ValidacionPasoVientoHelado](Assets/Editor/ValidacionPasoVientoHelado.cs) ofrece `Tools → Campaña → Paso Viento Helado` para reaplicar armonía, recrear adornos y capturar. `ClimasPasoVientoHelado.PrepararVistaPrevia` permite comparar presentaciones. Para comprobar el arranque y el guardado, entrar desde campaña y repetir desde una carga. Para Nedukazal comprobar también el fundido de columnas al pasar delante de la cámara.

## Diagnóstico rápido

| Síntoma | Revisar primero |
|---|---|
| Cambié un material y en Play se ve igual | Perfil copiado de otra zona, shader sustituido en ejecución, referencia de escena, recurso cargado por ruta, caché o capa de calidad |
| Árbol en el aire o enterrado | Escala y rotación de los padres, pie visible de la textura, ajuste de `Start`, normal y diferencia entre collider y extensión visible en el primer cuadro |
| Piedra que se dobla con el viento | `_LaminaPaso`, pesos de vértice y triángulos compartidos. Verificar lados y nudo en racha máxima |
| La nieve se ve plana o metálica | Recurso asignado en ejecución, normales, textura de grano, especular, luz y mezcla de tundra o pizarra según pendiente |
| Se perdió la piedra de aldea | Textura del material fuente y comparación de `SourceUsesVillageRoadAlbedo` al cambiar de estado |
| Un camino desaparece o revela demasiado | Coordenadas locales y mundiales, ancho de cinta, máscara de visión, continuación, estado recorrido y momento del recorte |
| Se ve poco bosque o demasiados hitos | Comparar candidatos, instancias realmente creadas y renderers activos. Revisar radio, calidad, aceptación por posición, sectores, reservas y escala antes de aumentar cupos |
| Un foco, una alerta o un beneficio aparece dos veces | Estado restaurado, suscripciones duplicadas, eventos iniciales y corrutinas de la región anterior |
| Cuarta región ausente o sin clima | Tamaño de `ZonasEstado`, selección inicial, casos de generación y carga, tipo especial del catálogo y topes de fase |
| Una columna tapa el convoy o una grieta corta la calzada | `Visibilidad`, `ComprobarRuta`, nueva comprobación de falla y retirada del lote en `AmbienteNedukazal` |

Al aprobar una región nueva, actualizar la comparativa, sus referencias de código y arte, las excepciones de juego, el reparto real y las capturas o mediciones disponibles. Registrar por separado las preferencias de arte, los valores configurados y lo que se comprobó jugando.
