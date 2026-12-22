using UnityEngine;

namespace Nbp
{
    /// <summary>
    /// Grabaciones reales que ya estén en Assets/Audio/Cuerpo (las llena el armado de la escena). La que falte, <see cref="Sonidos"/> la genera
    /// por código. Se bajan y se cortan con «nbp.sh sonidos» (enlaces en docs/juego-sonidos.md).
    /// </summary>
    public class BancoSonidos : MonoBehaviour
    {
        public static BancoSonidos I { get; private set; }

        /// Los mismos nombres que usa sonidos.py: tacon_01.wav, pedo_01.wav…
        public static readonly string[] Nombres =
        {
            "tacon", "pedo", "clavado", "chorrito", "pujido", "cierre", "regadera", "llave", "puerta", "interruptor", "pajaros", "grillos", "alberca", "ninos",
        };

        [System.Serializable]
        public class Grupo { public string nombre; public AudioClip[] clips; }

        public Grupo[] grupos = new Grupo[0];

        void Awake() => I = this;

        /// null si todavía no hay grabación.
        public static AudioClip[] De(string nombre)
        {
            if (I == null) return null;
            foreach (var g in I.grupos) if (g.nombre == nombre && g.clips.Length > 0) return g.clips;
            return null;
        }
    }
}
