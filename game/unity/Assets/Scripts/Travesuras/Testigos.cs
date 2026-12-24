using UnityEngine;

namespace Nbp
{
    public enum TipoTravesura { Otra, Agua, Papel, Necesidad, Pedo }

    /// <summary>Una travesura en un punto del mundo: qué tanto ruido hace y qué tan fácil es verla.</summary>
    public struct EventoTravesura
    {
        public string nombre;
        public Vector3 posicion;
        /// 0 = silenciosa, 1 = escandalosa (agua corriendo ≈ 0.6).
        public float ruido;
        /// 0 = no se nota, 1 = imposible de no ver.
        public float visibilidad;
        public TipoTravesura tipo;
        /// Da asco (papel manchado, inodoro tapado).
        public bool sucio;
    }

    /// <summary>Lo que un personaje puede notar: sus ojos, hacia dónde mira y qué tan lejos ve y oye.</summary>
    public struct Observador
    {
        public Vector3 ojos;
        public Vector3 frente;
        public float campoVisionGrados;
        public float alcanceVista;
        public float alcanceOido;
    }

    public enum Deteccion { Nada, Oido, Visto }

    /// <summary>
    /// Reglas de los testigos (sin depender de la escena, para poder probarlas).
    /// Las travesuras solo tienen consecuencia si alguien se da cuenta, y eso es aleatorio:
    /// la probabilidad sube con la cercanía, si te están mirando y con el ruido; baja con paredes.
    /// </summary>
    public static class Testigos
    {
        /// Al oír a través de una pared o puerta cerrada se oye menos.
        public const float FactorPared = 0.45f;

        public static float ProbabilidadVista(in Observador o, in EventoTravesura e, bool hayLineaDeVista)
        {
            if (!hayLineaDeVista) return 0f;
            var hacia = e.posicion - o.ojos;
            float d = hacia.magnitude;
            if (d > o.alcanceVista) return 0f;
            if (d > 0.01f && Vector3.Angle(o.frente, hacia) > o.campoVisionGrados / 2f) return 0f;
            // muy cerca casi seguro; en el límite de la vista, un tercio
            return Mathf.Clamp01(e.visibilidad * Mathf.Lerp(0.95f, 0.33f, d / o.alcanceVista));
        }

        public static float ProbabilidadOido(in Observador o, in EventoTravesura e, bool hayLineaDeVista)
        {
            float d = Vector3.Distance(o.ojos, e.posicion);
            if (d > o.alcanceOido) return 0f;
            float p = e.ruido * (1f - d / o.alcanceOido);
            return Mathf.Clamp01(hayLineaDeVista ? p : p * FactorPared);
        }

        /// <param name="azar">Número aleatorio con semilla: en el juego cambia, en las pruebas es fijo.</param>
        /// <param name="sensibilidad">Ajuste de dirección: 0 = nadie se da cuenta, 1 = normal, 2 = muy atentos.</param>
        public static Deteccion Evaluar(in Observador o, in EventoTravesura e, bool hayLineaDeVista, System.Random azar, float sensibilidad = 1f)
        {
            float pv = Mathf.Clamp01(ProbabilidadVista(o, e, hayLineaDeVista) * sensibilidad);
            if (azar.NextDouble() < pv) return Deteccion.Visto;
            float po = Mathf.Clamp01(ProbabilidadOido(o, e, hayLineaDeVista) * sensibilidad);
            if (azar.NextDouble() < po) return Deteccion.Oido;
            return Deteccion.Nada;
        }
    }
}
