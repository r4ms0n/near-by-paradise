using UnityEngine;
using UnityEngine.Rendering;

namespace Nbp
{
    /// <summary>
    /// Día y noche: el reloj del juego avanza (1 día = 48 minutos reales por defecto), el sol cruza el cielo,
    /// cambian el cielo y la luz ambiente, de noche se prenden los faroles y el timbre suena según el horario.
    /// Dentro de los edificios las lámparas siempre están prendidas.
    /// </summary>
    public class CicloDiaNoche : MonoBehaviour
    {
        public static CicloDiaNoche I { get; private set; }

        public Light sol;
        public Camera camara;
        [Tooltip("Minutos reales que dura un día del juego")]
        public float minutosRealesPorDia = 48f;
        [Tooltip("Hora con la que empieza el juego (7.83 = 7:50, poco antes de que suene el timbre de entrada)")]
        public float horaInicial = 7.83f;
        [Tooltip("Cielo de foto (Skybox/Cubemap): se oscurece de noche y se pone naranja al atardecer")]
        public Material cielo;
        public Renderer[] faroles;
        public Material farolApagado, farolEncendido;

        public RelojJuego Reloj { get; private set; }
        public bool FarolesEncendidos { get; private set; }
        public int TimbresAutomaticos { get; private set; }

        static readonly Color CieloDia = new(0.62f, 0.82f, 0.98f), CieloOcaso = new(0.98f, 0.68f, 0.48f), CieloNoche = new(0.05f, 0.07f, 0.16f);
        static readonly Color SolMediodia = new(1f, 0.96f, 0.88f), SolBajo = new(1f, 0.62f, 0.38f), Luna = new(0.62f, 0.72f, 1f);

        /// Lo usa el precalentador para preparar también los materiales de noche (sin sombras).
        public static bool SinSombras { get; set; }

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

        Material vidrio;

        void Start()
        {
            // todas las ventanas de afuera son una sola pieza por trozo: comparten este vidrio
            foreach (var r in FindObjectsByType<MeshRenderer>())
                if (r.name.StartsWith("static_vidrio") && !r.name.Contains("negro")) { if (vidrio == null) vidrio = new Material(r.sharedMaterial); r.sharedMaterial = vidrio; }
            if (vidrio != null) claro = vidrio.GetColor("_BaseColor");
            Aplicar();
        }

        Color claro;

        void Update()
        {
            Reloj.MinutosRealesPorDia = minutosRealesPorDia;
            float antes = Reloj.Hora;
            Reloj.Avanzar(Time.deltaTime);
            if (HorarioEscolar.TimbreEntre(antes, Reloj.Hora, Reloj.FinDeSemana) && Timbre.I != null)
            {
                TimbresAutomaticos++;
                // lo toca la directora, levantándose; si anda de ronda o su oficina no está cargada, se da por hecho
                if (Directora.I == null || !Directora.I.Toca()) Timbre.I.SonarPorHorario();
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

            if (SinSombras) sol.shadows = LightShadows.None;

            var cielo = Color.Lerp(Color.Lerp(CieloNoche, CieloDia, luz), CieloOcaso, ocaso * 0.65f);
            if (camara != null) camara.backgroundColor = cielo;
            RenderSettings.fogColor = cielo;
            RenderSettings.reflectionIntensity = Mathf.Lerp(0.12f, 1f, luz);
            if (this.cielo != null)
            {
                this.cielo.SetFloat("_Exposure", Mathf.Lerp(0.03f, 1.05f, luz));
                var tinte = Color.Lerp(new Color(0.28f, 0.33f, 0.55f), new Color(0.5f, 0.5f, 0.5f), luz);
                this.cielo.SetColor("_Tint", Color.Lerp(tinte, new Color(0.62f, 0.44f, 0.34f), ocaso * 0.6f));
                RenderSettings.fogColor = Color.Lerp(cielo, new Color(0.72f, 0.8f, 0.88f) * Mathf.Max(0.08f, luz), 0.6f);
            }

            bool interior = GestorZonas.I != null && GestorZonas.I.EnInterior;
            Ambiente(luz, ocaso, interior);
            // de noche, con la luz del cuarto prendida, por la ventana casi no se ve para afuera
            if (vidrio != null) vidrio.SetColor("_BaseColor", interior ? Color.Lerp(new Color(0.03f, 0.035f, 0.06f, 0.88f), claro, Mathf.Clamp01(luz * 1.6f)) : claro);
            if (interior && camara != null)
            {
                float nivel = Apagador.NivelEn(camara.transform.position);
                Atenuar(nivel);
                if (elev <= 0f) sol.intensity *= nivel;        // la luna no lleva sombras: sin esto alumbraría un cuarto a oscuras
                else if (sol.shadows != LightShadows.None && Apagador.SinVentanas(camara.transform.position))
                {
                    // el teléfono recorre la sombra más que el grueso del muro y dejaba una franja de sol en la esquina: aquí todo queda a la sombra, parejo
                    sol.intensity *= (1f - sol.shadowStrength) * nivel;
                    sol.shadows = LightShadows.None;
                }
            }

            // apagado se ve igual desde adentro que desde afuera: antes tomaba la luz del cuarto y parecía prenderse al entrar
            if (farolApagado != null) farolApagado.SetColor("_BaseColor", Color.Lerp(new Color(0.10f, 0.11f, 0.15f), new Color(0.86f, 0.84f, 0.76f), luz));
            bool encender = luz < 0.55f && Energia.Hay(Energia.Faroles);
            if (encender != FarolesEncendidos || !farolesIniciados)
            {
                farolesIniciados = true;
                FarolesEncendidos = encender;
                if (faroles != null)
                    foreach (var r in faroles) if (r != null) r.sharedMaterial = encender ? farolEncendido : farolApagado;
            }
        }

        /// Con la luz del cuarto apagada, lo que se mueve también se oscurece.
        static void Atenuar(float nivel)
        {
            if (nivel > 0.996f) return;
            RenderSettings.ambientSkyColor *= nivel;
            RenderSettings.ambientEquatorColor *= nivel;
            RenderSettings.ambientGroundColor *= nivel;
            RenderSettings.reflectionIntensity *= nivel;
        }

        /// Luz ambiente de lo que no va horneado. También la usa la vista previa del editor.
        public static void Ambiente(float luz, float ocaso, bool interior)
        {
            if (interior)
            {
                // los cuartos traen su luz horneada; esto ilumina lo que se mueve (personas, pelotas, puertas)
                RenderSettings.reflectionIntensity = 0.12f;
                RenderSettings.ambientSkyColor = new Color(0.80f, 0.77f, 0.70f) * 0.75f;
                RenderSettings.ambientEquatorColor = new Color(0.72f, 0.68f, 0.60f) * 0.62f;
                RenderSettings.ambientGroundColor = new Color(0.52f, 0.48f, 0.42f) * 0.45f;
            }
            else
            {
                RenderSettings.ambientSkyColor = Color.Lerp(new Color(0.16f, 0.2f, 0.36f), new Color(0.78f, 0.86f, 0.98f) * 0.92f, luz);
                RenderSettings.ambientEquatorColor = Color.Lerp(new Color(0.12f, 0.14f, 0.25f), Color.Lerp(new Color(0.95f, 0.9f, 0.8f) * 0.8f, CieloOcaso * 0.7f, ocaso * 0.5f), luz);
                RenderSettings.ambientGroundColor = Color.Lerp(new Color(0.07f, 0.08f, 0.12f), new Color(0.55f, 0.6f, 0.42f) * 0.6f, luz);
            }
        }
    }
}
