# Simulador de balance

Motor de batallas aparte del juego (C# puro, sin escena) que corre miles de peleas por segundo para medir el balance de unidades y habilidades. Vive en `Assets/Editor/SimuladorBalance/` (solo Editor, no entra en el build).

## Uso (Tools > Simulador de balance)

1. **Exportar datos**: Play en `ES-Campaña`, en el mapa, sin batalla abierta. En la ventana, "Exportar desde el juego". Arma cada clase en los niveles pedidos (con todas sus habilidades al nivel elegido, varias muestras porque la creación tira atributos al azar) y lee los enemigos del Estudio más los prefabs de unidades NPC fuera de ese catálogo. Incluye héroes, milicia, desertores, invocaciones aliadas y variantes de jefe (no incluye las rocas, proyectiles ni trampas como combatientes). Volvé a exportar si aparece la advertencia «Catálogo anterior». Escribe `SimuladorBalance/datos_simulador.json` (carpeta del proyecto, fuera de Assets). Después se puede salir de Play: el simulador no necesita Play.
2. **Cobertura**: qué habilidades están modeladas, cuáles cambiaron desde que se modelaron y cuáles faltan.
3. **Simular**: héroes, aliados y enemigos por ID o nombre. Los IDs de milicianos, desertores y Manifestación Arcana van en «Equipo (héroes y aliados)»; «Ver ids de unidades» lista cada bando por separado. En el texto, `x3` repite (`Clase1_N3 x2, Clase3_N3` contra `RufianConMazo x2, RufianBallesta`). Reporte: % de victoria, rondas, vida perdida, caídos, daño por unidad y por habilidad. Cada simulación agrega una línea a `SimuladorBalance/resultados.csv`.
   Opciones: clima, noche/subterráneo, inicio (emboscadas), Esperanza y tier del Aliento Negro (estas dos solo afectan a la Purificadora).
4. **Barrido de enemigos**: los mismos héroes contra N copias de cada enemigo; compara cada uno con la media de su tier (sirve para ver qué enemigo pega más de lo que su costo dice).

## Cómo se mantiene al día con el juego

- **Cambian números** (vida, defensa, dados, costos, cooldowns, campos de habilidades): solo re-exportar. El simulador lee los valores del export, no los tiene copiados.
- **Cambia la lógica de una habilidad**: cada modelo guarda la huella (hash) del script con el que se escribió. Si el script cambia, la cobertura la marca **desactualizada**. Una habilidad nueva aparece como **sin modelo** (no se usa en la simulación y el barrido marca a esa unidad con ⚠).
- **Cambian reglas generales** (`Unidad`, `BattleManager`, `IAUnidad`, `Habilidad`, `IAHabilidad`, `Estados`, `Buff`...): la cobertura muestra "Núcleo de reglas: CAMBIÓ" con qué parte revisar.
- Para ponerlo al día: pedirle a Claude "actualizá el simulador" con el reporte de cobertura. Lee los scripts marcados, ajusta los modelos (`Habilidades/*.cs` o `Nucleo/*.cs`) y les pone la huella nueva.

## Qué está modelado hoy

- Reglas: tiradas (pifia/fallo/roce/golpe/crítico, distintas para héroes e IA), daño por tipo, armadura y su desgaste, resistencias en %, etéreo, barrera, escudado, estados (ardiendo, congelado, aturdido, sangrado, veneno, ácido, inmóvil, silencio, invulnerable...), PA y esfuerzo, iniciativa, Descansado, Valentía y Valentía Global, Buena/Mala Suerte, grilla 3x5 con alcance melee extendido, refuerzos enemigos.
- IA enemiga como `IAUnidad` (prioridades, 1 PA de tolerancia, movimiento). Los héroes juegan con una IA simple que elige la acción de más valor esperado: no es un jugador experto, así que comparar entre sí sirve más que el % absoluto.
- Trampas en casillas (las de héroes y enemigos: abrojos, humo, residuos arcanos, Zona de Control, trampas improvisadas, Mirada de Masacre, Enredadera Espinosa, Primer Golpe, Masa Contaminada...), movimiento forzado (empujar, jalar al frente), vuelo y derribo.
- Clases: las 7 completas (Caballero, Explorador, Purificadora, Acechador, Canalizador, Duelista, Alabardero) con habilidades, reacciones y pasivas de clase, más las pasivas de ítems que solo cambian stats.
- Enemigos: ~31 ataques simples y ~59 habilidades especiales (buffs propios, curas, gritos y zonas, trampas, ataques con estados, Pústula que explota, Raíz que se entierra, Martillo del Gulek-Gul, Aliento y Picado del Draco...).

## Usos y límites

Usá el simulador rápido para comparar condiciones iguales o detectar grupos que merecen revisión. No tomes sus porcentajes como dificultad absoluta del juego. Para validar una interacción en el combate real, reproducila en Estudio de Batalla con la misma composición y el mismo despliegue; el autopiloto del Estudio usa botones y código de batalla reales, no sustituye las decisiones del jugador. Los dos motores no tienen por qué producir la misma secuencia de dados con la misma semilla.

## Límites conocidos

- Unidades grandes (2x2) ocupan una casilla. No hay distribución de rocas, barro ni clima por casilla del combate real. Pilares de Luz agrega un obstáculo temporal en la grilla del simulador; su colocación por la IA es aproximada.
- Sin consumibles, sin Escapar, sin efectos especiales de ítems que no sean stats.
- Hay invocaciones modeladas (Manifestación Arcana, Llamada Espectral, Raíz Maldita, Proliferar y refuerzos Zarkil). El despliegue y sus refuerzos no reproducen todas las reglas del juego.
- Simplificaciones: Paso al Costado no cambia de casilla; Coordinar adelanta el turno del aliado; la Raíz enterrada sigue en su casilla (invulnerable); la Pústula avanza 1 casilla por PA y no deja masas al avanzar. Abrazo del Invierno no pone las trampas de hielo; Garra del Aullido no suma Escarcha Devorada.
- Descarga Desintegradora pide 2 de energía en todos los niveles; el juego lo exige al tocar el botón (`BotonHabilidad`).
- "+% daño crítico" (`mod_CriticoDañoBonus`) = `Stat.CritDanioPct`, multiplica el daño de los críticos. Falta modelar Regocijo Asesino (Guerrero Kale'Tav).

## Para Claude (al actualizar)

- Núcleo en `Nucleo/` (namespace `SimBalance`, usings dentro del namespace para no chocar con tipos globales del juego). Un modelo por habilidad con `[ModeloDe("ClaseDelJuego", Hash = "...")]`; pasivas de la subclase de Unidad con `[PasivaDeClase(id, Script = "ClaseX", Hash = "...")]`; scripts del núcleo en `SimReglas.Archivos`.
- Ganchos útiles en `SimHabilidad`: AlHacerDanio, AlRecibirDanio, ModificarDanioEntrante, AlSerFalladoMelee/Distancia, AlMorirUnidad, AlMorirPropio, AlIniciar/TerminarTurnoDuenio, AlMoverseVoluntario. `SimBuff` tiene AlIniciarTurno/AlTerminarTurno. Los buffs del juego son acumulables por defecto (`esStackeable = true`); en `SimBuff` el defecto es no acumulable, así que poner `Stackeable = true` cuando el script no lo apaga.
- Hash = MD5 de los bytes del .cs, 12 primeros hex (`SimExportador.HashArchivo`).
- Fuera de Unity se prueba con la CLI de `/mnt/project-files/simulador/` (dotnet 8): `simbal --datos datos.json --cobertura`, `--heroes ... --enemigos ... --n 2000 --log`, `--barrido`.
