using UnityEngine;

namespace Nbp
{
    /// <summary>Personaje que puede darse cuenta de las travesuras (Ivette; después el intendente y otros).</summary>
    public class Testigo : MonoBehaviour
    {
        public Transform ojos;
        public float campoVision = 120f;
        public float alcanceVista = 14f;
        public float alcanceOido = 24f;
        /// Hacia dónde mira el modelo (Ivette mira hacia su -z local).
        public bool frenteInvertido = true;

        public System.Action<Deteccion, EventoTravesura> AlDetectar;

        public Observador Observador => new Observador
        {
            ojos = ojos.position,
            frente = frenteInvertido ? -ojos.forward : ojos.forward,
            campoVisionGrados = campoVision,
            alcanceVista = alcanceVista,
            alcanceOido = alcanceOido,
        };

        /// ¿Hay algo sólido entre sus ojos y el punto? Se ignoran ella misma, la maestra y los objetos sueltos.
        public bool Ve(Vector3 punto)
        {
            var desde = ojos.position;
            var dir = punto - desde;
            float d = dir.magnitude;
            foreach (var hit in Physics.RaycastAll(desde, dir / d, d, ~0, QueryTriggerInteraction.Ignore))
            {
                if (hit.distance > d - 0.6f) continue;                       // lo que está pegado al punto (el lavabo)
                if (hit.transform.IsChildOf(transform)) continue;
                if (hit.collider is CharacterController) continue;
                if (hit.collider.attachedRigidbody != null) continue;
                return false;
            }
            return true;
        }

        public void Reaccionar(Deteccion d, EventoTravesura e) => AlDetectar?.Invoke(d, e);
    }
}
