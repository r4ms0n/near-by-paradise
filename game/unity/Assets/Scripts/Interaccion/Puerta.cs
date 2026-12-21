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

        public bool Abierta { get; private set; }
        public float Angulo => angulo;
        float angulo;
        Quaternion inicial;
        AudioSource sonido;

        void Awake() => inicial = transform.localRotation;

        public override string Accion => Abierta ? $"Cerrar {nombre}" : $"Abrir {nombre}";

        public override void Usar(Manos manos)
        {
            Abierta = !Abierta;
            Sonar();
        }

        public void Abrir() => Abierta = true;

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
            sonido.PlayOneShot(Sonidos.Puerta(), 0.5f);
        }

        void Update()
        {
            float meta = Abierta ? anguloAbierta : 0f;
            if (Mathf.Approximately(angulo, meta)) return;   // quieta: no se mueve su colisionador
            angulo = Mathf.MoveTowards(angulo, meta, velocidad * Time.deltaTime);
            transform.localRotation = inicial * Quaternion.Euler(0, angulo, 0);
        }
    }
}
