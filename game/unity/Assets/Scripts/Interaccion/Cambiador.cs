using UnityEngine;

namespace Nbp
{
    /// <summary>Los ganchos del vestidor de maestras: aquí se cambia de ropa. Nunca se muestra: mientras se cambia, vigila la puerta; al terminar, se ve en el espejo.</summary>
    public class Cambiador : Interactuable
    {
        static Cambiador unico;
        [Tooltip("A dónde voltea mientras se cambia y al terminar")]
        public Transform puerta, espejo;

        void Awake() => unico = this;

        /// La escena del cambio de ropa, desde donde esté parada en el vestidor.
        public static void Cambiarse(System.Action alTerminar)
        {
            Vector3? hacia = null, luna = null;
            if (unico != null) { hacia = unico.puerta.GetComponent<Renderer>().bounds.center + Vector3.up * 0.35f; luna = unico.espejo.GetComponent<Renderer>().bounds.center + Vector3.up * 0.15f; }
            Disimulo.I.Hacer(Escena.Cambio, alTerminar, hacia, luna);
        }

        static Prenda EnMano => Manos.I != null ? Manos.I.PrendaEnMano : null;
        static bool TraeTraje => EnMano != null && EnMano.Datos.tipo == TipoPrenda.Traje;

        public override string Accion => Vestuario.ConTraje ? "Ponerte tu ropa" : TraeTraje ? "Ponerte el traje" : "Cambiarte";
        public override Gesto Gesto => Gesto.Tomar;

        public override void Usar(Manos manos)
        {
            if (Vestuario.ConTraje)
            {
                if (manos.Cargando != null) { Hud.I?.Aviso("Primero suelta lo que traes en la mano."); return; }
                Cambiarse(Vestuario.I.Quitar);
            }
            else if (TraeTraje) EnMano.Ponerselo();
            else Hud.I?.Aviso("Primero toma un traje del clóset, junto a la entrada de la alberca.");
        }
    }
}
