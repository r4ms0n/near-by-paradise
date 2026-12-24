using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace Nbp
{
    /// <summary>
    /// Precalienta los shaders al arrancar: dibuja un cuadrito diminuto con cada material del juego frente
    /// a la cámara durante unos cuadros, en cada combinación de luz (día, noche y luz horneada). Así el teléfono compila todo al inicio y no hay tirones después
    /// (por ejemplo, la primera vez que aparece el agua o al cargar una zona).
    /// </summary>
    public class Precalentador : MonoBehaviour
    {
        public Material[] materiales;

        IEnumerator Start()
        {
            var cam = Camera.main;
            if (cam == null || materiales == null) yield break;
            float t = Time.realtimeSinceStartup;
            var piezas = new List<GameObject>();
            for (int i = 0; i < materiales.Length; i++)
            {
                if (materiales[i] == null) continue;
                var q = GameObject.CreatePrimitive(PrimitiveType.Quad);
                Destroy(q.GetComponent<Collider>());
                q.name = "precalentar";
                q.transform.SetParent(cam.transform, false);
                q.transform.localPosition = new Vector3((i % 10 - 5) * 0.002f, (i / 10 - 3) * 0.002f, 0.4f);
                q.transform.localScale = Vector3.one * 0.0015f;
                q.GetComponent<Renderer>().sharedMaterial = materiales[i];
                piezas.Add(q);
            }
            // cada combinación usa un shader distinto: de día (con sombras), de noche (sin sombras) y con luz horneada
            var antes = LightmapSettings.lightmaps;
            var blanco = new Texture2D(4, 4);
            foreach (bool horneada in new[] { false, true })
            {
                if (horneada)
                {
                    LightmapSettings.lightmaps = new[] { new LightmapData { lightmapColor = blanco } };
                    foreach (var q in piezas) q.GetComponent<Renderer>().lightmapIndex = 0;
                }
                foreach (bool sinSombra in new[] { false, true })
                {
                    CicloDiaNoche.SinSombras = sinSombra;
                    yield return null;
                    yield return new WaitForEndOfFrame();
                }
            }
            CicloDiaNoche.SinSombras = false;
            LightmapSettings.lightmaps = antes;
            foreach (var q in piezas) Destroy(q);
            Destroy(blanco);
            Debug.Log($"[NBP] precalentados {piezas.Count} materiales en {(Time.realtimeSinceStartup - t) * 1000f:F0} ms");
        }
    }
}
