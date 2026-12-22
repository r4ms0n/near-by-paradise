using System.Linq;
using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace Nbp
{
    /// <summary>
    /// Las cuatro pantallas de dirección, en vivo. Una sola cámara dibuja una pantalla a la vez, unas pocas por segundo, y solo con la maestra
    /// enfrente: así no cuesta cuadros. Mientras las ve, la alberca se queda cargada para que se vea por dentro.
    /// </summary>
    public class Monitoreo : Interactuable
    {
        public Renderer[] pantallas;
        [Tooltip("Material URP Unlit")]
        public Material material;

        const int Ancho = 384, Alto = 224;
        const float Cada = 0.10f, Lejos = 4.5f;
        static readonly Color SinSenal = new(0.05f, 0.06f, 0.09f);

        Camera ojo;
        RenderTexture[] imagenes;
        Material[] mats;
        CamaraSeguridad[] camaras = new CamaraSeguridad[0];
        int turno, corrida;
        float proxima;
        bool dibujando, cerca;
        public int Dibujadas { get; private set; }

        void Start()
        {
            imagenes = new RenderTexture[pantallas.Length];
            mats = new Material[pantallas.Length];
            for (int i = 0; i < pantallas.Length; i++)
            {
                imagenes[i] = new RenderTexture(Ancho, Alto, 16) { name = "Monitor" };
                mats[i] = new Material(material);
                var b = pantallas[i].bounds;
                var q = GameObject.CreatePrimitive(PrimitiveType.Quad);
                Destroy(q.GetComponent<Collider>());
                q.transform.SetParent(transform, true);
                q.transform.SetPositionAndRotation(b.center + Vector3.left * (b.extents.x + 0.003f), Quaternion.Euler(0, 90f, 0));
                q.transform.localScale = new Vector3(b.size.z, b.size.y, 1f);
                q.GetComponent<Renderer>().sharedMaterial = mats[i];
            }
            ojo = new GameObject("CamaraMonitoreo").AddComponent<Camera>();
            ojo.transform.SetParent(transform, true);
            ojo.enabled = false;
            ojo.fieldOfView = 46f;
            ojo.nearClipPlane = 0.1f;
            ojo.farClipPlane = 32f;
            ojo.depth = -11;
            ojo.cullingMask = ~(1 << Capas.SoloOjos);
            var d = ojo.gameObject.AddComponent<UniversalAdditionalCameraData>();
            d.renderPostProcessing = false;
            d.renderShadows = false;
        }

        void OnDestroy()
        {
            GestorZonas.I?.Retener("alberca", false);
            if (ojo != null) ojo.targetTexture = null;
            if (imagenes == null) return;
            foreach (var t in imagenes) { t.Release(); Destroy(t); }
            foreach (var m in mats) Destroy(m);
        }

        void LateUpdate()
        {
            if (dibujando) { ojo.enabled = dibujando = false; Dibujadas++; }
            var c = Camera.main;
            if (c == null) return;
            var hacia = transform.position - c.transform.position;
            bool viendo = hacia.magnitude < Lejos && Vector3.Dot(c.transform.forward, hacia.normalized) > 0.35f;
            if (hacia.magnitude < Lejos != cerca) { cerca = !cerca; GestorZonas.I.Retener("alberca", cerca && Energia.Hay(Energia.Oficinas)); }
            if (!viendo || Time.time < proxima) return;
            proxima = Time.time + Cada;
            int i = turno = (turno + 1) % pantallas.Length;
            if (i == 0) camaras = CamaraSeguridad.Todas.OrderBy(x => x.id).ToArray();
            var cam = Energia.Hay(Energia.Oficinas) && camaras.Length > 0 ? camaras[(i + corrida) % camaras.Length] : null;
            if (cam == null || !cam.Prendida)
            {
                mats[i].SetTexture("_BaseMap", null);
                mats[i].SetColor("_BaseColor", Energia.Hay(Energia.Oficinas) ? SinSenal * Random.Range(0.8f, 1.6f) : Color.black);
                return;
            }
            mats[i].SetTexture("_BaseMap", imagenes[i]);
            mats[i].SetColor("_BaseColor", new Color(0.86f, 0.95f, 0.88f));
            ojo.transform.SetPositionAndRotation(cam.Ojo, cam.transform.rotation);
            ojo.targetTexture = imagenes[i];
            ojo.enabled = dibujando = true;
        }

        /// Qué se ve en cada pantalla.
        public string EnPantalla => string.Join(", ", Enumerable.Range(0, pantallas.Length).Select(i => camaras.Length == 0 ? "—" : camaras[(i + corrida) % camaras.Length].lugar));

        public override string Accion => "Cambiar de cámaras";
        public override Gesto Gesto => Gesto.Presionar;
        public override void Usar(Manos manos)
        {
            if (!Energia.Hay(Energia.Oficinas)) { Hud.I?.Aviso("No hay corriente en las oficinas."); return; }
            corrida += 2;
            Hud.I?.Aviso(EnPantalla, 3f);
        }
    }
}
