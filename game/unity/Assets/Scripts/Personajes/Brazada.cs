using UnityEngine;

namespace Nbp
{
    /// <summary>Lo que hace el cuerpo en el agua (y al calentar, en la orilla).</summary>
    public enum Estilo { Ninguno, Calentar, Parado, Burbujas, Tabla, Crol, Perrito, Estrella, Pide, Agarrado }

    /// <summary>Ángulos de una pose de nado, en grados. x lleva los brazos y los muslos al frente; z los abre hacia su lado.</summary>
    public struct PoseAgua
    {
        public float brazoIzqX, brazoIzqZ, brazoDerX, brazoDerZ, codoIzq, codoDer, musloIzq, musloDer, abre, rodillaIzq, rodillaDer, punta;
        /// Cabeza hacia atrás, cabeza hacia el lado derecho y hombros que ruedan (positivo = sube el hombro derecho).
        public float nuca, voltea, rueda;
    }

    /// <summary>
    /// Las cuentas del nado, sin escena para poder probarlas. El cuerpo se acuesta o se para aparte (Personaje.PonerEnAgua); aquí solo va lo que
    /// hacen brazos, piernas y cabeza. brazos y patada = ciclos que lleva cada cosa.
    /// </summary>
    public static class Brazada
    {
        const float Tau = Mathf.PI * 2f;

        /// Cuánto se acuesta: 0 = parado, positivo = boca abajo, negativo = boca arriba.
        public static float Inclina(Estilo e) => e switch { Estilo.Tabla => 76f, Estilo.Crol => 81f, Estilo.Perrito => 46f, Estilo.Estrella => -84f, Estilo.Parado or Estilo.Burbujas or Estilo.Pide => 6f, Estilo.Agarrado => 34f, _ => 0f };

        /// Metros por segundo de un niño; un adulto va al doble.
        public static float Rapidez(Estilo e) => e switch { Estilo.Tabla => 0.52f, Estilo.Crol => 0.70f, Estilo.Perrito => 0.36f, Estilo.Estrella => 0.05f, _ => 0.30f };

        /// Patadas y brazadas por segundo.
        public static (float brazos, float patada) Ritmo(Estilo e) => e switch
        {
            Estilo.Tabla => (0.2f, 2.3f), Estilo.Crol => (0.62f, 1.86f), Estilo.Perrito => (1.15f, 1.25f), Estilo.Estrella => (0.16f, 0.16f), Estilo.Calentar => (0.55f, 0.55f), Estilo.Pide => (1.3f, 1.2f), Estilo.Agarrado => (0.2f, 1.2f), _ => (0.42f, 0.62f),
        };

        public static PoseAgua Pose(Estilo e, float brazos, float patada, float hunde = 0f)
        {
            var p = new PoseAgua();
            float b = brazos * Tau, k = patada * Tau, sb = Mathf.Sin(b), sk = Mathf.Sin(k);
            switch (e)
            {
                case Estilo.Calentar:                                        // molinos con los dos brazos, primero juntos y luego alternados
                    float vuelta = brazos * 360f;
                    bool alterna = Mathf.Repeat(brazos, 8f) > 4f;
                    p.brazoIzqX = vuelta; p.brazoDerX = alterna ? vuelta + 180f : vuelta;
                    p.brazoIzqZ = p.brazoDerZ = 8f;
                    p.codoIzq = p.codoDer = 4f;
                    p.rueda = alterna ? 9f * sb : 0f;
                    p.musloIzq = p.musloDer = 4f; p.rodillaIzq = p.rodillaDer = 8f;
                    p.nuca = 4f;
                    break;
                case Estilo.Parado:
                case Estilo.Burbujas:                                        // manos remando sobre el agua, piernas que pisan flojo
                    float junta = e == Estilo.Burbujas ? hunde : 0f;
                    p.brazoIzqX = Mathf.Lerp(50f + 7f * sb, 84f, junta); p.brazoDerX = Mathf.Lerp(50f - 7f * sb, 84f, junta);
                    p.brazoIzqZ = p.brazoDerZ = Mathf.Lerp(34f + 11f * Mathf.Cos(b * 1.5f), 10f, junta);
                    p.codoIzq = p.codoDer = Mathf.Lerp(30f, 10f, junta);
                    p.musloIzq = 13f + 9f * sk; p.musloDer = 13f - 9f * sk;
                    p.rodillaIzq = 26f + 9f * sk; p.rodillaDer = 26f - 9f * sk;
                    p.punta = -12f; p.abre = 5f;
                    p.nuca = Mathf.Lerp(8f, -46f, junta);
                    break;
                case Estilo.Tabla:                                           // brazos estirados sobre la tabla, la cara de fuera y a patalear
                    p.brazoIzqX = p.brazoDerX = 158f;
                    p.brazoIzqZ = p.brazoDerZ = -3f;
                    p.codoIzq = p.codoDer = 9f;
                    Patalea(ref p, k, 15f, 17f);
                    p.nuca = 54f + 2f * sb;
                    p.rueda = 3f * sk;
                    break;
                case Estilo.Crol:
                    // un brazo jala por debajo mientras el otro regresa por arriba; la cara sale a respirar cada dos brazadas
                    p.brazoDerX = 176f - brazos * 360f; p.brazoIzqX = p.brazoDerX - 180f;
                    float regresaDer = Mathf.Max(0f, -Mathf.Sin(b)), regresaIzq = Mathf.Max(0f, Mathf.Sin(b));
                    p.brazoDerZ = 5f + 21f * regresaDer; p.brazoIzqZ = 5f + 21f * regresaIzq;
                    p.codoDer = 7f + 20f * regresaIzq; p.codoIzq = 7f + 20f * regresaDer;       // al jalar se dobla
                    p.rueda = 27f * (regresaDer - regresaIzq);
                    Patalea(ref p, k, 13f, 15f);
                    float respira = Mathf.Repeat(brazos, 2f) < 1f ? regresaDer : 0f;
                    p.nuca = Mathf.Lerp(16f, 6f, respira); p.voltea = 72f * Mathf.SmoothStep(0f, 1f, respira);
                    break;
                case Estilo.Perrito:                                         // manotea por debajo, pedalea y no suelta la barbilla del aire
                    p.brazoIzqX = 74f + 32f * sb; p.brazoDerX = 74f - 32f * sb;
                    p.brazoIzqZ = p.brazoDerZ = 9f;
                    p.codoIzq = 48f + 26f * Mathf.Cos(b); p.codoDer = 48f - 26f * Mathf.Cos(b);
                    p.musloIzq = 26f + 25f * sk; p.musloDer = 26f - 25f * sk;
                    p.rodillaIzq = 50f + 24f * Mathf.Cos(k); p.rodillaDer = 50f - 24f * Mathf.Cos(k);
                    p.punta = -30f; p.abre = 6f;
                    p.nuca = 40f;
                    p.rueda = 6f * sb;
                    break;
                case Estilo.Pide:                                            // un brazo arriba, para que lo vean; con el otro se sostiene
                    p.brazoDerX = 168f; p.brazoDerZ = 8f + 24f * sb; p.codoDer = 12f + 8f * Mathf.Cos(b);
                    p.brazoIzqX = 52f + 14f * sb; p.brazoIzqZ = 46f; p.codoIzq = 26f;
                    p.musloIzq = 22f + 18f * sk; p.musloDer = 22f - 18f * sk; p.rodillaIzq = 40f + 16f * sk; p.rodillaDer = 40f - 16f * sk;
                    p.punta = -18f; p.abre = 7f; p.nuca = 22f;
                    break;
                case Estilo.Agarrado:                                        // abrazado al aro, pataleando tranquilo
                    p.brazoIzqX = p.brazoDerX = 104f; p.brazoIzqZ = p.brazoDerZ = 14f; p.codoIzq = p.codoDer = 34f;
                    Patalea(ref p, k, 14f, 15f);
                    p.nuca = 26f;
                    break;
                case Estilo.Estrella:
                    p.brazoIzqZ = p.brazoDerZ = 82f + 5f * sb;
                    p.codoIzq = p.codoDer = 5f;
                    p.musloIzq = p.musloDer = 3f + 2f * sk; p.abre = 19f + 2f * sb;
                    p.rodillaIzq = p.rodillaDer = 6f;
                    p.punta = -32f; p.nuca = 7f;
                    break;
            }
            return p;
        }

        /// Patada de crol: nace en la cadera, la rodilla la sigue con retraso y nunca se dobla al revés.
        static void Patalea(ref PoseAgua p, float k, float muslo, float rodilla)
        {
            p.musloIzq = 3f + muslo * Mathf.Sin(k); p.musloDer = 3f - muslo * Mathf.Sin(k);
            p.rodillaIzq = 5f + rodilla * (1f + Mathf.Sin(k - 1.1f)) * 0.5f * 1.4f; p.rodillaDer = 5f + rodilla * (1f - Mathf.Sin(k - 1.1f)) * 0.5f * 1.4f;
            p.punta = -46f; p.abre = 2f;
        }
    }
}
