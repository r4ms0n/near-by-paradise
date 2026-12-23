using UnityEngine;

namespace Nbp
{
    /// <summary>El aire de la maestra bajo el agua (sin escena, para probarlo): se acaba buceando y vuelve en la superficie.</summary>
    public class Aire
    {
        public const float Dura = 34f, Vuelve = 3f, Poco = 0.28f;
        public float Queda { get; private set; } = 1f;
        /// Se le acabó: hasta que no saque la cabeza, solo puede subir.
        public bool SinAire { get; private set; }

        public void Avanzar(float dt, bool sumergida)
        {
            Queda = Mathf.Clamp01(Queda + (sumergida ? -dt / Dura : dt / Vuelve));
            if (Queda <= 0f) SinAire = true;
            else if (!sumergida) SinAire = false;
        }

        /// Qué tan apagado se oye según lo hondo (Hz), y qué tan oscura se pone el agua (0 a 1).
        public static float Oido(float metros) => Mathf.Lerp(650f, 240f, Mathf.Clamp01(metros / 14f));
        public static float Penumbra(float metros) => Mathf.Clamp01((metros - 2f) / 12f);
    }
}
