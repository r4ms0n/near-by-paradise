using System.Collections;
using System.IO;
using UnityEngine;

namespace Nbp
{
    /// <summary>
    /// Reproductor de DVD de una TV: saca su charola, se traga el disco y lo reproduce. Los discos son los MP4 que trae la app
    /// (StreamingAssets/videos); la lista la llena el armado de la escena. Después vendrán del catálogo de la plataforma.
    /// </summary>
    public class ReproductorDvd : Interactuable
    {
        public Television tv;
        public Transform charola;
        [Tooltip("Rutas dentro de StreamingAssets")]
        public string[] discos;

        const float Sale = 0.125f;
        /// Cuál disco trae puesto; -1 = ninguno.
        public int Puesto { get; private set; } = -1;
        public bool Ocupado { get; private set; }

        /// «videos/mi_cancion-1.mp4» → «Mi cancion 1»
        public static string Titulo(string ruta)
        {
            var n = Path.GetFileNameWithoutExtension(ruta).Replace('_', ' ').Replace('-', ' ').Trim();
            return n.Length == 0 ? "Sin título" : char.ToUpper(n[0]) + n.Substring(1);
        }

        /// El que sigue al cambiar de disco: después del último, se queda vacío (-1).
        public static int Siguiente(int puesto, int cuantos) => puesto + 1 < cuantos ? puesto + 1 : -1;

        public override bool Disponible => !Ocupado && discos != null && discos.Length > 0;
        public override string Accion => Puesto < 0 ? "Poner un DVD" : tv.Reproduciendo ? "Pausar el DVD" : "Seguir viendo el DVD";
        public override string Accion2 => Ocupado || Puesto < 0 ? null : Siguiente(Puesto, discos.Length) >= 0 ? "Cambiar el disco" : "Sacar el disco";
        public override Gesto Gesto => Gesto.Presionar;
        public override Gesto Gesto2 => Gesto.Tomar;

        public override void Usar(Manos manos)
        {
            if (Ocupado) return;
            if (!Energia.HayEn(transform.position)) { Hud.I?.Aviso("No prende: no hay corriente."); return; }
            if (Puesto < 0) StartCoroutine(Cambiar(0));
            else if (tv.Reproduciendo) tv.Pausar();
            else tv.Seguir();
        }

        public override void Usar2(Manos manos)
        {
            if (!Ocupado && Puesto >= 0 && Energia.HayEn(transform.position)) StartCoroutine(Cambiar(Siguiente(Puesto, discos.Length)));
        }

        IEnumerator Cambiar(int cual)
        {
            Ocupado = true;
            tv.Detener();
            yield return Charola(0f, 1f);
            yield return new WaitForSeconds(0.45f);
            yield return Charola(1f, 0f);
            Puesto = cual;
            Ocupado = false;
            if (cual < 0) { Hud.I?.Aviso("Sacaste el disco.", 2f); Debug.Log($"[NBP] DVD {name}: vacío"); yield break; }
            Hud.I?.Aviso($"DVD: {Titulo(discos[cual])}", 2.5f);
            Debug.Log($"[NBP] DVD {name}: {discos[cual]}");
            tv.Poner(discos[cual]);
        }

        IEnumerator Charola(float de, float a)
        {
            AudioSource.PlayClipAtPoint(Sonidos.Charola(), transform.position, 0.5f);
            var dentro = charola.position - Vector3.right * (Sale * de);
            for (float t = 0; t < 1f; t += Time.deltaTime / 0.55f)
            {
                charola.position = dentro + Vector3.right * (Sale * Mathf.Lerp(de, a, Mathf.SmoothStep(0, 1, t)));
                yield return null;
            }
            charola.position = dentro + Vector3.right * (Sale * a);
        }
    }
}
