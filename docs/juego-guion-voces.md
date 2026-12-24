# Guion de voces

Frases de todos los personajes, con voces generadas. Son **558** y se pueden grabar por partes: mientras falte una grabación, el juego muestra solo el subtítulo.

**Cómo entregarlas**
1. Un archivo por frase, con el nombre exacto de la primera columna (por ejemplo `ivette-sucio-1`). Sirve cualquier formato del celular.
2. Ponlas en `game/unity/Assets/Audio/Voces/fuente/`.
3. Corre `game/unity/nbp.sh voces`: les quita el silencio de las orillas y empareja el volumen. Después hay que rehacer las zonas y compilar.

**Al grabar:** cuarto silencioso, celular a un palmo de la boca y una sola toma por archivo. Los ruidos (la arcada, el «iuggh») ayudan mucho.

**En el juego:** la voz sale de donde está el personaje y solo se oye si la maestra está cerca (10 m o menos), más bajita conforme se aleja. Las frases de cada situación van rotando: salen todas antes de repetir.

El «¡iuggh!» suelto de la intendenta va como `iuggg-intendenta` y suena cuando a su frase de asco todavía le falta grabación. Las de pipí y popo (`iuggg-pipi`, `iuggg-popo`) son de Ivette para cuando un niño haga la travesura en la biblioteca (entrega J4).

## Ivette

### Al entrar a la biblioteca
*Tono: amable, voz bajita de biblioteca.*

| Archivo | Frase |
|---|---|
| `ivette-saludo-1` | ¡Hola, maestra! Bienvenida a la biblioteca. |
| `ivette-saludo-2` | Buenas, maestra. Pásele, está abierto. |
| `ivette-saludo-3` | ¡Qué gusto verla, maestra! Bajito, por favor. |

### Oye algo en el baño
*Tono: extrañada.*

| Archivo | Frase |
|---|---|
| `ivette-ruido-1` | ¿Y ese ruido? Voy a ver… |
| `ivette-ruido-2` | ¿Qué se oyó en el baño? |
| `ivette-ruido-3` | Mmm… eso no me gustó. Voy a asomarme. |

### Oye algo en la sala
*Tono: sorprendida.*

| Archivo | Frase |
|---|---|
| `ivette-sala-1` | ¿Qué fue ese ruido? |
| `ivette-sala-2` | ¿Quién anda ahí? |

### La maestra tardó mucho en el baño
*Tono: sospechando.*

| Archivo | Frase |
|---|---|
| `ivette-tardanza-1` | Se tardó mucho en el baño… voy a ver. |
| `ivette-tardanza-2` | ¿Tanto tiempo ahí adentro? Aquí hay gato encerrado. |

### Ve algo raro de lejos y va hacia allá
*Tono: curiosa.*

| Archivo | Frase |
|---|---|
| `ivette-extrana-1` | ¿Y eso? A ver… |
| `ivette-extrana-2` | ¿Qué es eso que está allá? |
| `ivette-extrana-3` | No me diga que es lo que creo que es… |

### Papel tirado, limpio
*Tono: molesta, sin asco.*

| Archivo | Frase |
|---|---|
| `ivette-papel-1` | ¡Mira nada más! ¡Todo el papel regado! |
| `ivette-papel-2` | ¡Ay, qué cochinos! El papel va en el bote. |
| `ivette-papel-3` | ¿Y este papelero? ¡Ni que fuera serpentina! |
| `ivette-papel-4` | ¿Quién vació el rollo? ¡Con lo caro que está! |
| `ivette-papel-5` | No, no, no… el piso no es basurero. |

### Papel sucio
*Tono: mucho asco, casi una arcada.*

| Archivo | Frase |
|---|---|
| `ivette-sucio-1` | ¡Guácala! ¡¿Quién dejó esto aquí?! |
| `ivette-sucio-2` | ¡Iugh! ¡Qué cochinada! Me voy a vomitar… |
| `ivette-sucio-3` | ¡No, no, no! ¡Esto es un asco! |
| `ivette-sucio-4` | ¡Fuchi! ¡Huele hasta el mostrador! |
| `ivette-sucio-5` | ¡Ay, mis ojos! ¡Y mi nariz! |
| `ivette-sucio-6` | ¡Santo cielo! ¡¿Pero qué comieron?! |

### Algo embarrado
*Tono: asco e indignación.*

| Archivo | Frase |
|---|---|
| `ivette-embarrada-1` | ¡Embarraron todo! ¡Qué puercada! |
| `ivette-embarrada-2` | ¡Iugh! ¡¿Con qué mancharon aquí?! |
| `ivette-embarrada-3` | ¡No puede ser! ¡Si apenas ayer estaba limpio! |
| `ivette-embarrada-4` | Dígame que es chocolate… ¡No, no es chocolate! |
| `ivette-embarrada-5` | ¡Qué asco! ¡Esto no es un lienzo! |

### Inodoro tapado
*Tono: asco y desesperación.*

| Archivo | Frase |
|---|---|
| `ivette-tapada-1` | ¡Ay, no! ¡Taparon el baño! ¡Qué peste! |
| `ivette-tapada-2` | ¡Se está desbordando! ¡Háganse para atrás! |
| `ivette-tapada-3` | ¡¿Pues cuánto papel le echaron?! |
| `ivette-tapada-4` | ¡Uf! ¡Aquí ya no se puede ni respirar! |

### Le toca a la maestra recogerlo
*Tono: firme.*

| Archivo | Frase |
|---|---|
| `ivette-recoja-1` | Eso no me toca a mí. ¡Maestra, venga a recogerlo! |
| `ivette-recoja-2` | Yo cuido libros, no cochinadas. ¡Recójalo, por favor! |
| `ivette-recoja-3` | A mí no me mire, maestra. Usted lo ensució, usted lo limpia. |

### La maestra ya limpió
*Tono: aliviada.*

| Archivo | Frase |
|---|---|
| `ivette-gracias-1` | Gracias, maestra. Y lávese las manos, por favor. |
| `ivette-gracias-2` | Así sí. Ahora, jabón y agua, ¿eh? |

### Le avientan papel
*Tono: ofendida.*

| Archivo | Frase |
|---|---|
| `ivette-encima-1` | ¡Oiga, maestra! ¡No me aviente papel! |
| `ivette-encima-2` | ¡¿Qué le pasa?! ¡No soy bote de basura! |

### Le avientan papel sucio
*Tono: grito de asco.*

| Archivo | Frase |
|---|---|
| `ivette-encima-sucio-1` | ¡Iugh! ¡Me lo aventó! ¡Qué asco, maestra! |
| `ivette-encima-sucio-2` | ¡Quítenmelo, quítenmelo! ¡Aaay! |

### Ve a la maestra con el agua abierta
*Tono: regañando.*

| Archivo | Frase |
|---|---|
| `ivette-agua-vio-1` | ¡Maestra! ¡Vi lo del agua! Le toca limpiar el charco del baño. |
| `ivette-agua-vio-2` | ¡Ajá, la vi! Cierre esa llave y limpie el charco. |

### Encuentra a la maestra junto al charco
*Tono: regañando.*

| Archivo | Frase |
|---|---|
| `ivette-agua-ahi-1` | ¡Maestra! ¿Usted dejó el agua así? Le toca limpiar el charco. |

### Sigue las huellas mojadas
*Tono: como detective.*

| Archivo | Frase |
|---|---|
| `ivette-agua-huellas-1` | Mmm… estas huellas mojadas llevan hasta usted, maestra. Le toca limpiar. |

### No sabe quién dejó el agua
*Tono: resignada.*

| Archivo | Frase |
|---|---|
| `ivette-agua-nadie-1` | ¿Quién habrá dejado el agua así? Ni modo, lo arreglo yo… |

### La maestra limpió el charco
*Tono: contenta.*

| Archivo | Frase |
|---|---|
| `ivette-charco-1` | ¡Gracias, maestra! Así sí da gusto. |

### No encuentra nada
*Tono: confundida.*

| Archivo | Frase |
|---|---|
| `ivette-nada-1` | Mmm, nada por aquí. |
| `ivette-nada-2` | Habrá sido el viento… |

### Le pegan y no vio quién
*Tono: dolor y enojo.*

| Archivo | Frase |
|---|---|
| `ivette-quien-1` | ¡Ay! ¿Quién aventó eso? |
| `ivette-quien-2` | ¡Auch! ¡¿Quién fue?! |

### Primer pelotazo
*Tono: dolor, pero amable.*

| Archivo | Frase |
|---|---|
| `ivette-cuidado-1` | ¡Ay! ¡Cuidado, maestra! Aquí adentro no se avienta nada. |
| `ivette-cuidado-2` | ¡Auch! ¡Maestra, que duele! |

### Segundo pelotazo
*Tono: enojada.*

| Archivo | Frase |
|---|---|
| `ivette-disculpa-1` | ¡Otra vez! Eso no se hace, maestra. Me debe una disculpa. |

### Le piden disculpas
*Tono: tranquila.*

| Archivo | Frase |
|---|---|
| `ivette-perdon-1` | Está bien, maestra, disculpa aceptada. Las pelotas, en el patio. |

### Encontró lo amarillo o lo café, o una embarrada
*Tono: firme, tapándose la nariz.*

| Archivo | Frase |
|---|---|
| `ivette-queja-1` | ¡Esto ya es demasiado! Voy a levantar una queja en dirección. |
| `ivette-queja-2` | ¡Ah, no! De esto se entera la directora. |
| `ivette-queja-3` | ¡Se acabó! Queja por escrito, y con copia. |

### Oye un pedo
*Tono: sorprendida, casi se ríe.*

| Archivo | Frase |
|---|---|
| `ivette-pedo-1` | ¡Maestra! ¡Es biblioteca, no gasera! |
| `ivette-pedo-2` | ¿Eso fue la silla… o fue usted? |
| `ivette-pedo-3` | ¡Uy! Abran una ventana, por favor. |
| `ivette-pedo-4` | Guarde silencio… en todos los sentidos. |

### Le ve o le huele las manos sucias
*Tono: alarmada.*

| Archivo | Frase |
|---|---|
| `ivette-manos-1` | ¡Maestra, sus manos! ¡No me toque ningún libro! |
| `ivette-manos-2` | ¿Qué trae en las manos? ¡Ay, no, no me diga! |
| `ivette-manos-3` | Huele… ¿es usted? ¡Son sus manos! |

## Intendenta

### Papel tirado, limpio
*Tono: cansada, de todos los días.*

| Archivo | Frase |
|---|---|
| `intendenta-papel-1` | ¡Otra vez el papel en el piso! |
| `intendenta-papel-2` | ¿Y todo este papel? ¡Qué desperdicio! |
| `intendenta-papel-3` | El bote está ahí, a un paso… ¡a un paso! |
| `intendenta-papel-4` | Yo barro y ellos riegan. Yo barro y ellos riegan. |

### Papel sucio
*Tono: asco total, tapándose la nariz.*

| Archivo | Frase |
|---|---|
| `intendenta-sucio-1` | ¡Guácala! ¡Qué asquerosidad! |
| `intendenta-sucio-2` | ¡Iugh! ¡No puede ser! ¿Quién hace esto? |
| `intendenta-sucio-3` | ¡Fuchi! ¡Esto huele horrible! |
| `intendenta-sucio-4` | ¡Aaagh! ¡Yo no gano para esto! |
| `intendenta-sucio-5` | ¡Virgen santa! ¡Tráiganme un cubrebocas! |

### Algo embarrado
*Tono: asco e incredulidad.*

| Archivo | Frase |
|---|---|
| `intendenta-embarrada-1` | ¡¿Hasta en la pared?! ¡Pero cómo le hacen! |
| `intendenta-embarrada-2` | ¡Iuggh! ¡Y todavía está fresco! |
| `intendenta-embarrada-3` | ¡Qué bárbaros! ¡Esto sale solo con cloro! |
| `intendenta-embarrada-4` | No es pintura… ¡no es pintura! |

### Inodoro tapado
*Tono: asco y coraje.*

| Archivo | Frase |
|---|---|
| `intendenta-tapada-1` | ¡Puaj! ¡Lo taparon otra vez! |
| `intendenta-tapada-2` | ¡Ay, Dios! ¿Qué le echaron a esto? |
| `intendenta-tapada-3` | ¡Ya ni la bomba va a poder con esto! |

### Se pone a limpiar lo sucio
*Tono: resignada, aguantando la respiración.*

| Archivo | Frase |
|---|---|
| `intendenta-ni-modo-1` | Ni modo… me toca. |
| `intendenta-ni-modo-2` | Respira por la boca… respira por la boca… |
| `intendenta-ni-modo-3` | Guantes, cloro y valor. |

### Se pone a limpiar lo que no está sucio
*Tono: aburrida.*

| Archivo | Frase |
|---|---|
| `intendenta-rutina-1` | Todos los días es lo mismo. |
| `intendenta-rutina-2` | A ver, con permiso… |
| `intendenta-rutina-3` | Un día de estos me hago maestra. |

### Cacha a la maestra tirando papel
*Tono: regañando.*

| Archivo | Frase |
|---|---|
| `intendenta-vio-1` | ¡Maestra, la vi! Eso va en el bote. |
| `intendenta-vio-2` | ¡Ajá! ¡Con que era usted! |

### Cacha a la maestra ensuciando
*Tono: escandalizada.*

| Archivo | Frase |
|---|---|
| `intendenta-vio-sucio-1` | ¡Maestra! ¡No sea cochina, la estoy viendo! |
| `intendenta-vio-sucio-2` | ¡¿Usted?! ¡Y yo culpando a los niños! |

### Oye un pedo
*Tono: burlona.*

| Archivo | Frase |
|---|---|
| `intendenta-pedo-1` | ¡Salud, maestra! |
| `intendenta-pedo-2` | ¡Ándele! ¡Y luego dicen que es la tubería! |
| `intendenta-pedo-3` | Eso no lo quita ni el cloro. |

### Le ve o le huele las manos sucias a la maestra
*Tono: triunfante: ya la cachó.*

| Archivo | Frase |
|---|---|
| `intendenta-manos-1` | ¡Ajá! ¡Con que era usted, maestra! |
| `intendenta-manos-2` | ¡Mire nada más esas manos! ¡Y yo tallando paredes! |
| `intendenta-manos-3` | El jabón está ahí para usarse, maestra. |

## Directora

### La maestra entra a dirección
*Tono: seca, sin levantar la vista.*

| Archivo | Frase |
|---|---|
| `directora-saludo-1` | Pásele, maestra. Y cierre… no, mejor deje abierto. |
| `directora-saludo-2` | ¿Ahora qué se le ofrece, maestra? |
| `directora-saludo-3` | Si viene por permisos, hoy no hay. |

### Queja: dejó lo amarillo
*Tono: regaño serio.*

| Archivo | Frase |
|---|---|
| `directora-amarillo-1` | Maestra, me reportan un charco… y no fue una gotera. |
| `directora-amarillo-2` | Tenemos tres baños, maestra. ¡Tres! Y usted escogió el piso. |
| `directora-amarillo-3` | ¿Le doy un mapa para que encuentre el baño? |
| `directora-amarillo-4` | Llevo veinte años en esto y nunca había firmado una queja así. |
| `directora-amarillo-5` | Los niños ya dejaron el pañal, maestra. ¿Usted cuándo? |

### Queja: dejó lo café
*Tono: regaño indignado.*

| Archivo | Frase |
|---|---|
| `directora-cafe-1` | Maestra… dígame que fue un perro. Por favor, dígame que fue un perro. |
| `directora-cafe-2` | ¡Eso que dejó tiene que ir en su expediente! ¡La queja, digo! |
| `directora-cafe-3` | La intendenta pidió aumento por su culpa. ¡Y se lo voy a dar! |
| `directora-cafe-4` | Hay cosas que se hacen sentada, maestra. En el baño. |
| `directora-cafe-5` | ¿Usted sabe lo que es explicarle esto a la supervisora? |

### Queja: embarró algo
*Tono: regaño incrédulo.*

| Archivo | Frase |
|---|---|
| `directora-embarrada-1` | El arte moderno se hace con pintura, maestra. ¡Con pintura! |
| `directora-embarrada-2` | ¿Las paredes le hicieron algo, maestra? |
| `directora-embarrada-3` | Me pidieron murales para el kínder… ¡pero no de esos! |
| `directora-embarrada-4` | ¿Con qué cara le digo a los papás que no es chocolate? |
| `directora-embarrada-5` | Va a tallar eso hasta que me vea reflejada. |

### Queja: le vieron las manos sucias
*Tono: con asco, sin querer acercarse.*

| Archivo | Frase |
|---|---|
| `directora-manos-1` | Enséñeme las manos, maestra. No, mejor no me las enseñe. |
| `directora-manos-2` | ¿Y con esas manos reparte usted el lonche? |
| `directora-manos-3` | Eso que trae en las uñas no es plastilina, ¿verdad? |
| `directora-manos-4` | No me salude de mano, maestra. Ni hoy ni nunca. |
| `directora-manos-5` | Ya sé quién fue. Traigo la prueba enfrente… y la estoy oliendo. |

### La maestra llega con las manos sucias
*Tono: tajante.*

| Archivo | Frase |
|---|---|
| `directora-lavese-1` | ¡Primero lávese! Con jabón. Dos veces. |
| `directora-lavese-2` | Al lavabo, maestra. Y no toque la perilla. |

### Oye un pedo en su oficina
*Tono: ofendida.*

| Archivo | Frase |
|---|---|
| `directora-pedo-1` | ¡Maestra! ¡Que es mi oficina! |
| `directora-pedo-2` | Y luego dicen que la que huele mal soy yo. |
| `directora-pedo-3` | Lo voy a anotar, maestra. Con hora y todo. |
| `directora-pedo-4` | ¡Abra esa puerta! ¡Y la ventana también! |

### Después del regaño, si aún está sucio
*Tono: tajante.*

| Archivo | Frase |
|---|---|
| `directora-limpie-1` | Ahora vaya y límpielo. Y no quiero ver ni la sombra. |
| `directora-limpie-2` | Agarre una jerga, maestra. Ya sabe dónde. |
| `directora-limpie-3` | Limpie eso y aquí no pasó nada… casi. |

### Después del regaño, si ya estaba limpio
*Tono: resignada.*

| Archivo | Frase |
|---|---|
| `directora-ya-1` | Ya lo limpiaron por usted. Dé las gracias y no lo repita. |
| `directora-ya-2` | Váyase a su salón, y que sea la última. |

## Intendenta: al abrir el kinder

| Archivo | Frase |
|---|---|
| `intendenta-abre-1` | Luces listas, agua lista… y yo sin mi café. |
| `intendenta-abre-2` | A ver, bomba, no me falles hoy. |
| `intendenta-abre-3` | Ya quedó. Si se va la luz, no fui yo. |

## Directora: cámaras, llaves y timbre

### Vio la grabación de las cámaras

| Archivo | Frase |
|---|---|
| `directora-grabada-1` | Vi la cámara, maestra. Dos veces. Y me tuve que ir por un café. |
| `directora-grabada-2` | ¿Usted cree que esas cámaras son de adorno? |
| `directora-grabada-3` | Salió muy bien en el video. Lástima de lo que estaba haciendo. |
| `directora-grabada-4` | Le puse pausa, maestra. Justo en la peor parte. |
| `directora-grabada-5` | La tecnología no perdona, y yo tampoco. |

### La maestra quiere ver las grabaciones

| Archivo | Frase |
|---|---|
| `directora-camaras-1` | Esas grabaciones las veo yo, gracias. |
| `directora-camaras-2` | ¿Qué busca ahí, maestra? ¿Algo que borrar? |

### La maestra toma las llaves

| Archivo | Frase |
|---|---|
| `directora-llaves-1` | Esas llaves no son suyas. Déjelas donde estaban. |
| `directora-llaves-2` | ¿A dónde va con mi llavero? |

### Toca el timbre y no suena

| Archivo | Frase |
|---|---|
| `directora-sinluz-1` | ¿Y ahora qué le pasa al timbre? |
| `directora-sinluz-2` | ¿Quién apagó esto? ¡Que alguien vaya a máquinas! |

## Juana (cafetería)

Tono: cálida y directa, de las que dan consejos sin que se los pidan.

### Al llegar a la barra

| Archivo | Frase |
|---|---|
| `juana-saludo-1` | Pásele, maestra. ¿Qué le sirvo? |
| `juana-saludo-2` | ¡Buenas! Hoy los molletes salieron doraditos. |
| `juana-saludo-3` | Ande, siéntese, que trae cara de no haber comido. |
| `juana-saludo-4` | ¿Lo de siempre, maestra? ¿O hoy sí se anima con los tacos? |

### Al vender

| Archivo | Frase |
|---|---|
| `juana-venta-1` | Aquí tiene, calientito. ¡Provecho! |
| `juana-venta-2` | Buena elección. Ese lo hice yo. |
| `juana-venta-3` | Con confianza, maestra: las salsas están en la mesa. |
| `juana-venta-4` | Le puse un poquito más, no le diga a la directora. |

### Al vender chatarra

| Archivo | Frase |
|---|---|
| `juana-chatarra-1` | Eso no alimenta, pero cómo gusta, ¿verdad? |
| `juana-chatarra-2` | ¿Otra vez chatarra? Luego no se queje de la panza. |
| `juana-chatarra-3` | Bueno… es su estómago, no el mío. |

### Papaya o café sin haber comido

| Archivo | Frase |
|---|---|
| `juana-ayunas-1` | ¿En ayunas? Uy, maestra. Tenga el baño cerca. |
| `juana-ayunas-2` | Eso sin comida cae de peso… y sale volando. |
| `juana-ayunas-3` | Se lo vendo, pero yo no limpio. |

### Si trae las manos sucias

| Archivo | Frase |
|---|---|
| `juana-manos-1` | Con esas manos no le vendo ni agua. ¡Lávese! |
| `juana-manos-2` | ¡Ay, no! ¿Qué agarró? Vaya al lavabo primero. |
| `juana-manos-3` | En mi barra no se pone eso, maestra. |

### Si huele un pedo

| Archivo | Frase |
|---|---|
| `juana-pedo-1` | ¡Maestra! ¡Que aquí se come! |
| `juana-pedo-2` | Eso no fue la olla de los frijoles… |
| `juana-pedo-3` | Ventile, ventile. ¡Qué barbaridad! |

### Si la ve haciendo una cochinada

| Archivo | Frase |
|---|---|
| `juana-vio-1` | ¡En mi cafetería no! Ahorita mismo le aviso a la directora. |
| `juana-vio-2` | ¡Lo vi todo, maestra! ¡Qué cochinada! |
| `juana-vio-3` | Yo aquí sirvo comida, ¿cómo se atreve? |

## Ivette: higiene

### Le huele a la maestra

| Archivo | Frase |
|---|---|
| `ivette-olor-1` | Maestra, no es por nada, pero… huele. A usted. |
| `ivette-olor-2` | ¿Abrimos la ventana? Abramos la ventana. |
| `ivette-olor-3` | Con todo respeto: el baño está al fondo, y tiene papel. |

### La encuentra en la taza con la puerta abierta

| Archivo | Frase |
|---|---|
| `ivette-puerta-1` | ¡Maestra, cierre esa puerta! ¡Qué cochina! |
| `ivette-puerta-2` | ¡Ay! ¡No vi nada! ¡Ciérrele! |
| `ivette-puerta-3` | ¡Esto es una biblioteca, no una exhibición! |

## Intendenta: higiene

### Le huele a la maestra

| Archivo | Frase |
|---|---|
| `intendenta-olor-1` | Uy, maestra. Y no es la coladera, ¿eh? |
| `intendenta-olor-2` | Yo limpio pisos. Usted, límpiese usted. |
| `intendenta-olor-3` | Hay jabón, hay agua y hay papel. Se lo digo con cariño. |

### La encuentra en la taza con la puerta abierta

| Archivo | Frase |
|---|---|
| `intendenta-puerta-1` | ¡Cochina! ¡Cierre la puerta, maestra! |
| `intendenta-puerta-2` | ¡Ay, mis ojos! ¡Y esos no los puedo tallar! |
| `intendenta-puerta-3` | ¡Yo instalé esa puerta para algo! |

## Juana: higiene

### Le huele a la maestra

| Archivo | Frase |
|---|---|
| `juana-olor-1` | Eso no sale de mi cocina, maestra. |
| `juana-olor-2` | Huele a que alguien no se limpió. Y no soy yo. |
| `juana-olor-3` | Le vendo una torta, pero para llevar. |

### La encuentra en la taza con la puerta abierta

| Archivo | Frase |
|---|---|
| `juana-puerta-1` | ¡Maestra! ¡Se le va a salir el alma! ¡Cierre! |
| `juana-puerta-2` | ¡Qué cochina! Y yo con las manos en la masa. |
| `juana-puerta-3` | ¡Ya no me va a pasar el almuerzo! |

## Directora: ronda, permisos e higiene

### Pasa a su salón y ahí está

| Archivo | Frase |
|---|---|
| `directora-ronda-1` | Muy bien, maestra. Así me gusta: con su grupo. |
| `directora-ronda-2` | Nada más paso a ver. Siga, siga. |
| `directora-ronda-3` | Todo en orden. Milagro. |

### Pasa a su salón y no está

| Archivo | Frase |
|---|---|
| `directora-falta-1` | ¿Y la maestra de este grupo? |
| `directora-falta-2` | Aquí falta alguien… y ya sé quién. |
| `directora-falta-3` | Lo voy a anotar. Con tinta. |

### Se la topa en el patio en horas de clase

| Archivo | Frase |
|---|---|
| `directora-fuera-1` | ¿Qué hace usted aquí, maestra? ¿Y su grupo? |
| `directora-fuera-2` | A su salón, maestra. ¡Ahorita! |
| `directora-fuera-3` | ¿Paseando en horas de clase? Qué bonito. |

### Le da permiso

| Archivo | Frase |
|---|---|
| `directora-permiso-1` | Ándele, vaya. Pero no se me tarde. |
| `directora-permiso-2` | Media hora, maestra. Y contando. |
| `directora-permiso-3` | Está bien. Yo le aviso a su grupo. |

### No le da permiso

| Archivo | Frase |
|---|---|
| `directora-permiso-no-1` | Otro permiso no, maestra. Ya le di uno hoy. |
| `directora-permiso-no-2` | ¿Y su grupo? No, señora. Regrese al salón. |

### Le sugiere ir a cambiarse la toalla

| Archivo | Frase |
|---|---|
| `directora-toalla-1` | Maestra, venga. Entre nosotras: ya le toca cambiarse. Le doy permiso. |
| `directora-toalla-2` | Nos pasa a todas. En mi gabinete hay toallas; tome una y vaya. |
| `directora-toalla-3` | Vaya a cambiarse, maestra. Yo le echo un ojo a su grupo. |

### Nota que no se limpió

| Archivo | Frase |
|---|---|
| `directora-olor-1` | Maestra, acérquese… no, mejor aléjese. |
| `directora-olor-2` | Alguien no se limpió. Le doy permiso: vaya y arréglelo. |
| `directora-olor-3` | Para eso hay papel, maestra. Vaya, pero ya. |

### Queja: hace del baño con la puerta abierta

| Archivo | Frase |
|---|---|
| `directora-puerta-1` | Me dicen que hace del baño con la puerta abierta. ¡Maestra, por Dios! |
| `directora-puerta-2` | Las puertas se cierran, maestra. Para eso traen pasador. |
| `directora-puerta-3` | ¿Le compro una cortina, o ya entendió? |
| `directora-puerta-4` | En veinte años nadie me había pedido una junta por esto. ¡Por una puerta! |
| `directora-puerta-5` | Sus compañeras ya no quieren pasar por ahí, maestra. Imagínese. |

### La maestra abre un gabinete sin permiso

| Archivo | Frase |
|---|---|
| `directora-gabinete-1` | ¿Qué busca en mi gabinete, maestra? |
| `directora-gabinete-2` | Eso se pide primero. ¡Ciérrele! |

## Selene, Miranda, Yunina y Diana

Las cuatro dicen las mismas frases, cada una con su voz. Al grabar, cambia `companera` por su nombre: `selene-clase-1`, `diana-clase-1`…

### Dando clase

| Archivo | Frase |
|---|---|
| `companera-clase-1` | A ver, ¿quién me dice qué día es hoy? |
| `companera-clase-2` | Manos arriba los que ya terminaron. |
| `companera-clase-3` | Muy bien. Ahora todos juntos, otra vez. |
| `companera-clase-4` | Los crayones se comparten, no se muerden. |
| `companera-clase-5` | Uno por uno, que sí los oigo a todos. |

### Cuidando el recreo

| Archivo | Frase |
|---|---|
| `companera-recreo-1` | ¡Sin empujar en la resbaladilla! |
| `companera-recreo-2` | ¡Túrnense los columpios! |
| `companera-recreo-3` | Diez minutos más y a lavarse las manos. |

### En la alberca

| Archivo | Frase |
|---|---|
| `companera-alberca-1` | ¡En la orilla no se corre! |
| `companera-alberca-2` | Pataleen fuerte, ¡eso es! |
| `companera-alberca-3` | Los que esperan, sentaditos. |

### Desayunando (Diana)

| Archivo | Frase |
|---|---|
| `companera-desayuno-1` | Mis quince minutos de paz. No me los quite. |
| `companera-desayuno-2` | Si preguntan por mí, no me ha visto. |
| `companera-desayuno-3` | Pruebe los molletes, maestra. Hoy quedaron buenos. |

### Cacha a la maestra

| Archivo | Frase |
|---|---|
| `companera-vio-1` | ¡Maestra! ¡¿Qué está haciendo?! Esto lo va a saber la directora. |
| `companera-vio-2` | ¡No, no, no! ¡Aquí no! ¡Qué cochinada! |
| `companera-vio-3` | Yo eso no lo vi… ¡Claro que lo vi! |

### Oye un pedo

| Archivo | Frase |
|---|---|
| `companera-pedo-1` | ¡Ay, maestra! ¡Avise! |
| `companera-pedo-2` | Salud… supongo. |
| `companera-pedo-3` | Voy a hacer como que fue la silla. |

### Le ve las manos sucias

| Archivo | Frase |
|---|---|
| `companera-manos-1` | ¿Qué trae en las manos? No, mejor no me diga. |
| `companera-manos-2` | Lávese antes de tocar nada, por favor. |
| `companera-manos-3` | ¡Aléjese de mi café con esas manos! |

### Le huele a la maestra

| Archivo | Frase |
|---|---|
| `companera-olor-1` | Entre compañeras se lo digo: huele. |
| `companera-olor-2` | Traigo toallitas, ¿quiere una? ¿O cinco? |
| `companera-olor-3` | Maestra… el baño. Ahorita. |

### La encuentra en la taza con la puerta abierta

| Archivo | Frase |
|---|---|
| `companera-puerta-1` | ¡Ay, cochina! ¡Cierre la puerta! |
| `companera-puerta-2` | ¡Maestra! ¡Para eso hay puerta! |
| `companera-puerta-3` | ¡Guácala! ¡Yo solo venía a lavarme las manos! |

## Doña Teófila (tienda de enfrente)

Tono: señora grande, de más de setenta. Seca, chistosa y sin pelos en la lengua, pero de buen corazón. Voz ronquita y pausada.

### Al entrar a la tienda

| Archivo | Frase |
|---|---|
| `teofila-saludo-1` | Pásele, maestra. ¿Qué va a llevar? |
| `teofila-saludo-2` | Buenas, buenas. Cuidado con el gato, que es delicado. |
| `teofila-saludo-3` | ¡Dichosos los ojos! ¿Ya se le acabó el papel otra vez? |
| `teofila-saludo-4` | Pase, pase. Aquí hay de todo, menos paciencia. |

### Entra a la hora de clases

| Archivo | Frase |
|---|---|
| `teofila-clase-1` | ¿Y sus niños, maestra? ¿Se cuidan solos? |
| `teofila-clase-2` | A esta hora debería andar en su salón, digo yo. |
| `teofila-clase-3` | Yo no la vi. Pero que sea rápido. |

### Vende un dulce

| Archivo | Frase |
|---|---|
| `teofila-dulce-1` | Ese es de los buenos. Coma despacito. |
| `teofila-dulce-2` | Uno para usted y ninguno para los niños, ¿verdad? |
| `teofila-dulce-3` | Dulce para el coraje. Yo también los uso. |

### Vende toallas

| Archivo | Frase |
|---|---|
| `teofila-toallas-1` | Se las pongo en bolsita negra, como debe ser. |
| `teofila-toallas-2` | De esas nunca sobran, maestra. Llévese las que quiera. |
| `teofila-toallas-3` | En mis tiempos era con trapitos. No se queje. |

### Vende papel

| Archivo | Frase |
|---|---|
| `teofila-papel-1` | ¿Otro rollo? ¿Pues qué hacen en esa escuela? |
| `teofila-papel-2` | Doble hoja, maestra. No cualquier cosa. |
| `teofila-papel-3` | Con este papel, hasta gusto da. |

### Vende jabón

| Archivo | Frase |
|---|---|
| `teofila-jabon-1` | Huele a rosas. A ver si así. |
| `teofila-jabon-2` | Con ese se le quita hasta el pecado. |
| `teofila-jabon-3` | Talle bien, que el jabón no hace milagros. |

### No le alcanza

| Archivo | Frase |
|---|---|
| `teofila-fia-1` | Hoy no se fía, mañana sí. ¿No leyó el letrero? |
| `teofila-fia-2` | Le falta, maestra. Y yo no soy banco. |
| `teofila-fia-3` | Junte y regresa. Aquí la espero, no me muevo. |

### Le ve las manos sucias

| Archivo | Frase |
|---|---|
| `teofila-manos-1` | ¡Ni se le ocurra tocar mi mostrador! |
| `teofila-manos-2` | ¿Eso es chocolate? No me conteste. |
| `teofila-manos-3` | Primero se lava y luego me compra. |

### Oye un pedo

| Archivo | Frase |
|---|---|
| `teofila-pedo-1` | ¡Ave María! Ya despertó al gato. |
| `teofila-pedo-2` | A mi edad una ya no se espanta… pero sí huele. |
| `teofila-pedo-3` | Eso no lo vendo, eso lo trajo usted. |

### La ve haciendo una cochinada

| Archivo | Frase |
|---|---|
| `teofila-vio-1` | ¡En mi banqueta no! ¡Ahorita mismo cruzo a decirle a la directora! |
| `teofila-vio-2` | Tengo setenta y tantos años y nunca había visto eso. |
| `teofila-vio-3` | ¡Qué cochina, maestra! ¡Y con esa cara de seria! |

### Le huele a la maestra

| Archivo | Frase |
|---|---|
| `teofila-olor-1` | Ay, maestra… ¿le vendo un jaboncito? |
| `teofila-olor-2` | Algo se echó a perder. Y no es el queso. |
| `teofila-olor-3` | Póngase tantito para allá, que me marea al gato. |

### La encuentra en la taza con la puerta abierta

| Archivo | Frase |
|---|---|
| `teofila-puerta-1` | ¡Santo Dios! ¡Cierre esa puerta! |
| `teofila-puerta-2` | ¡Ay, mis ojos! Y yo que ya ni veo bien. |
| `teofila-puerta-3` | ¡Muchacha cochina! ¡La puerta! |

## Niños

Las puede grabar un adulto fingiendo la voz; no hace falta grabar a niños.

### Oyen un pedo

| Archivo | Frase |
|---|---|
| `ninos-pedo-1` | ¡Fue la maestra! ¡Ja, ja, ja! |
| `ninos-pedo-2` | ¡Otra vez, otra vez! |
| `ninos-pedo-3` | ¡Se le salió uno! |

### Le ven las manos sucias

| Archivo | Frase |
|---|---|
| `ninos-manos-1` | Maestra, ¿por qué tiene las manos sucias? |
| `ninos-manos-2` | ¡Guácala, sus manos! |
| `ninos-manos-3` | Hay que lavarse con jabón, maestra. |

### Le huelen

| Archivo | Frase |
|---|---|
| `ninos-olor-1` | Maestra, huele raro. |
| `ninos-olor-2` | ¡Fuchi! ¿Qué huele? |
| `ninos-olor-3` | ¿Pisó algo, maestra? |

### Ven una travesura

| Archivo | Frase |
|---|---|
| `ninos-vio-1` | ¡Maestra, yo vi quién fue! |
| `ninos-vio-2` | ¡Uy! ¡Eso no se hace! |
| `ninos-vio-3` | Le voy a decir a la directora. |

### En el recreo

| Archivo | Frase |
|---|---|
| `ninos-recreo-1` | ¡A que no me alcanzas! |
| `ninos-recreo-2` | ¡Maestra, me toca a mí! |
| `ninos-recreo-3` | ¡Mire, mire! ¡Míreme! |
| `ninos-recreo-4` | ¡Vamos a la resbaladilla! |

## Directora: acusaciones entre maestras

### La maestra acusa a la que sí fue

| Archivo | Frase |
|---|---|
| `directora-culpable-1` | Con que ella… Gracias, maestra. Esto se queda entre nosotras. |
| `directora-culpable-2` | Ya decía yo que no era usted. Bueno, casi no decía. |
| `directora-culpable-3` | Buen ojo, maestra. ¿No quiere ser detective? |

### La maestra acusa a la que no fue

| Archivo | Frase |
|---|---|
| `directora-inocente-1` | Ella estaba conmigo a esa hora, maestra. |
| `directora-inocente-2` | No, maestra. Acusar sin pruebas también es una falta. |

### Pide la llave de emergencia de la alberca y sí le toca

| Archivo | Frase |
|---|---|
| `directora-emergencia-da-1` | Tome la llave. La caja está en el registro gris, atrás de la silla alta. Y ojalá no la ocupe. |
| `directora-emergencia-da-2` | Es la única, maestra. Me la regresa en cuanto se sequen. |

### Pide la llave de emergencia y su grupo no nada

| Archivo | Frase |
|---|---|
| `directora-emergencia-no-1` | Esa llave es de quien está nadando con su grupo. ¿Usted trae grupo en el agua? |
| `directora-emergencia-no-2` | ¿Para qué la quiere, si hoy no nada? No, maestra. |

### Queja: tocó la alarma de la alberca de broma

| Archivo | Frase |
|---|---|
| `directora-broma-1` | ¿Le dio risa sacar a los niños del agua? A mí no. |
| `directora-broma-2` | Esa alarma es para emergencias, no para aburridas. |
| `directora-broma-3` | La próxima la pongo a secar niños uno por uno. |
| `directora-broma-4` | Con eso no se juega, maestra. Se me salió el café del susto. |
| `directora-broma-5` | Ahora vaya y explíqueles que no había ningún tiburón. |

### Queja: acusó sin razón

| Archivo | Frase |
|---|---|
| `directora-calumnia-1` | Levantar falsos es muy feo, maestra. Y le cuesta. |
| `directora-calumnia-2` | La próxima vez traiga pruebas, no chismes. |
| `directora-calumnia-3` | Me hizo regañar a una inocente. ¡Qué pena! |
| `directora-calumnia-4` | ¿Y si la acusaran a usted sin deberla? |
| `directora-calumnia-5` | Vaya y discúlpese con su compañera. |

## Clase de natación (la maestra)

La da Selene, así que se empieza por ella: `selene-nado-preparar-1`, `selene-pozo-1`… Si algún día la da otra, dice lo mismo con su voz. En la nave hay eco: conviene grabarla sin eco y hablando fuerte.

### Clase de natación: preparándose en la orilla
*Tono: fuerte y animada; hay eco.*

| Archivo | Frase |
|---|---|
| `companera-nado-preparar-1` | A ver, todos en la línea. Gorra puesta y nada de mocos. |
| `companera-nado-preparar-2` | Primero los brazos: ¡molinos, molinos, molinos! |
| `companera-nado-preparar-3` | ¿Quién ya pasó a la regadera? ¿Y quién dice que sí, pero no? |
| `companera-nado-preparar-4` | Repasamos: no se corre, no se empuja y no se traga el agua. |
| `companera-nado-preparar-5` | El que tenga ganas de ir al baño, va ahorita. AHORITA. |
| `companera-nado-preparar-6` | Goggles en los ojos, no en la frente. No son diadema. |
| `companera-nado-preparar-7` | Estiren, estiren… hasta tocar el techo. |
| `companera-nado-preparar-8` | Hoy nadie se hunde. Es mi única regla. |

### Clase de natación: entran al agua
*Tono: fuerte y animada.*

| Archivo | Frase |
|---|---|
| `companera-nado-entrar-1` | ¡Al agua! De uno por uno y por los escalones. |
| `companera-nado-entrar-2` | Agarrados del barandal, sin brincos. |
| `companera-nado-entrar-3` | Está fría dos minutos. Luego ya no se quieren salir. |
| `companera-nado-entrar-4` | Yo voy primero. Si grito, es de gusto. |
| `companera-nado-entrar-5` | Despacito, un pie y luego el otro. |

### Clase de natación: burbujas
*Tono: fuerte y animada.*

| Archivo | Frase |
|---|---|
| `companera-nado-burbujas-1` | Boca al agua y… ¡burbujas! |
| `companera-nado-burbujas-2` | Se sopla, no se toma. ¡Se sopla! |
| `companera-nado-burbujas-3` | La nariz también, que no muerde. |
| `companera-nado-burbujas-4` | Otra vez: aire por la boca, burbujas por la nariz. |
| `companera-nado-burbujas-5` | Esas burbujas salieron de atrás, Beto. No cuentan. |

### Clase de natación: patada con tabla
*Tono: gritando por encima del chapoteo.*

| Archivo | Frase |
|---|---|
| `companera-nado-tabla-1` | Brazos estirados y ¡a patalear! |
| `companera-nado-tabla-2` | Las rodillas no se doblan tanto. ¡Piernas largas! |
| `companera-nado-tabla-3` | Pies de bailarina, no de pato. |
| `companera-nado-tabla-4` | Que haga espuma, ¡que haga espuma! |
| `companera-nado-tabla-5` | Hasta los banderines y de regreso. |
| `companera-nado-tabla-6` | La tabla no es para pegarle al de junto. |
| `companera-nado-tabla-7` | ¡Eso, Sofi! ¡Pareces lancha! |

### Clase de natación: flotar
*Tono: suave, tranquilizando.*

| Archivo | Frase |
|---|---|
| `companera-nado-flotar-1` | Pancita arriba, como estrella de mar. |
| `companera-nado-flotar-2` | Yo te detengo, tú suéltate. Ahí estoy. |
| `companera-nado-flotar-3` | Las orejas adentro del agua. Se oye bonito. |
| `companera-nado-flotar-4` | Si aprietan, se hunden. Flojitos, flojitos. |
| `companera-nado-flotar-5` | Miren el techo y cuenten las lámparas. |

### Clase de natación: nado libre
*Tono: contenta.*

| Archivo | Frase |
|---|---|
| `companera-nado-libre-1` | ¡Nado libre! Cada quien como pueda. |
| `companera-nado-libre-2` | Síganme los buenos. ¡Y los que flotan también! |
| `companera-nado-libre-3` | De perrito también se vale. |
| `companera-nado-libre-4` | Brazo largo, respiro de lado… ¡eso! |

### Clase de natación: salen
*Tono: fuerte, ya cansada.*

| Archivo | Frase |
|---|---|
| `companera-nado-salir-1` | ¡Todos afuera! Por los escalones y sin correr. |
| `companera-nado-salir-2` | Cuento seis… ¿dónde está el seis? Ah, ya. |
| `companera-nado-salir-3` | A la toalla, que se me hacen pasita. |
| `companera-nado-salir-4` | El que corra, mañana entrena en seco. |
| `companera-nado-salir-5` | Muy bien hoy. Nadie lloró y nadie se ahogó. |

### Suena la alarma con niños en el agua
*Tono: urgente, sin asustarlos.*

| Archivo | Frase |
|---|---|
| `companera-nado-alarma-1` | ¡Todos afuera! ¡Por los escalones, ya! |
| `companera-nado-alarma-2` | ¡No es juego! ¡Afuera, afuera, afuera! |
| `companera-nado-alarma-3` | Tranquilos, conmigo. Uno, dos, tres… ¡todos! |

### Clase en las gradas, con la alberca vacía
*Tono: fastidiada.*

| Archivo | Frase |
|---|---|
| `companera-nado-seco-1` | Pues hoy, clase de teoría. ¿Qué es el agua? |
| `companera-nado-seco-2` | Sin agua no hay natación. Hay chisme. |
| `companera-nado-seco-3` | ¿Quién apretó eso? Lo voy a saber. |
| `companera-nado-seco-4` | Sentaditos. Vamos a nadar con la imaginación. |

### Advertencia del pozo
*Tono: seria; baja la voz al final.*

| Archivo | Frase |
|---|---|
| `companera-pozo-1` | Del cristal para allá, nadie. Ahí está el pozo. |
| `companera-pozo-2` | El pozo mide quince metros. Ustedes, uno. Hagan la cuenta. |
| `companera-pozo-3` | Si se les va la pelota al pozo, se le dice adiós a la pelota. |
| `companera-pozo-4` | Esa puerta no se abre. No me pregunten por qué. |
| `companera-pozo-5` | Yo tampoco me acerco, y eso que sé nadar. |
| `companera-pozo-6` | Se puede ver por el cristal. Tocar, no. Y contestar, menos. |

## Niños: alberca, pozo y apagones

Voces de niño, distintas entre sí.

### Se apaga la luz
*Tono: entre risa y susto.*

| Archivo | Frase |
|---|---|
| `ninos-luz-1` | ¡Uuuuuuh! ¡Fantasmas! |
| `ninos-luz-2` | ¡Yo no fui! |
| `ninos-luz-3` | ¡Otra vez, otra vez! |
| `ninos-luz-4` | Maestra, me agarró alguien. |

### En la alberca: antes de entrar
*Tono: tiritando.*

| Archivo | Frase |
|---|---|
| `ninos-nado-frio-1` | ¡Está helada! |
| `ninos-nado-frio-2` | ¡Brrr! ¡Me congelo, maestra! |
| `ninos-nado-frio-3` | ¿Ya nos metemos? ¿Ya? ¿Ya? |
| `ninos-nado-frio-4` | Se me metió la gorra en los ojos. |

### En la alberca: contestan a una indicación
*Tono: a coro.*

| Archivo | Frase |
|---|---|
| `ninos-nado-si-1` | ¡Síííí, maestra! |
| `ninos-nado-si-2` | ¡Yo primero! |
| `ninos-nado-si-3` | ¡Ya voy, ya voy! |
| `ninos-nado-si-4` | ¡Eeeeeh! |

### En la alberca: nadando
*Tono: a gritos, con agua en la boca.*

| Archivo | Frase |
|---|---|
| `ninos-nado-1` | ¡Mira, maestra! ¡Mira! ¡Mírame! |
| `ninos-nado-2` | ¡Le gané, le gané! |
| `ninos-nado-3` | Tragué agua… sabe a piscina. |
| `ninos-nado-4` | ¡No me salpiques! |
| `ninos-nado-5` | ¡Ya toqué la orilla! |
| `ninos-nado-6` | Me entró agua en la nariz. |
| `ninos-nado-7` | ¡Soy un tiburón! |

### En la alberca: flotando
*Tono: quedito, maravillado.*

| Archivo | Frase |
|---|---|
| `ninos-nado-flota-1` | ¡Estoy flotando! ¡Suéltame! ¡No, no me sueltes! |
| `ninos-nado-flota-2` | Se oye como adentro de un caracol. |
| `ninos-nado-flota-3` | Soy una estrella. |
| `ninos-nado-flota-4` | Si me duermo, ¿me hundo? |

### Se vacía la alberca
*Tono: asustado y emocionado.*

| Archivo | Frase |
|---|---|
| `ninos-nado-alarma-1` | ¡Se está yendo el agua! |
| `ninos-nado-alarma-2` | ¿Fue un tiburón? |
| `ninos-nado-alarma-3` | ¡Mi tabla! ¡Se va mi tabla! |
| `ninos-nado-alarma-4` | ¿Y si nos hubiera chupado? |

### Hablan del pozo
*Tono: en secreto.*

| Archivo | Frase |
|---|---|
| `ninos-pozo-1` | Mi hermano dice que ahí vive una maestra. |
| `ninos-pozo-2` | ¿Y qué hay hasta abajo? |
| `ninos-pozo-3` | Yo vi que alguien saludó. |
| `ninos-pozo-4` | A mí no me da miedo… poquito. |
| `ninos-pozo-5` | ¿Por qué hace burbujas si no hay nadie? |

## Comentarios de todos los días

Lo que dice cada quien si la maestra corre adentro, llega escurriendo o les apaga la luz. Habla quien esté más cerca.

### Se va a su casa a las 16:00 (Ivette)
*Tono: amable, ya con prisa.*

| Archivo | Frase |
|---|---|
| `ivette-despide-1` | Ya son las cuatro, maestra. Ahí le encargo mis libros. |
| `ivette-despide-2` | Me voy. Si oye pasos entre los estantes, no soy yo. |
| `ivette-despide-3` | Hasta mañana. Y me regresa los que se llevó, ¿eh? |

### La maestra corre en la biblioteca (Ivette)
*Tono: regaño en voz baja.*

| Archivo | Frase |
|---|---|
| `ivette-corre-1` | Aquí no se corre, maestra. Se lee. |
| `ivette-corre-2` | ¡Sin correr! Que me tiran los estantes. |
| `ivette-corre-3` | ¿Quién la viene persiguiendo? |

### Llega escurriendo de la alberca (Ivette)
*Tono: alarmada por sus libros.*

| Archivo | Frase |
|---|---|
| `ivette-mojada-1` | ¡Me está escurriendo los libros! |
| `ivette-mojada-2` | Séquese antes de entrar, por favor. El papel se arruga. |
| `ivette-mojada-3` | ¿Vino nadando? |

### Le apagan la luz (Ivette)
*Tono: paciencia que se acaba.*

| Archivo | Frase |
|---|---|
| `ivette-luz-1` | ¿Se fue la luz… o fue usted? |
| `ivette-luz-2` | Así no se puede leer, maestra. |
| `ivette-luz-3` | Muy graciosa. Préndala, por favor. |

### La maestra corre adentro (Intendenta)
*Tono: resignada.*

| Archivo | Frase |
|---|---|
| `intendenta-corre-1` | ¡Está recién trapeado! ¡Se va a matar! |
| `intendenta-corre-2` | Corra, corra… al fin que yo limpio. |
| `intendenta-corre-3` | Si se cae, avíseme de qué lado. |

### Llega escurriendo de la alberca (Intendenta)
*Tono: indignada.*

| Archivo | Frase |
|---|---|
| `intendenta-mojada-1` | ¡Mi piso! ¡Acabo de pasar por ahí! |
| `intendenta-mojada-2` | Deja un río, maestra. Un río. |
| `intendenta-mojada-3` | Las toallas son para algo. |

### Le apagan la luz (Intendenta)
*Tono: a gritos.*

| Archivo | Frase |
|---|---|
| `intendenta-luz-1` | ¡Oiga! ¡Que estoy trabajando! |
| `intendenta-luz-2` | A oscuras no veo la mugre… mejor. |
| `intendenta-luz-3` | Préndale, que piso algo y luego lloro. |

### La maestra corre en la cafetería (Juana)
*Tono: mandona, con cariño.*

| Archivo | Frase |
|---|---|
| `juana-corre-1` | ¡Sin correr, que traigo caldo caliente! |
| `juana-corre-2` | Ni que se fueran a acabar los tacos. |
| `juana-corre-3` | Me tira una charola y la paga. |

### Llega escurriendo de la alberca (Juana)
*Tono: divertida.*

| Archivo | Frase |
|---|---|
| `juana-mojada-1` | ¡Ay, maestra! ¡Me moja las servilletas! |
| `juana-mojada-2` | ¿Le sirvo algo calientito? Viene hecha una sopa. |
| `juana-mojada-3` | Sopa ya tengo. No necesito otra. |

### Le apagan la luz (Juana)
*Tono: burlona.*

| Archivo | Frase |
|---|---|
| `juana-luz-1` | ¡A oscuras no respondo por lo que sirvo! |
| `juana-luz-2` | ¿Romántica o malhora? Préndale. |
| `juana-luz-3` | Ya se me fue la mano con la sal, por su culpa. |

### La maestra corre en dirección (Directora)
*Tono: seca.*

| Archivo | Frase |
|---|---|
| `directora-corre-1` | ¿Se le quema algo, maestra? Camine. |
| `directora-corre-2` | Los pasillos son para caminar. Está en el reglamento. |
| `directora-corre-3` | ¿Corre porque llega tarde o porque hizo algo? |

### Llega escurriendo de la alberca (Directora)
*Tono: seca.*

| Archivo | Frase |
|---|---|
| `directora-mojada-1` | Me está mojando la alfombra. Y no es barata. |
| `directora-mojada-2` | ¿Así atiende a los papás? ¿Escurriendo? |
| `directora-mojada-3` | La alberca está allá, maestra. Aquí se viene seca. |

### Le apagan la luz (Directora)
*Tono: sin levantar la voz.*

| Archivo | Frase |
|---|---|
| `directora-luz-1` | Esa broma ya me la hicieron en 1998. |
| `directora-luz-2` | Prenda eso. Ahora. |
| `directora-luz-3` | ¿Y ahorita qué quería que no viera? |

### La maestra corre donde ellas están (Selene, Miranda, Yunina y Diana)
*Tono: de colega.*

| Archivo | Frase |
|---|---|
| `companera-corre-1` | ¡Eh! ¡Que luego me copian los niños! |
| `companera-corre-2` | ¿Qué hiciste? Nadie corre así por nada. |
| `companera-corre-3` | Despacio, que hay chiquitos. |

### Llega escurriendo de la alberca (Selene, Miranda, Yunina y Diana)
*Tono: de colega.*

| Archivo | Frase |
|---|---|
| `companera-mojada-1` | ¡Vienes empapada! ¿Y tu toalla? |
| `companera-mojada-2` | Pareces perro en regadera. |
| `companera-mojada-3` | No te sientes ahí. Ni ahí. Mejor no te sientes. |

### Les apagan la luz (Selene, Miranda, Yunina y Diana)
*Tono: molesta, sin gritar.*

| Archivo | Frase |
|---|---|
| `companera-luz-1` | ¡La luz! ¡Que estoy dando clase! |
| `companera-luz-2` | Muy chistosa. A ver quién los calma ahora. |
| `companera-luz-3` | Niños, tranquilos: fue la maestra, no un fantasma. |

## Rescate en la alberca

Uno de cada tres días un niño se cansa a media clase. Siempre acaba bien.

### Se cansó de nadar y pide el salvavidas
*Tono: asustado, pero hablando claro.*

| Archivo | Frase |
|---|---|
| `ninos-nado-cansado-1` | ¡Maestraaa! ¡Ya me cansé! |
| `ninos-nado-cansado-2` | ¡No alcanzo a pisar! |
| `ninos-nado-cansado-3` | ¡Ayuda! ¡Se me acabaron las piernas! |
| `ninos-nado-cansado-4` | ¡El salvavidas, el salvavidas! |

### Agarra el salvavidas
*Tono: aliviado.*

| Archivo | Frase |
|---|---|
| `ninos-nado-gracias-1` | ¡Lo agarré! ¡Lo agarré! |
| `ninos-nado-gracias-2` | ¡Gracias, maestra! Ya no me suelto. |
| `ninos-nado-gracias-3` | ¡Otra vez! ¿Me lo avienta otra vez? |

### Felicita a quien aventó el salvavidas
*Tono: de verdad agradecida.*

| Archivo | Frase |
|---|---|
| `companera-nado-bravo-1` | ¡Eso! ¡Qué buen tiro, maestra! |
| `companera-nado-bravo-2` | ¡Bien aventado! Me salvó el día. |
| `companera-nado-bravo-3` | Gracias. Yo ya iba, pero gracias. |

## Maestras: les tocó una travesura

### Mete la mano a su bolsa

| Archivo | Frase |
|---|---|
| `companera-bolsa-1` | Mi celular… ¿por qué está tibio? ¡¿POR QUÉ ESTÁ TIBIO?! |
| `companera-bolsa-2` | ¡Mi bolsa! ¡Mi bolsa de los domingos! ¡Hijos de su…! |
| `companera-bolsa-3` | No, no, no… ¡ahí traía mi torta! |

### Encuentra algo que no es suyo

| Archivo | Frase |
|---|---|
| `companera-escondido-1` | ¿Y esto? Yo no metí esto aquí. |
| `companera-escondido-2` | ¿Quién anda de graciosa con mis cosas? |
| `companera-escondido-3` | No sé qué es, pero mío no es. |

### Se pone los zapatos

| Archivo | Frase |
|---|---|
| `companera-zapatos-1` | ¿Por qué rechina? ¿Por qué RESBALA? |
| `companera-zapatos-2` | ¡Mis zapatos cómodos! ¡Ya no son cómodos! |
| `companera-zapatos-3` | Voy dejando huella… y no de la buena. |

### Se sienta

| Archivo | Frase |
|---|---|
| `companera-silla-1` | ¿Qué me ven? ¿Traigo algo? |
| `companera-silla-2` | Esta silla está rara. Está… blandita. |
| `companera-silla-3` | ¿Por qué se ríen? ¿Qué tengo atrás? |

### Se pone el suéter

| Archivo | Frase |
|---|---|
| `companera-sueter-1` | Qué calientito está hoy mi suéter. |
| `companera-sueter-2` | ¿Huele a algo o soy yo? No, no soy yo. |
| `companera-sueter-3` | Me queda como que más pesado. |

### Otra trae el suéter embarrado y nadie le dice

| Archivo | Frase |
|---|---|
| `companera-nariz-1` | ¿Tú le dices o le digo yo? |
| `companera-nariz-2` | Respira por la boca. Por la boca, te digo. |
| `companera-nariz-3` | Yo no le digo nada. Se ve tan contenta… |

### Mete la mano al cajón

| Archivo | Frase |
|---|---|
| `companera-cajon-1` | Una pluma, una pluma… ¡esto no es una pluma! |
| `companera-cajon-2` | ¡Hasta la muñeca! ¡Metí la mano hasta la muñeca! |
| `companera-cajon-3` | Voy a necesitar otra mano. |

### Prueba su lonche

| Archivo | Frase |
|---|---|
| `companera-lonche-1` | Yo no le puse mole a esto. |
| `companera-lonche-2` | Mmm… ¿siempre supo así? No. No, no, no. |
| `companera-lonche-3` | ¡El que hizo esto va a pagar mi lonche y mi terapia! |

### Prueba el pastel

| Archivo | Frase |
|---|---|
| `companera-pastel-1` | ¿Es de chocolate? Decía que era de fresa… |
| `companera-pastel-2` | Tiene grumos. ¿Por qué tiene grumos? |
| `companera-pastel-3` | ¡Escúpanlo! ¡Todas, escúpanlo! |

### Toma agua del garrafón

| Archivo | Frase |
|---|---|
| `companera-garrafon-1` | ¡Ay, qué rico! Pusieron de limón. |
| `companera-garrafon-2` | Le falta azúcar… y le sobra otra cosa. |
| `companera-garrafon-3` | ¿Está tibia? ¿Por qué está tibia el agua? |

### Diana prueba la salsa

| Archivo | Frase |
|---|---|
| `companera-salsa-1` | Esta salsa está buenísima. ¿Quién la hizo? |
| `companera-salsa-2` | Tiene un no sé qué… ¡Pásenme otra tortilla! |
| `companera-salsa-3` | Pica, pero luego como que te abraza. |

### Le hace efecto lo que comió

| Archivo | Frase |
|---|---|
| `companera-tanda-1` | ¡Permiso, permiso, PERMISO! |
| `companera-tanda-2` | ¡¿Quién está en el baño?! ¡Que se salga! |
| `companera-tanda-3` | No llego. No llego. Ya no llegué. |

### Prende el ventilador

| Archivo | Frase |
|---|---|
| `companera-ventilador-1` | ¡Apáguenlo! ¡APÁGUENLO! |
| `companera-ventilador-2` | Llovió. Adentro. Y no era agua. |
| `companera-ventilador-3` | ¡Me cayó en la boca, carajo! |

### Miranda se echa perfume

| Archivo | Frase |
|---|---|
| `companera-perfume-1` | ¿Cambiaron la fórmula? Huele a… estación de camiones. |
| `companera-perfume-2` | Es francés. En Francia así huele. Creo. |
| `companera-perfume-3` | ¿Por qué me lloran los ojos? |

### Marca su entrada

| Archivo | Frase |
|---|---|
| `companera-checador-1` | El botón está pegajoso. ¿Por qué está pegajoso? |
| `companera-checador-2` | ¡No checo! ¡Hoy no checo! ¡Que me descuenten! |
| `companera-checador-3` | Ya me embarré. Ahora tú, para que sea parejo. |

### Encuentra sus llaves en la taza

| Archivo | Frase |
|---|---|
| `companera-llaves-1` | ¡Mis llaves! No. No voy a meter la mano. …Voy a meter la mano. |
| `companera-llaves-2` | Me voy a pie. Que se quede con el coche la taza. |
| `companera-llaves-3` | ¡Son las de mi casa! ¡Alguien traiga una cuchara! |

### Se vengó de la maestra

| Archivo | Frase |
|---|---|
| `companera-venganza-1` | ¿Le gustó su sorpresa, maestra? A mí tampoco me gustó la mía. |
| `companera-venganza-2` | Tres me hizo. Una le hice. Todavía me debe dos. |
| `companera-venganza-3` | Se ve usted muy bonita hoy. Lávese. |

### En la junta

| Archivo | Frase |
|---|---|
| `companera-junta-1` | Esto pudo ser un recado. |
| `companera-junta-2` | ¿Ya mero? Tengo el arroz en la lumbre. |
| `companera-junta-3` | Yo secundo lo que haya dicho. |
| `companera-junta-4` | ¿Quién trajo el pastel? Que lo parta. |

## Directora: junta y travesuras

### Dirige la junta

| Archivo | Frase |
|---|---|
| `directora-junta-1` | Punto uno: el baño. Ya saben quién fue. Yo no, pero ustedes sí. |
| `directora-junta-2` | Seré breve. Saquen una silla, que va para largo. |
| `directora-junta-3` | Se les recuerda que el pasillo no es… lo que alguien cree que es. |
| `directora-junta-4` | ¿Dudas? ¿No? Qué bueno, porque no iba a contestar. |

### Da el trago a su termo

| Archivo | Frase |
|---|---|
| `directora-termo-1` | ¿Quién me hizo este café? Está… salado. |
| `directora-termo-2` | ¡Esto no es de olla! ¡¿De qué es?! |
| `directora-termo-3` | Me lo tomé completo. Nadie. Diga. Nada. |

### Contesta con la bocina embarrada

| Archivo | Frase |
|---|---|
| `directora-telefono-1` | ¿Bueno? ¿Buen…? ¡MI OREJA! |
| `directora-telefono-2` | ¡Se me quedó pegada la bocina, y no por la plática! |
| `directora-telefono-3` | ¿Quién habla? ¡¿Y qué es este olor?! |

### Prende el aire y apesta

| Archivo | Frase |
|---|---|
| `directora-aire-1` | Otra vez ese olor. Ya revisé hasta mi conciencia. |
| `directora-aire-2` | Vino el técnico. Se fue llorando. |
| `directora-aire-3` | Es la tubería. Tiene que ser la tubería. Dígame que es la tubería. |

### Ve la foto del personal

| Archivo | Frase |
|---|---|
| `directora-foto-1` | Salió muy bien la… ¿qué trae esa mujer en la espalda? |
| `directora-foto-2` | Ya la mandé enmarcar. Ahí se queda todo el ciclo. |
| `directora-foto-3` | Digan «whisky»… ¡No se volteen! |

### Queja por una travesura del manual

| Archivo | Frase |
|---|---|
| `directora-maldad-1` | Hay cosas que ni en mis tiempos, maestra. Y mis tiempos fueron feos. |
| `directora-maldad-2` | No sé cómo escribir esto en su expediente sin que me clausuren. |
| `directora-maldad-3` | ¡En las cosas ajenas no, carajo! ¡Eso ya es personal! |
| `directora-maldad-4` | ¿Usted sabe cuánto cuesta una junta con intoxicadas? Yo ya sé. |
| `directora-maldad-5` | La supervisora me preguntó si aquí hay plaga. Le dije que una, y que da clases. |

## Juana e intendenta: travesuras

### Prueba sus frijoles después de servir tres platos

| Archivo | Frase |
|---|---|
| `juana-olla-1` | Estos frijoles no son los míos… ¡y ya serví tres! |
| `juana-olla-2` | ¡En mi olla no! ¡Con mi olla nadie se mete! |
| `juana-olla-3` | Yo decía que les faltaba epazote… |

### Se da cuenta de lo que trae el trapeador

| Archivo | Frase |
|---|---|
| `intendenta-trapeador-1` | Entre más trapeo, peor queda… ¡Ah, qué la…! |
| `intendenta-trapeador-2` | ¡El trapeador no se presta! ¡Y menos para eso! |
| `intendenta-trapeador-3` | Todo el pasillo. Lo unté en todo el pasillo. |

## Vómito individual y en cadena

### Maestras: después de vomitar

| Archivo | Frase |
|---|---|
| `companera-vomito-1` | Perdón. Perdón. No me vean. |
| `companera-vomito-2` | Era mi desayuno. Era. |
| `companera-vomito-3` | ¡Tú empezaste! ¡Yo venía muy bien! |
| `companera-vomito-4` | Ya, ya pasó… no, no ha pasado. |

### Maestras: le da una arcada y se aguanta

| Archivo | Frase |
|---|---|
| `companera-arcada-1` | ¡Hug…! No. No. Me lo pasé. |
| `companera-arcada-2` | No me hablen. Si abro la boca, sale. |

### Directora: le da una arcada y se aguanta

| Archivo | Frase |
|---|---|
| `directora-arcada-1` | Una directora no… ¡hug!… no vomita. |
| `directora-arcada-2` | ¡Al baño! ¡Todas! ¡Yo no, yo estoy bien! ¡Hug! |

### Juana: le da una arcada y se aguanta

| Archivo | Frase |
|---|---|
| `juana-arcada-1` | ¡Hug! ¡En mi cocina no, por el amor de Dios! |
| `juana-arcada-2` | Ay, no… y yo que hice pancita. |

### Intendenta: le da una arcada y se aguanta

| Archivo | Frase |
|---|---|
| `intendenta-arcada-1` | Veinte años limpiando y nunca… ¡hug! |
| `intendenta-arcada-2` | ¡A mí no me pagan por esto! ¡Hug! |

## Travesuras: pistas y llaves

### No encuentra sus llaves

| Archivo | Frase |
|---|---|
| `companera-sinllaves-1` | ¿Y mis llaves? Aquí las dejé. Aquí las dejé, ¿verdad? |
| `companera-sinllaves-2` | Sin llaves no me voy. ¿Quién agarró mis llaves? |

### Las saca de la taza

| Archivo | Frase |
|---|---|
| `companera-rescatallaves-1` | ¡Las tengo! ¡Las tengo! …Nadie me hable en una semana. |
| `companera-rescatallaves-2` | Ya. Ya estuvo. Hoy abro la puerta con el codo. |

### Encuentra algo de la culpable

| Archivo | Frase |
|---|---|
| `companera-pista-1` | ¿Y esto? Yo sé perfectamente de quién es esto. |
| `companera-pista-2` | Se le cayó algo, maestra. Junto a su cochinada. |
| `companera-pista-3` | La próxima vez, recoja sus cosas. ¡Todas sus cosas! |
