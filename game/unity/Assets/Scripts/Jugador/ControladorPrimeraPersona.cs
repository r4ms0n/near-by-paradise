using UnityEngine;

namespace Nbp
{
    /// <summary>La maestra en primera persona: camina, mira, empuja objetos al chocar con ellos.</summary>
    [RequireComponent(typeof(CharacterController))]
    public class ControladorPrimeraPersona : MonoBehaviour
    {
        public static ControladorPrimeraPersona I { get; private set; }

        public Transform camara;
        public float velocidad = 3.2f;
        public float altoOjos = 1.62f;
        /// Mientras se ve un video a pantalla completa no se camina ni se gira.
        public bool Bloqueado { get; set; }

        CharacterController cc;
        float yaw, pitch, velocidadVertical, fase;

        void Awake()
        {
            I = this;
            cc = GetComponent<CharacterController>();
            yaw = transform.eulerAngles.y;
        }

        void Update()
        {
            var e = Entrada.I;
            if (e == null) return;
            if (!Bloqueado)
            {
                yaw += e.Mirar.x;
                pitch = Mathf.Clamp(pitch - e.Mirar.y, -75f, 75f);
            }
            transform.rotation = Quaternion.Euler(0, yaw, 0);

            var mov = Bloqueado ? Vector3.zero : transform.forward * e.Mover.y + transform.right * e.Mover.x;
            if (mov.sqrMagnitude > 1f) mov.Normalize();
            velocidadVertical = cc.isGrounded ? -1f : velocidadVertical - 9.8f * Time.deltaTime;
            cc.Move((mov * velocidad + Vector3.up * velocidadVertical) * Time.deltaTime);

            // balanceo suave de la cabeza al caminar
            float v = new Vector2(cc.velocity.x, cc.velocity.z).magnitude;
            fase += Time.deltaTime * v * 2.4f;
            float bob = v > 0.2f ? Mathf.Sin(fase * 2f) * 0.03f : 0f;
            camara.localPosition = new Vector3(0, altoOjos + bob, 0);
            camara.localRotation = Quaternion.Euler(pitch, 0, 0);
        }

        /// Al chocar con una pelota o una cubeta, la empuja.
        void OnControllerColliderHit(ControllerColliderHit hit)
        {
            var rb = hit.collider.attachedRigidbody;
            if (rb == null || rb.isKinematic || hit.moveDirection.y < -0.3f) return;
            rb.linearVelocity += new Vector3(hit.moveDirection.x, 0.1f, hit.moveDirection.z) * 0.6f;
        }

        /// Mover a la maestra a un punto mirando hacia otro (pruebas automáticas, cambios de zona).
        public void Teleportar(Vector3 posicion, Vector3 mirarA)
        {
            cc.enabled = false;
            transform.position = posicion;
            cc.enabled = true;
            var ojos = posicion + Vector3.up * altoOjos;
            var dir = mirarA - ojos;
            yaw = Mathf.Atan2(dir.x, dir.z) * Mathf.Rad2Deg;
            pitch = -Mathf.Atan2(dir.y, new Vector2(dir.x, dir.z).magnitude) * Mathf.Rad2Deg;
        }

        public float DistanciaA(Vector3 p) => Vector3.Distance(transform.position, new Vector3(p.x, transform.position.y, p.z));
    }
}
