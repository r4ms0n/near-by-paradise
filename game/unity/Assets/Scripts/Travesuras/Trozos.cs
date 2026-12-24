using System.Collections.Generic;
using UnityEngine;

namespace Nbp
{
    /// <summary>Pegotes de caricatura: bolitas chuecas y aplastadas que van en el papel café y en el camino que deja.</summary>
    public class Trozos
    {
        const int Vueltas = 7, Pisos = 5;
        readonly List<Vector3> v = new(), n = new();
        readonly List<int> t = new();
        readonly System.Random azar;

        public int Cuantos { get; private set; }

        public Trozos(int semilla) => azar = new System.Random(semilla);

        public float Azar(float a, float b) => a + (float)azar.NextDouble() * (b - a);

        /// Agrega un pegote sobre una superficie con esa normal.
        public void Poner(Vector3 centro, Vector3 normal, float radio)
        {
            var giro = Quaternion.FromToRotation(Vector3.up, normal) * Quaternion.Euler(0, Azar(0, 360), 0);
            var forma = new Vector3(Azar(0.8f, 1.35f), Azar(0.5f, 0.75f), Azar(0.75f, 1.05f)) * radio;
            float chueco = Azar(0, 6);
            int b = v.Count;
            for (int i = 0; i <= Pisos; i++)
            for (int j = 0; j < Vueltas; j++)
            {
                float lat = Mathf.PI * i / Pisos, lon = 2 * Mathf.PI * j / Vueltas;
                var d = new Vector3(Mathf.Sin(lat) * Mathf.Cos(lon), Mathf.Cos(lat), Mathf.Sin(lat) * Mathf.Sin(lon));
                float r = 1f + 0.18f * Mathf.Sin(lon * 2f + chueco) * Mathf.Sin(lat) + 0.10f * Mathf.Sin(lat * 3f + chueco);
                v.Add(centro + giro * Vector3.Scale(d * r, forma));
                n.Add(giro * d);
            }
            for (int i = 0; i < Pisos; i++)
            for (int j = 0; j < Vueltas; j++)
            {
                int p = b + i * Vueltas + j, q = b + i * Vueltas + (j + 1) % Vueltas;
                t.AddRange(new[] { p, q, p + Vueltas, q, q + Vueltas, p + Vueltas });
            }
            Cuantos++;
        }

        public void Malla(Mesh m)
        {
            m.Clear();
            m.SetVertices(v);
            m.SetNormals(n);
            m.SetTriangles(t, 0);
            m.RecalculateBounds();
        }
    }
}
