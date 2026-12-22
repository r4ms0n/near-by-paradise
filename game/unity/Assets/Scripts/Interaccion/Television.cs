using System.IO;
using UnityEngine;
using UnityEngine.Video;

namespace Nbp
{
    /// <summary>
    /// TV que reproduce lo que tenga su DVD en la pantalla y, al tocarla otra vez, a pantalla completa. Prendida y sin disco se queda en azul.
    /// Por ahora los videos vienen dentro de la app (StreamingAssets); después vendrán de la NAS por HTTPS.
    /// </summary>
    public class Television : Interactuable
    {
        static readonly Color SinSenal = new(0.04f, 0.10f, 0.52f);

        [Tooltip("Material URP Unlit para la pantalla")]
        public Material materialPantalla;

        public VideoPlayer Video { get; private set; }
        public RenderTexture Imagen { get; private set; }
        public bool Encendida { get; private set; }
        bool conDisco, corriendo;
        /// Lo que pidió la maestra (el reproductor tarda un momento en arrancar).
        public bool Reproduciendo => conDisco && corriendo;
        Material mat;

        void Awake()
        {
            Imagen = new RenderTexture(1280, 720, 0) { name = "TV" };
            mat = new Material(materialPantalla);

            // Pantalla: un plano del tamaño de la pantalla del modelo (que mira hacia +x).
            var b = GetComponent<Renderer>().bounds;
            var pantalla = GameObject.CreatePrimitive(PrimitiveType.Quad);
            Destroy(pantalla.GetComponent<Collider>());
            pantalla.name = "imagen_tv";
            pantalla.transform.SetParent(transform, true);
            pantalla.transform.SetPositionAndRotation(b.center + new Vector3(b.extents.x + 0.004f, 0, 0), Quaternion.Euler(0, -90, 0));
            pantalla.transform.localScale = new Vector3(b.size.z, b.size.y, 1);
            pantalla.GetComponent<Renderer>().sharedMaterial = mat;

            Video = gameObject.AddComponent<VideoPlayer>();
            Video.playOnAwake = false;
            Video.source = VideoSource.Url;
            Video.renderMode = VideoRenderMode.RenderTexture;
            Video.targetTexture = Imagen;
            Video.isLooping = true;
            Video.audioOutputMode = VideoAudioOutputMode.Direct;
            Video.errorReceived += (_, msg) => Debug.LogWarning($"[NBP] video: {msg}");
            Video.prepareCompleted += v => Debug.Log($"[NBP] video listo: {v.width}x{v.height} · {v.length:F0}s");
            Pantalla();
        }

        /// Si cortan la luz del edificio, se apaga.
        void Update() { if (Encendida && !Energia.HayEn(transform.position)) Apagar(); }

        bool SinCorriente()
        {
            if (Energia.HayEn(transform.position)) return false;
            Hud.I?.Aviso("No prende: no hay corriente.");
            return true;
        }

        void OnDestroy()
        {
            if (Imagen != null) { Imagen.Release(); Destroy(Imagen); }
            Destroy(mat);
        }

        void Pantalla()
        {
            bool video = Encendida && conDisco;
            mat.SetTexture("_BaseMap", video ? Imagen : null);
            mat.SetColor("_BaseColor", video ? Color.white : Encendida ? SinSenal : Color.black);
        }

        // ------------------------------------------------------------ lo que le pide el DVD

        public void Poner(string archivo)
        {
            Encendida = conDisco = corriendo = true;
            Video.url = Path.Combine(Application.streamingAssetsPath, archivo);
            Video.Play();
            Pantalla();
        }

        public void Detener()
        {
            conDisco = corriendo = false;
            Video.Stop();
            Pantalla();
        }

        public void Pausar() { corriendo = false; Video.Pause(); }

        public void Seguir()
        {
            if (!conDisco) return;
            Encendida = corriendo = true;
            Video.Play();
            Pantalla();
        }

        // ------------------------------------------------------------ tocar la TV

        public override string Accion => !Encendida ? "Prender la TV" : conDisco ? "Ver en grande" : "Apagar la TV";
        public override string Accion2 => Encendida && conDisco ? "Apagar la TV" : null;
        public override Gesto Gesto => Gesto.Presionar;
        public override Gesto Gesto2 => Gesto.Presionar;

        public override void Usar(Manos manos)
        {
            if (Encendida && conDisco) { Hud.I.MostrarVideo(this); return; }
            if (Encendida) { Apagar(); return; }
            if (SinCorriente()) return;
            Encendida = true;
            if (conDisco) Seguir(); else { Pantalla(); Hud.I?.Aviso("Sin señal: pon un disco en el DVD.", 2.5f); }
        }

        public override void Usar2(Manos manos) => Apagar();

        void Apagar()
        {
            Encendida = false;
            if (conDisco) Pausar();
            Pantalla();
        }
    }
}
