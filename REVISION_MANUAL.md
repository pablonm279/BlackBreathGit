# Revisión del Manual

Contrasté cada sección del Manual (campaña y combate) con el código actual.

- **Dónde vive el texto:** en la escena `ES-Campaña.unity`, objetos `ONHandbookCampaña` y `HandbookBatalla`, con un hijo por idioma (ES / EN / PT).
- **Chino:** no tiene hijo propio. Se traduce con TRADU usando el texto en español como clave.

Este archivo tiene tres partes:

1. Lo que el manual dice mal (no coincide con el juego).
2. Mecánicas importantes que no aparecen.
3. Texto nuevo en español, solapa por solapa, listo para pegar.

**Aplicado** en la escena (ES/EN/PT) y en `zh-Hans.json`. El texto final aplicado puede diferir en detalles menores del de abajo.

---

## 1. Lo que no coincide con el juego

### Campaña

| Solapa | El manual dice | El juego hace |
|---|---|---|
| Recursos | Cada Material ocupa 2 de carga | Ocupa **3** (`GetCargaLlevadaActual`) |
| Recursos | Viajar con sobrecarga reduce la velocidad un 30% | Además resta **10 de Esperanza por tramo** |
| Recursos | Abandonar Suministros "baja algo de Esperanza" | Cada vez: −5 Suministros, −1 Esperanza. Materiales: −2 por vez, sin costo |
| Mapa / Descanso | El descanso dura 8 h | 8 h normal, **6 h** con Estado de Alerta, **10 h** con Día Libre |
| Mapa / Descanso | No dice qué pasa con la Esperanza | Con Esperanza < 20 se van Civiles al descansar; con 80 o más donan Oro |
| Aliento Negro | Una derrota contra Corrompidos suma 5 h | Suma **10 h** (`MenuBatallas`) |
| Exploración | La Exploración Pasiva encadena con −30% | Encadena con **−15%** (tope 90%) y solo hasta la Distancia de Visión |
| Exploración | No da la chance base | 75% base; −15% de noche, −10% con niebla, +20% con Estado de Alerta |
| Exploración Activa | Cuesta 5 Civiles, dura 5 h, si falla los Civiles no vuelven | Cuesta **50 de Oro y 5 Civiles** (pide al menos 30 Civiles), dura **3 h** y tiene 80% de éxito. Éxito: vuelven todos. Crítico: además traen recursos. Fallo: mueren 1-3 y −5 Esperanza. Fallo crítico: no vuelve nadie y −7 Esperanza |
| Personajes | Se desbloquean "2 habilidades superiores" | Al nivel 10 se gana **una** de las dos Definitivas de la clase, al azar |

### Combate

| Solapa | El manual dice | El juego hace |
|---|---|---|
| Sistema | Crítico con 20 | Crítico con **19 o 20** (10% base) |
| Sistema | El crítico hace +50% de daño | **No hay +50% base.** `fCritDanio` es 0 en todos los personajes y las habilidades usan los mismos dados. El crítico siempre impacta y aplica el efecto de su tipo de daño; el daño extra solo viene de habilidades o equipo. **Decidir si se corrige el código o el manual.** |
| Sistema | La pifia hace perder "1 Val y PA Extra" | Pierde 1 de Valentía y 1 PA |
| Sistema | Cada ataque baja 1 la Defensa "por el Turno" | Hasta el próximo turno del objetivo, con un máximo de −3 |
| Acciones | El Esfuerzo reduce la Defensa | −2 de Defensa por cada PA prestado, hasta el próximo turno |
| Estados | Ardiendo obliga a gastar PA (−3 acumulaciones por PA) | **Ya no** (ese código está comentado). Hace 2 de daño de fuego por acumulación y pierde 1 acumulación por turno. El daño de hielo lo apaga |
| Estados | Sangrado: −1 de Vida máxima por acumulación | **−2** por acumulación. Curar también elimina acumulaciones |
| Estados | Condenado: al llegar a 0, 15% de la Vida máxima | 10% de la Vida máxima **por cada turno** que estuvo Condenado. Con 10 turnos seguidos Condenado, muere |
| Estados | Congelado / Aturdido (sin detalles) | Congelado: −2 Defensa, +2 Armadura por acumulación; cada golpe que no sea de hielo quita 1 y el fuego lo elimina. Aturdido: −5 Defensa |

**Para decidir:** el único punto donde quizás el que está mal es el código es el **+50% del crítico**. En el resto, el manual quedó viejo.

---

## 2. Mecánicas importantes que no aparecen

Breve, como pediste. Están ordenadas por cuánto afectan a una partida.

- **Heridas y muerte permanente:** si un personaje cae en combate queda Herido (con 5 de Vida). Si vuelve a caer estando Herido, muere. La Herida se cura al recuperar toda la Vida (o pagando a los Curanderos).
- **Corrupción:** si lo derriba un Corrompido, queda Corrupto. Si vuelve a pasar, muere.
- **Niveles:** máximo 13. Cada nivel da puntos para mejorar habilidades; algunos dan además atributo, salvación, +1 PA (niveles 3 y 7) o una habilidad nueva a elegir (3 y 6).
- **Equipo:** armas, armaduras, accesorios, inventario y Herrería. El manual no lo menciona en ningún lado.
- **Mejoras de caravana:** Antorchas, Alforjas, Tiendas, Catalejos, Almacén y Defensas. Hoy solo se dice que los Materiales sirven para "mejoras generales".
- **Tareas Civiles:** se nombran pero no se explican. Son 5: Suministros, Materiales, Feria, Día Libre y Estado de Alerta.
- **Emboscadas al descansar:** el riesgo depende de la tarea, el clima, la noche y la cercanía del Aliento.
- **Día y noche:** la noche va de 21 a 6 h. Baja la exploración y sube el riesgo de emboscada.
- **Tipos de nodo:** combate, evento, Claro, asentamiento, recursos, puesto comercial, viajeros, santuario, ritual, etc. El manual no dice qué ofrece cada uno.
- **Distancia de Visión:** limita hasta dónde llega la exploración.
- **Combate:**
  - Desde la ronda 3 se abren 2 vías de escape en la retaguardia aliada.
  - Hay refuerzos enemigos.
  - Quien embosca actúa primero en la primera ronda.
  - Se puede cambiar de lugar con un aliado moviéndose a su casilla.
  - El barro cuesta +2 PA.
  - Existen Escondido, Reacciones y unidades grandes.
- **Valentía:** el manual no da los umbrales. Son Motivado +3, Eufórico +5, Desmotivado −3 y Desesperanzado −5. Tampoco dice que se empieza en 0.
- **Resistencia Mágica y Resistencia a Estados:** aparecen en el Bestiario, pero no en el manual.
- **Bitácora:** Viaje, Bestiario (con el +10% de daño al completar el estudio) y Obituario.

No todo esto entra en los paneles actuales. Mi sugerencia es sumar al texto de cada solapa lo que entra sin desbordar, y dejar Heridas/Corrupción y Equipo para una solapa nueva si querés.

---

## 3. Texto nuevo (español)

Mantuve:

- La estructura de dos columnas por solapa ("Textoprincipal" y "Textoprincipal (1)").
- El formato `<b>---Título</b>`.
- El tuteo que ya usa el juego.

Traté de no alargar mucho cada bloque, para que siga entrando en el panel; hay que revisarlo en pantalla igual. Lo que cambia es la redacción: frases directas, sin repetir "es importante", con cifras concretas donde antes había vaguedades.

### CAMPAÑA

#### Regiones

**Columna 1**
```
La caravana tiene que atravesar 3 Regiones para llegar al <b>Puerto de Serria</b>.

Al terminar una Región eliges por dónde seguir. Cuando cruzas la tercera, la caravana llega al puerto y todos los Civiles y Personajes que sigan con vida se suman a la ciudad.

<b>---Climas</b>

Cada Región tiene sus propios climas, y algunos solo se ven ahí. El clima cambia cada día al amanecer y afecta la recolección, la exploración, el riesgo de emboscada y algunos combates.
```

**Columna 2**
```
<b>---Enemigos</b>

Cada Región tiene criaturas y facciones propias, que se mezclan con enemigos que aparecen en cualquier lado, como los Bandidos.

<b>---Mecánicas</b>

Cada Región tiene una regla propia que cambia la forma de viajar. En el Bosque Ardiente, por ejemplo, el fuego se va extendiendo por el mapa.

<b>---Presagios</b>

Antes de elegir una Región puedes ver sus Presagios: dos modificadores al azar que la hacen más fácil o más difícil en algo puntual, como los caminos, los recursos o el comercio.
```

#### Mapa

**Columna 1**
```
El Mapa muestra la Región actual: una red de Nodos unidos por caminos. Tu objetivo es llegar al último Nodo.

<b>---Viajar</b>

Cada tramo entre Nodos dura 5 h, y el <b>Aliento Negro</b> avanza lo mismo. El clima y la carga pueden hacerte más lento. La noche dura de 21 a 6 h.

<b>---Fatiga</b>

Cada tramo suma 1 de Fatiga. A partir de Agitados(4), seguir viajando cuesta Esperanza y algunos Bueyes pueden morir. Descansar la devuelve a 0.
```

**Columna 2**
```
<b>---Descanso</b>

Al descansar eliges una <b>Tarea Civil</b>. El descanso dura 8 h (6 con Estado de Alerta y 10 con Día Libre). Quien descansa recupera 4% de su Vida máxima por hora; quien hace otra Actividad, 2%.

Al terminar se consume una ración (1 Suministro por Civil y 2 por Buey) y se resuelven la Tarea Civil, la exploración y un posible evento. El Aliento avanza tantas horas como dure el descanso, o la mitad si estás en un Claro.

Puede haber una emboscada en pleno descanso. El riesgo sube de noche y con el Aliento cerca.
```

#### Civiles

**Columna 1**
```
Tu caravana existe para llevar la mayor cantidad posible de Civiles al <b>Puerto de Serria</b>.

Los que lleguen no se pierden: se quedan en la ciudad y ayudan a las caravanas de tus próximas partidas.

<b>---Suministros</b>

En cada descanso, cada Civil come 1 Suministro y cada Buey, 2. Si no alcanza, pierdes 1 de Esperanza por cada Suministro que falte y muere 1 Civil por cada 20.
```

**Columna 2**
```
<b>---Esperanza</b>

Mide cuánto creen los Civiles que van a llegar con vida. Sube y baja con lo que pasa en el viaje.

Cuanta más Esperanza, más probable es que los eventos salgan bien. Por debajo de 20, algunos Civiles abandonan la caravana al descansar; por encima de 80, donan Oro.

<b>---Séquitos</b>

Grupos de Civiles con un oficio que vas encontrando en el camino. Cuentan para el total que llega al puerto y cada uno aporta algo propio a la caravana.
```

#### Recursos

**Columna 1**
```
<b>---Oro</b>

Sigue siendo la moneda de todos, aun en plena catástrofe. Sirve para comprar y contratar en el camino, y el que no gastes podrás usarlo en el <b>Puerto de Serria</b>.

<b>---Suministros</b>

La comida de la caravana. En cada descanso, cada Civil come 1 y cada Buey, 2.

<b>---Materiales</b>

Se usan para mejorar la caravana y algunos Séquitos.

Suministros y Materiales se consiguen en Nodos de Recursos o con una <b>Tarea Civil</b>.
```

**Columna 2**
```
<b>---Bueyes</b>

Cargan con todo. Cada Buey da 25 de <b>Capacidad de Carga</b>; cada Suministro ocupa 1 y cada Material, 3.

Si llevas más de lo que puedes cargar, viajas un 30% más lento y pierdes 10 de Esperanza por tramo.

Para aligerar puedes tirar Suministros (5 por vez, −1 Esperanza) o Materiales (2 por vez, sin costo).

En un apuro, puedes sacrificar un Buey: da 20 Suministros y cuesta 2 de Esperanza.
```

#### Aliento Negro

**Columna 1**
```
El <b>Aliento Negro</b> se extiende desde la caída del Liche Kadryn y mata o corrompe a todo lo que no logra escapar. Es lo que persigue a la caravana.

<b>---Cómo avanza</b>

•Avanza 1 h por cada hora que pasa.

•Si descansas en un Claro, avanza a la mitad.

•Perder contra Corrompidos lo acerca 10 h.

•Algunos eventos y Nodos lo acercan o lo alejan.

La flecha indica a cuántas horas está.
```

**Columna 2**
```
<b>---Distancia</b>

Mientras más cerca está, peor. Si viajas con distancia de sobra, la caravana se anima y gana Esperanza. Si te alcanza, mueren Civiles y Bueyes, la Esperanza se derrumba y los Corrompidos aparecen más seguido.

<b>---Corrompidos</b>

Criaturas que el Aliento deformó hasta quitarles la voluntad. Pueden aparecer en cualquier combate, pero son más frecuentes y más fuertes cuanto más cerca está el Aliento.
```

#### Personajes

**Columna 1**
```
Gente que también huye del <b>Aliento Negro</b>, pero que sabe pelear y puede defender la caravana.

Sus atributos de combate (Defensa, salvaciones, etc.) se explican en el Manual de Combate.

<b>---Progreso</b>

Cada clase tiene habilidades propias que siempre están activas y 8 Habilidades Comunes. Cada personaje empieza con 2 de ellas al azar.

Al subir de nivel ganas puntos para mejorar habilidades y, en algunos niveles, atributos, salvaciones o PA. En los niveles 3 y 6 eliges una Habilidad Común nueva, y en el 10 aprendes una de las dos Definitivas de su clase.
```

**Columna 2**
```
<b>---Rasgos</b>

Cada personaje tiene rasgos al azar que lo ayudan o lo perjudican, en campaña o en combate.

<b>---Heridas</b>

Si un personaje cae en combate, queda Herido. Si vuelve a caer estando Herido, muere para siempre. La Herida se cura cuando recupera toda su Vida.

<b>---Actividades</b>

Mientras viaja, cada personaje hace una Actividad. Descansar, Entrenar y Guardia las puede hacer cualquiera; además tiene 2 propias de su clase.

Conviene ajustarla: un herido se cura más rápido descansando, y uno en Guardia ayuda si hay riesgo de emboscada.
```

#### Exploración

**Columna 1**
```
La Exploración Pasiva revela qué hay en los <b>Nodos Desconocidos</b> cercanos.

Cada vez que llegas a un Nodo o descansas, se tira una vez por cada Nodo adyacente (75% de base). Si sale bien, el Nodo se revela y se vuelve a tirar desde ahí con 15% menos, así que puedes ver varios Nodos hacia adelante, hasta tu Distancia de Visión.

Si falla, el Nodo queda como <b>Nodo Misterioso</b>: solo sabrás qué es al llegar o con una <b>Exploración Activa</b>.

La noche y la niebla la empeoran; las <b>Actividades</b>, las mejoras de caravana y el Estado de Alerta la mejoran.
```

**Columna 2**
```
<b>---Exploración Activa</b>

Con el <b>Botón Derecho</b> sobre un Nodo desconocido adyacente, mandas exploradores a revelarlo. Cuesta 50 de Oro y 5 Civiles, y necesitas tener al menos 30 Civiles.

La expedición dura 3 h, el Aliento avanza lo mismo y tiene 80% de éxito. Si sale bien, los Civiles vuelven; con suerte, traen recursos. Si sale mal, algunos no vuelven y la Esperanza baja.
```

### COMBATE

#### Conceptos Básicos

**Columna 1**
```
Hay combate cuando la caravana entra a un Nodo de batalla o por algún evento. La escena pasa al Campo de Batalla y no vuelve al mapa hasta que se resuelve.

Ganas si derrotas a todos los enemigos de la grilla derecha antes de que caigan todos tus Personajes.

Si ganas, los que pelearon ganan experiencia, obtienes recursos y sigues viaje. Si pierdes, además de las Heridas pierdes Civiles y recursos. En las emboscadas a la caravana y contra los Jefes, perder termina la partida.
```

**Columna 2**
```
<b>---Estructura</b>

El campo se divide en dos grillas de 3 columnas por 5 filas. En la izquierda están tus Personajes y aliados, junto con obstáculos y casillas peligrosas. En la derecha, los enemigos.

Nadie cruza a la grilla contraria. Todo se juega en cómo te ubicas dentro de la tuya y en dónde quedan los enemigos.

Desde la tercera ronda se abren vías de escape en tu retaguardia, por si necesitas sacar a alguien. Los enemigos, en cambio, pueden recibir refuerzos.
```

#### Estructura del Campo

**Columna 1**
```
Como ya se vio, el campo son dos grillas de 3x5 enfrentadas: la de la caravana a la izquierda y la enemiga a la derecha.

La posición de cada personaje decide a quién puede atacar y quién puede atacarlo. Las habilidades de apoyo también tienen alcance, así que importa dónde está cada aliado.

Los obstáculos sirven de cobertura y algunas casillas cuestan más moverse, como el barro.
```

**Columna 2**
```
<b>---Rango</b>

Las habilidades a distancia alcanzan lo que esté dentro del rango que indica su descripción, contando columnas y filas entre el usuario y el objetivo.

<b>---Cuerpo a Cuerpo</b>

Solo se pueden usar desde la columna de adelante.

Alcanzan al primer enemigo que tengas en frente: en tu misma fila o en las dos de al lado, y solo en la columna más cercana que tenga a alguien. Al de atrás no llegas si hay otro tapándolo; si no hay nadie adelante, sí.
```

#### Turnos & Rondas

**Columna 1**
```
El combate es por turnos: cada unidad actúa cuando le toca y nadie más puede hacerlo mientras tanto, salvo con Reacciones.

<b>---Rondas</b>

Una Ronda termina cuando todas las unidades jugaron su turno. Entonces empieza la siguiente.

<b>---Iniciativa</b>

Al empezar el combate, cada unidad tira 1d20 + Iniciativa. De mayor a menor, ese es el orden en que actúan, y se mantiene todo el combate. En una emboscada, quien embosca juega primero en la primera ronda.
```

**Columna 2**
```
<b>---Efectos</b>

Al empezar su turno, la unidad sufre los Estados que tenga. Si está ardiendo, por ejemplo, recibe el daño en ese momento.

Los Buffs y Debuffs (cambios temporales de atributos) pierden 1 de duración <b>al final</b> del turno de la unidad, y desaparecen al llegar a 0.
```

#### Puntos de Acción

**Columna 1**
```
En su turno, cada unidad tiene <b>Puntos de Acción (PA)</b>. Todo lo que hace cuesta PA; cuando se queda sin, termina su turno.

<b>---Movimiento</b>

Haz click izquierdo en una casilla <b>adyacente</b> para moverte. En cruz cuesta 1 PA; en diagonal, 2. Si la casilla tiene un aliado, intercambian lugares.
```

**Columna 2**
```
<b>---Habilidades</b>

Personajes y enemigos usan habilidades en su turno. Cada una tiene su costo en PA, su efecto, su alcance y su <b>Enfriamiento</b>.

Una habilidad en Enfriamiento no se puede usar hasta que termine. Si tiene 3 turnos, baja 1 por ronda y vuelve a estar lista en 0.

<b>---Esfuerzo</b>

Algunas habilidades te dejan pedir prestados PA del turno siguiente para usarlas aunque no te alcance. Esos PA se descuentan en tu próximo turno y, hasta entonces, tienes −2 de Defensa por cada uno.
```

#### Sistema

**Columna 1**
```
<b>---Ataque contra Defensa</b>
Para atacar se tira 1d20 + Ataque contra la Defensa del objetivo:

•<b>Si el dado sale 1:</b> Pifia. El ataque no hace nada y el atacante pierde 1 de Valentía y 1 PA.
•<b>Si el total es menor a la Defensa:</b> Fallo.
•<b>Si es igual:</b> Roce, hace la mitad del daño.
•<b>Si es mayor:</b> Golpe, efecto completo.
•<b>Si el dado sale 19 o 20:</b> Crítico. Pega siempre y aplica el efecto especial de su tipo de daño.

<b>Cada ataque recibido, pegue o no, baja 1 la Defensa del objetivo hasta su próximo turno (como máximo −3).</b>
```
> Si se decide sumar el +50% de daño al crítico en el código, agregar "y hace un 50% más de daño".

**Columna 2**
```
<b>---Variaciones</b>

Algunas unidades tienen más chances de crítico o de pifia. El Caballero, por ejemplo, tiene "Armadura Limitante": pifia con 1 o 2.

<b>---Tiradas de Salvación (TS)</b>

Muchos efectos negativos solo entran si el objetivo falla una Tirada de Salvación. Tira 1d20 + su TS contra la dificultad de la habilidad: si la iguala o la supera, se libra.

Hay tres: Fortaleza, Reflejos y Mental. Cada una protege contra distintos tipos de efecto.
```

#### Daños

**Columna 1**
```
Si el ataque entra, se tira el daño que indica la habilidad.

<b>---Armadura</b>

El daño físico (Perforante, Cortante y Contundente) se reduce según la Armadura del objetivo. Cada vez que la Armadura frena un golpe, baja 1.

<b>---Resistencias y Debilidades</b>

Cada tipo de daño no físico tiene su propia Resistencia, que reduce ese daño. Si es negativa, es una Debilidad y lo aumenta.
```

**Columna 2**
```
<b>---Críticos según el tipo de daño</b>

•<b>Cortante:</b> deja Sangrado.
•<b>Perforante:</b> ignora la Armadura.
•<b>Contundente:</b> quita 1 PA.

•<b>Fuego:</b> deja Ardiendo.
•<b>Frío:</b> deja Congelado.
•<b>Rayo:</b> deja Aturdido.
•<b>Ácido:</b> baja la Armadura.
•<b>Arcano:</b> baja las Resistencias.
•<b>Necro:</b> puede matar en el acto; cuanto más daño, más chances.
•<b>Divino:</b> puede dejar Condenado.

Los Estados se explican en su propia pestaña.
```

#### Estados

**Columna 1**
```
<b>---Valentía</b>

Los personajes de la caravana empiezan cada combate con 0 de Valentía. Sube cuando la pelea va bien y baja cuando va mal. Con 3 quedan Motivados y con 5, Eufóricos; con −3, Desmotivados y con −5, Desesperanzados.

Algunas habilidades además la gastan.

<b>---Estados</b>  (<b>X</b> = acumulaciones)

•<b>Ardiendo:</b> al empezar su turno recibe 2 de daño de fuego por <b>X</b> y pierde 1 <b>X</b>. El daño de hielo lo apaga.

•<b>Congelado:</b> al empezar su turno pierde 1 PA por <b>X</b> y baja 1 <b>X</b>. Tiene −2 Defensa y +2 Armadura por <b>X</b>. Los golpes que no son de hielo le quitan 1 <b>X</b>; el fuego, todo.

•<b>Aturdido:</b> pierde el turno y baja 1 <b>X</b>. Mientras dure, −5 Defensa.
```

**Columna 2**
```
•<b>Condenado:</b> cada <b>X</b> es un turno de cuenta regresiva. Al llegar a 0, recibe daño verdadero igual al 10% de su Vida máxima por cada turno que estuvo Condenado. Si pasa 10 turnos seguidos Condenado, muere.

•<b>Sangrado:</b> al empezar su turno pierde 2 de Vida máxima por <b>X</b> y baja 1 <b>X</b>. Cada <b>X</b> le quita 2 a cualquier curación, y curarse también elimina acumulaciones.

•<b>Veneno:</b> al empezar su turno recibe 1 de daño por <b>X</b> y tira Fortaleza contra 7 + <b>X</b>. Si la pasa, se cura del todo; si falla, suma 1 <b>X</b>.

Hay otros Estados más simples; los explica la interfaz de combate al pasar el mouse.
```

---

## Cómo aplicarlo

Pegar el español en la escena es directo, pero rompe dos cosas si no se hacen en el mismo paso:

1. **Inglés y portugués:** son textos aparte (hijos 2 y 3 de cada solapa). Si solo cambia el español, esos dos quedan con la información vieja.
2. **Chino:** se traduce buscando el texto español viejo como clave en TRADU / `zh-Hans.json`. Al cambiar el español, el chino deja de encontrar su traducción.

Propuesta: aplicar el español, escribir EN y PT nuevos en sus hijos, y agregar las claves ZH nuevas. Por la regla de `TRADU`, antes te paso las claves y las traducciones para aprobar. Después se revisa en pantalla que cada bloque entre en su panel.
