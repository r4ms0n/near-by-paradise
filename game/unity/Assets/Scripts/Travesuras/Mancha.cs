using System.Collections.Generic;
using UnityEngine;

namespace Nbp
{
    /// <summary>
    /// Camino que deja el papel sucio al embarrarlo: crece siguiendo la mano y se amolda a la superficie (pared, pizarrón, bancas,
    /// lavabo, borde de la taza, puertas y sus manijas). Si es café lleva pegotes. Cuenta como maldad; se quita tallando
    /// (la maestra) o, en los baños públicos, en el turno de la intendenta.
    /// </summary>
    public class Mancha : Interactuable, IEvidencia
    {
        public static readonly List<Mancha> Todas = new();
        const int Maximo = 40, Ancho = 5, Tallones = 3;
        const float Tramo = 0.022f;
        static readonly RaycastHit[] golpes = new RaycastHit[12];

        public EstadoPapel Estado { get; private set; }
        public float Cuando { get; private set; }
        public string Zona { get; private set; }
        public float Largo { get; private set; }
        /// En qué quedó: «la pared», «el pizarrón», «la taza»…
        public string Lugar { get; private set; }
        public Vector3 Punto => transform.TransformPoint(malla.bounds.center);
        public bool ALaVista => terminada;
        public bool Sucio => true;
        public Motivo? Queja => Motivo.Embarrada;

        struct Corte { public Vector3 centro, normal; public Vector3[] p, n; public bool[] bien; public float s; }

        readonly List<Corte> cortes = new();
        float grueso = 0.10f, proximoTrozo;
        bool terminada;
        int tallada;
        Mesh malla, mallaTrozos;
        Trozos trozos;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void Olvidar() => Todas.Clear();

        /// ¿Se puede embarrar ahí? Todo lo fijo y las puertas; no personas ni cosas sueltas.
        public static bool Superficie(Ray rayo, float alcance, out RaycastHit hit)
        {
            hit = default;
            int n = Physics.RaycastNonAlloc(rayo, golpes, alcance, ~0, QueryTriggerInteraction.Ignore);
            float mejor = float.MaxValue;
            for (int i = 0; i < n; i++)
            {
                var c = golpes[i].collider;
                if (golpes[i].distance >= mejor || c is CharacterController || c.GetComponent<PedazoPapel>() != null) continue;
                hit = golpes[i];
                mejor = hit.distance;
            }
            return hit.collider != null && hit.rigidbody == null && hit.collider.GetComponentInParent<Personaje>() == null;
        }

        // ------------------------------------------------------------ trazar

        public static Mancha Empezar(EstadoPapel estado, MaterialesPapel materiales, RaycastHit donde, float grueso = 0.10f)
        {
            var go = new GameObject("mancha", typeof(MeshFilter), typeof(MeshRenderer));
            go.transform.position = donde.point;
            var m = go.AddComponent<Mancha>();
            // en una puerta, la mancha se mueve con ella
            var puerta = donde.collider.GetComponentInParent<Puerta>();
            if (puerta != null) go.transform.SetParent(puerta.transform, true);
            m.Estado = estado;
            m.grueso = grueso;
            m.Zona = GestorZonas.I != null ? GestorZonas.I.ZonaEn(donde.point + donde.normal * 0.25f) : "";
            m.Lugar = Nombrar(donde, puerta, m.Zona);
            m.malla = new Mesh { name = "mancha" };
            m.malla.MarkDynamic();
            go.GetComponent<MeshFilter>().sharedMesh = m.malla;
            var r = go.GetComponent<MeshRenderer>();
            r.sharedMaterial = materiales.Mancha(estado);
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            if (estado == EstadoPapel.Popo)
            {
                m.trozos = new Trozos(Random.Range(1, 1 << 20));
                m.mallaTrozos = new Mesh { name = "trozos" };
                var t = new GameObject("trozos", typeof(MeshFilter), typeof(MeshRenderer));
                t.transform.SetParent(go.transform, false);
                t.GetComponent<MeshFilter>().sharedMesh = m.mallaTrozos;
                t.GetComponent<MeshRenderer>().sharedMaterial = materiales.trozo;
            }
            m.Extender(donde);
            return m;
        }

        /// Alarga el camino hasta ese punto. Devuelve cuánto avanzó.
        public float Extender(RaycastHit donde)
        {
            if (cortes.Count == 0) { Cortar(donde.point, donde.normal, Vector3.zero, 0); return 0; }
            var ultimo = cortes[^1];
            var antes = transform.TransformPoint(ultimo.centro);
            float d = Vector3.Distance(antes, donde.point);
            if (d < Tramo) return 0;
            // un salto grande es otra superficie más atrás: no se pinta en el aire
            if (d > 0.35f) { cortes.Add(new Corte { centro = transform.InverseTransformPoint(donde.point), normal = transform.InverseTransformDirection(donde.normal), s = ultimo.s, bien = new bool[Ancho], p = new Vector3[Ancho], n = new Vector3[Ancho] }); return 0; }
            var dir = (donde.point - antes) / d;
            if (cortes.Count == 1) { cortes.Clear(); Cortar(antes, transform.TransformDirection(ultimo.normal), dir, 0); }
            // a pasos cortos, buscando la superficie en cada uno: así baja por el borde de la taza o da vuelta en la esquina
            var normal0 = transform.TransformDirection(cortes[^1].normal);
            int pasos = Mathf.CeilToInt(d / Tramo);
            for (int i = 1; i <= pasos; i++)
            {
                float k = i / (float)pasos;
                var p = Vector3.Lerp(antes, donde.point, k);
                var normal = Vector3.Slerp(normal0, donde.normal, k).normalized;
                if (Superficie(new Ray(p + normal * 0.08f, -normal), 0.2f, out var h)) { p = h.point; normal = h.normal; }
                Cortar(p, normal, dir, Largo + d * k);
            }
            Largo += d;
            Dibujar();
            return d;
        }

        /// Un corte transversal del camino, con cada punto pegado a la superficie.
        void Cortar(Vector3 centro, Vector3 normal, Vector3 dir, float s)
        {
            var c = new Corte
            {
                centro = transform.InverseTransformPoint(centro), normal = transform.InverseTransformDirection(normal), s = s,
                p = new Vector3[Ancho], n = new Vector3[Ancho], bien = new bool[Ancho],
            };
            if (dir != Vector3.zero)
            {
                var lado = Vector3.Cross(normal, dir).normalized;
                float g = grueso * (0.88f + 0.22f * Mathf.PerlinNoise(s * 9f, 0.5f));
                for (int k = 0; k < Ancho; k++)
                {
                    var desde = centro + lado * ((k / (Ancho - 1f) - 0.5f) * g) + normal * 0.06f;
                    if (!Superficie(new Ray(desde, -normal), 0.11f, out var h)) continue;
                    c.bien[k] = true;
                    c.p[k] = transform.InverseTransformPoint(h.point + h.normal * 0.0025f);
                    c.n[k] = transform.InverseTransformDirection(h.normal);
                }
                if (trozos != null && s >= proximoTrozo && trozos.Cuantos < 40)
                {
                    proximoTrozo = s + trozos.Azar(0.035f, 0.11f);
                    trozos.Poner(transform.InverseTransformPoint(centro + lado * trozos.Azar(-0.4f, 0.4f) * g + normal * 0.002f), c.normal, trozos.Azar(0.006f, 0.015f));
                }
            }
            cortes.Add(c);
        }

        void Dibujar()
        {
            int n = cortes.Count;
            var v = new Vector3[n * Ancho]; var nor = new Vector3[n * Ancho]; var uv = new Vector2[n * Ancho];
            var tri = new List<int>(n * Ancho * 6);
            float salto = Mathf.Max(0.06f, grueso * 0.45f);                // en una franja ancha los cuadros son más grandes
            salto *= salto;
            for (int i = 0; i < n; i++)
            {
                var c = cortes[i];
                // las puntas se afinan
                float punta = Mathf.Clamp01(Mathf.Min(c.s, Largo - c.s) / 0.035f);
                for (int k = 0; k < Ancho; k++)
                {
                    int j = i * Ancho + k;
                    v[j] = c.p[k];
                    nor[j] = c.n[k];
                    uv[j] = new Vector2(c.s / 0.3f, 0.5f + (k / (Ancho - 1f) - 0.5f) / Mathf.Max(0.35f, punta));
                    if (i == n - 1 || k == Ancho - 1) continue;
                    var q = cortes[i + 1];
                    if (!c.bien[k] || !c.bien[k + 1] || !q.bien[k] || !q.bien[k + 1]) continue;
                    if ((c.p[k] - q.p[k + 1]).sqrMagnitude > salto || (c.p[k + 1] - q.p[k]).sqrMagnitude > salto) continue;   // un escalón: ahí no se estira
                    int a = j, b = j + 1, d = j + Ancho, e = d + 1;
                    // la cara siempre hacia afuera de la superficie
                    bool alReves = Vector3.Dot(Vector3.Cross(q.p[k] - c.p[k], c.p[k + 1] - c.p[k]), c.n[k]) < 0;
                    tri.AddRange(alReves ? new[] { a, b, d, b, e, d } : new[] { a, d, b, b, d, e });
                }
            }
            malla.Clear();
            malla.vertices = v; malla.normals = nor; malla.uv = uv;
            malla.SetTriangles(tri, 0);
            // los puntos que no tocaron nada quedan en cero: que no cuenten para el tamaño
            var b0 = new Bounds(cortes[0].centro, Vector3.one * 0.02f);
            foreach (var c in cortes) b0.Encapsulate(c.centro);
            b0.Expand(grueso);
            malla.bounds = b0;
            trozos?.Malla(mallaTrozos);
        }

        /// Ya no crece: desde aquí cuenta como maldad y se le puede apuntar para limpiarla. Devuelve si alcanzó a manchar.
        public bool Terminar()
        {
            if (Largo < 0.05f) { Destroy(gameObject); return false; }
            Cuando = MemoriaPapel.Ahora;
            terminada = true;
            var col = gameObject.AddComponent<BoxCollider>();
            col.isTrigger = true;
            col.center = malla.bounds.center;
            col.size = Vector3.Max(malla.bounds.size * 0.9f, Vector3.one * 0.06f);
            if (Todas.Count >= Maximo) Todas[0].Desaparecer();
            Todas.Add(this);
            Evidencias.Agregar(this);
            return true;
        }

        /// Camino recto entre dos puntos, buscando la superficie en esa dirección (el rastro al escurrirse, pruebas).
        public static Mancha Trazo(EstadoPapel estado, MaterialesPapel materiales, Vector3 desde, Vector3 hasta, Vector3 hacia)
        {
            Mancha m = null;
            for (float t = 0; t <= 1f; t += 0.05f)
            {
                if (!Superficie(new Ray(Vector3.Lerp(desde, hasta, t), hacia), 1.5f, out var h)) continue;
                if (m == null) m = Empezar(estado, materiales, h); else m.Extender(h);
            }
            return m != null && m.Terminar() ? m : null;
        }

        static string Nombrar(RaycastHit h, Puerta puerta, string zona)
        {
            if (puerta != null)
            {
                // la jaladera sobresale de la hoja
                var local = puerta.transform.InverseTransformPoint(h.point);
                var hoja = puerta.GetComponent<MeshFilter>().sharedMesh.bounds;
                float fondo = hoja.size.x > hoja.size.z ? local.z : local.x;
                return Mathf.Abs(fondo) > 0.03f ? "la manija" : "la puerta";
            }
            foreach (var w in FindObjectsByType<Inodoro>()) if ((w.transform.position - h.point).sqrMagnitude < 0.2f) return "la taza";
            foreach (var l in FindObjectsByType<Lavabo>()) if ((l.transform.position - h.point).sqrMagnitude < 0.16f) return "el lavabo";
            if (Grifo.I != null && (Grifo.I.transform.position - h.point).sqrMagnitude < 0.25f) return "el lavabo";
            string n = h.collider.name;
            if (zona == "salones" && n.Contains("ceramica")) return "el pizarrón";
            if (h.point.y < 0.08f && h.normal.y > 0.7f) return "el piso";
            if (n.Contains("madera") || n.Contains("plas_")) return zona == "salones" ? "una banca" : "un mueble";
            return "la pared";
        }

        void OnDestroy()
        {
            Todas.Remove(this);
            Evidencias.Quitar(this);
            if (malla != null) Destroy(malla);
            if (mallaTrozos != null) Destroy(mallaTrozos);
        }

        // ------------------------------------------------------------ limpiar

        public override string Accion => "Limpiar la mancha";
        public override Gesto Gesto => Gesto.Frotar;

        public override void Usar(Manos manos)
        {
            tallada++;
            ManosSucias.Ensuciar(Estado, 0.04f);              // tallarla también ensucia
            if (tallada < Tallones)
            {
                var b = new MaterialPropertyBlock();
                b.SetColor("_BaseColor", new Color(1, 1, 1, 1f - tallada / (float)Tallones));
                GetComponent<Renderer>().SetPropertyBlock(b);
                foreach (Transform t in transform) t.gameObject.SetActive(false);      // los pegotes salen al primer tallón
                Hud.I?.Aviso("Sigue tallando…", 1.2f);
                return;
            }
            Desaparecer();
            Evidencias.Resuelta(Zona, porLaMaestra: true);
            VidaMaestra.I?.Limpio();
        }

        void Desaparecer()
        {
            Todas.Remove(this);
            Evidencias.Quitar(this);
            Destroy(gameObject);
        }

        public void Limpiar()
        {
            Desaparecer();
            Evidencias.Resuelta(Zona, porLaMaestra: false);
        }
    }
}
