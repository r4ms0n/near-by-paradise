using System.Collections.Generic;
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

        /// Cómo se llama la grabación de cada sonido generado, cuando no se llaman igual (docs/juego-sonidos.md).
        static readonly Dictionary<string, string> archivos = new()
        {
            ["agua"] = "llave", ["patio_dia"] = "pajaros", ["patio_noche"] = "grillos", ["silencio"] = "biblioteca", ["cambio"] = "cierre", ["quitar_toalla"] = "toalla", ["frotar_tela"] = "tela",
            ["motor"] = "bomba", ["arranque"] = "bomba_arranca", ["fuego"] = "caldera", ["encendido"] = "caldera_prende", ["silbato"] = "caldera_silbato", ["zumbido"] = "transformador",
            ["aspas"] = "extractor", ["golpazo"] = "golpe_metal", ["rechinido"] = "valvula", ["gorgoteo"] = "filtro", ["cumbia"] = "radio", ["charola"] = "dvd",
            ["desenrollar"] = "papel_jala", ["rasgar"] = "papel_rasga", ["rociada"] = "perfume",
        };

        /// «tripas_2» es una variante de «tripas».
        public static string Archivo(string clip)
        {
            if (archivos.TryGetValue(clip, out var n)) return n;
            int i = clip.LastIndexOf('_');
            return i > 0 && int.TryParse(clip.Substring(i + 1), out _) ? clip.Substring(0, i) : clip;
        }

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
