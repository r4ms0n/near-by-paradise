# Arquitectura

## Decisión base: desarrollo propio, no fork de Jellyfin

Jellyfin (C#/.NET, GPL) está pensado como media center; su modelo no cubre roles admin/profesor, álbumes con carrusel, hashtags ni el juego de la biblioteca. Usarlo como backend headless implicaría dos sistemas de usuarios y dos bases de datos. Lo valioso de Jellyfin (transcodificación y streaming) viene de **FFmpeg**, que usamos directamente.

## Diagrama general

```
 Profesores / Admin (PC, tablet, móvil)  ── Tailscale ──┐
                                                         ▼
┌──────────────────── TrueNAS SCALE (Docker / Apps) ─────────────────────┐
│  Caddy o Nginx (proxy, TLS, entrega de HLS e imágenes con URL firmada) │
│      ├── Web app (React SPA / PWA)                                     │
│      └── API Spring Boot ── PostgreSQL                                 │
│              └── Worker de medios (FFmpeg + libvips, cola de tareas)   │
│  Datasets ZFS:  /media/videos  /media/hls  /media/fotos  /backups      │
└────────────────────────────────────────────────────────────────────────┘
```

## Stack

| Capa | Tecnología | Motivo |
|---|---|---|
| Backend | Spring Boot 4 + Java 25 (LTS), Spring Security (JWT + refresh), Flyway | Robusto, conocido, útil para el diplomado |
| Base de datos | PostgreSQL 16+ con `pg_trgm` y full-text search | Búsqueda por título y hashtag sin motor extra |
| Cola de tareas | JobRunr (persistido en Postgres) | Transcodificación en segundo plano sin Redis/RabbitMQ |
| Video | FFmpeg → HLS (360p/720p/1080p), miniaturas, sprites de vista previa | Reproducción fluida en cualquier dispositivo |
| Subidas | Protocolo tus (reanudable) | Videos grandes desde el celular sin reiniciar |
| Imágenes | libvips / Thumbnailator, variantes WebP, **eliminación de EXIF/GPS** | Rendimiento y privacidad de menores |
| Frontend | React + Vite + TypeScript, TanStack Query, Tailwind | Ecosistema maduro para animación |
| Animación | Motion (UI), Rive / Lottie (mascota y personajes) | Interfaz viva e interactiva |
| Reproductor | Vidstack (headless, MIT) + hls.js con UI propia | Lógica resuelta, diseño 100% propio |
| Carrusel | Embla Carousel | Ligero y táctil |
| Juego 3D | Three.js + React Three Fiber, drei, Rapier, recast-navigation | 3D en web y móvil con el mismo stack; ver [juego-biblioteca.md](juego-biblioteca.md) |
| Editor de miniaturas | Konva (canvas) en la web y en la app móvil | Capas arrastrables y plantillas por portal |
| App móvil | React Native (Expo) | Nativa, Android + iOS, comparte tipos con la web |

## Despliegue

- TrueNAS SCALE 24.10+ usa Docker para apps; en 25.04+ se instalan *Custom Apps* con `docker-compose`.
- Los contenedores montan los datasets ZFS directamente (host path).
- CI/CD: GitHub Actions construye imágenes y despliega por Tailscale a UAT / PRE-PROD / PROD.
- Respaldos: `pg_dump` programado + snapshots ZFS replicados al laboratorio.

## Dos portales en una sola plataforma

Near By Paradise (NBP) y Near By Explode (NBE) comparten backend, base de datos, reproductor, worker de medios y app móvil. Lo que cambia es el **portal** al que pertenece cada contenido y el tema visual.

- Columna `portal` (`NBP` | `NBE`) en categorías, videos, etiquetas y álbumes.
- Todas las consultas de la API filtran por el portal activo de la sesión; un video de NBE nunca aparece en NBP.
- Permisos por portal: un usuario puede ser `VIEWER` o `ADMIN` en cada portal de forma independiente (ej. dirección administra NBE, coordinación administra NBP).
- El switch del login define el portal de la sesión; se puede cambiar sin volver a iniciar sesión si el usuario tiene acceso a ambos.
- Frontend: un solo código con temas por portal mediante variables CSS (tokens). NBP tiene modo crema / noche; NBE es siempre oscuro.

## Generador de miniaturas

1. **Al subir un video**, el worker extrae 8 fotogramas candidatos con FFmpeg: detección de cambios de escena (`select='gt(scene,0.4)'`) y filtro `thumbnail`, descartando cuadros negros o borrosos. Los califica por nitidez y brillo y marca el recomendado.
2. **Miniatura automática**: con el cuadro recomendado y la plantilla por defecto del portal, para que ningún video quede sin portada.
3. **Editor** (web y app móvil, Konva): elegir fotograma o cualquier segundo, plantilla, texto, color, etiqueta y sticker. Vista previa en la tarjeta real.
4. **Exportación**: WebP 1280×720 y 640×360 a `/media/thumbs/{portal}/`; la API asigna la miniatura al video. Se guarda la "receta" (JSON de capas) para poder reeditarla después.

## Modelo de datos (borrador)

- `users`, `portal_roles` (usuario × portal × rol `VIEWER` | `ADMIN`)
- `categories` (portal, color, ícono, `parent_id`)
- `media_items` (portal, estado de procesamiento, duración, rutas HLS)
- `tags`, `media_tags` (hashtags por portal, muchos a muchos)
- `albums`, `photos` (portal)
- `thumbnails` (video, fotograma, receta JSON, rutas WebP)
- `watch_progress` (retomar reproducción), `completions` (cursos terminados en NBE)
- `user_prefs` (tema crema / noche, portal por defecto)
- Biblioteca 3D: `library_locations`, `loans`, `challenges`, `clues`, `unlock_rules`, `group_progress`, `player_prefs`

## Riesgos y consideraciones

1. **iOS**: distribución vía TestFlight requiere Apple Developer (99 USD/año); Android basta con APK. Cada dispositivo necesita cliente Tailscale.
2. **Fotos de menores**: LFPDPPP (México, 2025). Requiere aviso de privacidad y consentimiento de padres; técnicamente se eliminan metadatos GPS y nada se expone fuera de Tailscale.
3. **Derechos de contenido**: el kinder debe tener derecho de uso de películas/caricaturas que suba.
4. **Hardware**: la transcodificación es intensiva en CPU; con iGPU Intel (QuickSync) FFmpeg acelera mucho.
5. **Biblioteca 3D en celulares**: el rendimiento y la memoria de Safari en iPhone marcan el presupuesto de arte. Se mide en los dispositivos reales del kinder durante la demo.
6. **Arte 3D**: se construye en Blender por scripts de Python, sin artistas externos. Los escenarios salen bien por código; los personajes animados parten de modelos CC0 riggeados.
