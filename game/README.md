# Biblioteca 3D — demo

Demo jugable **en primera persona** de la biblioteca de Near By Paradise. Por ahora tiene el **exterior del kinder** y la **planta baja de la biblioteca**. Corre en el navegador de PC, tablet y celular.

Diseño completo: [docs/juego-biblioteca.md](../docs/juego-biblioteca.md).

## Qué se puede hacer en esta entrega

1. Llegar por la banqueta y entrar por el arco «¡Bienvenidos!». El jardín está animado: árboles, columpios, bandera, nubes, y las puertas se abren solas.
2. Entrar a la biblioteca. Rosi, la bibliotecaria, saluda desde el mostrador y sigue a la maestra con la mirada.
3. Recorrer 6 pasillos (uno por categoría) con unos 2,000 DVDs **de frente, mostrando su carátula** (la miniatura del video).
4. Ver sobre cada **sección** un letrero con su **ícono**, número y nombre (p. ej. 🥁 Ritmo, 🦕 Dinosaurios).
5. Usar la **computadora del mostrador**: el catálogo aparece **dentro del monitor 3D** y se usa con mouse, teclado o dedo. Busca por título, #etiqueta o pasillo, o elige de «Más pedidos». Te da piso, pasillo, sección (con ícono) y estante, y marca la ruta en el piso.
6. Tomar **cualquier DVD del catálogo** directo del estante (apuntando o tocándolo), no solo el que buscaste. Se ve en las manos.
7. Pedir a **Rosi** que anote el préstamo. Ella dice la fecha de devolución y no te deja salir sin anotar.
8. **Devolver** los DVDs con Rosi.
9. **Retos**: si un DVD se pasa de su fecha, el grupo recibe un reto que deben cumplir los alumnos. Mientras no se cumpla, Rosi no presta más. La maestra lo marca como cumplido en «Mis préstamos».
10. Llamar al **elevador** (los pisos 1 y 2 llegan en la siguiente entrega).

Los préstamos y retos se guardan en el navegador: siguen ahí al recargar la página.

### Controles

| | PC | Celular / tablet |
|---|---|---|
| Mirar | Arrastrar con el mouse | Arrastrar con el dedo |
| Caminar | W A S D o flechas (← → giran) | Joystick abajo a la izquierda |
| Ir a un lugar | Clic en el piso, puerta u objeto | Tocar el piso, puerta u objeto |
| Usar / tomar | Apuntar con la mira + **E**, o clic | Botón amarillo o tocar |
| Cerrar ventanas | **Esc** | ✕ |

### Herramientas de la demo (menú **?**)

- **Adelantar 4 días**: para probar vencimientos y retos sin esperar días reales.
- **Reiniciar demo**: borra préstamos y retos guardados.

## Los retos los define el kinder

Los retos actuales son **ejemplos** y en el juego aparecen marcados así. Para poner los reales basta con editar [web/src/game/retos.ts](web/src/game/retos.ts). Las reglas de préstamo (días, bloqueo) están en [web/src/game/loans.ts](web/src/game/loans.ts) y tienen sus pruebas.

## Estructura

```
game/
├── blender/                 # todo el arte 3D, generado por código
│   ├── lib/nbp.py           # paleta, primitivas, unión por material, exportación
│   ├── exterior.py          # fachada, puertas, jardín, juegos, bandera, nubes, banqueta
│   ├── biblioteca.py        # planta baja de la demo web: estantes, mostrador, PC, registro, elevador
│   ├── bibliotecaria.py     # Rosi, solo para la demo web (en Unity la reemplaza Ivette, de personas.py)
│   ├── kinder.py            # kinder completo para Unity a escala real: patio, biblioteca, baños, salones, alberca, administración (un FBX por zona)
│   ├── calles.py            # lo de afuera: dos calles, callejones, casas abandonadas y la tienda de doña Teófila (lo usa kinder.py)
│   ├── fachada.py           # la tienda de doña Teófila por fuera, por la calle y por el callejón (lo usa calles.py)
│   ├── agua.py              # la nave de la alberca semiolímpica y el pozo de buceo (lo usa kinder.py)
│   ├── alberca_vida.py      # lo que le da vida: clase de natación, entrada y equipo de buceo
│   ├── salas.py             # libros uno por uno, sillones, torniquetes, botes, intendencia y la caja de emergencia (lo usa kinder.py)
│   ├── detalle.py           # objetos finos: empaques, bolsas, gas, caja fuerte, computadora, cortinas, el gato (lo usan kinder.py y calles.py)
│   ├── etiquetas.py         # láminas de etiquetas, carteles y pantallas, con las marcas inventadas
│   ├── rotulos.py           # qué letra lleva cada letrero: salones, dirección, biblioteca, cada negocio…
│   ├── personas.py          # personas realistas con MPFB2 (Ivette)
│   ├── texturas.py          # texturas de foto y atlas de lomos
│   ├── texturas_kinder.py   # texturas de desgaste generadas por código
│   └── build_all.py         # genera todo
└── web/                     # Vite + React + React Three Fiber
    ├── public/models/*.glb  # modelos exportados por Blender
    └── src/
        ├── generated/       # layouts exportados por Blender (colisiones, pasillos, puntos de interacción)
        ├── game/            # lógica sin 3D: rutas (A*), catálogo, carátulas, préstamos y retos, estado
        ├── scene/           # 3D: primera persona, zona, DVDs con carátula, letreros, Rosi
        └── ui/              # HUD, computadora, mostrador, préstamos y retos, joystick
```

Blender exporta dos cosas por zona: el modelo (`.glb`) y su **layout** (`.layout.json`) con obstáculos, pasillos y puntos de interacción. Las carátulas y los letreros de sección **no** se modelan: la web los dibuja desde el catálogo, porque en la app real vienen del generador de miniaturas y de las subcategorías.

## Cómo correrlo

Requisitos: Blender 5.x en `/Applications/Blender.app` (o la variable `BLENDER`) y Node 20+.

Regenerar los modelos (solo si cambias algo en `game/blender/`):

```bash
python3 game/blender/build_all.py
```

Instalar dependencias (la primera vez):

```bash
npm --prefix game/web install
```

Levantar la demo:

```bash
npm --prefix game/web run dev
```

Abre http://localhost:5180. Con `--host` también se abre desde el celular en la misma red o por Tailscale.

Pruebas y revisión de tipos:

```bash
npm --prefix game/web test
```

```bash
npm --prefix game/web run typecheck
```

En modo desarrollo existe `window.__nbp` en la consola del navegador (estado y acciones) para probar sin recorrer todo; no existe en el build de producción.

## Rendimiento

- Geometría estática unida por material desde Blender: pocos draw calls (exterior ~14k triángulos, biblioteca ~19k).
- Todas las carátulas son **una sola malla instanciada** con un atlas de texturas (cada instancia lee su propia celda), igual que las cajas y los letreros.
- En pantallas táctiles se desactivan las sombras y baja la resolución.
- Pendiente: compresión de modelos (Meshopt/KTX2) y medir fps en los dispositivos reales del kinder.

## Siguiente entrega

- Pisos 1 y 2 con el elevador funcionando.
- Trayecto por el jardín hasta el aula, la TV, la reacción de los alumnos y el paso a pantalla completa.
- Alumnos animados en el aula.
- Sonido ambiente y efectos.
