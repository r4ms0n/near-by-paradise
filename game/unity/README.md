# Kinder NBP — juego para Android (Unity)

App instalada **solo para teléfonos Android**. En iPhone se usan los portales web.

- **Motor:** Unity 6 (`6000.7.1f1`) con URP para móviles.
- **Arte:** se modela en Blender con los scripts de `game/blender/`.
- **Equipo de referencia:** OPPO CPH2205, con Helio P95 (GPU PowerVR GM9446), unos 6 GB de RAM, Android 13 y pantalla de 1080×2400. Debe correr igual en cualquier Android moderno.

## Pase de realismo (en curso)

El kinder pasa del estilo caricatura a uno realista, con recursos gratuitos CC0 (fuentes y licencias en [`Texturas/LICENCIAS.md`](Assets/Texturas/LICENCIAS.md)). La meta en el teléfono es algo del nivel de GTA San Andreas Definitive o Bully, a 30 fps.

| Qué | Cómo |
|---|---|
| **Escala real** | Medidas de un kinder público: salones de 6 × 8 m, baños de 6 × 5.5 m (el de maestras, 7.2 m) con cinco cubículos y uno accesible, biblioteca de 12 × 14 m, dirección de 5 × 6 m y techos de 2.9 m. Antes la biblioteca medía 32 × 44 m. |
| **Ambientación mexicana** | Tabique aparente con castillos y dalas de concreto, guardapolvo de color, herrería en las ventanas, pisos de granito, losa con impermeabilizante rojo, tinacos, techos de lámina, llantas pintadas, papel picado, avioncito, árboles con cajete y barda con el nombre pintado. |
| **Años de uso** | Aplanado descarapelado, humedad en plafones, óxido escurrido, azulejos caídos, un WC clausurado con bolsa en cada baño («NO SIRVE»), una puerta de cubículo vencida, una llave y una regadera que no dan agua, tubos que parpadean o ya se fundieron, relojes sin pila y sillas rotas arrumbadas. |
| **Texturas** | Las de desgaste se generan por código ([`texturas_kinder.py`](../blender/texturas_kinder.py)), sin descargas. La madera, la alfombra y la tela son de foto ([`texturas.py`](../blender/texturas.py), ambientCG). El importador ([`ImportadorModelos.cs`](Assets/Editor/ImportadorModelos.cs)) se las pone a cada material según el prefijo de su nombre (`tabique`, `pintura_*`, `azmuro`, `metal_*`…), a tamaño real. |
| **Luz horneada** | Cada interior trae la luz de sus lámparas ya calculada: rebotes, sombras suaves y esquinas oscuras. Se hornea sola al correr `nbp.sh escena` (unos segundos por zona). El sol sigue en tiempo real y entra por las ventanas. Los tubos que parpadean son luces en tiempo real. |
| **Estantes llenos** | Cada DVD y cada libro es uno, con su lomo tomado del atlas (`lomos.json` dice dónde empieza cada uno). |
| **Cielo y reflejos** | Cielo HDRI de Poly Haven que se oscurece de noche. Pisos y vidrios lo reflejan; bajo techo, el reflejo baja. |
| **Ajuste de color** | Contraste, saturación, brillo suave y viñeta ligera. Sigue a 30 fps en el OPPO. |
| **Ivette** | [`personas.py`](../blender/personas.py) la crea con MPFB2: 23 años, delgada y atlética, piel clara, ojos cafés, cabello castaño claro en cola de caballo, vestido de algodón estampado a la rodilla hecho a su medida. Esqueleto `game_engine`, que Unity reconoce como humanoide. Mientras llegan las animaciones de Mixamo, [`Ivette.cs`](Assets/Scripts/Personajes/Ivette.cs) la anima por código: brazos abajo, caminar, escribir y mirar a la maestra. |

Para regenerar (con los paquetes en `~/Documents/near-by-paradise-recursos` y MPFB2 instalado en Blender):

```bash
/Applications/Blender.app/Contents/MacOS/Blender --background --python game/blender/texturas.py
/Applications/Blender.app/Contents/MacOS/Blender --background --python game/blender/texturas_kinder.py
/Applications/Blender.app/Contents/MacOS/Blender --background --python game/blender/personas.py
game/unity/nbp.sh previa             # imágenes de todas las vistas en la Mac, sin compilar ni teléfono (~20 s)
game/unity/nbp.sh prueba ivette      # capturas de Ivette en el mostrador, de cerca y caminando
```

## Fase 2 · F2.1: el kinder completo

Diseño y reglas de contenido: [docs/juego-fase2.md](../../docs/juego-fase2.md). La maestra entra por la reja (Lunes, 7:50) y puede recorrer todo el kinder.

| Zona | Qué hay | Qué se puede hacer |
|---|---|---|
| **Patio y jardín** | Pasto con volumen, árboles, bancas, faroles, barda con el nombre «Jardín de Niños Anáhuac», pasillo techado | Caminar por pasto, caminos y arena; cada piso suena distinto |
| **Juegos** | Arenero, columpios, resbaladilla, sube y baja, pasamanos, túnel, pelotas | Empujar los columpios y el sube y baja (física con bisagras); subir la escalera de la resbaladilla; tomar y lanzar pelotas |
| **Timbre** | La campana está en el pasillo techado; el botón, en dirección | Suena sola según el horario, corta y con un aviso de qué toca. Tocar el botón fuera de horario es travesura (se reporta a los testigos) |
| **Baños públicos** | Atrás de administración, con las puertas hacia la barda. Niños, niñas y maestras: en cada uno, cinco cubículos (uno descompuesto) y uno accesible con barras, puerta ancha y taza más alta; inodoros, lavabos con espejo, papel, basurero | Abrir cubículos, jalar la palanca, abrir la llave y todo lo del papel (ver abajo) |
| **Salones (4)** | Mesas y sillas de niños, pizarrón, escritorio, juguetero, TV, abecedario | Bloques, pelotas y crayones con física; TV con MP4 |
| **Alberca techada** | De 1.05 m a 2.50 m de hondo, con rampa, escalones, escalerilla, trampolín, gradas, regaderas, clóset de trajes y toallero | Nadar, bucear, clavado y bombita (solo en lo hondo y con traje); abrir las regaderas; las pelotas y flotadores flotan. El botón de pánico llega en F2.4 |
| **Dirección** | Escritorio de la directora, librero, archivero | La queja y la clave llegan en F2.3 |
| **Sala audiovisual** | TV grande y sillas | Ver el MP4 en la TV y a pantalla completa |
| **Explanada** | Templete con asta y bandera, cancha pintada, porterías y puntos de formación por grupo | Honores y recreo |
| **Cafetería** | Donde estaba el comedor y más: 6 × 8.6 m, con barra, vitrina, caja, pizarrón del menú, cocineta, casilleros y cuatro mesas. Se entra por la sala audiovisual o por el andador de atrás | Comprar, comer y sentarse. La rutina de las 11 llega en J3 |
| **Vestidores** | Tres en la alberca: niñas, niños y maestras | En el de maestras, cambiarse y verse en el espejo |
| **Cuarto de las sentencias** | Edificio aparte, atrás de los salones y escondido por un seto alto; cerrado con clave | «Solo dirección tiene la clave» (F2.3) |
| **Cuarto de máquinas** | En la esquina, atrás de la alberca: tablero, bomba, tinacos, filtro y caldera | Ver «Vigilancia y máquinas» |
| **Intendencia** | Anaquel y cubeta | Para el minijuego de limpieza (F2.3) |
| **Biblioteca** | La rebanada completa, con Ivette | Todo lo de abajo |

### Papel de baño, manchas y limpieza

| Qué | Cómo funciona |
|---|---|
| **Desenrollar** | Cada jalón saca 60 cm: el rollo gira y adelgaza, la tira cuelga y se riega por el piso haciendo eses. Sigue unida hasta que la cortas. Un rollo tiene 9 m. Regar más de 2.2 m cuenta como maldad. |
| **Cortar y tirar** | El pedazo queda en la mano: a la taza, al bote, al piso o aventarlo. Dejarlo tirado cuenta como maldad. |
| **Taza** | El papel se moja, se puede sacar y se va con la descarga. Con más de 3 m se tapa hasta que lo destape la intendenta. |
| **Ensuciar** | Solo en un baño, con dos botones: amarillo o café (este con pegotes de caricatura). Se ve a cuadro, en tercera persona desde atrás: el chorro, las gotas y los trozos saliendo del cuerpo. |
| **Aventarlo** | No rebota. Seco, cae; mojado o sucio, se pega a la pared, se escurre y, si está sucio, deja rastro. |
| **Embarrar** | Deja un camino que sigue la mano durante 2.6 s (mueve la vista para llevarlo). Sirve en paredes, pizarrón, bancas, lavabo, borde de la taza, puertas y manijas. Se quita tallando tres veces. |
| **Botón «Travesura»** | Cuatro opciones: pedo, amarillo, café (pedazos sueltos) o toalla sanitaria. Lo amarillo y lo café se pueden dejar en cualquier lugar **donde no haya niños** en ese momento; se ve cómo pasa. |
| **Papel del bolso** | Junto a lo que quedó en el piso: recoge y embarra sin acabarse hasta que se termine lo del piso (cinco cargas, unos 15 m de rastro). |
| **Que te descubran** | [`Ocupacion.cs`](Assets/Scripts/Sistema/Ocupacion.cs) dice quién está en cada espacio según la hora. Si llega gente antes que la intendenta, lo encuentran ([`Vigilancia.cs`](Assets/Scripts/Travesuras/Vigilancia.cs)) y casi siempre saben quién fue: queja en dirección. |
| **Directora** | Está en su escritorio de 7:30 a 14:00. Te regaña con una frase según lo que hiciste y te manda a limpiar. |
| **Mano** | [`ManoMaestra.cs`](Assets/Scripts/Jugador/ManoMaestra.cs): un gesto por acción (jalar la palanca, teclear, abrir, presionar, girar, desenrollar, cortar, embarrar, lanzar…). |
| **A cuadro** | [`Disimulo.cs`](Assets/Scripts/Jugador/Disimulo.cs): en vez de pantalla negra, la camara se pone en tercera persona y se ven las acciones. |
| **Prendas** | [`Prenda.cs`](Assets/Scripts/Travesuras/Prenda.cs): trajes de maestra, toallas y un suéter olvidado se toman, se ensucian, embarran y se dejan donde sea. Son anónimas: solo hay culpable si alguien la vio. Los trajes de los niños no se tocan. |
| **Manos sucias** | [`ManosSucias.cs`](Assets/Scripts/Travesuras/ManosSucias.cs): la mano se mancha según cuánto embarre y apesta. Ivette, la directora, la intendenta o la gente del lugar se dan cuenta por la vista o el olor, y hay queja. Se lavan en cualquier llave abierta. |
| **Quedar sucia** | Después de una travesura la maestra queda sucia hasta usar una toalla (que se mancha) o la regadera. |
| **Intendenta** | Personaje ficticio. Limpia **solo a las 12:00 y a las 16:00**, de lunes a viernes: sale de su cuarto, pasa por los baños y luego por donde haya otra cochinada en el kinder. Hace cara de asco y limpia. Si te ve tirándolo, te toca a ti. Lo que dejas sigue ahí hasta su turno, aunque te alejes. |
| **Ivette** | Camina hasta donde está la cochinada y ahí hace la cara. Si tardaste en el baño y dejaste algo, va a ver. Ella no limpia: te manda a ti. |
| **Voces** | [`Frases.cs`](Assets/Scripts/Personajes/Frases.cs) y el [guion para grabarlas](../../docs/juego-guion-voces.md). Se oyen a 10 m o menos; con grabación no sale subtítulo. |

### Vida de la maestra (V1)

La lógica es pura y está en [`Scripts/Vida`](Assets/Scripts/Vida); [`VidaMaestra.cs`](Assets/Scripts/Vida/VidaMaestra.cs) la une con el reloj.

| Qué | Cómo funciona |
|---|---|
| **Barras** | Debajo del reloj: comida, pipí, popó y riesgo de diarrea ([`Barras.cs`](Assets/Scripts/UI/Barras.cs)). Con hambre (menos de 10) camina más lento. |
| **Digestión** | [`Digestion.cs`](Assets/Scripts/Vida/Digestion.cs): la pipí llega entre 45 min y 1 h 15 del reloj del juego; la popó, entre 2 h 30 y 3 h 30. Los precios y efectos están en [`Platillo.cs`](Assets/Scripts/Vida/Platillo.cs). |
| **Gastar** | Cada travesura del cuerpo gasta su barra: 60 % en el piso, 40 % en una prenda, 25 % en papel. Con menos de 8 no se puede, y sale un aviso. Mientras más había, más grande queda, más alcanza a embarrar y más cuesta limpiarlo. También se puede usar la taza, como se debe: vacía las dos barras y hay que jalarle. |
| **Diarrea** | A la hora y media de comer algo riesgoso se tira un dado contra la barra de riesgo. Revolver dos cosas pesadas suma 10 más, y papaya, café o licuado sin comida, 20. Si toca, hay 50 s reales para llegar a una taza, con retortijones cada vez más seguidos que suenan y la frenan ([`Diarrea.cs`](Assets/Scripts/Vida/Diarrea.cs)). **Con las tres barras llenas** la evacuación es catastrófica: salpica paredes, puertas, piso y muebles a menos de 2.3 m ([`Salpicado.cs`](Assets/Scripts/Travesuras/Salpicado.cs)), y suena distinto a lo sólido o lo líquido. En la taza hay que descargar dos veces; si no llega, queda un accidente que toma ocho tallones. Siempre a cuadro, en tercera persona desde atrás. **Donde hay niños nunca pasa:** se aguanta hasta salir de ahí. |
| **Dinero** | Empieza con $100. El turno es de 8 a 14 h, de lunes a viernes, y se cobra al terminar si trabajó 3 horas o más. Entregar al grupo (llevar la fila a la reja entre 13:00 y 13:20) paga $15, y limpiar $5, hasta dos veces al día. Cada queja descuenta $30, sin dejarla debiendo. Si la directora no la encontró con su grupo, cobra la mitad; con dos faltas, nada. |
| **Cafetería** | Catorce platillos. La vitrina, la caja y Juana abren el menú. **Juana** atiende de 7:30 a 16:00 entre semana, opina de lo que uno come y no le vende a quien trae las manos sucias; fuera de su horario es autoservicio. Lo comprado queda en la mano y se come donde sea, en tres mordidas. En el casillero 4 hay una torta olvidada, gratis, una por día. |
| **Sentarse** | En cualquier silla, banca, sillón, puff o grada ([`Sentarse.cs`](Assets/Scripts/Vida/Sentarse.cs)). Se levanta con el botón o al mover el joystick, y queda de pie en un lugar libre. No aplica a las sillas rotas ni a las apiladas. |
| **Rangos** | Junior, Mid (200 puntos) y Senior (600): $80, $110 y $150 por día. Día sin quejas +10, entregar +5, limpiar +3, ronda con su grupo +3, queja −20, falta −10, que le noten un olor −3. Mid toma unas dos semanas de clases y Senior, uno o dos meses. `Rangos.Abre` dice qué abre cada uno: Mid, el llavero y el cuarto de máquinas; Senior, ver las grabaciones enfrente de la directora. |
| **Medallas** | Seis a la vista y tres secretas. Se ven al tocar el letrero del dinero. |
| **Guardado** | En el teléfono, en `maestra.json`: cada 15 s, al comprar o comer y al salir de la app. Sigue el mismo día y hora; si se quedó de noche, amanece al día siguiente. Lo que quedó tirado todavía no se guarda. Las pruebas usan otro archivo. |

### La gente del kinder (J3)

| Qué | Cómo funciona |
|---|---|
| **Quién eres** | [`Cuenta.cs`](Assets/Scripts/Sistema/Cuenta.cs): al entrar se escoge a Selene, Miranda, Yunina o Diana. Cambian el salón, el cuerpo del espejo, el tono de la mano y el archivo de avance (`maestra-<nombre>.json`). Sin contraseña hasta que haya servidor. |
| **Agenda** | [`Agenda.cs`](Assets/Scripts/Sistema/Agenda.cs): dónde está cada grupo y cada maestra a cada hora. De ahí sale también quién «está» en cada cuarto (`Ocupacion`), así que lo que se ve y lo que se cuenta coinciden. |
| **Compañeras** | [`Companera.cs`](Assets/Scripts/Personajes/Companera.cs): las tres que no se juegan dan clase, cuidan el recreo y la alberca y desayunan. Si nadie las ve, no caminan: llegan. |
| **Niños** | [`Nino.cs`](Assets/Scripts/Personajes/Nino.cs) y [`Grupos.cs`](Assets/Scripts/Sistema/Grupos.cs): veinte, siempre donde anda la maestra (doce en el lugar más cercano y ocho en el siguiente). A menos de 12 m de uno que se vea no se puede hacer nada del cuerpo, diga lo que diga el horario. |
| **Su grupo** | Desde el pizarrón se les avisa que sale o, desde las 12:45, se forma la fila. La siguen a la reja y ahí se entregan. Solos y sin avisar hacen un escándalo y la directora va a ver. |
| **Maldades ajenas** | [`Ajenas.cs`](Assets/Scripts/Travesuras/Ajenas.cs): cada una con su hora, su lugar y su pista. Se pueden limpiar, investigar y acusar en dirección. |
| **Rendimiento** | Adentro de un cuarto no se dibujan los de junto ([`CuartosTapados.cs`](Assets/Scripts/Mundo/CuartosTapados.cs)) ni la gente que está en ellos. Los niños son de unos 9 mil triángulos, una malla y dos materiales. Un salón lleno: 29 ms por cuadro (34 fps sin el tope de 30). |

### Higiene, permisos y muebles (bloque M)

| Qué | Cómo funciona |
|---|---|
| **Periodo** | [`Higiene.cs`](Assets/Scripts/Vida/Higiene.cs): cada 14 días del juego, y dura 4. La toalla aguanta 12 horas; después huele cada vez más. Se cambia con «Travesura» → «Cambiar toalla», donde no haya niños. Sin repuesto se improvisa con papel, que aguanta 4. |
| **Toallas** | Una en el bolso, cuatro en el casillero 1 y una al día en el primer gabinete de dirección. La tienda de doña Teófila llega en J3. |
| **Limpiarse** | Después de la taza sale el botón «Limpiarte»: gasta papel del rollo de junto (0.6 m, o 1.2 m si fue popó). También sirve un pedazo limpio en la mano, una toalla de tela o la regadera. |
| **Olor** | [`Olor.cs`](Assets/Scripts/Vida/Olor.cs): Ivette, Juana, la intendenta y la directora lo notan de cerca; en un cuarto ocupado lo dicen los niños o las compañeras. Cuesta 3 puntos, sin queja. El perfume del casillero 2 lo tapa hora y media, y luego lo empeora un rato. |
| **Puerta abierta** | Con el cubículo abierto en horas de clase, una compañera la puede cachar: la primera vez la regaña y la segunda del día hay queja. Con la puerta cerrada, si acaso tocan. Con niños en el baño no se puede usar. |
| **Gases** | Lo pesado, los frijoles, el queso y el refresco inflan. Se le salen solos, más seguido mientras más inflada. El remedio del gabinete los quita. |
| **Ronda de la directora** | [`Supervision.cs`](Assets/Scripts/Vida/Supervision.cs): hasta dos al día, entre 8:15 y 8:45 y entre 11:15 y 12:15, a una hora que cambia. Se asoma a los cuatro salones. Mientras, su oficina se queda sola. |
| **Permisos** | Se le piden a ella en su oficina: una hora si toca cambiarse la toalla, 45 minutos para limpiarse o media hora una vez al día. Si nota el olor, ella misma lo ofrece. |
| **Casilleros y gabinetes** | Cinco casilleros y tres gabinetes que se abren. En cuatro huecos se puede esconder algo que se traiga en la mano, y ahí nadie lo encuentra. Los de dirección no se abren enfrente de ella sin permiso. |
| **Secretos** | [`Secretos.cs`](Assets/Scripts/Vida/Secretos.cs): se cuentan en el expediente. Ya está el primero, de 60 ([lista, con spoilers](../../docs/juego-secretos.md)). |

### Vigilancia y máquinas (V2)

| Qué | Cómo funciona |
|---|---|
| **Cámaras** | Seis, solo en áreas comunes: entrada, pasillo, juegos, explanada, alberca y cafetería. El armado falla si aparece una que no esté en esa lista. Barren de lado a lado, no ven por atrás ni a través de muros, y avisan en pantalla cuando te ven ([`CamaraSeguridad.cs`](Assets/Scripts/Vigilancia/CamaraSeguridad.cs)). |
| **Grabaciones** | Guardan las travesuras que se vieron. La directora las revisa a las 8:45 del día hábil siguiente y levanta la queja; también sirven de prueba si alguien encuentra lo que dejaste. Se borran en la grabadora de dirección cuando ella no está. |
| **Monitoreo** | Cuatro pantallas en vivo. Una sola cámara las dibuja por turnos, unas diez veces por segundo y solo con la maestra enfrente ([`Monitoreo.cs`](Assets/Scripts/Vigilancia/Monitoreo.cs)). |
| **Dirección** | Teléfono, expedientes (se puede arrancar una queja), impresora, caja fuerte, micrófono del altavoz y llavero. |
| **Timbre** | La directora se levanta y lo toca a sus horas. Si su oficina no está cargada, suena solo. Tono nuevo de cuatro notas. |
| **Energía** | [`Energia.cs`](Assets/Scripts/Maquinas/Energia.cs): un circuito por edificio, más faroles, timbre, cámaras, bomba, filtro, caldera y general. Sin corriente no hay luz, ventiladores, TV, DVD, cámaras ni timbre. |
| **Agua** | [`Tinacos.cs`](Assets/Scripts/Maquinas/Tinacos.cs): uno para la alberca y otro para lo demás. La bomba sube 90 % por hora del juego y se apaga sola. |
| **Caldera** | [`Caldera.cs`](Assets/Scripts/Maquinas/Caldera.cs): temperatura y presión de la alberca. |
| **Horario** | A las 7:50 abre la intendenta; a las 19:30 se apagan los edificios. |

Todo se guarda en `maestra.json`: tinacos, caldera, botones, grabaciones y la llave.

**Luz por cuarto.** Cada cuarto tiene su apagador (luz y, si hay, ventilador). Blender exporta aparte las piezas de cada cuarto (`static_<material>__<cuarto>`, ver `CUARTOS` en `kinder.py`) y la luz se hornea **dos veces**: con las lámparas prendidas, y a oscuras. La de a oscuras son dos mapas de un canal: lo que entra por las ventanas (`vano_*`, con sus sombras) y lo que llega del cuarto de junto (del pozo a la alberca por el cristal, de la nave a los vestidores por arriba del muro). [`Apagador.cs`](Assets/Scripts/Interaccion/Apagador.cs) pasa de una a otra con el shader [`Nbp/Kinder`](Assets/Shaders/Kinder.shader), que es el Lit de URP con ese cambio. Así un cuarto apagado conserva sus sombras y nunca queda negro parejo.

**Luz de afuera y de adentro.** La luz ambiente ya no es una sola: lo de afuera usa siempre la de afuera (palabra clave `_AFUERA` en los materiales de `kinder_patio.fbx`), y lo que se mueve, la del lugar donde está la maestra. Al cruzar una puerta, [`CicloDiaNoche.cs`](Assets/Scripts/Sistema/CicloDiaNoche.cs) pasa de una a otra en medio segundo.

**DVD.** Cada TV tiene su reproductor ([`ReproductorDvd.cs`](Assets/Scripts/Interaccion/ReproductorDvd.cs)). Los discos son los MP4 de `StreamingAssets/videos`.

**Espejo.** [`Espejo.cs`](Assets/Scripts/Mundo/Espejo.cs) dibuja el cuarto con una segunda cámara, solo cuando la maestra está enfrente. Su cuerpo completo (el de cada maestra, y `<maestra>_traje.fbx` con el traje de baño) está en una capa que solo ve el espejo.

**Taza.** [`AguaTaza.cs`](Assets/Scripts/Interaccion/AguaTaza.cs): el agua escurre del borde, hace remolino, el sifón se la traga y vuelve a llenarse en 7 s.

**Agua.** [`Chorro.cs`](Assets/Scripts/Mundo/Chorro.cs): chorro que se adelgaza y salpica en las llaves; hilos, gotas y charquito en las regaderas.

**Carga por zonas.** Cada edificio es una escena aparte que se carga al acercarse (7 m) y se descarga al alejarse (11 m). El patio siempre está cargado y trae los muros, techos y puertas de los edificios, así que nunca se ve un hueco. En el OPPO cada zona carga en 70–180 ms sin tirones.

**Día y noche.** Reloj configurable (`CicloDiaNoche.minutosRealesPorDia`, 48 por defecto: 2 minutos reales = 1 hora). El sol sale a las 6:30 por el este y se pone a las 19:30. De noche se prenden los faroles, el cielo se oscurece y bajo techo siempre están las lámparas. El horario y los timbres están en [`RelojJuego.cs`](Assets/Scripts/Sistema/RelojJuego.cs):

| Hora | Periodo | Timbre |
|---|---|---|
| 7:30 | Entrada | |
| 8:00 | Clases | ✓ |
| 9:30 | Natación | |
| 10:30 | Receso | ✓ |
| 11:00 | Clases | ✓ |
| 13:00 | Salida | ✓ |
| 14:00 | Tarde (sin niños) | |
| 19:30 | Noche | |

Sábado y domingo no hay clases ni timbre.

**Sonido ambiental.** En dos capas con fundido: la del lugar (pájaros, grillos, goteo, eco, tic-tac) y la de la gente que haya en ese espacio a esa hora: maestros con niños, solo niños (más ruido, risas y gritos), solo maestros o nadie. También hay pasos según el piso, puertas y timbre. **Se generan por código** ([`Sonidos.cs`](Assets/Scripts/Sistema/Sonidos.cs)), sin archivos ni licencias, salvo la descarga del inodoro, que es una grabación CC0. Cualquiera se cambia por una grabación con solo poner el archivo y correr `nbp.sh sonidos` ([lista completa](../../docs/juego-sonidos.md)).

**Rendimiento.**
- Pasto por instancias solo cerca de la maestra y dentro de la vista. Densidad según el nivel: Bajo sin hojitas, Medio 260 por parche a 14 m, Alto 600 a 24 m.
- El pasto, las lámparas, los vidrios y las calcas no proyectan sombra.
- Las puertas solo mueven su colisionador mientras giran.
- Al arrancar se precalientan los shaders de los 240 materiales, de día, de noche y con luz horneada ([`Precalentador.cs`](Assets/Scripts/Sistema/Precalentador.cs)). Eso quitó los tirones.

## Primera rebanada jugable (la biblioteca)

| Qué | Cómo funciona |
|---|---|
| **Biblioteca** | Modelo de Blender exportado a FBX, con colisiones exactas (paredes, estantes, mostrador). Incluye un baño nuevo y una TV en el rincón de lectura. |
| **Primera persona** | Joystick que aparece donde pones el pulgar izquierdo; el lado derecho se arrastra para mirar. En el editor: WASD y clic derecho. |
| **Botón de acción** | Uno solo y contextual, según lo que apunta la mira: «Tomar la pelota», «Abrir la puerta», «Prender la TV», «Abrir el grifo», «Limpiar el charco». |
| **Objetos con física** | Pelotas que rebotan, libros, cojines y una cubeta: se toman, se sueltan y se lanzan. Al caminar contra ellos se empujan. |
| **Puertas** | Entrada doble y puerta del baño con bisagra. Cerradas tapan la vista y amortiguan el ruido. |
| **TV con MP4** | El video se ve en la pantalla de la TV y, al tocarla otra vez, a pantalla completa con Pausa y Cerrar. Por ahora el video viene dentro de la app; después vendrá de la NAS por HTTPS. |
| **Ivette** | La cuidadora de la biblioteca (personaje inventado, hecho con MPFB2). Atiende el mostrador, te sigue con la mirada, habla con voz grabada (o subtítulo mientras falte) y **solo va al baño si sospecha**: si oye una travesura ahí. Un ruido en la sala solo la hace voltear. Si le avientas algo, la primera vez te llama la atención y a la segunda le debes una disculpa; si no vio quién fue, solo pregunta. |
| **Travesura del agua** | Abrir el grifo hace que el agua se desborde y crezca un charco. El ruido se reporta al abrir y cada 6 s. |
| **Testigos aleatorios** | Cada travesura tira un dado por testigo ([`Testigos.cs`](Assets/Scripts/Travesuras/Testigos.cs)). Ver depende de la línea de vista, el campo de visión y la distancia; oír depende del ruido y la distancia, y las paredes lo reducen. Si Ivette **oye**, va a revisar; si **ve**, te atrapa. |
| **Evidencia** | Pisar el charco deja huellas mojadas: Ivette puede seguirlas (50 %). Si no te atrapa, el charco se queda. |
| **Consecuencias** | Si te atrapan, toca limpiar el charco. Si nadie te vio y limpias de todos modos, ganas una **estrella por responsable**. |

Lo que se puede ajustar sin programar:
- **Sensibilidad de los testigos:** `GestorTravesuras.sensibilidad`. 0 = nadie se da cuenta, 1 = normal, 2 = muy atentos.
- **Duración del día:** `CicloDiaNoche.minutosRealesPorDia`.
- **Qué cuenta como sospecha y qué tan fuerte debe ser un pelotazo:** `Sospecha.cs` y `Pelotazo.cs`.

## Configuración (hecha por código)

| Script | Qué hace |
|---|---|
| [`NbpSetup.cs`](Assets/Editor/NbpSetup.cs) | Android 10+, ARM64/IL2CPP, solo horizontal, Vulkan con OpenGL ES 3 de respaldo, ASTC, 3 niveles de calidad URP. |
| [`ImportadorModelos.cs`](Assets/Editor/ImportadorModelos.cs) | Reglas de importación de los FBX de Blender (colisiones, materiales URP). |
| [`NbpKinder.cs`](Assets/Editor/NbpKinder.cs) | Arma el kinder: `Kinder.unity` (patio, luz, maestra, sistemas, interfaz, juegos, timbre, pasto) y una escena por zona en `Scenes/Zonas/` (baños, salones, alberca, administración). Las deja en la lista de compilación. |
| [`NbpRebanada.cs`](Assets/Editor/NbpRebanada.cs) | Arma la zona de la biblioteca (`Zonas/Biblioteca.unity`): Ivette, puertas, grifo, TV y objetos. |
| [`NbpBuild.cs`](Assets/Editor/NbpBuild.cs) | Compila el APK. |

Blender exporta **puntos de referencia con nombre**. Unity los busca por nombre, así que basta con mover algo en Blender y volver a exportar.
- Biblioteca: `spawn_jugador`, `npc_bibliotecaria`, `ruta_rosi_0…5`, `salida_agua`, `punto_charco` y `spawn_pelotas`.
- Kinder ([`kinder.py`](../blender/kinder.py)):
  - `zona_*` y `sala_*`: rectángulos de carga y nombres de los lugares.
  - `puerta_*` con su `puerta_*_dentro` (hacia dónde abre), `lavabo_*` y `agua_*`, `inodoro_*`, `papel_*`, `basura_*`, `regadera_*`, `boton_timbre`.
  - `columpio_N`, `subebaja`, `timbre`, `tv_*`, `reloj_*`, `ventilador_*`, `tubo_parpadea_*` y `luz_*` (lámparas que se hornean). El sufijo `_roto` marca un mueble descompuesto.
  - `asiento_<nombre>_g<giro>`: un lugar para sentarse, con el punto encima del asiento y el giro en grados de Unity.
  - `casillero_N`, `gabinete_N` con su `_dentro`; `guarda_*` (lo que se toma) y `esconde_*` (huecos para esconder).
  - `directora_silla`, `directora_ruta_0…3` y `salon_N_afuera`: por dónde sale de ronda y dónde se para.
  - `comida_<id>`, `menu_cafeteria` y `caja_cafeteria`: las muestras de la vitrina y dónde se compra.
  - `vista_NN_*` y `mirar_NN_*`: paradas del recorrido de prueba.

## Comandos

Todo pasa por [`nbp.sh`](nbp.sh). El teléfono debe estar conectado por USB con la depuración USB activada.

```bash
python3 game/blender/build_all.py   # exporta modelos (GLB para la web, FBX para Unity)
game/unity/nbp.sh escena             # arma el kinder: escena principal y una escena por zona
game/unity/nbp.sh pasos              # una hoja por persona con su caminata (Builds/previa/paso_*.jpg)
game/unity/nbp.sh desfile            # video de todos caminando (Builds/previa/desfile.mp4)
game/unity/nbp.sh escena banos       # rehace solo esa zona (varias: banos,salones; solo la principal: patio)
game/unity/nbp.sh voces              # convierte las grabaciones de Assets/Audio/Voces/fuente
game/unity/nbp.sh sonidos            # corta las grabaciones de Assets/Audio/Cuerpo/fuente
game/unity/nbp.sh puertas            # abre todas las puertas en la Mac y avisa si alguna choca
game/unity/nbp.sh test               # pruebas de Unity
game/unity/nbp.sh all                # compila, instala y abre en el teléfono
game/unity/nbp.sh fps                # fps en vivo
game/unity/nbp.sh shot               # captura de pantalla del teléfono
game/unity/nbp.sh prueba recorrido   # recorrido automático con una captura por parada (Builds/recorrido/)
```

### Pruebas automáticas en el teléfono

[`PruebaAutomatica.cs`](Assets/Scripts/Sistema/PruebaAutomatica.cs) recorre escenarios sin tocar el teléfono. Solo se activa si la app se abre con este parámetro; un usuario normal nunca lo ve:

```bash
game/unity/nbp.sh prueba travesura --es nbpSens 2
```

`nbp.sh prueba` abre la app con el escenario, muestra el log en vivo y termina cuando acaba el recorrido. También acepta `--es nbpHora 21` para empezar a cierta hora.

| Escenario | Qué recorre |
|---|---|
| `recorrido` | 37 paradas, entre ellas: entrada, patio, juegos, los tres baños, salón, alberca, dirección, audiovisual, cuarto de las sentencias, biblioteca y el patio de noche. Por parada reporta el lugar, las zonas cargadas, el ambiente y los fps, y toma una captura. |
| `papel` | Desenrollar, cortar, ensuciar, embarrar, tapar la taza, descargar, bote y pegarlo en la pared. |
| `cuerpo` | Pedo en la biblioteca, no se puede con niños, papel del bolso, queja, regaño y limpieza a las 12. |
| `embarrar` | Lavabo, pizarrón, banca, manija y pared; y limpiarlo. |
| `intendenta`, `asco` | El turno de las 12 completo; Ivette ante una cochinada en el baño y en la sala. |
| `alberca` | Traje, vestidor, espejo, clavado, bombita, buceo, traje sucio abandonado y toalla. |
| `apagadores` | Luz y ventilador de un salón, de día y de noche, y su DVD. |
| `toalla` | Toalla sanitaria, bote del patio, regadera, lavabo y suéter olvidado. |
| `taza` | La descarga por momentos, con un papel adentro. |
| `manos` | Ensuciarse las manos, que Ivette lo note, regaño y lavárselas. |
| `vida` | Sin comer no se puede; comprar un licuado con los botones, tomárselo sentada, que baje a sus horas, gastarlo y la torta del casillero. |
| `diarrea` | Llegar a la taza y descargar dos veces; aguantarse en un salón con niños; el accidente y limpiarlo. |
| `dinero`, `guardado` | Entrega, sueldo, queja, rangos y medallas. `nbp.sh prueba guardado --es nbpSigue 1` lee en otra corrida lo que se guardó. |
| `catastrofe` | Con las tres barras llenas en un salón vacío; limpiar una parte y que la intendenta termine. |
| `juana`, `timbre` | Juana saluda, vende y se niega con manos sucias; la directora se levanta a tocar el timbre. |
| `camaras`, `direccion` | Que la graben, que la directora lo vea al otro día, borrar la cinta; y todo lo que se usa en la oficina. |
| `higiene`, `olor` | Periodo, cambio con y sin repuesto, la taza con la puerta cerrada y abierta, limpiarse; que Juana note el olor y los gases. |
| `ronda` | La directora no la encuentra, sí la encuentra y con permiso; y el pago con una falta. |
| `guardar` | Casilleros y gabinetes: abrir, tomar, esconder y sacar, candado, perfume, remedio y libreta. |
| `banos`, `banoslimpieza` | Los tres baños: contar cubículos, entrar caminando a cada uno y usar el accesible con la puerta cerrada y abierta; y la intendenta con un papel en cada cubículo y las tres tazas accesibles tapadas. |
| `tienda` | Cruzar, entrar, comprar de todo, quedarse sin dinero, poner el rollo nuevo, lavarse con jabón y encontrarla cerrada de noche. |
| `movimiento` | Cada maestra camina frente a la cámara: cuánto patina el pie que pisa, y los fps del recreo. |
| `calles`, `borde` | Los fps en cada tramo de afuera; y 240 empujones contra el borde del mapa para comprobar que nadie se sale. |
| `revision` | Lo reportado el 23 de diciembre: espejo, taza, gas, mochilas, reja a las 17:00, llave a las 19:30, faroles y dormir en su casa. |
| `revision2` | La segunda tanda del 23 de diciembre: el brazo al abrir una puerta, la tienda por enfrente y por atrás, torniquetes, intendencia, botes y la emergencia con su llave. |
| `pozo` | Vaciar la alberca, caminar por el fondo, llenarla con su botón, y el pozo: acceso, escalera, buceo, fondo y la noche. |
| `oscuridad` | Cuartos con la luz apagada, de noche y de día: el pozo con la alberca prendida y al revés, un salón, un baño y la biblioteca. |
| `noche` | El cierre de las 19:30: nadie del personal, los edificios apagados vistos desde afuera, y salir de la nave a la noche. |
| `natacion` | La clase completa: calentar, entrar, burbujas, tabla, flotar, nado libre y salir, con la maestra en el agua. |
| `alarma` | La emergencia con niños y con la maestra adentro: corcheras colgando, los niños en las gradas y los chorros al llenar. |
| `cristal` | El cristal bajo el agua, la caja escondida, la entrada, el equipo del lado del pozo y la sonda. |
| `rescate` | Un niño se cansa: tomar el salvavidas, aventárselo, que llegue a lo bajo y volver a colgarlo. |
| `credencial` | Los fps junto al ciprés de la cafetería, tomar la credencial con la mira, y guardar con la alberca a medias y la P-2 abierta. Después, `prueba guardado --es nbpSigue 1` dice si se conservó. |
| `hondo` | Quedarse sin aire en el pozo y subir; de noche, el canto y el teléfono. |
| `calidad` | De cerca, una foto y los fps de cada falla de [juego-calidad.md](../../docs/juego-calidad.md), con los espejos y tres paradas de noche. |
| `pantalla`, `pantalla0` | Campanita, medidores, pastillas, ventanas y correr; con todo descubierto, y como empieza la maestra. |
| `descubrir` | De santa a cochina: ir al baño de un toque, la toalla sola, el accidente, los tres inodoros y el manual. |
| `gente`, `salida` | Niños y maestras en cada lugar, con fps; formar la fila, llevarla a la reja y entregarla. `--es nbpQuien diana` prueba con otra maestra. |
| `culpa` | Pistas, acusar bien, acusar mal y cuando se la echan a ella. |
| `costo` | Cuántos milisegundos cuesta cada cosa en un salón lleno. |
| `multitud` | Fps con 0, 6, 12, 18 y 24 personas caminando a la vista. |
| `caseta`, `apertura` | Tablero, bomba, llaves, caldera y aparatos; y la intendenta a las 7:50. |
| `sentarse` | Todos los asientos del mapa: se les puede apuntar, la vista no queda dentro de nada y hay dónde pararse. |
| `muebles` | Cubículo, lavabo, inodoro, timbre fuera de horario, columpio, sube y baja, puerta de salón y puerta con clave. |
| `correcciones` | Puerta, inodoro y papel del baño de la biblioteca, dos pelotazos con su disculpa, dos minutos sin travesuras (Ivette no se mueve) y su reacción al timbre y al grifo. |
| `dianoche` | Un día completo en 48 s: hora, periodo, altura del sol, luz, faroles, ambiente y timbres. |
| `travesura`, `tv`, `objetos` | Los de la biblioteca: primero camina hasta ella para que cargue. |

Los resultados salen en el log con la etiqueta `[NBP] prueba:`.

**Cuándo correr qué.** Por cada cambio, `nbp.sh test` y solo los escenarios de lo que se tocó. La lista completa se corre al cerrar un bloque grande, o si cambia algo que usan todos: puertas, manos, personajes, carga de zonas o guardado.

El video de prueba se regenera con:

```bash
ffmpeg -f lavfi -i "testsrc2=size=1280x720:rate=30:duration=20" -f lavfi -i "sine=frequency=440:duration=20" -af volume=0.15 -c:v libx264 -profile:v main -pix_fmt yuv420p -crf 26 -c:a aac -movflags +faststart game/unity/Assets/StreamingAssets/videos/prueba.mp4
```

## Resultados en el OPPO de referencia

### Kinder (F2.1)

| Prueba | Resultado |
|---|---|
| Fluidez en el recorrido | **30.1 fps de promedio** en las 26 paradas (mínimo 28.7, al entrar por primera vez al cuarto de máquinas), nivel Medio, con luz horneada y sombras suaves (bloque M, 22 dic 2026) |
| Carga de zonas | Unos 70–280 ms cada una. El peor cuadro del recorrido fue de 66 ms. |
| Tirones por shaders | El agua, los cuartos con luz horneada y la noche ya no dan tirón (antes, 265 a 546 ms): el precalentador prepara los 240 materiales en cada combinación de luz |
| Muebles | Todos responden: cubículo (90°, abre hacia afuera), lavabo, inodoro, papel a la basura, timbre fuera de horario (reportado), columpio (hasta 20°), sube y baja (13°), puerta de salón, puerta con clave. |
| Baños nuevos (J3) | Se entra caminando a los cubículos de los tres baños, a 30 fps. El accesible se usa con la puerta cerrada y abierta. La intendenta limpió los 18 cubículos y destapó las tres tazas accesibles sin meterse en ningún panel. Las 46 puertas abren sin chocar (22 dic 2026). |
| Movimientos (J3) | El pie que pisa pasó de patinar 55 % a cerca de 20 %, contando arranques y vueltas, y cae al piso 65 % más despacio al caminar y 75 % al correr. 30.2 fps con el recreo lleno (22 dic 2026). |
| Calles y tienda (J3) | **30.2 fps de promedio** afuera (mínimo 29.7), y el recreo lleno de niños sigue a 30. 240 empujones contra el borde: ninguna salida. Las 47 puertas abren sin chocar (22 dic 2026). |
| Lista de calidad (J3) | **30.1 fps de promedio** en 21 paradas de cerca (mínimo 28.7, al cargar los baños), con los espejos de los baños reflejando. 47 puertas y 238 pruebas en verde (22 dic 2026). |
| Pantalla y descubrimiento | 30.2 fps con la pantalla nueva. Corre a 5.7 m/s (camina a 3.2) y aguanta 9 s. El descubrimiento completo, de principio a fin (23 dic 2026). |
| Escoger maestra (J3) | «Entrar» con Diana, su avance aparte, recordarla al reabrir y «Cambiar» para volver a escoger. Con Diana, el escenario `gente` completo a 30 fps. |
| Correcciones (J1) | Las 27 puertas abren sin chocar. Dos pelotazos a 9 m/s: advertencia, consecuencia y disculpa. En 2 minutos sin travesuras Ivette no se movió; el timbre no la manda al baño y el agua sí. |
| Día y noche | El sol de −68° a 68°, faroles prendidos de ~19:30 a ~6:45 y 4 timbres automáticos al día |
| Rebanada dentro del kinder | Ivette (entonces Rosi) vio el grifo abierto, impuso la consecuencia y la dio por cumplida al limpiar |
| Arranque | ~3 s hasta el primer cuadro fluido (incluye 0.8 s de precalentar shaders) |
| APK | 94 MB |

### Biblioteca (rebanada)

| Prueba | Resultado |
|---|---|
| Fluidez en la biblioteca | **30 fps** de promedio (mínimo 26.8) durante 90 s de juego, nivel Medio, OpenGL ES 3 |
| Tomar y lanzar | La pelota sale a ~6 m/s y recorre ~10 m |
| TV | El MP4 (1280×720, H.264/AAC) se reproduce en la TV y a pantalla completa |
| Travesura | Desde el mostrador (24 m, con pared) Rosi no se dio cuenta en 9 tiradas seguidas. En una ronda al azar la oyó a 5 m, la vio a 3.5 m, te atrapó y cerró el grifo. Al limpiar, la consecuencia quedó cumplida. |
| APK | 41 MB |

**Pendientes conocidos:**
- Los personajes son provisionales, en espera de los realistas (MPFB2 + Mixamo).
- La computadora de la biblioteca ya tiene su pantalla de búsqueda, pero todavía no se usa: necesita el catálogo.
- Al arrancar hay ~3 s con la imagen congelada (carga, precalentado y pasto). Conviene una pantalla de carga.
- Un tirón de ~180 ms la primera vez que aparece «…» en un aviso: la fuente dinámica agrega la letra.
- Las zonas se reinician al descargarse: si dejas el grifo de la biblioteca abierto y te vas lejos, al volver está cerrado.
- No hay oclusión precalculada. La carga por zonas y la distancia de dibujo de 100 m bastan para 30 fps.
- Los espejos de los baños no reflejan: solo el del vestidor de maestras.

## Pruebas de Unity (268)

| Archivo | Qué prueba |
|---|---|
| [`TestigosTests.cs`](Assets/Tests/EditMode/TestigosTests.cs) | Con una pared nunca te ven. De cerca y de frente casi siempre te atrapan. De espaldas solo oyen. Lejos, nadie. Del mostrador al baño es raro pero posible. La sensibilidad ajusta la frecuencia. Misma semilla, mismo resultado. |
| [`RevisionTests.cs`](Assets/Tests/EditMode/RevisionTests.cs) | La mano va a la manija del lado de la maestra, el torniquete da un tercio de vuelta, la llave de emergencia solo es de quien nada, y cada persona habla con su color. |
| [`PozoTests.cs`](Assets/Tests/EditMode/PozoTests.cs) | La alarma vacía y solo el botón llena, el pozo tarda una noche en moverse, el aire se acaba y vuelve, la alberca y el pozo no se afectan, las corcheras cuelgan sin agua, la clase de natación va en orden, nadie dobla las rodillas al revés al nadar e Ivette solo está en su horario. |
| [`CalidadDispositivoTests.cs`](Assets/Tests/EditMode/CalidadDispositivoTests.cs) | El nivel de calidad elegido según el teléfono. |
| [`RelojJuegoTests.cs`](Assets/Tests/EditMode/RelojJuegoTests.cs) | El reloj avanza según la duración del día, cruza la medianoche y cambia de día, y reconoce el fin de semana. El horario dice qué toca a cada hora y cuándo suena el timbre, incluso al cruzar la medianoche. El sol sale del este, culmina al mediodía, es simétrico y de noche está bajo el horizonte. |
| [`ZonasTests.cs`](Assets/Tests/EditMode/ZonasTests.cs) | Distancia a una zona, esquinas invertidas, cargar al acercarse y descargar al alejarse, sin parpadeo en el borde (histéresis), y la sala más pequeña gana. |
| [`IvetteTests.cs`](Assets/Tests/EditMode/IvetteTests.cs) | Solo un ruido en el baño la manda a revisar; el timbre no. Un pelotazo cuenta si lo aventó la maestra y con fuerza; primero advierte y luego castiga; sin ver quién fue, no castiga. Cada consecuencia se paga con su propia tarea. |
| [`PapelTests.cs`](Assets/Tests/EditMode/PapelTests.cs) | La tira mide lo desenrollado y no atraviesa el piso; el horario de limpieza, incluido el fin de semana; cuándo sospecha Ivette y cuándo se tapa la taza. |
| [`RutasTests.cs`](Assets/Tests/EditMode/RutasTests.cs) | Los personajes rodean los muebles sin atravesarlos. |
| [`FrasesTests.cs`](Assets/Tests/EditMode/FrasesTests.cs) | Las frases rotan sin repetirse y el guion las trae todas. |
| [`TiendaTests.cs`](Assets/Tests/EditMode/TiendaTests.cs) | Horario de la tienda, lo que cabe en la bolsa, los dulces y el límite del mapa. |
| [`MarchaTests.cs`](Assets/Tests/EditMode/MarchaTests.cs) | El paso crece con la velocidad, el pie que pisa no patina ni azota, y nadie arranca ni frena de golpe. |
| [`AlbercaYRopaTests.cs`](Assets/Tests/EditMode/AlbercaYRopaTests.cs) | Profundidad y clavados, penumbra, discos, prendas anónimas, agua, y que los pasos y los sonidos del cuerpo salgan como deben. |
| [`TazaYManosTests.cs`](Assets/Tests/EditMode/TazaYManosTests.cs) | El nivel del agua durante la descarga, y cuándo la delatan las manos sucias. |
| [`VidaTests.cs`](Assets/Tests/EditMode/VidaTests.cs) | El menú acordado, cuándo llega cada cosa, que sin barra no salga nada y que mientras más había más salga, el riesgo de diarrea y las mezclas, el turno, el sueldo, la multa, los rangos, las medallas, y que se guarde y se lea igual. |
| [`AgendaTests.cs`](Assets/Tests/EditMode/AgendaTests.cs), [`CulpaTests.cs`](Assets/Tests/EditMode/CulpaTests.cs) | Que no haya dos grupos en el mismo cuarto, el desayuno de Diana, la salida; y que las maldades ajenas nunca caigan donde hay niños, las coartadas y las acusaciones. |
| [`HigieneTests.cs`](Assets/Tests/EditMode/HigieneTests.cs) | El ciclo, cuánto aguanta cada toalla, el olor y el perfume, el riesgo de la puerta abierta, los gases, las rondas, el pago con faltas, los permisos y los secretos. |
| [`VigilanciaYMaquinasTests.cs`](Assets/Tests/EditMode/VigilanciaYMaquinasTests.cs) | Salpicaduras, horario de Juana, tinacos y llaves de paso, energía y general, caldera y su válvula, apertura, y que las grabaciones se revisen una vez y se puedan borrar. |
| [`AmbienteTests.cs`](Assets/Tests/EditMode/AmbienteTests.cs) | El sonido de cada lugar, quién está en cada espacio según la hora, las quejas, y qué piso es según el nombre del colisionador (pasos). |
