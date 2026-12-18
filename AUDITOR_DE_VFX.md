# Auditor VFX de combate

Este flujo se aplica a efectos visuales de habilidades, ataques y reacciones de héroes, enemigos, jefes, aliados y unidades de caravana. También se usa al agregar una unidad. No reemplaza la auditoría de arte de la unidad ni la de interfaz.

## Referencia

Reproducir el fuego sagrado de la Purificadora actual en Unity. Usar su claridad, sincronía y acabado como vara, no copiar su forma ni paleta. Mantener una fantasía sobria y verosímil: el color, brillo y las partículas deben ayudar a leer la acción, no competir con ella.

## Lista de revisión

- [ ] Inventariar los efectos que se disparan realmente, incluyendo cargas alternativas, variantes, impactos, reacciones, área y fallos, si aplican. Identificar efectos compartidos antes de editar.
- [ ] Comparar antes y después al mismo zoom normal de combate. Confirmar que origen, dirección, blanco o casilla, impacto y salida sean legibles.
- [ ] Evaluar la secuencia completa en movimiento: pose, contacto, efecto y reacción. La señal debe coincidir con el gesto y con la resolución de la acción.
- [ ] Controlar saturación, brillo, ocupación de pantalla y persistencia. No ocultar la silueta ni confundir objetivos; conservar la identidad de la habilidad.
- [ ] Mantener daño, lógica, tiempos de juego, sonido, interfaz y animaciones aprobadas. No rehacer efectos que ya cumplen el criterio.
- [ ] Revisar el flujo de tutorial si la modificación alcanza un efecto compartido por sus combates.

## Revisión independiente

Un implementador corrige; el Auditor VFX revisa y no edita. Por cada caso registrar unidad, habilidad o reacción, variante/escena, evidencia y dictamen: **APROBADO** si el movimiento se verifica; **CORREGIR** si hay un defecto concreto; **PENDIENTE** si no hay evidencia suficiente. Volver a revisar cada corrección antes de darla por aprobada. Compilar no equivale a validar el efecto visual.
