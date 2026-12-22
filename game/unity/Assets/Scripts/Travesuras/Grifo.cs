using UnityEngine;
using UnityEngine.SceneManagement;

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
        public Material materialAgua, materialChorro;
        public float intervaloReporte = 6f;

        public bool Abierto { get; private set; }
        public Charco Charco { get; private set; }

        Chorro chorro;
        System.Func<EventoTravesura?> fuente;
        AudioSource sonido;
        float reloj;

        void Awake() => I = this;

        void Start()
        {
            chorro = Chorro.Crear(transform, salidaAgua.position, 0.20f, 0.010f, false, materialChorro != null ? materialChorro : materialAgua, null);

            Charco = Charco.Crear(puntoCharco.position, materialAgua);
            // lo creado al vuelo va a la escena de la biblioteca, para que se vaya con ella al descargarse
            SceneManager.MoveGameObjectToScene(Charco.gameObject, gameObject.scene);

            sonido = gameObject.AddComponent<AudioSource>();
            sonido.clip = Sonidos.Agua();
            sonido.loop = true;
            sonido.spatialBlend = 1f;
            sonido.rolloffMode = AudioRolloffMode.Linear;
            sonido.maxDistance = 16f;
            sonido.volume = 0.7f;

            fuente = () => Abierto ? Evento() : null;
            GestorTravesuras.I.RegistrarEnCurso(fuente);
        }

        void OnDestroy()
        {
            Abierto = false;
            if (GestorTravesuras.I != null) GestorTravesuras.I.QuitarEnCurso(fuente);
        }

        public override string Accion => Abierto ? "Cerrar el grifo" : "Abrir el grifo";

        public override Gesto Gesto => Gesto.Girar;
        public override string Accion2 => Abierto && ManosSucias.Hay && !ManosSucias.I.LavandoSe ? "Lavarte las manos" : null;
        public override Gesto Gesto2 => Gesto.Frotar;
        public override void Usar2(Manos manos) => ManosSucias.I.Lavar();

        public override void Usar(Manos manos)
        {
            if (Abierto) Cerrar();
            else if (!CuartoDeMaquinas.HayAgua(transform.position)) Hud.I?.Aviso($"Solo sale aire: {CuartoDeMaquinas.PorQueNoHay(transform.position)}.");
            else Abrir();
        }

        void Abrir()
        {
            Abierto = true;
            chorro.Abrir(true);
            sonido.Play();
            reloj = 0;
            Hud.I.Aviso("¡El agua se está desbordando!");
            GestorTravesuras.I.Reportar(Evento());
        }

        public void Cerrar()
        {
            Abierto = false;
            chorro.Abrir(false);
            sonido.Stop();
        }

        EventoTravesura Evento() => new EventoTravesura
        {
            tipo = TipoTravesura.Agua, nombre = "agua en el baño", posicion = salidaAgua.position, ruido = 0.6f, visibilidad = 0.9f,
        };

        void Update()
        {
            if (!Abierto) return;
            CuartoDeMaquinas.Gastar(transform.position, Tinacos.Llave * Time.deltaTime);
            if (!CuartoDeMaquinas.HayAgua(transform.position)) { Cerrar(); return; }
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
