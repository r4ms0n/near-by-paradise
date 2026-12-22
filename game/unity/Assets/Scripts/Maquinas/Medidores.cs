using UnityEngine;

namespace Nbp
{
    /// <summary>Lo que se mueve y zumba dentro del cuarto de máquinas: niveles de los tinacos, agujas, aspas, y el fuego de la caldera.</summary>
    public class Medidores : MonoBehaviour
    {
        public Transform nivelBanos, nivelAlberca, bomba, extractor, presionBomba, termometro, presionCaldera, presionFiltro;
        public Renderer mirilla;
        public Transform caldera, transformador;

        AudioSource fuego, zumbido, viento;
        Vector3 escala;
        float vueltas, aire;
        MaterialPropertyBlock bloque;
        public static bool Extractor { get; set; } = true;

        void Start()
        {
            escala = nivelBanos.localScale;
            fuego = Bucle(caldera, Sonidos.Fuego(), 8f);
            zumbido = Bucle(transformador, Sonidos.Zumbido(), 3.5f);
            viento = Bucle(extractor, Sonidos.Aspas(), 7f);
        }

        static AudioSource Bucle(Transform donde, AudioClip clip, float alcance)
        {
            var a = donde.gameObject.AddComponent<AudioSource>();
            a.clip = clip;
            a.loop = true;
            a.spatialBlend = 1f;
            a.rolloffMode = AudioRolloffMode.Linear;
            a.minDistance = 0.6f;
            a.maxDistance = alcance;
            a.volume = 0f;
            a.Play();
            return a;
        }

        static float Hacia(float v, float meta, float rapidez) => Mathf.MoveTowards(v, meta, Time.deltaTime * rapidez);

        /// La aguja va de −120° a 120°. giro = hacia qué lado se ve de frente.
        static void Aguja(Transform t, Vector3 eje, float v) => t.localRotation = Quaternion.Slerp(t.localRotation, Quaternion.AngleAxis(Mathf.Lerp(-120f, 120f, Mathf.Clamp01(v)), eje), Time.deltaTime * 4f);

        void Update()
        {
            var m = CuartoDeMaquinas.I;
            if (m == null) return;
            var t = m.Tinacos;
            var c = m.Caldera;
            nivelBanos.localScale = Vector3.Scale(escala, new Vector3(1f, Mathf.Max(0.01f, t.banos / 100f), 1f));
            nivelAlberca.localScale = Vector3.Scale(escala, new Vector3(1f, Mathf.Max(0.01f, t.alberca / 100f), 1f));

            bool bombea = Energia.Hay(Energia.Bomba);
            vueltas = Hacia(vueltas, bombea ? 1400f : 0f, bombea ? 700f : 500f);
            bomba.Rotate(0, 0, vueltas * Time.deltaTime, Space.World);
            Aguja(presionBomba, Vector3.right, bombea ? 0.52f + 0.03f * Mathf.Sin(Time.time * 21f) : 0f);
            // mientras más sucia el agua, más le cuesta pasar por la arena
            Aguja(presionFiltro, Vector3.right, Energia.Hay(Energia.Filtro) ? 0.35f + 0.5f * t.turbia + 0.01f * Mathf.Sin(Time.time * 13f) : 0f);
            Aguja(termometro, Vector3.back, Mathf.InverseLerp(10f, 45f, c.temperatura));
            Aguja(presionCaldera, Vector3.back, c.presion);

            bool sopla = Extractor && Energia.Hay("maquinas");
            aire = Hacia(aire, sopla ? 1f : 0f, 0.7f);
            extractor.Rotate(aire * 720f * Time.deltaTime, 0, 0, Space.World);
            viento.volume = aire * 0.35f;
            viento.pitch = 0.5f + 0.5f * aire;

            float arde = Energia.Hay(Energia.Caldera) ? c.nivel : 0f;
            fuego.volume = Hacia(fuego.volume, arde * 0.32f, 0.6f);
            zumbido.volume = Energia.Hay(Energia.General) ? 0.4f : 0f;
            bloque ??= new MaterialPropertyBlock();
            float brillo = arde == 0f ? 0f : arde * (0.75f + 0.25f * Mathf.PerlinNoise(Time.time * 7f, 0f));
            bloque.SetColor("_BaseColor", Color.Lerp(new Color(0.10f, 0.05f, 0.02f), new Color(1f, 0.55f, 0.16f), Mathf.Clamp01(brillo)));
            mirilla.SetPropertyBlock(bloque);
        }
    }
}
