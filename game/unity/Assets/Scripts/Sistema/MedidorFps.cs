using UnityEngine;

namespace Nbp
{
    /// <summary>
    /// Mide los cuadros por segundo reales y los escribe en el log de Android (adb logcat) cada 2 s.
    /// En builds de desarrollo también los muestra en pantalla.
    /// </summary>
    public class MedidorFps : MonoBehaviour
    {
        float acumulado;
        int cuadros;
        float peor;
        string texto = "";

        /// Últimos valores medidos (ventana de 2 s), para los recorridos automáticos.
        public static float Fps { get; private set; }
        public static float PeorMs { get; private set; }

        void Update()
        {
            float dt = Time.unscaledDeltaTime;
            acumulado += dt;
            cuadros++;
            if (dt > peor) peor = dt;
            if (acumulado >= 2f)
            {
                float fps = cuadros / acumulado;
                Fps = fps;
                PeorMs = peor * 1000f;
                texto = $"{fps:F0} fps · peor {peor * 1000f:F0} ms · {CalidadDispositivo.Nombres[CalidadDispositivo.Nivel]}";
                Debug.Log($"[NBP] fps={fps:F1} peorMs={peor * 1000f:F0} nivel={CalidadDispositivo.Nombres[CalidadDispositivo.Nivel]}");
                acumulado = 0;
                cuadros = 0;
                peor = 0;
            }
        }

        void OnGUI()
        {
            if (!Debug.isDebugBuild) return;   // en la versión final solo va al log
            var estilo = new GUIStyle(GUI.skin.label) { fontSize = Mathf.RoundToInt(Screen.height * 0.035f) };
            estilo.normal.textColor = Color.white;
            var safe = Screen.safeArea;
            GUI.Box(new Rect(safe.x + 20, Screen.height - safe.yMax + 20, Screen.width * 0.42f, estilo.fontSize * 1.8f), GUIContent.none);
            GUI.Label(new Rect(safe.x + 34, Screen.height - safe.yMax + 26, Screen.width * 0.42f, estilo.fontSize * 1.6f), texto, estilo);
        }
    }
}
