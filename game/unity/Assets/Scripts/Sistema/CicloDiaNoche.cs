using UnityEngine;
using UnityEngine.Rendering;

namespace Nbp
{
    /// <summary>
    /// Día y noche: el reloj del juego avanza (1 día = 48 minutos reales por defecto), el sol cruza el cielo,
    /// cambian el cielo y la luz ambiente, de noche se prenden los faroles y el timbre suena según el horario.
    /// Afuera y adentro llevan cada quien su luz ambiente: desde un cuarto prendido, el patio de noche se ve de noche.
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
            if (vidrio != null) { claro = vidrio.GetColor("_BaseColor"); claro.a = 0.18f; }       // con más, de día se ve lechoso
            Aplicar();
        }

        Color claro;
        /// Qué tan adentro de un edificio está, de 0 a 1: al cruzar la puerta la vista se acostumbra poco a poco, no de golpe.
        float dentro;
        bool primera = true;
        public float Dentro => dentro;
        /// Con qué claridad va la luz ambiente ahora: la del cuarto donde está la maestra; 1 al aire libre.
        public static float NivelAmbiente { get; private set; } = 1f;

        void Update()
        {
            bool interior = GestorZonas.I != null && GestorZonas.I.EnInterior;
            dentro = primera ? (interior ? 1f : 0f) : Mathf.MoveTowards(dentro, interior ? 1f : 0f, Time.deltaTime / 0.55f);
            primera = false;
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
            if (this.cielo != null)
            {
                this.cielo.SetFloat("_Exposure", Mathf.Lerp(0.03f, 1.05f, luz));
                var tinte = Color.Lerp(new Color(0.28f, 0.33f, 0.55f), new Color(0.5f, 0.5f, 0.5f), luz);
                this.cielo.SetColor("_Tint", Color.Lerp(tinte, new Color(0.62f, 0.44f, 0.34f), ocaso * 0.6f));
                RenderSettings.fogColor = Color.Lerp(cielo, new Color(0.72f, 0.8f, 0.88f) * Mathf.Max(0.08f, luz), 0.6f);
            }

            // la luna no lleva sombras, así que atravesaría los muros: a los cuartos no les pega (su luz de noche ya viene horneada)
            sol.cullingMask = elev > 0f ? ~0 : ~(1 << Capas.Cuartos);
            var ojos = camara != null ? camara.transform.position : Vector3.zero;
            float adentro = Mathf.SmoothStep(0f, 1f, dentro), nivel = dentro > 0f && camara != null ? Apagador.NivelEn(ojos) : 1f;
            NivelAmbiente = Mathf.Lerp(1f, nivel, adentro);
            Ambiente(luz, ocaso, adentro, nivel);
            // de noche, con la luz del cuarto prendida, por la ventana casi no se ve para afuera
            // por fuera, de noche el vidrio es oscuro: clarito parecía luz prendida
            var porFuera = Color.Lerp(new Color(0.03f, 0.04f, 0.07f, 0.30f), claro, Mathf.Clamp01((luz - 0.30f) * 2f));
            if (vidrio != null) vidrio.SetColor("_BaseColor", Color.Lerp(porFuera, Color.Lerp(new Color(0.03f, 0.035f, 0.06f, Mathf.Lerp(0.45f, 0.88f, nivel)), claro, Mathf.Clamp01(luz * 1.6f)), adentro));
            if (dentro > 0f && camara != null)
            {
                if (elev <= 0f) sol.intensity *= Mathf.Lerp(1f, nivel, adentro);        // sin esto alumbraría a quien esté en un cuarto a oscuras
                else if (sol.shadows != LightShadows.None && Apagador.SinVentanas(ojos))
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

        static readonly int Cielo = Shader.PropertyToID("_AfueraCielo"), Medio = Shader.PropertyToID("_AfueraMedio"), Piso = Shader.PropertyToID("_AfueraPiso");

        /// Luz ambiente de lo que no va horneado. Lo de afuera (shader Nbp/Kinder) usa siempre la de afuera; lo que se mueve, la del lugar donde
        /// está la maestra. dentro = de 0 a 1; nivel = claridad del cuarto. También la usa la vista previa del editor.
        public static void Ambiente(float luz, float ocaso, float dentro, float nivel = 1f)
        {
            // de noche no es negro parejo: el cielo es azul y del piso sube el reflejo tibio de los faroles
            var cielo = Color.Lerp(new Color(0.20f, 0.25f, 0.43f), new Color(0.78f, 0.86f, 0.98f) * 0.92f, luz);
            var medio = Color.Lerp(new Color(0.15f, 0.17f, 0.29f), Color.Lerp(new Color(0.95f, 0.9f, 0.8f) * 0.8f, CieloOcaso * 0.7f, ocaso * 0.5f), luz);
            var piso = Color.Lerp(new Color(0.10f, 0.10f, 0.14f), new Color(0.55f, 0.6f, 0.42f) * 0.6f, luz);
            Shader.SetGlobalColor(Cielo, cielo);
            Shader.SetGlobalColor(Medio, medio);
            Shader.SetGlobalColor(Piso, piso);
            // los cuartos traen su luz horneada; esto ilumina lo que se mueve (personas, pelotas, puertas)
            RenderSettings.ambientSkyColor = Color.Lerp(cielo, new Color(0.80f, 0.77f, 0.70f) * (0.75f * nivel), dentro);
            RenderSettings.ambientEquatorColor = Color.Lerp(medio, new Color(0.72f, 0.68f, 0.60f) * (0.62f * nivel), dentro);
            RenderSettings.ambientGroundColor = Color.Lerp(piso, new Color(0.52f, 0.48f, 0.42f) * (0.45f * nivel), dentro);
            RenderSettings.reflectionIntensity = Mathf.Lerp(Mathf.Lerp(0.12f, 1f, luz), 0.12f * nivel, dentro);
        }
    }
}
