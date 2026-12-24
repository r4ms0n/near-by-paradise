using System;
using System.Collections.Generic;
using UnityEngine;

namespace Nbp
{
    /// <summary>Una maldad ya puesta, esperando a que alguien se la encuentre. Se guarda con el expediente.</summary>
    [Serializable]
    public class Trampa
    {
        public string id;
        /// De quién es la cosa: 1 a 4 las maestras; 0, la directora, Juana o la intendenta.
        public int grupo;
        public EstadoPapel que;
        /// Cuándo la van a descubrir (hora absoluta: días × 24 + hora).
        public float cuando;
        /// Quién la puso; vacío = la que juega.
        public string autor = "";
        /// Lo escondido o el papel no se hicieron ahí: cuentan menos.
        public bool papel;
        /// Cuántos la probaron ya (la olla sirve tres platos antes de que Juana se dé cuenta).
        public int probaron;
        /// En qué taza están las llaves; «se fueron» si alguien le jaló.
        public string taza = "";
        /// Se le cayó algo a quien juega, y dónde.
        public bool pista;
        public Vector3 cayo;
        public string Clave => id + grupo;
    }

    /// <summary>
    /// Las travesuras 21 a 41 (docs/juego-pendientes.md, sección 3), sin escena para poder probarlas: dónde van, quién cae, a qué hora y qué dice.
    /// Las víctimas son siempre adultas y las descubren cuando ya no hay niños en ese cuarto. Lo que pasa nunca se ve: se oye.
    /// </summary>
    public static class Jugadas
    {
        public enum Victima { Duena, Directora, Juana, Miranda, Diana, Intendenta, Todas }

        public class Jugada
        {
            public int numero, pagina, puntos;
            public string id, titulo, puesta, frase, lugar;
            public float hora;
            public Victima quien;
            /// Es comida o bebida: media hora después, a correr.
            public bool comida;
            /// Solo una de las dos cosas tiene chiste (null = la que quiera).
            public EstadoPapel? solo;
        }

        public const string Bolsa = "bolsa", Zapatos = "zapatos", Termo = "termo", Silla = "silla", Sueter = "sueter", Cajon = "cajon", Lonche = "lonche", Olla = "olla", Pastel = "pastel", Garrafon = "garrafon",
            Salsa = "salsa", Telefono = "telefono", Ventilador = "ventilador", Perfume = "perfume", Foto = "foto", Checador = "checador", Trapeador = "trapeador", Aire = "aire", Llaves = "llaves", Tanda = "tanda", Venganza = "venganza";

        public static readonly Jugada[] Todas =
        {
            new() { numero = 21, pagina = 1, id = Bolsa, titulo = "La bolsa", lugar = "su salón", hora = 13.70f, puntos = 15, frase = "companera-bolsa", puesta = "Adentro de la bolsa. Va a meter la mano por el celular…" },
            new() { numero = 22, pagina = 1, id = Zapatos, titulo = "Los zapatos", lugar = "su salón", hora = 13.62f, puntos = 12, frase = "companera-zapatos", puesta = "Se los va a poner sin fijarse." },
            new() { numero = 23, pagina = 1, id = Termo, titulo = "El termo de la directora", lugar = "la junta", hora = 14.35f, puntos = 25, quien = Victima.Directora, comida = true, solo = EstadoPapel.Pipi, frase = "directora-termo", puesta = "Eso ya no es café. Le toca el trago en plena junta." },
            new() { numero = 24, pagina = 1, id = Silla, titulo = "La silla", lugar = "su salón", hora = 13.74f, puntos = 12, frase = "companera-silla", puesta = "Se va a sentar… y todas lo van a ver menos ella." },
            new() { numero = 25, pagina = 1, id = Sueter, titulo = "El suéter puesto", lugar = "su salón", hora = 13.78f, puntos = 14, frase = "companera-sueter", puesta = "Hace frío en la junta. Se lo va a poner." },
            new() { numero = 26, pagina = 1, id = Cajon, titulo = "El cajón del escritorio", lugar = "su salón", hora = 13.66f, puntos = 14, frase = "companera-cajon", puesta = "Cerrado y como si nada. Va a buscar una pluma…" },
            new() { numero = 27, pagina = 2, id = Lonche, titulo = "El lonche de otra", lugar = "la sala de maestras", hora = 14.12f, puntos = 18, comida = true, frase = "companera-lonche", puesta = "Tapa puesta y de vuelta al refrigerador." },
            new() { numero = 28, pagina = 2, id = Olla, titulo = "La olla de Juana", lugar = "la cafetería", hora = 11.10f, puntos = 22, quien = Victima.Juana, comida = true, frase = "juana-olla", puesta = "Se revuelve con los frijoles. Ni quien lo note… hasta el tercer plato." },
            new() { numero = 29, pagina = 2, id = Pastel, titulo = "El pastel de cumpleaños", lugar = "la junta", hora = 14.50f, puntos = 24, quien = Victima.Todas, comida = true, frase = "companera-pastel", puesta = "Debajo del betún. Ojo: a ti también te van a dar rebanada." },
            new() { numero = 30, pagina = 2, id = Garrafon, titulo = "El garrafón", lugar = "la sala de maestras", hora = 14.20f, puntos = 20, quien = Victima.Todas, comida = true, solo = EstadoPapel.Pipi, frase = "companera-garrafon", puesta = "Quedó amarillita. Van a creer que es de limón." },
            new() { numero = 31, pagina = 2, id = Salsa, titulo = "La salsa", lugar = "la junta", hora = 14.28f, puntos = 20, quien = Victima.Diana, comida = true, solo = EstadoPapel.Popo, frase = "companera-salsa", puesta = "Bien molida ni se nota. A Diana le encanta la salsa." },
            new() { numero = 32, pagina = 2, id = Tanda, titulo = "Intoxicación en cadena", lugar = "el baño de maestras", puntos = 30, quien = Victima.Todas, frase = "companera-tanda" },
            new() { numero = 33, pagina = 3, id = Telefono, titulo = "El teléfono de dirección", lugar = "dirección", hora = 9.20f, puntos = 20, quien = Victima.Directora, solo = EstadoPapel.Popo, frase = "directora-telefono", puesta = "La bocina quedó lista. Ahora háblale desde el teléfono de la sala de maestras." },
            new() { numero = 34, pagina = 3, id = Ventilador, titulo = "El ventilador", lugar = "su salón", hora = 13.82f, puntos = 22, solo = EstadoPapel.Popo, frase = "companera-ventilador", puesta = "Quedó arriba de las aspas. Que nadie lo prenda… o sí." },
            new() { numero = 35, pagina = 3, id = Perfume, titulo = "El perfume de Miranda", lugar = "la sala de maestras", hora = 14.06f, puntos = 18, quien = Victima.Miranda, solo = EstadoPapel.Pipi, frase = "companera-perfume", puesta = "Mismo color, otra fragancia. Se lo echa antes de cada junta." },
            new() { numero = 36, pagina = 3, id = Foto, titulo = "La foto del personal", lugar = "la junta", hora = 14.65f, puntos = 26, frase = "directora-foto", puesta = "Lo trae pegado en la espalda y no se ha dado cuenta. ¡Y en la junta toca foto!" },
            new() { numero = 37, pagina = 4, id = Checador, titulo = "El checador", lugar = "la sala de maestras", hora = 7.70f, puntos = 20, quien = Victima.Todas, solo = EstadoPapel.Popo, frase = "companera-checador", puesta = "El botón quedó embarrado. Mañana todas marcan entrada." },
            new() { numero = 38, pagina = 4, id = Trapeador, titulo = "El trapeador", lugar = "el pasillo", hora = 12f, puntos = 24, quien = Victima.Intendenta, solo = EstadoPapel.Popo, frase = "intendenta-trapeador", puesta = "Listo para su próximo turno. Lo va a repartir por todo el pasillo." },
            new() { numero = 39, pagina = 4, id = Aire, titulo = "El aire de dirección", lugar = "dirección", hora = 10f, puntos = 24, quien = Victima.Directora, solo = EstadoPapel.Popo, frase = "directora-aire", puesta = "Atrás de la rejilla. Va a oler cada vez que lo prendan." },
            new() { numero = 40, pagina = 4, id = Llaves, titulo = "Las llaves perdidas", lugar = "el baño", hora = 14.86f, puntos = 24, frase = "companera-llaves", puesta = "Al fondo de la taza. Que nadie le jale: las va a buscar cuando ya se vaya." },
            new() { numero = 41, pagina = 4, id = Venganza, titulo = "La venganza", lugar = "tu salón", puntos = 0, frase = "companera-venganza" },
        };

        public static Jugada Por(string id) => Array.Find(Todas, j => j.id == id);

        /// A la tercera maldad contra la misma, le toca a ella.
        public const int Paciencia = 3;
        /// Cuánto tarda en hacer efecto lo que se comieron, y cuántos cubículos sirven en el baño de maestras.
        public const float MediaHora = 0.5f;
        public const int Cubiculos = 4;
        /// Cuántos días apesta el aire de dirección antes de que alguien dé con la rejilla.
        public const int DiasDeAire = 3;

        static bool Laboral(int dia) => (dia - 1) % 7 < 5;

        /// La próxima vez que toca, desde ahora: hoy si todavía no es la hora, o el siguiente día de trabajo. Lo café huele y se descubre antes.
        public static float Proxima(Jugada j, float ahora, EstadoPapel que)
        {
            float hora = j.hora - (que == EstadoPapel.Popo && j.hora is > 13.55f and < 14f ? 0.05f : 0f);
            int dia = Mathf.FloorToInt(ahora / 24f);
            if (ahora - dia * 24f >= hora) dia++;
            while (!Laboral(dia)) dia++;
            return dia * 24f + hora;
        }

        /// A quién le toca: el grupo de la maestra, o 0 si no es una de las cuatro.
        /// Si quien juega es la que siempre cae, cae otra: Yunina también usa el perfume, y a Selene también le gusta la salsa.
        public static int Grupo(Jugada j, int deQuien, int yo = 0) => j.quien switch { Victima.Duena => deQuien, Victima.Miranda => yo == 2 ? 3 : 2, Victima.Diana => yo == 4 ? 1 : 4, _ => 0 };

        /// Lo que vale: lo café, más; con papel o algo escondido, la mitad.
        public static int Puntos(Jugada j, EstadoPapel que, bool papel) => Mathf.RoundToInt(j.puntos * (papel ? 0.5f : que == EstadoPapel.Popo ? 1.5f : 1f));

        /// ¿Le atinan a que fue ella? Con las manos sucias se delata sola; si ya les hizo varias, la traen en la mira.
        public static bool LaCulpan(double dado, bool manosSucias, int maldadesContraElla, float sensibilidad, bool pista = false) =>
            dado < (pista ? 0.95f : 0.15f + (manosSucias ? 0.45f : 0f) + Mathf.Min(3, maldadesContraElla) * 0.08f) * sensibilidad;

        /// Qué tan seguido se le cae algo al hacerla.
        public const float SeCaeAlgo = 0.4f;

        /// Cuántas no alcanzaron cubículo.
        public static int NoLlegan(int corren, int descompuestos = 0) => Mathf.Max(0, corren - (Cubiculos - descompuestos));
        /// En la junta se come parejo: las tres compañeras, la directora, y las que se repitan. Con dos comidas malas ya no caben.
        public static int Comensales(Jugada j) => j.quien == Victima.Todas ? 4 : j.id == Olla ? 3 : 1;
    }
}
