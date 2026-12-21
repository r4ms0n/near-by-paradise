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
| Juego | Phaser 3 (o PixiJS) embebido en la web | Táctil + mouse, responsivo |
| App móvil | React Native (Expo) | Nativa, Android + iOS, comparte tipos con la web |

## Despliegue

- TrueNAS SCALE 24.10+ usa Docker para apps; en 25.04+ se instalan *Custom Apps* con `docker-compose`.
- Los contenedores montan los datasets ZFS directamente (host path).
- CI/CD: GitHub Actions construye imágenes y despliega por Tailscale a UAT / PRE-PROD / PROD.
- Respaldos: `pg_dump` programado + snapshots ZFS replicados al laboratorio.

## Modelo de datos (borrador)

- `users`, `roles` (`ADMIN`, `PROFESOR`)
- `categories` (color, ícono, `parent_id`)
- `media_items` (video: estado de procesamiento, duración, rutas HLS)
- `tags`, `media_tags` (hashtags, muchos a muchos)
- `albums`, `photos`
- `watch_progress` (retomar reproducción)
- Juego (fase 3): `challenges`, `clues`, `unlock_rules`, `group_progress`

## Riesgos y consideraciones

1. **iOS**: distribución vía TestFlight requiere Apple Developer (99 USD/año); Android basta con APK. Cada dispositivo necesita cliente Tailscale.
2. **Fotos de menores**: LFPDPPP (México, 2025). Requiere aviso de privacidad y consentimiento de padres; técnicamente se eliminan metadatos GPS y nada se expone fuera de Tailscale.
3. **Derechos de contenido**: el kinder debe tener derecho de uso de películas/caricaturas que suba.
4. **Hardware**: la transcodificación es intensiva en CPU; con iGPU Intel (QuickSync) FFmpeg acelera mucho.
