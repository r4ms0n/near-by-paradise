using System.Collections.Generic;

namespace Nbp
{
    /// <summary>Algo que se come o se bebe: cuánto cuesta y qué le hace a la digestión (ver docs/juego-pendientes.md, V1).</summary>
    public class Platillo
    {
        public readonly string id, nombre;
        public readonly int precio;
        /// Cuánto quita el hambre, cuánto suma a lo amarillo y a lo café, y cuánto al riesgo de diarrea (todo de 0 a 100).
        public readonly float llena, amarillo, cafe, riesgo;
        public readonly bool bebida;

        public Platillo(string id, string nombre, int precio, float llena, float amarillo, float cafe, float riesgo, bool bebida = false)
        {
            this.id = id; this.nombre = nombre; this.precio = precio; this.llena = llena;
            this.amarillo = amarillo; this.cafe = cafe; this.riesgo = riesgo; this.bebida = bebida;
        }

        /// Lo que se lee en el menú: solo lo que aporta.
        public string Efecto
        {
            get
            {
                var partes = new List<string>();
                if (amarillo > 0) partes.Add($"amarillo +{amarillo:F0}");
                if (cafe > 0) partes.Add($"café +{cafe:F0}");
                if (riesgo > 0) partes.Add($"riesgo +{riesgo:F0} %");
                return string.Join(" · ", partes);
            }
        }
    }

    public static class Menu
    {
        public const string Olvidada = "olvidada";

        /// Lo que se vende en la cafetería, en el orden del menú.
        public static readonly Platillo[] EnVenta =
        {
            new("agua", "Agua", 10, 5, 25, 0, 0, bebida: true),
            new("cafe", "Café de olla", 15, 10, 30, 10, 10, bebida: true),
            new("torta", "Torta de jamón", 35, 45, 0, 30, 5),
            new("molletes", "Molletes", 30, 40, 0, 25, 5),
            new("tacos", "Tacos de canasta", 25, 40, 0, 35, 25),
            new("licuado", "Licuado de papaya", 30, 30, 20, 35, 40, bebida: true),
        };

        /// La que alguien dejó en su casillero: gratis, y se nota.
        public static readonly Platillo TortaOlvidada = new(Olvidada, "Torta olvidada", 0, 45, 0, 45, 85);

        public static Platillo Por(string id) => id == Olvidada ? TortaOlvidada : System.Array.Find(EnVenta, p => p.id == id);
    }
}
