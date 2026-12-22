using UnityEngine;

namespace Nbp
{
    /// <summary>Reloj de pared que marca la hora del juego. Gira las manecillas alrededor del eje que sale de la pared.</summary>
    public class RelojPared : MonoBehaviour
    {
        public Transform hora, minuto;
        [Tooltip("Hacia dónde mira la carátula")]
        public Vector3 frente = Vector3.forward;

        /// Grados de cada manecilla en el sentido del reloj, desde las 12.
        public static (float hora, float minuto) Angulos(float h) => (Mathf.Repeat(h, 12f) * 30f, Mathf.Repeat(h, 1f) * 360f);

        void Update()
        {
            if (CicloDiaNoche.I == null) return;
            var (h, m) = Angulos(CicloDiaNoche.I.Reloj.Hora);
            // visto de frente, el giro positivo alrededor de «frente» va en el sentido del reloj (Unity usa la mano izquierda)
            hora.localRotation = Quaternion.AngleAxis(h, frente);
            minuto.localRotation = Quaternion.AngleAxis(m, frente);
        }
    }
}
