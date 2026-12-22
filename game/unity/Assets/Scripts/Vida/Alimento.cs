using System.Collections;
using UnityEngine;

namespace Nbp
{
    /// <summary>Comida o bebida que se lleva en la mano y se puede comer donde sea: tres mordidas (o tragos) y se acaba.</summary>
    [RequireComponent(typeof(Agarrable))]
    public class Alimento : MonoBehaviour
    {
        const int Mordidas = 3;
        const float Cada = 0.85f;

        public Platillo Platillo { get; private set; }
        public Agarrable Agarrable { get; private set; }
        public bool Comiendo { get; private set; }
        Transform forma;

        public string Accion => Comiendo ? null : Platillo.bebida ? "Beber" : "Comer";

        /// Copia el modelo de muestra. Se crea en la escena principal: no se pierde al alejarse de la cafetería.
        public static Alimento Crear(Platillo p, MeshFilter modelo, Vector3 donde)
        {
            var go = new GameObject("alimento_" + p.id);
            go.transform.position = donde;
            var forma = new GameObject("forma", typeof(MeshFilter), typeof(MeshRenderer));
            forma.transform.SetParent(go.transform, false);
            forma.GetComponent<MeshFilter>().sharedMesh = modelo.sharedMesh;
            forma.GetComponent<MeshRenderer>().sharedMaterials = modelo.GetComponent<MeshRenderer>().sharedMaterials;
            var caja = modelo.sharedMesh.bounds;
            forma.transform.localPosition = -caja.center;
            var bulto = go.AddComponent<BoxCollider>();
            bulto.size = Vector3.Max(caja.size, Vector3.one * 0.03f);
            var rb = go.AddComponent<Rigidbody>();
            rb.mass = 0.3f;
            rb.interpolation = RigidbodyInterpolation.Interpolate;
            rb.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;
            rb.constraints = RigidbodyConstraints.FreezeRotation;        // el plato no se voltea
            var a = go.AddComponent<Alimento>();                          // trae su Agarrable
            a.Platillo = p;
            a.forma = forma.transform;
            a.Agarrable = go.GetComponent<Agarrable>();
            a.Agarrable.nombre = p.nombre.ToLower();
            return a;
        }

        public void Comer()
        {
            if (Comiendo) return;
            if (ManosSucias.Hay) Hud.I?.Aviso("¡Con esas manos! Guácala…", 1.8f);
            StartCoroutine(Mordidas_());
        }

        IEnumerator Mordidas_()
        {
            Comiendo = true;
            for (int k = 1; k <= Mordidas; k++)
            {
                ManoMaestra.I?.Hacer(Gesto.Comer, Manos.I.PuntoCarga);
                yield return new WaitForSeconds(Cada * 0.5f);
                AudioSource.PlayClipAtPoint(Platillo.bebida ? Sonidos.Tragar() : Sonidos.Masticar(), Manos.I.camara.transform.position, 0.6f);
                forma.localScale = Vector3.one * Mathf.Lerp(1f, 0.45f, k / (float)Mordidas);
                yield return new WaitForSeconds(Cada * 0.5f);
            }
            if (Manos.I.Cargando == Agarrable) Manos.I.Soltar();
            VidaMaestra.I.Comer(Platillo);
            Destroy(gameObject);
        }
    }
}
