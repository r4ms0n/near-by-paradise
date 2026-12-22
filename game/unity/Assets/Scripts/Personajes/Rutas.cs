using System;
using System.Collections.Generic;
using UnityEngine;

namespace Nbp
{
    /// <summary>
    /// Busca por dónde caminar rodeando muebles y paredes (A* sobre una cuadrícula en el piso). El mapa se revisa al vuelo,
    /// solo alrededor del camino, así que no hay que preparar nada al cambiar un mueble de lugar.
    /// </summary>
    public static class Rutas
    {
        public const float Celda = 0.3f;
        const int MaximoCeldas = 12000;

        /// Camino de a hacia b en el plano. Termina en el punto libre más cercano a b; vacío si no hay por dónde acercarse.
        public static List<Vector3> Buscar(Vector3 a, Vector3 b, Func<Vector3, bool> libre)
        {
            List<Vector3> r = null;
            var pasos = BuscarPorPartes(a, b, libre, c => r = c);
            while (pasos.MoveNext()) { }
            return r;
        }

        /// Lo mismo repartido en varios cuadros, para caminos largos (cruzar el patio) sin dar tirones.
        public static System.Collections.IEnumerator BuscarPorPartes(Vector3 a, Vector3 b, Func<Vector3, bool> libre, Action<List<Vector3>> listo)
        {
            Vector2Int C(Vector3 p) => new(Mathf.RoundToInt((p.x - a.x) / Celda), Mathf.RoundToInt((p.z - a.z) / Celda));
            Vector3 P(Vector2Int c) => new(a.x + c.x * Celda, a.y, a.z + c.y * Celda);
            var meta = C(b);
            float H(Vector2Int c) => Vector2Int.Distance(c, meta);

            var desde = new Dictionary<Vector2Int, Vector2Int>();
            var costo = new Dictionary<Vector2Int, float> { [Vector2Int.zero] = 0 };
            var pasa = new Dictionary<Vector2Int, bool> { [Vector2Int.zero] = true };
            bool Pasa(Vector2Int c) => pasa.TryGetValue(c, out var v) ? v : pasa[c] = libre(P(c));
            var abiertas = new SortedSet<(float f, int orden, Vector2Int c)>(Comparer<(float f, int orden, Vector2Int c)>.Create((x, y) => x.f != y.f ? x.f.CompareTo(y.f) : x.orden.CompareTo(y.orden)));
            int orden = 0;
            abiertas.Add((H(Vector2Int.zero), orden++, Vector2Int.zero));
            var mejor = Vector2Int.zero;
            var cerradas = new HashSet<Vector2Int>();
            while (abiertas.Count > 0 && cerradas.Count < MaximoCeldas)
            {
                if (cerradas.Count % 120 == 119) yield return null;
                var (_, _, c) = abiertas.Min;
                abiertas.Remove(abiertas.Min);
                if (!cerradas.Add(c)) continue;
                if (H(c) < H(mejor)) mejor = c;
                if (c == meta) break;
                for (int dx = -1; dx <= 1; dx++)
                for (int dy = -1; dy <= 1; dy++)
                {
                    if (dx == 0 && dy == 0) continue;
                    var n = c + new Vector2Int(dx, dy);
                    if (cerradas.Contains(n) || !Pasa(n)) continue;
                    // en diagonal no se cortan esquinas
                    if (dx != 0 && dy != 0 && (!Pasa(c + new Vector2Int(dx, 0)) || !Pasa(c + new Vector2Int(0, dy)))) continue;
                    float g = costo[c] + (dx != 0 && dy != 0 ? 1.414f : 1f);
                    if (costo.TryGetValue(n, out var antes) && antes <= g) continue;
                    costo[n] = g;
                    desde[n] = c;
                    abiertas.Add((g + H(n), orden++, n));
                }
            }

            var celdas = new List<Vector2Int>();
            for (var c = mejor; c != Vector2Int.zero; c = desde[c]) celdas.Add(c);
            celdas.Reverse();
            // solo se dejan los puntos donde cambia de dirección
            var camino = new List<Vector3>();
            for (int i = 0; i < celdas.Count; i++)
            {
                var previa = i == 0 ? Vector2Int.zero : celdas[i - 1];
                if (i < celdas.Count - 1 && celdas[i + 1] - celdas[i] == celdas[i] - previa) continue;
                camino.Add(P(celdas[i]));
            }
            listo(camino);
        }

        static readonly Collider[] toca = new Collider[16];

        /// ¿Cabe una persona parada ahí? Las puertas no cuentan (se abren), ni las personas ni los objetos sueltos.
        public static bool HayLugar(Vector3 p)
        {
            int n = Physics.OverlapCapsuleNonAlloc(new Vector3(p.x, 0.42f, p.z), new Vector3(p.x, 1.45f, p.z), 0.24f, toca, ~0, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < n; i++)
            {
                var c = toca[i];
                if (c.attachedRigidbody != null || c is CharacterController) continue;
                if (c.GetComponentInParent<Puerta>() != null || c.GetComponentInParent<Personaje>() != null) continue;
                return false;
            }
            return true;
        }
    }
}
