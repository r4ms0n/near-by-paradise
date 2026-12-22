using System.Collections.Generic;
using UnityEngine;

namespace Nbp
{
    /// <summary>
    /// Lo amarillo o lo café que dejó la maestra: un charquito o un montoncito de caricatura. Solo se ve la evidencia, nunca cómo pasó.
    /// Lo limpia ella tallando, o la intendenta en su turno si nadie lo encuentra antes.
    /// </summary>
    public class Necesidad : Interactuable, IEvidencia
    {
        public static readonly List<Necesidad> Todas = new();
        const int Tallones = 3;

        public EstadoPapel Estado { get; private set; }
        public string Zona { get; private set; }
        public Vector3 Punto => transform.position;
        public bool ALaVista => true;
        public bool Sucio => true;
        public Motivo? Queja => Estado == EstadoPapel.Popo ? Motivo.Cafe : Motivo.Amarillo;
        int tallada;
        Mesh malla;
        MaterialesPapel materiales;

        /// Cuántas cargas de papel alcanza: cada una embarra unos 3 m, y lo del piso se va achicando.
        public const int Cargas = 5;
        public int Queda { get; private set; } = Cargas;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void Olvidar() => Todas.Clear();

        /// Se crea en la escena principal: sigue ahí aunque te alejes.
        public static Necesidad Crear(EstadoPapel estado, MaterialesPapel materiales, Vector3 punto)
        {
            var go = new GameObject("necesidad", typeof(MeshFilter), typeof(MeshRenderer));
            go.transform.SetPositionAndRotation(punto + Vector3.up * 0.004f, Quaternion.Euler(0, Random.Range(0f, 360f), 0));
            var n = go.AddComponent<Necesidad>();
            n.Estado = estado;
            n.materiales = materiales;
            n.Zona = GestorZonas.I != null ? GestorZonas.I.ZonaEn(punto) : "";
            n.malla = new Mesh { name = "necesidad" };
            if (estado == EstadoPapel.Popo) Espiral(n.malla); else Charquito(n.malla);
            go.GetComponent<MeshFilter>().sharedMesh = n.malla;
            var r = go.GetComponent<MeshRenderer>();
            r.sharedMaterial = estado == EstadoPapel.Popo ? materiales.trozo : materiales.charquito;
            if (estado != EstadoPapel.Popo) r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            var col = go.AddComponent<BoxCollider>();
            col.isTrigger = true;
            col.center = new Vector3(0, 0.06f, 0);
            col.size = new Vector3(0.4f, 0.14f, 0.4f);
            Todas.Add(n);
            Evidencias.Agregar(n);
            return n;
        }

        /// Montoncito en espiral, terminado en punta.
        static void Espiral(Mesh m)
        {
            const int pasos = 64, vueltas = 10;
            var v = new List<Vector3>(); var nor = new List<Vector3>(); var t = new List<int>();
            for (int i = 0; i <= pasos; i++)
            {
                float u = i / (float)pasos, a = u * Mathf.PI * 2f * 3.1f, radio = Mathf.Lerp(0.072f, 0.004f, Mathf.Pow(u, 0.85f)), grueso = Mathf.Lerp(0.034f, 0.004f, u * u);
                var c = new Vector3(Mathf.Cos(a) * radio, 0.022f + u * 0.115f, Mathf.Sin(a) * radio);
                var fuera = new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a));
                for (int k = 0; k < vueltas; k++)
                {
                    float b = k / (float)vueltas * Mathf.PI * 2f;
                    var d = fuera * Mathf.Cos(b) + Vector3.up * Mathf.Sin(b);
                    var p = c + d * grueso;
                    v.Add(new Vector3(p.x, Mathf.Max(0, p.y), p.z));
                    nor.Add(d);
                    if (i == pasos) continue;
                    int q = i * vueltas + k, r = i * vueltas + (k + 1) % vueltas;
                    t.AddRange(new[] { q, r, q + vueltas, r, r + vueltas, q + vueltas });
                }
            }
            m.SetVertices(v); m.SetNormals(nor); m.SetTriangles(t, 0);
            m.RecalculateBounds();
        }

        static void Charquito(Mesh m)
        {
            const float r = 0.3f;
            m.vertices = new[] { new Vector3(-r, 0, -r), new Vector3(-r, 0, r), new Vector3(r, 0, r), new Vector3(r, 0, -r) };
            m.normals = new[] { Vector3.up, Vector3.up, Vector3.up, Vector3.up };
            m.uv = new[] { Vector2.zero, Vector2.up, Vector2.one, Vector2.right };
            m.triangles = new[] { 0, 1, 2, 0, 2, 3 };
        }

        void OnDestroy()
        {
            Todas.Remove(this);
            Evidencias.Quitar(this);
            if (malla != null) Destroy(malla);
        }

        /// El papel del bolso no se acaba mientras quede algo en el piso.
        public override string Accion2 => Queda > 0 ? "Sacar papel del bolso" : null;
        public override Gesto Gesto2 => Gesto.Tomar;

        public override void Usar2(Manos manos)
        {
            if (Accion2 == null) return;
            var r = new RegistroPapel { origen = Zona, zona = Zona, largo = 1.1f, semilla = Random.Range(1, 1 << 20), estado = Estado, cuando = MemoriaPapel.Ahora };
            var p = PedazoPapel.Crear(r, materiales, manos.PuntoCarga);
            p.Fuente = this;
            manos.Tomar(p.Agarrable);
            Debug.Log($"[NBP] papel: del bolso, recoge lo {(Estado == EstadoPapel.Popo ? "café" : "amarillo")} · quedan {Queda}");
            Cargar();
        }

        /// El papel recoge otro poco. Devuelve si alcanzó.
        public bool Cargar()
        {
            if (Queda <= 0) return false;
            Queda--;
            transform.localScale = Vector3.one * Mathf.Lerp(0.3f, 1f, Queda / (float)Cargas);
            if (Queda == 0) { Hud.I?.Aviso("Ya recogiste todo lo del piso."); Quitar(false); }
            return true;
        }

        public override string Accion => "Limpiar";
        public override Gesto Gesto => Gesto.Frotar;

        public override void Usar(Manos manos)
        {
            tallada++;
            transform.localScale *= 0.72f;
            if (tallada < Tallones) { Hud.I?.Aviso("Sigue limpiando…", 1.2f); return; }
            Quitar(true);
        }

        void Quitar(bool porLaMaestra)
        {
            Todas.Remove(this);
            Evidencias.Quitar(this);
            Evidencias.Resuelta(Zona, porLaMaestra);
            Destroy(gameObject);
        }

        public void Limpiar() => Quitar(false);
    }
}
