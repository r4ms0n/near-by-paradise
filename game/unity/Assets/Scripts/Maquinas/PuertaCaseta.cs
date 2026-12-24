using UnityEngine;

namespace Nbp
{
    /// <summary>El cuarto de máquinas: abre con el rango de Mid o con la llave que cuelga en dirección.</summary>
    public class PuertaCaseta : Puerta
    {
        /// Trae la llave que tomó del llavero. Es de un solo día: en la mañana la directora la echa de menos y la recoge.
        public static int LlaveDelDia { get; set; }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void Olvidar() => LlaveDelDia = 0;

        public static bool TraeLlave => CicloDiaNoche.I != null && LlaveDelDia == CicloDiaNoche.I.Reloj.Dia;
        public static bool Puede => TraeLlave || VidaMaestra.I == null || Rangos.Abre(VidaMaestra.I.Expediente.Rango, Permiso.Caseta);

        public override void Usar(Manos manos)
        {
            if (Abierta || Puede) { base.Usar(manos); return; }
            AudioSource.PlayClipAtPoint(Sonidos.Palanca(), transform.position, 0.5f);
            Hud.I?.Aviso("Está cerrada. La llave es para maestras Mid… o cuelga en dirección.", 4f);
        }
    }
}
