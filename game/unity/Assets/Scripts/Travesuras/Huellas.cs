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
            var huella = GameObject.CreatePrimitive(PrimitiveType.Quad);
            Destroy(huella.GetComponent<Collider>());
            huella.name = "huella";
            huella.transform.SetPositionAndRotation(new Vector3(p.x, 0.012f, p.z) + lado, Quaternion.Euler(90, transform.eulerAngles.y, 0));
            huella.transform.localScale = new Vector3(0.11f, 0.26f, 1f);
            huella.GetComponent<Renderer>().sharedMaterial = materialHuella;
            Destroy(huella, duracion);
            pasosRestantes--;
            ultimaHuella = Time.time;
        }
    }
}
