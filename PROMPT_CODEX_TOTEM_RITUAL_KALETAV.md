# Prompt para Codex: arte del Tótem Ritual Kale'Tav (Paso Vientohelado)

Antes de empezar, leé `AGENTS.md` y **completo** `ACTUALIZACION_VISUAL_UNIDADES.md`. Esta tarea es **solo de arte e integración visual**. La mecánica ya está hecha en C#: no cambies reglas, números, IA ni el flujo de batalla. Mantené UTF-8 y textos en ES/EN/PT/ZH. No toques `Assets/TRADU.cs`. El tutorial no se ve afectado: el tótem solo aparece en combates de ritual de la zona ID 2.

## Qué es la unidad (ya implementado)

- Prefab: `Assets/Resources/KaleTav/Totem Ritual Kale'Tav.prefab`. Se carga por ruta (`KaleTavTotemRitual.RutaPrefabTotem`), así que **no lo muevas ni lo renombres**.
- Código: `Assets/Prefabs/Prefabs NPC/ZONA - Paso Viento Helado/Kale'Tav/Totem Ritual/`
  - `TotemRitualKaleTav.cs`: la unidad. Guarda `etapaRitual` (0..6).
  - `IAProgresoRitual.cs`: su única habilidad ("Progreso Ritual I..VI"). Usa `fuerzaPoseAtaque = true`, así que muestra la pose de ataque.
  - `IASanarTotemBruja.cs`: habilidad que reciben las Brujas en el ritual para curar al tótem.
  - `TotemRitualVfx.cs`: VFX procedural **provisorio** (runa en el suelo, brasas, columna de luz y latido que crecen con la etapa; pulso al subir de etapa; impacto arcano; curación; derrumbe).
  - `KaleTavTotemRitual.cs`: estado del combate y huida de los Kale'Tav al caer el tótem.
- Unidad **inmóvil** (`esInmobil = 1`): no camina ni hace dash. Aparece en la última columna enemiga (X = 1, filas 2 a 4).
- Hoy usa como **placeholder** los sprites y el retrato de la Efigie Animada (`Kale'Tav/Efigie Animada/`). Hay que reemplazarlos y **no** modificar los PNG de la Efigie.

## Concepto visual

Un tótem tribal Kale'Tav de madera oscura y hueso, clavado en la nieve del paso de montaña. Tiene alrededor de 1,3 veces la altura de un guerrero. Lleva tallados rostros superpuestos con las bocas abiertas, como si cantaran. Va atado con cuero y tendones, con cráneos pequeños de animales, plumas negras de cuervo y jirones de tela roja. En la base tiene ofrendas, velas de sebo y piedras pintadas con runas. Las runas talladas en el tronco tienen pigmento rojo seco y son las que se encienden con el ritual.

Paleta: madera casi negra, hueso marfil sucio, rojo sangre (`#B3122E`) y brasa (`#FF6A3D`) para las runas. Mantené el estilo ilustrado, oscuro y sobrio de los Kale'Tav (Bruja, Guerrero, Efigie). Tiene que leerse como un **objeto ritual**, no como una criatura: sin ojos que brillen todo el tiempo ni extremidades.

## Assets a generar

Guardá las fuentes y el prompt que realmente enviaste fuera de `Assets`, por ejemplo en `output/totem-ritual-kaletav/`. Pedí transparencia real, sin suelo, sombra, texto ni contorno blanco. Seguí la sección 4 del procedimiento para limpiar los bordes.

1. **Idle / reposo** (`poseIdle`): el tótem apagado, con las runas opacas.
2. **Atento / turno activo**: el mismo encuadre con las runas apenas encendidas y un hilo de humo en la cima. Tiene que diferenciarse del idle sin cambiar la silueta.
3. **Canalizar (pose de ataque)**: la usa "Progreso Ritual". Las bocas talladas brillan, salen brasas de la cima y la tela roja se agita. Si el motor ilustrado lo requiere, prepará `anticipacion` e `impacto` (sección 3). Si no, alcanza con una pose de ataque.
4. **Retrato** (`uRetrato`): un primer plano de los rostros tallados, en el mismo formato que los otros retratos Kale'Tav.
5. **Opcional: capa de runas por etapa**. Es un sprite aparte, solo con el brillo de las runas sobre fondo transparente y alineado píxel a píxel con el idle, para superponerlo con alfa creciente según `etapaRitual / 6`. Si lo hacés, enganchalo en `TotemRitualVfx` (método `FijarEtapa` y `Update`, usando la intensidad que ya calcula). Conservá la runa del suelo y las brasas. Bajá su intensidad solo si con la capa nueva queda recargado.
6. **Opcional: ícono para los buffs "Ritual I" a "Ritual VI"**. Son los buffs que el tótem se pone a sí mismo y se llaman `TotemRitualKaleTav.NombreBuffEtapa(n)`. Puede ser un solo ícono con el número romano superpuesto por código, si `UIEstadoCuadro` lo permite. Si ya existe el mapeo de íconos por `buffNombre` del prompt de rituales (`PROMPT_CODEX_RITUALES_KALETAV.md`), reutilizalo.

No hagas sprites de caminata, de daño ni de muerte. El derrumbe ya tiene un VFX propio (`TotemRitualVfx.Derrumbe`).

## Integración

- Importá los sprites con los ajustes de la sección 6 del procedimiento. Los sprites base (idle, atento, ataque y retrato) van en `Assets/Prefabs/Prefabs NPC/ZONA - Paso Viento Helado/Kale'Tav/Totem Ritual/`. Si usás el motor ilustrado, los tres frames van en `Assets/Resources/AnimacionesIlustradas/TotemRitualKaleTav/` con su `PerfilAnimacionIlustrada`.
- En el prefab, reasigná `UnidadPoseController` (idle, activo/atento, ataque y movimiento: para movimiento usá el mismo idle, porque no se mueve) y `Unidad.uRetrato`. **No cambies** las stats (50 HP, 2 de armadura, 1 AP, `esInmobil`), los tags (`Constructo`) ni los componentes `IAUnidad` e `IAProgresoRitual`.
- Calibrá la escala del `Image` para que el tótem se vea **más alto** que un Guerrero Kale'Tav sin salirse de su casilla. Mantené los pies apoyados en la casilla.
- Como es inmóvil, `UnidadIdleMotion` y `CampoVivoBatalla` ya lo excluyen del balanceo. No le agregues respiración. Como mucho, un latido de brillo en las runas.

## Validación

1. En Play, forzá un combate de ritual en el Paso Vientohelado (nodo de ritual, `tipoNodo 15`). El tótem tiene que aparecer en la retaguardia enemiga.
2. Revisá el tótem en las etapas 0, 3 y 6. El brillo tiene que crecer de forma legible y la etapa 6 tiene que verse claramente "completa".
3. Revisá la pose de canalizar al usar "Progreso Ritual", la curación de la Bruja ("Sanar Tótem") y el derrumbe al destruirlo.
4. Comprobá que no haya halos ni bordes claros sobre fondos oscuros y claros, y que la Efigie Animada siga usando sus sprites originales.
