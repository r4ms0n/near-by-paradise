using UnityEngine;

namespace Nbp
{
    /// <summary>La manera de caminar y de estar parada de cada quien. 1 = como cualquiera.</summary>
    public class Andares
    {
        /// Largo del paso, cuánto mueve los brazos, cuánto levanta los pies y qué tan rápido va respecto a lo normal.
        public float zancada = 1f, braceo = 1f, levanta = 1f, prisa = 1f;
        /// Grados: codo doblado, giro de los hombros, tronco hacia adelante, barbilla arriba y cuánto voltea a los lados al caminar.
        public float codo = 6f, hombros = 5f, inclina = 2f, barbilla = 0f, mira = 6f;
        /// Metros que el cuerpo se carga hacia el pie que pisa.
        public float peso = 0.014f;
        /// Qué tan inquieta está cuando no camina.
        public float inquieta = 1f;
        /// Lo que hace parada, de vez en cuando. Por lo demás, los brazos van sueltos.
        public Ademan[] ademanes = { Ademan.Reloj };
    }

    /// <summary>Lo que hace con las manos cuando está parada.</summary>
    public enum Ademan { Ninguno, Cintura, Reloj, Pelo, ManosJuntas, Hablar }

    /// <summary>
    /// Las cuentas de la caminata, sin escena para poder probarlas. La fase avanza con lo que de veras se movió el cuerpo, así los pies no patinan.
    /// En la fase, π/2 es cuando el pie toca adelante; despega un poco después de 3π/2.
    /// </summary>
    public static class Marcha
    {
        /// Cuánto abre las piernas (grados) a esa velocidad. corre: 0 camina, 1 corre; depende del largo de la pierna: un niño corre antes.
        public static float Apertura(float velocidad, float pierna, float zancada, out float corre)
        {
            float relativa = velocidad / Mathf.Sqrt(9.8f * Mathf.Max(0.1f, pierna));
            corre = Mathf.InverseLerp(0.70f, 1.0f, relativa);
            float camina = Mathf.Lerp(10f, 25f, Mathf.InverseLerp(0.06f, 0.60f, relativa)) * zancada;
            return Mathf.Min(44f, Mathf.Lerp(camina, 38f, corre));
        }

        /// Qué parte del ciclo pisa cada pie: caminando, un poco más de la mitad (los dos se alcanzan a encimar); corriendo, menos.
        static float Pisa(float corre) => Mathf.Lerp(0.56f, 0.36f, corre);

        /// Hasta dónde llega el pie adelante y atrás de la cadera, en largos de pierna. Al correr cae casi debajo del cuerpo.
        static (float adelante, float atras) Alcance(float apertura, float corre) =>
            (Mathf.Sin(apertura * Mathf.Lerp(1.02f, 0.62f, corre) * Mathf.Deg2Rad), -Mathf.Sin(apertura * Mathf.Lerp(0.98f, 0.90f, corre) * Mathf.Deg2Rad));

        /// Metros que avanza en un ciclo (dos pasos): lo que el pie recorre pisando, entre el tiempo que pisa.
        public static float Ciclo(float apertura, float pierna, float corre)
        {
            var (f, a) = Alcance(apertura, corre);
            return Mathf.Max(0.12f, pierna * (f - a) / Pisa(corre));
        }

        /// De 0 a 1 en el ciclo de ese pie; en 0 toca el piso.
        static float Momento(float fase) => Mathf.Repeat((fase - Mathf.PI * 0.5f) / (Mathf.PI * 2f), 1f);

        /// Altura de la cadera, en largos de pierna: baja cuando los dos pies están en el piso y sube al pasar sobre uno. Una sola curva, sin saltos.
        public static float Cadera(float fase, float apertura, float corre)
        {
            float u = Momento(fase), d = Pisa(corre), f = Alcance(apertura, corre).adelante;
            float camina = Mathf.Lerp(Mathf.Sqrt(1f - f * f), 0.996f, 0.5f - 0.5f * Mathf.Cos(4f * Mathf.PI * (u - (d - 0.5f) * 0.5f)));
            float corriendo = 0.905f - 0.022f * Mathf.Cos(4f * Mathf.PI * (u - d * 0.5f));
            return Mathf.Lerp(camina, corriendo, corre);
        }

        /// Por dónde va el tobillo respecto a la cadera (adelante) y al piso (alto), en largos de pierna, y la inclinación de la suela
        /// (positivo = punta arriba). Llega al piso casi sin velocidad: así la pisada se posa y no azota.
        public static (float adelante, float alto, float suela) Pie(float fase, float apertura, float corre, float levanta)
        {
            float u = Momento(fase), d = Pisa(corre), punta = -Mathf.Lerp(26f, 38f, corre), llano = d * 0.52f, despega = d + 0.05f;
            float suela = u < 0.16f ? Mathf.SmoothStep(6f, 0f, u / 0.16f)
                : u < llano ? 0f
                : u < despega ? Mathf.SmoothStep(0f, punta, (u - llano) / (despega - llano))
                : u < 0.84f ? Mathf.SmoothStep(punta, 4f, (u - despega) / (0.84f - despega))
                : Mathf.SmoothStep(4f, 6f, (u - 0.84f) / 0.16f);
            suela *= Mathf.Lerp(0.35f, 1f, levanta) * Mathf.Min(1f, apertura / 14f);
            var (f, a) = Alcance(apertura, corre);
            float x, alto = 0f;
            if (u < d) x = Mathf.Lerp(f, a, u / d);                                         // pisando va parejo hacia atrás, igual que el piso
            else
            {
                float s = (u - d) / (1f - d), m = (a - f) / d * (1f - d), s2 = s * s, s3 = s2 * s;
                x = (2f * s3 - 3f * s2 + 1f) * a + (s3 - 2f * s2 + s) * m + (3f * s2 - 2f * s3) * f + (s3 - s2) * m;
                float arco = Mathf.Sin(Mathf.PI * Mathf.Pow(s, 0.92f));
                alto = arco * arco * Mathf.Lerp(0.085f, 0.27f, corre) * Mathf.Min(1f, apertura / 18f) * levanta;
            }
            // apoyado en la punta o en el talón, el tobillo sube
            alto += Mathf.Sin(Mathf.Max(0f, -suela) * Mathf.Deg2Rad) * 0.17f + Mathf.Sin(Mathf.Max(0f, suela) * Mathf.Deg2Rad) * 0.05f;
            return (x, alto, suela);
        }

        /// Muslo y rodilla para que el tobillo llegue a su lugar con la cadera a su altura (grados), y la inclinación de la suela.
        public static (float muslo, float rodilla, float pie) Pierna(float fase, float apertura, float corre, float levanta)
        {
            var (x, alto, suela) = Pie(fase, apertura, corre, levanta);
            float baja = Cadera(fase, apertura, corre) - alto, estira = Mathf.Sqrt(x * x + baja * baja);
            if (estira > 0.98f) estira = 0.98f + 0.018f * (1f - Mathf.Exp(-(estira - 0.98f) / 0.018f));      // casi estirada, la rodilla cede: nunca truena
            float rodilla = 2f * Mathf.Acos(estira) * Mathf.Rad2Deg;
            return (Mathf.Atan2(x, baja) * Mathf.Rad2Deg + rodilla * 0.5f, rodilla, suela);
        }

        /// Velocidad con la que conviene ir: arranca poco a poco, frena al llegar y se detiene un poco para dar la vuelta.
        public static float Velocidad(float ahora, float meta, float falta, float desvio, float dt)
        {
            float vuelta = Mathf.Lerp(1f, 0.30f, Mathf.InverseLerp(25f, 110f, desvio));
            float frena = Mathf.Sqrt(2f * 2.4f * Mathf.Max(0f, falta)) + 0.22f;
            return Mathf.MoveTowards(ahora, Mathf.Min(meta * vuelta, frena), dt * 4.5f);
        }
    }
}
