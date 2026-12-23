using UnityEngine;

namespace Nbp
{
    /// <summary>Puerta con bisagra (el pivote viene de Blender): se abre y se cierra con animación y sonido.</summary>
    public class Puerta : Interactuable
    {
        public string nombre = "la puerta";
        [Tooltip("Grados al abrir; el signo decide hacia qué lado")]
        public float anguloAbierta = 100f;
        public float velocidad = 170f;
        [Tooltip("Alguien la dejó abierta")]
        public bool empiezaAbierta;

        public bool Abierta { get; private set; }
        public float Angulo => angulo;
        float angulo;
        Quaternion inicial;
        AudioSource sonido;

        void Awake()
        {
            inicial = transform.localRotation;
            if (!empiezaAbierta) return;
            Abierta = true;
            angulo = anguloAbierta;
            transform.localRotation = inicial * Quaternion.Euler(0, angulo, 0);
        }

        public override string Accion => Abierta ? $"Cerrar {nombre}" : $"Abrir {nombre}";

        public override Gesto Gesto => Gesto.AbrirPuerta;

        /// De noche las principales tienen llave por fuera; adentro del edificio siempre abren.
        bool ConLlave => !Abierta && Cierre.LlaveAhora && Cierre.Principal(name) && GestorZonas.I != null && !GestorZonas.I.EnInterior;
        bool echaron;

        public override void Usar(Manos manos)
        {
            if (ConLlave)
            {
                AudioSource.PlayClipAtPoint(Sonidos.Palanca(), transform.position, 0.5f);
                Hud.I?.Aviso("Tiene llave. La vigilanta cerró todo a las 7:30.", 3f);
                return;
            }
            Abierta = !Abierta;
            Sonar();
        }

        /// Para personajes: abre o cierra con su sonido (ellos tienen llave, así que ignora cerraduras).
        public void Abrir()
        {
            if (Abierta) return;
            Abierta = true;
            Sonar();
        }

        public void Cerrar()
        {
            if (!Abierta) return;
            Abierta = false;
            Sonar();
        }

        /// Ya terminó de abrir (para no cruzarla a medio giro).
        public bool TerminoDeAbrir => Abierta && Mathf.Abs(angulo) >= Mathf.Abs(anguloAbierta) * 0.85f;

        void Sonar()
        {
            if (sonido == null)
            {
                sonido = gameObject.AddComponent<AudioSource>();
                sonido.spatialBlend = 1f;
                sonido.rolloffMode = AudioRolloffMode.Linear;
                sonido.maxDistance = 14f;
                sonido.playOnAwake = false;
            }
            sonido.pitch = Random.Range(0.9f, 1.1f);
            sonido.PlayOneShot(Ruido, 0.5f);
        }

        protected virtual AudioClip Ruido => Sonidos.Puerta();

        protected virtual void Update()
        {
            bool noche = Cierre.LlaveAhora;
            if (noche != echaron) { echaron = noche; if (noche && Cierre.Principal(name)) Cerrar(); }
            float meta = Abierta ? anguloAbierta : 0f;
            if (Mathf.Approximately(angulo, meta)) return;   // quieta: no se mueve su colisionador
            angulo = Mathf.MoveTowards(angulo, meta, velocidad * Time.deltaTime);
            transform.localRotation = inicial * Quaternion.Euler(0, angulo, 0);
        }
    }
}
