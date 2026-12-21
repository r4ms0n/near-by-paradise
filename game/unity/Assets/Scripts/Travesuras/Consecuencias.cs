using UnityEngine;

namespace Nbp
{
    /// <summary>Consecuencia pendiente (si alguien te atrapó) y estrellas de buen comportamiento.</summary>
    public static class Consecuencias
    {
        public static string Pendiente { get; private set; }
        public static int Estrellas { get; private set; }

        public static void Imponer(string tarea)
        {
            Pendiente = tarea;
            Debug.Log($"[NBP] consecuencia: {tarea}");
        }

        /// Se llama al terminar de limpiar. Devuelve si había una consecuencia que cumplir.
        public static bool Cumplir()
        {
            if (Pendiente == null) return false;
            Pendiente = null;
            return true;
        }

        public static void GanarEstrella() => Estrellas++;
    }
}
