using System.Collections;
using UnityEngine;
using UnityEngine.UI;

namespace Nbp
{
    /// <summary>
    /// Rosi, la bibliotecaria. Atiende el mostrador, sigue a la maestra con la mirada, da rondas al azar
    /// y, si oye o ve una travesura, va a revisar. Solo hay consecuencia si se da cuenta.
    /// </summary>
    [RequireComponent(typeof(Testigo))]
    public class Rosi : MonoBehaviour
    {
        public static Rosi I { get; private set; }

        [Tooltip("Del mostrador al baño, en orden")]
        public Transform[] ruta;
        public Transform jugador;
        public float velocidadCaminar = 1.4f;
        public float velocidadPrisa = 2.3f;
        public Vector2 rondaCadaSegundos = new Vector2(50f, 95f);

        Transform cabeza, brazoIzq, brazoDer, piernaIzq, piernaDer;
        Quaternion cabezaBase;
        Testigo testigo;
        Coroutine rutina;
        float proximaRonda, fase;
        bool caminando;
        Text globo;
        Canvas globoCanvas;
        float globoHasta;
        readonly System.Random azar = new System.Random(System.Environment.TickCount + 7);

        public bool Ocupada => rutina != null;

        void Awake()
        {
            I = this;
            testigo = GetComponent<Testigo>();
            cabeza = Buscar("head");
            brazoIzq = Buscar("arm_L");
            brazoDer = Buscar("arm_R");
            piernaIzq = Buscar("leg_-1");
            piernaDer = Buscar("leg_1");
            cabezaBase = cabeza.localRotation;
            testigo.ojos = cabeza;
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

        Transform Buscar(string n)
        {
            foreach (var t in GetComponentsInChildren<Transform>(true)) if (t.name == n) return t;
            return null;
        }

        float Aleatorio(float a, float b) => a + (float)azar.NextDouble() * (b - a);

        void Update()
        {
            if (!Ocupada && Time.time > proximaRonda) rutina = StartCoroutine(Ronda());
            Animar();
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
            Consecuencias.Imponer("Limpia el charco del baño (Rosi te vio)");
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
            // de regreso en el mostrador, vuelve a mirar hacia la maestra
            if (!ida) transform.rotation = Quaternion.LookRotation(Vector3.forward);
        }

        IEnumerator MirarAlrededor(float segundos)
        {
            float t = 0;
            while (t < segundos)
            {
                t += Time.deltaTime;
                cabeza.localRotation = cabezaBase * Quaternion.Euler(0, Mathf.Sin(t * 2.2f) * 55f, 0);
                yield return null;
            }
        }

        // ------------------------------------------------------------ animación procedural

        void Animar()
        {
            float t = Time.time;
            fase += Time.deltaTime * (caminando ? 7f : 0f);
            float paso = caminando ? Mathf.Sin(fase) : 0f;
            var k = 1f - Mathf.Exp(-Time.deltaTime * 10f);
            Girar(piernaIzq, paso * 30f, k);
            Girar(piernaDer, -paso * 30f, k);
            Girar(brazoIzq, caminando ? -paso * 25f : Mathf.Sin(t * 8f) * 3f - 25f, k);   // en el mostrador «escribe»
            Girar(brazoDer, caminando ? paso * 25f : 0f, k);

            // si no está caminando, sigue a la maestra con la mirada
            if (!caminando && !Ocupada && jugador != null)
            {
                var local = transform.InverseTransformPoint(jugador.position);
                float yaw = Mathf.Atan2(-local.x, -local.z) * Mathf.Rad2Deg;
                if (local.magnitude < 9f)
                    cabeza.localRotation = Quaternion.Slerp(cabeza.localRotation, cabezaBase * Quaternion.Euler(0, Mathf.Clamp(yaw, -70, 70), 0), k);
            }
        }

        static void Girar(Transform t, float grados, float k)
        {
            if (t == null) return;
            t.localRotation = Quaternion.Slerp(t.localRotation, Quaternion.Euler(grados, 0, 0), k);
        }

        // ------------------------------------------------------------ globo de diálogo

        public void Decir(string texto, float segundos = 0)
        {
            globo.text = texto;
            globoHasta = Time.time + (segundos > 0 ? segundos : Mathf.Max(4f, texto.Length * 0.07f));
            Debug.Log($"[NBP] Rosi: {texto}");
        }

        void CrearGlobo()
        {
            var go = new GameObject("Globo", typeof(Canvas), typeof(CanvasScaler));
            go.transform.SetParent(transform, false);
            go.transform.localPosition = new Vector3(0, 2.75f, 0);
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
