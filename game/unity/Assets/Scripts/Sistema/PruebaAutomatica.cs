using System.Collections;
using System.Linq;
using UnityEngine;

namespace Nbp
{
    /// <summary>
    /// Recorridos automáticos para probar en el teléfono desde la Mac, sin jugar a mano.
    /// Solo se activan si la app se abre con un parámetro (un usuario normal nunca lo ve):
    ///   adb shell am start -n com.nearbyparadise.biblioteca/com.unity3d.player.UnityPlayerGameActivity --es nbpPrueba travesura --es nbpSens 2
    /// Escenarios: travesura, tv, objetos. Todo se reporta en el log con la etiqueta [NBP] prueba.
    /// </summary>
    public class PruebaAutomatica : MonoBehaviour
    {
        IEnumerator Start()
        {
            var escenario = Leer("nbpPrueba");
            if (string.IsNullOrEmpty(escenario)) yield break;
            if (float.TryParse(Leer("nbpSens"), System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out var sens))
                GestorTravesuras.I.sensibilidad = sens;
            Log($"inicia «{escenario}» · sensibilidad {GestorTravesuras.I.sensibilidad}");
            yield return new WaitForSeconds(2f);
            switch (escenario)
            {
                case "travesura": yield return Travesura(); break;
                case "tv": yield return Tv(); break;
                case "objetos": yield return Objetos(); break;
                default: Log("escenario desconocido"); break;
            }
            Log("termina");
        }

        static void Log(string m) => Debug.Log($"[NBP] prueba: {m}");
        static ControladorPrimeraPersona Maestra => ControladorPrimeraPersona.I;
        static Manos Manos => Manos.I;

        IEnumerator Travesura()
        {
            var grifo = Grifo.I;
            Maestra.Teleportar(grifo.transform.position + new Vector3(1.05f, -grifo.transform.position.y, 0), grifo.transform.position + Vector3.up * 0.12f);
            yield return new WaitForSeconds(1f);
            Log($"frente al lavabo · acción disponible: «{Manos.TextoAccion}»");
            Manos.Accion();
            Log($"grifo abierto: {grifo.Abierto}");
            yield return new WaitForSeconds(9f);
            Log($"charco existe: {grifo.Charco.Existe} · radio {grifo.Charco.Radio:F2} m");

            // salir del baño, pisando el charco (huellas), y cerrar la puerta
            var puerta = FindObjectsByType<Puerta>(FindObjectsSortMode.None).First(p => p.name == "puerta_bano");
            Maestra.Teleportar(grifo.Charco.transform.position + Vector3.right * 0.2f, puerta.transform.position);
            yield return new WaitForSeconds(0.5f);
            var fuera = puerta.transform.position + new Vector3(3f, -puerta.transform.position.y, 0.8f);
            Maestra.Teleportar(fuera, Rosi.I.transform.position + Vector3.up * 1.5f);
            Log($"huellas recientes: {Huellas.I.Recientes} · puerta del baño abierta: {puerta.Abierta}");

            float limite = Time.time + 75f;
            while (Time.time < limite && Consecuencias.Pendiente == null && grifo.Abierto) yield return new WaitForSeconds(1f);
            Log($"tras esperar: grifo abierto {grifo.Abierto} · consecuencia «{Consecuencias.Pendiente}» · Rosi ocupada {Rosi.I.Ocupada}");
            while (Rosi.I.Ocupada && Time.time < limite + 30f) yield return new WaitForSeconds(1f);

            // limpiar el charco
            Maestra.Teleportar(grifo.Charco.transform.position + new Vector3(1.4f, -grifo.Charco.transform.position.y, 0), grifo.Charco.transform.position);
            yield return new WaitForSeconds(0.6f);
            Log($"acción frente al charco: «{Manos.TextoAccion}»");
            for (int i = 0; i < 4 && grifo.Charco.Existe; i++) { Manos.Accion(); yield return new WaitForSeconds(0.4f); }
            Log($"charco limpio: {!grifo.Charco.Existe} · estrellas {Consecuencias.Estrellas} · consecuencia «{Consecuencias.Pendiente}»");
        }

        IEnumerator Tv()
        {
            var tv = FindAnyObjectByType<Television>();
            var b = tv.GetComponent<Renderer>().bounds;
            Maestra.Teleportar(new Vector3(b.center.x + 2.2f, 0, b.center.z), b.center);
            yield return new WaitForSeconds(1f);
            Log($"frente a la TV · acción: «{Manos.TextoAccion}»");
            Manos.Accion();
            yield return new WaitForSeconds(3f);
            Log($"video reproduciendo: {tv.Video.isPlaying} · tiempo {tv.Video.time:F1} s · acción: «{Manos.TextoAccion}»");
            Manos.Accion();
            yield return new WaitForSeconds(4f);
            Log($"pantalla completa · reproduciendo {tv.Video.isPlaying} · tiempo {tv.Video.time:F1} s");
        }

        IEnumerator Objetos()
        {
            var pelota = FindObjectsByType<Agarrable>(FindObjectsSortMode.None).First(a => a.nombre == "la pelota");
            var p = pelota.transform.position;
            Maestra.Teleportar(p + new Vector3(0, -p.y, -1.3f), p);
            yield return new WaitForSeconds(1f);
            Log($"pelota en {p} · maestra en {Maestra.transform.position} mirando {Manos.camara.transform.forward} · acción: «{Manos.TextoAccion}»");
            var rayo = Manos.camara.ViewportPointToRay(new Vector3(0.5f, 0.5f));
            foreach (var h in Physics.RaycastAll(rayo, 4f, ~0, QueryTriggerInteraction.Collide))
                Log($"rayo choca con «{h.collider.name}» ({h.collider.GetType().Name}) a {h.distance:F2} m");
            Log($"cámara en {Manos.camara.transform.position}");
            Manos.Accion();
            yield return new WaitForSeconds(1f);
            Log($"cargando: {(Manos.Cargando ? Manos.Cargando.nombre : "nada")} · acción: «{Manos.TextoAccion}»");
            var antes = pelota.transform.position;
            Manos.Lanzar();
            yield return new WaitForSeconds(0.15f);
            Log($"lanzada a {pelota.Cuerpo.linearVelocity.magnitude:F1} m/s");
            yield return new WaitForSeconds(2.5f);
            Log($"recorrió {Vector3.Distance(antes, pelota.transform.position):F1} m");
        }

        static string Leer(string clave)
        {
#if UNITY_ANDROID && !UNITY_EDITOR
            try
            {
                using var jugador = new AndroidJavaClass("com.unity3d.player.UnityPlayer");
                using var actividad = jugador.GetStatic<AndroidJavaObject>("currentActivity");
                using var intent = actividad.Call<AndroidJavaObject>("getIntent");
                return intent.Call<string>("getStringExtra", clave);
            }
            catch (System.Exception e)
            {
                Debug.LogWarning($"[NBP] prueba: no pude leer {clave}: {e.Message}");
                return null;
            }
#else
            var args = System.Environment.GetCommandLineArgs();
            int i = System.Array.IndexOf(args, "-" + clave);
            return i >= 0 && i + 1 < args.Length ? args[i + 1] : null;
#endif
        }
    }
}
