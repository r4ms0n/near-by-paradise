using System.Collections.Generic;
using UnityEngine;

namespace Nbp
{
    /// <summary>
    /// Un hueco en un casillero o gabinete donde cabe una cosa de las que se cargan. Ahí adentro nadie la encuentra. Se acuerda de lo que
    /// guarda aunque su edificio se descargue (no aunque se cierre la app: eso llega con el guardado en el servidor).
    /// </summary>
    public class Escondite : Interactuable
    {
        static readonly Dictionary<string, Agarrable> guardado = new();

        public string id, donde = "el casillero";

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void Olvidar() => guardado.Clear();

        Agarrable Adentro => guardado.TryGetValue(id, out var a) && a != null ? a : null;
        static bool Llenas => Manos.I != null && Manos.I.Cargando != null;

        public override bool Disponible => Llenas || Adentro != null;
        public override string Accion => Llenas ? (Adentro == null ? "Esconder aquí" : "Ya está ocupado") : $"Sacar {Adentro.nombre}";
        public override Gesto Gesto => Llenas ? Gesto.Soltar : Gesto.Tomar;

        public override void Usar(Manos manos)
        {
            var trae = manos.Cargando;
            if (trae != null)
            {
                if (Adentro != null) { Hud.I?.Aviso("Ya no cabe nada más."); return; }
                manos.Soltar();
                // si era de este edificio, que no se vaya con él al descargarse
                trae.transform.SetParent(null);
                UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(trae.gameObject, manos.gameObject.scene);
                trae.gameObject.SetActive(false);
                guardado[id] = trae;
                Hud.I?.Aviso($"Escondiste {trae.nombre} en {donde}.", 2.4f);
                Debug.Log($"[NBP] escondite: {trae.nombre} en {id}");
                return;
            }
            var a = Adentro;
            if (a == null) return;
            guardado.Remove(id);
            a.transform.position = manos.PuntoCarga;
            a.gameObject.SetActive(true);
            manos.Tomar(a);
            Debug.Log($"[NBP] escondite: sacó {a.nombre} de {id}");
        }
    }
}
