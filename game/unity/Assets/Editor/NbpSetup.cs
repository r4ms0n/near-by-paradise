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

        public static void ConfigureAll()
        {
            ConfigurePlayer();
            CreateRenderTiers();
            AssetDatabase.SaveAssets();
            Debug.Log("[NBP] Configuración lista");
        }

        /// Ajustes de Android: Android 10+, 64 bits, horizontal, Vulkan con OpenGL ES de respaldo.
        static void ConfigurePlayer()
        {
            var android = NamedBuildTarget.Android;
            PlayerSettings.companyName = "Near By Paradise";
            PlayerSettings.productName = "Kinder Anáhuac";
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
                MakeTier("Medio", renderScale: 0.75f, msaa: 2, shadows: true, shadowDistance: 20f),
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
            var asset = AssetDatabase.LoadAssetAtPath<UniversalRenderPipelineAsset>(path);
            if (asset == null)
            {
                var renderer = ScriptableObject.CreateInstance<UniversalRendererData>();
                AssetDatabase.CreateAsset(renderer, rendererPath);
                asset = UniversalRenderPipelineAsset.Create(renderer);
                AssetDatabase.CreateAsset(asset, path);
            }
            // los ajustes se aplican siempre, también a los niveles que ya existían
            asset.renderScale = renderScale;
            asset.msaaSampleCount = msaa;
            asset.supportsHDR = false;
            asset.shadowDistance = shadowDistance;
            asset.shadowNormalBias = 0.3f;          // con 1, el sol se cuela por las esquinas de los cuartos
            asset.shadowCascadeCount = 1;

            var so = new SerializedObject(asset);
            void Set(string prop, bool v)
            {
                var p = so.FindProperty(prop);
                if (p != null) p.boolValue = v;
            }
            void SetInt(string prop, int v)
            {
                var p = so.FindProperty(prop);
                if (p != null) p.intValue = v;
            }
            Set("m_MainLightShadowsSupported", shadows);
            Set("m_AdditionalLightShadowsSupported", false);
            // sombras suaves también en Medio: sin ellas, el borde de la sombra sale en escalera (dientes de sierra)
            Set("m_SoftShadowsSupported", shadows);
            SetInt("m_SoftShadowQuality", name == "Alto" ? 2 : 1);   // 1 = baja (4 muestras), 2 = media
            SetInt("m_MainLightShadowmapResolution", 2048);
            so.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(asset);
            return asset;
        }
    }
}
