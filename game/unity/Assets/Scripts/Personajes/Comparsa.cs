using System.Collections;
using UnityEngine;

namespace Nbp
{
    /// <summary>Alguien que solo camina de un lado a otro: sirve para medir cuántas personas aguanta el teléfono.</summary>
    public class Comparsa : Personaje
    {
        Vector3 desde, hasta;

        protected override string Nombre => "Comparsa";
        protected override string SituacionPedo => "intendenta-pedo";

        public static Comparsa De(GameObject original, Vector3 donde, Vector3 hacia)
        {
            // se copia apagada, para que la copia no alcance a creerse la original
            var caja = new GameObject("comparsas");
            caja.SetActive(false);
            var go = Instantiate(original, caja.transform);
            foreach (var p in go.GetComponents<Personaje>()) DestroyImmediate(p);
            foreach (var r in go.GetComponentsInChildren<Renderer>(true)) r.enabled = true;
            var c = go.AddComponent<Comparsa>();
            c.desde = new Vector3(donde.x, 0f, donde.z);
            c.hasta = c.desde + hacia * 1.2f;
            go.transform.position = c.desde;
            go.transform.SetParent(null);
            Destroy(caja);
            return c;
        }

        protected override void Start()
        {
            base.Start();
            rutina = StartCoroutine(Pasear());
        }

        IEnumerator Pasear()
        {
            while (true) yield return Caminar(new[] { hasta, desde }, 0.9f);
        }
    }
}
