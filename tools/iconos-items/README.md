# Iconos de equipo y botica

Los cinco PNG base son hojas 4 × 4 con transparencia. Arte original de fantasía generado para este proyecto con OpenAI ImageGen en diciembre de 2026: recortes, proporción de la daga, alfa, encuadre y composición preparados por código para Unity. No se generan imágenes durante el juego.

Para regenerar las texturas con el editor en reposo: Tools → Items → Regenerar pliegos ilustrados por rareza. Mantener los .meta de las planchas: tamaño 2048, NPOT sin escalar, no legibles, mipmaps. Las fuentes quedan fuera de Assets; el juego carga solo las planchas utilizadas. El antiguo generador queda en Legacy para las referencias de respaldo.

Cada documento fuente tiene dieciséis piezas. En el atlas final las columnas 0–7 corresponden a las ocho primeras y otras ocho debajo. En cada grupo se preparan seis renglones: común, infrecuente, raro, épico, legendario y artefacto, en ese orden. La silueta y su iluminación no cambian. El nivel real elige el fondo, el canto metálico y los rombos. El texto de rareza en la ficha sigue siendo el identificador accesible.

IconografiaEquipo.IndiceBase asigna armas y armaduras por la clase del objeto, y accesorios/consumibles por ID de catálogo con respaldo por nombre de prefab. Al agregar otra pieza, registrar su ID y nombre original juntos. No usar nombres traducidos. Item.imItem conserva la referencia histórica del prefab para que el guardado y las herramientas de edición no cambien de identidad. En las vistas usar Item.IconoVisible.
