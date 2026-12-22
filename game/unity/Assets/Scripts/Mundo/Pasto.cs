using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace Nbp
{
    /// <summary>
    /// Pasto con volumen: parches de 2 × 2 m con hojitas (triángulos) dibujados con instancias, solo cerca de la
    /// maestra y dentro de la vista. La densidad depende del nivel de calidad (en Bajo no hay hojitas).
    /// Los parches se ponen solo donde el piso es pasto (se revisa con rayos al arrancar).
    /// </summary>
    public class Pasto : MonoBehaviour
    {
        [Tooltip("Con la textura PastoHoja: degradado de raíz a punta, una columna por tono")]
        public Material materialClaro;
        public Vector2 campoMin, campoMax;
        [Tooltip("Hojitas por parche de 2 × 2 m en Bajo, Medio y Alto")]
        public int[] hojasPorNivel = { 0, 260, 600 };
        [Tooltip("Distancia de dibujo en Bajo, Medio y Alto")]
        public float[] radioPorNivel = { 0f, 14f, 24f };
        const float Celda = 2f;

        Mesh malla;
        readonly List<Matrix4x4> celdasA = new(), celdasB = new();
        Matrix4x4[] lote = new Matrix4x4[1023];
        readonly Plane[] planos = new Plane[6];
        float radio;
        Camera cam;

        public int Celdas => celdasA.Count + celdasB.Count;
        public int Hojas { get; private set; }

        void Start()
        {
            int nivel = Mathf.Clamp(CalidadDispositivo.Nivel, 0, 2);
            Hojas = hojasPorNivel[nivel];
            radio = radioPorNivel[nivel];
            if (Hojas <= 0) { enabled = false; return; }
            cam = Camera.main;
            malla = CrearMalla(Hojas);
            var azar = new System.Random(5);
            for (float x = campoMin.x + Celda / 2; x < campoMax.x; x += Celda)
            for (float z = campoMin.y + Celda / 2; z < campoMax.y; z += Celda)
            {
                if (!EsPasto(x, z, out float y) || !EsPasto(x - 0.9f, z - 0.9f, out _) || !EsPasto(x + 0.9f, z + 0.9f, out _) ||
                    !EsPasto(x - 0.9f, z + 0.9f, out _) || !EsPasto(x + 0.9f, z - 0.9f, out _)) continue;
                var m = Matrix4x4.TRS(new Vector3(x, y, z), Quaternion.Euler(0, azar.Next(4) * 90f, 0), Vector3.one);
                (azar.Next(3) == 0 ? celdasB : celdasA).Add(m);
            }
            Debug.Log($"[NBP] pasto: {Celdas} parches · {Hojas} hojas por parche · radio {radio} m");
        }

        static bool EsPasto(float x, float z, out float y)
        {
            y = 0;
            if (!Physics.Raycast(new Vector3(x, 30f, z), Vector3.down, out var hit, 40f, ~0, QueryTriggerInteraction.Ignore)) return false;
            y = hit.point.y;
            return hit.collider.name.Contains("pasto") && y < 0.1f;
        }

        static Mesh CrearMalla(int hojas)
        {
            var azar = new System.Random(9);
            var v = new List<Vector3>(); var n = new List<Vector3>(); var uv = new List<Vector2>(); var t = new List<int>();
            float R() => (float)azar.NextDouble();
            for (int i = 0; i < hojas; i++)
            {
                var c = new Vector3((R() - 0.5f) * Celda, 0, (R() - 0.5f) * Celda);
                float ang = R() * Mathf.PI * 2, ancho = 0.006f + R() * 0.006f, alto = 0.05f + R() * R() * 0.13f;
                var lado = new Vector3(Mathf.Cos(ang), 0, Mathf.Sin(ang)) * ancho;
                var punta = c + new Vector3((R() - 0.5f) * 0.09f, alto, (R() - 0.5f) * 0.09f);
                int b = v.Count;
                v.Add(c - lado); v.Add(c + lado); v.Add(punta);
                // normales hacia arriba: las hojitas se iluminan como el piso y no parpadean por los dos lados
                n.Add(Vector3.up); n.Add(Vector3.up); n.Add(Vector3.up);
                // tono: casi todo verde, algunas hojas secas
                float q = R(), u = ((q < 0.45f ? 0 : q < 0.8f ? 1 : q < 0.94f ? 2 : 3) + 0.5f) / 4f;
                uv.Add(new Vector2(u, 0.05f)); uv.Add(new Vector2(u, 0.05f)); uv.Add(new Vector2(u, 0.95f));
                t.Add(b); t.Add(b + 2); t.Add(b + 1);
            }
            var m = new Mesh { name = "hojas_pasto" };
            m.SetVertices(v); m.SetNormals(n); m.SetUVs(0, uv); m.SetTriangles(t, 0);
            m.bounds = new Bounds(new Vector3(0, 0.15f, 0), new Vector3(Celda + 0.2f, 0.4f, Celda + 0.2f));
            m.UploadMeshData(true);
            return m;
        }

        void Update()
        {
            if (cam == null) return;
            GeometryUtility.CalculateFrustumPlanes(cam, planos);
            Dibujar(celdasA, materialClaro);
            Dibujar(celdasB, materialClaro);
        }

        void Dibujar(List<Matrix4x4> celdas, Material material)
        {
            var p = cam.transform.position;
            float r2 = radio * radio;
            int k = 0;
            var tam = new Vector3(Celda, 0.5f, Celda);
            for (int i = 0; i < celdas.Count; i++)
            {
                var m = celdas[i];
                var c = new Vector3(m.m03, m.m13, m.m23);
                float dx = c.x - p.x, dz = c.z - p.z;
                if (dx * dx + dz * dz > r2) continue;
                if (!GeometryUtility.TestPlanesAABB(planos, new Bounds(c + Vector3.up * 0.15f, tam))) continue;
                lote[k++] = m;
                if (k == lote.Length) { Enviar(material, k); k = 0; }
            }
            if (k > 0) Enviar(material, k);
        }

        void Enviar(Material material, int cuantos)
        {
            var rp = new RenderParams(material)
            {
                shadowCastingMode = ShadowCastingMode.Off,
                receiveShadows = true,
                worldBounds = new Bounds(cam.transform.position, Vector3.one * (radio * 2f + 4f)),
            };
            Graphics.RenderMeshInstanced(rp, malla, 0, lote, cuantos);
        }
    }
}
