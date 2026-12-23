# Juego · Fase 2 — El kinder completo

Requerimientos del directivo (retro del 21 de diciembre de 2026, tras ver la rebanada jugable) y propuesta de diseño para implementarlos en Unity (Android). Base técnica actual: [game/unity/README.md](../game/unity/README.md).

**Propósito pedagógico:** que las maestras nuevas reconozcan las conductas reales del kinder (travesuras, accidentes, descuidos) mientras recorren el juego, sepan **a quién corresponde**, **levanten la queja en dirección**, **limpien** y **apliquen la sanción**. *Cambió el 22 y 23 de diciembre:* los niños ya no juegan y el juego es solo para adultos, de uso personal.

## 1. Requerimientos (tal como los pidió el directivo)

1. **El kinder es totalmente explorable**: pasto, juegos manipulables, easter eggs y lugares secretos.
2. **Baños públicos** para niños, niñas y maestras (además del de la biblioteca). Ahí ocurre la mayoría de las travesuras:
   - Gastar todo el rollo de papel y mojarlo.
   - Dejar los papeles sucios en el piso junto al inodoro en lugar de la basura.
   - Hacer sus necesidades en el piso, fuera del inodoro.
   - Otras problemáticas por definir.
3. **Alberca techada** con clase de natación, donde se vea a los niños tomando la clase.
   - La maestra de natación a veces manda a un niño en traje de baño a la biblioteca por un video.
   - El niño se enfría y no alcanza a llegar al baño: **Ivette, la cuidadora de la biblioteca**, encuentra charcos de orina en los pasillos.
   - También encuentra libros o discos tirados o rayados con crayones.
   - **No pasa todos los días**: debe ser un **evento aleatorio**.
4. Cuando la maestra **descubre** un accidente (baño o biblioteca) se escucha una voz femenina: **«¡Iuggg! Alguien se hizo pipí»** o **«…popo»**. Eso pasa antes de levantar la queja y limpiar.
5. **El evento debe permitir saber quién fue** (lo pidió la mesa de maestros). Sin eso no se puede sancionar a nadie.
6. **Flujo de consecuencia:**
   1. La maestra va a **dirección** a levantar la queja.
   2. **Limpia** el desastre.
   3. Lleva al niño a la **sala audiovisual** y le pone el **video del cuarto de las sentencias**. **Solo dirección tiene la clave, válida para 3 veces**, y el video se reproduce **3 veces** como sanción.
   - Es un kinder de puras **maestras**.
7. **Muebles manipulables**: lavabo, puertas, inodoro y demás. También el **timbre del receso**, porque tocarlo es otra travesura común.
8. **Travesuras en los salones**, como las de arriba.
9. **Botón de pánico de la alberca**: los niños lo presionan y la alberca se vacía.
10. **Ciclo de día y noche**, con el tiempo transcurriendo.
11. **Sonidos ambientales.**

## 2. Lineamientos de contenido (obligatorios)

El juego lo usan maestras y también niños. Además, la app se distribuye. Por eso:

- **Los accidentes se muestran por sus consecuencias, nunca el acto.** No se modela ni se anima a ningún niño desvistiéndose ni haciendo sus necesidades, ni con orina o excremento saliendo por la ropa o el traje de baño, tampoco a lo lejos.
  - Lo que sí se ve **en cámara y a distancia**: el niño **se detiene unos segundos** en un punto del pasillo o del baño sin ninguna señal (como en la vida real, no tiembla ni avisa) y luego **se va como si nada**.
  - En ese **mismo punto** aparece después la **evidencia**: charco o «popo» estilo caricatura, más el goteo normal de un niño que sale de la alberca.
  - La maestra que lo vio detenerse ahí puede relacionarlo. Lo mismo si lo ve otro testigo, o si lo registra la bitácora o la cámara del pasillo en dirección.
  - La evidencia es estilizada (caricatura), nunca realista.
- **Saber quién fue** se resuelve con **evidencia y testigos**, no mostrando el acto (ver sección 4). Como mecánica es mejor: la maestra aprende a observar.
- **Trajes de baño** de los niños: modestos y propios de clases infantiles (licra o traje completo).
- **Personajes inventados:** todo el personal del juego es inventado y sus voces son generadas (precisado el 22 de diciembre de 2026). Si algún día alguien real prestara su nombre, voz o imagen, se necesita su **consentimiento**.
- **Sin estereotipos:** las conductas se presentan como comunes en preescolar y se atienden con supervisión. No se atribuyen en el juego a la comunidad ni a su origen.
- **Para adultos** (cambió el 22 y 23 de diciembre de 2026): los niños ya no juegan, hay humor negro y se dicen groserías. Los límites de esta sección siguen igual.

## 3. Mundo

| Zona | Contenido | Interacciones |
|---|---|---|
| Entrada y jardín | Ya existe en Blender (exterior) | Puertas, bancas |
| **Patio y juegos** | Pasto, árboles, arenero, columpios, resbaladilla, sube y baja, pasamanos | Columpios empujables, pelotas, sube y baja con física |
| **Baños públicos** | Niños, niñas y maestras; cubículos, lavabos, dispensador de papel, basura | Puertas de cubículo, jalar la cadena, abrir llaves, sacar papel, tirar a la basura |
| **Salones** | Mesas, sillas, pizarrón, crayones, juguetes, TV | Objetos con física, crayones que rayan |
| **Alberca techada** | Clase de natación con niños nadando, gradas, regaderas, **botón de pánico** | Botón que vacía la alberca, toallas, flotadores |
| Biblioteca | Ya existe; **Ivette** como cuidadora | Todo lo de la rebanada actual |
| **Dirección** | Escritorio de la directora | **Levantar queja**, recibir la clave de 3 usos |
| **Sala audiovisual** | TV grande, sillas | Reproducir el video de sanción 3 veces |
| **Cuarto de las sentencias** | Cerrado con clave | Guarda el video de sanción |
| Pasillos y timbre | Timbre del receso | Tocarlo (travesura) |
| Secretos | Easter eggs y lugares ocultos | Se conectan con las salas secretas y pistas de la biblioteca ([juego-biblioteca.md](juego-biblioteca.md)) |

**Día y noche:**
- Un reloj de juego configurable, por ejemplo 1 día = 24 minutos reales.
- Horario escolar: entrada, clases, natación, receso con timbre, salida, y de noche el kinder vacío.
- Sol en tiempo real con sondas de luz, luces de lámparas de noche, y cielo y ambiente que cambian.

**Sonido ambiental** por zona y por hora:
- Patio: niños jugando y pájaros. Alberca: eco y chapoteo. Baños: goteo. Biblioteca: silencio. Noche: grillos.
- Pasos según la superficie, puertas, timbre y voces.

## 4. Eventos aleatorios y evidencia (cómo saber quién fue)

Un **director de eventos** decide al azar qué pasa, según la hora y la zona, con probabilidades configurables por dirección:

| Evento | Cuándo | Culpable | Evidencia |
|---|---|---|---|
| Encargo de la alberca a la biblioteca | Durante la clase de natación | Niño en traje de baño | Huellas mojadas; el niño no da señales |
| Accidente en un pasillo de la biblioteca | Durante el encargo, al azar | Ese niño | Se le ve a lo lejos detenerse unos segundos en el pasillo y seguir; en ese punto queda el charco. Lo encuentra Ivette o la maestra; testigos, bitácora y cámara del pasillo |
| Libros o discos tirados o rayados | Cualquier visita infantil | El niño que estuvo ahí | Crayón del color del niño, registro de quién entró |
| Rollo de papel gastado y mojado | Recreo, baños | Niño en el baño | Agua, papel; el niño sale con las manos mojadas |
| Papeles sucios en el piso | Baños | Niño en el baño | Lo encuentra el intendente o la maestra |
| Necesidades fuera del inodoro | Baños, salones | Niño que estuvo ahí | Fuera de cámara; huellas y testigos |
| Timbre fuera de horario | Pasillos | Niño cerca del timbre | Testigos (sistema actual de testigos) |
| Botón de pánico | Alberca | Niño cerca del botón | La alberca se vacía; testigos |

Cada evento guarda **quién estuvo, dónde y cuándo**: una bitácora interna del juego. Para identificar al culpable, la maestra junta evidencia: las huellas, quién salió del baño o qué niño estaba en la biblioteca, y los testigos. **El sistema de testigos de la rebanada actual se reutiliza.**

## 5. Flujo de la maestra al descubrir un accidente

1. **Descubre** el evento y suena la voz: «¡Iuggg! Alguien se hizo pipí» o «…popo».
2. **Identifica** al niño con la evidencia.
3. **Dirección:** levanta la queja (qué, dónde y quién) y recibe la **clave del cuarto de las sentencias, válida para 3 reproducciones**.
4. **Limpia:** minijuego con cubeta, trapeador, guantes y bolsa.
5. **Sala audiovisual:** lleva al niño, que la sigue de la mano, y reproduce el video de sanción **3 veces**. No se puede adelantar y hay un contador de 1 de 3 a 3 de 3.
6. El evento se cierra y queda en el registro de dirección. Más adelante puede enviarse al backend como **reporte de incidentes**.

## 6. Recursos necesarios

- **Voz «¡Iuggg!…» — decisión: la graba una maestra**, con su consentimiento por escrito.
  - Mientras llega la grabación, el juego usa un aviso de texto en pantalla, sin voz sintética.
  - Archivos esperados en `game/unity/Assets/Audio/Voces/fuente/`: `iuggg-pipi` y `iuggg-popo`, en cualquier formato del celular.
  - Se recortan, se normalizan y se convierten con FFmpeg a `game/unity/Assets/Audio/Voces/`.
- **Video de sanción**: lo define dirección. Probablemente un video sobre higiene y respeto a los espacios.
- **Sonidos ambientales:** propios o de bancos CC0. Descargarlos requiere tu permiso.
- **Personajes realistas:** MPFB2 en Blender (niñas, niños, maestras, Ivette, directora) con animaciones de Mixamo.

## 7. Rendimiento en el teléfono (OPPO CPH2205, 30 fps)

- **Carga por zonas:** escenas aditivas que se cargan y descargan al caminar, y oclusión precalculada.
- **Pasto:** tarjetas instanciadas con densidad según el nivel de calidad.
- **NPCs:** límite de niños animados en pantalla (por ejemplo 12) y detalle reducido a distancia.
- **Shaders precalentados** al arrancar (pendiente conocido de la rebanada).

## 8. Plan por entregas

| Entrega | Alcance |
|---|---|
| F2.1 ✅ | Kinder completo explorable (bloques en Blender por script): patio con pasto y juegos, baños públicos, salones, alberca techada, dirección, sala audiovisual, cuarto de las sentencias. Día y noche. Sonido ambiental por zona. Muebles manipulables. **Hecho** (ver [game/unity/README.md](../game/unity/README.md)): carga por zonas, 30 fps en el OPPO, sonidos provisionales generados por código. |
| F2.2 | Director de eventos aleatorios, travesuras de baños y salones, evidencia y bitácora, voz «¡Iuggg!». |
| F2.3 | Dirección (queja y clave de 3 usos), minijuego de limpieza, sanción en la sala audiovisual ×3. |
| F2.4 | Alberca: clase de natación, encargo a la biblioteca, accidente en pasillo, Ivette, libros y discos tirados o rayados, botón de pánico. |
| F2.5 | Personajes realistas, easter eggs y lugares secretos, timbre, pulido de sonido. |

## 9. Cierre del juego antes del backend (21 de diciembre de 2026)

Después de probar el pase de realismo se decidió cerrar primero el juego, en cuatro entregas y con un corte. Las entregas F2.2 a F2.5 quedan repartidas aquí.

| Entrega | Alcance |
|---|---|
| **J1 · Correcciones** ✅ | Marcos en todas las puertas, baño de la biblioteca, lavabos, inodoros y papel, computadora de consulta, estantes más altos que la maestra, piso de los salones, timbre, Ivette solo revisa si sospecha, pelotazos con disculpa y sonido de la descarga. |
| **J2 · Baños y espacios** ✅ | Papel continuo que se desenrolla, se acaba y se riega sin cortarse hasta que la maestra lo decide; se puede mojar en el inodoro. Más muebles en la biblioteca. Vestidores de la alberca (siempre vacíos). **Explanada** para honores a la bandera, donde también se juega en el recreo. **Plano nuevo:** el cuarto con clave atrás de los salones y los baños en un lugar más apartado; árboles rehechos y matorrales a lo largo de las banquetas. También: mano de la maestra, intendenta, directora, sonido según quién está en cada espacio, pedos, lo amarillo y lo café en cualquier lugar, quejas y comedor de maestros. |
| **J2.5 · Pendientes del usuario** ✅ | Setos, árboles y pasto con hojas de verdad; castillos dentados, tinacos, mochilas, dibujos y dispensadores en vez de cilindros; DVD y apagador en cada cuarto; dirección amueblada; asta al fondo de la explanada; alberca honda con trampolín, nado y clavados; trajes, toallas, suéter y toalla sanitaria que se ensucian y embarran; espejo que refleja; agua que cae; tacones. |
| **J3 · Personas** | Niños, directora, cuatro maestras con su rutina, cuarto salón y comedor de maestros: a las 11 una maestra se va a desayunar y deja libre su salón. |
| **J4 · Travesuras completas** | Eventos, evidencia, bitácora, cámaras de seguridad (ubicaciones inventadas), queja, limpieza y sanción. |
| **N1 a N4 · Infiltración y noche** | Exterior, guardia, lo abandonado y la sala secreta. El 22 de diciembre se decidió hacerlo **antes** del backend ([desglose](juego-pendientes.md)). |
| *Corte* | Backend y web de la Fase 1. |
| **Después** | Sueldo, medallas y tienda conectados al servidor ([juego-fase3-noche.md](juego-fase3-noche.md)). |

**Reglas que salieron de esta ronda:**
- **Timbre:** se toca únicamente con el botón de **dirección**; la campana del pasillo solo suena. Para hacer esa travesura, un niño tiene que entrar ahí, y puede hacerlo cuando la directora deja la puerta abierta.
- **Directora:** es descuidada. Deja la puerta abierta de vez en cuando y se le quedan pistas de la sala secreta. Las demás maestras reaccionan al tenerla cerca.
- **Personal:** personajes inventados, con proporciones naturales y ropa de trabajo.
- **Niños:** con uniforme. En natación, traje de baño completo o licra con short (sección 2).
- **La maestra** también puede ensuciar donde no debe, con riesgo de que la descubran: fuera de cámara, solo se ve la evidencia, sin niños cerca y solo en sesión de maestro.
- **Lo amarillo y lo café:** la maestra lo deja donde decida, nunca donde haya niños en ese momento. El riesgo es que alguien llegue antes que la intendenta: entonces hay queja y la directora la regaña con una frase distinta según lo que hizo.
- **Intendenta:** limpia todo el kinder solo a las 12:00 y a las 16:00. Es un personaje ficticio.
- **Nombre del kinder:** Jardín de Niños Anáhuac. «Near By Paradise» es la plataforma.
- **Manos sucias:** embarrar, tallar o tocar algo sucio mancha las manos de la maestra (amarillo, café o rojo, según cuánto). Se ven y apestan: quien esté cerca la puede delatar, y ya no le sirve que la prenda sea anónima. Se lavan con la llave abierta o en la regadera.
- **Asco:** los personajes caminan hasta donde está la cochinada y ahí reaccionan, con frases distintas cada uno ([guion de voces](juego-guion-voces.md)). La voz solo se oye de cerca.
- **Manchas en los salones:** ya se pueden hacer; que las maestras te descubran llega en J3.
- **Voces «¡Iuggg!» de pipí y popo:** son de Ivette, para cuando un niño haga la travesura en la biblioteca (J4).
- **Sala secreta:** bajo tierra, con elevador, sin que se note desde afuera. Guarda los videos y álbumes de futuros ciclos escolares (más de 10 mil), explorables por categoría. Se llega reuniendo pistas repartidas por el kinder. El kinder debe confirmar que un maestro pueda ver ese material si la descubre.

## 10. Preguntas para el directivo

- ¿«Cuarto de las sentencias» y «sala audiovisual» son lugares distintos (el video se guarda en uno y se ve en el otro) o es el mismo cuarto?
- La clave de 3 usos: ¿es por niño, por queja o por día?
- ¿Qué video de sanción se usará y quién lo provee?
- ¿Cuántos salones, baños y niños por grupo tiene el kinder real? ¿Hay un plano o fotos de referencia?
- ¿Consentimiento de Ivette (y de quien preste su voz) para usar su nombre y voz?
- ¿Quién ve el registro de quejas del juego: solo dirección o también la maestra?
