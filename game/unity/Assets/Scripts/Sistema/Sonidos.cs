using System;
using System.Collections.Generic;
using UnityEngine;

namespace Nbp
{
    /// <summary>
    /// Sonidos generados por código (sin archivos ni licencias): agua, ambientes por zona, timbre, puertas,
    /// papel, teclas y pasos. La descarga del inodoro es una grabación (Audio/Muebles). Son provisionales: se pueden cambiar por grabaciones CC0 sin tocar el resto.
    /// Cada sonido se genera la primera vez que se pide y se guarda.
    /// </summary>
    public static class Sonidos
    {
        const int F = 22050;
        static readonly Dictionary<string, AudioClip> cache = new();

        static AudioClip Clip(string nombre, Func<float[]> generar, bool bucle)
        {
            if (cache.TryGetValue(nombre, out var c) && c != null) return c;
            var datos = generar();
            if (bucle) datos = Cruzar(datos);
            Normalizar(datos, 0.85f);
            c = AudioClip.Create(nombre, datos.Length, 1, F, false);
            c.SetData(datos, 0);
            return cache[nombre] = c;
        }

        // ------------------------------------------------------------ sonidos

        public static AudioClip Agua() => Clip("agua", () =>
        {
            var d = new float[F * 2];
            var azar = new System.Random(3);
            float filtrado = 0, lento = 0;
            for (int i = 0; i < d.Length; i++)
            {
                float ruido = (float)(azar.NextDouble() * 2 - 1);
                filtrado += (ruido - filtrado) * 0.35f;
                lento += ((float)azar.NextDouble() - lento) * 0.0008f;
                d[i] = filtrado * (0.35f + lento * 0.5f);
            }
            return d;
        }, true);

        public static AudioClip Ambiente(Ambiente a) => a switch
        {
            Nbp.Ambiente.Patio => Clip("patio_dia", () => Mezclar(Pajaros(8f, 11, 1), Aire(8f, 0.25f, 5)), true),
            Nbp.Ambiente.PatioNoche => Clip("patio_noche", () => Mezclar(Grillos(6f, 4), Aire(6f, 0.12f, 7)), true),
            Nbp.Ambiente.Bano => Clip("bano", () => Mezclar(Goteo(7f, 8), Aire(7f, 0.08f, 9)), true),
            Nbp.Ambiente.Alberca => Clip("alberca", () => Eco(Mezclar(Oleaje(8f, 10), Aire(8f, 0.1f, 11)), 0.19f, 0.45f), true),
            Nbp.Ambiente.Salon => Clip("salon", () => Mezclar(Aire(6f, 0.18f, 15), TicTac(6f, 0.25f)), true),
            Nbp.Ambiente.Oficina => Clip("oficina", () => Mezclar(TicTac(6f, 0.6f), Aire(6f, 0.12f, 18)), true),
            _ => Clip("silencio", () => Aire(6f, 0.1f, 19), true),
        };

        // ------------------------------------------------------------ gente

        static readonly Dictionary<string, System.Threading.Tasks.Task<float[]>> enCamino = new();

        /// En la alberca los niños además chapotean.
        static string ClaveGente(Gente g, Ambiente lugar) => $"gente_{g}" + (lugar == Nbp.Ambiente.Alberca ? "_alberca" : lugar == Nbp.Ambiente.Bano ? "_bano" : "");

        public static void PrepararGente()
        {
            foreach (var (g, l) in new[] { (Nbp.Gente.MaestrosYNinos, Nbp.Ambiente.Salon), (Nbp.Gente.SoloNinos, Nbp.Ambiente.Patio), (Nbp.Gente.SoloMaestros, Nbp.Ambiente.Oficina),
                (Nbp.Gente.SoloNinos, Nbp.Ambiente.Bano), (Nbp.Gente.SoloMaestros, Nbp.Ambiente.Bano), (Nbp.Gente.MaestrosYNinos, Nbp.Ambiente.Alberca) })
                Pedir(g, l);
        }

        static System.Threading.Tasks.Task<float[]> Pedir(Gente g, Ambiente lugar)
        {
            var clave = ClaveGente(g, lugar);
            if (!enCamino.TryGetValue(clave, out var t)) enCamino[clave] = t = System.Threading.Tasks.Task.Run(() => GenerarGente(g, lugar));
            return t;
        }

        /// null mientras se genera.
        public static AudioClip Gente(Gente g, Ambiente lugar)
        {
            var t = Pedir(g, lugar);
            return t.IsCompletedSuccessfully ? Clip(ClaveGente(g, lugar), () => t.Result, true) : null;
        }

        static float[] GenerarGente(Gente g, Ambiente lugar)
        {
            var d = g switch
            {
                Nbp.Gente.SoloNinos => Mezclar(Murmullo(9f, 9, 0.9f, 2), Gritos(9f, 7, 51), Gritos(9f, 5, 52)),
                Nbp.Gente.MaestrosYNinos => Mezclar(Murmullo(9f, 6, 0.45f, 16), Murmullo(9f, 1, 1f, 53, adultos: true)),
                _ => Murmullo(9f, 2, 0.6f, 54, adultos: true),
            };
            if (lugar == Nbp.Ambiente.Alberca) return Eco(Mezclar(d, Chapoteo(9f, 13)), 0.19f, 0.5f);
            return lugar == Nbp.Ambiente.Bano ? Eco(d, 0.06f, 0.45f) : d;
        }

        /// Gritos y risas de niños: tonos agudos que suben y bajan rápido.
        static float[] Gritos(float seg, int cuantos, int semilla)
        {
            var d = new float[(int)(F * seg)];
            var azar = new System.Random(semilla);
            for (int c = 0; c < cuantos; c++)
            {
                int o = azar.Next(0, d.Length - F);
                bool risa = azar.NextDouble() < 0.5;
                float f0 = 420f + (float)azar.NextDouble() * 260f, fase = 0, vol = 0.25f + (float)azar.NextDouble() * 0.35f, dura = risa ? 0.9f : 0.35f + (float)azar.NextDouble() * 0.4f;
                var bp = new Pasabanda(); bp.Ajustar(1300f, 2.5f);
                for (int i = 0; i < dura * F; i++)
                {
                    float t = i / (float)F, u = t / dura;
                    float f = risa ? f0 * (1.15f - 0.3f * u) : f0 * (1f + 0.5f * Mathf.Sin(u * Mathf.PI));
                    fase += f / F;
                    float golpe = risa ? Mathf.Pow(Mathf.Max(0, Mathf.Sin(t * 2 * Mathf.PI * 5.5f)), 0.7f) : 1f;     // ja-ja-ja
                    d[o + i] += bp.Paso(Mathf.Repeat(fase, 1f) * 2f - 1f) * Mathf.Sin(u * Mathf.PI) * golpe * vol;
                }
            }
            float lp = 0;
            for (int i = 0; i < d.Length; i++) { lp += (d[i] - lp) * 0.4f; d[i] = lp; }
            return d;
        }

        /// Un pedo. Hay cuatro: corto, largo, aflautado y de motorcito.
        public const int Pedos = 4;
        public static AudioClip Pedo(int cual) => Clip($"pedo_{cual}", () =>
        {
            var (dura, f0, f1, aleteo, aspero) = cual switch { 0 => (0.35f, 120f, 85f, 28f, 0.25f), 1 => (1.25f, 95f, 58f, 22f, 0.35f), 2 => (0.8f, 210f, 330f, 34f, 0.12f), _ => (1.0f, 72f, 66f, 13f, 0.3f) };
            var d = new float[(int)(F * (dura + 0.05f))];
            var azar = new System.Random(60 + cual);
            float fase = 0, lp = 0, tiembla = 0;
            var cuerpo = new Pasabanda(); cuerpo.Ajustar(380f, 1.1f);
            for (int i = 0; i < d.Length; i++)
            {
                float t = i / (float)F, u = Mathf.Clamp01(t / dura);
                tiembla += ((float)(azar.NextDouble() * 2 - 1) - tiembla) * 0.006f;
                fase += Mathf.Lerp(f0, f1, u) * (1f + tiembla * 2.2f) / F;
                float pulso = Mathf.Pow(Mathf.Repeat(fase, 1f), 3f) * 2f - 0.5f;                  // labios que se abren de golpe
                lp += ((float)(azar.NextDouble() * 2 - 1) - lp) * 0.3f;
                float env = Mathf.Clamp01(t / 0.015f) * Mathf.Clamp01((dura - t) / (dura * 0.3f));
                float corta = 0.65f + 0.35f * Mathf.Sign(Mathf.Sin(t * 2 * Mathf.PI * aleteo * (1f - 0.3f * u)));
                d[i] = (cuerpo.Paso(pulso) * 1.4f + pulso * 0.25f + lp * aspero) * env * corta;
            }
            return d;
        }, false);

        /// Timbre eléctrico de escuela: un martillito que golpea la campana muy rápido.
        public static AudioClip Timbre(float segundos = 2.5f) => Clip($"timbre_{segundos:F1}", () =>
        {
            int n = (int)(F * (segundos + 0.3f));
            var d = new float[n];
            float[] parciales = { 880f, 2290f, 3870f };
            float[] fase = new float[3];
            float energia = 0;
            for (int i = 0; i < n; i++)
            {
                float t = i / (float)F;
                if (t < segundos && i % (F / 24) == 0) energia = 1f;   // 24 golpes por segundo
                energia *= 0.9993f;
                float s = 0;
                for (int k = 0; k < 3; k++)
                {
                    fase[k] += parciales[k] / F;
                    s += Mathf.Sin(fase[k] * Mathf.PI * 2) / (k + 1);
                }
                d[i] = s * energia;
            }
            return d;
        }, false);

        /// La palanca del tanque: dos golpes secos de metal.
        public static AudioClip Palanca() => Clip("palanca", () =>
        {
            var d = new float[(int)(F * 0.35f)];
            GolpePalanca(d, new System.Random(22));
            return d;
        }, false);

        static void GolpePalanca(float[] d, System.Random azar)
        {
            foreach (var (t0, nivel) in new[] { (0.01f, 0.5f), (0.17f, 0.35f) })
                for (int i = 0, o = (int)(t0 * F); i < F / 8 && o + i < d.Length; i++)
                {
                    float t = i / (float)F;
                    d[o + i] += nivel * (Mathf.Sin(t * 2 * Mathf.PI * 1750f) * Mathf.Exp(-t * 70f) * 0.5f
                        + Mathf.Sin(t * 2 * Mathf.PI * 310f) * Mathf.Exp(-t * 45f) * 0.6f + (float)(azar.NextDouble() * 2 - 1) * Mathf.Exp(-t * 190f));
                }
        }

        /// Papel que se desenrolla: el rollo golpetea en su eje mientras el papel roza.
        public static AudioClip Desenrollar() => Clip("desenrollar", () =>
        {
            var d = new float[(int)(F * 0.45f)];
            var azar = new System.Random(41);
            float lp = 0;
            for (int i = 0; i < d.Length; i++)
            {
                float t = i / (float)F, r = (float)(azar.NextDouble() * 2 - 1);
                lp += (r - lp) * 0.35f;
                float golpe = Mathf.Repeat(t, 0.062f);
                d[i] = ((r - lp) * 0.22f + Mathf.Sin(golpe * 2 * Mathf.PI * 240f) * Mathf.Exp(-golpe * 160f) * 0.5f) * Mathf.Clamp01(t / 0.03f) * Mathf.Clamp01((0.45f - t) / 0.12f);
            }
            return d;
        }, false);

        /// Papel que se rasga por la línea.
        public static AudioClip Rasgar() => Clip("rasgar", () =>
        {
            var d = new float[(int)(F * 0.24f)];
            var azar = new System.Random(42);
            float lp = 0;
            for (int i = 0; i < d.Length; i++)
            {
                float t = i / (float)F, r = (float)(azar.NextDouble() * 2 - 1);
                lp += (r - lp) * 0.2f;
                d[i] = (r - lp) * (azar.NextDouble() < 0.35 ? 1f : 0.35f) * Mathf.Clamp01(t / 0.01f) * Mathf.Clamp01((0.24f - t) / 0.08f) * (0.5f + t * 2.5f);
            }
            return d;
        }, false);

        /// Algo cae al agua de la taza.
        public static AudioClip Chapuzon() => Clip("chapuzon", () =>
        {
            var d = new float[(int)(F * 0.4f)];
            var azar = new System.Random(43);
            float lp = 0, fase = 0;
            for (int i = 0; i < d.Length; i++)
            {
                float t = i / (float)F;
                lp += ((float)(azar.NextDouble() * 2 - 1) - lp) * 0.3f;
                fase += (260f + 900f * t) / F;
                d[i] = lp * Mathf.Exp(-t * 22f) + Mathf.Sin(fase * 2 * Mathf.PI) * Mathf.Exp(-Mathf.Abs(t - 0.09f) * 26f) * 0.4f;
            }
            return d;
        }, false);

        /// Tecla del teclado de clave, y el tono de clave equivocada.
        public static AudioClip Tecla() => Clip("tecla", () => Tono(0.09f, 1240f, 1240f), false);
        public static AudioClip ClaveMal() => Clip("clave_mal", () => Tono(0.42f, 330f, 260f), false);

        static float[] Tono(float seg, float f0, float f1)
        {
            var d = new float[(int)(F * seg)];
            float fase = 0;
            for (int i = 0; i < d.Length; i++)
            {
                float t = i / (float)F;
                fase += Mathf.Lerp(f0, f1, Mathf.Floor(t / seg * 2f)) / F;
                d[i] = Mathf.Sin(fase * 2 * Mathf.PI) * Mathf.Clamp01(t / 0.005f) * Mathf.Clamp01((seg - t) / 0.02f);
            }
            return d;
        }

        /// Bisagra y pestillo de una puerta.
        public static AudioClip Puerta() => Clip("puerta", () =>
        {
            int n = (int)(F * 0.5f);
            var d = new float[n];
            var azar = new System.Random(29);
            float fase = 0;
            for (int i = 0; i < n; i++)
            {
                float t = i / (float)F;
                float f = 170f + 60f * Mathf.Sin(t * 19f) + (float)azar.NextDouble() * 40f;
                fase += f / F;
                float rechinido = (Mathf.Repeat(fase, 1f) * 2 - 1) * Mathf.Clamp01(t / 0.05f) * Mathf.Clamp01((0.38f - t) / 0.1f) * 0.25f;
                float clic = t > 0.42f ? (float)(azar.NextDouble() * 2 - 1) * Mathf.Exp(-(t - 0.42f) * 120f) : 0f;
                d[i] = rechinido + clic;
            }
            return d;
        }, false);

        /// Un paso según la superficie.
        public static AudioClip Paso(Superficie s) => Clip("paso_" + s, () =>
        {
            int n = (int)(F * 0.16f);
            var d = new float[n];
            var azar = new System.Random(31 + (int)s);
            float lp = 0, hp = 0, prev = 0;
            float corte = s switch { Superficie.Pasto => 0.7f, Superficie.Arena => 0.35f, Superficie.Agua => 0.5f, Superficie.Madera => 0.12f, _ => 0.2f };
            float caida = s switch { Superficie.Pasto => 28f, Superficie.Arena => 22f, Superficie.Agua => 16f, Superficie.Azulejo => 70f, _ => 55f };
            for (int i = 0; i < n; i++)
            {
                float t = i / (float)F;
                float r = (float)(azar.NextDouble() * 2 - 1);
                lp += (r - lp) * corte;
                hp = lp - prev;   // un poco de agudos para el pasto y el agua
                prev = lp;
                float golpe = s is Superficie.Madera or Superficie.Piso or Superficie.Azulejo ? Mathf.Sin(t * 2 * Mathf.PI * (s == Superficie.Azulejo ? 420f : 160f)) * Mathf.Exp(-t * 60f) : 0f;
                float cuerpo = s is Superficie.Pasto or Superficie.Agua ? hp * 2f : lp;
                d[i] = (cuerpo + golpe * 0.6f) * Mathf.Exp(-t * caida) * Mathf.Clamp01(t / 0.004f);
            }
            return d;
        }, false);

        // ------------------------------------------------------------ ingredientes

        static float[] Aire(float seg, float nivel, int semilla)
        {
            var d = new float[(int)(F * seg)];
            var azar = new System.Random(semilla);
            float b = 0;
            for (int i = 0; i < d.Length; i++)
            {
                b = b * 0.995f + (float)(azar.NextDouble() * 2 - 1) * 0.05f;   // ruido café: aire, ventilación
                d[i] = b * nivel * 4f;
            }
            return d;
        }

        static float[] Pajaros(float seg, int cantos, int semilla)
        {
            var d = new float[(int)(F * seg)];
            var azar = new System.Random(semilla);
            for (int c = 0; c < cantos; c++)
            {
                int inicio = azar.Next(0, d.Length - F / 2);
                int notas = azar.Next(2, 6);
                float fBase = 2600f + (float)azar.NextDouble() * 2200f;
                float vol = 0.3f + (float)azar.NextDouble() * 0.5f;
                for (int k = 0; k < notas; k++)
                {
                    int o = inicio + k * (int)(F * (0.09f + azar.NextDouble() * 0.05f));
                    int largo = (int)(F * (0.05f + azar.NextDouble() * 0.05f));
                    float subida = ((float)azar.NextDouble() - 0.3f) * 1800f;
                    float fase = 0;
                    for (int i = 0; i < largo && o + i < d.Length; i++)
                    {
                        float u = i / (float)largo;
                        fase += (fBase + subida * u) / F;
                        d[o + i] += Mathf.Sin(fase * 2 * Mathf.PI) * Mathf.Sin(u * Mathf.PI) * vol;
                    }
                }
            }
            return d;
        }

        static float[] Grillos(float seg, int semilla)
        {
            var d = new float[(int)(F * seg)];
            var azar = new System.Random(semilla);
            for (int g = 0; g < 3; g++)
            {
                float f = 4300f + g * 380f;
                float periodo = 0.55f + g * 0.17f, desfase = (float)azar.NextDouble();
                float vol = 0.5f / (g + 1);
                for (int i = 0; i < d.Length; i++)
                {
                    float t = i / (float)F + desfase;
                    float enCiclo = Mathf.Repeat(t, periodo);
                    if (enCiclo > 0.16f) continue;                      // 3 o 4 pulsos y silencio
                    float pulso = Mathf.Max(0, Mathf.Sin(enCiclo * 2 * Mathf.PI * 25f));
                    d[i] += Mathf.Sin(t * 2 * Mathf.PI * f) * pulso * vol;
                }
            }
            return d;
        }

        static float[] Goteo(float seg, int semilla)
        {
            var d = new float[(int)(F * seg)];
            var azar = new System.Random(semilla);
            float t0 = 0.3f;
            while (t0 < seg - 0.3f)
            {
                int o = (int)(t0 * F);
                float f0 = 700f + (float)azar.NextDouble() * 500f, fase = 0;
                for (int i = 0; i < F / 6 && o + i < d.Length; i++)
                {
                    float t = i / (float)F;
                    fase += (f0 + 1400f * t * 6f) / F;                   // «plip»: tono que sube rápido
                    d[o + i] += Mathf.Sin(fase * 2 * Mathf.PI) * Mathf.Exp(-t * 38f) * 0.7f;
                }
                t0 += 0.9f + (float)azar.NextDouble() * 1.6f;
            }
            return Eco(d, 0.07f, 0.35f);
        }

        static float[] Oleaje(float seg, int semilla)
        {
            var d = new float[(int)(F * seg)];
            var azar = new System.Random(semilla);
            float lp = 0;
            for (int i = 0; i < d.Length; i++)
            {
                float t = i / (float)F;
                lp += ((float)(azar.NextDouble() * 2 - 1) - lp) * 0.08f;
                float ola = 0.5f + 0.5f * Mathf.Sin(t * 2 * Mathf.PI / seg * 5f) * Mathf.Sin(t * 2 * Mathf.PI / seg * 3f + 1f);
                d[i] = lp * (0.3f + ola);
            }
            return d;
        }

        static float[] Chapoteo(float seg, int semilla)
        {
            var d = new float[(int)(F * seg)];
            var azar = new System.Random(semilla);
            float t0 = 0.2f;
            while (t0 < seg - 0.4f)
            {
                int o = (int)(t0 * F);
                float lp = 0, vol = 0.4f + (float)azar.NextDouble() * 0.6f;
                for (int i = 0; i < F / 3 && o + i < d.Length; i++)
                {
                    float t = i / (float)F;
                    lp += ((float)(azar.NextDouble() * 2 - 1) - lp) * 0.45f;
                    d[o + i] += lp * Mathf.Exp(-t * 14f) * vol;
                }
                t0 += 0.25f + (float)azar.NextDouble() * 0.9f;
            }
            return d;
        }

        /// Voces lejanas (de niños, o de maestras si son adultos): sílabas con tono que sube y baja, pasadas por formantes de vocales.
        static float[] Murmullo(float seg, int voces, float nivel, int semilla, bool adultos = false)
        {
            var d = new float[(int)(F * seg)];
            var azar = new System.Random(semilla);
            (float, float)[] vocales = { (800, 1200), (400, 2300), (300, 2500), (500, 900), (350, 800) };
            for (int v = 0; v < voces; v++)
            {
                float f0 = (adultos ? 175f : 240f) + (float)azar.NextDouble() * (adultos ? 45f : 160f);
                float t = (float)azar.NextDouble() * 0.6f;
                var bp1 = new Pasabanda(); var bp2 = new Pasabanda();
                float fase = 0;
                while (t < seg - 0.4f)
                {
                    int silabas = azar.Next(2, 7);
                    for (int s = 0; s < silabas && t < seg - 0.3f; s++)
                    {
                        var (f1, f2) = vocales[azar.Next(vocales.Length)];
                        bp1.Ajustar(f1, 5f); bp2.Ajustar(f2, 7f);
                        float dur = 0.09f + (float)azar.NextDouble() * 0.14f;
                        float glide = ((float)azar.NextDouble() - 0.5f) * 0.5f;
                        int o = (int)(t * F), largo = (int)(dur * F);
                        for (int i = 0; i < largo && o + i < d.Length; i++)
                        {
                            float u = i / (float)largo;
                            fase += f0 * (1f + glide * u) / F;
                            float pulso = Mathf.Repeat(fase, 1f) * 2f - 1f;     // diente de sierra: cuerdas vocales
                            float y = bp1.Paso(pulso) + bp2.Paso(pulso) * 0.6f;
                            d[o + i] += y * Mathf.Sin(u * Mathf.PI) * nivel * 0.4f;
                        }
                        t += dur + 0.02f;
                    }
                    t += 0.2f + (float)azar.NextDouble() * 1.1f;
                }
            }
            // lejanía: se quitan los agudos
            float lp = 0;
            for (int i = 0; i < d.Length; i++) { lp += (d[i] - lp) * 0.3f; d[i] = lp; }
            return Eco(d, 0.11f, 0.3f);
        }

        static float[] TicTac(float seg, float nivel)
        {
            var d = new float[(int)(F * seg)];
            for (int k = 0; k * 0.5f < seg; k++)
            {
                int o = (int)(k * 0.5f * F);
                float f = k % 2 == 0 ? 2400f : 1900f;
                for (int i = 0; i < F / 40 && o + i < d.Length; i++)
                    d[o + i] += Mathf.Sin(i / (float)F * 2 * Mathf.PI * f) * Mathf.Exp(-i / (float)F * 260f) * nivel;
            }
            return d;
        }

        // ------------------------------------------------------------ utilidades

        class Pasabanda
        {
            float a0, a1, a2, b1, b2, x1, x2, y1, y2;

            public void Ajustar(float f, float q)
            {
                float w = 2 * Mathf.PI * f / F, alfa = Mathf.Sin(w) / (2 * q), n = 1 + alfa;
                a0 = alfa / n; a1 = 0; a2 = -alfa / n; b1 = -2 * Mathf.Cos(w) / n; b2 = (1 - alfa) / n;
            }

            public float Paso(float x)
            {
                float y = a0 * x + a1 * x1 + a2 * x2 - b1 * y1 - b2 * y2;
                x2 = x1; x1 = x; y2 = y1; y1 = y;
                return y;
            }
        }

        static float[] Mezclar(params float[][] capas)
        {
            int n = 0;
            foreach (var c in capas) n = Mathf.Max(n, c.Length);
            var d = new float[n];
            foreach (var c in capas)
            {
                float pico = 1e-4f;
                foreach (var x in c) pico = Mathf.Max(pico, Mathf.Abs(x));
                for (int i = 0; i < c.Length; i++) d[i] += c[i] / pico * 0.5f;
            }
            return d;
        }

        /// Eco de un cuarto (o de la alberca): la señal se repite más bajita.
        static float[] Eco(float[] d, float retardo, float realim)
        {
            int r = (int)(retardo * F);
            for (int i = r; i < d.Length; i++) d[i] += d[i - r] * realim;
            return d;
        }

        /// Cruce suave entre el final y el inicio para que el bucle no truene.
        static float[] Cruzar(float[] d)
        {
            int cruce = Mathf.Min(F / 4, d.Length / 4), n = d.Length;
            var r = new float[n - cruce];
            Array.Copy(d, r, r.Length);
            for (int i = 0; i < cruce; i++)
            {
                float t = i / (float)cruce;
                r[i] = d[i] * t + d[n - cruce + i] * (1 - t);
            }
            return r;
        }

        static void Normalizar(float[] d, float pico)
        {
            float max = 1e-4f;
            foreach (var x in d) max = Mathf.Max(max, Mathf.Abs(x));
            float k = pico / max;
            for (int i = 0; i < d.Length; i++) d[i] *= k;
        }
    }
}
