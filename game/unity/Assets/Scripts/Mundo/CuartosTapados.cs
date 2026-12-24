using System.Collections.Generic;
using UnityEngine;

namespace Nbp
{
    /// <summary>
    /// Estando adentro de un cuarto no se ven los de junto: hay muro. Se dejan de dibujar sus piezas fijas («static_material__cuarto»), que es
    /// lo que más pesa en los salones. Afuera se dibujan todos, porque se ven por las ventanas.
    /// </summary>
    public class CuartosTapados : MonoBehaviour
    {
        /// Cuartos que se comunican por una puerta: se ven uno al otro.
        static readonly string[][] Comunicados = { new[] { "audiovisual", "comedor" }, new[] { "biblioteca", "bano_biblioteca" }, new[] { "alberca", "alberca_entrada", "pozo", "vestidor_maestras", "vestidor_ninas", "vestidor_ninos" } };
        public static bool Activo { get; set; } = true;

        readonly List<(Renderer r, string cuarto)> piezas = new();
        string visto = "?", cargadas = "?";
        bool activo;
        float revisar;

        /// ¿Se puede ver ese cuarto estando en esta sala? null = al aire libre.
        public static bool SeVe(string cuarto, string sala)
        {
            if (sala == null || cuarto == sala || cuarto.StartsWith("calle_")) return true;      // las casas de afuera se asoman sobre la barda
            foreach (var c in Comunicados) if (System.Array.IndexOf(c, cuarto) >= 0 && System.Array.IndexOf(c, sala) >= 0) return true;
            return false;
        }

        void Update()
        {
            revisar -= Time.deltaTime;
            if (revisar > 0f) return;
            revisar = 0.15f;
            var g = GestorZonas.I;
            if (g.Ocupado) return;
            string sala = g.EnInterior ? g.SalaActual.id : null, zonas = g.ZonasCargadas;
            if (sala == visto && zonas == cargadas && activo == Activo) return;
            if (zonas != cargadas)
            {
                piezas.Clear();
                foreach (var r in FindObjectsByType<MeshRenderer>(FindObjectsInactive.Include))
                {
                    int i = r.name.IndexOf("__", System.StringComparison.Ordinal);
                    if (i > 0 && r.name.StartsWith("static_")) piezas.Add((r, r.name.Substring(i + 2)));
                }
            }
            visto = sala; cargadas = zonas; activo = Activo;
            foreach (var (r, cuarto) in piezas) if (r != null) r.enabled = !Activo || SeVe(cuarto, sala);
        }
    }
}
