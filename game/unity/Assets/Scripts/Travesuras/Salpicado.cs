using System.Collections.Generic;
using UnityEngine;

namespace Nbp
{
    /// <summary>
    /// Lo que deja la evacuación catastrófica en una superficie: salpicaduras amoldadas a la pared, la puerta, el piso o el mueble. Solo se ve
    /// la evidencia, nunca cómo pasó. Cada superficie se limpia aparte; la intendenta también puede con ellas.
    /// </summary>
    public class Salpicado : Interactuable, IEvidencia
    {
        public static readonly List<Salpicado> Todos = new();
        /// Hasta dónde llega: solo lo que está junto a donde pasó.
        public const float Alcance = 2.3f;
        const int Tallones = 4, Lado = 5;

        public Vector3 Punto { get; private set; }
        public string Zona { get; private set; }
        public bool ALaVista => true;
        public bool Sucio => true;
        public Motivo? Queja => null;                    // la queja ya la levanta lo del piso
        public int Manchas { get; private set; }
        readonly List<Mesh> mallas = new();
        int tallada;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void Olvidar() => Todos.Clear();

        /// Hacia dónde sale cada salpicadura: parejo alrededor, unas al piso, la mayoría a media altura y pocas hacia arriba.
        public static List<Vector3> Direcciones(int cuantas, System.Random azar)
        {
            var r = new List<Vector3>();
            for (int i = 0; i < cuantas; i++)
            {
                float vuelta = i * 137.5f + (float)azar.NextDouble() * 25f, u = i / (float)cuantas;
                float inclina = u < 0.35f ? Mathf.Lerp(-70f, -28f, (float)azar.NextDouble()) : u < 0.9f ? Mathf.Lerp(-26f, 18f, (float)azar.NextDouble()) : Mathf.Lerp(18f, 40f, (float)azar.NextDouble());
                r.Add(Quaternion.Euler(-inclina, vuelta, 0f) * Vector3.forward);
            }
            return r;
        }

        /// ¿Se puede ensuciar? La ropa y las cosas de tela no: ahí están las de los niños.
        static bool SeEnsucia(RaycastHit h) => !h.collider.name.StartsWith("static_tela") && !h.collider.name.StartsWith("static_agua");

        class Grupo { public Transform padre; public List<(Vector3 punto, Vector3 normal, float tam, bool popo)> son = new(); }

        /// Salpica todo lo que esté cerca. Devuelve en cuántas superficies cayó.
        public static int Reventar(Vector3 pies, MaterialesPapel materiales, int semilla)
        {
            var azar = new System.Random(semilla);
            var origen = pies + Vector3.up * 0.8f;
            var grupos = new Dictionary<string, Grupo>();
            int k = 0;
            foreach (var dir in Direcciones(34, azar))
            {
                bool popo = k++ % 5 < 3;
                if (!Mancha.Superficie(new Ray(origen, dir), Alcance, out var h) || !SeEnsucia(h)) continue;
                var puerta = h.collider.GetComponentInParent<Puerta>();
                var n = h.normal;
                string cara = Mathf.Abs(n.y) > 0.7f ? (n.y > 0 ? h.point.y < pies.y + 0.12f ? "piso" : "mesa" : "techo") : Mathf.Abs(n.x) > Mathf.Abs(n.z) ? $"x{Mathf.Sign(n.x)}" : $"z{Mathf.Sign(n.z)}";
                string clave = puerta != null ? puerta.name : cara;
                if (!grupos.TryGetValue(clave, out var g)) grupos[clave] = g = new Grupo { padre = puerta != null ? puerta.transform : null };
                g.son.Add((h.point, n, Mathf.Lerp(0.26f, 0.62f, (float)azar.NextDouble()), popo));
            }
            foreach (var (clave, g) in grupos) Crear(clave, g, materiales, azar);
            return grupos.Count;
        }

        static void Crear(string clave, Grupo g, MaterialesPapel materiales, System.Random azar)
        {
            var go = new GameObject("salpicado_" + clave);
            go.transform.position = g.son[0].punto;
            if (g.padre != null) go.transform.SetParent(g.padre, true);
            var s = go.AddComponent<Salpicado>();
            s.Punto = g.son[0].punto;
            s.Zona = GestorZonas.I != null ? GestorZonas.I.ZonaEn(g.son[0].punto + g.son[0].normal * 0.25f) : "";
            s.Manchas = g.son.Count;
            foreach (bool popo in new[] { false, true })
            {
                var v = new List<Vector3>(); var n = new List<Vector3>(); var uv = new List<Vector2>(); var t = new List<int>();
                foreach (var m in g.son) if (m.popo == popo) s.Amoldar(m.punto, m.normal, m.tam, azar, v, n, uv, t);
                if (t.Count == 0) continue;
                var malla = new Mesh { name = "salpicado" };
                malla.SetVertices(v); malla.SetNormals(n); malla.SetUVs(0, uv); malla.SetTriangles(t, 0);
                malla.RecalculateBounds();
                s.mallas.Add(malla);
                var hijo = new GameObject(popo ? "popo" : "pipi", typeof(MeshFilter), typeof(MeshRenderer));
                hijo.transform.SetParent(go.transform, false);
                hijo.GetComponent<MeshFilter>().sharedMesh = malla;
                var r = hijo.GetComponent<MeshRenderer>();
                r.sharedMaterial = popo ? materiales.salpicaPopo : materiales.salpicaPipi;
                r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            }
            foreach (var m in g.son)                      // una zona de toque por mancha: así no estorba lo que haya entre ellas
            {
                var c = go.AddComponent<BoxCollider>();
                c.isTrigger = true;
                c.center = go.transform.InverseTransformPoint(m.punto);
                c.size = Vector3.one * (m.tam * 0.55f);
            }
            Todos.Add(s);
            Evidencias.Agregar(s);
        }

        /// Un cuadro de tela invisible que cae sobre la superficie: donde no hay nada debajo, no se dibuja.
        void Amoldar(Vector3 centro, Vector3 normal, float tam, System.Random azar, List<Vector3> v, List<Vector3> n, List<Vector2> uv, List<int> t)
        {
            bool pared = Mathf.Abs(normal.y) < 0.5f;
            var arriba = pared ? Vector3.ProjectOnPlane(Vector3.up, normal).normalized : Quaternion.AngleAxis((float)azar.NextDouble() * 360f, normal) * Vector3.Cross(normal, Mathf.Abs(normal.x) > 0.9f ? Vector3.forward : Vector3.right).normalized;
            var lado = Vector3.Cross(arriba, normal);
            float espejo = azar.NextDouble() < 0.5 ? -1f : 1f, alto = pared ? 1.35f : 1f;
            int b = v.Count;
            var bien = new bool[Lado * Lado];
            for (int i = 0; i < Lado; i++)
                for (int j = 0; j < Lado; j++)
                {
                    float a = j / (Lado - 1f) - 0.5f, c = i / (Lado - 1f) - 0.5f;
                    // en la pared cuelga: el golpe queda arriba y lo demás escurre
                    var p = centro + lado * (a * tam * espejo) + arriba * ((c - (pared ? 0.18f : 0f)) * tam * alto);
                    bool si = Mancha.Superficie(new Ray(p + normal * 0.09f, -normal), 0.20f, out var h) && Vector3.Dot(h.normal, normal) > 0.6f && SeEnsucia(h);
                    bien[i * Lado + j] = si;
                    v.Add(transform.InverseTransformPoint(si ? h.point + h.normal * 0.003f : p));
                    n.Add(transform.InverseTransformDirection(si ? h.normal : normal));
                    // mitad izquierda de la textura: salpicadura; mitad derecha: escurrida
                    uv.Add(new Vector2((a + 0.5f) * 0.48f + (pared ? 0.51f : 0.01f), c + 0.5f));
                }
            for (int i = 0; i < Lado - 1; i++)
                for (int j = 0; j < Lado - 1; j++)
                {
                    int p = i * Lado + j, q = p + 1, r = p + Lado, s = r + 1;
                    if (!bien[p] || !bien[q] || !bien[r] || !bien[s]) continue;
                    bool alReves = Vector3.Dot(Vector3.Cross(v[b + r] - v[b + p], v[b + q] - v[b + p]), n[b + p]) < 0;
                    t.AddRange(alReves ? new[] { b + p, b + q, b + r, b + q, b + s, b + r } : new[] { b + p, b + r, b + q, b + q, b + r, b + s });
                }
        }

        void OnDestroy()
        {
            Todos.Remove(this);
            Evidencias.Quitar(this);
            foreach (var m in mallas) if (m != null) Destroy(m);
        }

        public override string Accion => "Limpiar esta parte";
        public override Gesto Gesto => Gesto.Frotar;

        public override void Usar(Manos manos)
        {
            tallada++;
            ManosSucias.Ensuciar(EstadoPapel.Popo, 0.06f);
            if (tallada < Tallones)
            {
                var b = new MaterialPropertyBlock();
                b.SetColor("_BaseColor", new Color(1, 1, 1, 1f - tallada / (float)Tallones));
                foreach (var r in GetComponentsInChildren<Renderer>()) r.SetPropertyBlock(b);
                Hud.I?.Aviso("Sigue tallando…", 1.2f);
                return;
            }
            Quitar(true);
            VidaMaestra.I?.Limpio();
        }

        public void Limpiar() => Quitar(false);

        void Quitar(bool porLaMaestra)
        {
            Todos.Remove(this);
            Evidencias.Quitar(this);
            Evidencias.Resuelta(Zona, porLaMaestra);
            Destroy(gameObject);
        }
    }
}
