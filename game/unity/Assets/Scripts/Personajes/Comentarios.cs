using System.Collections.Generic;
using UnityEngine;

namespace Nbp
{
    /// <summary>
    /// Lo que dice la gente de lo que hace la maestra a cada rato: que corra adentro, que llegue escurriendo, que les apague la luz. Habla quien
    /// esté más cerca y pueda verla, y cada cosa se dice una sola vez en un buen rato.
    /// </summary>
    public class Comentarios : MonoBehaviour
    {
        static Comentarios I;
        const float Calla = 45f;
        static readonly Dictionary<string, float> dicho = new();
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void Olvidar() => dicho.Clear();

        float revisar, corriendo;
        void Awake() => I = this;

        /// «ivette-corre», «juana-luz»… Si nadie de los que están tiene algo que decir, no pasa nada.
        public static bool Decir(string que, Vector3 donde, float radio)
        {
            if (I == null || dicho.TryGetValue(que, out float t) && Time.time < t) return false;
            Personaje cual = null;
            float cerca = radio;
            foreach (var p in FindObjectsByType<Personaje>())
            {
                if (!p.PuedeNotar || !p.Tiene(que)) continue;
                float d = Vector3.Distance(p.transform.position, donde);
                if (d < cerca && GestorZonas.I.SalaEn(p.transform.position) == GestorZonas.I.SalaEn(donde)) { cerca = d; cual = p; }
            }
            if (cual == null) return false;
            dicho[que] = Time.time + Calla;
            cual.Comentar(que, donde);
            return true;
        }

        void Update()
        {
            var m = ControladorPrimeraPersona.I;
            if (m == null) return;
            corriendo = m.Corriendo ? corriendo + Time.deltaTime : 0f;
            if ((revisar -= Time.deltaTime) > 0f) return;
            revisar = 0.5f;
            bool adentro = GestorZonas.I != null && GestorZonas.I.EnInterior;
            if (adentro && corriendo > 0.8f) Decir("corre", m.transform.position, 8f);
            if (adentro && Huellas.I != null && Huellas.I.Mojada && GestorZonas.I.ZonaActual is not ("alberca" or "banos")) Decir("mojada", m.transform.position, 6f);
        }
    }
}
