# Juego · Desglose de pendientes

Actualizado el 22 de diciembre de 2026. Aquí está todo lo que se ha pedido para el juego y todavía no existe, lo que existe pero no funciona bien, y el orden propuesto.

**Orden propuesto** (cada bloque cabe en una sesión de trabajo, salvo J3, que son dos):

1. ~~**V1 · Vida de la maestra**~~: hecho el 22 de diciembre de 2026.
2. ~~**V2 · Vigilancia y máquinas**~~ y los ajustes de V1.5: hechos el 22 de diciembre de 2026.
3. **J3 · Personas y espacios:** las cuatro maestras (que también hacen maldades), niños y lugares nuevos.
4. **N1 a N4 · Infiltración y noche.**
5. **J4 · Travesuras completas.**
6. **Backend y web de la Fase 1**, con el login real. La parte de cuentas se puede adelantar.

## 1. Lo que hoy no funciona o está a medias

| Qué | Qué pasa hoy |
|---|---|
| **No hay gente** | Solo existen Ivette, la directora y la intendenta. Los niños y las cuatro maestras se oyen, pero no se ven; quién «está» en cada salón sale de una tabla de horarios. |
| **La calle** | Hay una calle con pasto alrededor y nada enfrente. Se puede caminar sin límite. |
| **De noche** | Se oscurece y se prenden los faroles, pero todo sigue abierto y nadie vigila. |
| **Voces** | Las 132 frases salen como subtítulo: faltan las grabaciones ([guion](juego-guion-voces.md)). |
| **Sonidos** | Los que no tienen grabación los genera el código. La lista para bajarlos está en [juego-sonidos.md](juego-sonidos.md). |
| **Animaciones** | Las personas se mueven por código. Faltan las de Mixamo. |
| **Videos** | Los DVD solo traen el video de prueba. Los reales llegan con la plataforma. |
| **Computadora de la biblioteca** | Muestra la búsqueda, pero no se puede usar. |
| **Espejos** | Solo refleja el del vestidor de maestras; los de los baños son una superficie clara. |
| **Mugre en el espejo** | Las manos sucias se ven en primera persona, pero todavía no en el cuerpo del espejo. |
| **Zapatos de la maestra** | Se oyen tacones, pero en el espejo trae zapato bajo: el paquete gratuito no incluye tacones. |
| **Llaves de agua** | Si te alejas mucho, el edificio se descarga y la llave aparece cerrada al volver. |
| **Arranque** | Unos 3 s con la imagen congelada: falta una pantalla de carga. |

## 2. Entregas

### J3 · Personas y espacios
- [ ] Niños con uniforme, y en natación con traje completo o licra con short. Medir primero 12 en el teléfono.
- [ ] Selene, Miranda, Yunina y Diana, cada una en su salón y con su rutina:

  | Salón | Maestra | Por qué |
  |---|---|---|
  | 1 (verde) | **Selene** | Es el que tiene natación: grupo con más movimiento |
  | 2 (azul) | **Miranda** | |
  | 3 (naranja) | **Yunina** | |
  | 4 (por construir) | **Diana** | Es la que se va a desayunar a las 11 y deja libre su salón |

- [ ] **Las maestras también hacen maldades.** Cada una tiene su estilo y su horario; dejan evidencia y las pueden descubrir igual que a ti. Te pueden echar la culpa, y tú a ellas si las cachas. Mismos límites: fuera de cuadro y nunca con niños.
- [ ] La que inicia sesión es la que se controla; las otras tres las mueve el juego. Con esto desaparece el nombre provisional «Ana», y en el espejo se ve la maestra que entró.
- [ ] Cuarto salón y más lugares: enfermería, salón de música, ludoteca, huerto, lavandería y salón de usos múltiples con escenario.
- [ ] A las 11 una maestra se va a desayunar y deja libre su salón.
- [ ] Baños: **cinco cubículos por baño, uno descompuesto, y uno aparte para personas con discapacidad** (hoy son tres, y dos en el de maestras).
- [ ] Bodega surtida: rollos de papel de repuesto, jabón y cloro. Que los rollos y el jabón se puedan tomar para rellenar los baños.
- [ ] Alberca de pelotas y alberca de arena.

### V1 · Vida de la maestra (hecho)
- [x] **Barras** en pantalla: comida, amarillo, café y riesgo de diarrea.
- [x] **Sin comer no hay maldad del cuerpo.** Lo que comes y bebes se va convirtiendo: lo amarillo tarda cerca de una hora del juego y lo café, unas tres. Cada travesura gasta su barra, y cuánto sale depende de cuánto había.
- [x] **Diarrea:** el riesgo sube con lo que comiste y con las mezclas. Si te toca, hay retortijones con sonido, poco tiempo para llegar a un baño y un resultado más grande y difícil de limpiar.

  | Comida | Precio | Amarillo | Café | Riesgo de diarrea |
  |---|---|---|---|---|
  | Agua | $10 | +25 | 0 | 0 % |
  | Café de olla | $15 | +30 | +10 | +10 % |
  | Torta de jamón | $35 | 0 | +30 | +5 % |
  | Molletes | $30 | 0 | +25 | +5 % |
  | Tacos de canasta | $25 | 0 | +35 | +25 % |
  | Licuado de papaya | $30 | +20 | +35 | +40 % |
  | Torta olvidada del casillero | gratis | 0 | +45 | +85 % |

  Donde hay niños nunca pasa: se aguanta hasta salir de ahí.

- [x] **Dinero:** sueldo por día trabajado y extra por responsabilidades (limpiar, entregar al grupo a tiempo). Las quejas descuentan.
- [x] **Cafetería:** sustituye al comedor chico; barra con menú, vitrina, caja y mesas.
- [x] **Sentarse** en cualquier silla, banca, sillón o grada del mapa.
- [x] **Rangos:** Junior, Mid y Senior. Suben con puntos de maestra ejemplar y bajan con quejas. Cada rango gana más; las llaves, el cuarto de máquinas (Mid) y ver las grabaciones enfrente de la directora (Senior) dependen del rango.
- [x] **Medallas:** Maestra ejemplar del mes, Semana sin quejas, Manos limpias, Salvavidas del baño (prendió la bomba cuando el tinaco estaba por acabarse) y las secretas, que se ganan por maldades que nadie descubrió.

**Quedó para después:**
- Al cerrar la app se guardan las barras, el dinero, el rango, las medallas, el día y la hora. Lo que se dejó tirado no: es parte de «daños que siguen ahí al día siguiente» (J4).
- Entregar al grupo es estar en el jardín de la entrada entre 13:00 y 13:20. Con los niños de J3 habrá que llevarlos de verdad.

**Valores propuestos, por confirmar:** empieza con $100; $120, $180 y $260 por día; entregar +$30; limpiar +$10 (máximo 3 al día); queja −$25. Mid a los 100 puntos y Senior a los 260.

### V1.5 · Ajustes pedidos el 22 de diciembre (hecho)
- [x] **Evacuación catastrófica:** con las barras de pipí, popó y diarrea totalmente llenas, queda por todos lados: piso, paredes, puertas y muebles, pero solo lo que esté cerca de donde lo hizo. Siempre fuera de cuadro y nunca donde haya niños.
- [x] **Sonidos distintos** según sea sólido, líquido o combinado, tanto la expresión de la maestra como lo que se oye.
- [x] Las barras se llaman por su nombre: **pipí** y **popó**.
- [x] **Paredes y colores más modernos:** conservar señas de uso, pero que no se vea tan descuidado.
- [x] **Más platillos:** fruta, hot dogs y comida chatarra. La papaya o el café solos, sin otra cosa, aumentan más el riesgo de diarrea.
- [x] **Juana atiende la cafetería:** 1.58 m, morena clara, lentes, llenita sin ser obesa y de curvas marcadas, con ropa de trabajo.
- [x] **La directora se levanta y toca el timbre** a sus horas. Tono nuevo del timbre.

### V2 · Vigilancia y máquinas (hecho)
*Cambios pedidos el 22 de diciembre:* el cuarto de máquinas va en la esquina del fondo, atrás de la alberca, más grande y con más cosas que se usan y suenan. La bomba se oye al prenderla y **se apaga sola** cuando los tinacos se llenan (ya no se desbordan). A las 7:50 la intendenta va, prende todas las luces y se asegura de que haya agua. Ahí mismo se maneja la **caldera de la alberca**.

- [x] **Cámaras solo en áreas comunes:** patio, explanada, pasillo, alberca, cafetería y entrada. **Nunca en baños ni vestidores.** Se ven en su lugar y se nota hacia dónde apuntan, así que se pueden esquivar.
- [x] **Monitoreo en dirección:** cuatro pantallas con la imagen en vivo, cambio de cámara y grabación del día. Lo que quedó grabado sirve de prueba, y se puede borrar si nadie está en la oficina.
- [x] Más cosas interactivas en dirección: teléfono, archiveros con expedientes (el tuyo también), llavero, impresora, caja fuerte y altavoz.
- [x] **Cuarto de máquinas**, en la esquina del fondo, atrás de la alberca (2.5 × 8.4 m). Tablero con doce botones y su foco: los cinco edificios, faroles, timbre, cámaras, bomba, filtro, caldera y el general. Se entra con el rango Mid o con la llave que cuelga en dirección.
- [x] **Agua que se acaba:** dos tinacos con nivel; las descargas, llaves y regaderas los gastan, y en clases los niños también. Si se vacían, no hay agua en los baños ni con qué lavarse. La bomba se oye y se apaga sola al llenarlos; cada tinaco tiene su llave de paso.
- [x] **Caldera de la alberca:** apagada, tibia o caliente. En caliente junta presión: si no se purga, chifla la válvula y se apaga. Se siente al meterse a nadar.
- [x] **Más cosas que se usan y suenan:** lavar el filtro (sin filtro la alberca se pone verde), extractor, radio, extintor, transformador, golpe a la bomba y llave inglesa.
- [x] **La intendenta abre a las 7:50:** camina hasta el tablero, sube los botones que falten, abre las llaves, deja tibia la caldera y llena los tinacos. A las 19:30 se apagan los edificios.
- [x] Sin luz no hay TV, cámaras ni timbre: es la travesura grande de este bloque.

**Quedó para después:** la caja fuerte se puede girar pero no abre (N4), y las cámaras todavía no distinguen a las otras maestras (J3). Juana es una persona real y dio su consentimiento (22 de diciembre de 2026).

### Login
- [ ] Pantalla de acceso con **cuatro cuentas, una por maestra**. Nadie más entra al juego.
- [ ] La contraseña la revisa el servidor, así que **necesita el backend**: guardada dentro de la app, cualquiera la podría sacar. Se puede adelantar solo esa parte (cuentas y sesión) antes que el resto de la plataforma.
- [ ] Dinero, rango, medallas y castigos se guardan por cuenta. Mientras no haya servidor, se guardan en el teléfono.

### N1 · Exterior y cómo entrar
- [ ] Calle corta y cerrada, con fachadas de un pueblo mexicano: tortillería, pollería, tienda de abarrotes, papelería, casas. Son fachadas para poder abrirlas después; no hay mundo infinito.
- [ ] Callejón a un costado del kinder con un tramo de barda dañado.
- [ ] Casa vecina donde se consigue un marro para terminar de abrir el hueco. Hace ruido.
- [ ] Obra en construcción al otro costado, con su propia entrada.
- [ ] De noche todo con llave; llavero en dirección.
- [ ] Traje ninja negro completo, con capucha y guantes: pasos silenciosos y más difícil de ver.

### N2 · Guardia
- [ ] Desde las 19:00 vigila la entrada y da un rondín por los salones cada 10 minutos.
- [ ] Lámpara: lo que alumbra, lo ve. Si oye algo, va a revisar; si encuentra una puerta abierta, sospecha.
- [ ] Escondites: clóset, debajo del escritorio, detrás de los setos, cubículos, casilleros. Apagar la luz ayuda.
- [ ] Policía si suena una alarma. Si te atrapan, termina la noche con castigo solo dentro del juego.

### N3 · Lo abandonado y los sustos
- [ ] Ex salón lleno de bancas apiladas y un baño viejo clausurado.
- [ ] Paneles secretos en la pared, en los lugares que ya diste. Cómo se abren no se escribe aquí, para no arruinar la sorpresa.
- [ ] A las 3:00: lamentos, la niña fantasma y la Llorona. Luces que parpadean, columpios que se mueven solos y huellas mojadas que no son tuyas.

### N4 · Sala secreta de la directora
- [ ] Bajo tierra, con elevador, y pistas repartidas por el kinder.
- [ ] Videos y álbumes guardados, explorables por categoría.
- [ ] **Último nivel, solo para la sesión del directivo:** clave y puerta secreta, cantina, secretos, humor negro y terror. Sin desnudez.

### J4 · Travesuras completas
- [ ] Travesuras de los niños (solo se ve la evidencia), queja, limpieza y sanción.
- [ ] Bitácora y cámaras de seguridad en ubicaciones inventadas.
- [ ] Daños que siguen ahí al día siguiente: grifos, libros, paredes, resbaladilla.
- [ ] Medallas, sueldo y tienda. Se guardan en el servidor, así que se terminan con el backend.

## 3. Ideas grotescas para escoger

1. **El drenaje se venga:** si tapas tres tazas el mismo día, se desborda la coladera y el pasillo queda inundado.
2. **Moscas:** lo que dejas tirado junta moscas; mientras más tiempo, más zumbido, y delatan dónde está.
3. **Rastro en los zapatos:** si pisas lo café, dejas huellas cafés y el guardia las sigue.
4. **La sopa del comedor:** cambiar la sal por azúcar o echarle un calcetín al caldo antes de las 11.
5. **Venganza de la intendenta:** a la quinta cochinada cierra con llave el baño de maestras y te deja una cubeta con tu nombre.
6. **El lonche olvidado:** una torta de hace dos semanas en un casillero. Se puede esconder en el escritorio de alguien más.
7. **Concurso de pedos en junta:** con ritmo; si te sale desafinado, todas voltean a verte.
8. **La cisterna:** dentro del tinaco hay algo que tapa la tubería. Averiguar qué es toma varios días.
9. **Chicle bajo la banca:** cada banca del ex salón tiene uno, y uno de ellos no es chicle.
10. **El guardia también tiene secretos:** come lo que encuentra en el refrigerador y luego corre al baño. Es tu momento para pasar.
11. **Vómito en cadena:** si alguien vomita del asco, el siguiente que lo ve también, y así hasta vaciar el pasillo.
12. **El baño clausurado contesta:** a las 3:00, si jalas la palanca, alguien la jala del otro lado.

## 4. Límites acordados

- Nadie desnudo ni en ropa interior, y nadie haciendo del baño a cuadro: la cámara voltea y se entiende por el sonido.
- La ropa de los niños no se toma ni se ensucia. Ninguna de estas travesuras se hace con niños presentes.
- Entradas, cerraduras, cámaras y rutas del guardia son inventadas: nada corresponde a la escuela real.
- Reglas completas en [juego-fase2.md](juego-fase2.md) (sección 2) y [juego-fase3-noche.md](juego-fase3-noche.md) (sección 3).

## 5. Falta que decidas

- **¿El directivo tendrá su propia cuenta?** Pediste cuatro, solo de maestras, pero el último nivel de la sala secreta es para él: con cuatro nadie podría entrar ahí.
- **¿Los niños ya no juegan?** Con el login solo para maestras quedan fuera; antes el juego también era para ellos.
- Precios, puntos para subir de rango y sueldo: los de V1 ya están en el juego, pero son propuesta. Se cambian en `Platillo.cs` y `Expediente.cs`.
- Qué ideas de la sección 3 entran.
