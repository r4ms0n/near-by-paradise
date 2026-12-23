using System.Collections.Generic;
using UnityEngine;

namespace Nbp
{
    public enum Gesto { Ninguno, Empujar, AbrirPuerta, JalarPalanca, Teclear, Presionar, Girar, Desenrollar, Cortar, Ensuciar, Lanzar, Tomar, Soltar, Frotar, Embarrar, Comer }

    /// <summary>
    /// El brazo derecho de la maestra en primera persona. Se asoma para hacer cada acción (jalar la palanca, teclear, abrir,
    /// desenrollar, cortar, lanzar…) y sostiene lo que carga. Se anima por código: se decide a dónde va la palma, cómo gira y cuánto se cierran
    /// los dedos, y de ahí salen la muñeca, el codo y el hombro, con las medidas del modelo (como en Marcha.cs, primero la punta).
    /// </summary>
    public class ManoMaestra : MonoBehaviour
    {
        public static ManoMaestra I { get; private set; }

        [Tooltip("Modelo del brazo con su manga (mano_maestra.fbx)")]
        public Transform modelo;

        /// Qué tan cerrados van los dedos (grados por falange): índice, los otros tres y el pulgar.
        readonly struct Pose
        {
            public readonly float indice, otros, pulgar;
            public Pose(float i, float o, float p) { indice = i; otros = o; pulgar = p; }
            public static Pose Mezclar(Pose a, Pose b, float t) => new(Mathf.Lerp(a.indice, b.indice, t), Mathf.Lerp(a.otros, b.otros, t), Mathf.Lerp(a.pulgar, b.pulgar, t));
        }

        static readonly Pose Suelta = new(12, 18, 6), Agarre = new(52, 58, 26), Senala = new(4, 72, 30), Pinza = new(38, 48, 24), Abierta = new(4, 6, 0);

        // en el espacio de la cámara: su hombro, de dónde apunta la mano, dónde descansa (fuera de cuadro) y dónde sostiene
        static readonly Vector3 Hombro = new(0.19f, -0.33f, -0.02f), Codo = new(0.34f, -0.44f, 0.12f), Descanso = new(0.34f, -0.62f, 0.34f), Sosten = new(0.215f, -0.235f, 0.58f);
        const float AlcanceMaximo = 0.66f;
        const float SueltaManija = 0.58f;                         // en qué momento del gesto suelta la manija

        class Falange { public Transform hueso; public Quaternion reposo; public int dedo; public float vuelta; }

        /// Un hueso y cómo está puesto respecto a la línea que sigue (de su inicio a su fin, con el dorso hacia arriba).
        class Tramo { public Transform hueso; public Quaternion desfase; public float largo; }

        Transform pivote;
        Tramo brazo, antebrazo, mano;
        Vector3 deMunecaAPalma;                              // en los ejes de la mano
        float torcido;                                       // del plano del codo al dorso del antebrazo, en reposo
        GameObject[] saco;                                   // manga, puño y botones
        readonly List<Falange> falanges = new();
        Renderer[] dibujos;
        /// La malla de la piel, para pintarle la mugre encima.
        public SkinnedMeshRenderer Piel => piel;
        /// El tono de piel de la que juega.
        public void Tono(Color c) => piel.material.SetColor("_BaseColor", c);
        public void Agregar(Renderer r) { r.enabled = dibujos[0].enabled; System.Array.Resize(ref dibujos, dibujos.Length + 1); dibujos[^1] = r; }
        SkinnedMeshRenderer piel;
        Transform ancla;                                     // lo que se mueve con la mano puesta: la puerta
        Vector3 enAncla;

        Gesto gesto;
        float inicio, dura;
        Vector3 meta;
        Vector3 posicion;
        float ladeo;
        Pose pose;
        int teclas;

        public Gesto Actual => gesto;
        /// La mano está a cuadro (haciendo algo o cargando algo).
        public bool SeVe => dibujos != null && dibujos.Length > 0 && dibujos[0].enabled;
        /// Dónde va la palma, para que lo que trae la siga.
        public Vector3 Palma => pivote.position;
        /// Cuántos gestos ha hecho de cada tipo (pruebas).
        public readonly Dictionary<Gesto, int> Hechos = new();

        static float Duracion(Gesto g) => g switch
        {
            Gesto.Teclear => 1.5f, Gesto.Ensuciar => 1.5f, Gesto.Frotar => 0.9f, Gesto.Embarrar => 2.9f, Gesto.JalarPalanca => 0.95f, Gesto.AbrirPuerta => 0.95f,
            Gesto.Desenrollar => 0.8f, Gesto.Girar => 0.8f, Gesto.Cortar => 0.6f, Gesto.Lanzar => 0.5f, Gesto.Comer => 0.8f, _ => 0.55f,
        };

        void Awake()
        {
            I = this;
            Preparar();
        }

        /// Mide el brazo en su pose de reposo: con eso se puede poner en cualquier otra.
        public void Preparar()
        {
            if (pivote != null) return;
            var h = new Dictionary<string, Transform>();
            foreach (var t in modelo.GetComponentsInChildren<Transform>(true)) h[t.name] = t;
            Vector3 hombro = h["upperarm_r"].position, codo = h["lowerarm_r"].position, muneca = h["hand_r"].position, nudillo = h["middle_01_r"].position;
            var frente = (nudillo - muneca).normalized;
            var haciaPulgar = h["index_01_r"].position - h["pinky_01_r"].position;          // mano derecha con la palma abajo: queda a la izquierda
            var arriba = Vector3.Cross(frente, Vector3.ProjectOnPlane(-haciaPulgar, frente).normalized);
            var plano = Vector3.Cross(codo - hombro, muneca - codo).normalized;
            var eje = (muneca - codo).normalized;
            Tramo Medir(string n, Vector3 a, Vector3 b, Vector3 dorso) => new() { hueso = h[n], largo = Vector3.Distance(a, b), desfase = Quaternion.Inverse(Quaternion.LookRotation(b - a, dorso)) * h[n].rotation };
            brazo = Medir("upperarm_r", hombro, codo, plano);
            antebrazo = Medir("lowerarm_r", codo, muneca, arriba);
            mano = Medir("hand_r", muneca, nudillo, arriba);
            torcido = Vector3.SignedAngle(plano, Vector3.ProjectOnPlane(arriba, eje), eje);
            var ejes = Quaternion.LookRotation(frente, arriba);
            var punta = Vector3.Lerp(h["middle_02_r"].position, h["thumb_03_r"].position, 0.5f);
            deMunecaAPalma = Quaternion.Inverse(ejes) * (punta - muneca);

            pivote = new GameObject("Palma").transform;
            pivote.SetPositionAndRotation(punta, ejes);
            pivote.SetParent(transform, true);

            string[] dedos = { "index", "middle", "ring", "pinky", "thumb" };
            for (int d = 0; d < dedos.Length; d++)
                for (int k = 1; k <= 3; k++)
                {
                    var hueso = h[$"{dedos[d]}_0{k}_r"];
                    falanges.Add(new Falange { hueso = hueso, reposo = Quaternion.Inverse(pivote.rotation) * hueso.rotation, dedo = d, vuelta = d == 4 ? k * 0.7f : k });
                }

            piel = System.Array.Find(modelo.GetComponentsInChildren<SkinnedMeshRenderer>(true), r => r.name.EndsWith("body"));
            saco = System.Array.ConvertAll(System.Array.FindAll(modelo.GetComponentsInChildren<SkinnedMeshRenderer>(true), r => r != piel), r => r.gameObject);
            ConManga(false);
            dibujos = modelo.GetComponentsInChildren<Renderer>(true);
            foreach (var r in dibujos)
            {
                r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                if (r is SkinnedMeshRenderer s) s.updateWhenOffscreen = true;
            }
            posicion = Descanso;
            pose = Suelta;
        }

        /// Solo Miranda trae saco. Con el traje de baño o el vestido de manga corta se ve el brazo, igual que en el espejo.
        public void ConManga(bool si)
        {
            if (saco == null) return;
            si &= Cuenta.MangaLarga;
            foreach (var g in saco)
            {
                g.SetActive(si);
                if (si && g.name.EndsWith("manga")) g.GetComponent<Renderer>().material.SetColor("_BaseColor", Cuenta.Manga);
            }
        }

        /// Para las imágenes de prueba: con el saco puesto aunque no sea Miranda.
        public void PonerSaco(bool si) { Preparar(); foreach (var g in saco) g.SetActive(si); }

        /// con = lo que se mueve al usarlo: la mano se queda agarrada y lo acompaña un tramo.
        public void Hacer(Gesto g, Vector3 donde, Transform con = null)
        {
            if (g == Gesto.Ninguno) return;
            gesto = g;
            inicio = Time.time;
            dura = Duracion(g);
            teclas = 0;
            Hechos[g] = Hechos.TryGetValue(g, out var n) ? n + 1 : 1;
            meta = Alcanzable(transform.InverseTransformPoint(donde));
            ancla = con;
            if (con != null) enAncla = con.InverseTransformPoint(donde);
        }

        /// Mueve la meta del gesto en curso (al embarrar, la mano va detrás del camino).
        public void Seguir(Vector3 donde) => meta = Alcanzable(transform.InverseTransformPoint(donde));

        /// El brazo no se estira de más: si está lejos, la mano va en esa dirección (y desde sus ojos se ve encima, igual).
        static Vector3 Alcanzable(Vector3 local)
        {
            local.z = Mathf.Max(local.z, 0.3f);
            return local.magnitude > AlcanceMaximo ? local.normalized * AlcanceMaximo : local;
        }

        void LateUpdate()
        {
            float u = gesto == Gesto.Ninguno ? 1f : (Time.time - inicio) / dura;
            bool carga = Manos.I != null && Manos.I.Cargando != null;
            if (u >= 1f) { gesto = Gesto.Ninguno; ancla = null; }
            if (ancla != null && u < SueltaManija) meta = Alcanzable(transform.InverseTransformPoint(ancla.TransformPoint(enAncla)));
            var reposo = carga ? Sosten : Descanso;
            Vector3 destino = reposo;
            float giro = carga ? 35f : 10f;
            var forma = carga ? Agarre : Suelta;
            if (gesto != Gesto.Ninguno)
            {
                Calcular(gesto, u, meta, reposo, out destino, out giro, out forma);
                if (gesto == Gesto.Teclear) SonarTeclas(u);
            }
            // mientras disimula, junto a la cadera: se calcula con el cuerpo, no con la cámara, para que no se vaya con la vista al techo
            bool abajo = Disimulo.I != null && Disimulo.I.ManoAbajo;
            if (abajo)
            {
                var cuerpo = Disimulo.I.transform;
                destino = transform.InverseTransformPoint(transform.position + Vector3.down * 0.85f + cuerpo.right * 0.08f + cuerpo.forward * 0.03f);
                giro = 35f;
                forma = Agarre;
            }
            // el gesto ya trae su propia curva; al terminar, la mano regresa suave
            float k = 1f - Mathf.Exp(-Time.deltaTime * (abajo ? 13f : gesto != Gesto.Ninguno ? 28f : 9f));
            Poner(Vector3.Lerp(posicion, destino, k), Mathf.Lerp(ladeo, giro, k), Pose.Mezclar(pose, forma, k));
        }

        /// Para las imágenes de prueba en el editor: la mano congelada en un momento del gesto (u de 0 a 1).
        public void Posar(Gesto g, float u, Vector3 donde)
        {
            Preparar();
            foreach (var r in dibujos) if (r is SkinnedMeshRenderer s) s.forceMatrixRecalculationPerRender = true;
            Calcular(g, u, Alcanzable(transform.InverseTransformPoint(donde)), Descanso, out var p, out var giro, out var forma);
            Poner(p, giro, forma);
        }

        static void Calcular(Gesto g, float u, Vector3 meta, Vector3 reposo, out Vector3 p, out float giro, out Pose forma)
        {
            // llega en el primer cuarto, hace lo suyo y se retira en el último
            bool largo = g == Gesto.Embarrar;                    // este dura más: llega y se retira rápido
            float ir = Mathf.SmoothStep(0, 1, u / (largo ? 0.08f : 0.25f)), volver = Mathf.SmoothStep(0, 1, (u - (largo ? 0.9f : 0.75f)) / (largo ? 0.1f : 0.25f));
            float m = Mathf.Clamp01((u - 0.25f) / 0.5f), onda = Mathf.Sin(m * Mathf.PI);
            var extra = Vector3.zero;
            giro = 0;
            forma = Suelta;
            switch (g)
            {
                case Gesto.Empujar: forma = Abierta; extra.z = 0.05f * onda; break;
                case Gesto.Presionar: forma = Senala; giro = 10; extra.z = 0.045f * onda; break;
                case Gesto.AbrirPuerta:
                    // los dedos abrazan la palanca al llegar, la muñeca la baja, y suelta cuando la hoja ya va caminando
                    float cierra = Mathf.SmoothStep(0, 1, (u - 0.16f) / 0.09f), baja = Mathf.SmoothStep(0, 1, (u - 0.23f) / 0.09f), abre = Mathf.SmoothStep(0, 1, (u - SueltaManija) / 0.14f);
                    forma = Pose.Mezclar(Pose.Mezclar(Abierta, Agarre, cierra), Suelta, abre);
                    giro = -6f + 26f * baja * (1f - abre);
                    extra = new Vector3(0, 0.012f - 0.030f * baja, 0.012f) * (1f - abre);
                    break;
                case Gesto.JalarPalanca: forma = Pose.Mezclar(Suelta, Agarre, m * 4f); giro = 15; extra.y = -0.10f * onda; break;
                case Gesto.Teclear:
                    forma = Senala;
                    giro = 8;
                    float t = m * 4f;                                   // cuatro teclas, cada una en otro lugar
                    int cual = Mathf.Min(3, (int)t);
                    extra = new Vector3(cual % 2 == 0 ? -0.014f : 0.014f, cual < 2 ? 0.014f : -0.014f, 0.022f * Mathf.Sin((t - cual) * Mathf.PI) - 0.022f);
                    break;
                case Gesto.Girar: forma = Agarre; giro = Mathf.Lerp(-35, 40, Mathf.SmoothStep(0, 1, m)); break;
                case Gesto.Desenrollar: forma = Pinza; giro = 25; extra = new Vector3(-0.02f, -0.24f, -0.10f) * Mathf.SmoothStep(0, 1, m); break;
                case Gesto.Cortar: forma = Pinza; giro = 30 + 45 * m; extra = new Vector3(0.14f, -0.05f, -0.05f) * Mathf.SmoothStep(0, 1, m * 1.6f); break;
                case Gesto.Frotar: forma = Abierta; extra.x = 0.09f * Mathf.Sin(m * Mathf.PI * 4f); break;
                case Gesto.Embarrar: forma = Agarre; giro = 20; break;      // Manos la va llevando con Seguir
                case Gesto.Tomar: forma = Pose.Mezclar(Abierta, Agarre, m * 1.5f); giro = 20; break;
                case Gesto.Soltar: forma = Pose.Mezclar(Agarre, Abierta, m * 2f); giro = 20; extra.y = -0.04f * onda; break;
                case Gesto.Lanzar:
                    // toma vuelo hacia atrás y suelta al frente
                    forma = m < 0.35f ? Agarre : Abierta;
                    giro = 15;
                    extra = m < 0.35f ? new Vector3(0.05f, 0.10f, -0.22f) * (m / 0.35f) : Vector3.Lerp(new Vector3(0.05f, 0.10f, -0.22f), new Vector3(-0.04f, 0.06f, 0.10f), (m - 0.35f) / 0.4f);
                    break;
                case Gesto.Comer: forma = Agarre; giro = 45; extra = new Vector3(-0.17f, 0.10f, -0.26f) * onda; break;      // a la boca
                case Gesto.Ensuciar:
                    // baja fuera de cuadro con el papel; ahí se queda mientras dure el disimulo (Disimulo.ManoAbajo)
                    forma = Agarre;
                    giro = 35;
                    extra = new Vector3(0.05f, -0.55f, -0.20f) * Mathf.SmoothStep(0, 1, Mathf.Min(m * 3f, (1 - m) * 3f));
                    break;
            }
            p = Vector3.Lerp(Vector3.Lerp(reposo, meta + extra, ir), reposo, volver);
        }

        void SonarTeclas(float u)
        {
            int n = Mathf.Clamp(Mathf.FloorToInt((u - 0.25f) / 0.5f * 4f + 0.5f), 0, 4);
            if (n <= teclas) return;
            teclas = n;
            AudioSource.PlayClipAtPoint(n < 4 ? Sonidos.Tecla() : Sonidos.ClaveMal(), transform.position + transform.forward * 0.5f, 0.35f);
        }

        void Poner(Vector3 p, float giro, Pose forma)
        {
            posicion = p; ladeo = giro; pose = forma;
            bool seVe = (p - Descanso).sqrMagnitude > 0.0006f || gesto != Gesto.Ninguno;
            foreach (var r in dibujos) if (r.enabled != seVe) r.enabled = seVe;
            if (!seVe) return;
            // la mano apunta desde abajo a la derecha, con su giro; la palma queda justo en p
            var deMano = Quaternion.LookRotation((p - Codo).normalized, Vector3.up) * Quaternion.Euler(0, 0, -giro);
            var muneca = p - deMano * deMunecaAPalma;
            // si queda lejos, el hombro se adelanta: al estirarse una se inclina
            float a = brazo.largo, b = antebrazo.largo;
            var hacia = Hombro - muneca;
            float d = Mathf.Clamp(hacia.magnitude, (a + b) * 0.55f, (a + b) * 0.965f);
            var hombro = muneca + hacia.normalized * d;
            var linea = -hacia.normalized;                                                   // del hombro a la muñeca
            float x = (a * a - b * b + d * d) / (2f * d), y = Mathf.Sqrt(Mathf.Max(0f, a * a - x * x));
            var codo = hombro + linea * x + Vector3.ProjectOnPlane(new Vector3(0.55f, -0.80f, -0.10f), linea).normalized * y;
            var plano = Vector3.Cross(codo - hombro, muneca - codo).normalized;
            var eje = (muneca - codo).normalized;
            // el antebrazo se tuerce a medias: lo demás lo pone la muñeca, como en un brazo de verdad
            var neutro = Quaternion.AngleAxis(torcido, eje) * plano;
            float falta = Vector3.SignedAngle(neutro, Vector3.ProjectOnPlane(deMano * Vector3.up, eje), eje);
            var dorso = Quaternion.AngleAxis(falta * 0.62f, eje) * neutro;

            var ojos = transform.rotation;
            brazo.hueso.rotation = ojos * Quaternion.LookRotation(codo - hombro, plano) * brazo.desfase;
            brazo.hueso.position = transform.TransformPoint(hombro);
            antebrazo.hueso.rotation = ojos * Quaternion.LookRotation(eje, dorso) * antebrazo.desfase;
            mano.hueso.rotation = ojos * deMano * mano.desfase;
            pivote.localPosition = p;
            pivote.localRotation = deMano;
            foreach (var f in falanges)
            {
                float cierra = f.dedo == 0 ? forma.indice : f.dedo == 4 ? forma.pulgar : forma.otros + (f.dedo - 2) * 3f;
                // el pulgar cierra hacia la palma por dentro; los demás se doblan hacia abajo
                var nudo = f.dedo == 4 ? new Vector3(0.55f, 0.75f, 0f).normalized : Vector3.right;
                f.hueso.rotation = pivote.rotation * Quaternion.AngleAxis(cierra * f.vuelta, nudo) * f.reposo;
            }
        }
    }
}
