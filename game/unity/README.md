# Kinder NBP — juego para Android (Unity)

App instalada **solo para teléfonos Android**. En iPhone se usan los portales web.

- **Motor:** Unity 6 (`6000.7.1f1`) con URP para móviles.
- **Arte:** se modela en Blender con los scripts de `game/blender/`.
- **Equipo de referencia:** OPPO CPH2205, con Helio P95 (GPU PowerVR GM9446), unos 6 GB de RAM, Android 13 y pantalla de 1080×2400. Debe correr igual en cualquier Android moderno.

## Fase 2 · F2.1: el kinder completo

Diseño y reglas de contenido: [docs/juego-fase2.md](../../docs/juego-fase2.md). La maestra entra por la reja (Lunes, 7:50) y puede recorrer todo el kinder.

| Zona | Qué hay | Qué se puede hacer |
|---|---|---|
| **Patio y jardín** | Pasto con volumen, árboles, bancas, faroles, barda con el arco «Near By Paradise», pasillo techado | Caminar por pasto, caminos y arena; cada piso suena distinto |
| **Juegos** | Arenero, columpios, resbaladilla, sube y baja, pasamanos, túnel, pelotas | Empujar los columpios y el sube y baja (física con bisagras); subir la escalera de la resbaladilla; tomar y lanzar pelotas |
| **Timbre** | En el pasillo techado | Suena solo según el horario. Tocarlo fuera de horario es travesura (se reporta a los testigos) |
| **Baños públicos** | Niños, niñas y maestras: cubículos, inodoros, lavabos con espejo, papel, basurero | Abrir cubículos, jalar la cadena, abrir la llave, sacar papel y tirarlo al bote |
| **Salones (3)** | Mesas y sillas de niños, pizarrón, escritorio, juguetero, TV, abecedario | Bloques, pelotas y crayones con física; TV con MP4 |
| **Alberca techada** | Alberca infantil de 60 cm con escalones, carriles, gradas, regaderas, silla de la maestra, botón de pánico | Abrir las regaderas, flotadores y pelota de playa. El botón de pánico llega en F2.4 |
| **Dirección** | Escritorio de la directora, librero, archivero | La queja y la clave llegan en F2.3 |
| **Sala audiovisual** | TV grande y sillas | Ver el MP4 en la TV y a pantalla completa |
| **Cuarto de las sentencias** | Cerrado con clave, junto a la sala audiovisual | «Solo dirección tiene la clave» (F2.3) |
| **Intendencia** | Anaquel y cubeta | Para el minijuego de limpieza (F2.3) |
| **Biblioteca** | La rebanada completa, con Rosi | Todo lo de abajo |

**Carga por zonas.** Cada edificio es una escena aparte que se carga al acercarse (10 m) y se descarga al alejarse (16 m). El patio siempre está cargado y trae los muros, techos y puertas de los edificios, así que nunca se ve un hueco. La biblioteca, que trae sus propios muros, tiene un cascarón que se esconde cuando carga. En el OPPO cada zona carga en 70–180 ms sin tirones.

**Día y noche.** Reloj configurable (`CicloDiaNoche.minutosRealesPorDia`, 24 por defecto: 1 minuto real = 1 hora). El sol sale a las 6:30 por el este y se pone a las 19:30. De noche se prenden los faroles, el cielo se oscurece y bajo techo siempre están las lámparas. El horario y los timbres están en [`RelojJuego.cs`](Assets/Scripts/Sistema/RelojJuego.cs):

| Hora | Periodo | Timbre |
|---|---|---|
| 7:30 | Entrada | |
| 8:00 | Clases | ✓ |
| 9:30 | Natación | |
| 10:30 | Receso | ✓ |
| 11:00 | Clases | ✓ |
| 13:00 | Salida | ✓ |
| 14:00 | Tarde (sin niños) | |
| 19:30 | Noche | |

Sábado y domingo no hay clases ni timbre.

**Sonido ambiental.** Por zona y por hora, con fundido: pájaros en el patio, niños en el recreo y la salida, grillos de noche, goteo en los baños, eco y chapoteo en la alberca (más fuerte en la hora de natación), murmullo en clases, tic-tac en la dirección y silencio en la biblioteca. También hay pasos según el piso, puertas, timbre y descarga del inodoro. **Todos se generan por código** ([`Sonidos.cs`](Assets/Scripts/Sistema/Sonidos.cs)), sin archivos ni licencias. Son provisionales: se pueden cambiar por grabaciones CC0.

**Rendimiento.**
- Pasto por instancias solo cerca de la maestra y dentro de la vista. Densidad según el nivel: Bajo sin hojitas, Medio 90 por parche a 20 m, Alto 200 a 30 m.
- Los techos, pisos y lámparas no proyectan sombra.
- Las puertas solo mueven su colisionador mientras giran.
- Al arrancar se precalientan los shaders de los 153 materiales ([`Precalentador.cs`](Assets/Scripts/Sistema/Precalentador.cs)). Eso quitó el tirón del agua.

## Primera rebanada jugable (la biblioteca)

| Qué | Cómo funciona |
|---|---|
| **Biblioteca** | Modelo de Blender exportado a FBX, con colisiones exactas (paredes, estantes, mostrador). Incluye un baño nuevo y una TV en el rincón de lectura. |
| **Primera persona** | Joystick que aparece donde pones el pulgar izquierdo; el lado derecho se arrastra para mirar. En el editor: WASD y clic derecho. |
| **Botón de acción** | Uno solo y contextual, según lo que apunta la mira: «Tomar la pelota», «Abrir la puerta», «Prender la TV», «Abrir el grifo», «Limpiar el charco». |
| **Objetos con física** | Pelotas que rebotan, libros, cojines y una cubeta: se toman, se sueltan y se lanzan. Al caminar contra ellos se empujan. |
| **Puertas** | Entrada doble y puerta del baño con bisagra. Cerradas tapan la vista y amortiguan el ruido. |
| **TV con MP4** | El video se ve en la pantalla de la TV y, al tocarla otra vez, a pantalla completa con Pausa y Cerrar. Por ahora el video viene dentro de la app; después vendrá de la NAS por HTTPS. |
| **Rosi** | Atiende el mostrador, te sigue con la mirada, habla en un globo y da **rondas al azar** (cada 50–95 s) hasta el baño. |
| **Travesura del agua** | Abrir el grifo hace que el agua se desborde y crezca un charco. El ruido se reporta al abrir y cada 6 s. |
| **Testigos aleatorios** | Cada travesura tira un dado por testigo ([`Testigos.cs`](Assets/Scripts/Travesuras/Testigos.cs)). Ver depende de la línea de vista, el campo de visión y la distancia; oír depende del ruido y la distancia, y las paredes lo reducen. Si Rosi **oye**, va a revisar; si **ve**, te atrapa. |
| **Evidencia** | Pisar el charco deja huellas mojadas: Rosi puede seguirlas (50 %). Si no te atrapa, el charco se queda. |
| **Consecuencias** | Si te atrapan, toca limpiar el charco. Si nadie te vio y limpias de todos modos, ganas una **estrella por responsable**. |

Lo que se puede ajustar sin programar:
- **Sensibilidad de los testigos:** `GestorTravesuras.sensibilidad`. 0 = nadie se da cuenta, 1 = normal, 2 = muy atentos.
- **Frecuencia de las rondas de Rosi:** `Rosi.rondaCadaSegundos`.

## Configuración (hecha por código)

| Script | Qué hace |
|---|---|
| [`NbpSetup.cs`](Assets/Editor/NbpSetup.cs) | Android 10+, ARM64/IL2CPP, solo horizontal, Vulkan con OpenGL ES 3 de respaldo, ASTC, 3 niveles de calidad URP. |
| [`ImportadorModelos.cs`](Assets/Editor/ImportadorModelos.cs) | Reglas de importación de los FBX de Blender (colisiones, materiales URP). |
| [`NbpKinder.cs`](Assets/Editor/NbpKinder.cs) | Arma el kinder: `Kinder.unity` (patio, luz, maestra, sistemas, interfaz, juegos, timbre, pasto) y una escena por zona en `Scenes/Zonas/` (baños, salones, alberca, administración). Las deja en la lista de compilación. |
| [`NbpRebanada.cs`](Assets/Editor/NbpRebanada.cs) | Arma la zona de la biblioteca (`Zonas/Biblioteca.unity`): Rosi, puertas, grifo, TV y objetos. |
| [`NbpBuild.cs`](Assets/Editor/NbpBuild.cs) | Compila el APK. |

Blender exporta **puntos de referencia con nombre**. Unity los busca por nombre, así que basta con mover algo en Blender y volver a exportar.
- Biblioteca: `spawn_jugador`, `npc_bibliotecaria`, `ruta_rosi_0…5`, `salida_agua`, `punto_charco` y `spawn_pelotas`.
- Kinder ([`kinder.py`](../blender/kinder.py)):
  - `ancla_biblioteca`, `zona_*` y `sala_*`: rectángulos de carga y nombres de los lugares.
  - `puerta_*` con su `puerta_*_dentro` (hacia dónde abre), `lavabo_*` y `agua_*`, `inodoro_*`, `papel_*`, `basura_*`, `regadera_*`.
  - `columpio_N`, `subebaja`, `timbre`, `tv_*`.
  - `vista_NN_*` y `mirar_NN_*`: paradas del recorrido de prueba.

## Comandos

Todo pasa por [`nbp.sh`](nbp.sh). El teléfono debe estar conectado por USB con la depuración USB activada.

```bash
python3 game/blender/build_all.py   # exporta modelos (GLB para la web, FBX para Unity)
game/unity/nbp.sh escena             # arma el kinder: escena principal y una escena por zona
game/unity/nbp.sh test               # pruebas de Unity
game/unity/nbp.sh all                # compila, instala y abre en el teléfono
game/unity/nbp.sh fps                # fps en vivo
game/unity/nbp.sh shot               # captura de pantalla del teléfono
game/unity/nbp.sh prueba recorrido   # recorrido automático con una captura por parada (Builds/recorrido/)
```

### Pruebas automáticas en el teléfono

[`PruebaAutomatica.cs`](Assets/Scripts/Sistema/PruebaAutomatica.cs) recorre escenarios sin tocar el teléfono. Solo se activa si la app se abre con este parámetro; un usuario normal nunca lo ve:

```bash
game/unity/nbp.sh prueba travesura --es nbpSens 2
```

`nbp.sh prueba` abre la app con el escenario, muestra el log en vivo y termina cuando acaba el recorrido. También acepta `--es nbpHora 21` para empezar a cierta hora.

| Escenario | Qué recorre |
|---|---|
| `recorrido` | 13 paradas: entrada, patio, juegos, los tres baños, salón, alberca, dirección, audiovisual, cuarto de las sentencias, biblioteca y el patio de noche. Por parada reporta el lugar, las zonas cargadas, el ambiente y los fps, y toma una captura. |
| `muebles` | Cubículo, lavabo, inodoro, papel a la basura, timbre fuera de horario, columpio, sube y baja, puerta de salón y puerta con clave. |
| `dianoche` | Un día completo en 48 s: hora, periodo, altura del sol, luz, faroles, ambiente y timbres. |
| `travesura`, `tv`, `objetos` | Los de la biblioteca: primero camina hasta ella para que cargue. |

Los resultados salen en el log con la etiqueta `[NBP] prueba:`.

El video de prueba se regenera con:

```bash
ffmpeg -f lavfi -i "testsrc2=size=1280x720:rate=30:duration=20" -f lavfi -i "sine=frequency=440:duration=20" -af volume=0.15 -c:v libx264 -profile:v main -pix_fmt yuv420p -crf 26 -c:a aac -movflags +faststart game/unity/Assets/StreamingAssets/videos/prueba.mp4
```

## Resultados en el OPPO de referencia

### Kinder (F2.1)

| Prueba | Resultado |
|---|---|
| Fluidez en el recorrido | **30.1 fps de promedio** en las 13 paradas (mínimo 29.7), nivel Medio, OpenGL ES 3. Pasto: 851 parches. |
| Carga de zonas | 70–180 ms cada una, con hasta 2 zonas cargadas a la vez. El peor cuadro al cambiar de zona fue de 66 ms. |
| Agua (pendiente de la rebanada) | Sin tirón al abrir el grifo: peor cuadro de 33 ms (antes, 265 ms) |
| Muebles | Todos responden: cubículo (100°), lavabo, inodoro, papel a la basura, timbre fuera de horario (reportado), columpio (hasta 20°), sube y baja (13°), puerta de salón, puerta con clave. |
| Día y noche | El sol de −68° a 68°, faroles prendidos de ~19:30 a ~6:45 y 4 timbres automáticos al día |
| Rebanada dentro del kinder | Rosi vio el grifo abierto, impuso la consecuencia y la dio por cumplida al limpiar |
| Arranque | ~3 s hasta el primer cuadro fluido (incluye 0.8 s de precalentar shaders) |
| APK | 42 MB |

### Biblioteca (rebanada)

| Prueba | Resultado |
|---|---|
| Fluidez en la biblioteca | **30 fps** de promedio (mínimo 26.8) durante 90 s de juego, nivel Medio, OpenGL ES 3 |
| Tomar y lanzar | La pelota sale a ~6 m/s y recorre ~10 m |
| TV | El MP4 (1280×720, H.264/AAC) se reproduce en la TV y a pantalla completa |
| Travesura | Desde el mostrador (24 m, con pared) Rosi no se dio cuenta en 9 tiradas seguidas. En una ronda al azar la oyó a 5 m, la vio a 3.5 m, te atrapó y cerró el grifo. Al limpiar, la consecuencia quedó cumplida. |
| APK | 41 MB |

**Pendientes conocidos:**
- Los personajes son provisionales, en espera de los realistas (MPFB2 + Mixamo).
- Los sonidos son sintéticos. Se pueden cambiar por grabaciones CC0, pero descargarlas requiere el permiso del usuario.
- Al arrancar hay ~3 s con la imagen congelada (carga, precalentado y pasto). Conviene una pantalla de carga.
- Un tirón de ~180 ms la primera vez que aparece «…» en un aviso: la fuente dinámica agrega la letra.
- Las zonas se reinician al descargarse: si dejas el grifo de la biblioteca abierto y te vas lejos, al volver está cerrado.
- No hay oclusión precalculada. La carga por zonas y la distancia de dibujo de 100 m bastan para 30 fps.

## Pruebas de Unity (59)

| Archivo | Qué prueba |
|---|---|
| [`TestigosTests.cs`](Assets/Tests/EditMode/TestigosTests.cs) | Con una pared nunca te ven. De cerca y de frente casi siempre te atrapan. De espaldas solo oyen. Lejos, nadie. Del mostrador al baño es raro pero posible. La sensibilidad ajusta la frecuencia. Misma semilla, mismo resultado. |
| [`CalidadDispositivoTests.cs`](Assets/Tests/EditMode/CalidadDispositivoTests.cs) | El nivel de calidad elegido según el teléfono. |
| [`RelojJuegoTests.cs`](Assets/Tests/EditMode/RelojJuegoTests.cs) | El reloj avanza según la duración del día, cruza la medianoche y cambia de día, y reconoce el fin de semana. El horario dice qué toca a cada hora y cuándo suena el timbre, incluso al cruzar la medianoche. El sol sale del este, culmina al mediodía, es simétrico y de noche está bajo el horizonte. |
| [`ZonasTests.cs`](Assets/Tests/EditMode/ZonasTests.cs) | Distancia a una zona, esquinas invertidas, cargar al acercarse y descargar al alejarse, sin parpadeo en el borde (histéresis), y la sala más pequeña gana. |
| [`AmbienteTests.cs`](Assets/Tests/EditMode/AmbienteTests.cs) | Qué ambiente suena en cada zona y hora, y qué piso es según el nombre del colisionador (pasos). |
