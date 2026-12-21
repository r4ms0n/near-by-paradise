using UnityEngine;

namespace Nbp
{
    /// <summary>
    /// Primera travesura: abrir el grifo del baño y dejar que el agua se desborde.
    /// Hace ruido (se puede oír) y se reporta al abrir y cada pocos segundos mientras sigue abierto.
    /// </summary>
    public class Grifo : Interactuable
    {
        public static Grifo I { get; private set; }

        public Transform salidaAgua;
        public Transform puntoCharco;
        public Material materialAgua;
        public float intervaloReporte = 6f;

        public bool Abierto { get; private set; }
        public Charco Charco { get; private set; }

        GameObject chorro;
        AudioSource sonido;
        float reloj;

        void Awake() => I = this;

        void Start()
        {
            chorro = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            Destroy(chorro.GetComponent<Collider>());
            chorro.name = "chorro";
            chorro.transform.position = salidaAgua.position + Vector3.down * 0.07f;
            chorro.transform.localScale = new Vector3(0.025f, 0.07f, 0.025f);
            chorro.GetComponent<Renderer>().sharedMaterial = materialAgua;
            chorro.SetActive(false);

            Charco = Charco.Crear(puntoCharco.position, materialAgua);

            sonido = gameObject.AddComponent<AudioSource>();
            sonido.clip = Sonidos.Agua();
            sonido.loop = true;
            sonido.spatialBlend = 1f;
            sonido.rolloffMode = AudioRolloffMode.Linear;
            sonido.maxDistance = 16f;
            sonido.volume = 0.7f;

            GestorTravesuras.I.RegistrarEnCurso(() => Abierto ? Evento() : null);
        }

        public override string Accion => Abierto ? "Cerrar el grifo" : "Abrir el grifo";

        public override void Usar(Manos manos)
        {
            if (Abierto) Cerrar();
            else Abrir();
        }

        void Abrir()
        {
            Abierto = true;
            chorro.SetActive(true);
            sonido.Play();
            reloj = 0;
            Hud.I.Aviso("¡El agua se está desbordando!");
            GestorTravesuras.I.Reportar(Evento());
        }

        public void Cerrar()
        {
            Abierto = false;
            chorro.SetActive(false);
            sonido.Stop();
        }

        EventoTravesura Evento() => new EventoTravesura
        {
            nombre = "agua en el baño", posicion = salidaAgua.position, ruido = 0.6f, visibilidad = 0.9f,
        };

        void Update()
        {
            if (!Abierto) return;
            Charco.Crecer(Time.deltaTime * 0.045f);
            reloj += Time.deltaTime;
            if (reloj >= intervaloReporte)
            {
                reloj = 0;
                GestorTravesuras.I.Reportar(Evento());
            }
        }
    }
}
