using UnityEngine;

namespace Nbp
{
    /// <summary>Columpio con bisagra en la barra: se empuja y se balancea con física.</summary>
    [RequireComponent(typeof(Rigidbody), typeof(HingeJoint))]
    public class Columpio : Interactuable
    {
        public float empujon = 6f;
        HingeJoint bisagra;
        Rigidbody cuerpo;

        void Awake()
        {
            bisagra = GetComponent<HingeJoint>();
            cuerpo = GetComponent<Rigidbody>();
        }

        /// Ángulo actual del columpio en grados (0 = colgando quieto).
        public float Angulo => bisagra.angle;

        public override string Accion => "Empujar el columpio";

        public override void Usar(Manos manos)
        {
            // se empuja el asiento alejándolo de la maestra
            var asiento = cuerpo.worldCenterOfMass;
            var dir = asiento - manos.transform.position;
            dir.y = 0;
            cuerpo.AddForceAtPosition(dir.normalized * empujon, asiento, ForceMode.Impulse);
            Debug.Log($"[NBP] mueble: {name} empujado");
        }
    }
}
