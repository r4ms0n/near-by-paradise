using UnityEngine;

namespace Nbp
{
    /// <summary>Algo que la maestra puede usar al apuntarle: puertas, grifo, TV, charco…</summary>
    public abstract class Interactuable : MonoBehaviour
    {
        /// Texto del botón de acción, por ejemplo «Abrir la puerta».
        public abstract string Accion { get; }
        public virtual bool Disponible => true;
        public abstract void Usar(Manos manos);

        /// Qué hace la mano al usarlo y dónde toca (sin punto = donde apunta la mira).
        public virtual Gesto Gesto => Gesto.Empujar;
        public virtual Vector3? PuntoGesto => null;

        /// Segunda opción (botón chico), por ejemplo «Cortar» en el papel. null = no hay.
        public virtual string Accion2 => null;
        public virtual Gesto Gesto2 => Gesto.Tomar;
        public virtual void Usar2(Manos manos) { }
    }
}
