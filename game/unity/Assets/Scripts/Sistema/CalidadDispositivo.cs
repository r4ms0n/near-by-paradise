using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace Nbp
{
    /// <summary>
    /// Elige el nivel de calidad al arrancar según el teléfono y fija los cuadros por segundo.
    /// Base de referencia: OPPO CPH2205 (Helio P95, ~8 GB, 1080×2400) → nivel Medio a 30 fps.
    /// </summary>
    public class CalidadDispositivo : MonoBehaviour
    {
        [Tooltip("Bajo, Medio, Alto")]
        public UniversalRenderPipelineAsset[] niveles;

        public static int Nivel { get; private set; } = 1;
        public static readonly string[] Nombres = { "Bajo", "Medio", "Alto" };

        void Awake()
        {
            Nivel = Elegir(SystemInfo.systemMemorySize, SystemInfo.processorCount, SystemInfo.graphicsMemorySize, SystemInfo.graphicsDeviceName);
            if (niveles != null && Nivel < niveles.Length && niveles[Nivel] != null)
                UnityEngine.QualitySettings.renderPipeline = niveles[Nivel];

            // 30 fps estables: menos calor y batería. Solo los equipos de nivel alto van a 60.
            QualitySettings.vSyncCount = 0;
            Application.targetFrameRate = Nivel == 2 ? 60 : 30;
            Screen.sleepTimeout = SleepTimeout.NeverSleep;

            Debug.Log($"[NBP] dispositivo={SystemInfo.deviceModel} gpu={SystemInfo.graphicsDeviceName} api={SystemInfo.graphicsDeviceType} " +
                      $"ram={SystemInfo.systemMemorySize}MB cpu={SystemInfo.processorCount} pantalla={Screen.width}x{Screen.height} " +
                      $"nivel={Nombres[Nivel]} fpsObjetivo={Application.targetFrameRate}");
        }

        /// Regla simple y comprobable (ver pruebas). Se afina midiendo en teléfonos reales.
        public static int Elegir(int ramMb, int nucleos, int vramMb, string gpu)
        {
            gpu = (gpu ?? "").ToLowerInvariant();
            bool gpuFuerte = gpu.Contains("adreno (tm) 7") || gpu.Contains("adreno (tm) 8") || gpu.Contains("immortalis") || gpu.Contains("mali-g7") || gpu.Contains("xclipse");
            if (ramMb < 3500 || nucleos < 6) return 0;
            if (ramMb >= 7000 && gpuFuerte) return 2;
            return 1;
        }
    }
}
