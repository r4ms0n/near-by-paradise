using UnityEngine;

namespace Nbp
{
    /// Gira un objeto (solo para la escena de prueba).
    public class Girar : MonoBehaviour
    {
        public float velocidad = 45f;

        void Update() => transform.Rotate(0.3f * velocidad * Time.deltaTime, velocidad * Time.deltaTime, 0, Space.Self);
    }
}
