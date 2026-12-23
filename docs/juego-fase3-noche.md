# Juego · Fase 3 — Modo noche (infiltración)

Requerimientos del usuario (21 de diciembre de 2026), en estilo GTA, y las decisiones tomadas para implementarlos. El 22 de diciembre de 2026 se decidió construirla **antes** del backend de la Fase 1; lo que depende de cuentas (sueldo, medallas, reactivar desde dirección) se conecta después. Lo que falta está en [juego-pendientes.md](juego-pendientes.md).

## 1. Lo que se pidió

1. **De noche el kinder está vacío** y cerrado. El maestro debe **infiltrarse** desde afuera: carretera principal, callejones y edificios vecinos.
2. **Entrada secreta por un costado** del kinder, donde hay una **obra en construcción**. El maestro debe descubrirla **sin pistas** explícitas.
3. **Juego sin pistas:** nada de flechas ni avisos de «ve aquí». Los indicios están en el mundo y son de **nivel adulto**: observar, deducir, cruzar información.
4. **Travesuras pesadas de noche:** dañar muebles, embarrar lodo en libros y en la resbaladilla, pintar las paredes, descomponer los grifos, rasgar vestuarios y ensuciar a propósito.
5. **Puertas con llave:** la biblioteca está cerrada. Las llaves están en **dirección**, y para entrar a dirección hay un **easter egg secreto**.
6. **Videos:** de día se reproducen en el aula con los niños en clase. De noche, el maestro debe descubrir cómo abrir la sala audiovisual y **cerrarla con llave por dentro**, porque hay una vigilanta que da rondines.
7. **Vigilanta y policía** con su propia lógica: rondines, ruidos, linterna e investigación.
8. **Si lo descubren:** lo corren y pierde sus accesos. Solo el directivo los restablece desde el panel de administración.
9. **Si escapa sin ser visto:** gana una **medalla** y un **aumento de sueldo** dentro del juego.
10. **Tienda** con el dinero del juego: cosas que faciliten el acceso nocturno, mejoras para el kinder y cosméticos para los niños.

## 2. Decisiones (21 de diciembre de 2026)

| Tema | Decisión |
|---|---|
| Castigo al ser descubierto | **Solo dentro del juego.** Pierde llaves, modo noche, tienda, sueldo y medallas. La plataforma de videos y los portales **no se tocan**. Dirección lo reactiva desde el panel de administración. |
| Mapa de la infiltración | **Seguridad inventada.** El kinder se parece por fuera, pero entradas, cerraduras, ubicación de llaves, la obra, el easter egg y las rutas de la vigilanta son ficticias. No corresponden a la escuela real, para que la app no sirva de guía para meterse al kinder real. |
| Quién lo juega | **Solo maestros adultos** (sesión de maestro). Los niños ven el juego de día. |
| Orden | Bugs → pase de realismo → personas (J3) → modo noche → backend y web de la Fase 1 (cambió el 22 de diciembre). |
| Dinero | **Solo moneda del juego**, sin compras con dinero real. |

## 3. Lineamientos de contenido (obligatorios)

- **Sin violencia contra personas.** Ni armas, ni golpes, ni persecuciones con daño. Ser descubierto solo termina la noche y aplica el castigo del juego.
- **Destrozos estilo caricatura:** lodo, pintura, cosas rotas que se ven chistosas, no destrucción realista. Nada ofensivo en las pintas de las paredes (son garabatos, formas y colores; no hay texto libre del jugador).
- **Sin personas reales** como vigilanta o policía, y sin nombres reales.
- **Clasificación estimada del modo noche:** PEGI 7 a 12 (tensión, sigilo, travesuras). El modo de día se mantiene apto para todo público.
- **Seguridad del kinder real:** ningún dato de la escuela real (planos, cerraduras, horarios del personal, cámaras) entra al modo noche.

## 4. Diseño propuesto

### Mundo exterior
- **Carretera principal** frente al kinder: autos estacionados, faroles y tráfico de noche esporádico.
- **Callejones, bardas, techos y edificios vecinos:** una tienda cerrada, una casa y la obra en construcción a un costado.
- Con carga por zonas: el exterior es una zona más y se carga y descarga como los edificios.

### Ciclo de la noche
1. **Entrar:** del exterior al terreno del kinder, sin ser visto.
2. **Moverse dentro:** las puertas tienen llave. La vigilanta hace rondines (rutas y horarios con variación aleatoria). Hay que esconderse, cerrar puertas y no hacer ruido.
3. **Objetivos de la noche** (los elige el maestro): travesuras, reproducir el video en la sala audiovisual, conseguir las llaves, descubrir secretos.
4. **Salir sin ser visto** → medalla y aumento de sueldo. Si lo ven → la noche termina y se aplica el castigo.
5. **A la mañana siguiente** los destrozos siguen ahí: el personal de día los encuentra. Esto conecta con el director de eventos, la evidencia y los testigos de la Fase 2: el modo de día aprende de lo que pasó de noche.

### Vigilanta y policía
- **Vigilanta:** se reutiliza el sistema de testigos (`Testigos.cs`), ahora con linterna (cono de visión que ilumina) y oído.
  - Estados: rondín → oye algo → investiga → busca → vuelve. Si **ve** al maestro, lo descubre.
  - Revisa puertas: si encuentra una abierta que debería estar cerrada, sospecha y busca.
- **Policía:** solo llega si salta una alarma (por ejemplo, romper un vidrio o tocar el timbre de noche). Patrulla el exterior con faros y sirena. Si llega, la búsqueda se vuelve más difícil.

### Travesuras de noche (sistema de daño)
- Cada objeto rompible tiene estados: **intacto → dañado → roto**, más estados de **suciedad** (lodo, pintura). Se ven con texturas, calcas y modelos alternos.
- Ejemplos: grifo descompuesto que gotea o chorrea, libro con lodo, resbaladilla embarrada, pared pintada, vestuario rasgado y silla rota.
- Cada travesura hace **ruido** (la vigilanta la puede oír) y deja **evidencia** para el día siguiente.

### Secretos y «sin pistas»
- Principio: **la información está en el mundo**. Horarios pegados en un pizarrón, una nota en un escritorio, un patrón que se repite, algo que solo se ve a cierta hora, la obra con un tablón suelto.
- Dificultad de **adulto**: deducir, combinar dos lugares distintos, recordar algo visto de día.
- **No hay sistema de pistas en pantalla.** La solución completa (walkthrough) se guarda **fuera del repo**, en la carpeta privada de recursos, y Claude no la revela hasta que el usuario diga que lo descubrió.
- En el código, los secretos se definen como datos (qué activa qué) en un archivo aparte, para no arruinarle el descubrimiento al usuario al revisar los cambios.

### Economía
- **Sueldo** en moneda del juego. Aumento por cada noche limpia (sin ser visto) y medallas por logros.
- **Tienda:**
  - Mejoras de acceso nocturno: linterna con filtro rojo, calzado silencioso, mochila.
  - Mejoras para el kinder: juegos nuevos, muebles, plantas.
  - Cosméticos para los niños: uniformes, mochilas y gorros.
- El sueldo, el inventario y las medallas se guardan en el **servidor**: el juego no puede inventarse dinero.

### Dependencias del backend (Fase 1)
- Cuentas y roles (directivo y maestro) y sesión del juego con el mismo usuario de la plataforma.
- **Estado del juego por maestro:** activo o suspendido, sueldo, medallas, inventario y progreso de secretos.
- **Panel de dirección:** ver suspensiones del juego, con motivo, noche y quién lo vio, y reactivar.
- Antitrampa: el servidor valida las recompensas (tiempos mínimos, una por noche) y guarda la bitácora.

## 5. Plan por entregas (borrador)

| Entrega | Alcance |
|---|---|
| F3.1 | Exterior (carretera, callejones, edificios, obra), modo noche con puertas con llave, inventario de llaves |
| F3.2 | Vigilanta con linterna y rondines, esconderse, puertas que la vigilanta revisa |
| F3.3 | Sistema de daño y suciedad, travesuras nocturnas, evidencia al día siguiente |
| F3.4 | Secretos (entrada por la obra, easter egg de dirección, llaves de la biblioteca, sala audiovisual con llave) |
| F3.5 | Policía, alarmas, medallas, sueldo y tienda conectados al backend, y panel de dirección para reactivar |

## 6. Preguntas pendientes

- ¿Qué hace exactamente el maestro con el video de noche, y qué gana?
- ¿Cuánto dura una noche jugable (por ejemplo, de 22:00 a 5:00 del reloj del juego)?
- ¿Las suspensiones del juego vencen solas después de un tiempo, o solo dirección las levanta?
