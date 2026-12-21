# Near By Paradise

Plataforma multimedia para preescolar con dos portales:

- **Near By Paradise:** videos didácticos, películas, álbumes del centro y una biblioteca 3D tipo videojuego para los niños.
- **Near By Explode:** formación y mejores prácticas para profesores, administrada por dirección.

> Estado: **Fase 0 — Diseño y arquitectura**

## Documentación

- [Requerimientos](docs/requerimientos.md)
- [Propuesta de arquitectura](docs/arquitectura.md)
- [Identidad visual y paletas](docs/identidad-visual.md)
- [Biblioteca 3D (modo juego)](docs/juego-biblioteca.md) — demo jugable en [game/](game/README.md)
- [Roadmap](docs/roadmap.md)
- [Wireframes Fase 0](docs/wireframes/index.html) — navegables; abrir el archivo en el navegador

## Estructura del repositorio (planeada)

```
near-by-paradise/
├── backend/        # API Spring Boot 4 + Java 25
├── web/            # SPA React + Vite + TypeScript (PWA)
├── mobile/         # App de gestión React Native (Expo)
├── worker/         # Procesamiento de medios (FFmpeg / libvips)
├── deploy/         # docker-compose por ambiente (dev, uat, preprod, prod)
└── docs/           # Arquitectura, diseño y decisiones (ADR)
```

## Ambientes

| Ambiente | Dónde | Propósito |
|---|---|---|
| DEV | Equipo local | Desarrollo |
| UAT | Laboratorio Proxmox | Pruebas de aceptación |
| PRE-PROD | Laboratorio Proxmox (TrueNAS virtual) | Réplica del montaje real |
| PROD | TrueNAS SCALE del kinder | Producción, acceso vía Tailscale |
