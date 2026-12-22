using UnityEngine;

namespace Nbp
{
    public enum RespuestaRuido { Ignorar, Voltear, IrAlBano }

    /// <summary>Qué hace Ivette cuando oye algo: solo va al baño si el ruido viene de ahí. Sin sospecha, no se mueve del mostrador.</summary>
    public static class Sospecha
    {
        /// El baño mide unos 2 m por lado; con esto entra completo sin alcanzar el resto de la sala.
        public const float RadioBano = 2.6f;
        /// Más lejos que esto ya es otro edificio: no es asunto suyo.
        public const float AlcanceSala = 14f;

        public static RespuestaRuido AlOir(Vector3 ruido, Vector3 bano, Vector3 ivette)
        {
            if (Plano(ruido, bano) <= RadioBano) return RespuestaRuido.IrAlBano;
            return Plano(ruido, ivette) <= AlcanceSala ? RespuestaRuido.Voltear : RespuestaRuido.Ignorar;
        }

        /// Segundos dentro del baño a partir de los que ya se le hace raro.
        public const float TardanzaRara = 12f;

        /// Al salir del baño: solo va a ver si tardaste mucho y de verdad dejaste algo (así no se levanta por nada).
        public static bool PorTardanza(float segundosAdentro, bool dejoAlgo) => dejoAlgo && segundosAdentro >= TardanzaRara;

        static float Plano(Vector3 a, Vector3 b) => Vector2.Distance(new Vector2(a.x, a.z), new Vector2(b.x, b.z));
    }
}
