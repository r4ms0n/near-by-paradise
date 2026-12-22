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
        public float velocidadNado = 1.7f;
        public float altoOjos = 1.62f;
        /// Mientras se ve un video a pantalla completa no se camina ni se gira.
        public bool Bloqueado { get; set; }
        public float Yaw => yaw;
        public float Pitch => pitch;
        /// Qué tan rápido camina: baja con hambre o a medio retortijón.
        public float Ritmo { get; set; } = 1f;
        /// De 0 a 1: se dobla y tiembla (retortijones).
        public float Temblor { get; set; }
        float sacudida;
        /// Un golpe de corriente, por ejemplo. De 0 a 1.
        public void Sacudir(float cuanto) => sacudida = cuanto;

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
            var nado = Nado.I;
            if (nado != null && nado.Clavandose) return;           // el clavado mueve el cuerpo y la cámara
            bool enAgua = nado != null && nado.EnAgua;
            if (!Bloqueado)
            {
                yaw += e.Mirar.x;
                pitch = Mathf.Clamp(pitch - e.Mirar.y, -75f, 75f);
            }
            transform.rotation = Quaternion.Euler(0, yaw, 0);
            if (Sentarse.I != null && Sentarse.I.Sentada)
            {
                Sentarse.I.Acomodar(Bloqueado ? Vector2.zero : e.Mover);
                if (Sentarse.I.Sentada) { PonerCamara(Sentarse.I.Ojos); return; }
            }

            var mov = Bloqueado ? Vector3.zero : transform.forward * e.Mover.y + transform.right * e.Mover.x;
            if (mov.sqrMagnitude > 1f) mov.Normalize();
            velocidadVertical = enAgua ? nado.Vertical(velocidadVertical, pitch, Bloqueado ? 0f : e.Mover.y) : cc.isGrounded ? -1f : velocidadVertical - 9.8f * Time.deltaTime;
            cc.Move((mov * (enAgua ? velocidadNado : velocidad) * Ritmo + Vector3.up * velocidadVertical) * Time.deltaTime);

            // balanceo suave de la cabeza al caminar
            float v = new Vector2(cc.velocity.x, cc.velocity.z).magnitude;
            fase += Time.deltaTime * v * 2.4f;
            float bob = enAgua ? Mathf.Sin(Time.time * 1.7f) * 0.022f : v > 0.2f ? Mathf.Sin(fase * 2f) * 0.03f : 0f;
            PonerCamara(altoOjos + bob);
        }

        void PonerCamara(float alto)
        {
            camara.localPosition = new Vector3(0, alto - Temblor * 0.10f, 0);
            camara.localRotation = Quaternion.Euler(pitch + Temblor * (7f + Mathf.Sin(Time.time * 38f) * 1.1f) + sacudida * Mathf.Sin(Time.time * 71f) * 2.2f, 0, Temblor * Mathf.Sin(Time.time * 23f) * 1.4f + sacudida * Mathf.Sin(Time.time * 97f) * 2.6f);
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
            Disimulo.I?.Terminar();
            Sentarse.I?.Soltar();
            cc.enabled = false;
            transform.position = posicion;
            cc.enabled = true;
            var ojos = posicion + Vector3.up * altoOjos;
            var dir = mirarA - ojos;
            yaw = Mathf.Atan2(dir.x, dir.z) * Mathf.Rad2Deg;
            pitch = -Mathf.Atan2(dir.y, new Vector2(dir.x, dir.z).magnitude) * Mathf.Rad2Deg;
        }

        /// Pone la vista ahí (al salir de un clavado, o mientras la maestra disimula).
        public void Orientar(float nuevoYaw, float nuevoPitch)
        {
            yaw = nuevoYaw;
            pitch = nuevoPitch;
            velocidadVertical = 0f;
        }

        public float DistanciaA(Vector3 p) => Vector3.Distance(transform.position, new Vector3(p.x, transform.position.y, p.z));
    }
}
