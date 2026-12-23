using System.Collections.Generic;

namespace Nbp
{
    /// <summary>Algo que se come o se bebe: cuánto cuesta y qué le hace a la digestión (ver docs/juego-pendientes.md, V1).</summary>
    public class Platillo
    {
        public readonly string id, nombre;
        public readonly int precio;
        /// Cuánto quita el hambre, cuánto suma a la pipí y a la popó, y cuánto al riesgo de diarrea (todo de 0 a 100).
        public readonly float llena, amarillo, cafe, riesgo;
        public readonly bool bebida;
        /// Afloja el estómago: sin otra cosa en la panza cae peor.
        public readonly bool laxante;
        public readonly bool chatarra;
        /// Cuánto infla (0 a 100): frijoles, queso, refresco.
        public readonly float gas;

        public Platillo(string id, string nombre, int precio, float llena, float amarillo, float cafe, float riesgo, bool bebida = false, bool laxante = false, bool chatarra = false, float gas = 0)
        {
            this.id = id; this.nombre = nombre; this.precio = precio; this.llena = llena;
            this.amarillo = amarillo; this.cafe = cafe; this.riesgo = riesgo; this.bebida = bebida;
            this.laxante = laxante; this.chatarra = chatarra; this.gas = gas;
        }

        /// Comida de verdad: hace colchón para lo laxante.
        public bool Asienta => !laxante && llena >= 25f;

        /// Lo que se lee en el menú: solo lo que aporta.
        public string Efecto
        {
            get
            {
                // de santa, la comida solo quita el hambre: lo demás ni lo sospecha
                if (!Manual.Sabe) return bebida ? "Quita la sed" : llena >= 35f ? "Te deja llena" : llena >= 20f ? "Quita el hambre" : "Un antojito";
                var partes = new List<string>();
                if (amarillo > 0) partes.Add($"pipí +{amarillo:F0}");
                if (cafe > 0) partes.Add($"popó +{cafe:F0}");
                if (riesgo > 0) partes.Add($"riesgo +{riesgo:F0} %{(laxante ? $" (ayunas +{riesgo + Digestion.EnAyunas:F0} %)" : "")}");
                return string.Join(" · ", partes);
            }
        }
    }

    public static class Menu
    {
        public const string Olvidada = "olvidada";

        /// Lo que se vende en la cafetería, en el orden del menú: comida, chatarra, fruta y bebidas.
        public static readonly Platillo[] EnVenta =
        {
            new("torta", "Torta de jamón", 35, 45, 0, 30, 5),
            new("molletes", "Molletes", 30, 40, 0, 25, 5, gas: 25),
            new("tacos", "Tacos de canasta", 25, 40, 0, 35, 25),
            new("hotdog", "Hot dog", 30, 35, 0, 30, 20, chatarra: true),
            new("nachos", "Nachos con queso", 35, 30, 0, 30, 30, chatarra: true, gas: 10),
            new("papitas", "Papitas con salsa", 18, 15, 0, 15, 20, chatarra: true),
            new("pastelito", "Pastelito de chocolate", 20, 15, 0, 20, 15, chatarra: true),
            new("papaya", "Papaya picada", 20, 15, 10, 30, 30, laxante: true),
            new("sandia", "Sandía", 18, 12, 25, 10, 10),
            new("mango", "Mango con chile", 22, 15, 10, 20, 15),
            new("agua", "Agua", 10, 5, 25, 0, 0, bebida: true),
            new("refresco", "Refresco", 18, 8, 35, 0, 10, bebida: true, chatarra: true, gas: 20),
            new("cafe", "Café de olla", 15, 10, 30, 10, 10, bebida: true, laxante: true),
            new("licuado", "Licuado de papaya", 30, 30, 20, 35, 40, bebida: true, laxante: true),
        };

        /// Los dulces de doña Teófila (calles.py, «comida_<id>»).
        public static readonly Platillo[] Dulces =
        {
            new("mazapan", "Mazapán", 8, 8, 0, 8, 2, chatarra: true),
            new("paleta", "Paleta de sandía con chile", 5, 4, 0, 4, 8, chatarra: true),
            new("palanqueta", "Palanqueta de cacahuate", 10, 12, 0, 12, 5, chatarra: true),
            new("chicharron", "Chicharrón preparado", 20, 20, 0, 20, 25, chatarra: true, gas: 10),
            new("jugo", "Jugo de mango", 12, 6, 30, 0, 3, bebida: true),
        };

        /// La que alguien dejó en su casillero: gratis, y se nota.
        public static readonly Platillo TortaOlvidada = new(Olvidada, "Torta olvidada", 0, 45, 0, 45, 85, gas: 30);

        public static Platillo Por(string id) => id == Olvidada ? TortaOlvidada : System.Array.Find(EnVenta, p => p.id == id) ?? System.Array.Find(Dulces, p => p.id == id);
    }
}
