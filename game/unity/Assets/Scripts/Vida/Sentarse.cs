using UnityEngine;

namespace Nbp
{
    /// <summary>
    /// La maestra sentada: el cuerpo se acomoda en el asiento y solo puede mirar, comer o usar lo que alcance. Se levanta con el botón o al
    /// mover el joystick, y queda de pie junto al asiento, en un lugar libre.
    /// </summary>
    public class Sentarse : MonoBehaviour
    {
        public static Sentarse I { get; private set; }

        /// De los pies al asiento y del asiento a los ojos.
        const float AltoAsiento = 0.46f, AltoTorso = 0.76f, Tarda = 0.45f;

        public Asiento En { get; private set; }
        public bool Sentada { get; private set; }
        public int Veces { get; private set; }

        ControladorPrimeraPersona control;
        CharacterController cc;
        Vector3 dePie, desde, hasta;
        float avance, empuje, ojosDesde, yawDesde;

        /// Altura de los ojos sobre los pies en este momento.
        public float Ojos { get; private set; }

        void Awake()
        {
            I = this;
            control = GetComponent<ControladorPrimeraPersona>();
            cc = GetComponent<CharacterController>();
        }

        public void Tomar(Asiento a)
        {
            if (Disimulo.I.Activo || Nado.I.EnAgua || Nado.I.Clavandose) return;
            if (!Sentada) dePie = transform.position;
            ojosDesde = Sentada ? Ojos : control.altoOjos;
            desde = transform.position;
            hasta = a.transform.position + Vector3.down * AltoAsiento;
            yawDesde = control.Yaw;
            avance = empuje = 0f;
            En = a;
            Sentada = true;
            cc.enabled = false;
            Veces++;
            Debug.Log($"[NBP] sentada en {a.name}");
        }

        /// Lo llama el controlador en cada cuadro mientras está sentada, en vez de caminar.
        public void Acomodar(Vector2 mover)
        {
            if (avance < 1f)
            {
                avance = Mathf.Min(1f, avance + Time.deltaTime / Tarda);
                float k = Mathf.SmoothStep(0f, 1f, avance);
                transform.position = Vector3.Lerp(desde, hasta, k);
                Ojos = Mathf.Lerp(ojosDesde, AltoAsiento + AltoTorso, k);
                if (En != null) control.Orientar(Mathf.LerpAngle(yawDesde, En.giro, k), Mathf.Lerp(control.Pitch, 0f, k * 0.2f));
                return;
            }
            empuje = mover.magnitude > 0.5f ? empuje + Time.deltaTime : 0f;
            if (empuje > 0.15f || En == null) Levantarse();          // también si se descargó la zona
        }

        public void Levantarse()
        {
            if (!Sentada) return;
            var pie = LugarLibre();
            Soltar();
            transform.position = pie;
            cc.enabled = true;
        }

        /// Deja de estar sentada sin moverse (si la mueven de lugar).
        public void Soltar()
        {
            if (!Sentada) return;
            Sentada = false;
            En = null;
            cc.enabled = true;
        }

        /// Al frente, a los lados o atrás del asiento: donde quepa parada y haya piso a la mano. Si no hay, donde estaba antes de sentarse.
        Vector3 LugarLibre()
        {
            var asiento = hasta + Vector3.up * AltoAsiento;
            float giro = En != null ? En.giro : control.Yaw;
            foreach (float d in new[] { 0.6f, 0.8f, 1.0f })
                foreach (float a in new[] { 0f, 90f, -90f, 45f, -45f, 180f })
                {
                    var p = asiento + Quaternion.Euler(0, giro + a, 0) * Vector3.forward * d;
                    if (!Physics.Raycast(p + Vector3.up * 0.7f, Vector3.down, out var piso, 1.9f, ~0, QueryTriggerInteraction.Ignore) || piso.normal.y < 0.8f) continue;
                    p.y = piso.point.y + 0.04f;
                    if (p.y > asiento.y - 0.2f) continue;                // eso es una mesa u otro asiento, no el piso
                    if (Physics.CheckCapsule(p + Vector3.up * 0.34f, p + Vector3.up * 1.42f, 0.29f, ~0, QueryTriggerInteraction.Ignore)) continue;
                    // que no quede del otro lado de un muro
                    if (Physics.Linecast(asiento + Vector3.up * 0.55f, p + Vector3.up * 1.2f, ~0, QueryTriggerInteraction.Ignore)) continue;
                    return p;
                }
            return dePie;
        }
    }
}
