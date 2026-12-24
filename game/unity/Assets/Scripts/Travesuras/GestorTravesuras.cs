using System.Collections.Generic;
using UnityEngine;

namespace Nbp
{
    /// <summary>
    /// Recibe cada travesura y le pregunta a cada testigo si se dio cuenta (al azar, con las reglas de
    /// <see cref="Testigos"/>). También guarda las travesuras «en curso» (el grifo abierto) para que
    /// un testigo que pasa cerca pueda descubrirlas.
    /// </summary>
    public class GestorTravesuras : MonoBehaviour
    {
        public static GestorTravesuras I { get; private set; }

        [Tooltip("Ajuste de dirección: 0 = nadie se da cuenta, 1 = normal, 2 = muy atentos")]
        [Range(0, 2)] public float sensibilidad = 1f;

        readonly System.Random azar = new System.Random(System.Environment.TickCount);
        readonly List<System.Func<EventoTravesura?>> enCurso = new();

        void Awake() => I = this;

        public void RegistrarEnCurso(System.Func<EventoTravesura?> fuente) => enCurso.Add(fuente);

        /// Al descargarse una zona, sus travesuras en curso dejan de existir.
        public void QuitarEnCurso(System.Func<EventoTravesura?> fuente) => enCurso.Remove(fuente);

        /// Una travesura acaba de pasar: cada testigo tira su dado.
        public void Reportar(EventoTravesura e)
        {
            SistemaCamaras.I?.Pasa(e);
            foreach (var t in FindObjectsByType<Testigo>())
            {
                if (!t.enabled) continue;           // la intendenta fuera de su turno
                var r = Evaluar(t, e);
                if (r != Deteccion.Nada) t.Reaccionar(r, e);
            }
        }

        /// Un testigo que camina revisa lo que está pasando a su alrededor.
        public Deteccion Revisar(Testigo t, out EventoTravesura evento)
        {
            evento = default;
            foreach (var fuente in enCurso)
            {
                var e = fuente();
                if (e == null) continue;
                var r = Evaluar(t, e.Value, soloVista: true);
                if (r == Deteccion.Visto) { evento = e.Value; return r; }
            }
            return Deteccion.Nada;
        }

        Deteccion Evaluar(Testigo t, EventoTravesura e, bool soloVista = false)
        {
            var o = t.Observador;
            bool linea = t.Ve(e.posicion);
            var r = Testigos.Evaluar(o, e, linea, azar, sensibilidad);
            if (soloVista && r == Deteccion.Oido) r = Deteccion.Nada;
            if (!soloVista || r != Deteccion.Nada)
                Debug.Log($"[NBP] travesura «{e.nombre}» · testigo {t.name} · {Vector3.Distance(o.ojos, e.posicion):F1} m · " +
                          $"línea de vista {(linea ? "sí" : "no")} · resultado {r}");
            return r;
        }
    }
}
