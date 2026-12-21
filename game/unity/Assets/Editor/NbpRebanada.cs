// Arma la escena jugable de la biblioteca por código (reproducible; no se edita a mano).
//   Unity -batchmode -projectPath game/unity -buildTarget Android -executeMethod Nbp.EditorTools.NbpRebanada.Crear -quit
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;

namespace Nbp.EditorTools
{
    public static class NbpRebanada
    {
        public const string Escena = "Assets/Scenes/Biblioteca.unity";
        const string Mats = "Assets/Settings/Juego";
        static GameObject biblioteca;

        public static void Crear()
        {
            Directory.CreateDirectory(Mats);
            var escena = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            // ---------------------------------------------------------- ambiente y luz
            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = new Color(1f, 0.97f, 0.9f) * 0.95f;
            RenderSettings.ambientEquatorColor = new Color(0.98f, 0.9f, 0.78f) * 0.8f;
            RenderSettings.ambientGroundColor = new Color(0.75f, 0.62f, 0.48f) * 0.6f;
            RenderSettings.fog = false;

            var luz = new GameObject("Luz").AddComponent<Light>();
            luz.type = LightType.Directional;
            luz.color = new Color(1f, 0.96f, 0.88f);
            luz.intensity = 1.25f;
            luz.shadows = LightShadows.Soft;
            luz.shadowStrength = 0.55f;
            luz.transform.rotation = Quaternion.Euler(62, 28, 0);

            // ---------------------------------------------------------- biblioteca (FBX de Blender)
            biblioteca = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Modelos/biblioteca_pb.fbx"));
            biblioteca.name = "Biblioteca";
            foreach (var r in biblioteca.GetComponentsInChildren<Renderer>())
                if (Regex.IsMatch(r.name, "muro|techo|lampara")) r.shadowCastingMode = ShadowCastingMode.Off;

            // ---------------------------------------------------------- maestra (primera persona)
            var maestra = new GameObject("Maestra");
            maestra.transform.position = T("spawn_jugador").position + Vector3.up * 0.05f;
            var cc = maestra.AddComponent<CharacterController>();
            cc.height = 1.75f; cc.radius = 0.3f; cc.center = new Vector3(0, 0.875f, 0); cc.stepOffset = 0.3f; cc.skinWidth = 0.03f;
            var camGo = new GameObject("Camara") { tag = "MainCamera" };
            camGo.transform.SetParent(maestra.transform, false);
            camGo.transform.localPosition = new Vector3(0, 1.62f, 0);
            var cam = camGo.AddComponent<Camera>();
            cam.nearClipPlane = 0.05f; cam.farClipPlane = 90f; cam.fieldOfView = 62f;
            cam.clearFlags = CameraClearFlags.SolidColor; cam.backgroundColor = new Color(1f, 0.95f, 0.87f);
            camGo.AddComponent<AudioListener>();
            camGo.AddComponent<UniversalAdditionalCameraData>();
            var control = maestra.AddComponent<ControladorPrimeraPersona>();
            control.camara = camGo.transform;
            var manos = maestra.AddComponent<Manos>();
            manos.camara = cam;
            maestra.AddComponent<Huellas>().materialHuella = Lit("Huella", "#24476B", 0.55f, 0.8f);

            // ---------------------------------------------------------- sistemas e interfaz
            var sistema = new GameObject("Sistema");
            sistema.AddComponent<Entrada>();
            sistema.AddComponent<GestorTravesuras>();
            sistema.AddComponent<CalidadDispositivo>().niveles = new[] { "Bajo", "Medio", "Alto" }
                .Select(n => AssetDatabase.LoadAssetAtPath<UniversalRenderPipelineAsset>($"Assets/Settings/URP-{n}.asset")).ToArray();
            sistema.AddComponent<MedidorFps>();
            sistema.AddComponent<PruebaAutomatica>();
            var hud = new GameObject("Hud").AddComponent<Hud>();
            hud.manos = manos;
            hud.controlador = control;
            new GameObject("EventSystem", typeof(EventSystem), typeof(InputSystemUIInputModule));

            // ---------------------------------------------------------- Rosi
            var rosi = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Modelos/bibliotecaria.fbx"));
            rosi.name = "Rosi";
            var npc = T("npc_bibliotecaria").position;
            rosi.transform.position = new Vector3(npc.x, 0f, npc.z);   // en el piso (la tarima era solo de la demo web)
            var cap = rosi.AddComponent<CapsuleCollider>();
            cap.center = new Vector3(0, 1f, 0); cap.height = 2f; cap.radius = 0.35f;
            rosi.AddComponent<Testigo>();
            var r0 = rosi.AddComponent<Rosi>();
            r0.ruta = Enumerable.Range(0, 6).Select(i => T($"ruta_rosi_{i}")).ToArray();
            r0.jugador = maestra.transform;

            // ---------------------------------------------------------- puertas
            Puerta("puerta_entrada_L", -100f, "la puerta");
            Puerta("puerta_entrada_R", 100f, "la puerta");
            Puerta("puerta_bano", 100f, "la puerta del baño");

            // ---------------------------------------------------------- grifo (travesura) y TV
            var grifoGo = T("grifo_bano").gameObject;
            var grifo = grifoGo.AddComponent<Grifo>();
            grifo.salidaAgua = T("salida_agua");
            grifo.puntoCharco = T("punto_charco");
            grifo.materialAgua = Lit("Agua", "#7CC8F8", 0.72f, 0.95f);
            var apuntar = grifoGo.AddComponent<BoxCollider>();   // más fácil de apuntar que la llave sola
            apuntar.center = new Vector3(0.12f, 0.1f, 0); apuntar.size = new Vector3(0.5f, 0.35f, 0.6f);

            var tv = T("tv_pantalla").gameObject.AddComponent<Television>();
            tv.materialPantalla = Unlit("Pantalla TV");

            // ---------------------------------------------------------- objetos con física
            var rebote = new PhysicsMaterial("Rebote") { bounciness = 0.65f, bounceCombine = PhysicsMaterialCombine.Maximum, dynamicFriction = 0.4f };
            AssetDatabase.CreateAsset(rebote, $"{Mats}/Rebote.physicMaterial");
            string[] colores = { "#3DA5F5", "#FFC93C", "#FF6B6B", "#5BC17F", "#A78BFA", "#FF9F45" };
            var p = T("spawn_pelotas").position;
            for (int i = 0; i < 6; i++)
                Objeto($"Pelota_{i}", PrimitiveType.Sphere, p + new Vector3((i % 3) * 0.45f, 0.1f + i / 3 * 0.4f, (i / 3) * 0.4f), Vector3.one * (0.24f + i % 2 * 0.06f),
                    colores[i], "la pelota", 0.25f, rebote);
            p = T("spawn_libros").position;
            for (int i = 0; i < 6; i++)
                Objeto($"Libro_{i}", PrimitiveType.Cube, p + new Vector3(0, i * 0.055f, 0), new Vector3(0.22f, 0.05f, 0.17f), colores[(i + 2) % 6], "el libro", 0.3f, null);
            p = T("spawn_cojines").position;
            for (int i = 0; i < 3; i++)
                Objeto($"Cojin_{i}", PrimitiveType.Cube, p + new Vector3(i * 0.6f, 0, 0), new Vector3(0.5f, 0.18f, 0.45f), colores[(i + 4) % 6], "el cojín", 0.4f, null);
            Objeto("Cubeta", PrimitiveType.Cylinder, T("spawn_cubeta").position, new Vector3(0.34f, 0.18f, 0.34f), "#5BC17F", "la cubeta", 0.8f, null);

            EditorSceneManager.SaveScene(escena, Escena);
            EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(Escena, true) };
            AssetDatabase.SaveAssets();
            Debug.Log("[NBP] Escena de la biblioteca lista: " + Escena);
        }

        static Transform T(string nombre)
        {
            var t = biblioteca.GetComponentsInChildren<Transform>(true).FirstOrDefault(x => x.name == nombre);
            if (t == null) throw new System.Exception($"No encontré «{nombre}» en el modelo de Blender");
            return t;
        }

        static void Puerta(string nodo, float angulo, string nombre)
        {
            var p = T(nodo).gameObject.AddComponent<Puerta>();
            p.anguloAbierta = angulo;
            p.nombre = nombre;
        }

        static void Objeto(string nombre, PrimitiveType tipo, Vector3 pos, Vector3 escala, string color, string etiqueta, float masa, PhysicsMaterial material)
        {
            var go = GameObject.CreatePrimitive(tipo);
            go.name = nombre;
            go.transform.position = pos;
            go.transform.localScale = escala;
            go.GetComponent<Renderer>().sharedMaterial = Lit($"Objeto-{color.TrimStart('#')}", color, 1f, 0.35f);
            if (tipo == PrimitiveType.Cylinder)
            {
                // el cilindro primitivo trae cápsula: para la cubeta va mejor una malla convexa
                Object.DestroyImmediate(go.GetComponent<Collider>());
                go.AddComponent<MeshCollider>().convex = true;
            }
            if (material != null) go.GetComponent<Collider>().sharedMaterial = material;
            var rb = go.AddComponent<Rigidbody>();
            rb.mass = masa;
            rb.interpolation = RigidbodyInterpolation.Interpolate;
            rb.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;
            rb.angularDamping = tipo == PrimitiveType.Sphere ? 0.6f : 0.2f;   // que las pelotas no rueden para siempre
            go.AddComponent<Agarrable>().nombre = etiqueta;
        }

        static Material Lit(string nombre, string hex, float alpha, float suavidad)
        {
            var ruta = $"{Mats}/{nombre}.mat";
            var existente = AssetDatabase.LoadAssetAtPath<Material>(ruta);
            if (existente != null) return existente;
            var m = new Material(Shader.Find("Universal Render Pipeline/Lit"));
            ColorUtility.TryParseHtmlString(hex, out var c);
            c.a = alpha;
            m.SetColor("_BaseColor", c);
            m.SetFloat("_Smoothness", suavidad);
            if (alpha < 1f)
            {
                m.SetFloat("_Surface", 1);
                m.SetFloat("_Blend", 0);
                m.SetOverrideTag("RenderType", "Transparent");
                m.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha);
                m.SetFloat("_DstBlend", (float)BlendMode.OneMinusSrcAlpha);
                m.SetFloat("_ZWrite", 0);
                m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
                m.renderQueue = (int)RenderQueue.Transparent;
            }
            AssetDatabase.CreateAsset(m, ruta);
            return m;
        }

        static Material Unlit(string nombre)
        {
            var ruta = $"{Mats}/{nombre}.mat";
            var existente = AssetDatabase.LoadAssetAtPath<Material>(ruta);
            if (existente != null) return existente;
            var m = new Material(Shader.Find("Universal Render Pipeline/Unlit"));
            AssetDatabase.CreateAsset(m, ruta);
            return m;
        }
    }
}
