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
    public abstract partial class Personaje : MonoBehaviour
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
        float pierna = 0.8f, tobillo, rodillaDeFabrica;                       // largo de la pierna (en el mundo) y altura del tobillo de pie
        // caminata y descanso
        Vector3 antesPos;
        float antesGiro, rapidez, andando, corre, apertura, girando, avanzaba, semilla, hablaHasta, proximoAdeman, ademanHasta, cuantoAdeman, brazoVisto, ajuste;
        bool medido;
        Ademan ademan;
        static readonly Andares Comun = new();
        /// Su manera de caminar.
        protected virtual Andares Paso => Comun;
        readonly Dictionary<Transform, Quaternion> reposo = new();
        readonly List<(SkinnedMeshRenderer malla, int indice)> caras = new();
        Quaternion bajarBrazoIzq, bajarBrazoDer, rectoIzq, rectoDer, juntaIzq, juntaDer, puntaIzq, puntaDer;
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
            GuardarSueter();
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
            pierna = Mathf.Max(0.2f, musloIzq.position.y - pieIzq.position.y);
            tobillo = pieIzq.position.y - transform.position.y;
            (juntaIzq, puntaIzq) = Juntar(musloIzq, pieIzq, Buscar("ball_l"));
            (juntaDer, puntaDer) = Juntar(musloDer, pieDer, Buscar("ball_r"));
            rodillaDeFabrica = Mathf.Min(20f, Vector3.Angle(pantorrillaIzq.position - musloIzq.position, pieIzq.position - pantorrillaIzq.position));
            semilla = Mathf.Abs(name.GetHashCode() % 997) * 0.37f;
            reposo.Clear();
            foreach (var h in new[] { columna, cabeza, brazoIzq, brazoDer, antebrazoIzq, antebrazoDer, musloIzq, musloDer, pantorrillaIzq, pantorrillaDer, pieIzq, pieDer })
                reposo[h] = Quaternion.Inverse(transform.rotation) * h.rotation;   // relativo al cuerpo
            // el modelo viene en pose «A»: se calcula el giro que baja cada brazo junto al cuerpo
            bajarBrazoIzq = Bajar(brazoIzq, antebrazoIzq);
            bajarBrazoDer = Bajar(brazoDer, antebrazoDer);
            rectoIzq = Enderezar(brazoIzq, antebrazoIzq, Buscar("hand_l"), bajarBrazoIzq);
            rectoDer = Enderezar(brazoDer, antebrazoDer, manoDer, bajarBrazoDer);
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

        /// El modelo trae las piernas abiertas y las puntas hacia afuera: cuánto hay que girar el muslo para que el pie quede casi debajo de la
        /// cadera, y el pie para que apunte al frente (se le dejan 5 grados, lo natural).
        (Quaternion junta, Quaternion punta) Juntar(Transform muslo, Transform pie, Transform dedos)
        {
            Vector3 a = transform.InverseTransformPoint(muslo.position), b = transform.InverseTransformPoint(pie.position);
            float quiere = a.x * 0.80f;
            var junta = Quaternion.FromToRotation(new Vector3(b.x - a.x, b.y - a.y, 0f), new Vector3(quiere - a.x, b.y - a.y, 0f));
            if (dedos == null) return (junta, Quaternion.identity);
            var d = transform.InverseTransformDirection(dedos.position - pie.position);
            float abre = Vector3.SignedAngle(Vector3.back, new Vector3(d.x, 0f, d.z), Vector3.up);
            return (junta, Quaternion.AngleAxis(Mathf.Sign(abre) * Mathf.Min(5f, Mathf.Abs(abre)) - abre, Vector3.up));
        }

        /// El modelo trae los codos doblados: cuánto hay que girar el antebrazo para que cuelgue casi derecho (se le deja un poco, lo natural).
        Quaternion Enderezar(Transform brazo, Transform antebrazo, Transform mano, Quaternion bajar)
        {
            var arriba = bajar * transform.InverseTransformDirection(antebrazo.position - brazo.position).normalized;
            var abajo = bajar * transform.InverseTransformDirection(mano.position - antebrazo.position).normalized;
            return Quaternion.Slerp(Quaternion.identity, Quaternion.FromToRotation(abajo, arriba), 0.85f);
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
            float falta, gira = 0f;
            while ((falta = Quaternion.Angle(transform.rotation, meta)) > 2f)
            {
                gira = Mathf.MoveTowards(gira, Mathf.Clamp(falta * 4.5f, 35f, 260f), Time.deltaTime * 900f);      // arranca y termina suave
                transform.rotation = Quaternion.RotateTowards(transform.rotation, meta, gira * Time.deltaTime);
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
            velocidad *= Paso.prisa;
            var ruta = new List<Vector3>(puntos);
            for (int i = 0; i < ruta.Count; i++)
            {
                var punto = ruta[i];
                var destino = new Vector3(punto.x, transform.position.y, punto.z);
                while (Vector3.Distance(transform.position, destino) > 0.05f)
                {
                    var dir = destino - transform.position;
                    var hacia = Quaternion.LookRotation(-dir.normalized);
                    float desvio = Quaternion.Angle(transform.rotation, hacia);
                    avanzaba = Marcha.Velocidad(avanzaba, velocidad, i == ruta.Count - 1 ? dir.magnitude : float.MaxValue, desvio, Time.deltaTime);
                    transform.position = Vector3.MoveTowards(transform.position, destino, avanzaba * Time.deltaTime);
                    transform.rotation = Quaternion.RotateTowards(transform.rotation, hacia, Mathf.Clamp(desvio * 6f, 40f, 420f) * Time.deltaTime);

                    // si hay una puerta cerrada enfrente, se detiene, la abre y espera a que gire
                    var puerta = PuertaEnfrente(dir);
                    if (puerta != null && !puerta.Abierta)
                    {
                        caminando = false;
                        avanzaba = 0f;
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
            avanzaba = 0f;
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
            if (!g.EnInterior || zona == "") return true;
            var sala = g.SalaEn(punto);
            return sala == g.SalaActual || sala != null && g.SalaActual != null && CuartosTapados.SeVe(sala.id, g.SalaActual.id);        // la entrada, la nave y el pozo son un solo espacio
        }

        void LateUpdate()
        {
            if (SinPose) return;
            float t = Time.time, k = 1f - Mathf.Exp(-Time.deltaTime * 10f);
            Medir();
            if (Nada != Estilo.Ninguno) { PintarNado(Nada, Time.deltaTime); DespuesDePosar(); return; }
            antesNada = Estilo.Ninguno;

            // la cabeza sigue a la maestra si está cerca y no está ocupada; si oyó algo, voltea hacia allá
            bool oyoAlgo = t < mirarHasta;
            if (!caminando && !Ocupada && (oyoAlgo || jugador != null))
            {
                var local = transform.InverseTransformPoint(oyoAlgo ? mirarA : jugador.position);
                float yaw = Mathf.Atan2(-local.x, -local.z) * Mathf.Rad2Deg;
                giroCabeza = Mathf.Lerp(giroCabeza, oyoAlgo || local.magnitude < 9f ? Mathf.Clamp(yaw, -70f, 70f) : 0f, k);
            }
            else if (!Ocupada || asco > 0 || agachada > 0) giroCabeza = Mathf.Lerp(giroCabeza, 0f, k);
            else      // ocupada en lo suyo: la vista se le va a los lados, más o menos según quién sea
                giroCabeza = Mathf.Lerp(giroCabeza, (Mathf.PerlinNoise(t * 0.45f, semilla) - 0.5f) * 2.4f * (caminando ? Paso.mira : 11f), 1f - Mathf.Exp(-Time.deltaTime * 1.8f));

            ascoVisto = Mathf.MoveTowards(ascoVisto, asco, Time.deltaTime * 4f);
            agachadaVista = Mathf.MoveTowards(agachadaVista, agachada, Time.deltaTime * 2.5f);
            float susto = Mathf.Sin(Mathf.Clamp01((golpeHasta - t) / 0.7f) * Mathf.PI);
            ElegirAdeman(t);
            brazoVisto = Mathf.MoveTowards(brazoVisto, caminando || asco > 0.1f || agachada > 0.1f || cuantoAdeman > 0.3f ? 0f : BrazoOcupado, Time.deltaTime * 170f);      // sube y baja sin brincar
            Pintar(susto, ascoVisto, agachadaVista, t);
            float meta = (Sentada || sentadaAqui) && !caminando ? 1f : 0f;
            sentadaVista = sentadaVista < 0f ? meta : Mathf.MoveTowards(sentadaVista, meta, Time.deltaTime * 1.8f);      // se levanta y se sienta sin brincar
            if (sentadaVista > 0f) Sentar(Mathf.SmoothStep(0f, 1f, sentadaVista));
            AcomodarMano();
            DespuesDePosar();
        }

        /// Para quien tiene que acomodar algo más, ya con la pose del cuadro puesta.
        protected virtual void DespuesDePosar() { }

        /// Lleva la mano a ese punto doblando el codo hacia afuera y abajo. cuanto = de 0 (la pose que ya traía) a 1.
        protected void Alcanzar(bool derecha, Vector3 punto, float cuanto)
        {
            Transform brazo = derecha ? brazoDer : brazoIzq, ante = derecha ? antebrazoDer : antebrazoIzq, mano = derecha ? manoDer : Buscar("hand_l");
            float a = Vector3.Distance(brazo.position, ante.position), b = Vector3.Distance(ante.position, mano.position);
            var hacia = punto - brazo.position;
            float d = Mathf.Clamp(hacia.magnitude, Mathf.Abs(a - b) + 0.02f, (a + b) * 0.995f);
            hacia.Normalize();
            float lado = Mathf.Sign(transform.InverseTransformPoint(brazo.position).x);
            var codo = Vector3.ProjectOnPlane(-transform.up + transform.right * (lado * 0.55f), hacia).normalized;
            float x = (a * a - b * b + d * d) / (2f * d), y = Mathf.Sqrt(Mathf.Max(0f, a * a - x * x));
            var pCodo = brazo.position + hacia * x + codo * y;
            brazo.rotation = Quaternion.Slerp(Quaternion.identity, Quaternion.FromToRotation(ante.position - brazo.position, pCodo - brazo.position), cuanto) * brazo.rotation;
            var fin = Vector3.Lerp(mano.position, punto, cuanto);
            ante.rotation = Quaternion.FromToRotation(mano.position - ante.position, fin - ante.position) * ante.rotation;
        }

        /// Baja la cadera al asiento y dobla cadera y rodillas.
        void Sentar(float k = 1f)
        {
            var x = Vector3.right;
            float baja = Mathf.Max(0, caderaReposo.y - AlturaCadera);
            cadera.position = transform.TransformPoint(caderaReposo + Vector3.down * (baja * k));
            foreach (var (muslo, pierna, pie, junta, punta) in new[] { (musloIzq, pantorrillaIzq, pieIzq, juntaIzq, puntaIzq), (musloDer, pantorrillaDer, pieDer, juntaDer, puntaDer) })
            {
                Poner(muslo, Quaternion.AngleAxis(84f * k, x) * junta);
                Poner(pierna, Quaternion.AngleAxis(-80f * k, x), muslo);
                Poner(pie, punta);
            }
        }

        /// Para las imágenes de prueba en el editor.
        public void Posar(float cuantoAsco, float cuantoAgachada = 0f)
        {
            Preparar();
            foreach (var m in GetComponentsInChildren<SkinnedMeshRenderer>(true)) { m.updateWhenOffscreen = true; m.forceMatrixRecalculationPerRender = true; }
            andando = 0f;
            brazoVisto = 0f;
            Pintar(0, cuantoAsco, cuantoAgachada, 0);
            if (Sentada) Sentar();
        }

        /// Para las imágenes de prueba: congelada a medio paso, o haciendo un ademán. Devuelve cuánto avanza en un ciclo.
        public float PosarPaso(float velocidad, float enFase, Ademan gesto = Ademan.Ninguno)
        {
            if (reposo.Count == 0) Preparar();                              // la pose de reposo se lee una sola vez
            foreach (var m in GetComponentsInChildren<SkinnedMeshRenderer>(true)) { m.updateWhenOffscreen = true; m.forceMatrixRecalculationPerRender = true; }
            andando = velocidad > 0f ? 1f : 0f;
            brazoVisto = 0f;
            apertura = Marcha.Apertura(velocidad, pierna, Paso.zancada, out corre);
            fase = enFase;
            ademan = gesto;
            cuantoAdeman = gesto == Ademan.Ninguno ? 0f : 1f;
            Pintar(0, 0, 0, 1f);
            return Marcha.Ciclo(apertura, pierna, corre);
        }
        /// Su prisa, para que en el desfile cada quien vaya a su velocidad.
        public float Prisa => Paso.prisa;

        /// Para las pruebas: que camine por esos puntos, deje lo que estaba haciendo.
        public void Ensayar(IEnumerable<Vector3> puntos, float velocidad)
        {
            if (rutina != null) StopCoroutine(rutina);
            asco = agachada = 0f;
            rutina = StartCoroutine(Ensayo(puntos, velocidad));
        }

        IEnumerator Ensayo(IEnumerable<Vector3> puntos, float velocidad) { yield return Caminar(puntos, velocidad); rutina = null; }

        /// Qué tan rápido se movió de verdad en este cuadro: de ahí salen el largo del paso y el ritmo.
        void Medir()
        {
            float dt = Mathf.Max(1e-4f, Time.deltaTime);
            var p = transform.position;
            float g = transform.eulerAngles.y;
            if (!medido) { medido = true; antesPos = p; antesGiro = g; }
            float v = new Vector2(p.x - antesPos.x, p.z - antesPos.z).magnitude / dt, w = Mathf.Abs(Mathf.DeltaAngle(antesGiro, g)) / dt;
            antesPos = p; antesGiro = g;
            if (v > 7f) v = 0f;                                              // la cambiaron de lugar: no son pasos
            float suave = 1f - Mathf.Exp(-dt * 9f);
            rapidez = Mathf.Lerp(rapidez, caminando ? v : 0f, suave);
            girando = Mathf.Lerp(girando, caminando || w > 900f ? 0f : w, suave);
            bool pasitos = !caminando && girando > 35f;                       // al dar la vuelta parada mueve los pies
            andando = Mathf.MoveTowards(andando, caminando ? 1f : pasitos ? 0.55f : 0f, dt * 4.5f);
            if (pasitos) { corre = 0f; apertura = 9f; fase += dt * 7.5f; return; }
            apertura = Marcha.Apertura(rapidez, pierna, Paso.zancada, out corre);
            fase += dt * Mathf.PI * 2f * rapidez / Marcha.Ciclo(apertura, pierna, corre);
        }

        /// Parada y sin nada en las manos: platica con ellas mientras habla y, si no, de vez en cuando hace algo suyo.
        void ElegirAdeman(float t)
        {
            bool platica = !caminando && asco < 0.05f && agachada < 0.05f && girando < 35f, libre = platica && !Sentada && BrazoOcupado == 0f;
            if (platica && t < hablaHasta) { if (cuantoAdeman < 0.05f || ademan == Ademan.Hablar) ademan = Ademan.Hablar; else ademanHasta = 0f; }
            else if (libre && t > proximoAdeman && Paso.ademanes.Length > 0 && cuantoAdeman < 0.02f)
            {
                ademan = Paso.ademanes[Random.Range(0, Paso.ademanes.Length)];
                ademanHasta = t + Random.Range(2.2f, 4.5f);
                proximoAdeman = ademanHasta + Random.Range(22f, 50f) / Mathf.Max(0.2f, Paso.inquieta);
            }
            bool sigue = ademan == Ademan.Hablar ? platica && t < hablaHasta : libre && t < ademanHasta;
            cuantoAdeman = Mathf.MoveTowards(cuantoAdeman, sigue ? 1f : 0f, Time.deltaTime * 2.4f);
        }

        void Pintar(float susto, float a, float g, float t)
        {
            foreach (var (malla, i) in caras) malla.SetBlendShapeWeight(i, a * 100f);
            var e = Paso;
            Vector3 x = Vector3.right, y = Vector3.up, z = Vector3.forward;
            float w = andando * (1f - g), quieta = (1f - andando) * (1f - g), sen = Mathf.Sin(fase), cos = Mathf.Cos(fase);
            // lados del cuerpo: el modelo mira a -z, así que no se da por hecho cuál es cuál
            float izq = Mathf.Sign(transform.InverseTransformPoint(brazoIzq.position).x), der = -izq;

            // de pie carga el peso en una pierna y luego en la otra; al caminar, en la que pisa
            float ti = t * 0.16f * e.inquieta + semilla;
            float carga = Mathf.Clamp((Mathf.PerlinNoise(ti, semilla) - 0.5f) * 4f, -1f, 1f) * quieta;
            float lado = izq * (-cos * e.peso * w + carga * 0.020f), respira = Mathf.Sin(t * 1.55f + semilla) * quieta;
            // al doblar las rodillas baja el cuerpo
            cadera.position = transform.TransformPoint(caderaReposo + new Vector3(lado / transform.lossyScale.x, -g * 0.085f, 0f));

            // como mira hacia -z, un giro positivo en x lleva brazos y muslos al frente, y la cabeza hacia atrás
            // agacharse: el tronco se dobla al frente y las rodillas ceden
            float adelante = Mathf.Lerp(e.inclina * 0.5f, e.inclina + corre * 9f, w), tuerce = izq * sen * e.hombros * (1f + corre) * w;
            float ladeo = izq * (carga * 2.2f - cos * e.peso * 70f * w);
            Poner(columna, Quaternion.AngleAxis(ladeo, z) * Quaternion.AngleAxis(tuerce, y) * Quaternion.AngleAxis(-g * 48f + a * 7f - adelante * (1f - g) + respira * 0.8f, x));
            var tronco = columna;
            float q = Mathf.SmoothStep(0f, 1f, cuantoAdeman), habla = ademan == Ademan.Hablar ? q : 0f, reloj = ademan == Ademan.Reloj ? q : 0f;
            // la cabeza deshace lo que gira y se inclina el tronco: la vista va al frente
            float cabeceo = susto * 18f + a * 13f + g * 14f + (adelante + e.barbilla) * (1f - g) - reloj * 24f + habla * Mathf.Sin(t * 4.3f) * 3.5f + (Mathf.PerlinNoise(semilla, t * 0.3f) - 0.5f) * 7f * quieta;
            Poner(cabeza, Quaternion.AngleAxis(-ladeo * 0.8f, z) * Quaternion.AngleAxis(giroCabeza - a * 10f - tuerce * 0.9f - izq * reloj * 20f, y) * Quaternion.AngleAxis(cabeceo, x), tronco);

            // brazos: al revés de las piernas, con el codo cediendo al ir al frente
            float hace = Mathf.Clamp01(brazoVisto / 24f), escribir = brazoVisto + hace * Mathf.Sin(t * 8f) * 3f;
            float tallar = g * Mathf.Sin(t * 9f) * 14f, brazo = Mathf.Lerp(apertura * 0.85f, 34f, corre) * e.braceo * w;
            // los codos van casi derechos: solo se doblan al correr, al estar sentada o para hacer algo
            float vaIzq = -Mathf.Sin(fase - 0.18f), vaDer = -vaIzq, regazo = Mathf.SmoothStep(0f, 1f, sentadaVista);
            float codo = Mathf.Lerp(4f, Mathf.Lerp(e.codo, 52f, corre), w) + regazo * 62f;
            float suelta = Mathf.Sin(t * 1.1f + semilla) * 1.6f * quieta;
            // platicar, en desorden para que no se note el ciclo
            float ha = habla * (0.55f + 0.45f * Mathf.PerlinNoise(t * 1.3f, semilla)), hb = habla * (0.35f + 0.65f * Mathf.PerlinNoise(semilla, t * 1.1f));
            float juntas = ademan == Ademan.ManosJuntas ? q : 0f, cintura = ademan == Ademan.Cintura ? q : 0f, pelo = ademan == Ademan.Pelo ? q : 0f;

            Poner(brazoIzq, Quaternion.AngleAxis(izq * 3f, z) * Quaternion.AngleAxis(vaIzq * brazo + regazo * 14f + g * 70f + suelta + hb * (5f + 4f * Mathf.Sin(t * 2.7f)) + juntas * 15f + reloj * 24f, x) * bajarBrazoIzq, tronco);
            // la mano derecha sube a taparse la nariz
            Poner(brazoDer, Quaternion.AngleAxis(der * (3f + cintura * 36f), z) * Quaternion.AngleAxis(vaDer * brazo + regazo * 14f * (1f - hace) + escribir + a * 56f + g * 84f + tallar - suelta + ha * (10f + 6f * Mathf.Sin(t * 2.2f + 1f)) + juntas * 15f - cintura * 14f + pelo * 62f, x) * bajarBrazoDer, tronco);
            Codo(antebrazoIzq, bajarBrazoIzq, rectoIzq, Quaternion.AngleAxis(izq * (hb * 4f + regazo * 16f + juntas * 40f + reloj * 48f), y) * Quaternion.AngleAxis(codo + 5f * Mathf.Max(0f, vaIzq) * w + susto * 95f + g * 8f + hb * (26f + 12f * Mathf.Sin(t * 3.4f)) + juntas * 50f + reloj * 80f, x), brazoIzq);
            Codo(antebrazoDer, bajarBrazoDer, rectoDer, Quaternion.AngleAxis(-der * cintura * 92f, z) * Quaternion.AngleAxis(der * (ha * 8f + regazo * 16f + juntas * 40f), y) *
                Quaternion.AngleAxis(Mathf.Lerp(codo, 58f, hace) + 5f * Mathf.Max(0f, vaDer) * w + susto * 95f + g * 6f + ha * (44f + 18f * Mathf.Sin(t * 2.9f + 2f)) + juntas * 50f + cintura * 12f, x), brazoDer);
            if (a > 0.01f || pelo > 0.01f)                       // el antebrazo apunta a la nariz (o al pelo), esté como esté la cabeza
            {
                var punto = a > 0.01f ? cabeza.position + transform.up * 0.055f - transform.forward * 0.13f : cabeza.position + transform.up * 0.13f + transform.right * (der * 0.10f) - transform.forward * 0.02f;
                var hacia = Quaternion.FromToRotation(manoDer.position - antebrazoDer.position, punto - antebrazoDer.position);
                antebrazoDer.rotation = Quaternion.Slerp(Quaternion.identity, hacia, Mathf.Max(a, pelo)) * antebrazoDer.rotation;
            }

            Pierna(musloIzq, pantorrillaIzq, pieIzq, juntaIzq, puntaIzq, fase, w, g, Mathf.Max(0f, -carga), e.levanta);
            Pierna(musloDer, pantorrillaDer, pieDer, juntaDer, puntaDer, fase + Mathf.PI, w, g, Mathf.Max(0f, carga), e.levanta);
            if (g > 0.99f) return;
            // la cadera sigue su propia curva; lo que falte para tocar el piso (cada modelo es distinto) se corrige despacio, sin saltos
            float curva = (Marcha.Cadera(fase, apertura * w, corre) - 1f) * pierna * w;
            cadera.position += Vector3.up * curva;
            float sobra = Mathf.Min(Suela(pieIzq, fase, w, e.levanta), Suela(pieDer, fase + Mathf.PI, w, e.levanta)) - transform.position.y - tobillo;
            ajuste = Mathf.Lerp(ajuste, Mathf.Clamp(-sobra, -0.08f, 0.08f), t > 0f && Application.isPlaying ? 1f - Mathf.Exp(-Time.deltaTime * 3f) : 1f);
            cadera.position += Vector3.up * (ajuste * (1f - g));
        }

        /// El codo dobla hacia el frente con el brazo ya abajo (el modelo viene con los brazos abiertos: si no, doblaba hacia afuera).
        void Codo(Transform antebrazo, Quaternion bajar, Quaternion recto, Quaternion giro, Transform brazo) => Poner(antebrazo, Quaternion.Inverse(bajar) * giro * recto * bajar, brazo);

        /// floja = la pierna que no carga el peso cuando está parada: se dobla tantito.
        void Pierna(Transform muslo, Transform pantorrilla, Transform pie, Quaternion junta, Quaternion punta, float f, float w, float g, float floja, float levanta)
        {
            var x = Vector3.right;
            var (m, r, p) = Marcha.Pierna(f, apertura * w, corre, levanta);
            m -= rodillaDeFabrica * 0.5f; r -= rodillaDeFabrica;        // el modelo ya la trae un poco doblada
            Poner(muslo, Quaternion.AngleAxis(m * w + floja * 7f + g * 30f, x) * Quaternion.Slerp(junta, Quaternion.identity, g));
            Poner(pantorrilla, Quaternion.AngleAxis(-r * w - floja * 13f - g * 52f, x), muslo);
            Poner(pie, Quaternion.AngleAxis(p * w, x) * punta);          // la suela va respecto al piso, no a la pierna
        }

        /// Altura a la que quedaría el tobillo si apoyara la punta.
        float Suela(Transform pie, float f, float w, float levanta) =>
            pie.position.y - Mathf.Sin(Mathf.Max(0f, -Marcha.Pie(f, apertura * w, corre, levanta).suela * w) * Mathf.Deg2Rad) * 0.17f * pierna;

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

        /// Se encontró una de las maldades del manual.
        public void Sorprenderse(Vector3 donde, string frase, float asco = 1f)
        {
            SoltarMano();
            Voltear(donde, 4.5f);
            this.asco = asco;
            sorprendida = true;
            CancelInvoke(nameof(YaPaso));
            Invoke(nameof(YaPaso), 4f);
            Decir(frase);
        }

        /// ¿Puede soltar lo que hace y voltearse? Si va caminando o regañando, solo le da la arcada.
        protected virtual bool SePuedeVoltear => rutina == null && !Actuando;

        /// Le ganó el asco: se voltea a donde no la vean, se tapa la boca y se agacha. No se ve salir nada; se oye, y luego está el charco.
        public void Vomitar()
        {
            SoltarMano();
            if (!SePuedeVoltear) { asco = 1f; sorprendida = true; CancelInvoke(nameof(YaPaso)); Invoke(nameof(YaPaso), 2.6f); Sonar(0.6f); if (Tiene("arcada")) Decir($"{Raiz}-arcada"); return; }
            if (rutina != null) StopCoroutine(rutina);
            rutina = StartCoroutine(Vomitando());
        }

        void Sonar(float volumen) { if (SeOye) AudioSource.PlayClipAtPoint(Sonidos.Vomito(), transform.position + Vector3.up * 1.3f, volumen); }

        IEnumerator Vomitando()
        {
            caminando = false;
            var antes = transform.rotation;
            var lejos = jugador != null ? transform.position - jugador.position : -transform.forward;
            lejos.y = 0f;
            asco = 1f;
            Sonar(1f);
            yield return Encarar(transform.position + lejos.normalized * 2f);
            agachada = 0.55f;
            yield return new WaitForSeconds(1.1f);
            Vomitada.Crear(transform.position + lejos.normalized * 0.55f);
            yield return new WaitForSeconds(1.0f);
            agachada = 0f;
            if (Tiene("vomito")) Decir($"{Raiz}-vomito");
            asco = 0.4f;
            for (float t = 0; t < 0.8f; t += Time.deltaTime) { transform.rotation = Quaternion.RotateTowards(transform.rotation, antes, 240f * Time.deltaTime); yield return null; }
            asco = 0f;
            rutina = null;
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
            Nauseas.I?.Quiza(this, e.Queja == Motivo.Cafe ? EstadoPapel.Popo : EstadoPapel.Pipi, loProbo: false);
        }

        protected IEnumerator IrPorElPatio(Vector3 meta, float velocidad)
        {
            List<Vector3> camino = null;
            yield return Rutas.BuscarPorPartes(transform.position, meta, Rutas.HayLugar, c => camino = c);
            camino.Add(meta);
            yield return Caminar(camino, velocidad);
        }

        bool sorprendida;
        void YaPaso() { if (!Ocupada || sorprendida) asco = 0f; sorprendida = false; }
        protected abstract string SituacionPedo { get; }

        // ------------------------------------------------------------ diálogo

        /// Solo se oye (y se lee) si la maestra está cerca de donde pasa.
        public const float AlcanceVoz = 10f;
        static readonly System.Random azarFrases = new();
        AudioSource voz;

        /// Hasta dónde se le oye. En la nave de la alberca hay que hablar más fuerte.
        public virtual float Alcance => AlcanceVoz;
        public bool SeOye => jugador == null || Vector3.Distance(jugador.position, transform.position) <= Alcance;

        /// ¿Tiene algo que decir de eso?
        public bool Tiene(string que) => Frases.Por.ContainsKey($"{Raiz}-{que}");
        public void Comentar(string que, Vector3 donde) { Voltear(donde, 3f); Decir($"{Raiz}-{que}"); }

        /// Dice la siguiente frase de esa situación. Devuelve cuánto dura la grabación (0 si todavía no hay).
        public float Decir(string situacion, AudioClip siNoHay = null)
        {
            var (id, texto) = Frases.Siguiente(situacion, azarFrases);
            var clip = System.Array.Find(voces, v => v != null && v.name == Voz(id));
            bool grabada = clip != null;
            if (clip == null) clip = siNoHay;
            Debug.Log($"[NBP] {Nombre} [{id}{(grabada ? " · voz" : "")}{(SeOye ? "" : " · lejos")}]: {texto}");
            if (clip != null) Hablar(clip);
            hablaHasta = Time.time + (grabada ? clip.length : Mathf.Clamp(texto.Length * 0.06f, 1.4f, 5f));      // mueve las manos mientras lo dice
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
                voz.maxDistance = Alcance;
                voz.playOnAwake = false;
            }
            voz.Stop();                                         // una frase a la vez
            voz.clip = clip;
            voz.Play();
        }
    }
}
