namespace Nbp
{
    /// <summary>Lo que la maestra trae en su bolsa de la tienda, además de las toallas (esas van en Higiene). Se guarda con su avance.</summary>
    [System.Serializable]
    public class Mandado
    {
        public const int TopeRollos = 3, UsosJabon = 5, TopeJabon = 15, TopeToallas = 9;
        public int rollos;
        /// Lavadas que le quedan al jabón.
        public int jabon;
        /// Toallitas húmedas del casillero 4.
        public int toallitas;
    }

    /// <summary>Un artículo de la tienda que no se come: se va directo a la bolsa.</summary>
    public class Articulo
    {
        public readonly string id, nombre, detalle;
        public readonly int precio;
        public Articulo(string id, string nombre, int precio, string detalle) { this.id = id; this.nombre = nombre; this.precio = precio; this.detalle = detalle; }
    }

    /// <summary>Qué vende doña Teófila, aparte de los dulces (sin escena, para probarlo).</summary>
    public static class Surtido
    {
        public const int PorPaquete = 4;
        public static readonly Articulo Toallas = new("toallas", "Toallas sanitarias", 28, $"Paquete de {PorPaquete}, al bolso");
        public static readonly Articulo Papel = new("papel", "Rollo de papel", 9, "Para reponer uno que se acabó");
        public static readonly Articulo Jabon = new("jabon", "Jabón de rosas", 14, $"{Mandado.UsosJabon} lavadas; deja olor a rosas");
        public static readonly Articulo[] EnVenta = { Toallas, Papel, Jabon };

        /// null si sí cabe; si no, por qué no se lo lleva.
        public static string PorQueNo(Articulo a, Higiene h, Mandado m) =>
            a == Toallas && h.bolso + PorPaquete > Mandado.TopeToallas ? "Ya traes muchas toallas en el bolso." :
            a == Papel && m.rollos >= Mandado.TopeRollos ? "Ya no te caben más rollos en la bolsa." :
            a == Jabon && m.jabon + Mandado.UsosJabon > Mandado.TopeJabon ? "Ya traes suficiente jabón." : null;

        public static void Dar(Articulo a, Higiene h, Mandado m)
        {
            if (a == Toallas) h.bolso += PorPaquete;
            else if (a == Papel) m.rollos++;
            else m.jabon += Mandado.UsosJabon;
        }
    }
}
