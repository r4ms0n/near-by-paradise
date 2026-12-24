using UnityEngine;

namespace Nbp
{
    /// <summary>Si pisas el charco, dejas huellas mojadas unos pasos. Ivette puede seguirlas hasta ti.</summary>
    public class Huellas : MonoBehaviour
    {
        public static Huellas I { get; private set; }

        public Material materialHuella;
        public int pasosPorMojada = 16;
        public float duracion = 90f;

        int pasosRestantes;
        bool izquierda;
        Vector3 ultimo;
        float ultimaHuella = -999f;

        /// Dejó huellas en el último minuto.
        public bool Recientes => Time.time - ultimaHuella < 60f;
        /// Todavía trae los zapatos mojados.
        public bool Mojada => pasosRestantes > 0;

        void Awake() => I = this;

        static Mesh suela;

        /// Forma de pisada: la planta y, atrás, el tacón.
        static Mesh Suela()
        {
            if (suela != null) return suela;
            const int n = 16;
            var v = new System.Collections.Generic.List<Vector3>(); var t = new System.Collections.Generic.List<int>();
            foreach (var (z, ancho, largo) in new[] { (0.045f, 0.040f, 0.082f), (-0.092f, 0.024f, 0.027f) })
            {
                int c = v.Count;
                v.Add(new Vector3(0, 0, z));
                for (int i = 0; i < n; i++)
                {
                    float a = i * Mathf.PI * 2f / n;
                    v.Add(new Vector3(Mathf.Sin(a) * ancho * (1f + 0.18f * Mathf.Cos(a)), 0, z + Mathf.Cos(a) * largo));
                    t.AddRange(new[] { c, c + 1 + i, c + 1 + (i + 1) % n });
                }
            }
            suela = new Mesh { name = "pisada" };
            suela.SetVertices(v); suela.SetTriangles(t, 0); suela.RecalculateNormals(); suela.RecalculateBounds();
            return suela;
        }

        public void Mojar()
        {
            pasosRestantes = pasosPorMojada;
            ultimo = transform.position;
        }

        void Update()
        {
            if (pasosRestantes <= 0) return;
            var p = transform.position;
            if (Vector3.Distance(new Vector3(p.x, 0, p.z), new Vector3(ultimo.x, 0, ultimo.z)) < 0.55f) return;
            ultimo = p;
            izquierda = !izquierda;
            var lado = transform.right * (izquierda ? -0.12f : 0.12f);
            var huella = new GameObject("huella", typeof(MeshFilter), typeof(MeshRenderer));
            // sobre el piso que haya: el de los cuartos está más alto que el patio
            float piso = Physics.Raycast(p + Vector3.up * 0.3f, Vector3.down, out var hit, 1f, ~0, QueryTriggerInteraction.Ignore) ? hit.point.y : p.y;
            huella.transform.SetPositionAndRotation(new Vector3(p.x, piso + 0.006f, p.z) + lado, Quaternion.Euler(0, transform.eulerAngles.y + (izquierda ? -7f : 7f), 0));
            huella.GetComponent<MeshFilter>().sharedMesh = Suela();
            huella.GetComponent<Renderer>().sharedMaterial = materialHuella;
            Destroy(huella, duracion);
            pasosRestantes--;
            ultimaHuella = Time.time;
        }
    }
}
