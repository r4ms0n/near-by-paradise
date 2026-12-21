# Requerimientos

La plataforma tiene **dos portales** con un solo inicio de sesión:

| Portal | Para quién | Contenido |
|---|---|---|
| **Near By Paradise (NBP)** | Niños, a través del profesor | Material didáctico, caricaturas, películas, álbumes del centro, biblioteca 3D |
| **Near By Explode (NBE)** | Profesores y dirección | Capacitación, mejores prácticas, normativa, álbumes de formación |

## Funcionales

### Comunes a ambos portales

1. **Inicio de sesión** para profesores y administrativos, con un **switch de portal** (Niños / Dirección) en la pantalla de acceso.
2. **Administrativo** puede, en cada portal en el que tenga permiso:
   - Subir y borrar videos.
   - Crear categorías.
   - Subir imágenes y gestionar álbumes.
3. **Categorías** con subcategorías, color e ícono.
4. **Etiquetas** tipo hashtag por video (ej. `#EDUCACION`, `#DIVERSION`, `#MEJORESPRACTICAS`).
5. **Álbumes** que se pueden recorrer y ver en modo **carrusel**.
6. **Reproductor de video propio** y personalizado (un componente con variantes por portal).
7. **Generador de miniaturas** para videos de ambos portales:
   - Fotogramas sugeridos automáticamente al subir el video.
   - Editor con plantillas por portal, texto, color, etiqueta y sticker.
   - Exportación WebP a la NAS; miniatura automática si nadie la edita.
8. **App móvil nativa** para gestión de contenido (subidas, álbumes, miniaturas).
9. **Almacenamiento** en NAS TrueNAS; la web consume desde ahí.
10. Interfaz **viva, animada e interactiva**, accesible desde móvil y PC.

### Near By Paradise

11. **Fondo crema o noche (oscuro)** para no deslumbrar a quien prepara clase o sube contenido de noche. Botón en la barra; por defecto sigue el sistema y cambia a noche después de las 7 p. m.
12. **Profesor** explora categorías y reproduce videos para los niños.
13. Reproductor con **bloqueo de controles** para niños.

### Near By Explode

14. **Paleta oscura**: fondo oscuro con amarillo miel y café lodo.
15. Contenido de dirección para profesores: mejores prácticas, capacitación, normativa, bienestar.
16. Reproductor con velocidad de reproducción y «marcar como completado».

### Biblioteca 3D (modo juego, NBP)

Detalle completo en [juego-biblioteca.md](juego-biblioteca.md).

17. Experiencia **3D tipo videojuego** en web y móvil: exterior animado del kinder, entrada por las puertas, biblioteca navegable.
18. Biblioteca **inmensa con varios pisos y elevador**. Cada video tiene piso, pasillo, sección y estante.
19. **Computadora en el mostrador** para buscar un título o elegir de «Más pedidos»; indica la ubicación y marca la ruta.
20. Flujo: tomar el DVD → Rosi anota el préstamo en el mostrador → caminar al aula por el jardín → insertar el DVD en la TV → reacción de los alumnos → reproducción a pantalla completa.
21. Préstamos **sin límite**, de 1 a N videos por viaje.
22. **Nivel secreto**: estantes ocultos al fondo que esconden salas con películas y caricaturas de premio.
23. **Pistas dentro del juego** para abrir las salas secretas: escondidas en zonas del kinder 3D (juegos, salones, sanitarios, jardineras); los alumnos ayudan al maestro a encontrarlas.
24. **Demo** del recorrido para presentarla al kinder.
25. **Arte 3D hecho en Blender**, sin contratar artistas externos.
26. Todo el juego en **primera persona**.
27. En los estantes, cada DVD muestra su **miniatura como carátula**; cada sección tiene un **ícono alusivo**.
28. La **computadora del mostrador es usable** dentro del juego.
29. **Alguien atiende el mostrador** (Rosi, la bibliotecaria) y se le ve.
30. Los DVDs se **devuelven**; si no, el maestro recibe **retos que cumplen sus alumnos**, para concientizarlos de ser responsables. **Los retos los define el kinder.**

## No funcionales

- Desplegado sobre TrueNAS SCALE (Docker).
- Acceso a la red mediante Tailscale.
- PostgreSQL como base de datos; Spring Boot como backend.
- Ambientes UAT y PRE-PROD en el laboratorio Proxmox.
- Juego 3D: 60 fps en PC y 30–60 en celular, carga por zonas, calidad automática.

## Pendiente de confirmar con el kinder

- Versión de TrueNAS y hardware (CPU, RAM, GPU/iGPU).
- Número de profesores y dispositivos concurrentes.
- Volumen aproximado de video (define la escala de la biblioteca 3D).
- Dispositivos móviles: ¿iPhone, Android o ambos?
- Qué dispositivos hay en el aula (TV con PC, tablet, proyector).
- Quién administra Near By Explode (¿solo dirección?) y si todo profesor ve NBE.
- Retos de responsabilidad: la lista real, la duración del préstamo y quién confirma que se cumplió un reto.
