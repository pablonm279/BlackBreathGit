# Prompt para Codex: capa visual de los Rituales Kale'Tav (Paso Vientohelado)

Leé `AGENTS.md` antes de empezar. Esta tarea es **solo visual/UI**. La mecánica ya está implementada en C# y no hay que cambiar reglas, números ni flujo. Respetá el estilo del proyecto: oscuro, pagano y sobrio. Los efectos tienen que ser **sutiles** en los niveles bajos y crecer con la Fuerza. Mantené UTF-8 y los textos en ES/EN/PT/ZH. No toques el tutorial: los rituales solo existen en la zona ID 2.

## Contexto de la mecánica (ya hecha, no modificar)

Todo vive en `Assets/Scripts/Campania/KaleTavRituales.cs`.

- **Fuerza Kale'Tav** (`KaleTavRituales.FuerzaActual`, guardada en `AtributosZona.PasoVientoHelado_FuerzaKaleTav`). Sube 1 por cada ritual completado y también con algunos eventos.
- **Buff de Fuerza**: en batalla, cada unidad con tag `Kale'Tav` recibe un único buff no acumulable llamado `KaleTavRituales.BuffFuerzaNombre` ("Fuerza Kale'Tav"). Por cada punto da +10% daño, +10% HP máx, +1 TS Mental, +1 TS Fortaleza y -3 Resistencia Divina.
- **Maldición Kale'Tav**: cada vez que sube la Fuerza, la caravana tira TS Mental contra CD 10 + 2×Fuerza. Los que fallan quedan con `Personaje.Camp_MalditoKaleTav = true`. Efectos: -15% de curación en campaña, y en batalla -1 Defensa y -1 a todas las TS. En batalla esto se aplica como el debuff `KaleTavRituales.BuffMaldicionNombre` ("Maldición Kale'Tav"). La maldición se limpia al interrumpir un ritual o al cambiar de zona. Las Purificadoras son inmunes.
- **Nodos de ritual**: aparecen a 1-3 nodos por delante (`tipoNodo = 15`, `Nodo.nodoRitual = true`). Si la caravana los deja 2 columnas atrás, se completan.
- **Helper visual**: `KaleTavRituales.IntensidadVisual(fuerza)` devuelve un valor de 0 a 1 (fuerza 6 o más = 1). Usalo para escalar **todos** los efectos.

### Ganchos (eventos estáticos) para engancharte

```csharp
KaleTavRituales.AlCambiarFuerza        // Action<int anterior, int nueva>
KaleTavRituales.AlAparecerRitual       // Action<Nodo>
KaleTavRituales.AlCompletarRitual      // Action<Nodo>  (se dispara antes de subir la Fuerza)
KaleTavRituales.AlInterrumpirRitual    // Action<Nodo>
KaleTavRituales.AlMaldecirPersonajes   // Action<List<Personaje>>
KaleTavRituales.AlLimpiarMaldiciones   // Action
```

Suscribite en `OnEnable` y desuscribite en `OnDisable`. Al cargar una partida no se dispara ningún evento, así que cada visual tiene que leer el estado actual al inicializarse (Fuerza, `nodoRitual` de cada nodo y `Camp_MalditoKaleTav` de cada personaje).

## 1. Ícono propio del buff "Fuerza Kale'Tav" y del debuff "Maldición Kale'Tav" (batalla)

- Hoy los buffs usan el ícono genérico `Imagenes/Estado_buff` / `Estado_debuff` (`UIEstadoCuadro.RepresentarBuff`). Agregá un mapeo por `buffNombre` a íconos propios para estos dos:
  - **Fuerza Kale'Tav**: emblema tribal rojo y negro, que transmita poder ritual.
  - **Maldición Kale'Tav**: la misma familia visual, pero leída como nociva (marca pagana sobre una silueta, rojo apagado y negro).
- Generá los PNG en el estilo de los otros `Estado_*` y ponelos en `Assets/Resources/Imagenes/`.
- El tooltip ya muestra la descripción y los valores (`GenerarDescripcionBuff`). Verificá que se lean bien `HP Máximo %` y `Resistencia Divina` negativa.

## 2. Aura en batalla según la Fuerza (Kale'Tav y malditos)

- Toda unidad que tenga el buff "Fuerza Kale'Tav" lleva un aura de partículas **rojas y negras** muy leve: brasas y humo oscuro que suben despacio desde los pies. Es el "gráfico" del buff.
- La intensidad depende de `IntensidadVisual(FuerzaActual)`. Con Fuerza 1 casi no se nota. A medida que sube, aumentan la cantidad de partículas, el brillo, el tamaño y un leve pulso rojo.
- Los **personajes malditos** (con el debuff "Maldición Kale'Tav") llevan **la misma aura** con la misma escala de intensidad. Para ellos tiene que leerse como algo nocivo, por ejemplo con partículas que caen o se pegan al cuerpo en vez de subir, o con un tinte más apagado.
- Usá el kit de VFX existente (ver la memoria del proyecto "VFX de habilidades": criterio sutil). Cuidá el rendimiento: un solo sistema por unidad, pocas partículas, y que se destruya con la unidad o cuando se le quite el buff (`Buff.goVFX` sirve para esto).

## 3. Widget de Fuerza Kale'Tav en el HUD de campaña

- El texto de la mecánica de zona (`ZonaMecanicaTextos.ObtenerDescripcion`, en `PrePartidaManager.cs`) ya está actualizado. Hoy aparece en el panel expandido que se ve bajo el título "FROZENWIND PASSAGE".
- Cuando ese panel **no** está expandido, mostrá debajo del título un widget compacto: una pequeña placa tribal con una **barra roja** que se llena y se vuelve más intensa (saturación, brillo, brasas) a medida que sube la Fuerza. Que se vea intimidante y ritual. Puede llevar marcas o tambores a los lados y el número de Fuerza.
- Al hacer **hover** sobre el widget se muestra el tooltip con la descripción completa (el mismo texto, en `CampaignManager` caso `n == 8`).
- Cuando sube la Fuerza (`AlCambiarFuerza`), la barra sube con animación y un pulso rojo. Solo existe en la zona ID 2.

## 4. Nodos de ritual mucho más amenazantes

- Nodo tipo 15 / `nodoRitual` (ver `Nodo.ActivarRitual`, `Nodo.cs` alrededor de `ActivarNodoVisual(15, ...)` y el hijo "nodoritual"): agregá un aura roja pulsante, un círculo rúnico en el suelo y brasas.
- Cuando aparece (`AlAparecerRitual`) tiene que **llamar la atención**: un destello o pulso rojo y una onda. Ya existe el resaltado temporal `TipoHighlightNodoCampania.Ritual`; reforzalo.
- **Importante**: el VFX del ritual tiene que verse **aunque el nodo no esté explorado o revelado**, para que el jugador pueda anticiparlo. Revisá que ningún ocultamiento de nodos o niebla de exploración lo esconda.

## 5. VFX pagano al completarse un ritual

- Con `AlCompletarRitual(nodo)` reproducí un estallido pagano: llamarada roja y negra hacia arriba, runas que se apagan y humo. Tiene que verse **aunque el nodo esté fuera de cámara**: por ejemplo, un pulso rojo en el borde de pantalla o en el widget, además del efecto en el nodo.
- El log ya escribe el mensaje. Sincronizá la subida de la barra del widget con este momento.

## 6. El paso se corrompe: círculos rituales en el mapa

- Hay adornos de símbolo pagano o círculo en el Paso: `Assets/Resources/ObjetosMapa/PasoHelado_simbolopagano.prefab` y `pasohelado_matring.mat`. Confirmá cuáles son los círculos rituales. Mejoralos para que sean más notorios: brillo rojo tenue y brasas.
- Al subir la Fuerza, que aparezcan **pocos pero más notorios** círculos extra en el mapa: por ejemplo 1 o 2 por punto de Fuerza, con tope. Cada uno más fuerte que el anterior, para que se sienta que el paso se va corrompiendo. Tienen que reconstruirse al cargar una partida según la Fuerza actual. Ubicalos sin pisar nodos ni caminos (mirá `MapDecorator` y la exclusión de decoración).

## 7. La llama de la torre de la aldea tribal

- En `Assets/Resources/ObjetosMapa/PasoVientoHelado - AldeaTribal.prefab`, la torre más alta tiene una llama arriba. Hacé que con la Fuerza se vuelva **más roja, más alta, más densa y más intensa**, bien pagana. Escalá con `IntensidadVisual` y animá el cambio en `AlCambiarFuerza`.

## 8. Ícono del estado de campaña "Maldición Kale'Tav"

- `UIEstadoPersonajeCamp` ya tiene `TipoEstadoCampania.MalditoKaleTav` y el campo `spriteMalditoKaleTav`. Si ese campo está vacío, carga `Resources/Imagenes/camp_maldicion_kaletav` y, si tampoco existe, usa el de Baja Moral.
- Creá ese PNG con el mismo estilo que los otros íconos de estados de campaña, con arte pagano. Puede compartir lenguaje visual con el ícono del debuff de batalla.
- Opcional: cuando se dispara `AlMaldecirPersonajes`, un destello rojo sobre los retratos de los afectados.

## Criterios de aceptación

- Con Fuerza 0 no se ve nada de esto, salvo los nodos de ritual activos y el widget vacío.
- Con Fuerza 1 todo es muy leve. Con Fuerza 5 o más, todo es claramente intenso, sin tapar la lectura de la batalla ni del mapa.
- Guardar y cargar reconstruye todos los visuales según el estado.
- Fuera del Paso Vientohelado no aparece nada.
- Sin errores en consola y sin cambios en la lógica de `KaleTavRituales`.
- Tutorial intacto.
