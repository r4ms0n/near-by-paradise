using UnityEngine;

namespace Nbp
{
    /// <summary>
    /// Vida en lo que está quieto: la pieza dice en su nombre cómo se mueve. «meneo_respira_…» se infla y desinfla, «meneo_cola_…» da un
    /// coletazo de vez en cuando, «meneo_cuelga_…» se mece (y más si la maestra pasa junto), «meneo_flama_…» titila.
    /// </summary>
    public class Meneo : MonoBehaviour
    {
        enum Modo { Respira, Cola, Cuelga, Flama }
        Modo modo;
        Quaternion giro;
        Vector3 escala;
        float semilla, empuje, siguiente;
        Renderer dibujo;

        void Awake()
        {
            modo = name.StartsWith("meneo_respira") ? Modo.Respira : name.StartsWith("meneo_cola") ? Modo.Cola : name.StartsWith("meneo_flama") ? Modo.Flama : Modo.Cuelga;
            giro = transform.localRotation;
            escala = transform.localScale;
            semilla = Mathf.Abs(name.GetHashCode() % 991) * 0.13f;
            dibujo = GetComponent<Renderer>();
        }

        void Update()
        {
            if (dibujo != null && !dibujo.isVisible) return;
            float t = Time.time + semilla;
            switch (modo)
            {
                case Modo.Respira:                       // tres segundos por respiro, como un gato dormido
                    float r = Mathf.Sin(t * 2.1f);
                    transform.localScale = Vector3.Scale(escala, new Vector3(1f + r * 0.006f, 1f + r * 0.022f, 1f + r * 0.006f));
                    break;
                case Modo.Cola:
                    float fuerza = Mathf.Clamp01(Mathf.PerlinNoise(t * 0.25f, semilla) * 2.6f - 1.3f);
                    transform.localRotation = giro * Quaternion.Euler(0, Mathf.Sin(t * 5.2f) * 20f * fuerza, 0);
                    break;
                case Modo.Cuelga:
                    var yo = ControladorPrimeraPersona.I;
                    if (yo != null && t > siguiente && Vector3.Distance(yo.transform.position + Vector3.up * 1.3f, transform.position) < 1.1f) { empuje = Mathf.Min(1f, empuje + 0.7f); siguiente = t + 1.2f; }
                    empuje = Mathf.MoveTowards(empuje, 0f, Time.deltaTime * 0.22f);
                    float a = 0.9f + 7f * empuje;
                    transform.localRotation = Quaternion.Euler(Mathf.Sin(t * 1.7f) * a, Mathf.Sin(t * 0.6f) * a * 1.6f, Mathf.Sin(t * 2.1f + 1f) * a * 0.8f) * giro;
                    break;
                default:
                    float f = Mathf.PerlinNoise(t * 7f, 0.3f);
                    transform.localScale = Vector3.Scale(escala, new Vector3(0.85f + f * 0.25f, 0.70f + f * 0.55f, 0.85f + f * 0.25f));
                    transform.localRotation = giro * Quaternion.Euler((f - 0.5f) * 12f, 0, Mathf.Sin(t * 3f) * 5f);
                    break;
            }
        }
    }
}
