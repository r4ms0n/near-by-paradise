# Near By Paradise

Plataforma multimedia educativa para preescolar: videos didácticos, películas, álbumes de fotos del centro y juegos infantiles, todo organizado por categorías y con una experiencia viva, animada y tematizada para niños.

> Estado: **Fase 0 — Diseño y arquitectura**

## Documentación

- [Propuesta de arquitectura](docs/arquitectura.md)
- [Identidad visual y paleta](docs/identidad-visual.md)
- [Requerimientos](docs/requerimientos.md)
- [Roadmap](docs/roadmap.md)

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
