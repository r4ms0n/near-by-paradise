using System.Collections.Generic;
using UnityEngine;

namespace Nbp
{
    /// <summary>
    /// Lo amarillo o lo café que dejó la maestra: un charquito o unos pedazos sueltos. Solo se ve la evidencia, nunca cómo pasó.
    /// Lo limpia ella tallando, o la intendenta en su turno si nadie lo encuentra antes.
    /// </summary>
    public class Necesidad : Interactuable, IEvidencia
    {
        public static readonly List<Necesidad> Todas = new();
        int tallones = 3;
        float escala = 1f;
        /// Accidente de diarrea: mucho más grande y más difícil de quitar.
        public bool Enorme { get; private set; }

        public EstadoPapel Estado { get; private set; }
        public string Zona { get; private set; }
        public Vector3 Punto => transform.position;
        public bool ALaVista => true;
        public bool Sucio => true;
        public Motivo? Queja => Estado == EstadoPapel.Popo ? Motivo.Cafe : Motivo.Amarillo;
        int tallada;
        /// Cuál de las otras maestras lo dejó; null = la que juega.
        public string Autor { get; set; }
        Mesh malla;
        MaterialesPapel materiales;

        /// Cuántas cargas de papel alcanza: cada una embarra unos 3 m, y lo del piso se va achicando.
        public const int Cargas = 5;
        public int Queda { get; private set; } = Cargas;
        int cargas = Cargas;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void Olvidar() => Todas.Clear();

        /// Se crea en la escena principal: sigue ahí aunque te alejes.
        /// cuanto = de 0 a 1, según lo que traía acumulado.
        public static Necesidad Crear(EstadoPapel estado, MaterialesPapel materiales, Vector3 punto, float cuanto = 0.5f, bool enorme = false)
        {
            var go = new GameObject("necesidad", typeof(MeshFilter), typeof(MeshRenderer));
            go.transform.SetPositionAndRotation(punto + Vector3.up * 0.004f, Quaternion.Euler(0, Random.Range(0f, 360f), 0));
            var n = go.AddComponent<Necesidad>();
            n.Estado = estado;
            n.Enorme = enorme;
            n.escala = enorme ? 1.5f : Mathf.Lerp(0.65f, 1.35f, cuanto);
            n.tallones = enorme ? 8 : Mathf.RoundToInt(Mathf.Lerp(2f, 4f, cuanto));
            n.cargas = n.Queda = enorme ? 9 : Mathf.RoundToInt(Mathf.Lerp(3f, 7f, cuanto));
            go.transform.localScale = Vector3.one * n.escala;
            n.materiales = materiales;
            n.Zona = GestorZonas.I != null ? GestorZonas.I.ZonaEn(punto) : "";
            n.malla = new Mesh { name = "necesidad" };
            if (estado == EstadoPapel.Popo) Pedazos(n.malla, Random.Range(1, 1 << 20), enorme); else Charquito(n.malla);
            go.GetComponent<MeshFilter>().sharedMesh = n.malla;
            var r = go.GetComponent<MeshRenderer>();
            r.sharedMaterial = estado == EstadoPapel.Popo ? materiales.trozo : materiales.charquito;
            if (estado != EstadoPapel.Popo) r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            if (enorme) n.Encharcar();
            var col = go.AddComponent<BoxCollider>();
            col.isTrigger = true;
            col.center = new Vector3(0, 0.06f, 0);
            col.size = new Vector3(0.4f, 0.14f, 0.4f);
            Todas.Add(n);
            Evidencias.Agregar(n);
            return n;
        }

        /// Debajo del accidente, el charco: el mismo de lo amarillo, teñido y más ancho.
        void Encharcar()
        {
            charco = new Mesh { name = "charco" };
            Charquito(charco);
            var go = new GameObject("charco", typeof(MeshFilter), typeof(MeshRenderer));
            go.transform.SetParent(transform, false);
            go.transform.localScale = new Vector3(1.25f, 1f, 1.25f);
            go.GetComponent<MeshFilter>().sharedMesh = charco;
            var r = go.GetComponent<MeshRenderer>();
            r.sharedMaterial = materiales.charquito;
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            var b = new MaterialPropertyBlock();
            b.SetColor("_BaseColor", new Color(0.46f, 0.30f, 0.20f, 1f));
            r.SetPropertyBlock(b);
        }

        Mesh charco;

        /// Pedazos sueltos e irregulares, unos junto a otros: nada de espiral. Cada vez salen distintos.
        internal static void Pedazos(Mesh m, int semilla, bool enorme)
        {
            const int anillos = 8, gajos = 10;
            var azar = new System.Random(semilla);
            float R(float a, float b) => a + (float)azar.NextDouble() * (b - a);
            var v = new List<Vector3>(); var t = new List<int>();
            int cuantos = enorme ? azar.Next(16, 21) : azar.Next(6, 10);
            for (int k = 0; k < cuantos; k++)
            {
                // los primeros son los grandes y quedan al centro; los demás, migajas regadas alrededor
                float grande = k < 3 ? R(0.026f, 0.036f) : R(0.010f, 0.020f), largo = R(1.0f, 1.9f), lejos = k < 3 ? 0.045f : R(0.05f, enorme ? 0.24f : 0.13f), a = k * 2.4f + R(-0.5f, 0.5f);
                var centro = new Vector3(Mathf.Cos(a) * lejos, grande * 0.72f, Mathf.Sin(a) * lejos);
                var giro = Quaternion.Euler(R(-14f, 14f), R(0f, 360f), 0);
                float f1 = R(0f, 6f), f2 = R(0f, 6f), f3 = R(0f, 6f);
                int b = v.Count;
                for (int i = 0; i <= anillos; i++)
                    for (int g = 0; g < gajos; g++)
                    {
                        float la = Mathf.PI * i / anillos, lo = Mathf.PI * 2f * g / gajos;
                        var d = new Vector3(Mathf.Sin(la) * Mathf.Cos(lo), Mathf.Sin(la) * Mathf.Sin(lo), Mathf.Cos(la));
                        // bultos y hendiduras, con las puntas chatas
                        float bulto = 1f + 0.17f * Mathf.Sin(d.x * 5f + f1) * Mathf.Cos(d.z * 4f + f2) + 0.10f * Mathf.Sin(d.y * 9f + d.z * 6f + f3);
                        var p = centro + giro * Vector3.Scale(d * (grande * bulto), new Vector3(1f, 0.85f, largo));
                        v.Add(new Vector3(p.x, Mathf.Max(0f, p.y), p.z));
                        if (i == anillos) continue;
                        int q = b + i * gajos + g, r = b + i * gajos + (g + 1) % gajos;
                        t.AddRange(new[] { q, q + gajos, r, r, q + gajos, r + gajos });
                    }
            }
            m.SetVertices(v); m.SetTriangles(t, 0);
            m.RecalculateNormals();
            m.RecalculateBounds();
        }

        internal static void Charquito(Mesh m)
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
            if (charco != null) Destroy(charco);
        }

        /// El papel del bolso no se acaba mientras quede algo en el piso.
        public override string Accion2 => Autor != null ? "Buscar pistas" : Queda > 0 ? "Sacar papel del bolso" : null;
        public override Gesto Gesto2 => Autor != null ? Gesto.Ninguno : Gesto.Tomar;

        public override void Usar2(Manos manos)
        {
            if (Accion2 == null) return;
            if (Autor != null) { Ajenas.I.Investigar(this); return; }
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
            transform.localScale = Vector3.one * (escala * Mathf.Lerp(0.3f, 1f, Queda / (float)cargas));
            if (Queda == 0) { Hud.I?.Aviso("Ya recogiste todo lo del piso."); Quitar(false); }
            return true;
        }

        public override string Accion => "Limpiar";
        public override Gesto Gesto => Gesto.Frotar;

        public override void Usar(Manos manos)
        {
            tallada++;
            ManosSucias.Ensuciar(Estado, 0.06f);
            transform.localScale = Vector3.one * (escala * Mathf.Lerp(1f, 0.4f, tallada / (float)tallones));
            if (tallada < tallones) { Hud.I?.Aviso("Sigue limpiando…", 1.2f); return; }
            Quitar(true);
            VidaMaestra.I?.Limpio();
        }

        void Quitar(bool porLaMaestra)
        {
            Todas.Remove(this);
            Evidencias.Quitar(this);
            Evidencias.Resuelta(Zona, porLaMaestra);
            Destroy(gameObject);
        }

        public void Limpiar()
        {
            if (Autor == null && !Vigilancia.I.Descubierta(this)) VidaMaestra.I?.Impune(Enorme);
            Quitar(false);
        }
    }
}
