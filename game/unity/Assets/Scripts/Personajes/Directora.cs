using System.Collections;
using System.Linq;
using UnityEngine;

namespace Nbp
{
    /// <summary>
    /// La directora (persona real, con su consentimiento). Está en su escritorio en horario de clases. Si hay una queja contra la maestra,
    /// la regaña con una frase según lo que hizo y la manda a limpiar.
    /// </summary>
    public class Directora : Personaje
    {
        public static Directora I { get; private set; }

        Renderer[] cuerpo;
        Collider bulto;
        bool saludo, presente = true;
        public int Regaños { get; private set; }

        protected override string Nombre => "Directora";
        protected override string SituacionPedo => "directora-pedo";
        protected override string SituacionManos => "directora-manos";
        protected override bool Sentada => true;

        protected override void Awake()
        {
            I = this;
            base.Awake();
            testigo.AlDetectar = (d, e) => { if (d == Deteccion.Visto && e.tipo == TipoTravesura.Necesidad) VioAhiMismo(e.posicion); };
            cuerpo = GetComponentsInChildren<Renderer>(true);
            bulto = GetComponent<Collider>();
        }

        protected override void Update()
        {
            base.Update();
            bool toca = Ocupacion.Ahora("direccion") == Gente.SoloMaestros;
            if (toca != presente)
            {
                presente = toca;
                foreach (var r in cuerpo) r.enabled = toca;
                bulto.enabled = testigo.enabled = toca;
            }
            if (!presente || jugador == null || Ocupada) return;
            float d = Vector3.Distance(jugador.position, transform.position);
            if (d > 8f) { saludo = false; return; }
            if (d > 4.2f || GestorZonas.I.SalaActual?.id != "direccion") return;
            if (Quejas.Hay) { saludo = true; rutina = StartCoroutine(Regañar()); }
            else if (!saludo) { saludo = true; Decir("directora-saludo"); }
        }

        IEnumerator Regañar()
        {
            var q = Quejas.Atender();
            Regaños++;
            Voltear(jugador.position, 8f);
            asco = 0.35f;
            float dura = Decir(Quejas.Situacion(q.motivo));
            yield return new WaitForSeconds(Mathf.Max(4.5f, dura + 0.5f));
            asco = 0;
            bool sigue = Evidencias.ALaVista(q.zona).Any(e => e.Queja == q.motivo);
            if (ManosSucias.Hay)                       // con las manos así, primero que se las lave
            {
                Decir("directora-lavese");
                Consecuencias.Imponer("Lávate las manos", Consecuencias.Manos);
            }
            else
            {
                Decir(sigue ? "directora-limpie" : "directora-ya");
                if (sigue) Evidencias.Imponer(q.zona);
            }
            yield return new WaitForSeconds(3f);
            rutina = null;
        }

        /// ¡En su propia oficina!
        void VioAhiMismo(Vector3 donde)
        {
            var e = Evidencias.TodasALaVista.Where(x => x.Queja != null).OrderBy(x => (x.Punto - donde).sqrMagnitude).FirstOrDefault();
            if (e == null || Vigilancia.I.Descubierta(e)) return;
            Vigilancia.I.Marcar(e);
            Quejas.Levantar(e.Queja.Value, "su oficina", e.Zona);
        }
    }
}
