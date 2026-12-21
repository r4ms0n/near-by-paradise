# Requerimientos

## Funcionales

1. **Inicio de sesión** para profesores y administrativos.
2. **Administrativo** puede:
   - Subir y borrar videos.
   - Crear categorías.
   - Subir imágenes y gestionar álbumes del centro y sus actividades.
3. **Álbumes**: se pueden recorrer y el álbum seleccionado se puede ver en modo carrusel.
4. **Profesor** explora categorías y reproduce videos para los niños.
5. **Etiquetas** tipo hashtag por video (ej. `#EDUCACION`, `#DIVERSION`).
6. **Reproductor de video propio** y personalizado.
7. **App móvil nativa** para gestión de contenido.
8. **Almacenamiento** en NAS TrueNAS; la web consume desde ahí.
9. Interfaz **viva, animada e interactiva**, accesible desde móvil y PC.

## A futuro

- **Minijuego de la biblioteca**: el maestro elige videos desde estantes; existe una puerta secreta que los niños descubren resolviendo desafíos para desbloquear películas/caricaturas como premio. Factible con Phaser 3 en la misma web.

## No funcionales

- Desplegado sobre TrueNAS SCALE (Docker).
- Acceso a la red mediante Tailscale.
- PostgreSQL como base de datos; Spring Boot como backend.
- Ambientes UAT y PRE-PROD en el laboratorio Proxmox.

## Pendiente de confirmar con el kinder

- Versión de TrueNAS y hardware (CPU, RAM, GPU/iGPU).
- Número de profesores y dispositivos concurrentes.
- Volumen aproximado de video.
- Dispositivos móviles: ¿iPhone, Android o ambos?
