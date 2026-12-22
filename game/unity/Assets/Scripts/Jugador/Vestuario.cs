using UnityEngine;

namespace Nbp
{
    /// <summary>Qué trae puesto la maestra: su ropa (con tacones) o un traje de baño (descalza, y puede nadar y echarse clavados).</summary>
    public class Vestuario : MonoBehaviour
    {
        public static Vestuario I { get; private set; }

        DatosPrenda puesto;
        public static bool ConTraje => I != null && I.puesto != null;
        public static DatosPrenda Traje => I != null ? I.puesto : null;

        void Awake() => I = this;

        public void Poner(DatosPrenda traje)
        {
            puesto = traje;
            ManoMaestra.I?.ConManga(false);
            CuerpoMaestra.Vestir(true, traje.telas[0].GetColor("_BaseColor"));
            Hud.I?.Aviso("Lista para nadar. Acércate al agua o al trampolín.");
            Debug.Log($"[NBP] vestuario: traje puesto ({traje.id})");
        }

        /// Se lo quita y le queda en la mano: puede colgarlo, ensuciarlo o dejarlo donde quiera.
        public void Quitar()
        {
            if (puesto == null) return;
            var p = Prenda.Crear(puesto, Manos.I.PuntoCarga);
            puesto = null;
            ManoMaestra.I?.ConManga(true);
            CuerpoMaestra.Vestir(false, Color.white);
            Manos.I.Tomar(p.Agarrable);
            Debug.Log($"[NBP] vestuario: su ropa · traje en la mano ({(p.Sucio ? "sucio" : "limpio")})");
        }
    }
}
