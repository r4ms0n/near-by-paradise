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
        [Tooltip("El botón del timbre, en el muro")]
        public Transform boton;
        bool dePie, porTocar, presionando;
        public int VecesQueToco { get; private set; }
        public bool Presente => presente;

        protected override string Nombre => "Directora";
        protected override string SituacionPedo => "directora-pedo";
        protected override string SituacionManos => "directora-manos";
        protected override bool Sentada => !dePie;
        protected override float BrazoOcupado => presionando ? 62f : 0f;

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
            if (!presente || Ocupada) return;
            if (porTocar) { porTocar = false; rutina = StartCoroutine(TocarElTimbre()); return; }
            if (jugador == null) return;
            float d = Vector3.Distance(jugador.position, transform.position);
            if (d > 8f) { saludo = false; return; }
            if (d > 4.2f || GestorZonas.I.SalaActual?.id != "direccion") return;
            if (Quejas.Hay) { saludo = true; rutina = StartCoroutine(Regañar()); }
            else if (!saludo) { saludo = true; Decir("directora-saludo"); }
        }

        /// Ya es hora: se levanta a tocarlo (si está regañando, primero termina). Devuelve si está para hacerlo.
        public bool Toca()
        {
            if (!presente) return false;
            return porTocar = true;
        }

        IEnumerator TocarElTimbre()
        {
            var silla = transform.position;
            var frente = transform.rotation;
            dePie = true;
            yield return new WaitForSeconds(0.8f);
            var junto = new Vector3(boton.position.x - 0.46f, silla.y, boton.position.z);
            yield return Caminar(new[] { junto }, 1.0f);
            yield return Encarar(boton.position);
            presionando = true;
            yield return new WaitForSeconds(0.55f);
            VecesQueToco++;
            if (!Energia.Hay(Energia.Timbre)) Decir("directora-sinluz");
            Debug.Log($"[NBP] Directora toca el timbre · {CicloDiaNoche.I.Reloj.Texto}");
            Timbre.I.SonarPorHorario();
            yield return new WaitForSeconds(0.7f);
            presionando = false;
            yield return Caminar(new[] { silla }, 1.0f);
            while (Quaternion.Angle(transform.rotation, frente) > 2f)
            {
                transform.rotation = Quaternion.RotateTowards(transform.rotation, frente, 240f * Time.deltaTime);
                yield return null;
            }
            dePie = false;
            yield return new WaitForSeconds(0.6f);
            rutina = null;
        }

        /// La cacha haciendo algo en su oficina: voltea y se lo dice.
        public void Regañar(string situacion)
        {
            Voltear(jugador.position, 4f);
            Decir(situacion);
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
