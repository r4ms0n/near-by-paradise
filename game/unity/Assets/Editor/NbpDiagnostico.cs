// Renderiza las vistas del recorrido en la Mac, sin compilar ni teléfono: game/unity/nbp.sh previa [filtro]
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace Nbp.EditorTools
{
    public static class NbpDiagnostico
    {
        const string Salida = "Builds/previa";

        public static void Previa()
        {
            var args = System.Environment.GetCommandLineArgs();
            int i = System.Array.IndexOf(args, "-nbpVistas");
            var filtro = i >= 0 && i + 1 < args.Length ? args[i + 1].Split(',').Where(x => x.Length > 0 && x[0] != '-').ToArray() : new string[0];
            Directory.CreateDirectory(Salida);

            EditorSceneManager.OpenScene(NbpKinder.Principal, OpenSceneMode.Single);
            foreach (var s in EditorBuildSettings.scenes.Skip(1)) EditorSceneManager.OpenScene(s.path, OpenSceneMode.Additive);
            var ciclo = Object.FindAnyObjectByType<CicloDiaNoche>();
            var prueba = Object.FindAnyObjectByType<PruebaAutomatica>();
            var cam = ciclo.camara;
            cam.transform.SetParent(null);
            var rt = new RenderTexture(1200, 540, 24, RenderTextureFormat.ARGB32) { antiAliasing = 2 };
            RenderSettings.ambientMode = AmbientMode.Trilight;
            for (int k = 0; k < prueba.vistas.Length; k++)
            {
                var n = prueba.vistas[k].name.Substring("vista_".Length);
                if (filtro.Length > 0 && !filtro.Any(n.Contains)) continue;
                float h = n.Contains("noche") ? 21f : 10f, luz = Sol.Luz(h);
                bool dentro = !new[] { "entrada", "patio", "juegos", "pasillo", "noche" }.Any(n.Contains);
                ciclo.sol.transform.rotation = luz > 0.1f ? Quaternion.Euler(Sol.Elevacion(h), Sol.Azimut(h), 0) : Quaternion.Euler(55, 35, 0);
                ciclo.sol.intensity = luz > 0.1f ? 1.25f : 0.22f;
                CicloDiaNoche.Ambiente(luz, 0f, dentro);
                cam.transform.position = prueba.vistas[k].position + Vector3.up * 1.62f;
                cam.transform.LookAt(prueba.mirar[k].position);
                var pedido = new UniversalRenderPipeline.SingleCameraRequest { destination = rt };
                RenderPipeline.SubmitRenderRequest(cam, pedido);
                RenderPipeline.SubmitRenderRequest(cam, pedido);
                RenderTexture.active = rt;
                var tex = new Texture2D(rt.width, rt.height, TextureFormat.RGB24, false);
                tex.ReadPixels(new Rect(0, 0, rt.width, rt.height), 0, 0);
                File.WriteAllBytes($"{Salida}/{n}.jpg", tex.EncodeToJPG(88));
                Debug.Log($"[NBP] previa {n}");
            }
        }
    }
}
