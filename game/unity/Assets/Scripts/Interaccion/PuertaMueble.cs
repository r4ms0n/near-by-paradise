using UnityEngine;

namespace Nbp
{
    /// <summary>Puerta de un casillero o de un gabinete. Los de dirección no se abren enfrente de la directora sin su permiso.</summary>
    public class PuertaMueble : Puerta
    {
        public bool deDireccion;
        [Tooltip("Tiene candado: no abre (su combinación es uno de los secretos)")]
        public bool conCandado;

        public override Gesto Gesto => conCandado ? Gesto.Girar : Gesto.AbrirPuerta;
        protected override Vector3? Manija => null;           // su jaladera es otra: la mano va a donde se apunta

        public override void Usar(Manos manos)
        {
            if (conCandado)
            {
                AudioSource.PlayClipAtPoint(Sonidos.Candado(), transform.position, 0.6f);
                Hud.I?.Aviso("Tiene un candado de cuatro números. Alguien pegó una calcomanía de reloj.", 3.5f);
                return;
            }
            if (deDireccion && !Abierta && Directora.I != null && Directora.I.EnSuOficina && !Directora.I.PrestaSuGabinete) { Directora.I.Regañar("directora-gabinete"); return; }
            base.Usar(manos);
            Debug.Log($"[NBP] mueble: {name} {(Abierta ? "abierta" : "cerrada")}");
        }

        protected override AudioClip RuidoAlMoverse => Sonidos.PuertaDeMueble();
        protected override AudioClip RuidoAlCerrar => Sonidos.PuertaDeMueble();
    }
}
