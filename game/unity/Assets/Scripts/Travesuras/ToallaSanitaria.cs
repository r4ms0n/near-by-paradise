using System.Collections.Generic;
using UnityEngine;

namespace Nbp
{
    /// <summary>Forma de la toalla sanitaria usada: alargada, con alas y las puntas levantadas. Se maneja igual que un pedazo de papel.</summary>
    public static class ToallaSanitaria
    {
        const float MedioLargo = 0.108f;
        /// Antes de esto no hace falta cambiarse (cuánto aguanta está en Higiene).
        public const float HorasEntreCambios = 3f;
        /// Al inodoro lo tapa (cuenta como tanto papel, en metros).
        public const float ComoPapel = 3.2f;

        public static bool YaToca(float horasPuesta) => horasPuesta >= HorasEntreCambios;

        /// Medio ancho a lo largo (s de -1 a 1): puntas redondas y alas al centro.
        public static float MedioAncho(float s) => 0.033f * Mathf.Pow(Mathf.Clamp01(1f - Mathf.Pow(Mathf.Abs(s), 5f)), 0.5f) + 0.024f * Mathf.Exp(-Mathf.Pow(s / 0.24f, 4f));

        public static void Malla(Mesh m)
        {
            const int filas = 22, cols = 8;
            var v = new List<Vector3>(); var uv = new List<Vector2>(); var t = new List<int>();
            foreach (bool arriba in new[] { true, false })
            {
                int b = v.Count;
                for (int i = 0; i <= filas; i++)
                    for (int j = 0; j <= cols; j++)
                    {
                        float s = i / (float)filas * 2f - 1f, a = j / (float)cols * 2f - 1f, orilla = Mathf.Clamp01((1f - Mathf.Abs(a)) * 3f) * Mathf.Clamp01((1f - Mathf.Abs(s)) * 7f);
                        float curva = 0.020f * Mathf.Pow(Mathf.Abs(s), 3f) + 0.006f * Mathf.Sin(s * 5f) * a + 0.004f;       // no queda plana
                        v.Add(new Vector3(a * MedioAncho(s), curva + (arriba ? 0.009f * orilla : -0.001f), s * MedioLargo));
                        uv.Add(new Vector2(a * 0.5f * MedioAncho(s) / 0.033f + 0.5f, s * 0.5f + 0.5f));
                        if (i == filas || j == cols) continue;
                        int p = b + i * (cols + 1) + j, q = p + cols + 1;
                        t.AddRange(arriba ? new[] { p, q, p + 1, p + 1, q, q + 1 } : new[] { p, p + 1, q, p + 1, q + 1, q });
                    }
            }
            m.Clear();
            m.SetVertices(v); m.SetUVs(0, uv); m.SetTriangles(t, 0);
            m.RecalculateNormals();
            m.RecalculateBounds();
        }
    }
}
