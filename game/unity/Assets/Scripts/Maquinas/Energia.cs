using System.Collections.Generic;
using UnityEngine;

namespace Nbp
{
    /// <summary>
    /// Qué circuitos tienen corriente. Se cortan y se prenden en el tablero del cuarto de máquinas. Los edificios se llaman igual que su zona.
    /// Sin el general no hay nada.
    /// </summary>
    public static class Energia
    {
        public const string Faroles = "faroles", Timbre = "timbre", Camaras = "camaras", Bomba = "bomba", Filtro = "filtro", Caldera = "caldera", General = "general", Oficinas = "administracion", Banos = "banos";
        public static readonly string[] Edificios = { "salones", Oficinas, Banos, "biblioteca", "alberca" };
        public static readonly string[] Circuitos = { "salones", Oficinas, Banos, "biblioteca", "alberca", Faroles, Timbre, Camaras, Bomba, Filtro, Caldera, General };

        static readonly HashSet<string> cortados = new() { Bomba };

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        public static void Normal() { cortados.Clear(); cortados.Add(Bomba); }      // la bomba solo se prende cuando hace falta

        public static bool Hay(string circuito) => Arriba(circuito) && (circuito == General || !cortados.Contains(General));

        /// Cómo está su botón, haya o no corriente en el general.
        public static bool Arriba(string circuito) => !cortados.Contains(circuito);

        /// Corriente en el edificio donde cae ese punto; al aire libre siempre hay.
        public static bool HayEn(Vector3 p)
        {
            if (GestorZonas.I == null) return true;
            string z = GestorZonas.I.ZonaEn(p);
            if (z == "tienda") return Teofila.AbiertoAhora;                         // la luz de la tienda es de doña Teófila
            if (z is "maquinas" or "sentencias" && Cierre.LlaveAhora) return false;      // la vigilanta también apaga ahí
            return Hay(z);
        }

        public static void Poner(string circuito, bool si) { if (si) cortados.Remove(circuito); else cortados.Add(circuito); }

        public static List<string> Cortados => new(cortados);
        public static void Restaurar(IEnumerable<string> lista) { cortados.Clear(); foreach (var c in lista) cortados.Add(c); }

        /// Lo que falta de prender, sin contar la bomba. El general, primero.
        public static List<string> PorPrender
        {
            get
            {
                var r = new List<string>();
                if (cortados.Contains(General)) r.Add(General);
                foreach (var c in Circuitos) if (c != Bomba && c != General && cortados.Contains(c)) r.Add(c);
                return r;
            }
        }

        /// Al cerrar el kinder se apagan los edificios; los faroles y las cámaras se quedan.
        public static void CerrarEdificios() { foreach (var e in Edificios) cortados.Add(e); foreach (var c in new[] { Timbre, Bomba, Filtro, Caldera }) cortados.Add(c); }
    }
}
