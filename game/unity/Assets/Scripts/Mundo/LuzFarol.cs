using UnityEngine;

namespace Nbp
{
    /// <summary>La luz que da un farol prendido: su halo y el charco de luz en el piso. Es pintada, no una luz de verdad: son más de veinte.</summary>
    public class LuzFarol : MonoBehaviour
    {
        public Material material;
        Transform halo;
        Renderer[] dibujos;

        void Start()
        {
            halo = Disco("halo", 1.5f, Vector3.zero, Quaternion.identity).transform;
            var piso = Physics.Raycast(transform.position + Vector3.down * 0.5f + Vector3.right * 0.6f, Vector3.down, out var h, 5f, ~0, QueryTriggerInteraction.Ignore) ? h.point.y : 0f;
            var charco = Disco("charco", 8.5f, Vector3.up * (piso + 0.03f - transform.position.y), Quaternion.Euler(90, 0, 0));
            dibujos = new[] { halo.GetComponent<Renderer>(), charco.GetComponent<Renderer>() };
            foreach (var d in dibujos) d.enabled = false;
        }

        GameObject Disco(string nombre, float lado, Vector3 donde, Quaternion giro)
        {
            var q = GameObject.CreatePrimitive(PrimitiveType.Quad);
            Destroy(q.GetComponent<Collider>());
            q.name = nombre;
            q.transform.SetParent(transform, false);
            q.transform.localPosition = donde;
            q.transform.localRotation = giro;
            q.transform.localScale = Vector3.one * lado;
            var r = q.GetComponent<Renderer>();
            r.sharedMaterial = material;
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            return q;
        }

        void LateUpdate()
        {
            bool si = CicloDiaNoche.I != null && CicloDiaNoche.I.FarolesEncendidos;
            if (dibujos[0].enabled != si) foreach (var d in dibujos) d.enabled = si;
            if (si && Camera.main != null) halo.rotation = Camera.main.transform.rotation;
        }
    }
}
