using UnityEngine;

namespace Nbp
{
    /// <summary>Llave de agua que se abre y se cierra: lavabos de los baños y regaderas de la alberca.</summary>
    public class Lavabo : Interactuable
    {
        public Transform salida;
        public Material materialAgua;
        public string nombre = "la llave";
        [Tooltip("Largo del chorro en metros")]
        public float largoChorro = 0.22f;
        public float grosorChorro = 0.025f;

        [Tooltip("No sirve: al abrirlo solo rechina y no sale agua")]
        public bool descompuesto;

        public bool Abierto { get; private set; }

        GameObject chorro;
        AudioSource sonido;

        void Start()
        {
            chorro = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            Destroy(chorro.GetComponent<Collider>());
            chorro.name = "chorro";
            chorro.transform.SetParent(transform, true);
            chorro.transform.position = salida.position + Vector3.down * largoChorro / 2f;
            chorro.transform.localScale = new Vector3(grosorChorro, largoChorro / 2f, grosorChorro);
            var r = chorro.GetComponent<Renderer>();
            r.sharedMaterial = materialAgua;
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            chorro.SetActive(false);

            sonido = gameObject.AddComponent<AudioSource>();
            sonido.clip = Sonidos.Agua();
            sonido.loop = true;
            sonido.spatialBlend = 1f;
            sonido.rolloffMode = AudioRolloffMode.Linear;
            sonido.maxDistance = 10f;
            sonido.volume = 0.35f;
        }

        public override string Accion => Abierto ? $"Cerrar {nombre}" : $"Abrir {nombre}";

        public override Gesto Gesto => Gesto.Girar;

        public override void Usar(Manos manos)
        {
            if (descompuesto)
            {
                sonido.PlayOneShot(Sonidos.Puerta(), 0.6f);
                Hud.I?.Aviso("No sale ni una gota. Está descompuesta.");
                Debug.Log($"[NBP] mueble: {name} descompuesto");
                return;
            }
            Abierto = !Abierto;
            chorro.SetActive(Abierto);
            if (Abierto) sonido.Play(); else sonido.Stop();
            Debug.Log($"[NBP] mueble: {name} {(Abierto ? "abierto" : "cerrado")}");
        }
    }
}
