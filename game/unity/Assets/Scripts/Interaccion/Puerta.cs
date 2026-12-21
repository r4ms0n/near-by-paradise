using UnityEngine;

namespace Nbp
{
    /// <summary>Puerta con bisagra (el pivote viene de Blender): se abre y se cierra con animación.</summary>
    public class Puerta : Interactuable
    {
        public string nombre = "la puerta";
        [Tooltip("Grados al abrir; el signo decide hacia qué lado")]
        public float anguloAbierta = 100f;
        public float velocidad = 170f;

        public bool Abierta { get; private set; }
        float angulo;
        Quaternion inicial;

        void Awake() => inicial = transform.localRotation;

        public override string Accion => Abierta ? $"Cerrar {nombre}" : $"Abrir {nombre}";

        public override void Usar(Manos manos) => Abierta = !Abierta;

        public void Abrir() => Abierta = true;

        void Update()
        {
            angulo = Mathf.MoveTowards(angulo, Abierta ? anguloAbierta : 0f, velocidad * Time.deltaTime);
            transform.localRotation = inicial * Quaternion.Euler(0, angulo, 0);
        }
    }
}
