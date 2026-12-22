using UnityEngine;

namespace Nbp
{
    /// <summary>Trampolín del lado hondo: camina a la punta, rebota y se avienta.</summary>
    public class Trampolin : Interactuable
    {
        public Transform atras, punta;

        public override bool Disponible => Nado.I != null && !Nado.I.EnAgua && !Nado.I.Clavandose;
        public override string Accion => "Clavado del trampolín";
        public override string Accion2 => Vestuario.ConTraje ? "Bombita del trampolín" : null;
        public override Gesto Gesto => Gesto.Ninguno;
        public override Gesto Gesto2 => Gesto.Ninguno;
        public override void Usar(Manos manos) => Nado.I.ClavadoDelTrampolin(atras.position, punta.position, bomba: false);
        public override void Usar2(Manos manos) => Nado.I.ClavadoDelTrampolin(atras.position, punta.position, bomba: true);
    }
}
