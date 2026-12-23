using UnityEngine;

namespace Nbp
{
    /// <summary>El aire para correr: alcanza para nueve segundos y se recupera en siete. Si se lo acaba, tiene que recobrar una tercera parte.</summary>
    public class Aliento
    {
        public const float Dura = 9f, Recupera = 7f, Minimo = 0.35f;
        public float Queda { get; private set; } = 1f;
        public bool Agotada { get; private set; }

        /// Devuelve si de verdad corre.
        public bool Avanzar(float dt, bool quiere)
        {
            if (quiere && !Agotada)
            {
                Queda = Mathf.Max(0f, Queda - dt / Dura);
                if (Queda <= 0f) Agotada = true;
                return true;
            }
            Queda = Mathf.Min(1f, Queda + dt / Recupera);
            if (Agotada && Queda >= Minimo) Agotada = false;
            return false;
        }
    }
}
