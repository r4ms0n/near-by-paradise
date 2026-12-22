using UnityEngine;

namespace Nbp
{
    /// <summary>
    /// El agua de una taza. Quieta es un espejo; al jalar la palanca entra por el borde y escurre en espiral, sube un poco, se hace el
    /// remolino, el sifón se la traga de golpe y vuelve a llenarse despacio. La forma sigue el interior de la taza que se modela en kinder.py.
    /// </summary>
    public class AguaTaza : MonoBehaviour
    {
        // interior de la taza a escala 1: altura, medio ancho, medio largo y cuánto se recorre el centro hacia el frente
        static readonly Vector4[] Perfil = { new(0.200f, 0.043f, 0.053f, 0.02f), new(0.250f, 0.073f, 0.098f, 0.03f), new(0.310f, 0.115f, 0.155f, 0.045f), new(0.375f, 0.140f, 0.189f, 0.05f), new(0.402f, 0.153f, 0.205f, 0.05f) };
        public const float Reposo = 0.284f, Vacio = 0.206f;

        /// Momentos de la descarga, en segundos: entra el agua, remolino, se la traga, y termina de llenarse.
        public const float Entra = 0.45f, Traga = 2.5f, Seco = 3.1f, Lleno = 7.0f;

        const int Aros = 11, Gajos = 30, Hilos = 60, Tramos = 6;
        Mesh agua, cortina;
        Vector3[] v, n, vc, nc;
        GameObject hilos;
        float escala = 1f, inicio = -99f;
        bool quieta;
        readonly float[] azar = new float[Hilos];

        /// Altura del agua (a escala 1) según los segundos desde que se jaló la palanca.
        public static float Nivel(float t)
        {
            if (t < 0f || t >= Lleno) return Reposo;
            if (t < Entra) return Mathf.Lerp(Reposo, Reposo + 0.020f, Mathf.SmoothStep(0, 1, t / Entra));
            if (t < Traga) return Mathf.Lerp(Reposo + 0.020f, Reposo - 0.028f, Mathf.SmoothStep(0, 1, (t - Entra) / (Traga - Entra)));
            if (t < Seco) return Mathf.Lerp(Reposo - 0.028f, Vacio, Mathf.Pow((t - Traga) / (Seco - Traga), 1.6f));
            return Mathf.Lerp(Vacio, Reposo, Mathf.SmoothStep(0, 1, (t - Seco) / (Lleno - Seco)));
        }

        /// Fuerza del remolino, de 0 a 1.
        public static float Giro(float t) => t < 0 || t > Seco ? 0f : Mathf.SmoothStep(0, 1, t / 0.9f) * (1f - Mathf.SmoothStep(0, 1, (t - Traga) / (Seco - Traga)));

        /// Medio ancho, medio largo y centro de la taza a esa altura.
        public static Vector3 Seccion(float y)
        {
            for (int i = 0; i < Perfil.Length - 1; i++)
                if (y <= Perfil[i + 1].x) { var p = Vector4.Lerp(Perfil[i], Perfil[i + 1], Mathf.InverseLerp(Perfil[i].x, Perfil[i + 1].x, y)); return new Vector3(p.y, p.z, p.w); }
            var u = Perfil[^1];
            return new Vector3(u.y, u.z, u.w);
        }

        public float Tiempo => Time.time - inicio;
        /// Altura de la superficie ahí, en el mundo (el papel flota en ella).
        public float Superficie(float radio01) => transform.position.y + (Nivel(Tiempo) - Reposo) * escala - Embudo(radio01, Giro(Tiempo)) * escala;

        static float Embudo(float r, float giro) => giro * 0.050f * Mathf.Exp(-Mathf.Pow(r / 0.30f, 2f));

        /// `centro` = punto «inodoro_…» del modelo: la superficie del agua en reposo.
        public static AguaTaza Crear(Transform centro, Material superficie, Material corriente)
        {
            var go = new GameObject("agua_taza", typeof(MeshFilter), typeof(MeshRenderer));
            go.transform.SetPositionAndRotation(centro.position, Quaternion.identity);
            go.transform.SetParent(centro, true);
            var a = go.AddComponent<AguaTaza>();
            a.escala = centro.position.y / Reposo;                  // las de niños son más chicas
            a.Armar(superficie, corriente);
            return a;
        }

        void Armar(Material superficie, Material corriente)
        {
            for (int i = 0; i < Hilos; i++) azar[i] = Random.value;
            v = new Vector3[1 + Aros * Gajos]; n = new Vector3[v.Length];
            var t = new System.Collections.Generic.List<int>();
            for (int g = 0; g < Gajos; g++)
            {
                int s = (g + 1) % Gajos;
                t.AddRange(new[] { 0, 1 + s, 1 + g });
                for (int a = 0; a < Aros - 1; a++) { int p = 1 + a * Gajos + g, q = 1 + a * Gajos + s; t.AddRange(new[] { p, q, p + Gajos, q, q + Gajos, p + Gajos }); }
            }
            agua = new Mesh { name = "agua_taza" };
            agua.MarkDynamic();
            agua.vertices = v; agua.triangles = t.ToArray();
            GetComponent<MeshFilter>().sharedMesh = agua;
            Vestir(gameObject, superficie);

            vc = new Vector3[Hilos * (Tramos + 1) * 2]; nc = new Vector3[vc.Length];
            var tc = new System.Collections.Generic.List<int>();
            for (int h = 0; h < Hilos; h++)
                for (int k = 0; k < Tramos; k++) { int p = (h * (Tramos + 1) + k) * 2; tc.AddRange(new[] { p, p + 1, p + 2, p + 1, p + 3, p + 2 }); }
            cortina = new Mesh { name = "cortina_taza" };
            cortina.MarkDynamic();
            cortina.vertices = vc; cortina.triangles = tc.ToArray();
            hilos = new GameObject("cortina", typeof(MeshFilter), typeof(MeshRenderer));
            hilos.transform.SetParent(transform, false);
            hilos.GetComponent<MeshFilter>().sharedMesh = cortina;
            Vestir(hilos, corriente);
            hilos.SetActive(false);
            agua.bounds = cortina.bounds = new Bounds(Vector3.zero, Vector3.one * 0.6f);
            Dibujar(-1f);
        }

        static void Vestir(GameObject go, Material m)
        {
            var r = go.GetComponent<MeshRenderer>();
            r.sharedMaterial = m;
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        }

        void OnDestroy() { if (agua != null) Destroy(agua); if (cortina != null) Destroy(cortina); }

        /// Lo que quedó en la taza: solo cambia el color del agua. null = limpia.
        public void Tenir(Color? color)
        {
            var b = new MaterialPropertyBlock();
            if (color != null) b.SetColor("_BaseColor", color.Value);
            GetComponent<MeshRenderer>().SetPropertyBlock(b);
        }

        public void Descargar() { inicio = Time.time; quieta = false; }

        void Update()
        {
            if (quieta) return;                                    // casi siempre: no cuesta nada
            float t = Tiempo;
            Dibujar(t);
            if (t > Lleno + 1.2f) { quieta = true; Dibujar(-1f); }
        }

        void Dibujar(float t)
        {
            float nivel = Nivel(t), giro = Giro(t), y0 = (nivel - Reposo) * escala;
            var s = Seccion(nivel);
            // ondas: fuertes al entrar el agua, chicas mientras se llena, y se apagan solas
            float ondas = t < 0 ? 0f : t < Seco ? 0.0035f : 0.0022f * Mathf.Clamp01((Lleno + 1.2f - t) / 2.5f);
            var c = new Vector3(0, 0, -(s.z - 0.04f) * escala);     // el frente de la taza da al sur (−z)
            v[0] = c + Vector3.up * (y0 - Embudo(0, giro) * escala);
            n[0] = Vector3.up;
            for (int a = 0; a < Aros; a++)
                for (int g = 0; g < Gajos; g++)
                {
                    float r = Mathf.Pow((a + 1f) / Aros, 1.35f), an = g * Mathf.PI * 2f / Gajos;
                    float espiral = Mathf.Sin(an * 3f + r * 11f + t * 13f) * giro, chapoteo = Mathf.Sin(an * 5f - t * 19f) * Mathf.Sin(r * 9f + t * 14f);
                    float y = y0 - Embudo(r, giro) * escala + ondas * escala * (espiral * 1.6f + chapoteo * (1f - 0.6f * giro));
                    int k = 1 + a * Gajos + g;
                    v[k] = c + new Vector3(Mathf.Cos(an) * s.x * r * escala, y, Mathf.Sin(an) * s.y * r * escala);
                    // la normal se inclina con el embudo y con la espiral: es lo que hace que brille girando
                    float cae = giro * 1.5f * r * Mathf.Exp(-Mathf.Pow(r / 0.34f, 2f)) * 3f, riza = ondas * 90f * Mathf.Cos(an * 3f + r * 11f + t * 13f) * (0.4f + giro);
                    n[k] = new Vector3(-Mathf.Cos(an) * cae + riza * Mathf.Cos(an + 1.2f), 1f, -Mathf.Sin(an) * cae + riza * Mathf.Sin(an + 1.2f)).normalized;
                }
            agua.vertices = v; agua.normals = n;

            bool escurre = t is >= 0f and < 3.4f;
            if (hilos.activeSelf != escurre) hilos.SetActive(escurre);
            if (escurre) Escurrir(t, nivel, c);
        }

        /// Hilos de agua que salen del borde y bajan por la cerámica dando vuelta.
        void Escurrir(float t, float nivel, Vector3 centroAgua)
        {
            const float borde = 0.392f;
            float fuerza = Mathf.Clamp01(t / 0.15f) * Mathf.Clamp01((3.3f - t) / 0.7f);
            for (int h = 0; h < Hilos; h++)
            {
                float a0 = h * Mathf.PI * 2f / Hilos + azar[h] * 0.6f, ancho = (0.0020f + 0.0150f * azar[h] * azar[h]) * fuerza * escala;
                float llega = Mathf.Clamp01((t - azar[h] * 0.12f) / 0.30f);        // el frente del agua baja; luego fluye parejo
                for (int k = 0; k <= Tramos; k++)
                {
                    float u = k / (float)Tramos * llega, y = Mathf.Lerp(borde, nivel - 0.004f, u);
                    var s = Seccion(y);
                    float a = a0 + u * (0.7f + 0.8f * azar[(h * 7) % Hilos]) + 0.09f * Mathf.Sin(t * 11f + h * 2.1f + u * 5f), dentro = 0.965f + 0.012f * azar[(h * 3) % Hilos];
                    var p = new Vector3(Mathf.Cos(a) * s.x * dentro, y - Reposo, Mathf.Sin(a) * s.y * dentro - (s.z - 0.04f)) * escala;
                    var lado = new Vector3(-Mathf.Sin(a), 0, Mathf.Cos(a)) * (ancho * (1f + 0.55f * Mathf.Sin(t * 21f - u * 14f + h * 1.7f)));
                    int i = (h * (Tramos + 1) + k) * 2;
                    vc[i] = p - lado; vc[i + 1] = p + lado;
                    nc[i] = nc[i + 1] = new Vector3(-Mathf.Cos(a) * 0.7f, 0.7f, -Mathf.Sin(a) * 0.7f);
                }
            }
            cortina.vertices = vc; cortina.normals = nc;
        }
    }
}
