using UnityEngine;

namespace Nbp
{
    /// <summary>La puerta de la tienda: de noche y en domingo está con llave. Por dentro siempre abre, para que nadie se quede encerrada.</summary>
    public class PuertaTienda : Puerta
    {
        public override void Usar(Manos manos)
        {
            bool adentro = GestorZonas.I.SalaActual?.id == "tienda";
            if (Abierta || adentro || Teofila.AbiertoAhora) { base.Usar(manos); return; }
            AudioSource.PlayClipAtPoint(Sonidos.Palanca(), transform.position, 0.5f);
            Hud.I?.Aviso("Está cerrado. Doña Teófila abre a las 7, de lunes a sábado.", 4f);
        }
    }
}
