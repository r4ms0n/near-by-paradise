# Biblioteca 3D (modo juego) — Near By Paradise

Experiencia tipo videojuego **en primera persona** en el navegador, accesible desde PC, tablet y celular. La maestra o el maestro recorre el kinder viendo con sus propios ojos: busca un video en la biblioteca, lo lleva a su aula y lo reproduce en la TV para sus alumnos.

> **Cambio de plataforma (21 dic 2026):** para lograr un juego más realista tipo mundo abierto, con física, objetos que se toman y se lanzan, y travesuras con testigos, el juego pasa a **Unity 6 como app para teléfonos Android**. En iPhone se usan los portales web. Blender sigue siendo la herramienta de modelado, y la demo web (Three.js) queda como prototipo que validó el diseño. Proyecto y resultados en el teléfono de referencia: [game/unity/README.md](../game/unity/README.md).
>
> **Decisión del kinder:** todo el juego es en primera persona. No hace falta modelo de la maestra; sí se ve quién atiende (Rosi, la bibliotecaria) y, más adelante, los alumnos.

## 1. Recomendación tecnológica

**Three.js con React Three Fiber (R3F)**, dentro de la misma web app de Near By Paradise.

| Pieza | Herramienta | Para qué |
|---|---|---|
| Motor 3D | Three.js + React Three Fiber | Render WebGL2 / WebGPU con la misma base React del resto de la app |
| Utilidades | drei | Cámaras, cargadores, textos 3D, entornos, `useGLTF`, `Instances` |
| Colisiones y rutas | Rejilla A* propia sobre el layout que exporta Blender (en la demo); Rapier / recast si se necesita física real | Que la maestra no atraviese paredes y que «Caminar ahí» esquive estantes |
| Cámara | Primera persona: mirar arrastrando, WASD / joystick táctil, tocar para ir | Igual en PC y celular |
| Interfaz en el juego | HTML sobre el canvas (React) | Computadora del mostrador, buscador, avisos, menús |
| Audio | Howler.js | Ambiente, pasos, puertas, risas de los niños |
| Animación de UI | Motion | Las mismas transiciones del resto de la plataforma |
| Arte | Blender controlado por scripts de Python → glTF (Meshopt/Draco, texturas KTX2) | Modelos ligeros, comprimidos y reproducibles |
| Personajes | Bibliotecaria hecha en Blender (demo); alumnos con personajes CC0 riggeados ajustados en Blender | Quien atiende y los alumnos del aula |

### Por qué no un motor tradicional

| Opción | Veredicto |
|---|---|
| **Unity (WebGL)** | Builds de 20–60 MB, carga lenta, problemas de memoria en Safari de iPhone. Login, API y reproductor tendrían que puentearse con JavaScript. |
| **Unreal** | No exporta a web. |
| **Godot 4 (web)** | Viable y open source, pero C# no exporta a web y la integración con la app React es más débil. Sería un segundo proyecto aparte. |
| **Babylon.js** | Buena alternativa: motor completo en TypeScript con editor. Lo dejaría como plan B si el equipo prefiere un editor visual. |
| **Three.js + R3F** | Mismo lenguaje, mismo repo, mismo login, mismo reproductor, mismo despliegue. Carga diferida: solo se descarga al entrar a la biblioteca. |

## 2. ¿Hay limitantes en web y móvil?

Sí. Todas tienen solución si se diseñan desde el inicio:

| Limitante | Cómo se resuelve |
|---|---|
| **Rendimiento en celulares** | Estilo low-poly caricaturesco, luz horneada en Blender (lightmaps) en vez de sombras en tiempo real, LOD, atlas de texturas. Meta: 60 fps en PC y 30–60 en celular, menos de 150 draw calls en móvil. |
| **Biblioteca "inmensa"** | Miles de DVDs con `InstancedMesh`: un solo draw call por tipo de estante o disco. Los estantes se **generan desde la base de datos**, no se modelan a mano. |
| **Memoria en Safari de iPhone** | Carga por zonas (exterior, patio, biblioteca por piso, aula). Presupuesto de unos 50 MB de texturas por zona en KTX2. |
| **Controles en primera persona** | PC: arrastrar el mouse para mirar, WASD/flechas, clic para ir o usar. Celular: arrastrar el dedo para mirar, joystick para caminar, tocar para ir o usar. Sin bloqueo del puntero: más amable para maestras que no juegan videojuegos. |
| **Recorrido largo** | Ir a la biblioteca, al pasillo, al mostrador y al aula puede tardar minutos. Habrá un botón **"Ir rápido"** con transición animada y la vista clásica de lista siempre disponible. Esto es clave para que los maestros no se frustren con prisa. |
| **Video dentro del juego** | La TV del aula muestra el video como `VideoTexture` (HLS con hls.js, o nativo en iOS). Insertar el DVD es el gesto del usuario que los navegadores exigen para reproducir con sonido. Después se pasa al reproductor propio a pantalla completa. |
| **Pantalla completa en iPhone** | Safari de iPhone no permite pantalla completa de elementos HTML (sí en iPad). Se usa un modo inmersivo propio (capa fija a toda la pantalla) y la pantalla completa nativa del `<video>` como respaldo. |
| **Primera carga** | Pantalla de carga animada con la mascota. Los assets se cachean (service worker) y la segunda visita es casi instantánea. |
| **Dispositivos viejos** | Calidad automática (baja / media / alta) según los fps medidos, y vista clásica de respaldo si no hay WebGL2. |

## 3. Mundo y niveles

| Zona | Contenido |
|---|---|
| **Exterior** | Fachada del kinder animada (bandera, árboles con viento, pájaros). Puertas que se abren al llegar el maestro o la maestra. |
| **Patio y jardín** | Árboles, jardineras, juegos. Es el trayecto entre la biblioteca y las aulas. |
| **Biblioteca, planta baja** | Mostrador atendido por **Rosi**, computadora de búsqueda usable en su monitor, «Más pedidos», libro de registro y elevador. Estantes con **carátulas de frente** (la miniatura de cada video) y un **letrero con ícono** sobre cada sección. |
| **Biblioteca, pisos 1…N** | Un piso por grupo de categorías. Pasillo = categoría, sección = subcategoría, estante y nivel = posición del video. |
| **Nivel secreto** | Al fondo de un piso, estantes que giran y esconden salas con películas y caricaturas de premio. |
| **Aula** | TV, alumnos (NPC) sentados que reaccionan con sorpresa y alegría al iniciar el video. |

### Ubicación de los videos

Al subir un video se le asigna una ubicación automática (`piso / pasillo / sección / estante`) según su categoría, subcategoría y orden. Si cambia la categoría, el video "se muda" de estante solo. La computadora del mostrador consulta la API y dibuja una **ruta luminosa en el piso** hasta el pasillo indicado.

## 4. Flujo principal

1. El maestro llega al exterior del kinder y entra por las puertas.
2. Va al mostrador y usa la computadora: busca un título o elige uno de «Más pedidos».
3. La computadora le indica **piso, pasillo, sección y estante**, y aparece la ruta en el piso.
4. Camina al pasillo (o toma el elevador al piso indicado) y toma el DVD del estante.
5. Regresa al mostrador y **Rosi anota el préstamo** (le dice la fecha de devolución).
6. Camina a su aula atravesando el jardín.
7. Se acerca a la TV e inserta el DVD; los alumnos reaccionan con asombro.
8. El video pasa a pantalla completa y comienza a reproducirse.
9. Puede repetir el ciclo sin límite y llevar de 1 a N DVDs por viaje.
10. **Devuelve los DVDs con Rosi.** Si se pasan de su fecha, su grupo recibe un **reto** (ver sección 5 bis).

## 5 bis. Devoluciones y retos de responsabilidad

Objetivo: que los **alumnos** aprendan a ser responsables con lo que se les presta.

Reglas implementadas en la demo (**por validar con el kinder**):

- Cada préstamo dura **3 días** y vence al final de ese día.
- Si un DVD sigue prestado después de su fecha, o se devuelve tarde, se asigna **un reto** al grupo de la maestra (uno por DVD, una sola vez).
- Mientras haya retos sin cumplir, Rosi **no presta más DVDs**. Devolver siempre se puede.
- Los retos los cumplen los alumnos en el salón; la maestra los marca como cumplidos en «Mis préstamos».
- Rosi avisa al entrar si hay retos pendientes, y el HUD muestra un contador.

**Los retos reales los definirá el kinder.** Los de la demo son ejemplos marcados como tales y se cambian en `game/web/src/game/retos.ts`.

Preguntas para el kinder: ¿3 días está bien o se mide en días hábiles? ¿Un reto por DVD o uno por retraso? ¿Quién confirma que se cumplió: la maestra o dirección?

## 5. Salas secretas y pistas

Para entrar a una sala secreta el maestro necesita reunir pistas. **Decisión del kinder: todas las pistas viven dentro del juego.**

- El kinder 3D tiene zonas con pistas escondidas: juegos, salones, sanitarios, jardineras, etc.
- Los alumnos miran la pantalla (TV o proyector) y le dicen al maestro dónde buscar. El maestro camina hasta ahí y la pista se revela con una animación.
- Cada sala secreta pide un conjunto de pistas; algunas zonas pueden tener un minidesafío (contar objetos, colores, sonidos de animales) antes de soltar la pista.
- Las pistas cambian de lugar entre rondas para que el juego no se gaste.
- Avance por grupo o salón: lo que un grupo descubre no se le revela a otro.

Modelo de datos: `challenges`, `clues` (zona, posición y desafío), `unlock_rules` y `group_progress`.

## 6. Datos que el juego agrega al backend

| Tabla | Uso |
|---|---|
| `library_locations` | Piso, pasillo, sección, estante y nivel de cada video |
| `loans` | Préstamo: maestro, grupo, video, fecha, vencimiento, fecha de devolución. Alimenta «Más pedidos» |
| `retos`, `group_retos` | Catálogo de retos (lo define el kinder) y retos asignados a cada grupo, con su estado |
| `challenges`, `clues`, `unlock_rules`, `group_progress` | Salas secretas y pistas |
| `player_prefs` | Sensibilidad de la vista, calidad gráfica, «Ir rápido» activado |

## 7. Arte y calidad "profesional"

**Decisión del kinder: todo el arte se hace en Blender, sin contratar artistas.** Claude lo construye y controla por medio de scripts de Python (`bpy`) que corren Blender sin interfaz:

```
game/blender/
├── lib/            # utilidades comunes: materiales, paleta, exportación
├── exterior.py     # fachada del kinder, puertas, bandera, árboles
├── patio.py        # jardín, jardineras, juegos
├── biblioteca.py   # mostrador, computadora, estantes modulares, elevador
├── aula.py         # salón, TV, mesas, sillas
└── build_all.py    # genera todos los .glb
```

Pipeline:
1. `blender --background --python game/blender/build_all.py` modela, asigna materiales con la paleta de Near By Paradise, hornea la iluminación y exporta `.glb`.
2. `gltf-transform` comprime (Meshopt / Draco, texturas KTX2) y deja los modelos en la carpeta de assets del juego.
3. Todo es reproducible: cambiar un color o una medida y volver a correr el script regenera el mundo.

Alcances y límites honestos:
- **Escenarios y objetos** (edificios, estantes, muebles, árboles, DVDs): se construyen bien por código en estilo low-poly caricaturesco, que además es el que mejor rinde en celulares.
- **Personajes animados** (maestro o maestra y alumnos): modelar, riggear y animar humanos por código es lo más difícil. La recomendación es partir de personajes CC0 ya riggeados (p. ej. Quaternius) y ajustarlos en Blender por script: colores, ropa, proporciones.
- **Pulido:** iluminación horneada, partículas, sonido, animaciones de reacción de los niños y cinemáticas cortas.

## 8. Plan de la demo

> **Estado (entrega 2):** primera persona en PC y celular; exterior y planta baja; Rosi atendiendo; carátulas y letreros de sección; computadora usable en su monitor; préstamos, devoluciones y retos con fecha (guardados en el navegador); elevador solo con puertas. Cómo correrla: [game/README.md](../game/README.md).

Alcance mínimo para mostrar al kinder:
- Exterior con puertas animadas y entrada a la biblioteca.
- Planta baja con mostrador, computadora de búsqueda (datos de ejemplo) y ruta al pasillo.
- Un piso extra con elevador.
- Tomar el DVD, registrar el préstamo y caminar al aula por el jardín.
- Insertar el DVD, reacción de los alumnos y paso a pantalla completa.
- Controles: tocar para caminar (móvil) y clic o WASD (PC), botón «Ir rápido».

Medición en la demo: fps y tiempo de carga en los celulares y tablets reales del kinder.

## 9. Preguntas abiertas

- ¿Cuántos pisos y cuántos videos esperan en un año? (define la escala de la biblioteca)
- ¿Qué dispositivos se usan en el aula (TV con PC, tablet, proyector)?
