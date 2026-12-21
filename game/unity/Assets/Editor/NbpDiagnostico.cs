// Revisa cómo quedó el modelo importado: posiciones de los puntos de referencia y materiales.
//   Unity -batchmode -projectPath game/unity -executeMethod Nbp.EditorTools.NbpDiagnostico.Revisar -quit
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace Nbp.EditorTools
{
    public static class NbpDiagnostico
    {
        public static void Revisar()
        {
            AssetDatabase.Refresh();
            var bib = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Modelos/biblioteca_pb.fbx");
            if (bib == null) { Debug.LogError("[NBP] No encontré biblioteca_pb.fbx"); return; }
            foreach (var n in new[] { "spawn_jugador", "npc_bibliotecaria", "ruta_rosi_5", "punto_charco", "pc_screen", "tv_pantalla", "puerta_bano", "puerta_entrada_L", "grifo_bano", "bano_letrero_txt" })
            {
                var t = bib.GetComponentsInChildren<Transform>(true).FirstOrDefault(x => x.name == n);
                if (t == null) { Debug.Log($"[NBP] falta {n}"); continue; }
                var r = t.GetComponent<Renderer>();
                Debug.Log($"[NBP] {n}: pos={t.position} rot={t.eulerAngles} escala={t.lossyScale} centro={(r ? r.bounds.center.ToString() : "-")}");
            }
            var mats = bib.GetComponentsInChildren<Renderer>(true).SelectMany(r => r.sharedMaterials).Where(m => m).Distinct().ToList();
            Debug.Log($"[NBP] materiales: {mats.Count} · shader de ejemplo: {mats.FirstOrDefault()?.shader.name} · color de 'muro': " +
                      $"{mats.FirstOrDefault(m => m.name.Contains("muro"))?.color}");
            var cols = bib.GetComponentsInChildren<MeshCollider>(true).Length;
            Debug.Log($"[NBP] colisiones: {cols} · mallas: {bib.GetComponentsInChildren<MeshFilter>(true).Length}");
        }
    }
}
