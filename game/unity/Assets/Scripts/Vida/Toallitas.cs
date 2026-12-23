using UnityEngine;

namespace Nbp
{
    /// <summary>
    /// El bote de toallitas húmedas del casillero 4: una vez al día se lleva unas cuantas en la bolsa. Con ellas se limpia las manos donde sea,
    /// sin buscar un lavabo.
    /// </summary>
    public class Toallitas : Interactuable
    {
        public const int PorDia = 4, Tope = 8;

        static int Hoy => CicloDiaNoche.I != null ? CicloDiaNoche.I.Reloj.Dia : 1;
        static Expediente E => VidaMaestra.I != null ? VidaMaestra.I.Expediente : null;

        public override string Accion => "Tomar toallitas húmedas";
        public override Gesto Gesto => Gesto.Tomar;

        public override void Usar(Manos manos)
        {
            var m = VidaMaestra.I.Mandado;
            if (E.diaToallitas >= Hoy) { Hud.I?.Aviso("Ya tomaste las de hoy. Son para todas."); return; }
            E.diaToallitas = Hoy;
            m.toallitas = Mathf.Min(Tope, m.toallitas + PorDia);
            Hud.I?.Aviso($"A la bolsa: traes {m.toallitas} toallitas. Sirven para limpiarte las manos donde sea.", 4f);
            Debug.Log($"[NBP] toallitas: trae {m.toallitas}");
        }

        /// Trae, y le hacen falta.
        public static bool Sirven => VidaMaestra.I != null && VidaMaestra.I.Mandado.toallitas > 0 && ManosSucias.Hay && !ManosSucias.I.LavandoSe;
        public static string Texto => $"Limpiarte las manos ({VidaMaestra.I.Mandado.toallitas})";

        public static void Limpiarse()
        {
            if (!Sirven) return;
            VidaMaestra.I.Mandado.toallitas--;
            ManoMaestra.I?.Hacer(Gesto.Frotar, Manos.I.PuntoCarga);
            ManosSucias.I.Lavar();
        }
    }
}
