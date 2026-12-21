# Biblioteca NBP — juego para Android (Unity)

App instalada **solo para teléfonos Android**. En iPhone se usan los portales web.

- **Motor:** Unity 6 (`6000.7.1f1`) con URP para móviles.
- **Arte:** se modela en Blender con los scripts de `game/blender/`.
- **Equipo de referencia:** OPPO CPH2205, con Helio P95 (GPU PowerVR GM9446), unos 6 GB de RAM, Android 13 y pantalla de 1080×2400. Debe correr igual en cualquier Android moderno.

## Primera rebanada jugable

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
| [`NbpRebanada.cs`](Assets/Editor/NbpRebanada.cs) | Arma la escena `Biblioteca.unity` completa: luz, maestra, Rosi, puertas, grifo, TV, objetos, interfaz y sistemas. |
| [`NbpBuild.cs`](Assets/Editor/NbpBuild.cs) | Compila el APK. |

Blender exporta **puntos de referencia con nombre**: `spawn_jugador`, `npc_bibliotecaria`, `ruta_rosi_0…5`, `salida_agua`, `punto_charco` y `spawn_pelotas`. Unity los busca por nombre, así que mover algo en Blender y volver a exportar basta.

## Comandos

Todo pasa por [`nbp.sh`](nbp.sh). El teléfono debe estar conectado por USB con la depuración USB activada.

```bash
python3 game/blender/build_all.py   # exporta modelos (GLB para la web, FBX para Unity)
game/unity/nbp.sh escena             # arma la escena de la biblioteca
game/unity/nbp.sh test               # pruebas de Unity
game/unity/nbp.sh all                # compila, instala y abre en el teléfono
game/unity/nbp.sh fps                # fps en vivo
game/unity/nbp.sh shot               # captura de pantalla del teléfono
```

### Pruebas automáticas en el teléfono

[`PruebaAutomatica.cs`](Assets/Scripts/Sistema/PruebaAutomatica.cs) recorre escenarios sin tocar el teléfono. Solo se activa si la app se abre con este parámetro; un usuario normal nunca lo ve:

```bash
adb shell am start -n com.nearbyparadise.biblioteca/com.unity3d.player.UnityPlayerGameActivity --es nbpPrueba travesura --es nbpSens 2
```

Escenarios disponibles: `travesura`, `tv` y `objetos`. Los resultados salen en el log con la etiqueta `[NBP] prueba:`.

El video de prueba se regenera con:

```bash
ffmpeg -f lavfi -i "testsrc2=size=1280x720:rate=30:duration=20" -f lavfi -i "sine=frequency=440:duration=20" -af volume=0.15 -c:v libx264 -profile:v main -pix_fmt yuv420p -crf 26 -c:a aac -movflags +faststart game/unity/Assets/StreamingAssets/videos/prueba.mp4
```

## Resultados en el OPPO de referencia

| Prueba | Resultado |
|---|---|
| Fluidez en la biblioteca | **30 fps** de promedio (mínimo 26.8) durante 90 s de juego, nivel Medio, OpenGL ES 3 |
| Tomar y lanzar | La pelota sale a ~6 m/s y recorre ~10 m |
| TV | El MP4 (1280×720, H.264/AAC) se reproduce en la TV y a pantalla completa |
| Travesura | Desde el mostrador (24 m, con pared) Rosi no se dio cuenta en 9 tiradas seguidas. En una ronda al azar la oyó a 5 m, la vio a 3.5 m, te atrapó y cerró el grifo. Al limpiar, la consecuencia quedó cumplida. |
| APK | 41 MB |

**Pendientes conocidos:**
- Un tirón único de ~265 ms la primera vez que aparece el agua (Unity prepara el material transparente). Se corrige precalentando los shaders.
- Los personajes son provisionales, en espera de los realistas (MPFB2 + Mixamo).
- No hay sonidos de puertas ni de pasos.

## Pruebas de Unity (11)

| Archivo | Qué prueba |
|---|---|
| [`TestigosTests.cs`](Assets/Tests/EditMode/TestigosTests.cs) | Con una pared nunca te ven. De cerca y de frente casi siempre te atrapan. De espaldas solo oyen. Lejos, nadie. Del mostrador al baño es raro pero posible. La sensibilidad ajusta la frecuencia. Misma semilla, mismo resultado. |
| [`CalidadDispositivoTests.cs`](Assets/Tests/EditMode/CalidadDispositivoTests.cs) | El nivel de calidad elegido según el teléfono. |
