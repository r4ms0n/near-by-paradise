using UnityEngine;

namespace Nbp
{
    /// <summary>Objeto con física que se puede tomar, soltar y lanzar (pelotas, libros, cojines, cubeta).</summary>
    [RequireComponent(typeof(Rigidbody))]
    public class Agarrable : MonoBehaviour
    {
        public string nombre = "objeto";
        Rigidbody cuerpo;
        public Rigidbody Cuerpo => cuerpo ? cuerpo : cuerpo = GetComponent<Rigidbody>();
    }
}
