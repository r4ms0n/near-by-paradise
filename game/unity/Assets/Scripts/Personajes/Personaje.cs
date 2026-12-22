using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace Nbp
{
    /// <summary>
    /// Lo que comparten las personas del kinder: caminar abriendo puertas, mirar, hablar (con voz grabada, o subtítulo mientras falte) y las poses hechas por
    /// código (mientras llegan las animaciones de Mixamo): caminar, sobresalto, cara de asco y agacharse a limpiar.
    /// Los modelos vienen de MPFB2, miran hacia su -z local y traen la expresión «asco».
    /// </summary>
    [RequireComponent(typeof(Testigo))]
    public abstract class Personaje : MonoBehaviour
    {
        public Transform jugador;
        public float velocidadCaminar = 1.4f;
        public float velocidadPrisa = 2.3f;
        [Tooltip("Grabaciones de este personaje: cada una se llama como su frase (ver Frases)")]
        public AudioClip[] voces = new AudioClip[0];
        [Tooltip("Ruido de asco que suena si la frase todavía no tiene grabación (opcional)")]
        public AudioClip vozAsco;

        // esqueleto «game_engine» de MPFB2
        Transform cabeza, columna, brazoIzq, brazoDer, antebrazoIzq, antebrazoDer, musloIzq, musloDer, pantorrillaIzq, pantorrillaDer, pieIzq, pieDer, cadera, manoDer;
        Vector3 caderaReposo;
        readonly Dictionary<Transform, Quaternion> reposo = new();
        readonly List<(SkinnedMeshRenderer malla, int indice)> caras = new();
        Quaternion bajarBrazoIzq, bajarBrazoDer;
        float fase, mirarHasta;
        Vector3 mirarA;

        protected Testigo testigo;
        protected Coroutine rutina;
        protected float giroCabeza, golpeHasta = -1f;
        protected bool caminando;
        /// 0 = cara normal, 1 = asco completo (cara, cabeza hacia atrás y mano en la nariz).
        protected float asco;
        /// 0 = de pie, 1 = agachada limpiando.
        protected float agachada;
        /// Sentada en una silla (la directora en su escritorio).
        protected virtual bool Sentada => false;
        float ascoVisto, agachadaVista, sentadaVista = -1f;

        public bool Ocupada => rutina != null;
        public float Asco => ascoVisto;
        protected abstract string Nombre { get; }
        /// Cuánto levanta el antebrazo derecho cuando está quieta (Ivette escribe en el mostrador).
        protected virtual float BrazoOcupado => 0f;

        protected virtual void Awake()
        {
            Preparar();
            var ojos = new GameObject("Ojos").transform;                 // a la altura de los ojos, mirando a su frente
            ojos.SetParent(cabeza, false);
            ojos.SetPositionAndRotation(cabeza.position + transform.up * 0.09f, transform.rotation);
            testigo.ojos = ojos;
        }

        protected virtual void Start()
        {
            // cada zona se carga aparte: la maestra vive en la escena principal
            if (jugador == null && ControladorPrimeraPersona.I != null) jugador = ControladorPrimeraPersona.I.transform;
        }

        void Preparar()
        {
            testigo = GetComponent<Testigo>();
            cabeza = Buscar("head"); columna = Buscar("spine_01");
            brazoIzq = Buscar("upperarm_l"); brazoDer = Buscar("upperarm_r");
            antebrazoIzq = Buscar("lowerarm_l"); antebrazoDer = Buscar("lowerarm_r");
            musloIzq = Buscar("thigh_l"); musloDer = Buscar("thigh_r");
            pantorrillaIzq = Buscar("calf_l"); pantorrillaDer = Buscar("calf_r");
            pieIzq = Buscar("foot_l"); pieDer = Buscar("foot_r");
            cadera = Buscar("pelvis"); manoDer = Buscar("hand_r");
            caderaReposo = transform.InverseTransformPoint(cadera.position);
            reposo.Clear();
            foreach (var h in new[] { columna, cabeza, brazoIzq, brazoDer, antebrazoIzq, antebrazoDer, musloIzq, musloDer, pantorrillaIzq, pantorrillaDer, pieIzq, pieDer })
                reposo[h] = Quaternion.Inverse(transform.rotation) * h.rotation;   // relativo al cuerpo
            // el modelo viene en pose «A»: se calcula el giro que baja cada brazo junto al cuerpo
            bajarBrazoIzq = Bajar(brazoIzq, antebrazoIzq);
            bajarBrazoDer = Bajar(brazoDer, antebrazoDer);
            caras.Clear();
            foreach (var m in GetComponentsInChildren<SkinnedMeshRenderer>(true))
            {
                int i = m.sharedMesh.GetBlendShapeIndex("asco");
                if (i >= 0) caras.Add((m, i));
            }
        }

        Quaternion Bajar(Transform brazo, Transform antebrazo)
        {
            var dir = transform.InverseTransformDirection(antebrazo.position - brazo.position).normalized;
            var abajo = new Vector3(Mathf.Sign(dir.x) * 0.12f, -1f, 0.03f).normalized;
            return Quaternion.FromToRotation(dir, abajo);
        }

        Transform Buscar(string n)
        {
            foreach (var t in GetComponentsInChildren<Transform>(true)) if (t.name == n) return t;
            return null;
        }

        protected virtual void Update() { }

        // ------------------------------------------------------------ mirar y reaccionar

        protected void Voltear(Vector3 punto, float segundos = 2.5f)
        {
            mirarA = punto;
            mirarHasta = Time.time + segundos;
        }

        protected bool EnSuVista(Vector3 punto)
        {
            var o = testigo.Observador;
            var hacia = punto - o.ojos;
            return hacia.magnitude < o.alcanceVista && Vector3.Angle(o.frente, hacia) < o.campoVisionGrados / 2f && testigo.Ve(punto);
        }

        /// Se topa con algo asqueroso: se para en seco, voltea, hace la cara, se tapa la nariz y lo dice.
        protected IEnumerator PonerCaraDeAsco(Vector3 punto, string situacion, float segundos, float cuanto = 1f)
        {
            caminando = false;
            yield return Encarar(punto);
            asco = cuanto;
            float dura = Decir(situacion, cuanto > 0.8f ? vozAsco : null);
            yield return new WaitForSeconds(Mathf.Max(segundos, dura));
            asco = 0;
        }

        /// Gira el cuerpo hacia un punto.
        protected IEnumerator Encarar(Vector3 punto)
        {
            var dir = punto - transform.position;
            dir.y = 0;
            if (dir.sqrMagnitude < 0.01f) yield break;
            var meta = Quaternion.LookRotation(-dir.normalized);          // el modelo mira hacia su -z
            while (Quaternion.Angle(transform.rotation, meta) > 2f)
            {
                transform.rotation = Quaternion.RotateTowards(transform.rotation, meta, 300f * Time.deltaTime);
                yield return null;
            }
        }

        protected IEnumerator MirarAlrededor(float segundos)
        {
            float t = 0;
            while (t < segundos)
            {
                t += Time.deltaTime;
                giroCabeza = Mathf.Sin(t * 2.2f) * 55f;
                yield return null;
            }
        }

        // ------------------------------------------------------------ caminar

        /// Mientras camina, una vez por segundo.
        protected virtual void AlCaminar() { }

        protected IEnumerator Caminar(IEnumerable<Vector3> puntos, float velocidad, bool cerrarAlFinal = false)
        {
            caminando = true;
            float revisar = 0;
            foreach (var punto in puntos)
            {
                var destino = new Vector3(punto.x, transform.position.y, punto.z);
                while (Vector3.Distance(transform.position, destino) > 0.05f)
                {
                    var dir = destino - transform.position;
                    transform.position = Vector3.MoveTowards(transform.position, destino, velocidad * Time.deltaTime);
                    transform.rotation = Quaternion.RotateTowards(transform.rotation, Quaternion.LookRotation(-dir.normalized), 360f * Time.deltaTime);

                    // si hay una puerta cerrada enfrente, se detiene, la abre y espera a que gire
                    var puerta = PuertaEnfrente(dir);
                    if (puerta != null && !puerta.Abierta)
                    {
                        caminando = false;
                        puerta.Abrir();
                        Debug.Log($"[NBP] {Nombre} abre {puerta.name}");
                        if (!abiertasPorElla.Contains(puerta)) abiertasPorElla.Add(puerta);
                        float limite = Time.time + 2f;
                        while (puerta != null && !puerta.TerminoDeAbrir && Time.time < limite) yield return null;
                        caminando = true;
                    }
                    CerrarLasQueDejoAtras();

                    revisar += Time.deltaTime;
                    if (revisar > 1f) { revisar = 0; AlCaminar(); }
                    yield return null;
                }
            }
            caminando = false;
            CerrarLasQueDejoAtras(cerrarAlFinal);
        }

        readonly List<Puerta> abiertasPorElla = new();
        readonly RaycastHit[] golpes = new RaycastHit[8];

        Puerta PuertaEnfrente(Vector3 dir)
        {
            dir.y = 0;
            if (dir.sqrMagnitude < 1e-4f) return null;
            int n = Physics.RaycastNonAlloc(transform.position + Vector3.up * 1.1f, dir.normalized, golpes, Mathf.Min(1.2f, dir.magnitude + 0.3f), ~0, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < n; i++)
            {
                var p = golpes[i].collider.GetComponentInParent<Puerta>();
                if (p != null) return p;
            }
            return null;
        }

        /// Las puertas que ella abrió se cierran cuando ya quedaron atrás (como las encontró).
        void CerrarLasQueDejoAtras(bool forzar = false)
        {
            for (int i = abiertasPorElla.Count - 1; i >= 0; i--)
            {
                var p = abiertasPorElla[i];
                if (p == null) { abiertasPorElla.RemoveAt(i); continue; }
                var plano = p.GetComponent<Renderer>() ? p.GetComponent<Renderer>().bounds.center : p.transform.position;
                if (!forzar && Vector3.Distance(new Vector3(plano.x, 0, plano.z), new Vector3(transform.position.x, 0, transform.position.z)) < 2.0f) continue;
                p.Cerrar();
                Debug.Log($"[NBP] {Nombre} cierra {p.name}");
                abiertasPorElla.RemoveAt(i);
            }
        }

        // ------------------------------------------------------------ poses

        // Después de todo lo demás del cuadro, para que nada pise la pose.
        /// Nadie la ve: no hace falta moverle los huesos.
        protected virtual bool SinPose => false;

        /// ¿Se podría ver a alguien parado ahí? Entre dos cuartos distintos hay muro: no se dibuja a la gente del salón de junto.
        public static bool SePuedeVer(Vector3 punto, float lejos)
        {
            var g = GestorZonas.I;
            var yo = ControladorPrimeraPersona.I;
            if (g == null || yo == null) return true;
            if (Vector3.Distance(yo.transform.position, punto) > lejos) return false;
            string zona = g.ZonaEn(punto);
            if (zona != "" && !g.Cargada(zona)) return false;
            return !g.EnInterior || zona == "" || g.SalaEn(punto) == g.SalaActual;
        }

        void LateUpdate()
        {
            if (SinPose) return;
            float t = Time.time, k = 1f - Mathf.Exp(-Time.deltaTime * 10f);
            fase += Time.deltaTime * (caminando ? 6.5f : 0f);

            // la cabeza sigue a la maestra si está cerca y no está ocupada; si oyó algo, voltea hacia allá
            bool oyoAlgo = t < mirarHasta;
            if (!caminando && !Ocupada && (oyoAlgo || jugador != null))
            {
                var local = transform.InverseTransformPoint(oyoAlgo ? mirarA : jugador.position);
                float yaw = Mathf.Atan2(-local.x, -local.z) * Mathf.Rad2Deg;
                giroCabeza = Mathf.Lerp(giroCabeza, oyoAlgo || local.magnitude < 9f ? Mathf.Clamp(yaw, -70f, 70f) : 0f, k);
            }
            else if (!Ocupada || asco > 0 || agachada > 0) giroCabeza = Mathf.Lerp(giroCabeza, 0f, k);

            ascoVisto = Mathf.MoveTowards(ascoVisto, asco, Time.deltaTime * 4f);
            agachadaVista = Mathf.MoveTowards(agachadaVista, agachada, Time.deltaTime * 2.5f);
            float susto = Mathf.Sin(Mathf.Clamp01((golpeHasta - t) / 0.7f) * Mathf.PI);
            Pintar(caminando ? Mathf.Sin(fase) : 0f, susto, ascoVisto, agachadaVista, t);
            float meta = Sentada && !caminando ? 1f : 0f;
            sentadaVista = sentadaVista < 0f ? meta : Mathf.MoveTowards(sentadaVista, meta, Time.deltaTime * 1.8f);      // se levanta y se sienta sin brincar
            if (sentadaVista > 0f) Sentar(Mathf.SmoothStep(0f, 1f, sentadaVista));
        }

        /// Baja la cadera al asiento y dobla cadera y rodillas.
        void Sentar(float k = 1f)
        {
            var x = Vector3.right;
            float baja = Mathf.Max(0, caderaReposo.y - AlturaCadera);
            cadera.position = transform.TransformPoint(caderaReposo + Vector3.down * (baja * k));
            foreach (var (muslo, pierna, pie) in new[] { (musloIzq, pantorrillaIzq, pieIzq), (musloDer, pantorrillaDer, pieDer) })
            {
                Poner(muslo, Quaternion.AngleAxis(84f * k, x));
                Poner(pierna, Quaternion.AngleAxis(-80f * k, x), muslo);
                Poner(pie, Quaternion.identity);
            }
        }

        /// Para las imágenes de prueba en el editor.
        public void Posar(float cuantoAsco, float cuantoAgachada = 0f)
        {
            Preparar();
            foreach (var m in GetComponentsInChildren<SkinnedMeshRenderer>(true)) { m.updateWhenOffscreen = true; m.forceMatrixRecalculationPerRender = true; }
            Pintar(0, 0, cuantoAsco, cuantoAgachada, 0);
            if (Sentada) Sentar();
        }

        void Pintar(float paso, float susto, float a, float g, float t)
        {
            foreach (var (malla, i) in caras) malla.SetBlendShapeWeight(i, a * 100f);
            var x = Vector3.right;
            cadera.position = transform.TransformPoint(caderaReposo + Vector3.down * (g * 0.085f));   // al doblar las rodillas baja el cuerpo
            // como mira hacia -z, un giro positivo en x lleva brazos y muslos al frente, y la cabeza hacia atrás
            // agacharse: el tronco se dobla al frente y las rodillas ceden
            Poner(columna, Quaternion.AngleAxis(-g * 48f + a * 7f, x));
            var tronco = columna;
            // con el asco la cabeza se va hacia atrás y se ladea; con el pelotazo, solo hacia atrás
            Poner(cabeza, Quaternion.AngleAxis(giroCabeza - a * 10f, Vector3.up) * Quaternion.AngleAxis(susto * 18f + a * 13f + g * 14f, x), tronco);

            float escribir = caminando || a > 0.1f || g > 0.1f ? 0f : BrazoOcupado + (BrazoOcupado != 0 ? Mathf.Sin(t * 8f) * 3f : 0f);
            float tallar = g * Mathf.Sin(t * 9f) * 14f;
            Poner(brazoIzq, Quaternion.AngleAxis(-paso * 22f + g * 70f, x) * bajarBrazoIzq, tronco);
            // la mano derecha sube a taparse la nariz
            Poner(brazoDer, Quaternion.AngleAxis(paso * 22f + escribir + a * 56f + g * 84f + tallar, x) * bajarBrazoDer, tronco);
            Poner(antebrazoIzq, Quaternion.AngleAxis((caminando ? 14f : 6f) + susto * 95f + g * 8f, x), brazoIzq);
            Poner(antebrazoDer, Quaternion.AngleAxis((caminando ? 14f : BrazoOcupado != 0 && g < 0.1f ? 35f * (1f - a) : 6f) + susto * 95f + g * 6f, x), brazoDer);
            if (a > 0.01f)                                       // el antebrazo apunta a la nariz, esté como esté la cabeza
            {
                var nariz = cabeza.position + transform.up * 0.055f - transform.forward * 0.13f;
                var giroNariz = Quaternion.FromToRotation(manoDer.position - antebrazoDer.position, nariz - antebrazoDer.position);
                antebrazoDer.rotation = Quaternion.Slerp(Quaternion.identity, giroNariz, a) * antebrazoDer.rotation;
            }
            // piernas: zancada y rodilla
            Poner(musloIzq, Quaternion.AngleAxis(paso * 26f + g * 30f, x));
            Poner(musloDer, Quaternion.AngleAxis(-paso * 26f + g * 30f, x));
            Poner(pantorrillaIzq, Quaternion.AngleAxis(-Mathf.Max(0, -paso) * 35f - g * 52f, x), musloIzq);
            Poner(pantorrillaDer, Quaternion.AngleAxis(-Mathf.Max(0, paso) * 35f - g * 52f, x), musloDer);
            if (g > 0.01f) { Poner(pieIzq, Quaternion.identity); Poner(pieDer, Quaternion.identity); }      // las suelas, planas en el piso
            else { Poner(pieIzq, Quaternion.identity, pantorrillaIzq); Poner(pieDer, Quaternion.identity, pantorrillaDer); }
        }

        /// Gira un hueso desde su pose de reposo. El giro va en ejes del cuerpo (x = derecha, y = arriba).
        /// Si se da el padre, el giro del padre se arrastra (los antebrazos siguen a los brazos).
        void Poner(Transform hueso, Quaternion giro, Transform padre = null)
        {
            if (hueso == null) return;
            var cuerpo = transform.rotation;
            var arrastre = padre != null ? padre.rotation * Quaternion.Inverse(cuerpo * reposo[padre]) : Quaternion.identity;
            // primero se dobla en ejes del cuerpo (el codo y la rodilla doblan hacia el frente) y luego se arrastra con el padre
            hueso.rotation = arrastre * cuerpo * giro * reposo[hueso];
        }

        /// ¿Le llegó? Voltea y dice lo que piensa.
        public bool OlerPedo(Vector3 donde)
        {
            if (!testigo.enabled || Vector3.Distance(donde, transform.position) > 6f) return false;
            Voltear(donde, 3f);
            if (!Ocupada) asco = 0.6f;
            CancelInvoke(nameof(YaPaso));
            Invoke(nameof(YaPaso), 2.4f);
            Decir(SituacionPedo);
            return true;
        }

        /// ¿Hay a la vista alguien que se pueda dar cuenta, en el mismo cuarto que ese punto?
        public static bool HayAlguienCon(Vector3 punto)
        {
            var sala = GestorZonas.I.SalaEn(punto);
            foreach (var p in FindObjectsByType<Personaje>()) if (p.PuedeNotar && Vector3.Distance(p.transform.position, punto) < 9f && GestorZonas.I.SalaEn(p.transform.position) == sala) return true;
            return false;
        }

        /// ¿Está presente y con quien pueda darse cuenta?
        public bool PuedeNotar => testigo != null && testigo.enabled && SituacionManos != null;
        public bool VeAlgo(Vector3 punto) => EnSuVista(punto);
        /// Qué dice cuando le ve (o le huele) las manos sucias a la maestra. null = no le importa.
        protected virtual string SituacionManos => null;

        public void NotarManos(Vector3 donde)
        {
            Voltear(donde, 4f);
            if (!Ocupada) asco = 0.8f;
            CancelInvoke(nameof(YaPaso));
            Invoke(nameof(YaPaso), 3f);
            Decir(SituacionManos);
        }

        /// Le llegó el olor de la maestra (por la toalla o por no limpiarse).
        public virtual void NotarOlor(Vector3 donde, bool porLaToalla)
        {
            Voltear(donde, 4f);
            if (!Ocupada) asco = 0.6f;
            CancelInvoke(nameof(YaPaso));
            Invoke(nameof(YaPaso), 3f);
            Decir(Raiz + "-olor");
        }

        /// La encontró en la taza con la puerta abierta: grita y voltea a otro lado.
        public void CacharEnLaTaza(Vector3 donde)
        {
            Voltear(transform.position * 2f - donde, 4f);
            asco = 0.8f;
            CancelInvoke(nameof(YaPaso));
            Invoke(nameof(YaPaso), 3f);
            Decir(Raiz + "-puerta");
        }

        /// Con qué empiezan sus frases.
        protected virtual string Raiz => Nombre.ToLowerInvariant();
        /// Cómo se llama su grabación de esa frase.
        protected virtual string Voz(string id) => id;
        /// A qué altura queda su cadera al sentarse.
        protected virtual float AlturaCadera => 0.56f;

        /// Vio a la maestra haciendo una cochinada: se lo dice y va el chisme a dirección.
        protected void Acusar(Vector3 donde, string situacion)
        {
            IEvidencia e = null;
            foreach (var x in Evidencias.TodasALaVista)
                if (x.Queja != null && x is not Necesidad { Autor: not null } && (e == null || (x.Punto - donde).sqrMagnitude < (e.Punto - donde).sqrMagnitude)) e = x;
            if (e == null || Vigilancia.I.Descubierta(e)) return;
            Vigilancia.I.Marcar(e);
            Voltear(donde, 4f);
            Decir(situacion);
            Quejas.Levantar(e.Queja.Value, GestorZonas.I.SalaEn(donde)?.nombre ?? "el patio", e.Zona);
        }

        protected IEnumerator IrPorElPatio(Vector3 meta, float velocidad)
        {
            List<Vector3> camino = null;
            yield return Rutas.BuscarPorPartes(transform.position, meta, Rutas.HayLugar, c => camino = c);
            camino.Add(meta);
            yield return Caminar(camino, velocidad);
        }

        void YaPaso() { if (!Ocupada) asco = 0f; }
        protected abstract string SituacionPedo { get; }

        // ------------------------------------------------------------ diálogo

        /// Solo se oye (y se lee) si la maestra está cerca de donde pasa.
        public const float AlcanceVoz = 10f;
        static readonly System.Random azarFrases = new();
        AudioSource voz;

        public bool SeOye => jugador == null || Vector3.Distance(jugador.position, transform.position) <= AlcanceVoz;

        /// Dice la siguiente frase de esa situación. Devuelve cuánto dura la grabación (0 si todavía no hay).
        public float Decir(string situacion, AudioClip siNoHay = null)
        {
            var (id, texto) = Frases.Siguiente(situacion, azarFrases);
            var clip = System.Array.Find(voces, v => v != null && v.name == Voz(id));
            bool grabada = clip != null;
            if (clip == null) clip = siNoHay;
            Debug.Log($"[NBP] {Nombre} [{id}{(grabada ? " · voz" : "")}{(SeOye ? "" : " · lejos")}]: {texto}");
            if (clip != null) Hablar(clip);
            // con grabación se oye solo la voz; el subtítulo es para las que faltan
            if (SeOye && !grabada) Hud.I?.Subtitulo(Nombre, texto, Mathf.Max(3.2f, texto.Length * 0.07f));
            return grabada ? clip.length : 0f;
        }

        void Hablar(AudioClip clip)
        {
            if (voz == null)
            {
                voz = gameObject.AddComponent<AudioSource>();
                voz.spatialBlend = 1f;
                voz.rolloffMode = AudioRolloffMode.Linear;      // a 10 m ya no se oye nada
                voz.minDistance = 1.5f;
                voz.maxDistance = AlcanceVoz;
                voz.playOnAwake = false;
            }
            voz.Stop();                                         // una frase a la vez
            voz.clip = clip;
            voz.Play();
        }
    }
}
