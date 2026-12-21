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
    }
}
