# Black Breath · Eventos de campaña

Guía para agregar o modificar eventos de nodo y descanso. Aplicarla por **opción**, porque un mismo evento puede combinar una tirada, una decisión directa y una alternativa que solo aparece si faltan héroes.

## Qué debe ver el jugador

| Situación | Comportamiento |
| --- | --- |
| La caravana toma una decisión sin tirar | Mostrar una frase breve que cuente qué pasó, las consecuencias reales y **Continuar**. |
| La opción requiere una tirada | Mostrar la probabilidad antes de elegir. Al resolver, revelar la tirada, el éxito o fallo y sus efectos una sola vez. |
| El evento solo informa de algo que ya pasó | Mantener una sola lectura con **Continuar**. Evitar una segunda pantalla repetida. |
| Un héroe puede resolver el problema | Permitir cambiarlo desde el retrato si hay otro candidato sano. Actualizar la prueba antes de confirmar. |
| El suceso le ocurre a alguien concreto | Mantener a esa persona. El retrato conserva su ficha, sin selector. |
| Aparece el nombre de un estado de la caravana | Subrayarlo en la opción, el relato o el resultado. Al pasar el puntero, mostrar **Estado de la caravana**, el nombre y el efecto. |

## 1. Registrar el evento y preparar las opciones

Los archivos de campaña indicados aquí están en [Assets/Scripts/Campania](Assets/Scripts/Campania/). `EventosAdmin.cs` y `EventosCampaniaNuevos.cs` forman la misma clase parcial.

1. En [CatalogoEventosCampania.cs](Assets/Scripts/Campania/CatalogoEventosCampania.cs), reservar un ID único en `IdsEventoCampania` y registrar el origen, resultado, zonas y condiciones de aparición. Para costos mínimos, revisar `CumpleDisponibilidadEventoNuevo`. Conservar los IDs existentes.
2. Si el origen es `TipoOrigenEventoCampania.Nodo`, agregar una oración propia en [BitacoraLlegadaEventos.cs](Assets/Scripts/Campania/Bitacora/BitacoraLlegadaEventos.cs). Se escribe al llegar, antes de decidir. Debe describir el encuentro sin anticipar el desenlace.
3. En [EventosCampaniaNuevos.cs](Assets/Scripts/Campania/EventosCampaniaNuevos.cs), preparar título, relato, retratos, opciones y consecuencias en `PrepararEventoNuevo`. Usar `L(es, en, pt, zh)` para las cuatro versiones, también en desenlaces, ayudas y alternativas. La preparación puede repetirse al cambiar de héroe. Reservar los costos, recompensas y tiradas para la resolución.
4. Si las consecuencias se muestran en dos bloques, escribirlos en orden A/B y revisar `EsEventoNuevoConOpcionesEnOrden` y `TieneConsecuenciasEnOrdenDeOpciones`. `MostrarPanelEventos` separa los bloques por líneas en blanco. Verificar qué queda en el relato y qué aparece en cada botón.
5. Resolver ambas ramas en `ResolverEventoNuevo(bool opcionA)`. En eventos anteriores, revisar también `ElegirOpcionA` y `ElegirOpcionB` de [EventosAdmin.cs](Assets/Scripts/Campania/EventosAdmin.cs). Cada efecto se aplica una sola vez.

## 2. Escribir y mostrar el desenlace

**Sin tirada.** Agregar el caso en `Desenlace(bool primera)` según el ID y la opción. `true` corresponde a A y `false` a B. Usar `_` únicamente si la misma frase describe ambas ramas. Cubrir también las salidas por falta de oro, de voluntarios o de un segundo héroe. La frase genérica de reserva no sustituye una línea propia.

Ejemplo de **Bueyes enfermos** al elegir revisar el ganado

> Los cuidadores separaron al buey enfermo.
>
> −1 Buey · +5 h de Aliento Negro

La primera línea cuenta lo ocurrido. Los valores de la segunda los calcula el juego. Evitar repetir el botón, prometer cantidades aleatorias o presentar una consecuencia futura como si ya hubiera sucedido.

- [PanelEventosCampania.cs](Assets/Scripts/Campania/PanelEventosCampania.cs) llama a `RegistrarSituacion()` antes de ejecutar la opción. `Desenlace` compara oro, materiales, suministros, civiles, bueyes, esperanza, fatiga, horas de Aliento Negro y acumulaciones de estados antes y después. Así se reflejan los límites de recursos y la cancelación entre estados opuestos.
- Si hay efectos fuera de esa lista, describirlos explícitamente con los datos de la resolución. Ejemplos existentes son la duración de la enfermedad en el evento 5, la moral del perdedor de la riña en el 9 y la experiencia y moral del 208. Para exploración, atajos o reclutamiento, contar lo que efectivamente cambia.
- Aplicar **todos** los cambios antes de `CerrarTrasTirada()`. Aunque conserve ese nombre, gestiona también las decisiones directas. En `ResolverEventoNuevo` se llama al final del método. Cerrar el objeto directamente omite el resultado. Si solo queda un botón por una condición, revisar `EsDecision` para distinguirlo de un aviso.
- Si al continuar debe abrirse un combate u otra ventana, guardar esa apertura en `despuesDelEvento`. `FinalizarDecision()` cierra el panel y ejecuta la continuación una sola vez. Ver **Civiles en apuros** (206). Preservar los flujos especiales de Claro, Recursos y tutorial.

**Con tirada.** Preparar la prueba con `AgregarDescripcionTiradaD20` o `AgregarDescripcionTiradaPorcentual`. Resolver con `RegistrarTiradaD20` o `RegistrarTiradaPorcentual` y conservar la revelación del panel. Comprobar que coincidan participante, modificador, dificultad, umbral y sentido de éxito. Si la única tirada está en B, revisar la asignación de `pruebas` en `PanelEventosCampania.Mostrar`, como en **Fiebre en los carros** (21). La alternativa sin tirada lleva su propio desenlace.

## 3. Decidir si se puede cambiar al participante

Preguntarse si otro héroe podría hacerse cargo sin cambiar lo ocurrido. Guiar un cruce, convencer a desertores o salir de caza son tareas delegables. Contraer una enfermedad, participar en una riña u ofrecer una bolsa de oro son hechos ligados a sus protagonistas. Una tirada basada en la esperanza o la milicia tampoco requiere elegir héroe.

- Para una tarea delegable, incluir el ID en `PuedeDelegar` de `EventosAdmin.cs`. Usar `PrepararParticipanteNuevo(elegido)` o respetar `elegido ?? SortearSano()`. El criterio de `Disponible` exige un personaje existente, vivo, sin condición de moribundo, herida ni enfermedad. Aplicarlo al sorteo inicial, al menú y al confirmar.
- Con dos participantes, excluir al otro de `Candidatos` y conservarlo al cambiar de héroe. Con un solo candidato, ocultar **Cambiar**. Sin candidatos, explicar la situación y dejar una salida válida. El flujo actual presupone que A requiere al héroe y B es la alternativa cuando no hay voluntarios. Si se invierte el orden, adaptar también las validaciones y la presentación.
- El retrato lleva un indicador discreto **Cambiar** y conserva la ficha al pasar el puntero. El selector muestra retrato, nombre, clase y probabilidad. **Volver** restaura la vista y su barra de desplazamiento sin gastar recursos ni resolver el evento.
- `CambiarParticipante` llama a `PrepararVista` para actualizar relato, retrato, nombre, bonificación y probabilidad. Evitar volver a llamar a `EmpezarEvento`, que registra la llegada. En D20, `ProbabilidadCon` usa el modificador de la prueba. El porcentaje personal actual usa `ProbabilidadCaza` (205). Si se agrega otra fórmula, compartirla entre selector, vista previa y resolución.

## 4. Mostrar estados de la caravana

1. Otorgar el estado mediante `OtorgarEstadoCaravana` y el valor correspondiente de [TipoEstadoCaravana](Assets/Scripts/Campania/EstadosCaravana.cs). Verificar las acumulaciones, la duración y la interacción con su opuesto.
2. Incluir el ID en `MencionaEstados` de `EventosAdmin.cs`, incluso si el estado solo aparece en un éxito, fallo o aviso sin elección.
3. Usar los nombres traducidos de [ManagerListaEstadosCaravana.cs](Assets/ManagerListaEstadosCaravana.cs). Los ocho estados de referencia son Inspiración, Presteza, Compromiso, Vigilante, Acobardados, Aletargados, Desmotivación y Descuidados.
4. `Parrafo` llama a `EnlazarEstados` para subrayar el nombre con un enlace TMP. `EnlacesEstadoEvento` comprueba el puntero sobre la palabra. `Consultar` muestra una ayuda discreta en la columna opuesta con `NombreTraducido` y `DescripcionTraducida`, compartidos con el HUD. Si el relato usa una variante de género o traducción, verificar que el enlace la reconozca. Evitar duplicar en la ayuda los valores de balance.

## 5. Comprobaciones antes de entregar

- [ ] Compilar y revisar cada opción en ES, EN, PT y ZH. Probar éxito, fallo, alternativa directa y cualquier opción condicionada. Comparar el resultado con el cambio real y comprobar que **Continuar** no repita efectos.
- [ ] Probar sin candidatos, con uno, con varios y con dos participantes si corresponde. Verificar exclusiones, cambio de probabilidades, vuelta al menú y que la tirada afecte al héroe elegido. Comprobar también un evento de protagonista fijo.
- [ ] Revisar subrayado y ayuda en previsión y resultado. Mover el puntero dentro y fuera del nombre. Comprobar que la ayuda no tape la opción, bloquee el clic ni quede abierta al cambiar de vista.
- [ ] Comprobar textos largos, desplazamiento, ficha del retrato, mouse y mando. Verificar una sola llegada en la bitácora, continuidad del tutorial y apertura de la siguiente pantalla cuando corresponda.
- [ ] Para la revisión visual seguir [AUDITOR_DE_INTERFAZ.md](AUDITOR_DE_INTERFAZ.md) con `auditor_interfaz` y Unity MCP, sin controlar el escritorio ni interrumpir una partida ajena. Si falta evidencia, indicar qué quedó **PENDIENTE**. La compilación y la revisión del código no acreditan la interacción en Unity.
