using UnityEngine;
using UnityEngine.Rendering;

namespace Nbp
{
    /// <summary>
    /// Día y noche: el reloj del juego avanza (1 día = 24 minutos reales por defecto), el sol cruza el cielo,
    /// cambian el cielo y la luz ambiente, de noche se prenden los faroles y el timbre suena según el horario.
    /// Dentro de los edificios las lámparas siempre están prendidas.
    /// </summary>
    public class CicloDiaNoche : MonoBehaviour
    {
        public static CicloDiaNoche I { get; private set; }

        public Light sol;
        public Camera camara;
        [Tooltip("Minutos reales que dura un día del juego")]
        public float minutosRealesPorDia = 24f;
        [Tooltip("Hora con la que empieza el juego (7.83 = 7:50, poco antes de que suene el timbre de entrada)")]
        public float horaInicial = 7.83f;
        public Renderer[] faroles;
        public Material farolApagado, farolEncendido;

        public RelojJuego Reloj { get; private set; }
        public bool FarolesEncendidos { get; private set; }
        public int TimbresAutomaticos { get; private set; }

        static readonly Color CieloDia = new(0.62f, 0.82f, 0.98f), CieloOcaso = new(0.98f, 0.68f, 0.48f), CieloNoche = new(0.05f, 0.07f, 0.16f);
        static readonly Color SolMediodia = new(1f, 0.96f, 0.88f), SolBajo = new(1f, 0.62f, 0.38f), Luna = new(0.62f, 0.72f, 1f);

        /// Cuánto del sol llega dentro de los edificios.
        public const float SolBajoTecho = 0.4f;

        Periodo ultimoPeriodo;
        bool farolesIniciados;

        void Awake()
        {
            I = this;
            Reloj = new RelojJuego(minutosRealesPorDia, horaInicial);
            ultimoPeriodo = Reloj.Periodo;
            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.Linear;
            RenderSettings.fogStartDistance = 45f;
            RenderSettings.fogEndDistance = 100f;
        }

        void Start() => Aplicar();

        void Update()
        {
            Reloj.MinutosRealesPorDia = minutosRealesPorDia;
            float antes = Reloj.Hora;
            Reloj.Avanzar(Time.deltaTime);
            if (HorarioEscolar.TimbreEntre(antes, Reloj.Hora, Reloj.FinDeSemana) && Timbre.I != null)
            {
                TimbresAutomaticos++;
                Timbre.I.Sonar(automatico: true);
            }
            var p = Reloj.Periodo;
            if (p != ultimoPeriodo)
            {
                ultimoPeriodo = p;
                Debug.Log($"[NBP] reloj: {Reloj.NombreDia} {Reloj.Texto} · {HorarioEscolar.Nombre(p)}");
            }
            Aplicar();
        }

        /// Cambia la hora al instante (pruebas, menú de dirección).
        public void PonerHora(float hora)
        {
            Reloj.Hora = hora;
            ultimoPeriodo = Reloj.Periodo;
            Aplicar();
        }

        public void Aplicar()
        {
            float h = Reloj.Hora;
            float elev = Sol.Elevacion(h), luz = Sol.Luz(h), ocaso = Sol.Crepusculo(h);

            if (elev > 0f)
            {
                sol.transform.rotation = Quaternion.Euler(Mathf.Max(elev, 3f), Sol.Azimut(h), 0f);
                float fuerza = Mathf.SmoothStep(0f, 1f, elev / 30f);
                sol.intensity = Mathf.Lerp(0.15f, 1.25f, fuerza);
                sol.color = Color.Lerp(SolBajo, SolMediodia, Mathf.SmoothStep(0f, 1f, elev / 25f));
                sol.shadows = elev > 5f ? LightShadows.Soft : LightShadows.None;
            }
            else
            {
                // la luna: luz azulada y tenue, sin sombras
                sol.transform.rotation = Quaternion.Euler(55f, 35f, 0f);
                sol.intensity = Mathf.Lerp(0f, 0.22f, Mathf.SmoothStep(0f, 1f, -elev / 10f));
                sol.color = Luna;
                sol.shadows = LightShadows.None;
            }

            var cielo = Color.Lerp(Color.Lerp(CieloNoche, CieloDia, luz), CieloOcaso, ocaso * 0.65f);
            if (camara != null) camara.backgroundColor = cielo;
            RenderSettings.fogColor = cielo;

            if (GestorZonas.I != null && GestorZonas.I.EnInterior)
            {
                // bajo techo: el sol solo entra un poco (los techos no proyectan sombra para ahorrar) y mandan las
                // lámparas, que iluminan parejo y también el plafón; de noche un poco más tenue
                sol.intensity *= SolBajoTecho;
                float k = Mathf.Lerp(0.85f, 1f, luz);
                RenderSettings.ambientSkyColor = new Color(1f, 0.97f, 0.9f) * 0.92f * k;
                RenderSettings.ambientEquatorColor = new Color(0.98f, 0.92f, 0.82f) * 0.85f * k;
                RenderSettings.ambientGroundColor = new Color(0.9f, 0.86f, 0.78f) * 0.8f * k;
            }
            else
            {
                RenderSettings.ambientSkyColor = Color.Lerp(new Color(0.16f, 0.2f, 0.36f), new Color(0.78f, 0.86f, 0.98f) * 0.92f, luz);
                RenderSettings.ambientEquatorColor = Color.Lerp(new Color(0.12f, 0.14f, 0.25f), Color.Lerp(new Color(0.95f, 0.9f, 0.8f) * 0.8f, CieloOcaso * 0.7f, ocaso * 0.5f), luz);
                RenderSettings.ambientGroundColor = Color.Lerp(new Color(0.07f, 0.08f, 0.12f), new Color(0.55f, 0.6f, 0.42f) * 0.6f, luz);
            }

            bool encender = luz < 0.35f;
            if (encender != FarolesEncendidos || !farolesIniciados)
            {
                farolesIniciados = true;
                FarolesEncendidos = encender;
                if (faroles != null)
                    foreach (var r in faroles) if (r != null) r.sharedMaterial = encender ? farolEncendido : farolApagado;
            }
        }
    }
}
