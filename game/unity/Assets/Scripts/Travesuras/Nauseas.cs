using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace Nbp
{
    /// <summary>El vómito (sin escena, para probarlo): a quién le gana el asco y qué tanto se contagia.</summary>
    public static class Asco
    {
        /// Lo café gana más que lo amarillo, y haberlo probado, más que haberlo visto.
        public static float LeGana(EstadoPapel que, bool loProbo) => (que == EstadoPapel.Popo ? 0.45f : 0.20f) + (loProbo ? 0.30f : 0f);
        /// Cada quien aguanta un poco más que la anterior: la cadena se acaba sola.
        public static float Contagio(int van) => Mathf.Max(0f, 0.85f - 0.12f * van);
        public const float Alcance = 7f;
        public const int Puntos = 5, Medalla = 4;
        /// Segundos entre una y otra, y los que tiene quien juega para voltearse.
        public const float Espera = 2.1f, Aguanta = 1.9f;
    }

    /// <summary>
    /// Vómito individual y en cadena: si a una le gana el asco, la que la ve también, y así hasta vaciar el cuarto. Solo adultas y nunca con niños
    /// cerca. Ella se voltea y se tapa la boca; no se ve salir nada: se oye y queda el charco. A quien juega le toca si no se voltea a tiempo.
    /// </summary>
    public class Nauseas : MonoBehaviour
    {
        public static Nauseas I { get; private set; }
        readonly System.Random azar = new(System.Environment.TickCount + 131);
        /// Para las pruebas: a todas les gana.
        public static bool Seguro { get; set; }
        public bool Activa { get; private set; }
        /// Para que no sea a cada rato.
        const float Descanso = 45f;
        float calma;
        public int Ultima { get; private set; }
        public int PropiasVeces { get; private set; }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void Olvidar() => Seguro = false;

        void Awake() => I = this;

        static bool HayNinos(Vector3 donde) => Nino.Cerca(donde, Ocupacion.LejosDeUnNino) || Ocupacion.HayNinos(Ocupacion.Ahora(GestorZonas.I.SalaEn(donde)?.id));

        /// Se topó con algo asqueroso: a lo mejor le gana.
        public void Quiza(Personaje quien, EstadoPapel que, bool loProbo)
        {
            if (Activa || !Seguro && Time.time < calma || quien == null || !quien.PuedeNotar || !quien.SeOye || que == EstadoPapel.Limpio || HayNinos(quien.transform.position)) return;
            if (!Seguro && azar.NextDouble() >= Asco.LeGana(que, loProbo)) return;
            StartCoroutine(Cadena(quien));
        }

        IEnumerator Cadena(Personaje primera)
        {
            Activa = true;
            var ya = new HashSet<Personaje>();
            var quien = primera;
            yield return new WaitForSeconds(2.4f);                       // primero dice lo suyo
            while (quien != null && quien.PuedeNotar && !HayNinos(quien.transform.position))
            {
                ya.Add(quien);
                quien.Vomitar();
                Debug.Log($"[NBP] vómito {ya.Count}: {quien.name} · {CicloDiaNoche.I.Reloj.Texto}");
                if (ya.Count == 1) StartCoroutine(QuienJuega(quien));
                yield return new WaitForSeconds(Asco.Espera);
                var donde = quien.transform.position;
                var sala = GestorZonas.I.SalaEn(donde);
                var sigue = FindObjectsByType<Personaje>().Where(p => p is not Nino and not CuerpoMaestra && !ya.Contains(p) && p.PuedeNotar && GestorZonas.I.SalaEn(p.transform.position) == sala && Vector3.Distance(p.transform.position, donde) < Asco.Alcance)
                    .OrderBy(p => Vector3.Distance(p.transform.position, donde)).FirstOrDefault();
                quien = sigue != null && (Seguro || azar.NextDouble() < Asco.Contagio(ya.Count)) ? sigue : null;
            }
            Ultima = ya.Count;
            Activa = false;
            calma = Time.time + Descanso;
            var e = VidaMaestra.I.Expediente;
            if (ya.Count > 1)
            {
                e.cochina += ya.Count * Asco.Puntos;
                VidaMaestra.I.Avisar($"Vómito en cadena: cayeron {ya.Count}. +{ya.Count * Asco.Puntos} de cochina.");
            }
            if (ya.Count >= Asco.Medalla) e.CadenaCompleta();
            Debug.Log($"[NBP] vómito: cadena de {ya.Count}");
        }

        static bool LaMira(Personaje p)
        {
            var cam = ControladorPrimeraPersona.I.camara;
            var hacia = p.transform.position + Vector3.up - cam.position;
            return hacia.magnitude < Asco.Alcance && Vector3.Angle(cam.forward, hacia) < 42f && GestorZonas.I.SalaEn(p.transform.position) == GestorZonas.I.SalaActual;
        }

        /// A quien juega también se le revuelve: si no se voltea, le toca.
        IEnumerator QuienJuega(Personaje quien)
        {
            if (!LaMira(quien)) yield break;
            Hud.I?.Aviso("Se te revolvió el estómago… ¡Voltéate, no la veas!", 2f);
            yield return new WaitForSeconds(Asco.Aguanta);
            if (quien == null || !LaMira(quien)) { Hud.I?.Aviso("Te volteaste a tiempo. Respira hondo.", 2.2f); yield break; }
            Vomitar();
        }

        /// Le gana a quien juega: la cámara voltea, se oye, y queda el charco.
        public void Vomitar()
        {
            if (Disimulo.I.Activo || Ocupacion.HayNinosAqui || Nado.I != null && Nado.I.EnAgua) return;
            var yo = ControladorPrimeraPersona.I.transform;
            var donde = yo.position + yo.forward * 0.7f;
            Disimulo.I.Hacer(Escena.Vomito, () =>
            {
                PropiasVeces++;
                VidaMaestra.I.Digestion.Devolver();
                Vomitada.Crear(donde);
                Hud.I?.Aviso("Te ganó. Al menos ya no te duele la panza.", 3.5f);
                Debug.Log($"[NBP] vómito: le tocó a quien juega · comida {VidaMaestra.I.Digestion.comida:F0} · riesgo {VidaMaestra.I.Digestion.riesgo:F0}");
            });
        }
    }
}
