using UnityEngine;

namespace Nbp
{
    /// <summary>
    /// Graba lo que las cámaras alcancen a ver. Cada mañana la directora revisa la cinta y levanta la queja; además, lo grabado sirve de
    /// prueba si alguien encuentra lo que la maestra dejó.
    /// </summary>
    public class SistemaCamaras : MonoBehaviour
    {
        public static SistemaCamaras I { get; private set; }

        public Grabadora Cinta { get; private set; } = new();
        /// La cámara que la está viendo ahora mismo, si hay.
        public CamaraSeguridad LaVe { get; private set; }
        float antes, mirar;

        void Awake() => I = this;
        void Start() => antes = MemoriaPapel.Ahora;
        public void Restaurar(Grabadora g) { if (g != null) Cinta = g; }

        void Update()
        {
            float ahora = MemoriaPapel.Ahora, desde = antes;
            antes = ahora;
            if (ahora > desde && Grabadora.TocaRevisar(desde, ahora) && Energia.Hay(Energia.Oficinas)) Revisar();
            if (Time.time < mirar) return;
            mirar = Time.time + 0.3f;
            LaVe = Quien(ControladorPrimeraPersona.I.transform.position + Vector3.up * 1.2f);
        }

        static CamaraSeguridad Quien(Vector3 punto)
        {
            foreach (var c in CamaraSeguridad.Todas) if (c.Ve(punto)) return c;
            return null;
        }

        /// Pasó una travesura: ¿la vio alguna cámara, con la maestra a cuadro?
        public void Pasa(EventoTravesura e)
        {
            var c = Quien(ControladorPrimeraPersona.I.transform.position + Vector3.up * 1.2f);
            if (c == null || Vector3.Distance(e.posicion, ControladorPrimeraPersona.I.transform.position) > 4f) return;
            var r = CicloDiaNoche.I.Reloj;
            bool nueva = Cinta.Grabar(new Grabacion
            {
                dia = r.Dia, hora = r.Hora, camara = c.lugar, que = e.nombre, lugar = GestorZonas.I.SalaEn(e.posicion)?.nombre ?? "el patio",
                zona = GestorZonas.I.ZonaEn(e.posicion), punto = e.posicion, grave = e.sucio,
            });
            if (!nueva) return;
            Debug.Log($"[NBP] cámaras: grabado «{e.nombre}» · {c.id}");
            Hud.I?.Aviso("La cámara te grabó…", 2.5f);
        }

        void Revisar()
        {
            var r = Cinta.Revisar();
            if (r.Count == 0) return;
            Debug.Log($"[NBP] cámaras: la directora revisó la cinta · {r.Count} cosas graves");
            Hud.I?.Aviso("La directora vio la grabación de las cámaras.");
            Quejas.Levantar(Motivo.Grabada, r[0].lugar, r[0].zona);        // una sola queja por cinta
        }
    }
}
