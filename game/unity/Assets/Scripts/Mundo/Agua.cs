using System.Collections.Generic;
using UnityEngine;

namespace Nbp
{
    /// <summary>Un cuerpo de agua donde se puede nadar: la alberca y el pozo. Su nivel sube y baja.</summary>
    public interface IAgua
    {
        bool Dentro(Vector3 p);
        /// Altura de la superficie.
        float Nivel { get; }
        /// Qué tan abajo está el fondo en ese punto (metros, positivos, desde el piso).
        float Profundidad(Vector3 p);
        Material Gotas { get; }
        string Nombre { get; }
    }

    public static class Aguas
    {
        static readonly List<IAgua> todas = new();
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void Olvidar() => todas.Clear();

        public static void Agregar(IAgua a) { if (!todas.Contains(a)) todas.Add(a); }
        public static void Quitar(IAgua a) => todas.Remove(a);
        /// El agua que hay en ese punto (visto desde arriba); null si no hay.
        public static IAgua En(Vector3 p) { foreach (var a in todas) if (a.Dentro(p)) return a; return null; }
        /// Metros de agua en ese punto.
        public static float Honda(IAgua a, Vector3 p) => Mathf.Max(0f, a.Profundidad(p) + a.Nivel);
    }
}
