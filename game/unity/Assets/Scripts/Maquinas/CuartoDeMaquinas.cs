using UnityEngine;

namespace Nbp
{
    /// <summary>
    /// Lo que pasa con las máquinas aunque nadie esté ahí: el nivel de los tinacos, la bomba (que se oye y se apaga sola al llenarlos), la
    /// caldera y la alberca que se enturbia sin filtro. A las 19:30 se apagan los edificios y a las 7:50 llega la intendenta a prenderlos.
    /// </summary>
    public class CuartoDeMaquinas : MonoBehaviour
    {
        public static CuartoDeMaquinas I { get; private set; }
        public const float Cierre = 19.5f, Apertura = 7f + 50f / 60f, AperturaHasta = 8.75f;

        [Tooltip("De dónde sale el ruido de la bomba (en el patio: se oye aunque el cuarto no esté cargado)")]
        public Transform bomba;
        public Color turbia = new(0.23f, 0.42f, 0.20f, 0.88f);

        public Tinacos Tinacos { get; private set; } = new();
        public Caldera Caldera { get; private set; } = new();
        public Niveles Niveles { get; private set; } = new();
        float vaciaDesde, vaciaPorSegundo;
        public bool Vaciando => vaciaPorSegundo > 0f && Niveles.alberca > 0f;

        /// La alarma: espera un poco y luego se va toda, en esos segundos.
        public void VaciarAlberca(float espera, float segundos)
        {
            Niveles.llenando = false;
            vaciaDesde = Time.time + espera;
            vaciaPorSegundo = Mathf.Max(0.02f, Niveles.alberca) / segundos;
            Debug.Log("[NBP] alberca: se vacía");
        }

        void Desaguar()
        {
            if (vaciaPorSegundo <= 0f || Time.time < vaciaDesde) return;
            Niveles.Vaciar(vaciaPorSegundo * Time.deltaTime);
            if (Niveles.alberca > 0f) return;
            vaciaPorSegundo = 0f;
            Debug.Log("[NBP] alberca: vacía");
        }
        public int ApagadasSolas { get; private set; }
        /// La prueba de la apertura lo activa; a las demás no les conviene quedarse a oscuras ni que alguien mueva el tablero.
        public static bool CierraEnPruebas { get; set; }
        public static bool ConHorario => !PruebaAutomatica.EnPrueba || CierraEnPruebas;

        AudioSource motor, golpe;
        float antes;
        bool avisoBajo, avisoVacio, sonaba;
        MaterialPropertyBlock bloque;

        void Awake()
        {
            I = this;
            motor = Fuente(28f, 0.85f);
            motor.clip = Sonidos.Motor();
            motor.loop = true;
            golpe = Fuente(28f, 1f);
        }

        AudioSource Fuente(float alcance, float volumen)
        {
            var a = bomba.gameObject.AddComponent<AudioSource>();
            a.spatialBlend = 1f;
            a.rolloffMode = AudioRolloffMode.Linear;
            a.minDistance = 2f;
            a.maxDistance = alcance;
            a.volume = volumen;
            a.playOnAwake = false;
            return a;
        }

        void Start() => antes = MemoriaPapel.Ahora;

        public void Restaurar(Tinacos t, Caldera c, Niveles n) { if (t != null) Tinacos = t; if (c != null) Caldera = c; if (n != null) Niveles = n; }

        void Update()
        {
            float ahora = MemoriaPapel.Ahora, desde = antes;
            antes = ahora;
            if (ahora > desde)
            {
                Tinacos.Avanzar(ahora - desde, Turno.HorasEntre(desde, ahora), Energia.Hay(Energia.Bomba), Energia.Hay(Energia.Filtro));
                bool llenaba = Niveles.llenando;
                Niveles.Avanzar(ahora - desde, Energia.Hay("maquinas"), Tinacos);
                if (llenaba && !Niveles.llenando) { Debug.Log("[NBP] alberca: llena"); Hud.I?.Aviso("La alberca ya está llena."); }
                if (Caldera.Avanzar(ahora - desde, Energia.Hay(Energia.Caldera))) BrincaLaValvula();
                Horario(desde, ahora);
            }
            if (Energia.Hay(Energia.Bomba) && Tinacos.Llenos) SeLlenaron();
            Desaguar();
            Sonar();
            Avisar();
            Enturbiar();
        }

        /// El flotador llegó arriba: la bomba se apaga sola.
        void SeLlenaron()
        {
            Energia.Poner(Energia.Bomba, false);
            ApagadasSolas++;
            Debug.Log($"[NBP] máquinas: tinacos llenos, la bomba se apagó sola · {CicloDiaNoche.I.Reloj.Texto}");
            if (Cerca) Hud.I?.Aviso("Tinacos llenos: la bomba se apagó sola.");
        }

        bool Cerca => Vector3.Distance(ControladorPrimeraPersona.I.transform.position, bomba.position) < 14f;

        /// Arranca con esfuerzo, agarra vuelo y al parar se va frenando.
        void Sonar()
        {
            bool bombea = Energia.Hay(Energia.Bomba);
            if (bombea != sonaba)
            {
                sonaba = bombea;
                golpe.PlayOneShot(bombea ? Sonidos.Arranque() : Sonidos.Palanca(), 0.9f);
                if (bombea) { motor.pitch = 0.35f; motor.volume = 0.2f; motor.Play(); }
            }
            if (!motor.isPlaying) return;
            motor.pitch = Mathf.MoveTowards(motor.pitch, bombea ? 1f : 0.15f, Time.deltaTime * (bombea ? 0.55f : 0.7f));
            motor.volume = Mathf.MoveTowards(motor.volume, bombea ? 0.85f : 0f, Time.deltaTime * 0.8f);
            if (!bombea && motor.volume <= 0.01f) motor.Stop();
        }

        void Avisar()
        {
            bool vacio = Tinacos.De(Tinacos.Banos) <= 0.5f, bajo = Tinacos.banos < Tinacos.Bajo;
            if (vacio && !avisoVacio) Hud.I?.Aviso("Se acabó el agua de los baños. Hay que prender la bomba en el cuarto de máquinas.", 4.5f);
            else if (bajo && !avisoBajo && !vacio) Hud.I?.Aviso("Queda poca agua en el tinaco. La bomba está en el cuarto de máquinas.", 4.5f);
            avisoVacio = vacio;
            avisoBajo = bajo;
        }

        void BrincaLaValvula()
        {
            Debug.Log("[NBP] máquinas: brincó la válvula de la caldera y se apagó");
            golpe.PlayOneShot(Sonidos.Silbato(), 1f);
            Hud.I?.Aviso("¡FIIIIII! Brincó la válvula de la caldera y se apagó sola.", 4f);
        }

        void Horario(float desde, float ahora)
        {
            for (int dia = Mathf.FloorToInt(desde / 24f); dia <= Mathf.FloorToInt(ahora / 24f); dia++)
            {
                bool Paso(float hora) => desde < dia * 24f + hora && dia * 24f + hora <= ahora;
                if (!ConHorario) continue;
                if (Paso(Cierre))
                {
                    Energia.CerrarEdificios();
                    Debug.Log("[NBP] máquinas: cierre, edificios sin luz");
                    if (GestorZonas.I.EnInterior) Hud.I?.Aviso("Son las 7:30: la vigilanta apagó todo y echó llave. Por dentro sí puedes abrir.", 4f);
                }
                // si nadie la vio llegar (el tiempo brincó), de todos modos quedó hecho
                if ((dia - 1) % 7 < 5 && Paso(AperturaHasta) && (Energia.PorPrender.Count > 0 || !Tinacos.Llenos) && !Intendenta.I.Abriendo)
                {
                    foreach (var c in Energia.PorPrender) Energia.Poner(c, true);
                    DejarListo();
                    Tinacos.banos = Tinacos.alberca = 100f;
                    Debug.Log("[NBP] máquinas: la intendenta ya había abierto");
                }
            }
        }

        /// Además de las luces: llaves abiertas, caldera tibia y la bomba trabajando si hace falta.
        public void DejarListo()
        {
            Tinacos.cerradas.Clear();
            Caldera.nivel = Caldera.Tibia;
            if (!Tinacos.Llenos) Energia.Poner(Energia.Bomba, true);
        }

        void Enturbiar()
        {
            var a = Alberca.I;
            if (a == null) return;
            var r = a.GetComponent<Renderer>();
            bloque ??= new MaterialPropertyBlock();
            bloque.SetColor("_BaseColor", Color.Lerp(r.sharedMaterial.GetColor("_BaseColor"), turbia, Tinacos.turbia));
            r.SetPropertyBlock(bloque);
        }

        // ------------------------------------------------------------ lo que gastan los muebles

        static string TinacoEn(Vector3 p) => Tinacos.DeZona(GestorZonas.I != null ? GestorZonas.I.ZonaEn(p) : "");
        public static bool HayAgua(Vector3 donde) => I == null || I.Tinacos.Hay(TinacoEn(donde));
        public static string PorQueNoHay(Vector3 donde) => I.Tinacos.Cerrada(TinacoEn(donde)) ? "la llave de paso está cerrada" : "se acabó el agua";
        public static void Gastar(Vector3 donde, float cuanto) => I?.Tinacos.Gastar(TinacoEn(donde), cuanto);

        /// La maestra movió un botón del tablero.
        public void Cambio(string circuito, bool prendido)
        {
            Debug.Log($"[NBP] máquinas: {circuito} {(prendido ? "prendido" : "apagado")} · tinacos {Tinacos.banos:F0} y {Tinacos.alberca:F0}");
            if (circuito == Energia.Bomba && prendido && Tinacos.banos < Tinacos.Bajo && Tinacos.De(Tinacos.Banos) > 0.5f) VidaMaestra.I?.Expediente.SalvoElAgua();
        }
    }
}
