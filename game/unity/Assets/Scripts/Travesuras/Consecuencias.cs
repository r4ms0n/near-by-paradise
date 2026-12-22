using UnityEngine;

namespace Nbp
{
    /// <summary>Consecuencia pendiente (si alguien te atrapó) y estrellas de buen comportamiento.</summary>
    public static class Consecuencias
    {
        public const string Charco = "charco", Disculpa = "disculpa", Papel = "papel", Direccion = "direccion", Manos = "manos";

        public static string Pendiente { get; private set; }
        /// Con qué se cumple la pendiente (limpiar el charco, pedir una disculpa…).
        public static string Clave { get; private set; }
        public static int Estrellas { get; private set; }

        /// Solo hay una a la vez: mientras no la cumplas, no se cambia por otra. Devuelve si se impuso.
        public static bool Imponer(string tarea, string clave)
        {
            if (Pendiente != null && Clave != clave) return false;
            Pendiente = tarea;
            Clave = clave;
            Debug.Log($"[NBP] consecuencia: {tarea}");
            return true;
        }

        /// Se llama al hacer la tarea. Devuelve si esa era la consecuencia pendiente.
        public static bool Cumplir(string clave)
        {
            if (Pendiente == null || Clave != clave) return false;
            Pendiente = Clave = null;
            return true;
        }

        public static void GanarEstrella() => Estrellas++;
    }
}
