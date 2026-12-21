using UnityEngine;

namespace Nbp
{
    /// <summary>Sube y baja con bisagra al centro: se mueve con la mano y con lo que le caiga encima.</summary>
    [RequireComponent(typeof(Rigidbody), typeof(HingeJoint))]
    public class SubeBaja : Interactuable
    {
        public float impulso = 25f;
        HingeJoint bisagra;
        Rigidbody cuerpo;

        void Awake()
        {
            bisagra = GetComponent<HingeJoint>();
            cuerpo = GetComponent<Rigidbody>();
        }

        public float Angulo => bisagra.angle;

        public override string Accion => "Mover el sube y baja";

        public override void Usar(Manos manos)
        {
            // baja el lado que está arriba
            float lado = Angulo >= 0 ? -1f : 1f;
            cuerpo.AddRelativeTorque(Vector3.right * lado * impulso, ForceMode.Impulse);
            Debug.Log($"[NBP] mueble: {name} movido");
        }
    }
}
