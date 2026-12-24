using UnityEngine;

namespace Nbp
{
    /// <summary>
    /// Las corcheras de los carriles. Con la alberca llena flotan derechitas; conforme baja el agua se van colgando de sus argollas, y donde alcanzan
    /// el fondo ahí se quedan recargadas.
    /// </summary>
    public class Corcheras : MonoBehaviour
    {
        /// Cuánto cuelgan al centro sin agua que las sostenga (25 m de cable nunca quedan tensos).
        public const float Panza = 1.15f;

        Mesh malla;
        Vector3[] quietas, v;
        float[] mundoX;
        float visto = -1f;

        /// Cuánto baja ese punto: u va de -1 a 1 entre las dos argollas; nivel y fondo, respecto al agua llena (negativos).
        public static float Baja(float u, float nivel, float fondo) => Mathf.Min(0f, Mathf.Max(-Panza * (1f - u * u), Mathf.Max(nivel, fondo + 0.06f)));

        void Start()
        {
            malla = GetComponent<MeshFilter>().mesh;
            quietas = malla.vertices;
            v = malla.vertices;
            mundoX = new float[v.Length];
            for (int i = 0; i < v.Length; i++) mundoX[i] = transform.TransformPoint(v[i]).x;
        }

        void OnDestroy() => Destroy(malla);

        void Update()
        {
            var a = Alberca.I;
            if (a == null || quietas == null || Mathf.Abs(Alberca.Cantidad - visto) < 0.002f) return;
            visto = Alberca.Cantidad;
            var abajo = transform.InverseTransformVector(Vector3.up);
            float centro = a.rect.Centro.x, medio = (a.rect.max.x - a.rect.min.x) / 2f, nivel = a.Nivel - a.lleno;
            for (int i = 0; i < v.Length; i++)
            {
                float u = Mathf.Clamp((mundoX[i] - centro) / medio, -1f, 1f);
                v[i] = quietas[i] + abajo * Baja(u, nivel, -a.Profundidad(new Vector3(mundoX[i], 0f, 0f)) - a.lleno);
            }
            malla.vertices = v;
            malla.RecalculateBounds();
        }
    }
}
