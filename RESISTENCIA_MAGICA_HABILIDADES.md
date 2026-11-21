# Resistencia Mágica: habilidades a clasificar

Lista de todas las habilidades hostiles del proyecto (personajes y enemigos/IA) para decidir cuáles llevan `origenMagico = true`.
El tipo de daño **no** define el origen mágico: la columna "Sugerencia" es solo una pista por nombre y tipo de daño. Marcá la última columna.

- Habilidades hostiles listadas: **119** (46 de personajes, 73 de IA).
- No hostiles (buffs, curas, movimiento; la RM no les aplica): 55. Sin dato de `esHostil` en el código (revisar a mano): 21.
- Tipos de daño según `Unidad.RecibirDanio`: 1 Cortante, 2 Perforante, 3 Contundente, 4 Fuego, 5 Hielo, 6 Rayo, 7 Ácido, 8 Arcano, 9 Necrótico, 10 Verdadero, 11 Divino.
- Dónde se marca: las de personajes con `origenMagico = true;` en el `Awake` de la clase; las de IA en el Inspector del prefab (o también en el `Awake`).
- Sugerencia: **Probable** = daño arcano/necrótico/divino, habilidad de Canalizador o nombre de conjuro; **Dudosa** = elemental o sin daño directo; **No (física)** = daño físico sin pista mágica.


## Personajes

### Acechador

| Habilidad | Clase (script) | Daño | Alcance | Sugerencia | ¿Mágica? |
|---|---|---|---|---|---|
| Arrojar Abrojos | `ArrojarAbrojos` | ? | Distancia | Dudosa | [ ] |
| Asesinar | `Asesinar` | Cortante | Distancia | No (física) | [ ] |
| Corte de Espada Corta | `AtaqueEspadaCorta` | Perforante | Melee | No (física) | [ ] |
| Corte Incapacitante | `CorteIncapacitante` | Perforante | Melee | No (física) | [ ] |
| Disparo Envenenado | `DisparoEnvenenado` | Perforante | Distancia | No (física) | [ ] |
| Distraer | `Distraer` | — | Distancia | Dudosa | [ ] |
| Tiro Ballesta de Mano | `TiroBallestaDeMano` | Perforante | Distancia | No (física) | [ ] |

### Acechador (arma exclusiva)

| Habilidad | Clase (script) | Daño | Alcance | Sugerencia | ¿Mágica? |
|---|---|---|---|---|---|
| Corte de Espada Corta Arcana | `AtaqueEspadaCortaArcana` | Perforante | Melee | Probable | [ ] |
| Corte de Espada Corta Consumevida | `AtaqueEspadaCortaConsumevida` | Perforante | Melee | No (física) | [ ] |
| Corte de Espada Corta Filonegro | `AtaqueEspadaCortaFilonegro` | Perforante | Melee | No (física) | [ ] |

### Caballero

| Habilidad | Clase (script) | Daño | Alcance | Sugerencia | ¿Mágica? |
|---|---|---|---|---|---|
| Corte Horizontal | `CorteHorizontal` | Perforante | Melee | No (física) | [ ] |
| Corte Vertical | `Cortevertical` | Cortante | Melee | No (física) | [ ] |
| Partir | `Partir` | Perforante | Melee | No (física) | [ ] |
| Sigues Tú | `SiguesTu` | ? | Distancia | Dudosa | [ ] |

### Caballero (arma exclusiva)

| Habilidad | Clase (script) | Daño | Alcance | Sugerencia | ¿Mágica? |
|---|---|---|---|---|---|
| Corte Vertical Congelado | `CorteVerticalCongelado` | Perforante | Melee | No (física) | [ ] |
| Corte Vertical Sagrado | `CorteVerticalSagrado` | Perforante | Melee | Probable | [ ] |
| Corte Vertical Sediento | `CorteVerticalSediento` | Perforante | Melee | No (física) | [ ] |

### Canalizador

| Habilidad | Clase (script) | Daño | Alcance | Sugerencia | ¿Mágica? |
|---|---|---|---|---|---|
| Descarga Arcana | `DescargaArcana` | Arcano | Distancia | Probable | [ ] |
| Descarga De Poder | `DescargaDePoder` | Arcano | Distancia | Probable | [ ] |
| Descarga Desintegradora | `DescargaDesintegradora` | Arcano | Distancia | Probable | [ ] |
| Hoja de Energía | `HojaDeEnergia` | Verdadero | Melee | Probable | [ ] |
| Sifón Arcano | `SifonArcano` | ? | Distancia | Probable | [ ] |

### Comunes

| Habilidad | Clase (script) | Daño | Alcance | Sugerencia | ¿Mágica? |
|---|---|---|---|---|---|
| Ataque Básico I | `AtaqueBasico` | Perforante | Melee | No (física) | [ ] |
| Bola de Fuego | `BoladeFuego` | Fuego | ? | Probable | [ ] |

### Duelista

| Habilidad | Clase (script) | Daño | Alcance | Sugerencia | ¿Mágica? |
|---|---|---|---|---|---|
| A Fondo | `AFondo` | Perforante | Melee | No (física) | [ ] |
| Carga de Estoque | `CargaDeEstoque` | Perforante | Melee | No (física) | [ ] |
| Estocada | `Estocada` | Perforante | Melee | No (física) | [ ] |
| Punta Hiriente | `PuntaHiriente` | Perforante | Melee | No (física) | [ ] |

### Duelista (arma exclusiva)

| Habilidad | Clase (script) | Daño | Alcance | Sugerencia | ¿Mágica? |
|---|---|---|---|---|---|
| EstocadaAstral | `EstocadaAstral` | Perforante | Melee | No (física) | [ ] |
| EstocadaPrimerSangre | `EstocadaPrimerSangre` | Perforante | Melee | No (física) | [ ] |
| EstocadaRosaNegra | `EstocadaRosaNegra` | Perforante | Melee | No (física) | [ ] |

### Explorador

| Habilidad | Clase (script) | Daño | Alcance | Sugerencia | ¿Mágica? |
|---|---|---|---|---|---|
| Corte Daga | `CorteDaga` | Perforante | Melee | No (física) | [ ] |
| Marcar Presa | `MarcarPresa` | ? | Distancia | Dudosa | [ ] |
| Ráfaga | `Rafaga` | Cortante | Distancia | No (física) | [ ] |
| Tiro con Arco | `TiroconArco` | Perforante | Distancia | No (física) | [ ] |
| Tiro Potente | `DisparoPotente` | Perforante | Distancia | No (física) | [ ] |
| Vigilancia | `Vigilancia` | Cortante | Distancia | No (física) | [ ] |

### Explorador (arma exclusiva)

| Habilidad | Clase (script) | Daño | Alcance | Sugerencia | ¿Mágica? |
|---|---|---|---|---|---|
| Tiro con Arco Acido | `TiroconArcoAcido` | Perforante | Distancia | No (física) | [ ] |
| Tiro con Arco Potente | `TiroconArcoPotente` | Cortante | Distancia | No (física) | [ ] |
| Tiro con Arco Ralentizante | `TiroconArcoRalentizante` | Cortante | Distancia | No (física) | [ ] |

### Purificadora

| Habilidad | Clase (script) | Daño | Alcance | Sugerencia | ¿Mágica? |
|---|---|---|---|---|---|
| Castigar a los Malvados | `CastigaraLosMalvados` | ? | Distancia | Dudosa | [ ] |
| Golpe de Bastón | `GolpeBaston` | Contundente | Melee | No (física) | [ ] |
| Llama Divina | `LlamaDivina` | Divino | Distancia | Probable | [ ] |
| Luz Cegadora | `LuzCegadora` | Divino | Distancia | Probable | [ ] |
| Purificación | `Purificacion` | Divino | Distancia | Probable | [ ] |

### Purificadora (arma exclusiva)

| Habilidad | Clase (script) | Daño | Alcance | Sugerencia | ¿Mágica? |
|---|---|---|---|---|---|
| Llama Sacra | `AtaqueBaculoLlamaSacra` | Contundente | Melee | Probable | [ ] |


## Enemigos / aliados IA

### ALIADOS/Aliado - Desertor 1

| Habilidad | Clase (script) | Daño | Alcance | Sugerencia | ¿Mágica? |
|---|---|---|---|---|---|
| Ataque de Espada | `GolpeDesertor` | Perforante | Melee | No (física) | [ ] |

### ALIADOS/Aliado - Desertor 2

| Habilidad | Clase (script) | Daño | Alcance | Sugerencia | ¿Mágica? |
|---|---|---|---|---|---|
| Tiro de Arco | `AtaqueArcoDesertor` | Perforante | Distancia | No (física) | [ ] |

### ALIADOS/Aliado - Manifestación Arcana

| Habilidad | Clase (script) | Daño | Alcance | Sugerencia | ¿Mágica? |
|---|---|---|---|---|---|
| Descarga Arcana | `Manifestacion_Descargaarcana` | Arcano | Distancia | Probable | [ ] |
| Golpe Manifestacion | `GolpeManifestacion` | Arcano | Melee | Probable | [ ] |

### ALIADOS/Aliado - Miliciano 1

| Habilidad | Clase (script) | Daño | Alcance | Sugerencia | ¿Mágica? |
|---|---|---|---|---|---|
| Ataque de Lanza | `GolpeMiliciano1` | Cortante | Melee | No (física) | [ ] |

### ALIADOS/Aliado - Miliciano 2

| Habilidad | Clase (script) | Daño | Alcance | Sugerencia | ¿Mágica? |
|---|---|---|---|---|---|
| Tiro de Ballesta | `BallestaMiliciano` | Perforante | Distancia | No (física) | [ ] |

### BANDIDOS/Ladrón

| Habilidad | Clase (script) | Daño | Alcance | Sugerencia | ¿Mágica? |
|---|---|---|---|---|---|
| Espada Corta Ladrón | `EspadaCortaLadron` | Perforante | Melee | No (física) | [ ] |

### BANDIDOS/PerroAdiestrado

| Habilidad | Clase (script) | Daño | Alcance | Sugerencia | ¿Mágica? |
|---|---|---|---|---|---|
| Mordida Perro Adiestrado | `IAMordidaPerroAdiestrado` | Cortante | Melee | No (física) | [ ] |

### BANDIDOS/Rufián Espadachín

| Habilidad | Clase (script) | Daño | Alcance | Sugerencia | ¿Mágica? |
|---|---|---|---|---|---|
| Daga Rasante | `IALanzamientoDagaRufian` | ? | Distancia | Dudosa | [ ] |
| Tajo de Espada Larga | `IAEspadaLargaRufian` | ? | Melee | Dudosa | [ ] |

### BANDIDOS/Rufián con Ballesta

| Habilidad | Clase (script) | Daño | Alcance | Sugerencia | ¿Mágica? |
|---|---|---|---|---|---|
| Empujón Rufián | `IAEmpujonRufian` | Contundente | Melee | No (física) | [ ] |
| Tiro de Ballesta | `IABallestaRufian` | Perforante | Distancia | No (física) | [ ] |

### BANDIDOS/Rufián con Mazo

| Habilidad | Clase (script) | Daño | Alcance | Sugerencia | ¿Mágica? |
|---|---|---|---|---|---|
| Mazo Rufián | `IAGolpeMazoRufian` | Contundente | Melee | No (física) | [ ] |

### CORROMPIDOS/Alimaña Corrompida

| Habilidad | Clase (script) | Daño | Alcance | Sugerencia | ¿Mágica? |
|---|---|---|---|---|---|
| Arrojar Corrosión | `IAAlimaniaAcido` | Ácido | Distancia | Dudosa | [ ] |

### CORROMPIDOS/Devorador Corrompido

| Habilidad | Clase (script) | Daño | Alcance | Sugerencia | ¿Mágica? |
|---|---|---|---|---|---|
| Devorar Sangre | `IADevorarSangre` | Cortante | Melee | No (física) | [ ] |
| Garra de Devorador | `IAGarraDevorador` | Cortante | Melee | No (física) | [ ] |

### CORROMPIDOS/Guerrero Corrompido

| Habilidad | Clase (script) | Daño | Alcance | Sugerencia | ¿Mágica? |
|---|---|---|---|---|---|
| Ataque de Garra | `IAGarraGuerreroCorrompido` | Cortante | Melee | No (física) | [ ] |

### IA genéricas (Scripts/Habilidades/Habilidades IA)

| Habilidad | Clase (script) | Daño | Alcance | Sugerencia | ¿Mágica? |
|---|---|---|---|---|---|
| IA Arco | `IAArcoGoblin` | Cortante | Distancia | No (física) | [ ] |
| IA Bola de Fuego | `IABolaDeFuego` | Fuego | Distancia | Probable | [ ] |
| IA Patada | `IAPatada` | Contundente | Melee | No (física) | [ ] |

### SUBTERRANEOS/Vagranilo

| Habilidad | Clase (script) | Daño | Alcance | Sugerencia | ¿Mágica? |
|---|---|---|---|---|---|
| Chirrido de Vagranilo | `IAChirridoVagranilo` | — | Distancia | Dudosa | [ ] |
| Mordida Vagranilo | `IAMordidaVagranilo` | Perforante | Melee | No (física) | [ ] |

### SUBTERRANEOS/VagraniloMayor

| Habilidad | Clase (script) | Daño | Alcance | Sugerencia | ¿Mágica? |
|---|---|---|---|---|---|
| Chirrido Mayor | `IAChirridoMayor` | ? | Distancia | Dudosa | [ ] |
| Mordida Vagranilo Mayor | `IAMordidaVagraniloMayor` | Perforante | Melee | No (física) | [ ] |

### VENGADORES DE KADRYN/Alabardero

| Habilidad | Clase (script) | Daño | Alcance | Sugerencia | ¿Mágica? |
|---|---|---|---|---|---|
| Estocada Alabarda | `IAGolpeAlabarda` | Perforante | Melee | No (física) | [ ] |

### VENGADORES DE KADRYN/Arquero

| Habilidad | Clase (script) | Daño | Alcance | Sugerencia | ¿Mágica? |
|---|---|---|---|---|---|
| Tiro con Arco | `IAArqueroVengador` | Perforante | Distancia | No (física) | [ ] |

### VENGADORES DE KADRYN/Predicador del Aliento

| Habilidad | Clase (script) | Daño | Alcance | Sugerencia | ¿Mágica? |
|---|---|---|---|---|---|
| Liturgia de la Putrefacción | `IALiturgiaPutrefaccion` | ? | Distancia | Probable | [ ] |
| Rayo Necrótico | `IARayoNecrotico` | ? | Distancia | Probable | [ ] |

### VENGADORES DE KADRYN/Soldado

| Habilidad | Clase (script) | Daño | Alcance | Sugerencia | ¿Mágica? |
|---|---|---|---|---|---|
| Golpe Mazo | `IAGolpeMazoKadryn` | Contundente | Melee | No (física) | [ ] |

### ZONA - Bosque de los Lamentos/Arbol de los Lamentos

| Habilidad | Clase (script) | Daño | Alcance | Sugerencia | ¿Mágica? |
|---|---|---|---|---|---|
| Ataque Vaina | `AtaqueVaina` | Cortante | Distancia | No (física) | [ ] |
| Crecimiento Espinoso | `CrecimientoEspinoso` | ? | Distancia | Dudosa | [ ] |
| Lamento del Bosque | `Lamentodelbosque` | ? | Distancia | Dudosa | [ ] |

### ZONA - Bosque de los Lamentos/Arbol de los Lamentos/Raiz

| Habilidad | Clase (script) | Daño | Alcance | Sugerencia | ¿Mágica? |
|---|---|---|---|---|---|
| Ataque Raiz | `AtaqueRaiz` | Perforante | Melee | No (física) | [ ] |

### ZONA - Bosque de los Lamentos/ArbolMaldito

| Habilidad | Clase (script) | Daño | Alcance | Sugerencia | ¿Mágica? |
|---|---|---|---|---|---|
| Condena del bosque | `IACondenaRaices` | ? | Distancia | Probable | [ ] |

### ZONA - Bosque de los Lamentos/DriadaQuemada

| Habilidad | Clase (script) | Daño | Alcance | Sugerencia | ¿Mágica? |
|---|---|---|---|---|---|
| Enredar | `Enredar` | — | Distancia | Dudosa | [ ] |
| Ráfaga de Espinas | `RafagaEspinas` | Perforante | Distancia | No (física) | [ ] |

### ZONA - Bosque de los Lamentos/EspectrodelBosque

| Habilidad | Clase (script) | Daño | Alcance | Sugerencia | ¿Mágica? |
|---|---|---|---|---|---|
| Golpe de Espectro | `GolpeEspectroBosque` | Necrótico | Melee | Probable | [ ] |
| Perdición | `Perdicion` | — | Distancia | Dudosa | [ ] |

### ZONA - Bosque de los Lamentos/Fuego Fatuo

| Habilidad | Clase (script) | Daño | Alcance | Sugerencia | ¿Mágica? |
|---|---|---|---|---|---|
| Encarnar | `GolpeFuegoFatuo` | Fuego | Melee | Dudosa | [ ] |

### ZONA - Bosque de los Lamentos/LoboEspectral

| Habilidad | Clase (script) | Daño | Alcance | Sugerencia | ¿Mágica? |
|---|---|---|---|---|---|
| Garra Espectral | `IAGarraEspectral` | Perforante | Melee | Probable | [ ] |
| Mordisco Ardiente | `IAMordiscoArdiente` | Cortante | Melee | No (física) | [ ] |

### ZONA - Bosque de los Lamentos/Oso Espectral

| Habilidad | Clase (script) | Daño | Alcance | Sugerencia | ¿Mágica? |
|---|---|---|---|---|---|
| Garra Oso Espectral | `IAGarraOsoEspectral` | Cortante | Melee | Probable | [ ] |

### ZONA - Bosque de los Lamentos/RaizArdiendo

| Habilidad | Clase (script) | Daño | Alcance | Sugerencia | ¿Mágica? |
|---|---|---|---|---|---|
| Ataque Raiz Ardiente | `IAAtaqueRaizArdiente` | Perforante | Distancia | No (física) | [ ] |
| Llamarada Raiz | `IALlamaradaRaiz` | ? | Distancia | Probable | [ ] |

### ZONA - Bosque de los Lamentos/TreantEspectral

| Habilidad | Clase (script) | Daño | Alcance | Sugerencia | ¿Mágica? |
|---|---|---|---|---|---|
| Golpe Enredado | `GolpeEnredadera` | Contundente | Melee | No (física) | [ ] |

### ZONA - Nedukazal/Zarkil/Zarkil Acechador

| Habilidad | Clase (script) | Daño | Alcance | Sugerencia | ¿Mágica? |
|---|---|---|---|---|---|
| Garra Zarkil | `GarraZarkilAcechador` | Cortante | Melee | No (física) | [ ] |

### ZONA - Nedukazal/Zarkil/Zarkil Alado

| Habilidad | Clase (script) | Daño | Alcance | Sugerencia | ¿Mágica? |
|---|---|---|---|---|---|
| Rayo Debilitador | `IARayoZarkil` | ? | Distancia | Probable | [ ] |

### ZONA - Nedukazal/Zarkil/Zarkil Comandante

| Habilidad | Clase (script) | Daño | Alcance | Sugerencia | ¿Mágica? |
|---|---|---|---|---|---|
| Rayo Zarkil | `IARayoZarkilComandante` | ? | Distancia | Probable | [ ] |
| Victima de la masacre | `IAVictimaMasacre` | ? | Distancia | Dudosa | [ ] |

### ZONA - Nedukazal/Zarkil/Zarkil Guerrero

| Habilidad | Clase (script) | Daño | Alcance | Sugerencia | ¿Mágica? |
|---|---|---|---|---|---|
| Garra Zarkil | `GarraZarkilGuerrero` | Cortante | Melee | No (física) | [ ] |

### ZONA - Nedukazal/Zarkil/Zarkil Vociferador

| Habilidad | Clase (script) | Daño | Alcance | Sugerencia | ¿Mágica? |
|---|---|---|---|---|---|
| Grito de batalla Zarkil | `IAZarkilGrito` | ? | Distancia | Dudosa | [ ] |

### ZONA - Nedukazal/Zarkil/Zarkilever

| Habilidad | Clase (script) | Daño | Alcance | Sugerencia | ¿Mágica? |
|---|---|---|---|---|---|
| Mordisco Zarkilever | `IAGarraZarkilever` | Perforante | Melee | No (física) | [ ] |
| Saborear | `IALenguetazo` | Contundente | Distancia | No (física) | [ ] |

### ZONA - Paso Viento Helado/Kale'Tav/Bruja

| Habilidad | Clase (script) | Daño | Alcance | Sugerencia | ¿Mágica? |
|---|---|---|---|---|---|
| Ataque de Cuervo | `IAAtaqueCuervo` | — | Distancia | Dudosa | [ ] |
| Descarga Maldita | `IADescargaMaldita` | Arcano | Distancia | Probable | [ ] |
| Golpe Bastón | `IAGolpeBastonBruja` | Contundente | Melee | No (física) | [ ] |

### ZONA - Paso Viento Helado/Kale'Tav/Canibal

| Habilidad | Clase (script) | Daño | Alcance | Sugerencia | ¿Mágica? |
|---|---|---|---|---|---|
| Garra Caníbal | `GarraCanibalKaleTav` | Cortante | Melee | No (física) | [ ] |

### ZONA - Paso Viento Helado/Kale'Tav/Efigie Animada

| Habilidad | Clase (script) | Daño | Alcance | Sugerencia | ¿Mágica? |
|---|---|---|---|---|---|
| Corte Hoz | `IACorteHozEfigie` | Cortante | Melee | No (física) | [ ] |

### ZONA - Paso Viento Helado/Kale'Tav/Guerrero

| Habilidad | Clase (script) | Daño | Alcance | Sugerencia | ¿Mágica? |
|---|---|---|---|---|---|
| Hachazo Tribal | `IAGolpeHachaTribal` | Cortante | Melee | No (física) | [ ] |

### ZONA - Paso Viento Helado/Kale'Tav/Gulek-Gul

| Habilidad | Clase (script) | Daño | Alcance | Sugerencia | ¿Mágica? |
|---|---|---|---|---|---|
| Lanzar Roca | `IALanzarRoca` | Contundente | Distancia | No (física) | [ ] |
| Martillo Grande | `IAMartilloPesado` | Contundente | Melee | No (física) | [ ] |
| Martillo Pequeño | `IAMartilloLigero` | Contundente | Melee | No (física) | [ ] |
| Pisotón | `IAPisoton` | Contundente | Distancia | No (física) | [ ] |

### ZONA - Paso Viento Helado/Kale'Tav/Lancero

| Habilidad | Clase (script) | Daño | Alcance | Sugerencia | ¿Mágica? |
|---|---|---|---|---|---|
| Arrojar Lanza | `IALanzaTribalproy` | Perforante | Distancia | No (física) | [ ] |
| Ataque Lanza | `IAAtaqueLanzaTribal` | Perforante | Melee | No (física) | [ ] |
| Improvisar Trampas | `IAImprovisarTrampas` | ? | Distancia | Dudosa | [ ] |

### ZONA - Paso Viento Helado/Salvajes/Draco de Hielo

| Habilidad | Clase (script) | Daño | Alcance | Sugerencia | ¿Mágica? |
|---|---|---|---|---|---|
| Aliento Helado | `IAAlientoHelado` | ? | Distancia | Dudosa | [ ] |
| Garra Draco | `IAGarraDracoHielo` | Cortante | Melee | No (física) | [ ] |
| Picado Gélido | `IAPicadoGelido` | Cortante | Distancia | No (física) | [ ] |

### ZONA - Paso Viento Helado/Salvajes/Faagdan

| Habilidad | Clase (script) | Daño | Alcance | Sugerencia | ¿Mágica? |
|---|---|---|---|---|---|
| Embestida Faagdan | `IAEmbestidaFaagdan` | Contundente | Distancia | No (física) | [ ] |
| Garra Faagdan | `IAGarraFaagdan` | Cortante | Melee | No (física) | [ ] |
| Mordisco Faagdan | `IAMordiscoFaagdan` | Perforante | Melee | No (física) | [ ] |

### ZONA - Paso Viento Helado/Salvajes/Pajaro Rompe-hielos

| Habilidad | Clase (script) | Daño | Alcance | Sugerencia | ¿Mágica? |
|---|---|---|---|---|---|
| Picotazo Rompehielo | `IAPicotazoRompehielo` | Perforante | Melee | No (física) | [ ] |


## Sin dato de esHostil (revisar a mano)

| Habilidad | Clase (script) | Daño | Alcance | Sugerencia | ¿Mágica? |
|---|---|---|---|---|---|
| REPRESENTACIONAcorazado | `REPRESENTACIONAcorazado` | ? | ? | Dudosa | [ ] |
| REPRESENTACIONAcrobatico | `REPRESENTACIONAcrobatico` | ? | ? | Dudosa | [ ] |
| REPRESENTACIONAcumulacionProtegida | `REPRESENTACIONAcumulacionProtegida` | ? | ? | Dudosa | [ ] |
| REPRESENTACIONAlmaEndeble | `REPRESENTACIONAlmaEndeble` | ? | ? | Dudosa | [ ] |
| REPRESENTACIONArmaduraLimitante | `REPRESENTACIONArmaduraLimitante` | ? | ? | Dudosa | [ ] |
| REPRESENTACIONAuraSagrada | `REPRESENTACIONAuraSagrada` | ? | ? | Probable | [ ] |
| REPRESENTACIONCorajeInquebrantable | `REPRESENTACIONCorajeInquebrantable` | ? | ? | Dudosa | [ ] |
| REPRESENTACIONDeterminacion | `REPRESENTACIONDeterminacion` | ? | ? | Dudosa | [ ] |
| REPRESENTACIONEcosDivinos | `REPRESENTACIONEcosDivinos` | ? | ? | Probable | [ ] |
| REPRESENTACIONExcesoDePoder | `REPRESENTACIONExcesoDePoder` | ? | ? | Dudosa | [ ] |
| REPRESENTACIONFervorConjunto | `REPRESENTACIONFervorConjunto` | ? | ? | Dudosa | [ ] |
| REPRESENTACIONImplacable | `REPRESENTACIONImplacable` | ? | ? | Dudosa | [ ] |
| REPRESENTACIONMaestriaBallesta | `REPRESENTACIONMaestriaBallesta` | ? | ? | Dudosa | [ ] |
| REPRESENTACIONMaestriaEspadaCorta | `REPRESENTACIONMaestriaEspadaCorta` | ? | ? | Dudosa | [ ] |
| REPRESENTACIONMasacre | `REPRESENTACIONMasacre` | ? | ? | Dudosa | [ ] |
| REPRESENTACIONPasoCauteloso | `REPRESENTACIONPasoCauteloso` | ? | ? | Dudosa | [ ] |
| REPRESENTACIONReconocimiento | `REPRESENTACIONReconocimiento` | ? | ? | Dudosa | [ ] |
| REPRESENTACIONSigiloso | `REPRESENTACIONSigiloso` | ? | ? | Dudosa | [ ] |
| REPRESENTACIONSobrecarga | `REPRESENTACIONSobrecarga` | ? | ? | Dudosa | [ ] |
| REPRESENTACIONSueldo | `REPRESENTACIONSueldo` | ? | ? | Dudosa | [ ] |
| REPRESENTACIONVistaLejana | `REPRESENTACIONVistaLejana` | ? | ? | Dudosa | [ ] |

