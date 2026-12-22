using UnityEngine;

namespace Nbp
{
    /// <summary>Algo sucio que se trae en la mano y con lo que se puede embarrar: papel, toalla sanitaria, traje, toalla o suéter.</summary>
    public interface IEmbarra
    {
        bool SePuedeEmbarrar { get; }
        /// Empieza un camino en ese punto; Manos lo va alargando mientras la mano se mueve.
        Mancha EmpezarEmbarre(RaycastHit donde);
        /// Gasta lo que trae. Devuelve si todavía mancha.
        bool Gastar(float metros);
        void TerminarEmbarre(Mancha m);
    }
}
