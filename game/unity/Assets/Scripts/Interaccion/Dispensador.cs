using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Nbp
{
    /// <summary>
    /// Dispensador de papel: cada vez que se usa cae un pedazo de papel que se puede tomar y tirar a la basura.
    /// Cuenta cuánto papel se ha sacado (en F2.2 sirve para la travesura de gastar todo el rollo).
    /// </summary>
    public class Dispensador : Interactuable
    {
        public Material materialPapel;
        public int maximoEnElPiso = 6;

        public static int TotalSacado { get; private set; }
        public int Sacados { get; private set; }

        readonly Queue<GameObject> sueltos = new();

        public override string Accion => "Sacar papel";

        public override void Usar(Manos manos)
        {
            Sacados++;
            TotalSacado++;
            var papel = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            papel.name = "papel";
            SceneManager.MoveGameObjectToScene(papel, gameObject.scene);   // se va con los baños al descargarse
            papel.transform.position = transform.position + Vector3.down * 0.12f;
            papel.transform.localScale = new Vector3(0.09f, 0.07f, 0.08f);
            papel.GetComponent<Renderer>().sharedMaterial = materialPapel;
            var rb = papel.AddComponent<Rigidbody>();
            rb.mass = 0.02f;
            rb.linearDamping = 1.5f;
            rb.interpolation = RigidbodyInterpolation.Interpolate;
            papel.AddComponent<Agarrable>().nombre = "el papel";
            sueltos.Enqueue(papel);
            while (sueltos.Count > maximoEnElPiso)
            {
                var viejo = sueltos.Dequeue();
                if (viejo != null) Destroy(viejo);
            }
            Debug.Log($"[NBP] mueble: {name} papel {Sacados}");
        }
    }
}
