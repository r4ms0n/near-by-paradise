using UnityEngine;

namespace Nbp
{
    /// <summary>Llave de agua que se abre y se cierra: lavabos de los baños y regaderas de la alberca.</summary>
    public class Lavabo : Interactuable
    {
        public Transform salida;
        public Material materialAgua, materialMojado;
        public string nombre = "la llave";
        [Tooltip("Largo del chorro en metros")]
        public float largoChorro = 0.22f;
        public float grosorChorro = 0.025f;

        [Tooltip("No sirve: al abrirlo solo rechina y no sale agua")]
        public bool descompuesto;

        [Tooltip("Al abrirla, quien esté abajo se enjuaga")]
        public bool regadera;

        public bool Abierto { get; private set; }

        Chorro chorro;
        AudioSource sonido;

        void Start()
        {
            chorro = Chorro.Crear(transform, salida.position, largoChorro, grosorChorro / 2f, regadera, materialAgua, materialMojado);

            sonido = gameObject.AddComponent<AudioSource>();
            sonido.clip = regadera ? Sonidos.Regadera() : Sonidos.Agua();
            sonido.loop = true;
            sonido.spatialBlend = 1f;
            sonido.rolloffMode = AudioRolloffMode.Linear;
            sonido.maxDistance = 10f;
            sonido.volume = 0.35f;
        }

        public override string Accion => Abierto ? $"Cerrar {nombre}" : $"Abrir {nombre}";

        public override Gesto Gesto => Gesto.Girar;

        // con el agua abierta, se lava las manos
        public override string Accion2 => Abierto && !regadera && ManosSucias.Hay && !ManosSucias.I.LavandoSe ? "Lavarte las manos" : null;
        public override Gesto Gesto2 => Gesto.Frotar;
        public override void Usar2(Manos manos) => ManosSucias.I.Lavar();

        void Poner(bool abierto)
        {
            Abierto = abierto;
            chorro.Abrir(abierto);
            if (abierto) sonido.Play(); else sonido.Stop();
        }

        /// Abierta gasta el tinaco; si se vacía, deja de salir.
        void Update()
        {
            if (!Abierto) return;
            CuartoDeMaquinas.Gastar(transform.position, (regadera ? Tinacos.Regadera : Tinacos.Llave) * Time.deltaTime);
            if (!CuartoDeMaquinas.HayAgua(transform.position)) Poner(false);
        }

        public override void Usar(Manos manos)
        {
            if (descompuesto)
            {
                sonido.PlayOneShot(Sonidos.Puerta(), 0.6f);
                Hud.I?.Aviso("No sale ni una gota. Está descompuesta.");
                Debug.Log($"[NBP] mueble: {name} descompuesto");
                return;
            }
            if (!Abierto && !CuartoDeMaquinas.HayAgua(transform.position))
            {
                sonido.PlayOneShot(Sonidos.Puerta(), 0.4f);
                Hud.I?.Aviso($"Solo sale aire: {CuartoDeMaquinas.PorQueNoHay(transform.position)}.");
                Debug.Log($"[NBP] mueble: {name} sin agua");
                return;
            }
            Poner(!Abierto);
            if (Abierto && regadera) Cuerpo.I?.Enjuagar();
            Debug.Log($"[NBP] mueble: {name} {(Abierto ? "abierto" : "cerrado")}");
        }
    }
}
