# Facción "Espectros de Escarcha" (Paso Viento Helado)

Estado: código, textos (TRADU) y reglas de aparición implementados y compilando. Pendiente: arte (GPT), prefabs, VFX y activar la facción en el pool de la escena.

## 1. Reglas de aparición

- Zona: Paso Viento Helado, combates Normal (Élite queda para cuando haya T3+).
- Probabilidad de que la facción sea la elegida al generar el encuentro:
  - Clima Nieve: 15%.
  - Clima Tormenta de Nieve (clima 10): 40%.
  - Otros climas: 8% (constantes en `EscarchaUtil`).
- Si la tirada falla, se elige entre las demás facciones como hoy (uniforme). Implica tocar `EncounterGenerator.TryGenerateEncounter` (hoy es selección uniforme) y leer el clima de la campaña.
- Picos de Escarcha al inicio de CUALQUIER combate del Paso con esos climas (no solo los de esta facción):
  - Nieve: 2 a 3 picos. Tormenta: 4 a 6 picos.
  - Casillas libres al azar de ambos lados (las unidades ya están colocadas). No se generan en tutorial ni en el jefe Gulek-Gul.

## 2. Obstáculo: Picos de Escarcha

- Vida 10, Dureza 0, destruible por cualquiera, sin duración (persisten hasta destruirse o absorberse).
- Reacción: cuando reciben daño de un ataque melee, el atacante sufre 1d8 de frío (sin salvación). Vale para héroes y enemigos. Los atacantes a distancia no la activan.
- No bloquea a unidades etéreas (regla existente de espectros).
- Son el combustible del Grito de Escarcha (ver abajo).
- Descripción: "Agujas de hielo negro que brotan del suelo. Cortan a quien las golpe de cerca."

## 3. Suspiro de Escarcha (Tier 1)

- Vida 18 · Defensa 13 · Ataque +4 · Etéreo · Origen mágico.
- Inmune a frío · Res. Fuego -5.
- Salvaciones: Reflejos +3, Fortaleza 0, Mental +2 (criterio: ágil, frágil de cuerpo).
- Ataque "Roce Gélido": melee, 1d6+1 de frío, crítico en 19-20 (mayor probabilidad). Sin efecto de estado.
- Pasiva "Último Suspiro": al morir deja Picos de Escarcha en su casilla y en las casillas adyacentes de su columna (arriba y abajo), solo si están libres.
- Descripción: "El último aliento de quien murió de frío en el Paso, atrapado en el viento. Casi no tiene cuerpo, pero su roce quema como hielo. Al deshacerse deja el suelo sembrado de agujas."
- Pensado así: matarlo cuerpo a cuerpo castiga, hay que usar distancia o aceptar el pico. Y alimenta al T2.

## 4. Grito de Escarcha (Tier 2)

- Vida 36 · Defensa 15 · Ataque +6 · Etéreo · Origen mágico.
- Inmune a frío · Res. Fuego -5.
- Salvaciones: Reflejos +4, Fortaleza +2, Mental +4.
- Ataque normal "Aullido Gélido": melee, 1d8+2 de frío.
- Ataque especial "Abrazo del Invierno" (enfriamiento 3; arranca con enfriamiento al azar de 1 a 3):
  - Melee, 1d8+2 de frío.
  - El objetivo tira Fortaleza CD 14. Si falla: Congelado con 2 stacks (más severo que la congelación común, que da 1).
  - Si el ataque impacta (sea cual sea la salvación): crea Trampas de Hielo en las casillas libres adyacentes al objetivo (máximo 4, ortogonales primero). Duración 3 rondas. Quien entre y falle Reflejos CD 13 recibe 1d10 de frío. Las unidades inmunes a trampas o a frío las ignoran.
- Pasiva "Devorar Escarcha": al empezar su turno absorbe todos los Picos de Escarcha adyacentes (tope 3 por turno):
  - Se cura 5% de su vida máxima por pico.
  - Gana un buff por pico: +1d6 de daño de frío por 2 turnos. Los buffs de distintos picos se acumulan; no se refrescan, cada uno caduca por su cuenta.
- Descripción: "Un lamento que se volvió hambre. Se alimenta del hielo que otros dejaron y lo devuelve como un abrazo que no suelta. Donde pisa, el suelo se vuelve una trampa."
- Pensado así: en Tormenta (4 a 6 picos al inicio) puede crecer mucho; el tope de 3 por turno evita que se dispare. Destruir los picos antes o mantenerlo lejos de ellos es la contramedida.

## 5. Notas de integración (para Claude, luego)

- Tag de combate para `TagsCombate.Todos`: "Etereo" ya existe como odio de rasgo ("Etéreos"); confirmar si hay tag propio. Agregar "Escarcha" si se quiere un tag de facción.
- Facción nueva "Espectros de Escarcha" en el pool Normal de Paso Viento Helado (la escena `ES-Campaña` está serializada; preferir cambio por código + prefabs nuevos).
- Bestiario/Bitácora: fichas con rasgo etéreo + inmunidad frío. Hay que avisar ficha de Obituario (homenaje/odio de facción "Espectros de Escarcha"), texto de llegada no aplica (no es evento de nodo).
- TRADU.cs queda intacto hasta que apruebes:
  - "Suspiro de Escarcha" -> EN "Frost Sigh" · PT-BR "Suspiro de Geada"
  - "Grito de Escarcha" -> EN "Frost Cry" · PT-BR "Grito de Geada"
  - "Picos de Escarcha" -> EN "Frost Spikes" · PT-BR "Espinhos de Geada"
  - "Abrazo del Invierno" -> EN "Winter's Embrace" · PT-BR "Abraço do Inverno"
  - "Espectros de Escarcha" -> EN "Frost Specters" · PT-BR "Espectros de Geada"
- Protección del tutorial: el tutorial no pasa por el Paso ni por climas; no debería afectarse. Verificar al integrar que el generador no cambie el flujo cuando el clima no es Nieve/Tormenta.

## 6. Prompts para GPT (arte)

Adjuntar como referencia de estilo y escala: sprites de la Efigie Animada y del Faagdan (y su retrato). Pedir cada asset por separado.

### Bloque de estilo (se repite en cada prompt)

> Ilustración 2D de fantasía oscura, estilo pintado a mano con contornos suaves y paleta fría y apagada (azules grisáceos, blanco azulado, negro azulado). Mismo nivel de detalle, grosor de línea y saturación que las imágenes de referencia adjuntas. Fondo transparente real (canal alfa), sin suelo, sin sombra proyectada, sin texto, sin cuadrícula, sin contorno blanco, sin efectos de brillo o partículas pegados a la figura. Cuerpo completo, sin recortar extremos. Misma orientación que las referencias.

### Prompt A: Suspiro de Escarcha

> Crea el sprite de un espectro menor llamado "Suspiro de Escarcha": un fantasma de aliento congelado, el último aliento de alguien muerto de frío en un paso de montaña. Silueta alargada y humanoide a medias, torso y cabeza definidos pero la parte inferior se deshace en una cola de bruma y cristales de hielo flotantes. Rostro hundido, con ojos vacíos celeste pálido y la boca abierta en un suspiro. Cuerpo translúcido azul grisáceo con venas de escarcha, brazos delgados terminados en dedos de hielo afilados. Tamaño pequeño (un poco más bajo que un humano), aspecto frágil y rápido. Entrega 6 poses separadas con el mismo diseño y proporciones: 1) reposo flotando, 2) atento/en guardia (más erguido, cabeza alzada), 3) moviéndose (cuerpo inclinado, la cola de bruma arrastrada hacia atrás), 4) anticipación de ataque (brazo atrás, cuerpo recogido), 5) impacto de ataque (brazo extendido con el roce gélido), 6) retrato de busto para la ficha, mirando de frente. [Insertar bloque de estilo]

### Prompt B: Grito de Escarcha

> Crea el sprite de una versión mayor y más amenazante del mismo tipo de espectro, llamada "Grito de Escarcha": el lamento de una víctima del Paso hecho criatura. Mismo lenguaje visual que el Suspiro de Escarcha pero más grande (altura aproximada de un humano alto), más masivo, con hombros anchos de hielo, una corona irregular de cristales en la cabeza y varias púas de escarcha emergiendo de la espalda y los antebrazos. Boca enorme abierta en un grito silencioso, ojos celeste intenso, cuerpo azul grisáceo translúcido con vetas blancas y la parte inferior disuelta en bruma helada y esquirlas flotantes. Entrega 7 poses separadas, mismo diseño y proporciones: 1) reposo, 2) atento/en guardia, 3) moviéndose, 4) anticipación de ataque normal, 5) impacto de ataque normal, 6) habilidad "Abrazo del Invierno" (se abalanza con los brazos abiertos, a punto de envolver al objetivo, mostrando hambre), 7) retrato de busto de frente. [Insertar bloque de estilo]

### Prompt C: Picos de Escarcha (obstáculo)

> Crea 3 variantes del obstáculo "Picos de Escarcha": un racimo de agujas de hielo negro-azulado que brota del suelo, con puntas muy afiladas y cristalinas, bordes con escarcha blanca y algo de brillo interno celeste tenue. Variante 1: racimo mediano de 4 a 5 picos, tamaño base. Variante 2: racimo más alto y estrecho de 3 picos. Variante 3: racimo más bajo y ancho de 6 picos. Cada una debe caber en una casilla cuadrada (aprox. mismo ancho que la base de un enemigo pequeño), vista de tres cuartos como las referencias, con la base sobre una pequeña costra de hielo recortada (sin suelo completo). Añade además una 4.ª imagen: el mismo racimo de la variante 1 dañado (picos rotos, grietas, esquirlas cerca de la base) para el estado con poca vida. [Insertar bloque de estilo]

### Prompt D (opcional): Trampa de Hielo

> Crea un decal plano visto desde arriba en perspectiva de tres cuartos, para una casilla cuadrada: una placa de hielo fino y quebradizo con grietas en estrella y pequeños cristales de escarcha en el centro, con borde irregular. Sutil, para ver el terreno detrás. Debe leerse como "no pises aquí" sin ser un símbolo. [Insertar bloque de estilo, sin brillos]

## 7. Después de recibir las imágenes

Seguir [ACTUALIZACION_VISUAL_UNIDADES.md](ACTUALIZACION_VISUAL_UNIDADES.md) para el procesado (alfa, bordes, escala), crear prefabs, IA de habilidades, pasiva de picos, trampas, spawn por clima, probabilidad por facción, VFX, Bestiario y textos.

## 8. Implementado (código)

Carpeta `Assets/Prefabs/Prefabs NPC/ZONA - Paso Viento Helado/Espectros de Escarcha/`: `EscarchaUtil`, `PicoEscarcha`, `TrampaHieloEscarcha`, `IAMeleeEscarcha` (base), `IARoceGelido`, `IAAullidoGelido`, `IAAbrazoInvierno`, `EnemigoSuspiroEscarcha`, `ReaccionUltimoSuspiro`, `EnemigoGritoEscarcha`.

- Aparición por clima: `EncounterGenerator.ElegirFaccion` (id de facción `Espectros de Escarcha`).
- Picos iniciales: `AdministradorEscenas.GenerarPicosEscarchaPorClima`.
- Bestiario: categoría `Escarcha` (carpeta del prefab debe llamarse `Espectros de Escarcha`) y habilidades en `BestiarioHabilidades` (ids de prefab `Suspiro de Escarcha`, `Grito de Escarcha`).
- TRADU: EN y PT-BR de nombres, habilidades, buff y descripciones. Chino cae a inglés.

## 9. Pendiente al recibir el arte

1. Prefabs: `Suspiro de Escarcha` y `Grito de Escarcha` en la carpeta anterior (Etéreo, tag `Etereo`, ResHielo inmune, ResFuego -5, stats de la sección 3 y 4, componentes de arriba, `ReaccionUltimoSuspiro` en el Suspiro).
2. Prefab del obstáculo en `Assets/Resources/Escarcha/PicosEscarcha.prefab` (componente `PicoEscarcha`) y modelo de trampa `Resources/Escarcha/TrampaHielo.prefab`. Sin ellos el código no falla: no hay picos ni modelo de trampa.
3. Agregar la facción `Espectros de Escarcha` (id exacto) a los pools del Paso en `ES-Campaña` (Normal), tiers 1 y 2.
4. VFX (Roce, Aullido, Abrazo, absorción, aparición de picos y trampas).
5. Regenerar el catálogo del Bestiario (`BestiarioCatalogoGenerador`).
