using System.Collections.Generic;
using UnityEngine;

namespace Nbp
{
    /// <summary>
    /// Forma del papel de baño: por dónde pasa la tira que sale del rollo, cuelga y se riega por el piso, y cómo queda
    /// hecho bola un pedazo cortado. Solo cálculo (sin escena), para poder probarlo.
    /// </summary>
    public static class CintaPapel
    {
        public const float Ancho = 0.10f;
        const float Paso = 0.03f;

        public readonly struct Punto
        {
            public readonly Vector3 p, ancho;
            public Punto(Vector3 p, Vector3 ancho) { this.p = p; this.ancho = ancho; }
        }

        /// Tira continua: sale de `inicio`, baja hasta `piso` y sigue por el suelo haciendo eses hacia `direccion`.
        /// Al llegar a `alcance` metros ya no avanza: se amontona en espiral.
        public static List<Punto> Tira(float largo, Vector3 inicio, float piso, Vector3 eje, Vector3 afuera, Vector3 direccion, float alcance)
        {
            var r = new List<Punto> { new(inicio, eje) };
            var p = inicio;
            var ancho = eje;
            float a0 = Mathf.Atan2(afuera.x, afuera.z), a1 = Mathf.Atan2(direccion.x, direccion.z);
            float v = 0, vuelta = 0, hecho = 0;
            const float curva = 0.07f;                       // a esta altura empieza a doblarse para acostarse
            while (hecho < largo - 1e-4f)
            {
                float ds = Mathf.Min(Paso, largo - hecho);
                hecho += ds;
                float alto = p.y - piso;
                Vector3 t;
                if (alto > curva) t = (Vector3.down + afuera * 0.05f).normalized;
                else
                {
                    float avance = Vector3.Dot(p - inicio, direccion);
                    if (avance > alcance) vuelta += ds / 0.12f;
                    float ang = Mathf.LerpAngle(a0 * Mathf.Rad2Deg, a1 * Mathf.Rad2Deg, Mathf.SmoothStep(0, 1, v / 0.45f)) * Mathf.Deg2Rad
                        + 1.5f * Mathf.Sin(v * 5.2f) * Mathf.Clamp01(v / 0.3f) + vuelta;
                    t = new Vector3(Mathf.Sin(ang), 0, Mathf.Cos(ang));
                    // cerca del piso todavía baja; ya acostado va casi al ras, con dobleces que lo levantan un poco
                    float meta = piso + 0.004f + 0.012f * Mathf.Abs(Mathf.Sin(v * 9f)) * Mathf.Clamp01(v / 0.2f) + v * 0.0012f;
                    t = (t + Vector3.up * Mathf.Clamp((meta - p.y) / ds, -2.5f, 0.6f)).normalized;
                    v += ds;
                }
                p += t * ds;
                ancho = (ancho - t * Vector3.Dot(ancho, t)).normalized;
                r.Add(new Punto(p, ancho));
            }
            return r;
        }

        /// Qué tan grande queda un pedazo hecho bola, según cuánto papel tiene.
        public static float RadioMonton(float largo) => Mathf.Min(0.055f + 0.034f * Mathf.Sqrt(Mathf.Max(0, largo)), 0.17f);

        /// Pedazo cortado: la misma tira hecha bola, más ancha que alta. La misma semilla da siempre la misma forma.
        public static List<Punto> Monton(float largo, int semilla)
        {
            var azar = new System.Random(semilla);
            float R = RadioMonton(largo);
            float A() => (float)azar.NextDouble() * 2f - 1f;
            largo = Mathf.Clamp(largo, 0.25f, 4.5f);           // más papel solo la hace más grande, no más pesada de dibujar
            int n = Mathf.CeilToInt(largo / Paso);
            var r = new List<Punto>(n + 1);
            var p = new Vector3(A(), 0, A()) * R * 0.5f;
            float ang = A() * Mathf.PI, giro = 0, f1 = 5f + A() * 2f, f2 = 3f + A(), des = A() * 3f;
            for (int i = 0; i <= n; i++)
            {
                float s = i * Paso;
                var t = new Vector3(Mathf.Sin(ang), 0, Mathf.Cos(ang));
                // el papel se va parando y acostando: por eso parece arrugado y no una cinta en el piso
                var lado = Vector3.Cross(Vector3.up, t);
                float parado = Mathf.Sin(s * f1 * 2.3f + des) * 0.9f + Mathf.Sin(s * f2 * 5.1f) * 0.6f;
                var ancho = (lado * Mathf.Cos(parado) + Vector3.up * Mathf.Sin(parado)).normalized;
                float y = R * (0.10f + (0.30f + 0.45f * (1f - Mathf.Clamp01(new Vector2(p.x, p.z).magnitude / R))) * Mathf.Abs(Mathf.Sin(s * f2 * 1.7f + des)) + 0.20f * i / n);
                r.Add(new Punto(new Vector3(p.x, y, p.z), ancho));
                p += t * Paso;
                var plano = new Vector3(p.x, 0, p.z);
                giro = Mathf.Lerp(giro, A() * 1.7f, 0.45f);
                float afuera = plano.magnitude / R;
                if (afuera > 0.45f)                            // al llegar a la orilla regresa hacia el centro
                {
                    float centro = Mathf.Atan2(-p.x, -p.z);
                    ang = Mathf.LerpAngle(ang * Mathf.Rad2Deg, centro * Mathf.Rad2Deg, Mathf.Clamp01((afuera - 0.45f) * 0.9f)) * Mathf.Deg2Rad;
                }
                ang += giro * 0.5f;
            }
            return r;
        }

        /// Largo real de una lista de puntos.
        public static float Medir(List<Punto> puntos)
        {
            float l = 0;
            for (int i = 1; i < puntos.Count; i++) l += Vector3.Distance(puntos[i].p, puntos[i - 1].p);
            return l;
        }

        /// Convierte los puntos en una cinta con dos caras.
        public static void Malla(Mesh m, List<Punto> puntos, float ancho = Ancho)
        {
            int n = puntos.Count;
            var v = new Vector3[n * 4]; var nor = new Vector3[n * 4]; var uv = new Vector2[n * 4];
            var tri = new int[Mathf.Max(0, n - 1) * 12];
            float s = 0;
            for (int i = 0; i < n; i++)
            {
                if (i > 0) s += Vector3.Distance(puntos[i].p, puntos[i - 1].p);
                var t = puntos[Mathf.Min(i + 1, n - 1)].p - puntos[Mathf.Max(i - 1, 0)].p;
                var a = puntos[i].ancho;
                var normal = Vector3.Cross(t, a).normalized;
                for (int k = 0; k < 4; k++)
                {
                    float lado = k % 2 == 0 ? -0.5f : 0.5f;
                    var cara = k < 2 ? normal : -normal;
                    v[i * 4 + k] = puntos[i].p + a * (lado * ancho) + cara * 0.0005f;
                    nor[i * 4 + k] = cara;
                    uv[i * 4 + k] = new Vector2(lado + 0.5f, s / 0.22f);   // la textura trae dos hojas de 11 cm
                }
                if (i == n - 1) break;
                int b = i * 4, q = i * 12;
                // cara de arriba y cara de abajo, con el orden que Unity toma como frente
                (tri[q], tri[q + 1], tri[q + 2]) = (b, b + 4, b + 1);
                (tri[q + 3], tri[q + 4], tri[q + 5]) = (b + 1, b + 4, b + 5);
                (tri[q + 6], tri[q + 7], tri[q + 8]) = (b + 2, b + 3, b + 6);
                (tri[q + 9], tri[q + 10], tri[q + 11]) = (b + 3, b + 7, b + 6);
            }
            m.Clear();
            m.vertices = v; m.normals = nor; m.uv = uv; m.triangles = tri;
            m.RecalculateBounds();
        }
    }
}
