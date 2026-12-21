// Configuración del proyecto Unity de la biblioteca 3D, hecha por código para que sea reproducible.
// Se ejecuta desde la terminal:
//   Unity -batchmode -projectPath game/unity -buildTarget Android -executeMethod Nbp.EditorTools.NbpSetup.ConfigureAll -quit
using System.IO;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;

namespace Nbp.EditorTools
{
    public static class NbpSetup
    {
        public const string AppId = "com.nearbyparadise.biblioteca";
        const string SettingsDir = "Assets/Settings";
        const string ScenesDir = "Assets/Scenes";
        public const string TestScene = ScenesDir + "/Prueba.unity";

        public static void ConfigureAll()
        {
            ConfigurePlayer();
            var tiers = CreateRenderTiers();
            CreateTestScene(tiers);
            AssetDatabase.SaveAssets();
            Debug.Log("[NBP] Configuración lista");
        }

        /// Ajustes de Android: Android 10+, 64 bits, horizontal, Vulkan con OpenGL ES de respaldo.
        static void ConfigurePlayer()
        {
            var android = NamedBuildTarget.Android;
            PlayerSettings.companyName = "Near By Paradise";
            PlayerSettings.productName = "Biblioteca NBP";
            PlayerSettings.bundleVersion = "0.1.0";
            PlayerSettings.Android.bundleVersionCode = 1;
            PlayerSettings.SetApplicationIdentifier(android, AppId);

            PlayerSettings.Android.minSdkVersion = AndroidSdkVersions.AndroidApiLevel29;
            PlayerSettings.Android.targetSdkVersion = AndroidSdkVersions.AndroidApiLevelAuto;
            PlayerSettings.SetScriptingBackend(android, ScriptingImplementation.IL2CPP);
            PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARM64;

            // El Helio P95 usa una GPU PowerVR: Vulkan primero y OpenGL ES 3 de respaldo.
            PlayerSettings.SetUseDefaultGraphicsAPIs(BuildTarget.Android, false);
            PlayerSettings.SetGraphicsAPIs(BuildTarget.Android, new[] { GraphicsDeviceType.Vulkan, GraphicsDeviceType.OpenGLES3 });
            PlayerSettings.colorSpace = ColorSpace.Linear;

            // Solo horizontal (cualquiera de los dos lados), pantalla completa respetando la cámara frontal.
            PlayerSettings.defaultInterfaceOrientation = UIOrientation.AutoRotation;
            PlayerSettings.allowedAutorotateToLandscapeLeft = true;
            PlayerSettings.allowedAutorotateToLandscapeRight = true;
            PlayerSettings.allowedAutorotateToPortrait = false;
            PlayerSettings.allowedAutorotateToPortraitUpsideDown = false;
            PlayerSettings.Android.renderOutsideSafeArea = true;

            EditorUserBuildSettings.androidBuildSubtarget = MobileTextureSubtarget.ASTC;

            // Los mensajes normales sin traza de pila: log más limpio y un poco menos de trabajo en el teléfono.
            PlayerSettings.SetStackTraceLogType(LogType.Log, StackTraceLogType.None);
            PlayerSettings.SetStackTraceLogType(LogType.Warning, StackTraceLogType.None);

            // Solo el Input System nuevo (táctil y teclado de pruebas en el editor).
            var player = Unsupported.GetSerializedAssetInterfaceSingleton("PlayerSettings");
            var so = new SerializedObject(player);
            var input = so.FindProperty("activeInputHandler");
            if (input != null)
            {
                input.intValue = 1;
                so.ApplyModifiedPropertiesWithoutUndo();
            }
        }

        /// Tres niveles de calidad (bajo, medio, alto). El juego elige uno al arrancar según el teléfono.
        static UniversalRenderPipelineAsset[] CreateRenderTiers()
        {
            Directory.CreateDirectory(SettingsDir);
            var tiers = new[]
            {
                MakeTier("Bajo", renderScale: 0.6f, msaa: 1, shadows: false, shadowDistance: 0f),
                MakeTier("Medio", renderScale: 0.75f, msaa: 2, shadows: true, shadowDistance: 18f),
                MakeTier("Alto", renderScale: 1f, msaa: 4, shadows: true, shadowDistance: 35f),
            };
            GraphicsSettings.defaultRenderPipeline = tiers[1];
            QualitySettings.renderPipeline = tiers[1];
            return tiers;
        }

        static UniversalRenderPipelineAsset MakeTier(string name, float renderScale, int msaa, bool shadows, float shadowDistance)
        {
            var path = $"{SettingsDir}/URP-{name}.asset";
            var rendererPath = $"{SettingsDir}/URP-{name}-Renderer.asset";
            var existing = AssetDatabase.LoadAssetAtPath<UniversalRenderPipelineAsset>(path);
            if (existing != null) return existing;

            var renderer = ScriptableObject.CreateInstance<UniversalRendererData>();
            AssetDatabase.CreateAsset(renderer, rendererPath);
            var asset = UniversalRenderPipelineAsset.Create(renderer);
            asset.renderScale = renderScale;
            asset.msaaSampleCount = msaa;
            asset.supportsHDR = false;
            asset.shadowDistance = shadowDistance;
            asset.shadowCascadeCount = 1;
            AssetDatabase.CreateAsset(asset, path);

            var so = new SerializedObject(asset);
            void Set(string prop, bool v)
            {
                var p = so.FindProperty(prop);
                if (p != null) p.boolValue = v;
            }
            Set("m_MainLightShadowsSupported", shadows);
            Set("m_AdditionalLightShadowsSupported", false);
            Set("m_SoftShadowsSupported", shadows && name == "Alto");
            so.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(asset);
            return asset;
        }

        /// Escena de prueba: piso, cubos de colores que giran y medidor de fps (para validar el teléfono).
        static void CreateTestScene(UniversalRenderPipelineAsset[] tiers)
        {
            Directory.CreateDirectory(ScenesDir);
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            var lit = Shader.Find("Universal Render Pipeline/Lit");
            Material Mat(string hex)
            {
                ColorUtility.TryParseHtmlString(hex, out var c);
                var m = new Material(lit) { color = c };
                AssetDatabase.CreateAsset(m, $"{SettingsDir}/Prueba-{hex.TrimStart('#')}.mat");
                return m;
            }

            var cam = new GameObject("Camara", typeof(Camera), typeof(AudioListener));
            cam.transform.SetPositionAndRotation(new Vector3(0, 3.5f, -9f), Quaternion.Euler(15, 0, 0));
            cam.GetComponent<Camera>().backgroundColor = new Color(0.66f, 0.86f, 0.98f);
            cam.GetComponent<Camera>().clearFlags = CameraClearFlags.SolidColor;

            var sun = new GameObject("Sol", typeof(Light));
            var light = sun.GetComponent<Light>();
            light.type = LightType.Directional;
            light.shadows = LightShadows.Soft;
            light.intensity = 1.6f;
            sun.transform.rotation = Quaternion.Euler(50, -30, 0);

            var floor = GameObject.CreatePrimitive(PrimitiveType.Plane);
            floor.name = "Piso";
            floor.transform.localScale = new Vector3(3, 1, 3);
            floor.GetComponent<Renderer>().sharedMaterial = Mat("#86C96B");

            string[] colors = { "#3DA5F5", "#FFC93C", "#FF6B6B", "#5BC17F", "#A78BFA", "#FF9F45" };
            for (int i = 0; i < 24; i++)
            {
                var cube = GameObject.CreatePrimitive(i % 3 == 0 ? PrimitiveType.Sphere : PrimitiveType.Cube);
                cube.name = $"Figura_{i}";
                float a = i / 24f * Mathf.PI * 2;
                cube.transform.position = new Vector3(Mathf.Cos(a) * 6, 0.8f + (i % 4) * 0.6f, Mathf.Sin(a) * 6 + 2);
                cube.GetComponent<Renderer>().sharedMaterial = AssetDatabase.LoadAssetAtPath<Material>($"{SettingsDir}/Prueba-{colors[i % colors.Length].TrimStart('#')}.mat")
                                                                ?? Mat(colors[i % colors.Length]);
                cube.AddComponent<Nbp.Girar>().velocidad = 30 + i * 4;
            }

            var sistema = new GameObject("Sistema");
            var calidad = sistema.AddComponent<Nbp.CalidadDispositivo>();
            calidad.niveles = tiers;
            sistema.AddComponent<Nbp.MedidorFps>();

            EditorSceneManager.SaveScene(scene, TestScene);
            // la escena de prueba solo es la principal si todavía no existe la biblioteca
            if (EditorBuildSettings.scenes.Length == 0)
                EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(TestScene, true) };
        }
    }
}
