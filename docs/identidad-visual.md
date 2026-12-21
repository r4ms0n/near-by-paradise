# Identidad visual

Dos portales con identidad propia y la misma estructura de pantallas.

## Near By Paradise (niños)

### Paleta base

| Nombre | Hex | Uso |
|---|---|---|
| Cielo Paraíso | `#3DA5F5` | Primario, navegación |
| Sol Dorado | `#FFC93C` | Acentos, estrellas, premios |
| Fresa Coral | `#FF6B6B` | Botón play, llamadas a la acción |
| Selva Menta | `#5BC17F` | `#EDUCACION`, éxito |
| Lila Nube | `#A78BFA` | Juegos, magia, puerta secreta |
| Mango | `#FF9F45` | `#DIVERSION`, álbumes |
| Tinta Búho | `#2B2D42` | Texto principal en tema crema |
| Noche Estrellada | `#1B1E3C` | Modo cine, reproductor |

Texto sobre chips de color: usar el tono más oscuro de la misma familia (ej. `#0E3B20` sobre Selva Menta).

### Temas de fondo

Los maestros preparan clase y suben contenido de noche, así que el fondo nunca es blanco puro.

| Token | Crema | Noche |
|---|---|---|
| Fondo | `#FFF8EC` | `#0E0F13` |
| Superficie (tarjetas) | `#FFFDF8` | `#181A21` |
| Superficie 2 | `#FFF3DF` | `#20232C` |
| Texto | `#2B2D42` | `#F1EDE4` |
| Texto secundario | `#5D5A4F` | `#A9A6B4` |
| Líneas | `#F1E6D0` | `#262934` |

- El tema se elige con el botón ☀️/🌙 de la barra y se recuerda por usuario.
- Por defecto sigue el modo del sistema y pasa a **noche** después de las 7 p. m.
- En noche, el login cambia el cielo de día por luna y estrellas; las categorías conservan su color.

### Tipografía

- **Títulos:** Fredoka (Google Fonts, OFL)
- **Texto:** Nunito (Google Fonts, OFL)

### Mascota (pendiente)

Personaje guía (propuesta: tucán o nube con cara) que saluda, celebra logros, aparece al pausar videos y guía en la biblioteca 3D. Se animará con Rive.

## Near By Explode (dirección y profesores)

Siempre oscuro, cálido y sobrio: amarillo miel y café lodo.

| Nombre | Hex | Uso |
|---|---|---|
| Miel | `#E3A832` | Primario, botones, progreso |
| Ámbar | `#C98A2E` | Acentos, categorías |
| Lodo | `#7D5E40` | Categorías, etiquetas |
| Arcilla | `#A3774F` | Categorías, logo |
| Tostado | `#D8C09A` | Categorías claras |
| Cacao | `#4A3628` | Categorías oscuras |
| Fondo | `#13100D` | Fondo general |
| Superficie | `#1D1814` | Tarjetas |
| Superficie 2 | `#28211B` | Paneles, controles |
| Texto | `#F2E8D8` | Texto principal |
| Texto secundario | `#B5A48B` | Apoyo |

Texto sobre miel, ámbar y tostado: `#2B1D08`. Texto sobre lodo, arcilla y cacao: `#F6E9D6`.

- **Títulos:** Outfit (Google Fonts, OFL), más adulta que Fredoka.
- **Texto:** Nunito.
- **Emblema:** hexágono color miel (panal). Sin mascota: en su lugar va un emblema sobrio.

## Wireframes

Prototipo navegable en [wireframes/index.html](wireframes/index.html), con 7 pantallas: inicio de sesión, inicio, categoría, reproductor, álbum, carrusel y generador de miniaturas.

Controles del visor: portal (Paradise / Explode), tema (crema / noche), rol (profesor / admin), dispositivo (escritorio / móvil) y notas de interacción.

Acceso directo por parámetros: `index.html?portal=nbe&theme=noche&device=mobile&role=profesor#inicio`.

## Principios de animación

- Todo responde al toque: rebotes suaves, escalas, partículas al completar.
- Transiciones entre pantallas con continuidad (shared layout de Motion).
- Cambio de portal y de tema animado, sin parpadeos.
- Respetar `prefers-reduced-motion`.
