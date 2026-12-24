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
        public float velocidadCorrer = 5.6f;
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

        /// Tocó el botón de correr: sigue así hasta que se detenga, se canse o lo vuelva a tocar.
        public bool QuiereCorrer { get; set; }
        public bool Corriendo { get; private set; }
        public Aliento Aliento { get; } = new();
        /// Sentada, nadando o con hambre no hay cómo.
        public bool PuedeCorrer => !(Nado.I != null && (Nado.I.EnAgua || Nado.I.Clavandose)) && !(Sentarse.I != null && Sentarse.I.Sentada);
        static bool ConHambre => VidaMaestra.I != null && VidaMaestra.I.Digestion.ConHambre;
        /// Las pruebas automáticas mueven el joystick por aquí.
        public Vector2? Simular { get; set; }
        float rapidez, abierto;
        Camera lente;

        CharacterController cc;
        float yaw, pitch, velocidadVertical, fase;

        void Awake()
        {
            I = this;
            cc = GetComponent<CharacterController>();
            yaw = transform.eulerAngles.y;
            rapidez = velocidad;
            lente = camara.GetComponent<Camera>();
            abierto = lente.fieldOfView;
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

            var palanca = Simular ?? e.Mover;
            if (EscaleraMarina.En != null)
            {
                velocidadVertical = 0f;
                EscaleraMarina.En.Mover(Bloqueado ? 0f : palanca.y, cc);
                PonerCamara(altoOjos);
                return;
            }
            var mov = Bloqueado ? Vector3.zero : transform.forward * palanca.y + transform.right * palanca.x;
            if (mov.sqrMagnitude > 1f) mov.Normalize();
            velocidadVertical = enAgua ? nado.Vertical(velocidadVertical, pitch, Bloqueado ? 0f : palanca.y) : cc.isGrounded ? -1f : velocidadVertical - 9.8f * Time.deltaTime;
            Correr(e, mov, enAgua);
            cc.Move((mov * (enAgua ? velocidadNado : rapidez) * Ritmo + Vector3.up * velocidadVertical) * Time.deltaTime);

            // balanceo suave de la cabeza al caminar
            float v = new Vector2(cc.velocity.x, cc.velocity.z).magnitude;
            fase += Time.deltaTime * v * 2.4f;
            float bob = enAgua ? Mathf.Sin(Time.time * 1.7f) * 0.022f : v > 0.2f ? Mathf.Sin(fase * (Corriendo ? 1.5f : 2f)) * (Corriendo ? 0.048f : 0.03f) : 0f;
            PonerCamara(altoOjos + bob);
        }

        void Correr(Entrada e, Vector3 mov, bool enAgua)
        {
            bool parada = mov.sqrMagnitude < 0.09f || Vector3.Dot(mov.normalized, transform.forward) < 0.25f;       // de reversa no se corre
            if (QuiereCorrer && ConHambre) { QuiereCorrer = false; Hud.I?.Aviso("Con esta hambre no te dan las piernas.", 2.2f); }
            if (parada && !e.JoystickActivo || Aliento.Agotada || enAgua) QuiereCorrer = false;
            bool antes = Aliento.Agotada;
            Corriendo = Aliento.Avanzar(Time.deltaTime, (QuiereCorrer || e.Empuja) && !parada && !enAgua && !ConHambre && Temblor <= 0f);
            if (Aliento.Agotada && !antes) AudioSource.PlayClipAtPoint(Sonidos.Jadeo(), camara.position, 0.5f);
            rapidez = Mathf.MoveTowards(rapidez, Corriendo ? velocidadCorrer : velocidad, Time.deltaTime * 9f);
            float k = Mathf.InverseLerp(velocidad, velocidadCorrer, rapidez), campo = abierto + 7f * k;
            if (Mathf.Abs(lente.fieldOfView - campo) > 0.02f) lente.fieldOfView = campo;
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
            EscaleraMarina.Soltar();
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
