using System.IO;
using UnityEngine;
using UnityEngine.Video;

namespace Nbp
{
    /// <summary>
    /// TV que reproduce un MP4 en su pantalla y, al tocarla otra vez, a pantalla completa.
    /// En esta rebanada el video viene dentro de la app (StreamingAssets); después vendrá de la NAS por HTTPS.
    /// </summary>
    public class Television : Interactuable
    {
        [Tooltip("Material URP Unlit para la pantalla")]
        public Material materialPantalla;
        public string archivo = "videos/prueba.mp4";
        [Tooltip("Preparar el video al arrancar (la TV de la biblioteca). Las demás lo preparan al prenderlas.")]
        public bool prepararAlInicio = true;

        public VideoPlayer Video { get; private set; }
        public RenderTexture Imagen { get; private set; }

        void Start()
        {
            Imagen = new RenderTexture(1280, 720, 0) { name = "TV" };
            var mat = new Material(materialPantalla);
            mat.SetTexture("_BaseMap", Imagen);
            mat.SetColor("_BaseColor", Color.white);

            // Pantalla: un plano del tamaño de la pantalla del modelo (que mira hacia +x, hacia el rincón de lectura).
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
            Video.url = Path.Combine(Application.streamingAssetsPath, archivo);
            Video.renderMode = VideoRenderMode.RenderTexture;
            Video.targetTexture = Imagen;
            Video.isLooping = true;
            Video.audioOutputMode = VideoAudioOutputMode.Direct;
            Video.errorReceived += (_, msg) => Debug.LogWarning($"[NBP] video: {msg}");
            Video.prepareCompleted += v => Debug.Log($"[NBP] video listo: {v.width}x{v.height} · {v.length:F0}s");
            if (prepararAlInicio) Video.Prepare();
        }

        public override string Accion => Video != null && Video.isPlaying ? "Ver en grande" : "Prender la TV";

        public override Gesto Gesto => Gesto.Presionar;

        public override void Usar(Manos manos)
        {
            if (!Video.isPlaying) Video.Play();
            else Hud.I.MostrarVideo(this);
        }
    }
}
