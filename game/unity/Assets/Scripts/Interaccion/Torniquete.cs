using UnityEngine;

namespace Nbp
{
    /// <summary>
    /// Torniquete de la biblioteca: tres brazos en un eje inclinado. Gira empujado por quien pasa, un tercio de vuelta cada vez, y cae en su
    /// lugar con un clac. No estorba: solo cuenta quién entró.
    /// </summary>
    public class Torniquete : MonoBehaviour
    {
        /// Cuántas veces ha girado desde que se abrió el juego (pruebas).
        public static int Vueltas { get; private set; }

        [Tooltip("Hacia dónde queda el paso, medido desde el cabezal (metros)")]
        public float paso = 0.42f;
        const float Tercio = 120f, Empieza = -0.34f, Acaba = 0.40f;

        Quaternion inicial;
        Vector3 eje;
        float angulo;
        int sentido;                                         // 1 = hacia adentro (+z), -1 = de salida, 0 = nadie
        bool sono;

        void Awake()
        {
            inicial = transform.rotation;
            eje = new Vector3(1f, -1f, 0f).normalized;       // como lo pone Blender: hacia el paso y hacia abajo
        }

        /// Grados que ya giró cuando quien pasa va a esa distancia del cabezal (metros, positiva = ya pasó).
        public static float Giro(float avance) => Tercio * Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(Empieza, Acaba, avance));

        void Update()
        {
            var quien = Pasa();
            if (quien is { } d)
            {
                if (sentido == 0) { sentido = d < 0f ? 1 : -1; angulo = 0f; sono = false; }
                angulo = Mathf.Max(angulo, Giro(d * sentido));
            }
            else if (sentido != 0)
            {
                // si se arrepintió antes de la mitad, el brazo regresa
                float meta = angulo > Tercio * 0.5f ? Tercio : 0f;
                angulo = Mathf.MoveTowards(angulo, meta, 420f * Time.deltaTime);
                if (Mathf.Approximately(angulo, meta)) { sentido = 0; angulo = 0f; }          // un tercio de vuelta se ve igual que ninguno
            }
            if (!sono && angulo > Tercio * 0.62f)
            {
                sono = true;
                Vueltas++;
                AudioSource.PlayClipAtPoint(Sonidos.Palanca(), transform.position, 0.35f);
            }
            transform.rotation = Quaternion.AngleAxis(angulo * sentido, eje) * inicial;
        }

        /// A qué distancia va quien está en el paso; null si no hay nadie.
        float? Pasa()
        {
            float? cerca = null;
            void Ver(Transform t)
            {
                if (t == null) return;
                var d = t.position - transform.position;
                if (Mathf.Abs(d.x - paso) > 0.40f || Mathf.Abs(d.z) > 0.75f) return;
                if (cerca is not { } antes || Mathf.Abs(d.z) < Mathf.Abs(antes)) cerca = d.z;
            }
            if (ControladorPrimeraPersona.I != null) Ver(ControladorPrimeraPersona.I.transform);
            if (Ivette.I != null) Ver(Ivette.I.transform);
            return cerca;
        }
    }
}
