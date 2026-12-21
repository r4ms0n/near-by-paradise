# Biblioteca NBP — juego para Android (Unity)

App instalada **solo para teléfonos Android**. En iPhone se usan los portales web.

- **Motor:** Unity 6 (`6000.7.1f1`) con URP para móviles.
- **Arte:** se modela en Blender con los scripts de `game/blender/`.
- **Equipo de referencia:** OPPO CPH2205, con Helio P95 (GPU PowerVR GM9446), unos 6 GB de RAM, Android 13 y pantalla de 1080×2400. Debe correr igual en cualquier Android moderno.

## Configuración (hecha por código)

[`Assets/Editor/NbpSetup.cs`](Assets/Editor/NbpSetup.cs) deja el proyecto así:

| Ajuste | Valor |
|---|---|
| Identificador | `com.nearbyparadise.biblioteca` |
| Android mínimo | 10 (API 29), solo 64 bits (ARM64), IL2CPP |
| Gráficos | Vulkan con **OpenGL ES 3** de respaldo (el Oppo usa OpenGL ES) |
| Pantalla | Solo horizontal, pantalla completa respetando la cámara frontal |
| Texturas | ASTC |
| Calidad | 3 niveles URP: **Bajo** (60 % de resolución, sin sombras), **Medio** (75 %, sombras), **Alto** (100 %, sombras suaves) |
| Fluidez | 30 fps (60 solo en el nivel alto) |

El nivel se elige al arrancar con [`CalidadDispositivo.Elegir`](Assets/Scripts/Sistema/CalidadDispositivo.cs), que tiene pruebas.

## Comandos

Todo pasa por [`nbp.sh`](nbp.sh). El teléfono debe estar conectado por USB con la depuración USB activada.

```bash
game/unity/nbp.sh setup     # configura proyecto y escena de prueba
game/unity/nbp.sh test      # pruebas de Unity
game/unity/nbp.sh build     # compila el APK en game/unity/Builds/
game/unity/nbp.sh all       # compila, instala y abre en el teléfono
game/unity/nbp.sh fps       # fps en vivo que reporta el juego
game/unity/nbp.sh shot      # captura de pantalla del teléfono
```

Abrir el proyecto en el editor: Unity Hub → **Add → Add project from disk** → `game/unity`.

## Resultados en el OPPO de referencia

Escena de prueba (24 figuras con sombras, nivel Medio):

- **30 fps estables.** El peor cuadro fue de 33–35 ms después de los primeros 4 s de carga.
- API gráfica: **OpenGL ES 3**. Unity no usó Vulkan en esta GPU PowerVR; por eso se dejó el respaldo.
- APK de prueba: 36 MB.

## Siguiente

Primera rebanada jugable:
- La biblioteca de Blender importada a Unity.
- Primera persona con controles a dos pulgares.
- Puertas que se abren.
- Objetos que se toman y se lanzan.
- Rosi.
- Un MP4 en una TV.
- La primera travesura con testigos aleatorios.
