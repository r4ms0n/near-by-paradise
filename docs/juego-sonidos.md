# Juego · Sonidos

**Al 23 de diciembre ya son grabaciones 58 de los 64 de esta lista.** Lo que falta suena con una versión generada por código, y **se cambia con solo poner el archivo**.

| Falta | Por qué |
|---|---|
| `casillero`, `bomba_arranca`, `oficina`, `maestras`, `emergencia_alberca` | Todavía no hay archivo |
| `extractor` | Dura 2 s y se nota la repetición: hacen falta 9 |
| `radio` | Dura 15 s y se nota la repetición: hacen falta 61 |

## Cómo entregarlos

1. Ponle al archivo **el nombre de la primera columna** (`timbre.mp3`, `bomba.wav`…). Si tienes varias tomas, agrégales un número: `tacon 1.wav`, `tacon 2.wav`. Los de BigSoundBank entran sin cambiarles el nombre.
2. Guárdalos en `game/unity/Assets/Audio/Cuerpo/fuente/`. Sirve cualquier formato.
3. Corre los tres comandos, uno por uno:

```bash
game/unity/nbp.sh sonidos
```
```bash
game/unity/nbp.sh escena patio
```
```bash
game/unity/nbp.sh all
```

El primero corta los silencios, empareja el volumen, separa los sonidos que vengan juntos, avisa si no reconoce algún archivo y dice cuáles faltan. Los originales no se suben al repo (pesan casi 100 MB): guárdalos aparte.

**Dónde buscar.** [Freesound](https://freesound.org) (con el filtro de licencia *Creative Commons 0*), [Pixabay](https://pixabay.com/sound-effects/) y [BigSoundBank](https://bigsoundbank.com). También valen grabados con el celular: a un palmo, sin música ni gente atrás. Que sean CC0 o tuyos, para no deberle permiso a nadie.

**«Continuo»** quiere decir que suena sin parar: manda un tramo parejo, sin golpes ni voces, de por lo menos lo que dice la tabla.

## 1. Los que más se notan

| Archivo | Qué es | Cuánto dura | Qué buscar |
|---|---|---|---|
| `timbre` | Timbre de la escuela: el que toca la directora | 2 a 6 s | *school bell ring*, *electric school bell*, *PA chime* |
| `bomba` | Bomba de agua trabajando | Continuo, 11 s o más | *water pump running*, *electric motor hum* |
| `bomba_arranca` | La bomba al prenderse | 1 a 3 s | *water pump start*, *motor start up* |
| `tacon` | Tacones en concreto o granito | 8 pasos separados | *high heels concrete*, [heels](https://bigsoundbank.com/heels-s0166.html), [heels 2](https://bigsoundbank.com/heels-2-s2627.html) |
| `tacon_azulejo` | Tacones en el baño y la alberca, con eco | 8 pasos | *high heels tile*, *heels bathroom* |
| `tacon_madera` | Tacones en madera | 8 pasos | *high heels wood floor* |

## 2. Ambientes

| Archivo | Dónde suena | Cuánto dura | Qué buscar |
|---|---|---|---|
| `pajaros` | Patio de día | Continuo, 26 s | [birds in the city 1](https://bigsoundbank.com/birds-in-the-city-1-s3575.html) |
| `grillos` | Patio de noche | Continuo, 21 s | [field cricket](https://bigsoundbank.com/field-cricket-s1020.html) |
| `ninos` | Niños jugando en el patio | Continuo, 26 s | [school playground](https://bigsoundbank.com/school-playground-football-s1072.html) |
| `clase` | Salón con niños y su maestra | Continuo, 26 s | *kindergarten classroom ambience* |
| `salon` | Salón vacío | Continuo, 21 s | *empty classroom room tone* |
| `alberca` | Alberca techada, sin gente | Continuo, 26 s | [indoor pool 1](https://bigsoundbank.com/indoor-pool-1-s1210.html) |
| `alberca_ninos` | Alberca con niños | Continuo, 26 s | *children indoor swimming pool* |
| `emergencia_alberca` | Sirena del botón de emergencia de la alberca | Continuo, 4 s o más | *alarm siren loop*, *evacuation alarm* |
| `bano` | Baño: goteo y eco | Continuo, 21 s | *bathroom dripping ambience* |
| `ninos_bano` | Niños en el baño, con eco | Continuo, 21 s | *kids echo hallway* |
| `oficina` | Dirección y cafetería | Continuo, 26 s | *quiet office room tone* |
| `biblioteca` | Biblioteca en silencio | Continuo, 26 s | *library ambience* |
| `maestras` | Dos o tres mujeres platicando bajito | Continuo, 26 s | *women talking low*, sin que se entienda |

## 3. Cuarto de máquinas

| Archivo | Qué es | Cuánto dura | Qué buscar |
|---|---|---|---|
| `caldera` | Fuego de la caldera | Continuo, 13 s | *boiler room*, *furnace burning* |
| `caldera_prende` | El quemador al encender | 1 a 2 s | *gas burner ignition* |
| `caldera_silbato` | Se pasó de presión | 1 a 3 s | *steam whistle*, *pressure relief valve* |
| `vapor` | Purgar el vapor y probar el extintor | 1 a 3 s | *steam release* |
| `transformador` | Zumbido eléctrico | Continuo, 9 s | *transformer hum 60hz* |
| `chispa` | Toque eléctrico | 1 s | *electric zap*, *spark* |
| `extractor` | Ventilador del muro | Continuo, 9 s | *exhaust fan* |
| `filtro` | Lavar el filtro: agua a presión | 2 a 4 s | *water gurgling pipe* |
| `valvula` | Girar una llave de paso | 1 s | *valve squeak* |
| `golpe_metal` | Golpe a la bomba | 1 s | *metal pipe hit* |
| `interruptor` | Palanca del tablero y apagadores | Corto | [electric switch](https://bigsoundbank.com/electric-switch-s0026.html) |
| `radio` | Lo que toca el radio | Continuo, 61 s | Una cumbia CC0 o tuya |

## 4. Baño y cuerpo

| Archivo | Qué es | Cuánto dura | Qué buscar |
|---|---|---|---|
| `pedo` | Pedos; mientras más distintos, mejor | Hasta 12 | [farts](https://bigsoundbank.com/farts-s0866.html) |
| `chorrito` | Pipí | 2 a 3 s | [man pees](https://bigsoundbank.com/man-pees-s0151.html) |
| `pujido` | El esfuerzo, de caricatura | 1 a 3 s | Se graba con el celular |
| `diarrea` | Lo líquido | 3 a 5 s | *cartoon diarrhea* |
| `catastrofe` | Todo junto, con eco | 4 a 6 s | *explosive diarrhea cartoon* |
| `vomito` | Dos arcadas y lo que cae | 2 a 3 s | *vomit*, *gag puke cartoon* |
| `tripas` | Tripas que gruñen | 1 a 2 s | *stomach growl* |
| `toalla` | Despegar la toalla sanitaria | 1 a 2 s | *adhesive tape peel* |
| `papel_jala` | Desenrollar el papel | Corto | *toilet paper roll* |
| `papel_rasga` | Cortarlo | Corto | *paper tear short* |
| `palanca` | Palanca del tanque | Corto | *toilet handle* |
| `chapuzon` | Algo cae a la taza | Corto | *plop water* |
| `llave` | Llave del lavabo | Continuo, 9 s | [faucet](https://bigsoundbank.com/faucet-s0042.html) |
| `regadera` | Regadera | Continuo, 13 s | [woman takes a shower](https://bigsoundbank.com/woman-takes-a-shower-s0171.html) |

## 5. Puertas, muebles y lo demás

| Archivo | Qué es | Cuánto dura | Qué buscar |
|---|---|---|---|
| `puerta_abriendo`, `puerta_cerrando` | Puertas | 4 tomas | [door opening 1](https://bigsoundbank.com/apartment-door-opening-1-s1702.html), [door closing 1](https://bigsoundbank.com/apartment-door-closing-1-s1704.html) |
| `casillero` | Puerta de casillero de lámina | 4 tomas | *metal locker door* |
| `candado` | Candado que no abre | Corto | *padlock rattle* |
| `toquidos` | Tocan la puerta del baño | 1 a 2 s | *knock on door 3* |
| `perfume` | Una rociada | Corto | *perfume spray* |
| `caja` | Caja registradora | 1 s | *cash register* |
| `masticar`, `tragar` | Comer y beber | Corto | *crunchy eating*, *gulp* |
| `cierre` | Cambiarse de ropa | 1 a 2 s | [zip 1](https://bigsoundbank.com/zip-1-s0014.html) |
| `tela` | Secarse o limpiarse | 1 a 2 s | *cloth rub* |
| `dvd` | Charola del DVD | 1 s | *cd player tray* |
| `tecla`, `clave_mal` | Teclado de clave, y clave equivocada | Corto | *keypad beep*, *error buzz* |
| `clavado` | Clavado y bombita | 1 a 3 s | [splash big 1](https://bigsoundbank.com/splash-big-1-s1519.html), [splash big 2](https://bigsoundbank.com/splash-big-2-s1520.html) |
| `paso_pasto`, `paso_arena`, `paso_agua` | Pasos en cada piso | 8 pasos de cada uno | *footsteps grass*, *sand*, *puddle* |
| `descalza` | Pies descalzos en azulejo mojado | 8 pasos | *barefoot wet tile* |

Las voces van aparte, en el [guion](juego-guion-voces.md).

## Pozo de buceo (ya construido)

| Archivo | Qué es | Tomas | Para buscarlo |
|---|---|---|---|
| `pozo_golpes` | Golpes metálicos lejanos, bajo el agua | 3 tomas | *underwater metal knocks* |
| `pozo_burbujas` | Burbujas grandes que suben solas | 3 tomas | *deep water bubbles* |
| `pozo_canto` | Tarareo muy bajito, con eco de cisterna | 1 toma | *ghost humming reverb* |
| `pozo_tuberia` | Tubería que respira y algo que raspa | 2 tomas | *pipe groan scraping* |

