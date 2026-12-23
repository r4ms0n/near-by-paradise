using UnityEngine;

namespace Nbp
{
    /// <summary>
    /// El aro salvavidas. Se avienta girando plano, cae de panza, se queda acostado sobre el agua y se arrima solo a quien lo necesita. Se cuelga
    /// otra vez en su gancho.
    /// </summary>
    [RequireComponent(typeof(Rigidbody))]
    public class Salvavidas : MonoBehaviour
    {
        public static Salvavidas I { get; private set; }
        Rigidbody rb;
        Nino lleva;
        bool mojado;
        Vector3 casa;
        Quaternion giroCasa;
        /// Está suelto sobre el agua (de la alberca o del pozo).
        public bool Flota => mojado && !rb.isKinematic && lleva == null && (Manos.I == null || Manos.I.Cargando == null || Manos.I.Cargando.gameObject != gameObject);
        public bool Colgado => rb.isKinematic && lleva == null;

        void Awake()
        {
            I = this;
            rb = GetComponent<Rigidbody>();
            rb.maxAngularVelocity = 9f;
            (casa, giroCasa) = (transform.position, transform.rotation);
        }

        void OnDestroy() { if (I == this) I = null; }

        /// Recién aventado: plano y girando, como se debe.
        public void Volar(Vector3 hacia)
        {
            var plano = Vector3.ProjectOnPlane(hacia, Vector3.up);
            rb.rotation = Quaternion.FromToRotation(transform.right, Vector3.up) * transform.rotation;      // su eje es el x: el aro cuelga pegado al muro
            rb.angularVelocity = Vector3.up * 5f;
            if (plano.sqrMagnitude > 0.01f) rb.linearVelocity = plano.normalized * Mathf.Min(6.4f, rb.linearVelocity.magnitude) + Vector3.up * Mathf.Clamp(rb.linearVelocity.y, 1.2f, 3.2f);
        }

        public void Colgar()
        {
            lleva = null;
            mojado = false;
            rb.isKinematic = true;
            transform.SetPositionAndRotation(casa, giroCasa);
        }

        public void Llevar(Nino n) { lleva = n; rb.isKinematic = true; }
        public void Dejar() { if (lleva == null) return; lleva = null; rb.isKinematic = false; rb.useGravity = true; }

        void LateUpdate()
        {
            if (lleva == null) return;
            var plano = Quaternion.FromToRotation(transform.right, Vector3.up) * transform.rotation;
            transform.SetPositionAndRotation(Vector3.MoveTowards(transform.position, lleva.Abrazo, 1.8f * Time.deltaTime), Quaternion.Slerp(transform.rotation, plano, Time.deltaTime * 6f));
        }

        void FixedUpdate()
        {
            if (rb.isKinematic || !rb.useGravity) return;
            var a = Aguas.En(rb.position);
            float sobre = a != null && Aguas.Honda(a, rb.position) > 0.15f ? rb.position.y - a.Nivel : 9f;
            bool toca = sobre < 0.07f;
            if (toca && !mojado)
            {
                float golpe = Mathf.Clamp01(-rb.linearVelocity.y / 5f);
                Salpicadura.Crear(new Vector3(rb.position.x, a.Nivel, rb.position.z), 0.35f + golpe * 0.5f, a.Gotas);
                AudioSource.PlayClipAtPoint(Sonidos.Clavado(false), rb.position, 0.25f + 0.35f * golpe);
                rb.linearVelocity = new Vector3(rb.linearVelocity.x * 0.45f, rb.linearVelocity.y * 0.3f, rb.linearVelocity.z * 0.45f);
            }
            mojado = toca;
            if (!toca) return;
            var v = rb.linearVelocity;
            float meta = 0.025f + Mathf.Sin(Time.time * 1.4f) * 0.010f;
            rb.AddForce(Vector3.up * (9.81f + (meta - sobre) * 46f - v.y * 9f) - new Vector3(v.x, 0f, v.z) * 1.1f, ForceMode.Acceleration);
            // se acuesta por el lado que le quede más cerca
            var eje = transform.right * (transform.right.y >= 0f ? 1f : -1f);
            rb.AddTorque(Vector3.Cross(eje, Vector3.up) * 26f - rb.angularVelocity * 4.5f + Vector3.up * 0.4f, ForceMode.Acceleration);
            // la corriente ayuda un poco si cayó cerca
            var n = ClaseNatacion.I != null ? ClaseNatacion.I.ElCansado : null;
            if (n == null || !n.Cansado) return;
            var d = n.Centro - rb.position; d.y = 0f;
            if (d.magnitude < 3f) rb.AddForce(d.normalized * 1.5f, ForceMode.Acceleration);
        }
    }

    /// <summary>Su gancho en el muro: con el aro en las manos, se cuelga.</summary>
    public class GanchoSalvavidas : Interactuable
    {
        static Salvavidas EnMano => Manos.I != null && Manos.I.Cargando != null ? Manos.I.Cargando.GetComponent<Salvavidas>() : null;
        public override bool Disponible => EnMano != null;
        public override string Accion => "Colgar el salvavidas";
        public override Gesto Gesto => Gesto.Soltar;

        public override void Usar(Manos manos)
        {
            var aro = EnMano;
            if (aro == null) return;
            manos.Soltar();
            aro.Colgar();
            AudioSource.PlayClipAtPoint(Sonidos.Golpazo(), transform.position, 0.18f);
            Debug.Log("[NBP] salvavidas: en su gancho");
        }
    }
}
