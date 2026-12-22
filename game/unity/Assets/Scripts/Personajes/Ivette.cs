using System.Collections;
using UnityEngine;
using UnityEngine.UI;

namespace Nbp
{
    /// <summary>
    /// Ivette, la cuidadora de la biblioteca (nombre real, usado con su consentimiento). Atiende el mostrador, sigue a la maestra con la mirada, da rondas al azar
    /// y, si oye o ve una travesura, va a revisar. Solo hay consecuencia si se da cuenta.
    /// </summary>
    [RequireComponent(typeof(Testigo))]
    public class Ivette : MonoBehaviour
    {
        public static Ivette I { get; private set; }

        [Tooltip("Del mostrador al baño, en orden")]
        public Transform[] ruta;
        public Transform jugador;
        public float velocidadCaminar = 1.4f;
        public float velocidadPrisa = 2.3f;
        public Vector2 rondaCadaSegundos = new Vector2(50f, 95f);

        // esqueleto «game_engine» de MPFB2 (mientras llegan las animaciones de Mixamo, se anima por código)
        Transform cabeza, brazoIzq, brazoDer, antebrazoIzq, antebrazoDer, musloIzq, musloDer, pantorrillaIzq, pantorrillaDer;
        readonly System.Collections.Generic.Dictionary<Transform, Quaternion> reposo = new();
        Quaternion bajarBrazoIzq, bajarBrazoDer;
        float giroCabeza;
        Testigo testigo;
        Coroutine rutina;
        float proximaRonda, fase;
        bool caminando;
        Text globo;
        Canvas globoCanvas;
        float globoHasta;
        readonly System.Random azar = new System.Random(System.Environment.TickCount + 7);

        public bool Ocupada => rutina != null;

        /// Empieza una ronda ya (pruebas automáticas).
        public void IniciarRonda()
        {
            if (!Ocupada) rutina = StartCoroutine(Ronda());
        }

        void Awake()
        {
            I = this;
            testigo = GetComponent<Testigo>();
            cabeza = Buscar("head");
            brazoIzq = Buscar("upperarm_l"); brazoDer = Buscar("upperarm_r");
            antebrazoIzq = Buscar("lowerarm_l"); antebrazoDer = Buscar("lowerarm_r");
            musloIzq = Buscar("thigh_l"); musloDer = Buscar("thigh_r");
            pantorrillaIzq = Buscar("calf_l"); pantorrillaDer = Buscar("calf_r");
            foreach (var h in new[] { cabeza, brazoIzq, brazoDer, antebrazoIzq, antebrazoDer, musloIzq, musloDer, pantorrillaIzq, pantorrillaDer })
                reposo[h] = Quaternion.Inverse(transform.rotation) * h.rotation;   // relativo al cuerpo
            // el modelo viene en pose «A»: se calcula el giro que baja cada brazo junto al cuerpo
            bajarBrazoIzq = Bajar(brazoIzq, antebrazoIzq);
            bajarBrazoDer = Bajar(brazoDer, antebrazoDer);
            // ojos: un punto a la altura de los ojos que mira al frente del personaje (su -z local)
            var ojos = new GameObject("Ojos").transform;
            ojos.SetParent(cabeza, false);
            ojos.SetPositionAndRotation(cabeza.position + transform.up * 0.09f, transform.rotation);
            testigo.ojos = ojos;
            testigo.AlDetectar = AlDetectar;
            CrearGlobo();
        }

        void Start()
        {
            // la biblioteca es una zona que se carga aparte: la maestra vive en la escena principal
            if (jugador == null && ControladorPrimeraPersona.I != null) jugador = ControladorPrimeraPersona.I.transform;
            proximaRonda = Time.time + Aleatorio(rondaCadaSegundos.x, rondaCadaSegundos.y);
            Decir("¡Hola, maestra Ana! Bienvenida a la biblioteca.");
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

        float Aleatorio(float a, float b) => a + (float)azar.NextDouble() * (b - a);

        void Update()
        {
            if (!Ocupada && Time.time > proximaRonda) rutina = StartCoroutine(Ronda());
            if (globoCanvas != null)
            {
                globoCanvas.enabled = Time.time < globoHasta;
                if (Camera.main) globoCanvas.transform.rotation = Camera.main.transform.rotation;
            }
        }

        // ------------------------------------------------------------ comportamiento

        void AlDetectar(Deteccion d, EventoTravesura e)
        {
            if (d == Deteccion.Visto) Atrapar($"¡Maestra Ana! Vi lo del {e.nombre}.");
            else if (!Ocupada) rutina = StartCoroutine(Investigar(e));
        }

        IEnumerator Ronda()
        {
            yield return Caminar(ida: true, velocidadCaminar);
            yield return MirarAlrededor(2.5f);
            yield return Caminar(ida: false, velocidadCaminar);
            Terminar();
        }

        IEnumerator Investigar(EventoTravesura e)
        {
            Decir("¿Y ese ruido? Voy a ver…");
            yield return new WaitForSeconds(1.2f);
            yield return Caminar(ida: true, velocidadPrisa);
            yield return MirarAlrededor(1.2f);

            var grifo = Grifo.I;
            bool maestraAhi = jugador != null && Vector3.Distance(jugador.position, transform.position) < 4.5f && testigo.Ve(jugador.position + Vector3.up * 1.2f);
            if (maestraAhi && (grifo.Abierto || grifo.Charco.Existe))
            {
                Atrapar("¡Maestra Ana! ¿Usted dejó el agua así?");
            }
            else if (grifo.Charco.Existe && Huellas.I != null && Huellas.I.Recientes && azar.NextDouble() < 0.5)
            {
                Atrapar("Mmm… estas huellas mojadas llevan hasta usted, maestra.");
            }
            else if (grifo.Abierto || grifo.Charco.Existe)
            {
                Decir("¿Quién habrá dejado el agua así? Ni modo, lo arreglo yo…");
            }
            else Decir("Mmm, nada por aquí.");

            if (grifo.Abierto) { yield return new WaitForSeconds(1f); grifo.Cerrar(); }
            yield return new WaitForSeconds(2f);
            yield return Caminar(ida: false, velocidadCaminar);
            Terminar();
        }

        void Atrapar(string frase)
        {
            Decir(frase + " Le toca limpiar el charco del baño.");
            Consecuencias.Imponer("Limpia el charco del baño (Ivette te vio)");
            if (Grifo.I != null && Grifo.I.Abierto && Vector3.Distance(transform.position, Grifo.I.transform.position) < 5f) Grifo.I.Cerrar();
        }

        void Terminar()
        {
            rutina = null;
            proximaRonda = Time.time + Aleatorio(rondaCadaSegundos.x, rondaCadaSegundos.y);
        }

        IEnumerator Caminar(bool ida, float velocidad)
        {
            caminando = true;
            float revisar = 0;
            int n = ruta.Length;
            for (int k = 1; k < n; k++)
            {
                var destino = ruta[ida ? k : n - 1 - k].position;
                destino.y = transform.position.y;
                while (Vector3.Distance(transform.position, destino) > 0.05f)
                {
                    var dir = destino - transform.position;
                    transform.position = Vector3.MoveTowards(transform.position, destino, velocidad * Time.deltaTime);
                    // el modelo mira hacia su -z local
                    var objetivo = Quaternion.LookRotation(-dir.normalized);
                    transform.rotation = Quaternion.RotateTowards(transform.rotation, objetivo, 360f * Time.deltaTime);

                    // si hay una puerta cerrada enfrente, se detiene, la abre y espera a que gire
                    var puerta = PuertaEnfrente(dir);
                    if (puerta != null && !puerta.Abierta)
                    {
                        caminando = false;
                        puerta.Abrir();
                        Debug.Log($"[NBP] Ivette abre {puerta.name}");
                        if (!abiertasPorElla.Contains(puerta)) abiertasPorElla.Add(puerta);
                        float limite = Time.time + 2f;
                        while (!puerta.TerminoDeAbrir && Time.time < limite) yield return null;
                        caminando = true;
                    }
                    CerrarLasQueDejoAtras();

                    // mientras camina, si ve una travesura en curso, la descubre
                    revisar += Time.deltaTime;
                    if (revisar > 1f)
                    {
                        revisar = 0;
                        if (GestorTravesuras.I.Revisar(testigo, out var ev) == Deteccion.Visto)
                            Atrapar($"¡Ajá! Vi lo del {ev.nombre}.");
                    }
                    yield return null;
                }
            }
            caminando = false;
            CerrarLasQueDejoAtras(forzar: !ida);
            // de regreso en el mostrador, vuelve a mirar hacia la maestra
            if (!ida) transform.rotation = Quaternion.LookRotation(Vector3.forward);
        }

        readonly System.Collections.Generic.List<Puerta> abiertasPorElla = new();
        readonly RaycastHit[] golpes = new RaycastHit[8];

        Puerta PuertaEnfrente(Vector3 dir)
        {
            dir.y = 0;
            if (dir.sqrMagnitude < 1e-4f) return null;
            int n = Physics.RaycastNonAlloc(transform.position + Vector3.up * 1.1f, dir.normalized, golpes, 1.2f, ~0, QueryTriggerInteraction.Ignore);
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
                Debug.Log($"[NBP] Ivette cierra {p.name}");
                abiertasPorElla.RemoveAt(i);
            }
        }

        IEnumerator MirarAlrededor(float segundos)
        {
            float t = 0;
            while (t < segundos)
            {
                t += Time.deltaTime;
                giroCabeza = Mathf.Sin(t * 2.2f) * 55f;
                yield return null;
            }
        }

        // ------------------------------------------------------------ animación procedural

        // Después de todo lo demás del cuadro, para que nada pise la pose.
        void LateUpdate()
        {
            float t = Time.time;
            fase += Time.deltaTime * (caminando ? 6.5f : 0f);
            float paso = caminando ? Mathf.Sin(fase) : 0f;
            float k = 1f - Mathf.Exp(-Time.deltaTime * 10f);

            // la cabeza sigue a la maestra si está cerca y no está ocupada
            if (!caminando && !Ocupada && jugador != null)
            {
                var local = transform.InverseTransformPoint(jugador.position);
                float yaw = Mathf.Atan2(-local.x, -local.z) * Mathf.Rad2Deg;
                giroCabeza = Mathf.Lerp(giroCabeza, local.magnitude < 9f ? Mathf.Clamp(yaw, -70f, 70f) : 0f, k);
            }
            else if (!Ocupada) giroCabeza = Mathf.Lerp(giroCabeza, 0f, k);

            Poner(cabeza, Quaternion.AngleAxis(giroCabeza, Vector3.up));
            // brazos abajo; al caminar se balancean y en el mostrador la derecha «escribe»
            float escribir = caminando ? 0f : -28f + Mathf.Sin(t * 8f) * 3f;
            Poner(brazoIzq, Quaternion.AngleAxis(-paso * 22f, Vector3.right) * bajarBrazoIzq);
            Poner(brazoDer, Quaternion.AngleAxis(paso * 22f + escribir, Vector3.right) * bajarBrazoDer);
            Poner(antebrazoIzq, Quaternion.AngleAxis(caminando ? -10f : -6f, Vector3.right), padre: brazoIzq);
            Poner(antebrazoDer, Quaternion.AngleAxis(caminando ? -10f : -35f, Vector3.right), padre: brazoDer);
            // piernas: zancada y rodilla
            Poner(musloIzq, Quaternion.AngleAxis(paso * 26f, Vector3.right));
            Poner(musloDer, Quaternion.AngleAxis(-paso * 26f, Vector3.right));
            Poner(pantorrillaIzq, Quaternion.AngleAxis(-Mathf.Max(0, -paso) * 35f, Vector3.right), padre: musloIzq);
            Poner(pantorrillaDer, Quaternion.AngleAxis(-Mathf.Max(0, paso) * 35f, Vector3.right), padre: musloDer);
        }

        /// Gira un hueso desde su pose de reposo. El giro va en ejes del cuerpo (x = derecha, y = arriba).
        /// Si se da el padre, el giro del padre se arrastra (los antebrazos siguen a los brazos).
        void Poner(Transform hueso, Quaternion giro, Transform padre = null)
        {
            if (hueso == null) return;
            var cuerpo = transform.rotation;
            var arrastre = padre != null ? padre.rotation * Quaternion.Inverse(cuerpo * reposo[padre]) : Quaternion.identity;
            // primero se arrastra con el padre y luego se dobla en ejes del cuerpo (el codo y la rodilla doblan hacia el frente)
            hueso.rotation = cuerpo * giro * Quaternion.Inverse(cuerpo) * arrastre * cuerpo * reposo[hueso];
        }

        // ------------------------------------------------------------ globo de diálogo

        public void Decir(string texto, float segundos = 0)
        {
            globo.text = texto;
            globoHasta = Time.time + (segundos > 0 ? segundos : Mathf.Max(4f, texto.Length * 0.07f));
            Debug.Log($"[NBP] Ivette: {texto}");
        }

        void CrearGlobo()
        {
            var go = new GameObject("Globo", typeof(Canvas), typeof(CanvasScaler));
            go.transform.SetParent(transform, false);
            go.transform.localPosition = new Vector3(0, 2.15f, 0);
            globoCanvas = go.GetComponent<Canvas>();
            globoCanvas.renderMode = RenderMode.WorldSpace;
            var rt = (RectTransform)go.transform;
            rt.sizeDelta = new Vector2(560, 200);
            rt.localScale = Vector3.one * 0.0042f;

            var fondo = new GameObject("Fondo", typeof(Image)).GetComponent<Image>();
            fondo.transform.SetParent(go.transform, false);
            fondo.sprite = Graficos.Redondeado();
            fondo.type = Image.Type.Sliced;
            fondo.color = new Color(1, 1, 1, 0.96f);
            Graficos.Llenar(fondo.rectTransform);

            globo = new GameObject("Texto", typeof(Text)).GetComponent<Text>();
            globo.transform.SetParent(go.transform, false);
            globo.font = Graficos.Fuente;
            globo.fontSize = 34;
            globo.color = Graficos.Tinta;
            globo.alignment = TextAnchor.MiddleCenter;
            Graficos.Llenar(globo.rectTransform, 24);
            globoCanvas.enabled = false;
        }
    }
}
