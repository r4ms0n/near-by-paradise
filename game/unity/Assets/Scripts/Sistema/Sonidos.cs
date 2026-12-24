using System;
using System.Collections.Generic;
using UnityEngine;

namespace Nbp
{
    /// <summary>
    /// Sonidos generados por código (sin archivos ni licencias): agua, ambientes por zona, timbre, puertas,
    /// papel, teclas y pasos. La descarga del inodoro es una grabación (Audio/Muebles). Los pedos, los tacones y los clavados usan las grabaciones de <see cref="BancoSonidos"/> si ya están.
    /// Cada sonido se genera la primera vez que se pide y se guarda.
    /// </summary>
    public static class Sonidos
    {
        const int F = 22050;
        static readonly Dictionary<string, AudioClip> cache = new();

        static AudioClip Clip(string nombre, Func<float[]> generar, bool bucle)
        {
            if (Grabado(BancoSonidos.Archivo(nombre)) is { } real) return real;         // si ya la consiguieron, la grabación manda
            if (cache.TryGetValue(nombre, out var c) && c != null) return c;
            var datos = generar();
            if (bucle) datos = Cruzar(datos);
            Normalizar(datos, 0.85f);
            c = AudioClip.Create(nombre, datos.Length, 1, F, false);
            c.SetData(datos, 0);
            return cache[nombre] = c;
        }

        // ------------------------------------------------------------ sonidos

        /// Llave abierta: el chorro que pega en la cerámica, lleno de burbujas.
        public static AudioClip Agua() => Grabado("llave") ?? Clip("agua", () => AguaCayendo(4f, 3, 1250f, 95, 480f, 1500f, 0.30f), true);

        /// Regadera: muchas gotas finas en el piso, con el eco del azulejo.
        public static AudioClip Regadera() => Grabado("regadera") ?? Clip("regadera", () => Eco(AguaCayendo(5f, 4, 2600f, 260, 1300f, 4200f, 0.13f), 0.021f, 0.28f), true);

        /// Fondo de agua que nunca suena parejo, más burbujas y gotas sueltas (cada una sube de tono al cerrarse).
        static float[] AguaCayendo(float seg, int semilla, float brillo, int burbujasPorSegundo, float grave, float agudo, float nivel)
        {
            var d = new float[(int)(F * seg)];
            var azar = new System.Random(semilla);
            var cuerpo = new Pasabanda(); cuerpo.Ajustar(brillo, 0.7f);
            float lp = 0, hp = 0, vaiven = 0.5f;
            for (int i = 0; i < d.Length; i++)
            {
                lp += ((float)(azar.NextDouble() * 2 - 1) - lp) * 0.55f;
                hp += (lp - hp) * 0.045f;
                vaiven += ((float)azar.NextDouble() - vaiven) * 0.0012f;
                d[i] = (cuerpo.Paso(lp - hp) + (lp - hp) * 0.18f) * (0.35f + 0.9f * vaiven) * 0.6f;
            }
            for (int k = 0; k < burbujasPorSegundo * seg; k++)
            {
                int o = azar.Next(0, d.Length), n = (int)(F * (0.012 + 0.03 * azar.NextDouble()));
                float f = grave * Mathf.Pow(agudo / grave, (float)azar.NextDouble()), v = nivel * (0.25f + 0.75f * (float)azar.NextDouble()), fase = 0;
                for (int i = 0; i < n && o + i < d.Length; i++)
                {
                    float u = i / (float)n;
                    fase += f * (1f + 0.45f * u) / F;
                    d[o + i] += Mathf.Sin(fase * 2 * Mathf.PI) * Mathf.Exp(-u * 4.5f) * Mathf.Clamp01(u * 20f) * v;
                }
            }
            return d;
        }

        public static AudioClip Ambiente(Ambiente a) => a switch
        {
            Nbp.Ambiente.Patio => Grabado("pajaros") ?? Clip("patio_dia", () => Mezclar(Pajaros(8f, 11, 1), Aire(8f, 0.25f, 5)), true),
            Nbp.Ambiente.PatioNoche => Grabado("grillos") ?? Clip("patio_noche", () => Mezclar(Grillos(6f, 4), Aire(6f, 0.12f, 7)), true),
            Nbp.Ambiente.Bano => Clip("bano", () => Mezclar(Goteo(7f, 8), Aire(7f, 0.08f, 9)), true),
            Nbp.Ambiente.Alberca => Grabado("alberca") ?? Clip("alberca", () => Eco(Mezclar(Oleaje(8f, 10), Aire(8f, 0.1f, 11)), 0.19f, 0.45f), true),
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
            foreach (var (g, l) in new[] { (Nbp.Gente.MaestrosYNinos, Nbp.Ambiente.Salon), (Nbp.Gente.SoloNinos, Nbp.Ambiente.Patio), 
                (Nbp.Gente.SoloNinos, Nbp.Ambiente.Bano), (Nbp.Gente.MaestrosYNinos, Nbp.Ambiente.Alberca) })
                Pedir(g, l);
        }

        static System.Threading.Tasks.Task<float[]> Pedir(Gente g, Ambiente lugar)
        {
            var clave = ClaveGente(g, lugar);
            if (!enCamino.TryGetValue(clave, out var t)) enCamino[clave] = t = System.Threading.Tasks.Task.Run(() => GenerarGente(g, lugar));
            return t;
        }

        /// Los adultos no llevan murmullo inventado: hecho por código sonaba a robot en la cafetería y en dirección. Hasta que haya grabación
        /// («maestras»), ahí se oyen el lugar y lo que de veras dice cada quien.
        public static bool HayFondo(Gente g) => g != Nbp.Gente.SoloMaestros || Grabado("maestras") != null;

        /// null mientras se genera.
        public static AudioClip Gente(Gente g, Ambiente lugar)
        {
            string archivo = g == Nbp.Gente.SoloMaestros ? "maestras" : lugar switch { Nbp.Ambiente.Alberca => "alberca_ninos", Nbp.Ambiente.Bano => "ninos_bano", Nbp.Ambiente.Patio => "ninos", _ => "clase" };
            if (Grabado(archivo) is { } real) return real;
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

        static AudioClip[] Grabados(string cual) => BancoSonidos.De(cual);
        static AudioClip Grabado(string cual) => BancoSonidos.De(cual) is { } g ? g[UnityEngine.Random.Range(0, g.Length)] : null;

        /// Pedos: los grabados si ya están; si no, seis generados (seco, largo, apretado, retumbón, mojado y a brinquitos).
        public static int Pedos => Grabados("pedo")?.Length ?? PedosGenerados;
        public const int PedosGenerados = 6;
        public static AudioClip Pedo(int cual) => Grabados("pedo") is { } g ? g[cual % g.Length] : Clip($"pedo_{cual}", () => GenerarPedo(cual), false);

        /// Se genera pulso por pulso, como pasa de verdad: el aire junta presión, sale de golpe y se vuelve a cerrar. Cada pulso dura y pega
        /// distinto (por eso no suena a motor), arrastra aire turbulento y resuena en una cavidad grave.
        public static float[] GenerarPedo(int cual)
        {
            //  dura, tono al inicio y al final, qué tan disparejo, cuánto aire, y cada cuánto se corta
            var (dura, f0, f1, disparejo, aire, corte) = cual switch
            {
                0 => (0.38f, 118f, 78f, 0.16f, 0.30f, 0.00f),
                1 => (1.45f, 92f, 52f, 0.20f, 0.34f, 0.04f),
                2 => (0.85f, 190f, 255f, 0.10f, 0.22f, 0.02f),
                3 => (1.05f, 66f, 44f, 0.26f, 0.30f, 0.03f),
                4 => (1.10f, 104f, 62f, 0.42f, 0.75f, 0.13f),
                _ => (1.15f, 128f, 86f, 0.22f, 0.32f, 0.24f),
            };
            var azar = new System.Random(160 + cual);
            float R() => (float)(azar.NextDouble() * 2 - 1);
            var crudo = new float[(int)(F * (dura + 0.12f))];
            float t = 0.004f, paseo = 0;
            while (t < dura)
            {
                float u = t / dura;
                paseo = paseo * 0.86f + R() * 0.5f;                                     // el tono sube y baja solo, no en línea recta
                float cola = Mathf.Clamp01((u - 0.72f) / 0.28f);                         // al final se le va acabando el aire
                float f = Mathf.Lerp(f0, f1, u) * (1f + disparejo * (0.45f * paseo + 0.5f * R())) * (1f - 0.35f * cola);
                float periodo = 1f / Mathf.Clamp(f, 24f, 420f);
                float fuerza = Mathf.Clamp01(t / 0.018f) * (1f - 0.75f * cola * cola) * (0.72f + 0.28f * (float)azar.NextDouble());
                if (azar.NextDouble() < corte + cola * 0.22f) { t += periodo * (1.2f + 1.8f * (float)azar.NextDouble()); continue; }
                float abre = periodo * Mathf.Lerp(0.42f, 0.62f, (float)azar.NextDouble());
                int o = (int)(t * F), n = Mathf.Max(6, (int)(abre * F));
                for (int i = 0; i < n && o + i < crudo.Length; i++)
                {
                    float p = i / (float)n;
                    float soplo = p < 0.68f ? 0.5f * (1f - Mathf.Cos(Mathf.PI * p / 0.68f)) : Mathf.Cos(Mathf.PI * 0.5f * (p - 0.68f) / 0.32f);   // junta y se cierra de golpe
                    crudo[o + i] += fuerza * soplo * (1f + aire * R() * 0.9f);
                }
                t += periodo;
            }
            var pecho = new Pasabanda(); pecho.Ajustar(165f, 1.3f);
            var medio = new Pasabanda(); medio.Ajustar(430f, 1.8f);
            var alto = new Pasabanda(); alto.Ajustar(1050f, 1.4f);
            float lp1 = 0, lp2 = 0, previo = 0;
            for (int i = 0; i < crudo.Length; i++)
            {
                float x = crudo[i], cambio = x - previo;
                previo = x;
                float y = pecho.Paso(x) * 1.5f + medio.Paso(x) * 1.1f + alto.Paso(x) * 0.7f + cambio * 0.9f;
                lp1 += (y - lp1) * 0.55f;                                                // sin agudos de chicharra
                lp2 += (lp1 - lp2) * 0.62f;
                crudo[i] = (float)Math.Tanh(lp2 * 1.6f);
            }
            return Eco(crudo, 0.019f, 0.12f);
        }

        /// Caer al agua: el golpe, el hueco que se cierra con un «glup» y las gotas que caen después.
        public static AudioClip Clavado(bool fuerte) => Grabados("clavado") is { } g ? g[fuerte ? 0 : g.Length - 1] : Clip(fuerte ? "clavado_fuerte" : "clavado", () =>
        {
            var d = new float[(int)(F * 1.5f)];
            var azar = new System.Random(fuerte ? 71 : 72);
            float lp = 0, grave = 0, fase = 0;
            for (int i = 0; i < d.Length; i++)
            {
                float t = i / (float)F, r = (float)(azar.NextDouble() * 2 - 1);
                lp += (r - lp) * Mathf.Lerp(0.75f, 0.18f, Mathf.Clamp01(t / 0.7f));
                grave += (r - grave) * 0.05f;
                float golpe = Mathf.Clamp01(t / 0.004f) * Mathf.Exp(-t * (fuerte ? 5.5f : 9f));
                fase += (fuerte ? 95f : 140f) * (1f + 1.5f * Mathf.Max(0, t - 0.10f)) / F;
                d[i] = lp * golpe + grave * 3.2f * Mathf.Exp(-t * 7f) + Mathf.Sin(fase * 2 * Mathf.PI) * Mathf.Exp(-Mathf.Abs(t - 0.17f) * 15f) * 0.35f;
            }
            for (int k = 0; k < (fuerte ? 34 : 18); k++)
            {
                int o = (int)((0.35f + azar.NextDouble() * 0.95f) * F);
                float f = 900f + (float)azar.NextDouble() * 1900f, v = 0.05f + 0.10f * (float)azar.NextDouble(), fg = 0;
                for (int i = 0; i < F / 28 && o + i < d.Length; i++) { fg += f * (1f + i / (float)F * 9f) / F; d[o + i] += Mathf.Sin(fg * 2 * Mathf.PI) * Mathf.Exp(-i / (float)F * 95f) * v; }
            }
            return d;
        }, false);

        /// Lo que se oye mientras la maestra disimula.
        public static AudioClip De(Escena e) => e switch
        {
            Escena.Amarillo => Grabado("chorrito") ?? Clip("chorrito", Chorrito, false),
            Escena.Cafe => Grabado("pujido") ?? Clip("pujido", Pujido, false),
            Escena.Diarrea => Clip("diarrea", Suelta, false),
            Escena.Catastrofe => Clip("catastrofe", Todo, false),
            Escena.Vomito => Vomito(),
            Escena.Cambio => Grabado("cierre") ?? Clip("cambio", CambioDeRopa, false),
            Escena.Toalla => Clip("quitar_toalla", () =>
            {
                var d = Tela(1.7f, 4, 82);                    // tela, y el adhesivo que se despega
                var r = new System.Random(83);
                float lp = 0;
                for (int i = 0, o = (int)(0.75f * F); i < 0.32f * F; i++)
                {
                    float x = (float)(r.NextDouble() * 2 - 1), u = i / (0.32f * F);
                    lp += (x - lp) * 0.2f;
                    d[o + i] += (x - lp) * (r.NextDouble() < 0.3 ? 0.55f : 0.16f) * Mathf.Clamp01(u * 12f) * Mathf.Clamp01((1f - u) * 5f);
                }
                return d;
            }, false),
            _ => Clip("frotar_tela", () => Tela(1.5f, 5, 81), false),
        };

        /// Chorrito que empieza tímido, agarra fuerza, se corta y termina a gotas.
        public static float[] Chorrito()
        {
            var d = new float[(int)(F * 2.7f)];
            var azar = new System.Random(77);
            float lp = 0, hp = 0;
            var charco = new Pasabanda(); charco.Ajustar(1500f, 0.9f);
            float Caudal(float t) => t < 1.65f ? Mathf.Clamp01(t / 0.35f) * (0.75f + 0.25f * Mathf.Sin(t * 7f)) : t is > 1.80f and < 2.0f ? 0.6f : 0f;
            float flujo = 0;
            for (int i = 0; i < d.Length; i++)
            {
                float t = i / (float)F, r = (float)(azar.NextDouble() * 2 - 1);
                flujo += (Caudal(t) - flujo) * 0.0015f;
                lp += (r - lp) * 0.5f;
                hp += (lp - hp) * 0.05f;
                d[i] = (charco.Paso(lp - hp) * 1.3f + (lp - hp) * 0.25f) * flujo;
            }
            // burbujas del chorro en el charquito y, al final, las gotas
            void Gota(float t0, float f, float v) { float fase = 0; for (int i = 0, o = (int)(t0 * F); i < F / 22 && o + i < d.Length; i++) { fase += f * (1f + i / (float)F * 14f) / F; d[o + i] += Mathf.Sin(fase * 2 * Mathf.PI) * Mathf.Exp(-i / (float)F * 85f) * v; } }
            for (float t = 0.15f; t < 1.95f; t += 0.010f + 0.022f * (float)azar.NextDouble()) if (Caudal(t) > 0.1f) Gota(t, 520f + 1100f * (float)azar.NextDouble(), 0.10f + 0.16f * (float)azar.NextDouble());
            foreach (float t in new[] { 2.12f, 2.27f, 2.50f }) Gota(t, 760f, 0.42f);
            return d;
        }

        /// «Mmmnnngh…» con la boca cerrada, y dos «plop». De caricatura.
        public static float[] Pujido()
        {
            var d = new float[(int)(F * 2.8f)];
            var azar = new System.Random(78);
            var nariz = new Pasabanda(); nariz.Ajustar(280f, 2.2f);
            var boca = new Pasabanda(); boca.Ajustar(1050f, 5f);
            float fase = 0, tiembla = 0;
            foreach (var (t0, dura, f0, f1) in new[] { (0.10f, 0.62f, 225f, 262f), (0.95f, 0.85f, 235f, 305f) })
                for (int i = 0; i < dura * F; i++)
                {
                    float u = i / (dura * F);
                    tiembla += ((float)(azar.NextDouble() * 2 - 1) - tiembla) * 0.01f;
                    fase += Mathf.Lerp(f0, f1, u) * (1f + 0.022f * Mathf.Sin(i / (float)F * 2 * Mathf.PI * 17f) * u + tiembla * 0.35f) / F;
                    float pulso = Mathf.Pow(Mathf.Repeat(fase, 1f), 2f) * 2f - 0.66f, env = Mathf.Clamp01(u / 0.12f) * Mathf.Clamp01((1f - u) / 0.10f) * (0.55f + 0.45f * u);
                    d[(int)(t0 * F) + i] += (nariz.Paso(pulso) * 1.6f + boca.Paso(pulso) * 0.35f) * env * 0.8f;
                }
            foreach (var (t0, f, v) in new[] { (1.98f, 190f, 1f), (2.34f, 260f, 0.7f) })
            {
                float g = 0;
                for (int i = 0, o = (int)(t0 * F); i < F / 5 && o + i < d.Length; i++)
                {
                    float t = i / (float)F;
                    g += f * (1f + 5.5f * t) / F;
                    d[o + i] += (Mathf.Sin(g * 2 * Mathf.PI) * Mathf.Exp(-t * 26f) + (float)(azar.NextDouble() * 2 - 1) * Mathf.Exp(-t * 160f) * 0.35f) * v * Mathf.Clamp01(t / 0.004f);
                }
            }
            return d;
        }

        /// La emergencia: varios truenos encimados, burbujeo que va cediendo y goteo al final. De caricatura.
        static float[] Suelta()
        {
            var d = new float[(int)(F * 4.2f)];
            var azar = new System.Random(91);
            foreach (var (t0, cual, v) in new[] { (0.15f, 0, 1f), (0.95f, 2, 0.9f), (1.55f, 1, 1f), (2.45f, 3, 0.7f) })
            {
                var p = GenerarPedo(cual % PedosGenerados);
                for (int i = 0, o = (int)(t0 * F); i < p.Length && o + i < d.Length; i++) d[o + i] += p[i] * v;
            }
            Burbujas(d, azar, 0.3f, 3.4f, 150, 110f, 420f, 0.34f);
            // ella: dos quejidos cortos con la boca abierta, no el pujido de lo sólido
            Quejido(d, azar, 0.05f, 0.30f, 330f, 290f, 0.55f);
            Quejido(d, azar, 1.35f, 0.55f, 300f, 350f, 0.5f);
            Burbujas(d, azar, 3.3f, 0.8f, 5, 300f, 620f, 0.5f);
            return d;
        }

        /// Lo sólido y lo líquido al mismo tiempo: un alarido que se quiebra, truenos encimados, chorro y salpicaduras contra las paredes.
        static float[] Todo()
        {
            var d = new float[(int)(F * 6.2f)];
            var azar = new System.Random(191);
            foreach (var (t0, cual, v) in new[] { (0.35f, 2, 1f), (0.85f, 0, 1f), (1.35f, 4, 0.9f), (1.9f, 1, 1f), (2.6f, 5, 1f), (3.2f, 0, 0.9f), (4.1f, 3, 0.6f) })
            {
                var p = GenerarPedo(cual % PedosGenerados);
                for (int i = 0, o = (int)(t0 * F); i < p.Length && o + i < d.Length; i++) d[o + i] += p[i] * v;
            }
            var chorro = Chorrito();
            for (int i = 0, o = (int)(0.6f * F); i < chorro.Length && o + i < d.Length; i++) d[o + i] += chorro[i] * 0.8f;
            Burbujas(d, azar, 0.3f, 4.2f, 260, 95f, 460f, 0.36f);
            for (int k = 0; k < 11; k++)                         // cada una pega en algo: «plaf»
            {
                float t0 = 0.7f + k * 0.34f + (float)azar.NextDouble() * 0.12f, cae = 20f + 14f * (float)azar.NextDouble(), v = 0.35f + 0.35f * (float)azar.NextDouble(), lp = 0;
                for (int i = 0, o = (int)(t0 * F); i < F / 5 && o + i < d.Length; i++)
                {
                    float t = i / (float)F;
                    lp += ((float)(azar.NextDouble() * 2 - 1) - lp) * 0.38f;
                    d[o + i] += (lp + Mathf.Sin(t * 2f * Mathf.PI * (150f - 300f * t)) * 0.7f) * Mathf.Exp(-t * cae) * Mathf.Clamp01(t / 0.003f) * v;
                }
            }
            Quejido(d, azar, 0.05f, 0.45f, 300f, 420f, 0.8f);
            Quejido(d, azar, 0.95f, 1.5f, 430f, 300f, 0.85f);
            Quejido(d, azar, 3.0f, 0.9f, 360f, 250f, 0.6f);
            Quejido(d, azar, 5.0f, 0.9f, 240f, 190f, 0.45f);     // y el suspiro
            Burbujas(d, azar, 4.8f, 1.2f, 8, 300f, 640f, 0.5f);
            return d;
        }

        /// La maestra con la boca abierta: «¡ay!», «aaah». Tiembla más mientras más dura.
        static void Quejido(float[] d, System.Random azar, float t0, float dura, float f0, float f1, float nivel)
        {
            var a = new Pasabanda(); a.Ajustar(820f, 4f);
            var b = new Pasabanda(); b.Ajustar(1350f, 6f);
            var c = new Pasabanda(); c.Ajustar(2900f, 7f);
            float fase = 0, tiembla = 0;
            for (int i = 0, o = (int)(t0 * F); i < dura * F && o + i < d.Length; i++)
            {
                float t = i / (float)F, u = t / dura;
                tiembla += ((float)(azar.NextDouble() * 2 - 1) - tiembla) * 0.012f;
                fase += Mathf.Lerp(f0, f1, u) * (1f + 0.03f * Mathf.Sin(t * 2f * Mathf.PI * 6.5f) * u + tiembla * 0.4f) / F;
                float pulso = Mathf.Pow(Mathf.Repeat(fase, 1f), 2.4f) * 2f - 0.6f, aire = (float)(azar.NextDouble() * 2 - 1) * 0.10f;
                d[o + i] += (a.Paso(pulso + aire) * 1.3f + b.Paso(pulso + aire) * 0.9f + c.Paso(pulso + aire) * 0.35f) * Mathf.Clamp01(u / 0.10f) * Mathf.Clamp01((1f - u) / 0.25f) * nivel;
            }
        }

        /// Burbujas sueltas que suben de tono al reventar.
        static void Burbujas(float[] d, System.Random azar, float desde, float dura, int cuantas, float grave, float agudo, float nivel)
        {
            for (int k = 0; k < cuantas; k++)
            {
                float u0 = Mathf.Pow((float)azar.NextDouble(), 1.4f), f = grave * Mathf.Pow(agudo / grave, (float)azar.NextDouble()), v = nivel * (0.3f + 0.7f * (float)azar.NextDouble()) * (1f - 0.6f * u0), fase = 0;
                int o = (int)((desde + u0 * dura) * F), n = (int)(F * (0.03 + 0.05 * azar.NextDouble()));
                for (int i = 0; i < n && o + i < d.Length; i++)
                {
                    float u = i / (float)n;
                    fase += f * (1f + 0.7f * u) / F;
                    d[o + i] += Mathf.Sin(fase * 2 * Mathf.PI) * Mathf.Exp(-u * 4f) * Mathf.Clamp01(u * 14f) * v;
                }
            }
        }

        public const int VariantesTripas = 3;

        /// Tripas que gruñen: un quejido grave que sube y baja, con burbujeo.
        public static AudioClip Tripas(int cual) => Clip($"tripas_{cual}", () =>
        {
            float seg = 1.3f + cual * 0.25f, fase = 0, tiembla = 0;
            var d = new float[(int)(F * seg)];
            var azar = new System.Random(92 + cual);
            var panza = new Pasabanda(); panza.Ajustar(210f + cual * 45f, 1.6f);
            for (int i = 0; i < d.Length; i++)
            {
                float t = i / (float)F, u = t / seg;
                tiembla += ((float)(azar.NextDouble() * 2 - 1) - tiembla) * 0.004f;
                fase += (72f + 58f * Mathf.Sin(u * Mathf.PI * (1.3f + cual * 0.6f)) + 900f * tiembla) / F;
                float pulso = Mathf.Pow(Mathf.Repeat(fase, 1f), 3f) * 2f - 0.5f;
                d[i] = panza.Paso(pulso) * Mathf.Sin(u * Mathf.PI) * (0.55f + 0.45f * Mathf.Sin(t * 2 * Mathf.PI * (9f + 5f * u)));
            }
            Burbujas(d, azar, 0.15f, seg - 0.35f, 14, 130f, 380f, 0.30f);
            return d;
        }, false);

        /// Tres mordidas crujientes con la boca cerrada.
        public static AudioClip Masticar() => Clip("masticar", () =>
        {
            var d = new float[(int)(F * 0.62f)];
            var azar = new System.Random(96);
            var boca = new Pasabanda(); boca.Ajustar(1150f, 1.1f);
            for (int i = 0; i < d.Length; i++)
            {
                float t = Mathf.Repeat(i / (float)F, 0.2f), cruje = azar.NextDouble() < 0.10 ? 1f : 0.16f;
                d[i] = boca.Paso((float)(azar.NextDouble() * 2 - 1) * cruje) * Mathf.Clamp01(t / 0.012f) * Mathf.Exp(-t * 17f);
            }
            return d;
        }, false);

        /// Dos arcadas, y lo que cae.
        public static AudioClip Vomito() => Clip("vomito", () =>
        {
            var d = Soplo(2.6f, 620f, 141, t => t < 1.25f ? 0f : Mathf.Clamp01((t - 1.25f) / 0.05f) * Mathf.Exp(-(t - 1.25f) * 2.6f) * 0.9f);
            var azar = new System.Random(142);
            var boca = new Pasabanda(); boca.Ajustar(520f, 2.2f);
            float fase = 0f;
            foreach (var (t0, dura, f0, f1) in new[] { (0.05f, 0.38f, 150f, 96f), (0.62f, 0.52f, 172f, 84f), (1.22f, 0.70f, 190f, 70f) })
                for (int i = 0, o = (int)(t0 * F); i < dura * F && o + i < d.Length; i++)
                {
                    float u = i / (dura * F);
                    fase = Mathf.Repeat(fase + Mathf.Lerp(f0, f1, u) * (1f + 0.10f * Mathf.Sin(u * 90f)) / F, 1f);
                    float cruda = (fase * 2f - 1f) * 0.7f + (float)(azar.NextDouble() * 2 - 1) * 0.45f;      // garganta rasposa
                    d[o + i] += boca.Paso(cruda) * Mathf.Sin(u * Mathf.PI) * 1.3f;
                }
            Burbujas(d, new System.Random(143), 1.30f, 1.0f, 70, 140f, 620f, 0.30f);
            return d;
        }, false);

        /// Un trago: «glup».
        public static AudioClip Tragar() => Clip("tragar", () =>
        {
            var d = new float[(int)(F * 0.42f)];
            foreach (var (t0, f, v) in new[] { (0.02f, 210f, 1f), (0.19f, 165f, 0.8f) })
            {
                float fase = 0;
                for (int i = 0, o = (int)(t0 * F); i < F * 0.17f && o + i < d.Length; i++)
                {
                    float u = i / (F * 0.17f);
                    fase += f * (1f + 1.5f * u * u) / F;
                    d[o + i] += Mathf.Sin(fase * 2 * Mathf.PI) * Mathf.Sin(u * Mathf.PI) * Mathf.Exp(-u * 1.5f) * v;
                }
            }
            return d;
        }, false);

        /// La bomba de agua: motor eléctrico con su vibración y el agua que empuja.
        public static AudioClip Motor() => Clip("motor", () =>
        {
            var d = new float[F * 3];
            var azar = new System.Random(98);
            float fase = 0, lp = 0;
            for (int i = 0; i < d.Length; i++)
            {
                float t = i / (float)F;
                fase += 58f * (1f + 0.004f * Mathf.Sin(t * 2f * Mathf.PI * 0.67f)) / F;
                lp += ((float)(azar.NextDouble() * 2 - 1) - lp) * 0.12f;
                float w = fase * 2f * Mathf.PI;
                d[i] = (Mathf.Sin(w) * 0.5f + Mathf.Sin(w * 2f) * 0.42f + Mathf.Sin(w * 4f + 0.7f) * 0.22f + Mathf.Sin(w * 7f) * 0.09f) * (0.85f + 0.15f * Mathf.Sin(t * 2f * Mathf.PI * 11.7f)) + lp * 0.45f;
            }
            return d;
        }, true);

        /// El motor que agarra vuelo: un tirón, el zumbido que sube y el agua que entra al tubo.
        public static AudioClip Arranque() => Clip("arranque", () =>
        {
            var d = new float[(int)(F * 1.6f)];
            var azar = new System.Random(99);
            Golpe(d, 0.005f, 1f, new[] { (95f, 16f, 0.9f), (410f, 45f, 0.5f), (1250f, 90f, 0.3f) }, 0.6f, azar);
            float fase = 0;
            for (int i = 0; i < d.Length; i++)
            {
                float t = i / (float)F;
                fase += Mathf.Lerp(16f, 58f, Mathf.Clamp01(t / 1.3f)) / F;
                float w = fase * 2f * Mathf.PI;
                d[i] += (Mathf.Sin(w * 2f) * 0.4f + Mathf.Sin(w * 4f) * 0.25f) * Mathf.Clamp01(t / 0.1f) * Mathf.Clamp01((1.6f - t) / 0.4f) * 0.7f;
            }
            Burbujas(d, azar, 0.5f, 0.9f, 26, 140f, 520f, 0.35f);
            return d;
        }, false);

        static float[] Soplo(float seg, float brillo, int semilla, Func<float, float> forma)
        {
            var d = new float[(int)(F * seg)];
            var azar = new System.Random(semilla);
            var b = new Pasabanda(); b.Ajustar(brillo, 0.8f);
            for (int i = 0; i < d.Length; i++) d[i] = b.Paso((float)(azar.NextDouble() * 2 - 1)) * forma(i / (float)F);
            return d;
        }

        /// Vapor o extintor: sale con fuerza y se va acabando.
        public static AudioClip Vapor() => Clip("vapor", () => Soplo(2.2f, 5200f, 101, t => Mathf.Clamp01(t / 0.03f) * Mathf.Exp(-t * 1.5f)), false);

        /// El quemador al prender: «fuuum».
        public static AudioClip Encendido() => Clip("encendido", () => Soplo(1.1f, 260f, 102, t => Mathf.Clamp01(t / 0.12f) * Mathf.Exp(-t * 3.4f) * 1.6f), false);

        /// Fuego de la caldera, parejo y grave.
        public static AudioClip Fuego() => Clip("fuego", () => Soplo(4f, 190f, 103, t => 0.75f + 0.25f * Mathf.Sin(t * 2f * Mathf.PI * 5.5f) * Mathf.Sin(t * 2f * Mathf.PI * 0.75f)), true);

        /// Aspas del extractor.
        public static AudioClip Aspas() => Clip("aspas", () => Soplo(2f, 420f, 104, t => 0.45f + 0.55f * Mathf.Pow(Mathf.Abs(Mathf.Sin(t * Mathf.PI * 14f)), 3f)), true);

        /// Válvula de seguridad: silbato de tren chiquito.
        public static AudioClip Silbato() => Clip("silbato", () =>
        {
            var d = Soplo(2.8f, 3600f, 105, t => Mathf.Clamp01(t / 0.05f) * Mathf.Clamp01((2.8f - t) / 0.8f) * 0.35f);
            float a = 0, b = 0;
            for (int i = 0; i < d.Length; i++)
            {
                float t = i / (float)F, sube = Mathf.Lerp(0.82f, 1f, Mathf.Clamp01(t / 0.25f)) * (1f + 0.006f * Mathf.Sin(t * 2f * Mathf.PI * 7f)), env = Mathf.Clamp01(t / 0.08f) * Mathf.Clamp01((2.8f - t) / 0.9f);
                a += 1480f * sube / F; b += 1865f * sube / F;
                d[i] += (Mathf.Sin(a * 2f * Mathf.PI) + Mathf.Sin(b * 2f * Mathf.PI) * 0.8f) * env * 0.4f;
            }
            return d;
        }, false);

        /// Zumbido de transformador: 120 Hz y sus armónicas.
        public static AudioClip Zumbido() => Clip("zumbido", () =>
        {
            var d = new float[F * 2];
            for (int i = 0; i < d.Length; i++) { float w = i / (float)F * 2f * Mathf.PI * 60f; d[i] = Mathf.Sin(w * 2f) * 0.7f + Mathf.Sin(w * 4f) * 0.35f + Mathf.Sin(w * 6f) * 0.22f + Mathf.Sin(w * 10f) * 0.10f; }
            return d;
        }, true);

        /// Toque: chispazo y tres rebotes.
        public static AudioClip Chispa() => Clip("chispa", () =>
        {
            var azar = new System.Random(106);
            return Soplo(0.9f, 3900f, 107, t => (Mathf.Repeat(t, 0.23f) < 0.11f ? 1f : 0.05f) * (azar.NextDouble() < 0.4 ? 1.5f : 0.2f) * Mathf.Exp(-t * 2.6f));
        }, false);

        /// Golpe en una carcasa hueca de metal.
        public static AudioClip Golpazo() => Clip("golpazo", () =>
        {
            var d = new float[(int)(F * 1.1f)];
            Golpe(d, 0.003f, 1f, new[] { (172f, 5f, 0.8f), (389f, 7f, 0.6f), (701f, 10f, 0.4f), (1240f, 16f, 0.25f) }, 0.5f, new System.Random(108));
            return d;
        }, false);

        /// Volante oxidado: rechina a tirones.
        public static AudioClip Rechinido() => Clip("rechinido", () =>
        {
            var d = new float[(int)(F * 1.3f)];
            var azar = new System.Random(109);
            float fase = 0, tiembla = 0;
            for (int i = 0; i < d.Length; i++)
            {
                float t = i / (float)F, u = Mathf.Repeat(t, 0.42f) / 0.42f;
                tiembla += ((float)(azar.NextDouble() * 2 - 1) - tiembla) * 0.05f;
                fase += (620f + 380f * u + 240f * tiembla) / F;
                float s = Mathf.Repeat(fase, 1f) * 2f - 1f;
                d[i] = (s * 0.4f + Mathf.Sin(fase * 2f * Mathf.PI) * 0.6f) * Mathf.Sin(u * Mathf.PI) * (0.6f + 0.4f * Mathf.Sin(t * 2f * Mathf.PI * 47f)) * Mathf.Clamp01((1.3f - t) / 0.15f);
            }
            return d;
        }, false);

        /// Agua que se devuelve por el filtro.
        public static AudioClip Gorgoteo() => Clip("gorgoteo", () =>
        {
            var d = Soplo(3.4f, 700f, 110, t => Mathf.Clamp01(t / 0.3f) * Mathf.Clamp01((3.4f - t) / 0.8f) * 0.5f);
            Burbujas(d, new System.Random(111), 0.1f, 3.0f, 170, 120f, 560f, 0.34f);
            return d;
        }, false);

        /// Música del radio del cuarto de máquinas: una cumbia sencilla compuesta para el juego, con sonido de bocina chica.
        public static AudioClip Cumbia() => Clip("cumbia", () =>
        {
            const float paso = 0.165f;                             // semicorchea a unos 91 golpes por minuto
            int[] bajo = { 45, 0, 0, 0, 52, 0, 45, 0, 43, 0, 0, 0, 50, 0, 43, 0, 41, 0, 0, 0, 48, 0, 41, 0, 40, 0, 0, 0, 47, 0, 40, 0 };
            int[] canto = { 69, 0, 72, 0, 76, 0, 74, 72, 71, 0, 74, 0, 79, 0, 0, 0, 77, 0, 76, 0, 72, 0, 69, 0, 68, 0, 71, 0, 76, 0, 0, 0 };
            var d = new float[(int)(F * paso * 64)];
            var azar = new System.Random(112);
            void Nota(int cual, int midi, float dura, float nivel, bool acordeon)
            {
                float f = 440f * Mathf.Pow(2f, (midi - 69) / 12f), fase = 0;
                for (int i = 0, o = (int)(cual * paso * F); i < dura * F && o + i < d.Length; i++)
                {
                    float t = i / (float)F;
                    fase += f / F;
                    float p = Mathf.Repeat(fase, 1f), y = acordeon ? (p < 0.5f ? 0.5f : -0.5f) + (Mathf.Repeat(fase * 1.006f, 1f) < 0.5f ? 0.4f : -0.4f) : Mathf.Sin(p * 2f * Mathf.PI) + 0.4f * Mathf.Sin(p * 4f * Mathf.PI);
                    d[o + i] += y * nivel * Mathf.Clamp01(t / 0.012f) * Mathf.Clamp01((dura - t) / 0.05f) * (acordeon ? 1f : Mathf.Exp(-t * 3f));
                }
            }
            for (int k = 0; k < 64; k++)
            {
                if (bajo[k % 32] > 0) Nota(k, bajo[k % 32], paso * 2.6f, 0.55f, false);
                if (canto[k % 32] > 0) Nota(k, canto[k % 32] + (k >= 32 && k % 32 > 23 ? 3 : 0), paso * 1.7f, 0.20f, true);
                // güiro: «chh, chi-chi»
                if (k % 4 != 1)
                    for (int i = 0, o = (int)(k * paso * F), n = (int)(F * (k % 4 == 0 ? 0.11f : 0.05f)); i < n && o + i < d.Length; i++)
                        d[o + i] += (float)(azar.NextDouble() * 2 - 1) * (i / (F / 95) % 2 == 0 ? 0.20f : 0.04f) * (1f - i / (float)n);
                if (k % 8 == 4) Golpe(d, k * paso, 0.45f, new[] { (210f, 22f, 0.8f), (330f, 30f, 0.4f) }, 0.3f, azar);
            }
            var chica = new Pasabanda(); chica.Ajustar(1150f, 0.6f);
            for (int i = 0; i < d.Length; i++) d[i] = chica.Paso(d[i]) + ((float)azar.NextDouble() - 0.5f) * 0.02f;
            return d;
        }, true);

        /// Caja registradora: el cajón y dos campanitas.
        public static AudioClip Caja() => Clip("caja", () =>
        {
            var d = new float[(int)(F * 0.8f)];
            var azar = new System.Random(97);
            Golpe(d, 0.01f, 0.7f, new[] { (420f, 80f, 0.8f), (1300f, 130f, 0.4f) }, 0.5f, azar);
            Golpe(d, 0.13f, 0.8f, new[] { (2093f, 9f, 0.6f), (4186f, 14f, 0.25f) }, 0.05f, azar);
            Golpe(d, 0.24f, 0.9f, new[] { (2637f, 7f, 0.6f), (5274f, 12f, 0.25f) }, 0.05f, azar);
            return d;
        }, false);

        /// Un cierre que baja, tela, y otro cierre que sube.
        static float[] CambioDeRopa()
        {
            var d = new float[(int)(F * 2.6f)];
            var azar = new System.Random(79);
            foreach (var (t0, dura, f0, f1) in new[] { (0.12f, 0.42f, 85f, 150f), (1.85f, 0.38f, 95f, 190f) })
            {
                float fase = 0, lp = 0;
                var diente = new Pasabanda();
                for (int i = 0; i < dura * F; i++)
                {
                    float u = i / (dura * F);
                    if (i % 64 == 0) diente.Ajustar(Mathf.Lerp(2300f, 4200f, u), 2.2f);
                    fase += Mathf.Lerp(f0, f1, u) / F;
                    lp += ((float)(azar.NextDouble() * 2 - 1) - lp) * 0.8f;
                    d[(int)(t0 * F) + i] += diente.Paso(lp) * (0.35f + 0.65f * Mathf.Exp(-Mathf.Repeat(fase, 1f) * 6f)) * Mathf.Clamp01(u / 0.08f) * Mathf.Clamp01((1f - u) / 0.08f) * 1.3f;
                }
            }
            var tela = Tela(1.2f, 4, 80);
            for (int i = 0; i < tela.Length; i++) d[(int)(0.58f * F) + i] += tela[i] * 0.55f;
            return d;
        }

        /// Roces de tela.
        static float[] Tela(float seg, int veces, int semilla)
        {
            var d = new float[(int)(F * seg)];
            var azar = new System.Random(semilla);
            float a = 0, b = 0;
            for (int i = 0; i < d.Length; i++)
            {
                float u = i / (float)d.Length;
                a += ((float)(azar.NextDouble() * 2 - 1) - a) * 0.42f;
                b += (a - b) * 0.06f;
                d[i] = (a - b) * Mathf.Pow(Mathf.Abs(Mathf.Sin(u * Mathf.PI * veces)), 1.6f) * Mathf.Clamp01((1f - u) * 12f);
            }
            return d;
        }

        /// Tecla del apagador: dos chasquidos de plástico muy juntos.
        public static AudioClip Interruptor() => Grabado("interruptor") ?? Clip("interruptor", () =>
        {
            var d = new float[(int)(F * 0.09f)];
            var azar = new System.Random(73);
            Golpe(d, 0.002f, 1f, new[] { (2100f, 210f, 0.8f), (3700f, 320f, 0.5f), (640f, 120f, 0.35f) }, 0.6f, azar);
            Golpe(d, 0.021f, 0.55f, new[] { (1700f, 230f, 0.8f), (3100f, 330f, 0.4f) }, 0.5f, azar);
            return d;
        }, false);

        /// Motorcito de la charola del DVD.
        public static AudioClip Charola() => Clip("charola", () =>
        {
            var d = new float[(int)(F * 0.62f)];
            var azar = new System.Random(74);
            float fase = 0, lp = 0;
            for (int i = 0; i < d.Length; i++)
            {
                float t = i / (float)F, env = Mathf.Clamp01(t / 0.05f) * Mathf.Clamp01((0.56f - t) / 0.05f);
                fase += (235f + 25f * Mathf.Sin(t * 9f)) / F;
                lp += ((float)(azar.NextDouble() * 2 - 1) - lp) * 0.25f;
                d[i] = (Mathf.Sin(fase * 2 * Mathf.PI) * 0.35f + Mathf.Sin(fase * 6 * Mathf.PI) * 0.15f + lp * 0.35f) * env;
            }
            Golpe(d, 0.565f, 0.8f, new[] { (520f, 110f, 0.8f), (1500f, 190f, 0.4f) }, 0.4f, azar);
            return d;
        }, false);

        const float DuraTimbre = 3.6f;

        /// Timbre moderno: cuatro notas de vibráfono, como las de un altavoz de escuela.
        public static AudioClip Timbre() => Clip("timbre", () =>
        {
            var d = new float[(int)(F * DuraTimbre)];
            foreach (var (t0, f, v) in new[] { (0.02f, 659.3f, 0.9f), (0.50f, 523.3f, 0.85f), (0.98f, 587.3f, 0.9f), (1.46f, 392.0f, 1f) })
            {
                int o = (int)(t0 * F);
                for (int i = 0; o + i < d.Length; i++)
                {
                    float t = i / (float)F, w = 2f * Mathf.PI * f * t;
                    // cada barra: su nota, la cuarta armónica que se apaga pronto y el golpe del macillo
                    float y = Mathf.Sin(w) * Mathf.Exp(-t * 1.9f) * (1f + 0.10f * Mathf.Sin(t * 2f * Mathf.PI * 5.2f)) + Mathf.Sin(w * 3.98f) * Mathf.Exp(-t * 7f) * 0.28f + Mathf.Sin(w * 9.1f) * Mathf.Exp(-t * 38f) * 0.16f;
                    d[o + i] += y * v * Mathf.Clamp01(t / 0.002f) * Mathf.Clamp01((DuraTimbre - t0 - t) / 0.3f);
                }
            }
            return Eco(d, 0.083f, 0.22f);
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
        /// La campanita de las notificaciones: dos notas que se apagan.
        public static AudioClip Campanilla() => Grabado("campanilla") ?? Clip("campanilla", () =>
        {
            var d = new float[(int)(F * 0.7f)];
            for (int i = 0; i < d.Length; i++)
            {
                float t = i / (float)F, u = t - 0.11f;
                d[i] = Mathf.Sin(t * 2f * Mathf.PI * 1318f) * Mathf.Exp(-t * 11f) * 0.5f + (u > 0f ? Mathf.Sin(u * 2f * Mathf.PI * 1760f) * Mathf.Exp(-u * 8f) * 0.6f : 0f);
                d[i] *= Mathf.Clamp01(t / 0.003f);
            }
            return d;
        }, false);

        /// Se quedó sin aire después de correr.
        public static AudioClip Jadeo() => Grabado("jadeo") ?? Clip("jadeo", () => Soplo(2.4f, 1500f, 141, t => Mathf.Pow(Mathf.Abs(Mathf.Sin(t * Mathf.PI * 2.5f)), 2f) * Mathf.Exp(-t * 0.7f) * 0.8f), false);

        /// Silbato de maestra: agudo, con la bolita que lo hace temblar. Dos pitidos cortos.
        public static AudioClip SilbatoDeMaestra() => Clip("silbato_maestra", () =>
        {
            var d = new float[(int)(F * 0.75f)];
            var azar = new System.Random(151);
            float fase = 0f;
            for (int i = 0; i < d.Length; i++)
            {
                float t = i / (float)F, u = t < 0.20f ? t / 0.20f : t > 0.30f && t < 0.72f ? (t - 0.30f) / 0.42f : -1f;
                fase += (2950f + 130f * Mathf.Sin(t * 2f * Mathf.PI * 38f)) / F;
                if (u < 0f) continue;
                float forma = Mathf.Clamp01(u * 14f) * Mathf.Clamp01((1f - u) * 9f) * (0.62f + 0.38f * Mathf.Sin(t * 2f * Mathf.PI * 38f));
                d[i] = (Mathf.Sin(fase * 2f * Mathf.PI) + 0.28f * Mathf.Sin(fase * 4f * Mathf.PI) + 0.16f * (float)(azar.NextDouble() * 2 - 1)) * forma;
            }
            return Eco(d, 0.11f, 0.28f);
        }, false);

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

        /// Tres toquidos con los nudillos.
        public static AudioClip Toquidos() => Grabado("toquidos") ?? Clip("toquidos", () =>
        {
            var d = new float[(int)(F * 0.8f)];
            var azar = new System.Random(131);
            foreach (float t0 in new[] { 0.01f, 0.22f, 0.43f }) Golpe(d, t0, 1f, new[] { (210f, 38f, 1f), (520f, 70f, 0.6f), (1300f, 160f, 0.25f) }, 0.5f, azar);
            return d;
        }, false);

        /// Puerta de lámina: el pestillo y la hoja que vibra.
        public static AudioClip PuertaDeMueble() => Grabado("casillero") ?? Clip("casillero", () =>
        {
            var d = new float[(int)(F * 0.55f)];
            var azar = new System.Random(132);
            Golpe(d, 0.005f, 0.9f, new[] { (1450f, 75f, 0.7f), (2650f, 120f, 0.5f), (480f, 30f, 0.5f) }, 0.6f, azar);
            Golpe(d, 0.12f, 0.6f, new[] { (175f, 14f, 0.9f), (365f, 18f, 0.6f), (820f, 26f, 0.35f) }, 0.3f, azar);
            return d;
        }, false);

        /// Sirena de la alberca: dos tonos que se alternan, con su bocina rasposa.
        public static AudioClip Emergencia() => Clip("emergencia_alberca", () =>
        {
            int n = (int)(F * 1.2f);
            var d = new float[n];
            float fase = 0f;
            for (int i = 0; i < n; i++)
            {
                float t = i / (float)F, f = t % 1.2f < 0.6f ? 780f : 585f;
                fase += 2f * Mathf.PI * f / F;
                float s = Mathf.Sin(fase) + 0.45f * Mathf.Sin(fase * 2f) + 0.30f * Mathf.Sin(fase * 3f);
                d[i] = (float)System.Math.Tanh(s * 1.8f) * (0.85f + 0.15f * Mathf.Sin(t * 2f * Mathf.PI * 27f));
            }
            return d;
        }, true);

        // ------------------------------------------------------------ el pozo

        static readonly System.Random azarPozo = new(815);
        /// Golpe metálico desde muy abajo.
        public static AudioClip GolpeDelPozo() => Clip($"pozo_golpes_{azarPozo.Next(3)}", () =>
        {
            var d = new float[(int)(F * 2.6f)];
            Golpe(d, 0.02f, 0.9f, new[] { (96f, 3.2f, 1f), (187f, 4.5f, 0.55f), (311f, 7f, 0.25f) }, 0.06f, new System.Random(816));
            return Eco(d, 0.23f, 0.46f);
        }, false);

        public static AudioClip BurbujasDelPozo() => Clip("pozo_burbujas", () =>
        {
            var d = new float[(int)(F * 3.6f)];
            Burbujas(d, new System.Random(817), 0.2f, 3.1f, 46, 70f, 260f, 0.5f);
            return Eco(d, 0.17f, 0.40f);
        }, false);

        /// Algo que se arrastra por dentro de un tubo.
        public static AudioClip RaspaElPozo() => Clip("pozo_raspa", () => Eco(Soplo(2.2f, 900f, 818, t => Mathf.Pow(Mathf.Abs(Mathf.Sin(t * 5.2f)), 3f) * Mathf.Clamp01(t / 0.2f) * Mathf.Clamp01((2.2f - t) / 0.5f)), 0.13f, 0.5f), false);

        public static AudioClip TuberiaQueRespira() => Clip("pozo_tuberia", () => Eco(Soplo(6f, 320f, 819, t => 0.25f + 0.75f * Mathf.Pow(0.5f + 0.5f * Mathf.Sin(t * 2f * Mathf.PI / 3f), 2f)), 0.21f, 0.35f), true);

        /// Un tarareo muy bajito, con eco de cisterna: cinco notas que no acaban de resolver.
        public static AudioClip CantoDelPozo() => Clip("pozo_canto", () =>
        {
            float[] notas = { 293.7f, 349.2f, 329.6f, 261.6f, 277.2f };
            const float Cada = 2.4f;
            var d = new float[(int)(F * Cada * notas.Length)];
            float fase = 0f, f = notas[0];
            for (int i = 0; i < d.Length; i++)
            {
                float t = i / (float)F, u = t % Cada / Cada;
                f = Mathf.Lerp(f, notas[Mathf.Min(notas.Length - 1, (int)(t / Cada))], 6f / F);
                fase += 2f * Mathf.PI * f * (1f + 0.009f * Mathf.Sin(t * 31f)) / F;
                d[i] = (Mathf.Sin(fase) + 0.22f * Mathf.Sin(fase * 2f) + 0.07f * Mathf.Sin(fase * 3f)) * Mathf.Pow(Mathf.Sin(u * Mathf.PI), 0.7f);
            }
            return Eco(d, 0.31f, 0.52f);
        }, true);

        public static AudioClip Candado() => Grabado("candado") ?? Clip("candado", () =>
        {
            var d = new float[(int)(F * 0.4f)];
            var azar = new System.Random(133);
            foreach (float t0 in new[] { 0.01f, 0.11f, 0.19f }) Golpe(d, t0, 0.8f, new[] { (2300f, 90f, 0.8f), (3900f, 140f, 0.5f), (900f, 80f, 0.3f) }, 0.4f, azar);
            return d;
        }, false);

        public static AudioClip Rociada() => Grabado("perfume") ?? Clip("rociada", () => Soplo(0.45f, 6200f, 134, t => Mathf.Clamp01(t / 0.02f) * Mathf.Exp(-t * 8f)), false);

        /// Bisagra y pestillo de una puerta.
        public static AudioClip Puerta(bool abre = true) => Grabado(abre ? "puerta_abre" : "puerta_cierra") ?? Grabado("puerta") ?? Clip("puerta", () =>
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

        /// Pasos de la maestra: tacón y, casi enseguida, la punta. Cuatro distintos por superficie.
        public const int VariantesPaso = 4;

        static bool Dura(Superficie s) => s is Superficie.Piso or Superficie.Azulejo or Superficie.Madera;

        public static AudioClip Paso(Superficie s, int cual, bool descalza = false)
        {
            string archivo = descalza && Dura(s) ? "descalza" : s switch { Superficie.Azulejo => "tacon_azulejo", Superficie.Madera => "tacon_madera", Superficie.Piso => "tacon", _ => "paso_" + s.ToString().ToLowerInvariant() };
            if ((Grabados(archivo) ?? (!descalza && Dura(s) ? Grabados("tacon") : null)) is { } g) return g[cual % g.Length];
            return Clip($"paso_{s}_{cual}{(descalza ? "_pie" : "")}", () => descalza && Dura(s) ? PieDescalzo(cual) : GenerarPaso(s, cual), false);
        }

        public static float[] GenerarPaso(Superficie s, int cual)
        {
            var azar = new System.Random(310 + (int)s * 17 + cual);
            float Vario(float x, float cuanto) => x * (1f + cuanto * (float)(azar.NextDouble() * 2 - 1));
            var d = new float[(int)(F * (Dura(s) ? 0.26f : 0.20f))];
            if (Dura(s))
            {
                // la tapa del tacón es chica y dura: un chasquido corto con varios modos; el piso le pone el cuerpo
                (float f, float cae, float nivel)[] modos = s switch
                {
                    Superficie.Madera => new[] { (185f, 42f, 0.95f), (410f, 60f, 0.8f), (980f, 120f, 0.55f), (2250f, 230f, 0.30f) },
                    Superficie.Azulejo => new[] { (240f, 75f, 0.40f), (1480f, 105f, 0.85f), (2750f, 150f, 0.75f), (4700f, 240f, 0.45f) },
                    _ => new[] { (170f, 60f, 0.55f), (1120f, 110f, 0.85f), (2150f, 165f, 0.65f), (3900f, 260f, 0.35f) },
                };
                for (int i = 0; i < modos.Length; i++) modos[i].f = Vario(modos[i].f, 0.07f);
                Golpe(d, 0.003f, 1f, modos, 0.55f, azar);
                for (int i = 0; i < modos.Length; i++) modos[i] = (modos[i].f * 0.78f, modos[i].cae * 1.25f, modos[i].nivel);
                Golpe(d, Vario(0.088f, 0.12f), Vario(0.30f, 0.25f), modos, 0.9f, azar);
                return s == Superficie.Azulejo ? Eco(Eco(d, 0.027f, 0.22f), 0.041f, 0.16f) : Eco(d, 0.023f, 0.10f);
            }
            // en lo blando el tacón se hunde: golpe sordo y el roce del pasto, la arena o el agua
            float lp = 0, previo = 0, corte = s == Superficie.Arena ? 0.38f : s == Superficie.Agua ? 0.5f : 0.7f, cae = Vario(s == Superficie.Agua ? 17f : 24f, 0.2f);
            float golpe = Vario(s == Superficie.Agua ? 150f : 95f, 0.12f);
            for (int i = 0; i < d.Length; i++)
            {
                float t = i / (float)F;
                lp += ((float)(azar.NextDouble() * 2 - 1) - lp) * corte;
                float roce = s == Superficie.Arena ? lp * (azar.NextDouble() < 0.4 ? 1f : 0.45f) : (lp - previo) * 1.6f;
                previo = lp;
                d[i] = roce * Mathf.Exp(-t * cae) * Mathf.Clamp01(t / 0.012f) + Mathf.Sin(t * 2 * Mathf.PI * golpe) * Mathf.Exp(-t * 48f) * 0.55f;
            }
            return d;
        }

        /// Pie descalzo en piso duro: palmada suave, sin chasquido.
        static float[] PieDescalzo(int cual)
        {
            var d = new float[(int)(F * 0.18f)];
            var azar = new System.Random(410 + cual);
            float lp = 0;
            for (int i = 0; i < d.Length; i++)
            {
                float t = i / (float)F;
                lp += ((float)(azar.NextDouble() * 2 - 1) - lp) * 0.16f;
                d[i] = lp * Mathf.Exp(-t * 46f) * Mathf.Clamp01(t / 0.003f) * 1.6f + Mathf.Sin(t * 2 * Mathf.PI * (112f + cual * 7f)) * Mathf.Exp(-t * 50f) * 0.5f;
            }
            return d;
        }

        /// Golpe seco: suma de modos que se apagan (frecuencia, caída, nivel) más el chasquido del contacto.
        static void Golpe(float[] d, float t0, float fuerza, (float f, float cae, float nivel)[] modos, float chasquido, System.Random azar)
        {
            int o = (int)(t0 * F);
            for (int i = 0; o + i < d.Length; i++)
            {
                float t = i / (float)F, y = (float)(azar.NextDouble() * 2 - 1) * Mathf.Exp(-t * 850f) * chasquido;
                foreach (var m in modos) y += Mathf.Sin(t * 2 * Mathf.PI * m.f) * Mathf.Exp(-t * m.cae) * m.nivel;
                d[o + i] += y * fuerza * Mathf.Clamp01(t / 0.0006f);
            }
        }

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
