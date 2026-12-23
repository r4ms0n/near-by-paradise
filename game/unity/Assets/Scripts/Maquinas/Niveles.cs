using System;
using UnityEngine;

namespace Nbp
{
    /// <summary>
    /// Cuánta agua tienen la alberca semiolímpica y el pozo (sin escena, para probarlo). La alberca se vacía con la alarma y se llena con su botón
    /// en el cuarto de máquinas. El pozo lo mueve la válvula P-2: abierta baja, cerrada se vuelve a llenar, y cada cosa le toma toda una noche.
    /// </summary>
    [Serializable]
    public class Niveles
    {
        /// Horas del juego que tarda cada cosa.
        public const float LlenarAlberca = 0.5f, MoverPozo = 10f;
        /// Lo que saca del tinaco de la alberca llenar todo el pozo, en por ciento.
        public const float GastaPozo = 80f;
        /// Con menos que esto no se nada ni se echan clavados.
        public const float ParaNadar = 0.95f;

        /// De 0 (seca) a 1 (llena).
        public float alberca = 1f, pozo = 1f;
        public bool llenando, p2Abierta;

        public bool SePuedeNadar => alberca >= ParaNadar;

        /// La alarma: se va por el desagüe del fondo. cuanto = parte de la alberca.
        public void Vaciar(float cuanto)
        {
            llenando = false;
            alberca = Mathf.Max(0f, alberca - cuanto);
        }

        /// El botón verde. false = ya estaba llena.
        public bool Llenar()
        {
            if (alberca >= 0.999f) return false;
            llenando = true;
            return true;
        }

        public void Avanzar(float horas, bool corriente, Tinacos t)
        {
            if (horas <= 0f) return;
            if (llenando && corriente)
            {
                alberca = Mathf.Min(1f, alberca + horas / LlenarAlberca);
                if (alberca >= 1f) llenando = false;
            }
            if (p2Abierta) pozo = Mathf.Max(0f, pozo - horas / MoverPozo);
            else if (pozo < 1f && t.Hay(Tinacos.Alberca))
            {
                float sube = Mathf.Min(1f - pozo, horas / MoverPozo);
                pozo += sube;
                t.Gastar(Tinacos.Alberca, sube * GastaPozo);
            }
        }
    }
}
