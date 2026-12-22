using UnityEngine;

namespace Nbp
{
    /// <summary>Escalerilla de la alberca: por aquí se sale del lado hondo.</summary>
    public class Escalerilla : Interactuable
    {
        public Transform salida;

        public override bool Disponible => Nado.I != null && Nado.I.EnAgua && !Nado.I.Clavandose;
        public override string Accion => "Salir de la alberca";
        public override Gesto Gesto => Gesto.Tomar;
        public override void Usar(Manos manos) => Nado.I.Subir(transform.position, salida.position);
    }
}
