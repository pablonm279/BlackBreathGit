# Sistema de Milicia de la caravana

Referencia de la lógica implementada el 2026-12-15. La sección 8 describe las pantallas de reclutamiento, formación y resultados.

## 1. Funcionamiento

- La milicia ya **no** se calcula a partir de los civiles. Se eliminaron `GetMiliciasActual()`, `miliciasMejoras` (campo y save) y toda división por 10.
- Los milicianos son individuales, persistentes y limitados. Cada uno tiene un **id** (`mil-N`, nunca se reutiliza) y un **tipo**: Lancero (prefab `Miliciano1`) o Ballestero (prefab `Miliciano2`). Usan los prefabs, habilidades, estadísticas e IA que ya tenían.
- **Campaña nueva:** 2 lanceros y 1 ballestero, gratis (no descuentan civiles, oro ni esperanza).
- **Reclutamiento:** 1 civil + 20 de oro (15 con Desertores) + 5 de esperanza. Es inmediato y atómico: valida todo y solo después descuenta.
  - El civil pasa a la milicia. No cuenta como "civil perdido" en las estadísticas.
  - La esperanza se descuenta exacta: Consuelo no mitiga este costo.
  - Nunca puede dejar 0 civiles ni 0 de esperanza, que son las condiciones de derrota.
  - No se puede reclutar durante una batalla ni con el menú de batalla abierto (`PuedeReclutarEnContextoActual`).
- **Capacidad (Tiendas):** I=5, II=6, III=7, IV=8, V=9. La capacidad de personajes no cambia: 4 + (nivel − 1). Las dos capacidades son independientes. Mejorar no regala milicianos. **Las Tiendas ya no dan esperanza al descansar.**
- **Defensas:** conserva trampas, barricadas y la reducción de pérdida de séquito. Además da equipo colectivo a la milicia (bonificación total por nivel, no acumulativa):

  | Nivel | Vida máx. | Ataque | Daño |
  |---|---|---|---|
  | I | 0 | 0 | 0 |
  | II | +2 | 0 | 0 |
  | III | +3 | +1 | 0 |
  | IV | +4 | 0 | +5% |
  | V | +4 | +1 | +5% |

  El nivel IV no repite el +1 de Ataque del III, tal como se pidió. Para cambiarlo, editar la tabla en `MiliciaBalance`.
- **Desertores (séquito 6):** el reclutamiento cuesta 15 de oro y la milicia recibe +5 de vida, +1 de ataque y +5% de daño, que se suman a Defensas. Ya no reemplazan a la milicia ni generan unidades. Conservan el +10 de entrenamiento y el −8 de esperanza al unirse.
- **Relatos de Batalla (actividad 4 del Caballero):** mientras al menos un personaje la tenga activa, la milicia combate con +1 de ataque y +1 de defensa (`Unidad.mod_Defensa`). No se acumula con varios Caballeros. Se suma a Defensas y Desertores.
- **Ataque y daño son distintos:** el ataque suma a `Unidad.mod_Ataque` (tirada para impactar; la IA lo lee como modificador porque se aplica después de `Awake`). El daño suma a `Unidad.mod_DanioPorcentaje`.
- Las bonificaciones se aplican **una vez sobre la instancia** al crearla en combate. Los prefabs nunca se modifican y entrar a varias batallas no acumula nada.
- **Comida:** cada miliciano come como un civil (`CampaignManager.ObtenerPoblacionConsumoComida()` = civiles + milicianos). Reclutar no cambia el consumo y una muerte lo reduce. Se usa en:
  - el descanso real y su previsión (`MenuDescanso`);
  - los días de suministros y las alertas (`CampaignManager`);
  - el banquete del Alabardero;
  - el aviso de banter de pocos suministros.

  La recolección y las donaciones siguen usando solo civiles.

## 2. Combate

- **Combates normales:** cada posición (0–3) puede tener un personaje, un miliciano o quedar vacía. Se respeta el límite de participantes del encuentro (`cantidadAliadosComienzo`).
  - Se puede pelear solo con milicianos.
  - Una formación toda vacía no puede comenzar.
  - No hay autorrelleno con milicianos.
  - Un miliciano nunca ocupa dos posiciones.
  - Los milicianos no elegidos no acuden como refuerzo.
- **Defensa de la caravana, batalla final y ritual Kale'Tav:** todo miliciano que no esté en la formación inicial entra en la lista de refuerzos. Cada miliciano es exactamente un refuerzo. Se pueden intercalar con personajes en el orden personalizado (`RefuerzoAliadoCaravanaOrdenItem.idMiliciano`). La frecuencia, los límites y la regla de "campo vacío" son los mismos de siempre. La defensa sigue autocompletando las posiciones vacías **con personajes**, como antes.
- **Tutorial:** no admite milicianos en la formación (`MenuBatallas.PermiteMilicianosEnFormacion`). Ahí se agregan futuros encuentros que exijan personajes concretos.
- **Muerte permanente:** `Unidad.UnidadMuere` avisa a `MilicianoEnCombate.NotificarMuerte`.
  - La baja se registra una sola vez (conjunto de ids) y se aplica al terminar el combate (`AdministradorEscenas.ProcesarFinCombateMilicia`), sea victoria, derrota o retirada.
  - El caído sale del plantel y libera su plaza: sin tiradas, rescate, heridas ni enfermería, y no vuelve a ser civil.
  - Como respaldo, una unidad propia desplegada que termina con vida ≤ 0 también cuenta como baja.
- **Supervivientes:** la vida no se guarda, así que siempre vuelven completos. Los no desplegados quedan igual. Huir por moral no es muerte.
- **Sin experiencia:** los milicianos no reciben experiencia de personaje. `DarExperiencia` solo usa los personajes.
- **Parte postbatalla:** recibe `RegistrarBalanceMiliciaPostbatalla(antes, idsCaidos, después)` y el log de campaña anota los caídos.

### Cómo distinguir milicianos propios de refuerzos externos

Solo los milicianos propios llevan el componente `MilicianoEnCombate`, con su id. La patrulla del **Cuartel de Serria** usa los mismos prefabs pero no lleva el componente:

- no ocupa capacidad ni come;
- no recibe las mejoras de la milicia;
- su muerte no afecta al plantel;
- no se une a la campaña.

```csharp
if (MilicianoEnCombate.EsMilicianoPropio(unidad, out string id)) { /* miliciano propio */ }
```

No identificar milicianos por nombre ni por prefab.

## 3. Estructuras de datos

| Archivo | Contenido |
|---|---|
| `Assets/Scripts/Campania/Milicia/MiliciaBalance.cs` | `TipoMiliciano`, `BonificacionMilicia` y **todos los valores de balance**. |
| `Assets/Scripts/Campania/Milicia/MiliciaCaravana.cs` | Plantel, reclutamiento, capacidad, bonificaciones, formación, refuerzos, bajas, guardado y eventos. Vive en `CampaignManager.Instance.milicia`. También contiene `Miliciano`, `MiliciaSaveData`, `MilicianoSaveData`, `MotivoRechazoReclutamiento`, `CostoReclutamientoMilicia` y `EstadisticasMiliciano`. |
| `Assets/Scripts/Campania/Milicia/MilicianoEnCombate.cs` | Marca de unidad propia en combate y aplicación única de la bonificación. |
| `Assets/Scripts/Campania/MenuBatallas.Milicia.cs` | API de formación mixta para la pantalla de preparación. |

**Guardado:** `CampaignSaveData.milicia` (`MiliciaSaveData`) guarda `inicializada`, `siguienteNumero` y la lista de `{id, tipo}`. Nada derivado se guarda: la capacidad, las bonificaciones y los costos se calculan desde Tiendas, Defensas y séquitos.

- Una partida anterior al sistema llega con `inicializada = false` y recibe los 3 milicianos iniciales **una sola vez**.
- Una partida nueva que se quedó sin milicianos se guarda con `inicializada = true` y lista vacía, así que no se migra.
- Al restaurar se descartan ids duplicados y tipos inválidos.

La formación elegida no se guarda: al cargar con una batalla pendiente se vuelve a elegir, como se hace con la preparación.

## 4. Métodos públicos

`var milicia = CampaignManager.Instance.milicia;`

| Para | Llamar |
|---|---|
| Todos / disponibles | `milicia.ObtenerTodos()`, `milicia.ObtenerDisponibles()` |
| Cantidad total / por tipo | `milicia.Cantidad`, `milicia.ObtenerCantidadPorTipo(TipoMiliciano.Lancero)` |
| Capacidad / plazas libres | `milicia.ObtenerCapacidadMaxima()`, `milicia.ObtenerPlazasLibres()` |
| Costo de reclutamiento | `milicia.ObtenerCostoReclutamiento()` → `.civiles`, `.oro`, `.esperanza` |
| ¿Se puede reclutar? / motivo | `milicia.PuedeReclutar(tipo)`, `milicia.ObtenerMotivoRechazoReclutamiento(tipo)`, `MiliciaCaravana.ObtenerTextoMotivo(motivo)` (4 idiomas) |
| Reclutar | `milicia.Reclutar(tipo, out var motivo)`: devuelve el `Miliciano` o null |
| Bonificación actual / desglose | `milicia.ObtenerBonificacionActual()`, `ObtenerBonificacionDefensas()`, `ObtenerBonificacionDesertores()` |
| Bonificación de un nivel de Defensas | `MiliciaCaravana.ObtenerBonificacionPorNivelDefensas(nivel)` |
| Estadísticas finales por tipo | `milicia.ObtenerEstadisticasFinales(tipo)` (prefab + bonos) |
| Nombre del tipo | `MiliciaCaravana.NombreTipo(tipo)` (4 idiomas) |
| Comida | `milicia.ObtenerConsumoComida()`, `CampaignManager.ObtenerPoblacionConsumoComida()` |
| Población | `CampaignManager.ObtenerCantidadMilicianos()`, `ObtenerPoblacionTotal()` (civiles + milicia), `GetCivilesActual()` (solo civiles) |
| Reservas para refuerzos | `milicia.ObtenerReservasParaRefuerzos()` |
| Bajas (uso interno de combate) | `milicia.RegistrarBaja(id)`, `milicia.ProcesarFinCombate()` |

**Formación, desde la UI de preparación** (`MenuBatallas`, en `CampaignManager.Instance.scMenuBatallas`):

| Para | Llamar |
|---|---|
| ¿Este combate admite milicianos? | `PermiteMilicianosEnFormacion()` |
| Cantidad de posiciones | `ObtenerCantidadPosicionesFormacion()` |
| Contenido de una posición | `ObtenerPersonajeEnPosicion(i)`, `ObtenerMilicianoEnPosicion(i)`, `EsPosicionVacia(i)` |
| Seleccionables | `ObtenerMilicianosSeleccionables()` |
| Seleccionar (alterna) / deseleccionar | `SeleccionarMiliciano(id)`, `DeseleccionarMiliciano(id)` |
| Poner en una posición | `AsignarMilicianoEnPosicion(i, id)` (libera la posición si tenía un personaje) |
| Vaciar / intercambiar | `VaciarPosicionFormacion(i)`, `IntercambiarPosicionesFormacion(a, b)` |
| ¿Puede comenzar? | `PuedeComenzarBatalla()` |
| Lista de reservas y refuerzos en orden | `ObtenerReservasYRefuerzos()` (los ítems con `EsMiliciano` traen `idMiliciano`) |

Los personajes se siguen eligiendo con `Seleccionar(personaje)`; ahora respeta las posiciones ocupadas por milicianos. Al refrescar la lista (`ActualizarLista`) la formación se compacta en orden, igual que antes con los personajes. Para fijar una posición concreta, la UI usa la columna de despliegue, como hoy.

**Despliegue:** los lanceros empiezan en la columna 3 (frente) y los ballesteros en la 1 (retaguardia). Se cambia en `MiliciaBalance.ColumnaLancero` y `ColumnaBallestero`.

**Notificaciones:**
- `MiliciaCaravana.AlCambiar`: cualquier cambio de plantel o formación.
- `MiliciaCaravana.AlReclutar(Miliciano)`.
- `MiliciaCaravana.AlMorir(Miliciano)`: ya quitado del plantel.

Los cambios de Tiendas, Defensas o séquitos no disparan evento: hay que reconsultar al abrir la vista, o llamar `MiliciaCaravana.NotificarCambioGlobal()`. El texto del HUD `valueMilicias` muestra la cantidad actual.

## 5. Valores de balance

Todo vive en `MiliciaBalance`:

- milicianos iniciales;
- capacidad base y por nivel de Tiendas;
- costos de civiles, oro (con y sin Desertores) y esperanza;
- mínimos de civiles y esperanza tras reclutar;
- consumo de comida por miliciano;
- tabla de Defensas por nivel;
- bonificación de Desertores;
- columnas de despliegue;
- Arcas Robadas (base 40, +5 por miliciano; luego se limita a 0–100);
- requisito de la objeción "Desprotegidos" (4).

## 6. Eventos y requisitos

- **Arcas Robadas:** 40% + 5 por miliciano (0→40, 3→55, 5→65, 9→85), con el límite 0–100 existente. El texto de la tirada se actualizó en los 4 idiomas.
- **Objeción "Desprotegidos"** (plaza del asentamiento): **no está implementada.** Cuando se haga, el nuevo requisito es **4 milicianos** (`MiliciaBalance.RequisitoObjecionDesprotegidos`), en lugar del antiguo "25 de milicia".
- No hay otras referencias a la antigua fuerza de milicia en el código.

## 7. Archivos modificados

**Nuevos:**
- `Assets/Scripts/Campania/Milicia/MiliciaBalance.cs`
- `Assets/Scripts/Campania/Milicia/MiliciaCaravana.cs`
- `Assets/Scripts/Campania/Milicia/MilicianoEnCombate.cs`
- `Assets/Scripts/Campania/MenuBatallas.Milicia.cs`
- `SISTEMA_MILICIA.md`

**Editados (solo los bloques necesarios):**

| Archivo | Cambio |
|---|---|
| `CampaignManager.cs` | Campo `milicia`, API de población/comida/UI, guardado y carga, campaña nueva, tooltip de civiles, consumo, `TransformarCivilesEnMilicia`, `CambiarEsperanzaActualFija`. |
| `SaveFileData.cs` | `miliciasMejoras` → `milicia`. |
| `MenuBatallas.cs` | Ítem de refuerzo con `idMiliciano`, conteo y compactación de la formación mixta, validación de inicio, autorrelleno de la defensa, candidatos de refuerzo, texto "Milicianos disponibles". |
| `AdministradorEscenas.cs` | Despliegue desde la formación, refuerzos reales, fin de combate, exclusión de milicianos al procesar refuerzos de personajes. |
| `Unidad.cs` | Una línea en `UnidadMuere`. |
| `MenuDescanso.cs` | Consumo y fin de la esperanza de Tiendas. |
| `MenuCaravana.cs` | Textos de Tiendas y Defensas en 4 idiomas. |
| `SequitoDesertores.cs` | Ficha con los nuevos efectos. |
| `EventosAdmin.cs` | Arcas Robadas. |
| `AlabarderoCampania.cs` | Consumo del banquete. |
| `BanterCampaignDirector.cs` | Aviso de pocos suministros. |

No se tocaron escenas, prefabs, sprites, animaciones ni `TRADU.cs`. Los campos `ContenedorPrefabs.Desertor1/2` siguen existiendo (los usan audio y visuales), pero ya no se instancian como milicia.

## 8. Interfaz de campaña y combate

- **Caravana → Milicia** abre el reclutamiento debajo de Defensas. El contador de civiles de la barra superior abre la misma sección. Los retratos muestran los atributos al pasar el cursor. Cada botón Reclutar incorpora un miliciano del tipo elegido mediante `MiliciaCaravana.Reclutar`. Los costos, los límites y el motivo de bloqueo provienen de la campaña.
- **Mando**. En Caravana, la cruceta hacia arriba abre Milicia. Dentro de la sección, izquierda recluta un lancero y derecha un ballestero.
- **Preparación**. Elegir un miliciano disponible lo incorpora al primer hueco. Con la formación completa, elegir el reemplazo y luego el puesto, o arrastrarlo al puesto. Para retirar, seleccionar dos veces el mismo puesto. Cuando hay varias páginas, el botón Milicia permite saltar a los milicianos disponibles.
- **Refuerzos**. En encuentros con refuerzos, cada miliciano lleva su identificador persistente. Al intercambiar un titular con una reserva, el saliente hereda el lugar del entrante en la cola si es elegible.
- **Resultados**. La pantalla conserva los tipos por identificador antes de procesar las bajas. El saldo confirmado se muestra con un desglose por tipo. Si solo participaron milicianos se muestra el plantel de la caravana por tipo, incluidas las reservas. Saltar o repetir el informe solo controla la presentación.
- La vista se implementa en `GranLibro/LibroCaravana.Milicia.cs`, `MenuBatallas.Formacion.cs` y `MenuBatallas.Postbatalla.cs`, bajo `Assets/Scripts/Campania`.

## 9. Decisiones abiertas

- **Puerto final:** al llegar, la puntuación y la metaprogresión cuentan solo civiles. Reclutar baja esa cifra. Falta decidir si los milicianos supervivientes deben contar como salvados.
- El texto viejo de TRADU "% Chances (40 base + Milicianos)…" quedó sin uso. No se borró porque `TRADU.cs` está protegido.

## 10. Tarea futura de diseño: la milicia en caminos, eventos y decisiones

No implementado. Posibilidades y puntos de integración:

- **Escoltar civiles** en nodos peligrosos: un evento que pida X milicianos, con riesgo de bajas (`MiliciaCaravana.RegistrarBaja` + `ProcesarFinCombate`, o un método de baja fuera de combate).
- **Proteger séquitos:** reducir la pérdida de séquito tras una derrota según la cantidad de milicianos (junto a la tirada de Defensas en `MenuBatallas.EfectosDeBatallaEnCampaña`).
- **Expediciones:** enviar milicianos fuera de la caravana por unas horas (necesitaría un estado "ausente" en `Miliciano`).
- **Reclutamiento de voluntarios:** eventos que den milicianos gratis, respetando la capacidad.
- **Deserciones** con esperanza baja: pérdida de milicianos en el descanso.
- **Sacrificios** durante eventos: entregar un miliciano para salvar civiles o séquitos.
- **Resolución de conflictos:** opciones extra si hay ≥ N milicianos (como Arcas Robadas).
- **Decisiones del asentamiento:** objeción "Desprotegidos" (requisito 4) y otras de la plaza.
- **Esperanza:** ganar o perder esperanza según victorias o caídas de milicianos.
- **Encuentros** que aprovechen milicianos: emboscadas evitadas, centinelas o patrullas.

Punto de enganche común: `CampaignManager.Instance.milicia` (consultas) y el texto de requisito de cada evento en `EventosAdmin`, con la Bitácora si el evento es de nodo.
