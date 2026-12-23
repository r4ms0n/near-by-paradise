using System.Linq;
using UnityEngine;

namespace Nbp
{
    public enum FaseClase { Ninguna, Preparar, Entrar, Burbujas, Tabla, Flotar, Libre, Salir }

    /// <summary>Qué toca en la clase de natación a cada minuto (sin escena, para probarlo).</summary>
    public static class PlanNatacion
    {
        public const float Empieza = 9.5f, Dura = 1f;
        static readonly (float hasta, FaseClase fase)[] Plan =
        {
            (0.15f, FaseClase.Preparar), (0.26f, FaseClase.Entrar), (0.41f, FaseClase.Burbujas), (0.63f, FaseClase.Tabla), (0.76f, FaseClase.Flotar), (0.90f, FaseClase.Libre), (1f, FaseClase.Salir),
        };

        public static FaseClase En(float hora, bool finDeSemana)
        {
            if (HorarioEscolar.En(hora, finDeSemana) != Periodo.Natacion) return FaseClase.Ninguna;
            float u = (hora - Empieza) / Dura;
            foreach (var (hasta, fase) in Plan) if (u < hasta) return fase;
            return FaseClase.Salir;
        }

        public static FaseClase Sigue(FaseClase f) => f is FaseClase.Ninguna or FaseClase.Salir ? f : f + 1;
        /// La maestra llega un poco antes, a cambiarse.
        public const float Llega = Empieza - 0.1f;
        public static bool HoraDeMaestra(float hora, bool finDeSemana) => !finDeSemana && hora >= Llega && hora < Empieza + Dura;
        /// Ya están (o deben estar) en el agua.
        public static bool Mojados(FaseClase f) => f is FaseClase.Burbujas or FaseClase.Tabla or FaseClase.Flotar or FaseClase.Libre;

        /// Qué dice la maestra al empezar cada cosa.
        public static string Situacion(FaseClase f) => f switch
        {
            FaseClase.Preparar => "companera-nado-preparar", FaseClase.Entrar => "companera-nado-entrar", FaseClase.Burbujas => "companera-nado-burbujas", FaseClase.Tabla => "companera-nado-tabla",
            FaseClase.Flotar => "companera-nado-flotar", FaseClase.Libre => "companera-nado-libre", FaseClase.Salir => "companera-nado-salir", _ => null,
        };

        public static string Orden(FaseClase f) => f switch
        {
            FaseClase.Entrar => "¡Al agua!", FaseClase.Burbujas => "¡A hacer burbujas!", FaseClase.Tabla => "¡Patada con tabla!", FaseClase.Flotar => "¡A flotar de estrellita!",
            FaseClase.Libre => "¡Nado libre!", FaseClase.Salir => "¡Todos afuera!", _ => "¡A calentar!",
        };
    }

    /// <summary>
    /// La clase de natación: en qué va, dónde se pone cada quien, las tablas de patada y la espuma. La lleva la maestra del grupo 1; si es la que
    /// está jugando, ella da las indicaciones desde el pizarrón y, mientras no diga nada, siguen el plan de siempre.
    /// </summary>
    public class ClaseNatacion : MonoBehaviour
    {
        public static ClaseNatacion I { get; private set; }
        public Nino ElCansado => cansado;
        public const int Nadadores = 6;

        [Tooltip("Tabla de patada que se copia para cada niño")]
        public Transform tabla;
        [Tooltip("Material suave (Nbp/Resplandor) para gotas y ondas")]
        public Material espuma;
        [Tooltip("La puerta del pozo: si alguien se acerca, se le advierte")]
        public Transform puertaPozo;

        Transform[] tablas;
        ParticleSystem gotas, ondas;
        static FaseClase pedida;
        static int diaPedida = -1;

        static readonly int[] Carriles = { 0, 1, 3, 4, 5, 2 };
        /// El carril del medio es el que comparte la maestra con el último niño.
        public const int CarrilMaestra = 2;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void Olvidar() { pedida = FaseClase.Ninguna; diaPedida = diaCansado = -1; Forzar = false; }

        static RelojJuego Reloj => CicloDiaNoche.I != null ? CicloDiaNoche.I.Reloj : null;
        public static bool HayAgua => CuartoDeMaquinas.I == null || CuartoDeMaquinas.I.Niveles.SePuedeNadar;
        /// La que juega es la que da la clase.
        public static bool LaDaElla => Cuenta.Elegida && Cuenta.Grupo == 1;

        public static FaseClase Fase
        {
            get
            {
                if (Reloj is not { } r) return FaseClase.Ninguna;
                var f = PlanNatacion.En(r.Hora, r.FinDeSemana);
                if (f is FaseClase.Ninguna or FaseClase.Salir || !LaDaElla || diaPedida != r.Dia) return f;
                return pedida;
            }
        }

        /// La maestra que juega da la siguiente indicación.
        public static void Pedir(FaseClase f) { pedida = f; diaPedida = Reloj.Dia; Debug.Log($"[NBP] natación: la maestra pide {f}"); }

        // ------------------------------------------------------------ dónde va cada quien

        Alberca Agua => Alberca.I;
        /// Donde acaban los escalones, y donde empiezan ya dentro del agua.
        public float Orilla => Agua.rect.max.x;
        public float PieDeEscalones => Orilla - 1.2f;
        /// La franja libre entre la orilla y los bancos de salida.
        public float Andador => Orilla + 0.42f;
        public float ZCarril(int k) => Agua.rect.min.y + (Agua.rect.max.y - Agua.rect.min.y) / 6f * (k + 0.5f);
        public static int CarrilDe(int nino) => Carriles[nino % Carriles.Length];
        /// La fila para calentar, a lo largo de la orilla sur y viendo a la maestra.
        public Vector3 Fila(int k) => new(Orilla - 8.4f + k * 1.02f, 0.03f, Agua.rect.min.y - 1.12f);
        public Vector3 FrenteALaFila => new(Orilla - 5.85f, 0.03f, Agua.rect.min.y - 2.75f);
        /// Altura a la que se pisa: la orilla, los escalones o el fondo.
        public float Piso(float x) => x >= Orilla ? 0.03f : x > PieDeEscalones ? Mathf.Lerp(-Agua.bajo + 0.05f, 0.03f, Mathf.InverseLerp(PieDeEscalones, Orilla, x)) : -Agua.Profundidad(new Vector3(x, 0f, 0f));

        void Awake() => I = this;

        void Start()
        {
            tablas = new Transform[Nadadores];
            for (int k = 0; k < Nadadores; k++)
            {
                tablas[k] = Instantiate(tabla, transform.parent);
                tablas[k].name = "tabla_nino_" + k;
                foreach (var c in tablas[k].GetComponents<Collider>()) Destroy(c);
                tablas[k].gameObject.SetActive(false);
            }
            tabla.gameObject.SetActive(false);
            gotas = Particulas("gotas_nado", 0.42f, 0.9f, ParticleSystemRenderMode.Billboard, 160);
            ondas = Particulas("ondas_nado", 1.5f, 0f, ParticleSystemRenderMode.HorizontalBillboard, 70);
            var crece = ondas.sizeOverLifetime;
            crece.enabled = true;
            crece.size = new ParticleSystem.MinMaxCurve(1f, new AnimationCurve(new Keyframe(0f, 0.25f), new Keyframe(0.45f, 1f), new Keyframe(1f, 0f)));
        }

        void OnDestroy() { if (I == this) I = null; }

        ParticleSystem Particulas(string nombre, float vida, float peso, ParticleSystemRenderMode modo, int maximo)
        {
            var go = new GameObject(nombre);
            go.transform.SetParent(transform.parent, false);
            var p = go.AddComponent<ParticleSystem>();
            p.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var m = p.main;
            m.simulationSpace = ParticleSystemSimulationSpace.World;
            m.startLifetime = vida;
            m.gravityModifier = peso;
            m.maxParticles = maximo;
            m.startSpeed = 0f;
            m.playOnAwake = false;
            var e = p.emission; e.enabled = false;
            var s = p.shape; s.enabled = false;
            var r = go.GetComponent<ParticleSystemRenderer>();
            r.renderMode = modo;
            r.sharedMaterial = espuma;
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            p.Play();
            return p;
        }

        /// Agua que brinca donde alguien patalea o mete la mano.
        public void Salpicar(Vector3 donde, float fuerza)
        {
            if (gotas == null || ControladorPrimeraPersona.I == null || (ControladorPrimeraPersona.I.transform.position - donde).sqrMagnitude > 18f * 18f) return;
            donde.y = Agua.Nivel + 0.015f;
            int n = Mathf.CeilToInt(3f * fuerza);
            for (int i = 0; i < n; i++)
            {
                var lado = Random.insideUnitCircle;
                gotas.Emit(new ParticleSystem.EmitParams
                {
                    position = donde + new Vector3(lado.x, 0f, lado.y) * 0.07f, velocity = new Vector3(lado.x * 0.5f, Random.Range(0.9f, 1.9f) * Mathf.Sqrt(fuerza), lado.y * 0.5f), startSize = Random.Range(0.030f, 0.075f),
                }, 1);
            }
            ondas.Emit(new ParticleSystem.EmitParams { position = donde, velocity = Vector3.zero, startSize = Random.Range(0.35f, 0.6f) * Mathf.Lerp(0.8f, 1.3f, fuerza) }, 1);
        }

        /// La tabla de ese niño: entre sus manos, al ras del agua.
        public void Tabla(int k, bool si, Vector3 manos, float rumbo)
        {
            if (tablas == null || k >= tablas.Length || tablas[k] == null) return;
            var t = tablas[k];
            if (t.gameObject.activeSelf != si) t.gameObject.SetActive(si);
            if (si) t.SetPositionAndRotation(new Vector3(manos.x, Agua.Nivel + 0.034f, manos.z) + Quaternion.Euler(0f, rumbo, 0f) * Vector3.forward * 0.10f, Quaternion.Euler(-3f, rumbo, 0f));
        }

        // ------------------------------------------------------------ el que se cansa

        /// Cuánto espera antes de que lo ayude alguien más, y a qué distancia alcanza el aro.
        public const float Espera = 22f, AlAlcance = 1.25f;
        /// Uno de cada tres días de clase, si la que juega está ahí para verlo.
        public static bool HayCansado(int dia) => dia % 3 == 2;
        public static bool Forzar { get; set; }
        static int diaCansado = -1;
        Nino cansado;
        float desde, grito;
        public int Rescates { get; private set; }

        void Rescate(FaseClase f)
        {
            if (cansado != null && (!cansado.Mojado || !HayAgua)) { cansado.Recuperarse(); cansado = null; }
            if (cansado == null)
            {
                if (Reloj == null || f != FaseClase.Tabla && f != FaseClase.Libre || diaCansado == Reloj.Dia || !Forzar && !HayCansado(Reloj.Dia) || GestorZonas.I.ZonaActual != "alberca") return;
                // el del segundo carril: desde la orilla le llega un buen tiro
                var n = Nino.Todos.FirstOrDefault(x => x.Mojado && x.Carril == 1);
                if (n == null || n.Centro.x > PieDeEscalones - 3.2f) return;
                diaCansado = Reloj.Dia;
                cansado = n;
                desde = Time.time;
                grito = 0f;
                n.Cansarse();
                Hud.I?.Aviso($"¡{n.Quien} se cansó! Aviéntale el salvavidas del muro.", 3.5f);
                Debug.Log($"[NBP] natación: {n.Quien} se cansó");
            }
            var aro = Salvavidas.I;
            if (cansado.Cansado)
            {
                if (Time.time > grito) { grito = Time.time + 5.5f; cansado.Gritar("ninos-nado-cansado"); }
                bool llega = aro != null && aro.Flota && Vector2.Distance(new Vector2(aro.transform.position.x, aro.transform.position.z), new Vector2(cansado.Centro.x, cansado.Centro.z)) < AlAlcance;
                if (llega)
                {
                    cansado.Agarrarse();
                    aro.Llevar(cansado);
                    Rescates++;
                    cansado.Gritar("ninos-nado-gracias");
                    VidaMaestra.I?.Rescato(cansado.Quien);
                    if (MaestraNadadora.I != null && MaestraNadadora.I.Dando) MaestraNadadora.I.Felicitar();
                }
                else if (Time.time - desde > Espera)
                {
                    // nunca acaba mal: alguien llega
                    bool ella = MaestraNadadora.I != null && MaestraNadadora.I.Dando;
                    cansado.Agarrarse();
                    Hud.I?.Aviso(ella ? $"{Cuenta.NombreDe(1)} llegó primero y sacó a {cansado.Quien}. Te está viendo feo." : $"{cansado.Quien} se agarró de la corchera y salió solito. Ya no te habla.", 5f);
                    Debug.Log($"[NBP] natación: a {cansado.Quien} lo ayudó otra");
                }
                return;
            }
            if (!cansado.EnLoBajo) return;
            if (aro != null) aro.Dejar();
            Debug.Log($"[NBP] natación: {cansado.Quien} ya pisa y sigue la clase");
            cansado.Recuperarse();
            cansado = null;
        }

        // ------------------------------------------------------------ advertencias y coro

        FaseClase antes = FaseClase.Ninguna;
        float advierte;

        void Update()
        {
            var f = Fase;
            if (f != antes)
            {
                Debug.Log($"[NBP] natación: {f} · {Reloj?.Texto} · en el agua {Nino.Todos.Count(n => n.Mojado)}");
                antes = f;
            }
            Rescate(f);
            // si la que juega se arrima a la puerta del pozo durante la clase, se le dice (y los niños tienen su teoría)
            if (f == FaseClase.Ninguna || Time.time < advierte || puertaPozo == null || ControladorPrimeraPersona.I == null) return;
            if (Vector3.Distance(ControladorPrimeraPersona.I.transform.position, puertaPozo.position) > 5f) return;
            advierte = Time.time + 40f;
            if (MaestraNadadora.I != null && MaestraNadadora.I.Dando) MaestraNadadora.I.AdvertirDelPozo();
            else Nino.Coro("ninos-pozo", puertaPozo.position, 40f);
        }
    }

    /// <summary>El pizarrón de la clase. La maestra del grupo 1 da desde ahí la siguiente indicación; a las demás les dice qué toca.</summary>
    public class PizarronClase : Interactuable
    {
        static bool Puede => ClaseNatacion.LaDaElla && ClaseNatacion.Fase != FaseClase.Ninguna && ClaseNatacion.HayAgua;
        public override string Accion => Puede && PlanNatacion.Sigue(ClaseNatacion.Fase) != ClaseNatacion.Fase ? $"Indicación: {PlanNatacion.Orden(PlanNatacion.Sigue(ClaseNatacion.Fase))}" : "Leer el pizarrón";
        public override string Accion2 => Puede ? "Repetir la advertencia del pozo" : null;
        public override Gesto Gesto => Gesto.Presionar;
        public override Gesto Gesto2 => Gesto.Presionar;

        public override void Usar(Manos manos)
        {
            var f = ClaseNatacion.Fase;
            var sigue = PlanNatacion.Sigue(f);
            if (!Puede || sigue == f)
            {
                Hud.I?.Aviso(f == FaseClase.Ninguna ? "Natación, de 9:30 a 10:30: regadera, calentar, burbujas, tabla, flotar y salir sin correr." : !ClaseNatacion.HayAgua ? "Sin agua no hay clase: hoy se queda en las gradas." : $"Va en: {PlanNatacion.Orden(f)}", 4f);
                return;
            }
            ClaseNatacion.Pedir(sigue);
            AudioSource.PlayClipAtPoint(Sonidos.SilbatoDeMaestra(), transform.position, 0.7f);
            Decirlo(PlanNatacion.Situacion(sigue));
            Nino.Coro("ninos-nado-si", transform.position, 30f, 1.8f);
        }

        public override void Usar2(Manos manos) { Decirlo("companera-pozo"); Nino.Coro("ninos-pozo", transform.position, 30f, 2.4f); }

        static readonly System.Random azar = new();
        static void Decirlo(string situacion)
        {
            var (_, texto) = Frases.Siguiente(situacion, azar);
            Hud.I?.Subtitulo(Cuenta.Nombre(Cuenta.Quien), texto, Mathf.Max(3.2f, texto.Length * 0.07f));
        }
    }
}
