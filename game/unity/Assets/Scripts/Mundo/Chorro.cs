using UnityEngine;

namespace Nbp
{
    /// <summary>
    /// Agua que cae de verdad: el chorro de una llave (se adelgaza al acelerar, tiembla y salpica donde pega) o la lluvia de una regadera
    /// (hilos y gotas que se abren, caen y brincan en el piso, con el charquito rumbo a la coladera). Todo va en una sola malla.
    /// </summary>
    public class Chorro : MonoBehaviour
    {
        const float G = 9.8f;
        const int Anillos = 14, Gajos = 9;

        float caida, radio;
        bool regadera;
        int hilos, salpicones;
        Mesh malla;
        Vector3[] v, n;
        float[] fase, giro, lejos;
        float abierto, cerrado = -99f;
        Transform charco;
        bool corre;
        /// Con qué fuerza sale hacia adelante (una boca en la pared): cae en arco.
        Vector3 empuje;

        /// Hasta dónde cae: el agua que ya hay abajo sube o baja.
        public void Hasta(float cuanto, Vector3 haciaAdelante)
        {
            caida = Mathf.Max(0.05f, cuanto);
            empuje = transform.InverseTransformDirection(haciaAdelante);
            malla.bounds = new Bounds(Vector3.down * (caida / 2f) + empuje * 0.3f, new Vector3(2.4f, caida + 0.4f, 2.4f));
        }

        public static Chorro Crear(Transform padre, Vector3 salida, float caida, float radio, bool regadera, Material agua, Material mojado)
        {
            var go = new GameObject(regadera ? "lluvia" : "chorro", typeof(MeshFilter), typeof(MeshRenderer));
            go.transform.position = salida;
            go.transform.SetParent(padre, true);
            var c = go.AddComponent<Chorro>();
            (c.caida, c.radio, c.regadera) = (caida, radio, regadera);
            c.hilos = regadera ? 190 : 0;
            c.salpicones = regadera ? 90 : 26;
            var r = go.GetComponent<MeshRenderer>();
            r.sharedMaterial = agua;
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            c.Armar();
            if (regadera) c.charco = Mojado(go.transform, salida + Vector3.down * (caida - 0.006f), mojado);
            go.SetActive(false);
            return c;
        }

        /// Cuánto ha caído una gota a los t segundos si sale con esa velocidad.
        public static float Caida(float v0, float t) => v0 * t + 0.5f * G * t * t;
        /// Cuánto tarda en caer esa distancia.
        public static float Tarda(float v0, float altura) => (Mathf.Sqrt(v0 * v0 + 2f * G * altura) - v0) / G;
        /// El mismo caudal en menos espacio: mientras más rápido va, más delgado.
        public static float Grosor(float radio, float v0, float y) => radio * Mathf.Sqrt(v0 / Mathf.Sqrt(v0 * v0 + 2f * G * y));

        public void Abrir(bool si)
        {
            if (si == corre) return;
            corre = si;
            if (si) { abierto = Time.time; gameObject.SetActive(true); }
            else cerrado = Time.time;
        }

        void Armar()
        {
            int tubo = regadera ? 0 : Anillos * Gajos, sueltas = hilos + salpicones;
            v = new Vector3[tubo + sueltas * 4];
            n = new Vector3[v.Length];
            var t = new int[(regadera ? 0 : (Anillos - 1) * Gajos * 6) + sueltas * 6];
            int k = 0;
            for (int i = 0; i < Anillos - 1 && !regadera; i++)
                for (int j = 0; j < Gajos; j++)
                {
                    int a = i * Gajos + j, b = i * Gajos + (j + 1) % Gajos;
                    foreach (int q in new[] { a, b, a + Gajos, b, b + Gajos, a + Gajos }) t[k++] = q;
                }
            for (int i = 0; i < sueltas; i++)
            {
                int b = tubo + i * 4;
                foreach (int q in new[] { b, b + 1, b + 2, b, b + 2, b + 3 }) t[k++] = q;
            }
            fase = new float[sueltas]; giro = new float[sueltas]; lejos = new float[sueltas];
            for (int i = 0; i < sueltas; i++) { fase[i] = Random.value; giro[i] = Random.value * Mathf.PI * 2f; lejos[i] = Mathf.Sqrt(Random.value); }
            malla = new Mesh { name = "agua" };
            malla.MarkDynamic();
            malla.vertices = v; malla.normals = n; malla.triangles = t;
            malla.bounds = new Bounds(Vector3.down * (caida / 2f), new Vector3(0.9f, caida + 0.4f, 0.9f));
            GetComponent<MeshFilter>().sharedMesh = malla;
        }

        static Transform Mojado(Transform padre, Vector3 donde, Material m)
        {
            const int g = 28;
            var v = new Vector3[g + 1]; var nn = new Vector3[g + 1]; var t = new int[g * 3];
            nn[g] = Vector3.up;
            for (int i = 0; i < g; i++)
            {
                float a = i * Mathf.PI * 2f / g, r = 0.34f * (1f + 0.13f * Mathf.Sin(a * 3f + 1f) + 0.08f * Mathf.Sin(a * 7f));
                v[i] = new Vector3(Mathf.Cos(a) * r, 0, Mathf.Sin(a) * r);
                nn[i] = Vector3.up;
                t[i * 3] = g; t[i * 3 + 1] = (i + 1) % g; t[i * 3 + 2] = i;
            }
            var go = new GameObject("mojado", typeof(MeshFilter), typeof(MeshRenderer));
            go.transform.position = donde;
            go.transform.SetParent(padre, true);
            go.GetComponent<MeshFilter>().mesh = new Mesh { vertices = v, normals = nn, triangles = t };
            var r2 = go.GetComponent<MeshRenderer>();
            r2.sharedMaterial = m;
            r2.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            return go.transform;
        }

        void OnDestroy() { if (malla != null) Destroy(malla); }

        void LateUpdate()
        {
            float t = Time.time, v0 = regadera ? 1.9f : 0.75f, tarda = Tarda(v0, caida);
            float van = t - abierto, faltan = corre ? 99f : tarda - (t - cerrado);      // al cerrar, lo que ya salió termina de caer
            if (!corre && faltan < -0.35f) { gameObject.SetActive(false); return; }
            var cam = Camera.main;
            var ojo = cam != null ? transform.InverseTransformPoint(cam.transform.position) : Vector3.forward;
            int k = 0;
            if (!regadera)
            {
                float cabeza = Mathf.Min(caida, Caida(v0, van)), cola = corre ? 0f : Mathf.Min(caida, Caida(v0, t - cerrado));
                for (int i = 0; i < Anillos; i++)
                {
                    float y = Mathf.Lerp(cola, Mathf.Max(cola, cabeza), i / (Anillos - 1f)), r = Grosor(radio, v0, y);
                    var c = new Vector3(Mathf.Sin(t * 13f + y * 22f), 0, Mathf.Cos(t * 11f + y * 19f)) * (0.0012f * y / caida) + empuje * Tarda(v0, y);
                    for (int j = 0; j < Gajos; j++)
                    {
                        float a = j * Mathf.PI * 2f / Gajos;
                        var d = new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a));
                        v[k] = c + d * (r * (1f + 0.16f * Mathf.Sin(a * 2f + y * 70f - t * 31f) + 0.08f * Mathf.Sin(a * 3f - y * 45f + t * 23f))) + Vector3.down * y;
                        n[k++] = d;
                    }
                }
            }
            for (int i = 0; i < hilos + salpicones; i++)
            {
                var d = new Vector3(Mathf.Cos(giro[i]), 0, Mathf.Sin(giro[i]));
                Vector3 p, va;
                float ancho;
                bool viva;
                if (i < hilos)
                {
                    // cada hilo sale de su agujero, se abre un poco y se estira conforme cae
                    float edad = Mathf.Repeat(t / tarda + fase[i], 1f) * tarda;
                    va = d * (lejos[i] * 0.30f) + Vector3.down * (v0 + G * edad);
                    p = d * (lejos[i] * radio) + d * (lejos[i] * 0.30f * edad) + Vector3.down * Caida(v0, edad);
                    ancho = 0.0024f + 0.0022f * fase[(i * 7) % hilos];
                    viva = edad < van && edad > (corre ? -1f : t - cerrado);
                }
                else
                {
                    // brincan donde pega el agua
                    const float vida = 0.30f;
                    float edad = Mathf.Repeat(t / vida + fase[i], 1f) * vida, grande = radio > 0.05f ? 3.4f : 1f, sube = regadera ? 0.6f + 0.7f * fase[i] : (0.35f + 0.4f * fase[i]) * Mathf.Sqrt(grande);
                    float fuera = regadera ? lejos[i] * (radio + 0.30f * tarda) : grande > 1f ? lejos[i] * radio : 0f;
                    va = d * (regadera ? 0.35f : 0.22f) + Vector3.up * (sube - G * edad);
                    p = d * (fuera + (regadera ? 0.35f : 0.22f * grande) * edad) + Vector3.up * (sube * edad - 0.5f * G * edad * edad - caida) + empuje * tarda;
                    ancho = regadera ? 0.0050f : 0.0030f * grande;
                    viva = van > tarda && faltan > 0f && p.y > -caida - 0.004f;
                }
                var lado = Vector3.Cross(va, ojo - p).normalized * ancho;
                var largo = va * (i < hilos ? 0.017f : 0.009f);
                var cara = (ojo - p).normalized;
                if (!viva) { lado = largo = Vector3.zero; }
                v[k] = p - lado; v[k + 1] = p - largo; v[k + 2] = p + lado; v[k + 3] = p + largo;      // gota: rombo estirado hacia donde va
                n[k] = n[k + 1] = n[k + 2] = n[k + 3] = cara;
                k += 4;
            }
            malla.vertices = v;
            malla.normals = n;
            if (charco != null) charco.localScale = Vector3.one * Mathf.Clamp01((van - tarda) / 2.5f) * (1f + 0.015f * Mathf.Sin(t * 9f));
        }
    }
}
