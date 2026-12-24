using System.Collections.Generic;
using System.Linq;

namespace Nbp
{
    /// <summary>
    /// Todo lo que dicen los personajes, por situación. Cada frase tiene un nombre fijo («ivette-sucio-2») que es también el de su
    /// grabación: si existe Audio/Voces/ivette-sucio-2.wav, suena la voz. El guion para grabarlas está en docs/juego-guion-voces.md.
    /// </summary>
    public static class Frases
    {
        public static readonly Dictionary<string, string[]> Por = new()
        {
            ["ivette-saludo"] = new[]
            {
                "¡Hola, maestra! Bienvenida a la biblioteca.",
                "Buenas, maestra. Pásele, está abierto.",
                "¡Qué gusto verla, maestra! Bajito, por favor.",
            },
            ["ivette-ruido"] = new[]
            {
                "¿Y ese ruido? Voy a ver…",
                "¿Qué se oyó en el baño?",
                "Mmm… eso no me gustó. Voy a asomarme.",
            },
            ["ivette-sala"] = new[]
            {
                "¿Qué fue ese ruido?",
                "¿Quién anda ahí?",
            },
            ["ivette-tardanza"] = new[]
            {
                "Se tardó mucho en el baño… voy a ver.",
                "¿Tanto tiempo ahí adentro? Aquí hay gato encerrado.",
            },
            ["ivette-extrana"] = new[]
            {
                "¿Y eso? A ver…",
                "¿Qué es eso que está allá?",
                "No me diga que es lo que creo que es…",
            },
            ["ivette-papel"] = new[]
            {
                "¡Mira nada más! ¡Todo el papel regado!",
                "¡Ay, qué cochinos! El papel va en el bote.",
                "¿Y este papelero? ¡Ni que fuera serpentina!",
                "¿Quién vació el rollo? ¡Con lo caro que está!",
                "No, no, no… el piso no es basurero.",
            },
            ["ivette-sucio"] = new[]
            {
                "¡Guácala! ¡¿Quién dejó esto aquí?!",
                "¡Iugh! ¡Qué cochinada! Me voy a vomitar…",
                "¡No, no, no! ¡Esto es un asco!",
                "¡Fuchi! ¡Huele hasta el mostrador!",
                "¡Ay, mis ojos! ¡Y mi nariz!",
                "¡Santo cielo! ¡¿Pero qué comieron?!",
            },
            ["ivette-embarrada"] = new[]
            {
                "¡Embarraron todo! ¡Qué puercada!",
                "¡Iugh! ¡¿Con qué mancharon aquí?!",
                "¡No puede ser! ¡Si apenas ayer estaba limpio!",
                "Dígame que es chocolate… ¡No, no es chocolate!",
                "¡Qué asco! ¡Esto no es un lienzo!",
            },
            ["ivette-tapada"] = new[]
            {
                "¡Ay, no! ¡Taparon el baño! ¡Qué peste!",
                "¡Se está desbordando! ¡Háganse para atrás!",
                "¡¿Pues cuánto papel le echaron?!",
                "¡Uf! ¡Aquí ya no se puede ni respirar!",
            },
            ["ivette-recoja"] = new[]
            {
                "Eso no me toca a mí. ¡Maestra, venga a recogerlo!",
                "Yo cuido libros, no cochinadas. ¡Recójalo, por favor!",
                "A mí no me mire, maestra. Usted lo ensució, usted lo limpia.",
            },
            ["ivette-gracias"] = new[]
            {
                "Gracias, maestra. Y lávese las manos, por favor.",
                "Así sí. Ahora, jabón y agua, ¿eh?",
            },
            ["ivette-encima"] = new[]
            {
                "¡Oiga, maestra! ¡No me aviente papel!",
                "¡¿Qué le pasa?! ¡No soy bote de basura!",
            },
            ["ivette-encima-sucio"] = new[]
            {
                "¡Iugh! ¡Me lo aventó! ¡Qué asco, maestra!",
                "¡Quítenmelo, quítenmelo! ¡Aaay!",
            },
            ["ivette-agua-vio"] = new[]
            {
                "¡Maestra! ¡Vi lo del agua! Le toca limpiar el charco del baño.",
                "¡Ajá, la vi! Cierre esa llave y limpie el charco.",
            },
            ["ivette-agua-ahi"] = new[]
            {
                "¡Maestra! ¿Usted dejó el agua así? Le toca limpiar el charco.",
            },
            ["ivette-agua-huellas"] = new[]
            {
                "Mmm… estas huellas mojadas llevan hasta usted, maestra. Le toca limpiar.",
            },
            ["ivette-agua-nadie"] = new[]
            {
                "¿Quién habrá dejado el agua así? Ni modo, lo arreglo yo…",
            },
            ["ivette-charco"] = new[]
            {
                "¡Gracias, maestra! Así sí da gusto.",
            },
            ["ivette-nada"] = new[]
            {
                "Mmm, nada por aquí.",
                "Habrá sido el viento…",
            },
            ["ivette-quien"] = new[]
            {
                "¡Ay! ¿Quién aventó eso?",
                "¡Auch! ¡¿Quién fue?!",
            },
            ["ivette-cuidado"] = new[]
            {
                "¡Ay! ¡Cuidado, maestra! Aquí adentro no se avienta nada.",
                "¡Auch! ¡Maestra, que duele!",
            },
            ["ivette-disculpa"] = new[]
            {
                "¡Otra vez! Eso no se hace, maestra. Me debe una disculpa.",
            },
            ["ivette-perdon"] = new[]
            {
                "Está bien, maestra, disculpa aceptada. Las pelotas, en el patio.",
            },
            ["intendenta-papel"] = new[]
            {
                "¡Otra vez el papel en el piso!",
                "¿Y todo este papel? ¡Qué desperdicio!",
                "El bote está ahí, a un paso… ¡a un paso!",
                "Yo barro y ellos riegan. Yo barro y ellos riegan.",
            },
            ["intendenta-sucio"] = new[]
            {
                "¡Guácala! ¡Qué asquerosidad!",
                "¡Iugh! ¡No puede ser! ¿Quién hace esto?",
                "¡Fuchi! ¡Esto huele horrible!",
                "¡Aaagh! ¡Yo no gano para esto!",
                "¡Virgen santa! ¡Tráiganme un cubrebocas!",
            },
            ["intendenta-embarrada"] = new[]
            {
                "¡¿Hasta en la pared?! ¡Pero cómo le hacen!",
                "¡Iuggh! ¡Y todavía está fresco!",
                "¡Qué bárbaros! ¡Esto sale solo con cloro!",
                "No es pintura… ¡no es pintura!",
            },
            ["intendenta-tapada"] = new[]
            {
                "¡Puaj! ¡Lo taparon otra vez!",
                "¡Ay, Dios! ¿Qué le echaron a esto?",
                "¡Ya ni la bomba va a poder con esto!",
            },
            ["intendenta-ni-modo"] = new[]
            {
                "Ni modo… me toca.",
                "Respira por la boca… respira por la boca…",
                "Guantes, cloro y valor.",
            },
            ["intendenta-rutina"] = new[]
            {
                "Todos los días es lo mismo.",
                "A ver, con permiso…",
                "Un día de estos me hago maestra.",
            },
            ["intendenta-vio"] = new[]
            {
                "¡Maestra, la vi! Eso va en el bote.",
                "¡Ajá! ¡Con que era usted!",
            },
            ["intendenta-vio-sucio"] = new[]
            {
                "¡Maestra! ¡No sea cochina, la estoy viendo!",
                "¡¿Usted?! ¡Y yo culpando a los niños!",
            },
            ["ivette-queja"] = new[]
            {
                "¡Esto ya es demasiado! Voy a levantar una queja en dirección.",
                "¡Ah, no! De esto se entera la directora.",
                "¡Se acabó! Queja por escrito, y con copia.",
            },
            ["ivette-pedo"] = new[]
            {
                "¡Maestra! ¡Es biblioteca, no gasera!",
                "¿Eso fue la silla… o fue usted?",
                "¡Uy! Abran una ventana, por favor.",
                "Guarde silencio… en todos los sentidos.",
            },
            ["intendenta-pedo"] = new[]
            {
                "¡Salud, maestra!",
                "¡Ándele! ¡Y luego dicen que es la tubería!",
                "Eso no lo quita ni el cloro.",
            },
            ["directora-saludo"] = new[]
            {
                "Pásele, maestra. Y cierre… no, mejor deje abierto.",
                "¿Ahora qué se le ofrece, maestra?",
                "Si viene por permisos, hoy no hay.",
            },
            ["directora-amarillo"] = new[]
            {
                "Maestra, me reportan un charco… y no fue una gotera.",
                "Tenemos tres baños, maestra. ¡Tres! Y usted escogió el piso.",
                "¿Le doy un mapa para que encuentre el baño?",
                "Llevo veinte años en esto y nunca había firmado una queja así.",
                "Los niños ya dejaron el pañal, maestra. ¿Usted cuándo?",
            },
            ["directora-cafe"] = new[]
            {
                "Maestra… dígame que fue un perro. Por favor, dígame que fue un perro.",
                "¡Eso que dejó tiene que ir en su expediente! ¡La queja, digo!",
                "La intendenta pidió aumento por su culpa. ¡Y se lo voy a dar!",
                "Hay cosas que se hacen sentada, maestra. En el baño.",
                "¿Usted sabe lo que es explicarle esto a la supervisora?",
            },
            ["directora-embarrada"] = new[]
            {
                "El arte moderno se hace con pintura, maestra. ¡Con pintura!",
                "¿Las paredes le hicieron algo, maestra?",
                "Me pidieron murales para el kínder… ¡pero no de esos!",
                "¿Con qué cara le digo a los papás que no es chocolate?",
                "Va a tallar eso hasta que me vea reflejada.",
            },
            ["directora-pedo"] = new[]
            {
                "¡Maestra! ¡Que es mi oficina!",
                "Y luego dicen que la que huele mal soy yo.",
                "Lo voy a anotar, maestra. Con hora y todo.",
                "¡Abra esa puerta! ¡Y la ventana también!",
            },
            ["directora-manos"] = new[]
            {
                "Enséñeme las manos, maestra. No, mejor no me las enseñe.",
                "¿Y con esas manos reparte usted el lonche?",
                "Eso que trae en las uñas no es plastilina, ¿verdad?",
                "No me salude de mano, maestra. Ni hoy ni nunca.",
                "Ya sé quién fue. Traigo la prueba enfrente… y la estoy oliendo.",
            },
            ["directora-lavese"] = new[]
            {
                "¡Primero lávese! Con jabón. Dos veces.",
                "Al lavabo, maestra. Y no toque la perilla.",
            },
            ["ivette-manos"] = new[]
            {
                "¡Maestra, sus manos! ¡No me toque ningún libro!",
                "¿Qué trae en las manos? ¡Ay, no, no me diga!",
                "Huele… ¿es usted? ¡Son sus manos!",
            },
            ["intendenta-manos"] = new[]
            {
                "¡Ajá! ¡Con que era usted, maestra!",
                "¡Mire nada más esas manos! ¡Y yo tallando paredes!",
                "El jabón está ahí para usarse, maestra.",
            },
            ["directora-limpie"] = new[]
            {
                "Ahora vaya y límpielo. Y no quiero ver ni la sombra.",
                "Agarre una jerga, maestra. Ya sabe dónde.",
                "Limpie eso y aquí no pasó nada… casi.",
            },
            ["directora-ya"] = new[]
            {
                "Ya lo limpiaron por usted. Dé las gracias y no lo repita.",
                "Váyase a su salón, y que sea la última.",
            },
            ["intendenta-abre"] = new[]
            {
                "Luces listas, agua lista… y yo sin mi café.",
                "A ver, bomba, no me falles hoy.",
                "Ya quedó. Si se va la luz, no fui yo.",
            },
            ["directora-grabada"] = new[]
            {
                "Vi la cámara, maestra. Dos veces. Y me tuve que ir por un café.",
                "¿Usted cree que esas cámaras son de adorno?",
                "Salió muy bien en el video. Lástima de lo que estaba haciendo.",
                "Le puse pausa, maestra. Justo en la peor parte.",
                "La tecnología no perdona, y yo tampoco.",
            },
            ["directora-camaras"] = new[]
            {
                "Esas grabaciones las veo yo, gracias.",
                "¿Qué busca ahí, maestra? ¿Algo que borrar?",
            },
            ["directora-llaves"] = new[]
            {
                "Esas llaves no son suyas. Déjelas donde estaban.",
                "¿A dónde va con mi llavero?",
            },
            ["directora-sinluz"] = new[]
            {
                "¿Y ahora qué le pasa al timbre?",
                "¿Quién apagó esto? ¡Que alguien vaya a máquinas!",
            },
            ["juana-saludo"] = new[]
            {
                "Pásele, maestra. ¿Qué le sirvo?",
                "¡Buenas! Hoy los molletes salieron doraditos.",
                "Ande, siéntese, que trae cara de no haber comido.",
                "¿Lo de siempre, maestra? ¿O hoy sí se anima con los tacos?",
            },
            ["juana-venta"] = new[]
            {
                "Aquí tiene, calientito. ¡Provecho!",
                "Buena elección. Ese lo hice yo.",
                "Con confianza, maestra: las salsas están en la mesa.",
                "Le puse un poquito más, no le diga a la directora.",
            },
            ["juana-chatarra"] = new[]
            {
                "Eso no alimenta, pero cómo gusta, ¿verdad?",
                "¿Otra vez chatarra? Luego no se queje de la panza.",
                "Bueno… es su estómago, no el mío.",
            },
            ["juana-ayunas"] = new[]
            {
                "¿En ayunas? Uy, maestra. Tenga el baño cerca.",
                "Eso sin comida cae de peso… y sale volando.",
                "Se lo vendo, pero yo no limpio.",
            },
            ["juana-manos"] = new[]
            {
                "Con esas manos no le vendo ni agua. ¡Lávese!",
                "¡Ay, no! ¿Qué agarró? Vaya al lavabo primero.",
                "En mi barra no se pone eso, maestra.",
            },
            ["juana-pedo"] = new[]
            {
                "¡Maestra! ¡Que aquí se come!",
                "Eso no fue la olla de los frijoles…",
                "Ventile, ventile. ¡Qué barbaridad!",
            },
            ["juana-vio"] = new[]
            {
                "¡En mi cafetería no! Ahorita mismo le aviso a la directora.",
                "¡Lo vi todo, maestra! ¡Qué cochinada!",
                "Yo aquí sirvo comida, ¿cómo se atreve?",
            },
            ["teofila-saludo"] = new[]
            {
                "Pásele, maestra. ¿Qué va a llevar?",
                "Buenas, buenas. Cuidado con el gato, que es delicado.",
                "¡Dichosos los ojos! ¿Ya se le acabó el papel otra vez?",
                "Pase, pase. Aquí hay de todo, menos paciencia.",
            },
            ["teofila-clase"] = new[]
            {
                "¿Y sus niños, maestra? ¿Se cuidan solos?",
                "A esta hora debería andar en su salón, digo yo.",
                "Yo no la vi. Pero que sea rápido.",
            },
            ["teofila-dulce"] = new[]
            {
                "Ese es de los buenos. Coma despacito.",
                "Uno para usted y ninguno para los niños, ¿verdad?",
                "Dulce para el coraje. Yo también los uso.",
            },
            ["teofila-toallas"] = new[]
            {
                "Se las pongo en bolsita negra, como debe ser.",
                "De esas nunca sobran, maestra. Llévese las que quiera.",
                "En mis tiempos era con trapitos. No se queje.",
            },
            ["teofila-papel"] = new[]
            {
                "¿Otro rollo? ¿Pues qué hacen en esa escuela?",
                "Doble hoja, maestra. No cualquier cosa.",
                "Con este papel, hasta gusto da.",
            },
            ["teofila-jabon"] = new[]
            {
                "Huele a rosas. A ver si así.",
                "Con ese se le quita hasta el pecado.",
                "Talle bien, que el jabón no hace milagros.",
            },
            ["teofila-fia"] = new[]
            {
                "Hoy no se fía, mañana sí. ¿No leyó el letrero?",
                "Le falta, maestra. Y yo no soy banco.",
                "Junte y regresa. Aquí la espero, no me muevo.",
            },
            ["teofila-manos"] = new[]
            {
                "¡Ni se le ocurra tocar mi mostrador!",
                "¿Eso es chocolate? No me conteste.",
                "Primero se lava y luego me compra.",
            },
            ["teofila-pedo"] = new[]
            {
                "¡Ave María! Ya despertó al gato.",
                "A mi edad una ya no se espanta… pero sí huele.",
                "Eso no lo vendo, eso lo trajo usted.",
            },
            ["teofila-vio"] = new[]
            {
                "¡En mi banqueta no! ¡Ahorita mismo cruzo a decirle a la directora!",
                "Tengo setenta y tantos años y nunca había visto eso.",
                "¡Qué cochina, maestra! ¡Y con esa cara de seria!",
            },
            ["teofila-olor"] = new[]
            {
                "Ay, maestra… ¿le vendo un jaboncito?",
                "Algo se echó a perder. Y no es el queso.",
                "Póngase tantito para allá, que me marea al gato.",
            },
            ["teofila-puerta"] = new[]
            {
                "¡Santo Dios! ¡Cierre esa puerta!",
                "¡Ay, mis ojos! Y yo que ya ni veo bien.",
                "¡Muchacha cochina! ¡La puerta!",
            },
            ["ivette-olor"] = new[]
            {
                "Maestra, no es por nada, pero… huele. A usted.",
                "¿Abrimos la ventana? Abramos la ventana.",
                "Con todo respeto: el baño está al fondo, y tiene papel.",
            },
            ["ivette-puerta"] = new[]
            {
                "¡Maestra, cierre esa puerta! ¡Qué cochina!",
                "¡Ay! ¡No vi nada! ¡Ciérrele!",
                "¡Esto es una biblioteca, no una exhibición!",
            },
            ["intendenta-olor"] = new[]
            {
                "Uy, maestra. Y no es la coladera, ¿eh?",
                "Yo limpio pisos. Usted, límpiese usted.",
                "Hay jabón, hay agua y hay papel. Se lo digo con cariño.",
            },
            ["intendenta-puerta"] = new[]
            {
                "¡Cochina! ¡Cierre la puerta, maestra!",
                "¡Ay, mis ojos! ¡Y esos no los puedo tallar!",
                "¡Yo instalé esa puerta para algo!",
            },
            ["juana-olor"] = new[]
            {
                "Eso no sale de mi cocina, maestra.",
                "Huele a que alguien no se limpió. Y no soy yo.",
                "Le vendo una torta, pero para llevar.",
            },
            ["juana-puerta"] = new[]
            {
                "¡Maestra! ¡Se le va a salir el alma! ¡Cierre!",
                "¡Qué cochina! Y yo con las manos en la masa.",
                "¡Ya no me va a pasar el almuerzo!",
            },
            ["directora-olor"] = new[]
            {
                "Maestra, acérquese… no, mejor aléjese.",
                "Alguien no se limpió. Le doy permiso: vaya y arréglelo.",
                "Para eso hay papel, maestra. Vaya, pero ya.",
            },
            ["directora-toalla"] = new[]
            {
                "Maestra, venga. Entre nosotras: ya le toca cambiarse. Le doy permiso.",
                "Nos pasa a todas. En mi gabinete hay toallas; tome una y vaya.",
                "Vaya a cambiarse, maestra. Yo le echo un ojo a su grupo.",
            },
            ["directora-puerta"] = new[]
            {
                "Me dicen que hace del baño con la puerta abierta. ¡Maestra, por Dios!",
                "Las puertas se cierran, maestra. Para eso traen pasador.",
                "¿Le compro una cortina, o ya entendió?",
                "En veinte años nadie me había pedido una junta por esto. ¡Por una puerta!",
                "Sus compañeras ya no quieren pasar por ahí, maestra. Imagínese.",
            },
            ["directora-permiso"] = new[]
            {
                "Ándele, vaya. Pero no se me tarde.",
                "Media hora, maestra. Y contando.",
                "Está bien. Yo le aviso a su grupo.",
            },
            ["directora-permiso-no"] = new[]
            {
                "Otro permiso no, maestra. Ya le di uno hoy.",
                "¿Y su grupo? No, señora. Regrese al salón.",
            },
            ["directora-ronda"] = new[]
            {
                "Muy bien, maestra. Así me gusta: con su grupo.",
                "Nada más paso a ver. Siga, siga.",
                "Todo en orden. Milagro.",
            },
            ["directora-falta"] = new[]
            {
                "¿Y la maestra de este grupo?",
                "Aquí falta alguien… y ya sé quién.",
                "Lo voy a anotar. Con tinta.",
            },
            ["directora-fuera"] = new[]
            {
                "¿Qué hace usted aquí, maestra? ¿Y su grupo?",
                "A su salón, maestra. ¡Ahorita!",
                "¿Paseando en horas de clase? Qué bonito.",
            },
            ["directora-gabinete"] = new[]
            {
                "¿Qué busca en mi gabinete, maestra?",
                "Eso se pide primero. ¡Ciérrele!",
            },
            ["companera-clase"] = new[]
            {
                "A ver, ¿quién me dice qué día es hoy?",
                "Manos arriba los que ya terminaron.",
                "Muy bien. Ahora todos juntos, otra vez.",
                "Los crayones se comparten, no se muerden.",
                "Uno por uno, que sí los oigo a todos.",
            },
            ["companera-recreo"] = new[]
            {
                "¡Sin empujar en la resbaladilla!",
                "¡Túrnense los columpios!",
                "Diez minutos más y a lavarse las manos.",
            },
            ["companera-alberca"] = new[]
            {
                "¡En la orilla no se corre!",
                "Pataleen fuerte, ¡eso es!",
                "Los que esperan, sentaditos.",
            },
            ["companera-desayuno"] = new[]
            {
                "Mis quince minutos de paz. No me los quite.",
                "Si preguntan por mí, no me ha visto.",
                "Pruebe los molletes, maestra. Hoy quedaron buenos.",
            },
            ["companera-vio"] = new[]
            {
                "¡Maestra! ¡¿Qué está haciendo?! Esto lo va a saber la directora.",
                "¡No, no, no! ¡Aquí no! ¡Qué cochinada!",
                "Yo eso no lo vi… ¡Claro que lo vi!",
            },
            ["companera-pedo"] = new[]
            {
                "¡Ay, maestra! ¡Avise!",
                "Salud… supongo.",
                "Voy a hacer como que fue la silla.",
            },
            ["companera-manos"] = new[]
            {
                "¿Qué trae en las manos? No, mejor no me diga.",
                "Lávese antes de tocar nada, por favor.",
                "¡Aléjese de mi café con esas manos!",
            },
            ["companera-olor"] = new[]
            {
                "Entre compañeras se lo digo: huele.",
                "Traigo toallitas, ¿quiere una? ¿O cinco?",
                "Maestra… el baño. Ahorita.",
            },
            ["companera-puerta"] = new[]
            {
                "¡Ay, cochina! ¡Cierre la puerta!",
                "¡Maestra! ¡Para eso hay puerta!",
                "¡Guácala! ¡Yo solo venía a lavarme las manos!",
            },
            ["ninos-pedo"] = new[]
            {
                "¡Fue la maestra! ¡Ja, ja, ja!",
                "¡Otra vez, otra vez!",
                "¡Se le salió uno!",
            },
            ["ninos-manos"] = new[]
            {
                "Maestra, ¿por qué tiene las manos sucias?",
                "¡Guácala, sus manos!",
                "Hay que lavarse con jabón, maestra.",
            },
            ["ninos-olor"] = new[]
            {
                "Maestra, huele raro.",
                "¡Fuchi! ¿Qué huele?",
                "¿Pisó algo, maestra?",
            },
            ["ninos-vio"] = new[]
            {
                "¡Maestra, yo vi quién fue!",
                "¡Uy! ¡Eso no se hace!",
                "Le voy a decir a la directora.",
            },
            ["ninos-recreo"] = new[]
            {
                "¡A que no me alcanzas!",
                "¡Maestra, me toca a mí!",
                "¡Mire, mire! ¡Míreme!",
                "¡Vamos a la resbaladilla!",
            },
            ["directora-culpable"] = new[]
            {
                "Con que ella… Gracias, maestra. Esto se queda entre nosotras.",
                "Ya decía yo que no era usted. Bueno, casi no decía.",
                "Buen ojo, maestra. ¿No quiere ser detective?",
            },
            ["directora-inocente"] = new[]
            {
                "Ella estaba conmigo a esa hora, maestra.",
                "No, maestra. Acusar sin pruebas también es una falta.",
            },
            ["directora-emergencia-da"] = new[]
            {
                "Tome la llave. La caja está en el registro gris, atrás de la silla alta. Y ojalá no la ocupe.",
                "Es la única, maestra. Me la regresa en cuanto se sequen.",
            },
            ["directora-emergencia-no"] = new[]
            {
                "Esa llave es de quien está nadando con su grupo. ¿Usted trae grupo en el agua?",
                "¿Para qué la quiere, si hoy no nada? No, maestra.",
            },
            ["directora-broma"] = new[]
            {
                "¿Le dio risa sacar a los niños del agua? A mí no.",
                "Esa alarma es para emergencias, no para aburridas.",
                "La próxima la pongo a secar niños uno por uno.",
                "Con eso no se juega, maestra. Se me salió el café del susto.",
                "Ahora vaya y explíqueles que no había ningún tiburón.",
            },
            ["directora-calumnia"] = new[]
            {
                "Levantar falsos es muy feo, maestra. Y le cuesta.",
                "La próxima vez traiga pruebas, no chismes.",
                "Me hizo regañar a una inocente. ¡Qué pena!",
                "¿Y si la acusaran a usted sin deberla?",
                "Vaya y discúlpese con su compañera.",
            },
            ["ivette-despide"] = new[]
            {
                "Ya son las cuatro, maestra. Ahí le encargo mis libros.",
                "Me voy. Si oye pasos entre los estantes, no soy yo.",
                "Hasta mañana. Y me regresa los que se llevó, ¿eh?",
            },
            ["ivette-corre"] = new[]
            {
                "Aquí no se corre, maestra. Se lee.",
                "¡Sin correr! Que me tiran los estantes.",
                "¿Quién la viene persiguiendo?",
            },
            ["ivette-mojada"] = new[]
            {
                "¡Me está escurriendo los libros!",
                "Séquese antes de entrar, por favor. El papel se arruga.",
                "¿Vino nadando?",
            },
            ["ivette-luz"] = new[]
            {
                "¿Se fue la luz… o fue usted?",
                "Así no se puede leer, maestra.",
                "Muy graciosa. Préndala, por favor.",
            },
            ["intendenta-corre"] = new[]
            {
                "¡Está recién trapeado! ¡Se va a matar!",
                "Corra, corra… al fin que yo limpio.",
                "Si se cae, avíseme de qué lado.",
            },
            ["intendenta-mojada"] = new[]
            {
                "¡Mi piso! ¡Acabo de pasar por ahí!",
                "Deja un río, maestra. Un río.",
                "Las toallas son para algo.",
            },
            ["intendenta-luz"] = new[]
            {
                "¡Oiga! ¡Que estoy trabajando!",
                "A oscuras no veo la mugre… mejor.",
                "Préndale, que piso algo y luego lloro.",
            },
            ["juana-corre"] = new[]
            {
                "¡Sin correr, que traigo caldo caliente!",
                "Ni que se fueran a acabar los tacos.",
                "Me tira una charola y la paga.",
            },
            ["juana-mojada"] = new[]
            {
                "¡Ay, maestra! ¡Me moja las servilletas!",
                "¿Le sirvo algo calientito? Viene hecha una sopa.",
                "Sopa ya tengo. No necesito otra.",
            },
            ["juana-luz"] = new[]
            {
                "¡A oscuras no respondo por lo que sirvo!",
                "¿Romántica o malhora? Préndale.",
                "Ya se me fue la mano con la sal, por su culpa.",
            },
            ["directora-corre"] = new[]
            {
                "¿Se le quema algo, maestra? Camine.",
                "Los pasillos son para caminar. Está en el reglamento.",
                "¿Corre porque llega tarde o porque hizo algo?",
            },
            ["directora-mojada"] = new[]
            {
                "Me está mojando la alfombra. Y no es barata.",
                "¿Así atiende a los papás? ¿Escurriendo?",
                "La alberca está allá, maestra. Aquí se viene seca.",
            },
            ["directora-luz"] = new[]
            {
                "Esa broma ya me la hicieron en 1998.",
                "Prenda eso. Ahora.",
                "¿Y ahorita qué quería que no viera?",
            },
            ["companera-corre"] = new[]
            {
                "¡Eh! ¡Que luego me copian los niños!",
                "¿Qué hiciste? Nadie corre así por nada.",
                "Despacio, que hay chiquitos.",
            },
            ["companera-mojada"] = new[]
            {
                "¡Vienes empapada! ¿Y tu toalla?",
                "Pareces perro en regadera.",
                "No te sientes ahí. Ni ahí. Mejor no te sientes.",
            },
            ["companera-luz"] = new[]
            {
                "¡La luz! ¡Que estoy dando clase!",
                "Muy chistosa. A ver quién los calma ahora.",
                "Niños, tranquilos: fue la maestra, no un fantasma.",
            },
            ["ninos-luz"] = new[]
            {
                "¡Uuuuuuh! ¡Fantasmas!",
                "¡Yo no fui!",
                "¡Otra vez, otra vez!",
                "Maestra, me agarró alguien.",
            },
            ["companera-nado-preparar"] = new[]
            {
                "A ver, todos en la línea. Gorra puesta y nada de mocos.",
                "Primero los brazos: ¡molinos, molinos, molinos!",
                "¿Quién ya pasó a la regadera? ¿Y quién dice que sí, pero no?",
                "Repasamos: no se corre, no se empuja y no se traga el agua.",
                "El que tenga ganas de ir al baño, va ahorita. AHORITA.",
                "Goggles en los ojos, no en la frente. No son diadema.",
                "Estiren, estiren… hasta tocar el techo.",
                "Hoy nadie se hunde. Es mi única regla.",
            },
            ["companera-nado-entrar"] = new[]
            {
                "¡Al agua! De uno por uno y por los escalones.",
                "Agarrados del barandal, sin brincos.",
                "Está fría dos minutos. Luego ya no se quieren salir.",
                "Yo voy primero. Si grito, es de gusto.",
                "Despacito, un pie y luego el otro.",
            },
            ["companera-nado-burbujas"] = new[]
            {
                "Boca al agua y… ¡burbujas!",
                "Se sopla, no se toma. ¡Se sopla!",
                "La nariz también, que no muerde.",
                "Otra vez: aire por la boca, burbujas por la nariz.",
                "Esas burbujas salieron de atrás, Beto. No cuentan.",
            },
            ["companera-nado-tabla"] = new[]
            {
                "Brazos estirados y ¡a patalear!",
                "Las rodillas no se doblan tanto. ¡Piernas largas!",
                "Pies de bailarina, no de pato.",
                "Que haga espuma, ¡que haga espuma!",
                "Hasta los banderines y de regreso.",
                "La tabla no es para pegarle al de junto.",
                "¡Eso, Sofi! ¡Pareces lancha!",
            },
            ["companera-nado-flotar"] = new[]
            {
                "Pancita arriba, como estrella de mar.",
                "Yo te detengo, tú suéltate. Ahí estoy.",
                "Las orejas adentro del agua. Se oye bonito.",
                "Si aprietan, se hunden. Flojitos, flojitos.",
                "Miren el techo y cuenten las lámparas.",
            },
            ["companera-nado-libre"] = new[]
            {
                "¡Nado libre! Cada quien como pueda.",
                "Síganme los buenos. ¡Y los que flotan también!",
                "De perrito también se vale.",
                "Brazo largo, respiro de lado… ¡eso!",
            },
            ["companera-nado-salir"] = new[]
            {
                "¡Todos afuera! Por los escalones y sin correr.",
                "Cuento seis… ¿dónde está el seis? Ah, ya.",
                "A la toalla, que se me hacen pasita.",
                "El que corra, mañana entrena en seco.",
                "Muy bien hoy. Nadie lloró y nadie se ahogó.",
            },
            ["companera-nado-alarma"] = new[]
            {
                "¡Todos afuera! ¡Por los escalones, ya!",
                "¡No es juego! ¡Afuera, afuera, afuera!",
                "Tranquilos, conmigo. Uno, dos, tres… ¡todos!",
            },
            ["companera-nado-seco"] = new[]
            {
                "Pues hoy, clase de teoría. ¿Qué es el agua?",
                "Sin agua no hay natación. Hay chisme.",
                "¿Quién apretó eso? Lo voy a saber.",
                "Sentaditos. Vamos a nadar con la imaginación.",
            },
            ["ninos-nado-cansado"] = new[]
            {
                "¡Maestraaa! ¡Ya me cansé!",
                "¡No alcanzo a pisar!",
                "¡Ayuda! ¡Se me acabaron las piernas!",
                "¡El salvavidas, el salvavidas!",
            },
            ["ninos-nado-gracias"] = new[]
            {
                "¡Lo agarré! ¡Lo agarré!",
                "¡Gracias, maestra! Ya no me suelto.",
                "¡Otra vez! ¿Me lo avienta otra vez?",
            },
            ["companera-nado-bravo"] = new[]
            {
                "¡Eso! ¡Qué buen tiro, maestra!",
                "¡Bien aventado! Me salvó el día.",
                "Gracias. Yo ya iba, pero gracias.",
            },
            ["companera-pozo"] = new[]
            {
                "Del cristal para allá, nadie. Ahí está el pozo.",
                "El pozo mide quince metros. Ustedes, uno. Hagan la cuenta.",
                "Si se les va la pelota al pozo, se le dice adiós a la pelota.",
                "Esa puerta no se abre. No me pregunten por qué.",
                "Yo tampoco me acerco, y eso que sé nadar.",
                "Se puede ver por el cristal. Tocar, no. Y contestar, menos.",
            },
            ["ninos-nado-frio"] = new[]
            {
                "¡Está helada!",
                "¡Brrr! ¡Me congelo, maestra!",
                "¿Ya nos metemos? ¿Ya? ¿Ya?",
                "Se me metió la gorra en los ojos.",
            },
            ["ninos-nado-si"] = new[]
            {
                "¡Síííí, maestra!",
                "¡Yo primero!",
                "¡Ya voy, ya voy!",
                "¡Eeeeeh!",
            },
            ["ninos-nado"] = new[]
            {
                "¡Mira, maestra! ¡Mira! ¡Mírame!",
                "¡Le gané, le gané!",
                "Tragué agua… sabe a piscina.",
                "¡No me salpiques!",
                "¡Ya toqué la orilla!",
                "Me entró agua en la nariz.",
                "¡Soy un tiburón!",
            },
            ["ninos-nado-flota"] = new[]
            {
                "¡Estoy flotando! ¡Suéltame! ¡No, no me sueltes!",
                "Se oye como adentro de un caracol.",
                "Soy una estrella.",
                "Si me duermo, ¿me hundo?",
            },
            ["ninos-nado-alarma"] = new[]
            {
                "¡Se está yendo el agua!",
                "¿Fue un tiburón?",
                "¡Mi tabla! ¡Se va mi tabla!",
                "¿Y si nos hubiera chupado?",
            },
            ["ninos-pozo"] = new[]
            {
                "Mi hermano dice que ahí vive una maestra.",
                "¿Y qué hay hasta abajo?",
                "Yo vi que alguien saludó.",
                "A mí no me da miedo… poquito.",
                "¿Por qué hace burbujas si no hay nadie?",
            },
            ["companera-bolsa"] = new[]
            {
                "Mi celular… ¿por qué está tibio? ¡¿POR QUÉ ESTÁ TIBIO?!",
                "¡Mi bolsa! ¡Mi bolsa de los domingos! ¡Hijos de su…!",
                "No, no, no… ¡ahí traía mi torta!",
            },
            ["companera-escondido"] = new[]
            {
                "¿Y esto? Yo no metí esto aquí.",
                "¿Quién anda de graciosa con mis cosas?",
                "No sé qué es, pero mío no es.",
            },
            ["companera-zapatos"] = new[]
            {
                "¿Por qué rechina? ¿Por qué RESBALA?",
                "¡Mis zapatos cómodos! ¡Ya no son cómodos!",
                "Voy dejando huella… y no de la buena.",
            },
            ["companera-silla"] = new[]
            {
                "¿Qué me ven? ¿Traigo algo?",
                "Esta silla está rara. Está… blandita.",
                "¿Por qué se ríen? ¿Qué tengo atrás?",
            },
            ["companera-sueter"] = new[]
            {
                "Qué calientito está hoy mi suéter.",
                "¿Huele a algo o soy yo? No, no soy yo.",
                "Me queda como que más pesado.",
            },
            ["companera-nariz"] = new[]
            {
                "¿Tú le dices o le digo yo?",
                "Respira por la boca. Por la boca, te digo.",
                "Yo no le digo nada. Se ve tan contenta…",
            },
            ["companera-cajon"] = new[]
            {
                "Una pluma, una pluma… ¡esto no es una pluma!",
                "¡Hasta la muñeca! ¡Metí la mano hasta la muñeca!",
                "Voy a necesitar otra mano.",
            },
            ["companera-lonche"] = new[]
            {
                "Yo no le puse mole a esto.",
                "Mmm… ¿siempre supo así? No. No, no, no.",
                "¡El que hizo esto va a pagar mi lonche y mi terapia!",
            },
            ["companera-pastel"] = new[]
            {
                "¿Es de chocolate? Decía que era de fresa…",
                "Tiene grumos. ¿Por qué tiene grumos?",
                "¡Escúpanlo! ¡Todas, escúpanlo!",
            },
            ["companera-garrafon"] = new[]
            {
                "¡Ay, qué rico! Pusieron de limón.",
                "Le falta azúcar… y le sobra otra cosa.",
                "¿Está tibia? ¿Por qué está tibia el agua?",
            },
            ["companera-salsa"] = new[]
            {
                "Esta salsa está buenísima. ¿Quién la hizo?",
                "Tiene un no sé qué… ¡Pásenme otra tortilla!",
                "Pica, pero luego como que te abraza.",
            },
            ["companera-tanda"] = new[]
            {
                "¡Permiso, permiso, PERMISO!",
                "¡¿Quién está en el baño?! ¡Que se salga!",
                "No llego. No llego. Ya no llegué.",
            },
            ["companera-ventilador"] = new[]
            {
                "¡Apáguenlo! ¡APÁGUENLO!",
                "Llovió. Adentro. Y no era agua.",
                "¡Me cayó en la boca, carajo!",
            },
            ["companera-perfume"] = new[]
            {
                "¿Cambiaron la fórmula? Huele a… estación de camiones.",
                "Es francés. En Francia así huele. Creo.",
                "¿Por qué me lloran los ojos?",
            },
            ["companera-checador"] = new[]
            {
                "El botón está pegajoso. ¿Por qué está pegajoso?",
                "¡No checo! ¡Hoy no checo! ¡Que me descuenten!",
                "Ya me embarré. Ahora tú, para que sea parejo.",
            },
            ["companera-llaves"] = new[]
            {
                "¡Mis llaves! No. No voy a meter la mano. …Voy a meter la mano.",
                "Me voy a pie. Que se quede con el coche la taza.",
                "¡Son las de mi casa! ¡Alguien traiga una cuchara!",
            },
            ["companera-venganza"] = new[]
            {
                "¿Le gustó su sorpresa, maestra? A mí tampoco me gustó la mía.",
                "Tres me hizo. Una le hice. Todavía me debe dos.",
                "Se ve usted muy bonita hoy. Lávese.",
            },
            ["companera-junta"] = new[]
            {
                "Esto pudo ser un recado.",
                "¿Ya mero? Tengo el arroz en la lumbre.",
                "Yo secundo lo que haya dicho.",
                "¿Quién trajo el pastel? Que lo parta.",
            },
            ["directora-junta"] = new[]
            {
                "Punto uno: el baño. Ya saben quién fue. Yo no, pero ustedes sí.",
                "Seré breve. Saquen una silla, que va para largo.",
                "Se les recuerda que el pasillo no es… lo que alguien cree que es.",
                "¿Dudas? ¿No? Qué bueno, porque no iba a contestar.",
            },
            ["directora-termo"] = new[]
            {
                "¿Quién me hizo este café? Está… salado.",
                "¡Esto no es de olla! ¡¿De qué es?!",
                "Me lo tomé completo. Nadie. Diga. Nada.",
            },
            ["directora-telefono"] = new[]
            {
                "¿Bueno? ¿Buen…? ¡MI OREJA!",
                "¡Se me quedó pegada la bocina, y no por la plática!",
                "¿Quién habla? ¡¿Y qué es este olor?!",
            },
            ["directora-aire"] = new[]
            {
                "Otra vez ese olor. Ya revisé hasta mi conciencia.",
                "Vino el técnico. Se fue llorando.",
                "Es la tubería. Tiene que ser la tubería. Dígame que es la tubería.",
            },
            ["directora-foto"] = new[]
            {
                "Salió muy bien la… ¿qué trae esa mujer en la espalda?",
                "Ya la mandé enmarcar. Ahí se queda todo el ciclo.",
                "Digan «whisky»… ¡No se volteen!",
            },
            ["directora-maldad"] = new[]
            {
                "Hay cosas que ni en mis tiempos, maestra. Y mis tiempos fueron feos.",
                "No sé cómo escribir esto en su expediente sin que me clausuren.",
                "¡En las cosas ajenas no, carajo! ¡Eso ya es personal!",
                "¿Usted sabe cuánto cuesta una junta con intoxicadas? Yo ya sé.",
                "La supervisora me preguntó si aquí hay plaga. Le dije que una, y que da clases.",
            },
            ["juana-olla"] = new[]
            {
                "Estos frijoles no son los míos… ¡y ya serví tres!",
                "¡En mi olla no! ¡Con mi olla nadie se mete!",
                "Yo decía que les faltaba epazote…",
            },
            ["intendenta-trapeador"] = new[]
            {
                "Entre más trapeo, peor queda… ¡Ah, qué la…!",
                "¡El trapeador no se presta! ¡Y menos para eso!",
                "Todo el pasillo. Lo unté en todo el pasillo.",
            },
            ["companera-vomito"] = new[]
            {
                "Perdón. Perdón. No me vean.",
                "Era mi desayuno. Era.",
                "¡Tú empezaste! ¡Yo venía muy bien!",
                "Ya, ya pasó… no, no ha pasado.",
            },
            ["companera-arcada"] = new[]
            {
                "¡Hug…! No. No. Me lo pasé.",
                "No me hablen. Si abro la boca, sale.",
            },
            ["directora-arcada"] = new[]
            {
                "Una directora no… ¡hug!… no vomita.",
                "¡Al baño! ¡Todas! ¡Yo no, yo estoy bien! ¡Hug!",
            },
            ["juana-arcada"] = new[]
            {
                "¡Hug! ¡En mi cocina no, por el amor de Dios!",
                "Ay, no… y yo que hice pancita.",
            },
            ["intendenta-arcada"] = new[]
            {
                "Veinte años limpiando y nunca… ¡hug!",
                "¡A mí no me pagan por esto! ¡Hug!",
            },
            ["companera-sinllaves"] = new[]
            {
                "¿Y mis llaves? Aquí las dejé. Aquí las dejé, ¿verdad?",
                "Sin llaves no me voy. ¿Quién agarró mis llaves?",
            },
            ["companera-rescatallaves"] = new[]
            {
                "¡Las tengo! ¡Las tengo! …Nadie me hable en una semana.",
                "Ya. Ya estuvo. Hoy abro la puerta con el codo.",
            },
            ["companera-pista"] = new[]
            {
                "¿Y esto? Yo sé perfectamente de quién es esto.",
                "Se le cayó algo, maestra. Junto a su cochinada.",
                "La próxima vez, recoja sus cosas. ¡Todas sus cosas!",
            },
        };

        static readonly Dictionary<string, Queue<int>> pendientes = new();
        static readonly Dictionary<string, int> ultima = new();

        public static string Id(string situacion, int i) => $"{situacion}-{i + 1}";

        /// La siguiente frase de esa situación: salen todas en desorden antes de repetir, y nunca la misma dos veces seguidas.
        public static (string id, string texto) Siguiente(string situacion, System.Random azar)
        {
            var frases = Por[situacion];
            if (!pendientes.TryGetValue(situacion, out var cola) || cola.Count == 0)
            {
                int previa = ultima.TryGetValue(situacion, out var u) ? u : -1;
                var orden = Enumerable.Range(0, frases.Length).OrderBy(_ => azar.Next()).ToList();
                if (orden.Count > 1 && orden[0] == previa) { orden.RemoveAt(0); orden.Add(previa); }
                pendientes[situacion] = cola = new Queue<int>(orden);
            }
            int i = cola.Dequeue();
            ultima[situacion] = i;
            return (Id(situacion, i), frases[i]);
        }
    }
}
