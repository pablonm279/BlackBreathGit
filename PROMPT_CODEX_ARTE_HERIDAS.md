# Prompt para Codex: arte del sistema de Heridas, Camillas y Cicatrices

Leé `AGENTS.md` antes de empezar. Esta tarea es **solo arte**. La mecánica ya está implementada en C# y **no hay que tocar código, reglas, números ni textos**: el código ya busca cada sprite en una ruta fija y, mientras no exista, usa un reemplazo. Alcanza con dejar los PNG en esas rutas, con la importación correcta.

Estilo: el de los íconos de estado de campaña existentes (`Assets/Resources/Imagenes/Estadocamp_*.png`, por ejemplo `Estadocamp_herida.png`, `Estadocamp_enfermo.png` y `camp_maldicion_kaletav.png`). Fantasía oscura, sobria, silueta clara sobre fondo transparente, legible a 30-40 px. Nada de texto dentro de los íconos.

## Contexto (ya hecho, no modificar)

- Al caer en combate, el personaje tira Gravedad y puede quedar con **Herida Leve**, **Herida Grave** o **Moribundo**, o morir. Cada caída le deja además una **Cicatriz**.
- El **Séquito de Curanderos** tiene **camillas**: ahí los Moribundos se estabilizan y las heridas sanan al doble de velocidad.
- Los Curanderos producen **Pociones de Curación** (ya existen) o **Ungüentos Cicatrizantes** (ítem nuevo, quita 1 Cicatriz).
- Los íconos de estado salen en el retrato de la barra de personajes, en el menú de personaje y en la lista de los Curanderos. Al pasar el mouse muestran un tooltip, que ya está hecho.
- Las cicatrices se muestran como **marcas sobre el retrato grande** del menú de personaje: una por cicatriz, hasta 6, y después "+N".

## 1. Íconos de estado (5 PNG)

Ruta: `Assets/Resources/Imagenes/`. 200×200 px, PNG con transparencia. Importación igual que `Estadocamp_herida.png`: Texture Type **Sprite (2D and UI)**, Single, sin mipmaps, Max Size 2048. Copiá su `.meta` como referencia, **pero dejá que Unity genere un GUID nuevo**.

| Archivo | Estado | Idea visual |
|---|---|---|
| `camp_herida_leve.png` | Herida Leve | Venda o corte vendado; rojo moderado; es la versión "liviana" de la familia. |
| `camp_herida_grave.png` | Herida Grave | Misma familia, más seria: vendaje empapado y gotas de sangre; rojo más oscuro e intenso. Tiene que distinguirse de la Leve **de un vistazo**, por forma y no solo por color. |
| `camp_moribundo.png` | Moribundo | Urgencia máxima: calavera tenue o vela casi apagada sobre fondo rojo oscuro. Es el estado más alarmante. |
| `camp_camilla.png` | En camilla | Camilla de lona y madera vista de perfil, con una cruz o un detalle de los Curanderos; tonos neutros o verde apagado. No es un estado negativo: está siendo atendido. |
| `camp_cicatriz.png` | Cicatriz (marca sobre el retrato) | Cicatriz con puntos de sutura, tipo zarpazo. **Va a 34×34 px** sobre el retrato: trazo grueso, alto contraste y borde oscuro para que se lea sobre cualquier retrato. |

Criterio de familia: Leve, Grave y Moribundo forman una escala de gravedad clara (de leve a crítica). Camilla y Cicatriz son de la misma familia visual, pero no son "alarmas".

## 2. Ícono del ítem "Ungüento Cicatrizante"

- Prefab ya creado: `Assets/Scripts/Consumibles/Unguento Cicatrices/Unguento_Cicatrices.prefab` (script `Cons_UnguentoCicatrices`). Hoy usa como provisorio el ícono del Ungüento de Guardia.
- Generá `Assets/Scripts/Consumibles/Unguento Cicatrices/unguento_cicatrices.png` en el estilo de los íconos de ítems de consumibles. Mirá `Poción Curación Menor/pocioncura.jpg` y los de `Consumibles/Generados/`: 1024×1024, ítem centrado.
- Idea: tarro pequeño de barro o latón abierto, con un bálsamo cremoso claro con reflejo nacarado, un paño de lino y una hoja de hierba medicinal. Tiene que diferenciarse del Ungüento de Guardia, que es defensivo.
- Importalo como Sprite y asignalo:
  1. en el campo `imItem` del prefab;
  2. en la entrada `ITEM_SCRIPTS_CONSUMIBLES_UNGUENTO_CICATRICES_UNGUENTO_CICATRICES` de `Assets/Data/ItemDatabase.asset`, campo `icono`.

  Hacelo desde el Editor (inspector o un `MenuItem` de una sola vez), no editando el YAML a mano.

## 3. (Opcional) Camillas en el panel del Séquito de Curanderos

- El panel es `Assets/Scripts/Campania/Sequitos/Sequito002 - Curanderos.prefab`. El texto `txtTratamiento` ahora muestra "Camillas: ocupadas/capacidad" (capacidad de 1 a 4).
- Si querés reforzarlo, se puede hacer un pequeño sprite `Assets/Resources/Imagenes/camp_camilla_slot.png` (camilla vacía y ocupada, 2 variantes o 2 archivos) para una futura fila de camillas. **No lo conectes al código**: dejalo listo y avisá, porque el cableado lo hago yo.

## Criterios de aceptación

- Los 5 PNG de estado existen en `Assets/Resources/Imagenes/` con esos nombres exactos y se importan como Sprite. En juego reemplazan solos al ícono de reemplazo, sin cambios de código.
- Leve, Grave y Moribundo se distinguen entre sí en escala de grises.
- La marca de Cicatriz se lee a 34 px sobre un retrato claro y sobre uno oscuro.
- El Ungüento tiene ícono propio en el prefab y en la ItemDatabase.
- No se modificaron scripts, escenas ni otros prefabs, salvo `imItem` del prefab del Ungüento y `icono` de su entrada en la base de datos.
- `git status --short` muestra solo los PNG nuevos con sus `.meta`, el prefab del Ungüento y `ItemDatabase.asset`.
