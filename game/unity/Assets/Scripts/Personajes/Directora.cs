using System.Collections;
using System.Linq;
using UnityEngine;

namespace Nbp
{
    /// <summary>
    /// La directora (persona real, con su consentimiento). Está en su escritorio en horario de clases. Si hay una queja contra la maestra,
    /// la regaña con una frase según lo que hizo y la manda a limpiar. Dos veces al día puede salir a ver que cada maestra esté con su grupo.
    /// Vive en la escena principal, para poder caminar por el patio aunque su oficina esté descargada.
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
        [Tooltip("De su silla a la puerta de la oficina y al patio")]
        public Transform[] salida;
        [Tooltip("Dónde se para frente a cada salón, y sus puertas")]
        public Transform[] salones, puertas;
        bool dePie, porTocar, presionando, seVe = true, laVioAfuera;
        public int VecesQueToco { get; private set; }
        public bool DeRonda { get; private set; }
        public int RondasHechas { get; private set; }
        /// Está ahí de verdad: en su horario y sin andar de ronda.
        public bool EnSuOficina => presente && !DeRonda && !EnJunta;
        /// En la cabecera de la sala de maestras.
        public bool EnJunta { get; private set; }
        static int ultimaJunta = -1;
        [Tooltip("De la puerta de la sala de maestras a su silla")]
        public Transform[] junta;
        /// Ya le dijo que tome una toalla de su gabinete.
        public bool PrestaSuGabinete { get; private set; }
        /// A las demás pruebas no les conviene que ande caminando.
        public static bool RondaEnPruebas { get; set; }
        static int ultimaRonda = -1;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void Olvidar() { ultimaRonda = ultimaJunta = -1; RondaEnPruebas = false; }

        protected override string Nombre => "Directora";
        /// Es la autoridad: se aguanta.
        protected override bool SePuedeVoltear => false;
        protected override string SituacionPedo => "directora-pedo";
        protected override string SituacionManos => "directora-manos";
        protected override bool Sentada => !dePie;
        protected override bool SinPose => !seVe;
        /// Pesada y mandona: pasos cortos, se carga de un lado al otro y nunca corre.
        static readonly Andares Modo = new() { zancada = 0.82f, braceo = 0.85f, codo = 7f, inclina = 0f, barbilla = 2f, hombros = 7f, levanta = 0.8f, peso = 0.030f, prisa = 0.94f, mira = 20f, ademanes = new[] { Ademan.Reloj } };
        protected override Andares Paso => Modo;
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
            var reloj = CicloDiaNoche.I.Reloj;
            bool toca = Ocupacion.Ahora("direccion") == Gente.SoloMaestros || EnJunta || Agenda.EnJunta(reloj.Hora, reloj.FinDeSemana);
            if (toca != presente)
            {
                presente = toca;
                bulto.enabled = testigo.enabled = toca;
            }
            // sentada en una oficina que no está cargada no hay nada que dibujar
            bool ver = presente && (DeRonda || EnJunta || GestorZonas.I.Cargada("administracion"));
            if (ver != seVe) { seVe = ver; foreach (var r in cuerpo) r.enabled = ver; }
            if (!VidaMaestra.I.Expediente.ConPermiso(MemoriaPapel.Ahora)) PrestaSuGabinete = false;
            if (!presente || Ocupada) return;
            if (Agenda.EnJunta(reloj.Hora, reloj.FinDeSemana) && ultimaJunta != reloj.Dia && junta != null && junta.Length > 0) { ultimaJunta = reloj.Dia; rutina = StartCoroutine(IrALaJunta()); return; }
            if (TocaRonda()) { rutina = StartCoroutine(Ronda()); return; }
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
            if (!EnSuOficina || !GestorZonas.I.Cargada("administracion")) return false;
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
            yield return Girar(frente);
            dePie = false;
            yield return new WaitForSeconds(0.6f);
            rutina = null;
        }

        // ------------------------------------------------------------ la junta

        /// Se sienta en la cabecera, habla de más y se regresa cuando acaba.
        IEnumerator IrALaJunta()
        {
            var silla = transform.position;
            var frente = transform.rotation;
            EnJunta = dePie = true;
            Debug.Log($"[NBP] Directora: va a la junta · {CicloDiaNoche.I.Reloj.Texto}");
            yield return new WaitForSeconds(0.6f);
            yield return Caminar(salida.Select(t => t.position).ToArray(), 1.4f, cerrarAlFinal: true);
            yield return IrPorElPatio(junta[0].position, 1.5f);
            yield return Caminar(junta.Skip(1).Select(t => t.position).ToArray(), 1.3f);
            yield return Encarar(junta[^1].position + junta[^1].forward * 2f);
            while (Agenda.EnJunta(CicloDiaNoche.I.Reloj.Hora, CicloDiaNoche.I.Reloj.FinDeSemana))
            {
                if (SeOye) Decir("directora-junta");
                for (float t = Random.Range(9f, 14f); t > 0f && Agenda.EnJunta(CicloDiaNoche.I.Reloj.Hora, CicloDiaNoche.I.Reloj.FinDeSemana); t -= Time.deltaTime) yield return null;
            }
            yield return Caminar(junta.Reverse().Skip(1).Select(t => t.position).ToArray(), 1.3f, cerrarAlFinal: true);
            yield return IrPorElPatio(salida[^1].position, 1.5f);
            yield return Caminar(salida.Reverse().Skip(1).Select(t => t.position).Append(silla).ToArray(), 1.3f, cerrarAlFinal: true);
            yield return Girar(frente);
            EnJunta = dePie = false;
            Debug.Log($"[NBP] Directora: termina la junta · {CicloDiaNoche.I.Reloj.Texto}");
            rutina = null;
        }

        // ------------------------------------------------------------ la ronda

        bool pedida;
        /// Se oye un escándalo en el salón de la que juega: sale a ver, aunque no le toque.
        public void IrAVer() => pedida = true;

        bool TocaRonda()
        {
            if (PruebaAutomatica.EnPrueba && !RondaEnPruebas) return false;
            var r = CicloDiaNoche.I.Reloj;
            if (pedida) { pedida = false; return r.Periodo == Periodo.Clases; }
            for (int k = 0; k < Supervision.Rondas; k++)
            {
                if (ultimaRonda >= r.Dia * 10 + k || !Supervision.Toca(r.Dia, k, r.Hora, r.FinDeSemana)) continue;
                ultimaRonda = r.Dia * 10 + k;
                return true;
            }
            return false;
        }

        /// Sale de su oficina, se asoma a cada salón y regresa.
        IEnumerator Ronda()
        {
            var silla = transform.position;
            var frente = transform.rotation;
            DeRonda = dePie = true;
            laVioAfuera = false;
            Debug.Log($"[NBP] Directora: sale a su ronda · {CicloDiaNoche.I.Reloj.Texto}");
            yield return new WaitForSeconds(0.8f);
            yield return Caminar(salida.Select(t => t.position).ToArray(), 1.25f, cerrarAlFinal: true);
            for (int i = salones.Length - 1; i >= 0; i--)                    // del más cercano al del fondo
            {
                yield return IrPorElPatio(salones[i].position, 1.45f);
                yield return Encarar(puertas[i].position + Vector3.back * 2f);
                var puerta = puertas[i].GetComponent<Puerta>();
                bool estaba = puerta.Abierta;
                puerta.Abrir();
                yield return new WaitForSeconds(0.7f);
                if (salones[i].name == Supervision.Salon + "_afuera") Revisar();
                yield return MirarAlrededor(1.8f);
                if (!estaba) puerta.Cerrar();
            }
            yield return IrPorElPatio(salida[^1].position, 1.45f);
            yield return Caminar(salida.Reverse().Skip(1).Select(t => t.position).Append(silla).ToArray(), 1.25f, cerrarAlFinal: true);
            yield return Girar(frente);
            dePie = DeRonda = false;
            RondasHechas++;
            Debug.Log($"[NBP] Directora: termina su ronda · {CicloDiaNoche.I.Reloj.Texto}");
            yield return new WaitForSeconds(0.6f);
            rutina = null;
        }

        /// ¿Está la maestra con su grupo? Si ya no hay clases, no cuenta.
        void Revisar()
        {
            var e = VidaMaestra.I.Expediente;
            if (CicloDiaNoche.I.Reloj.Periodo != Periodo.Clases || !Grupos.MiGrupoEnSuSalon) return;      // si su grupo anda en otra parte, aquí no hay nada que ver
            bool esta = GestorZonas.I.SalaActual?.id == Supervision.Salon, permiso = e.ConPermiso(MemoriaPapel.Ahora);
            Debug.Log($"[NBP] ronda: en su salón {esta} · con permiso {permiso} · faltas {e.faltasHoy}");
            if (!esta && permiso) { Hud.I?.Aviso("La directora pasó a tu salón. Tenías permiso, así que no cuenta.", 4f); return; }
            e.Ronda(esta);
            Decir(esta ? "directora-ronda" : "directora-falta");
            if (!esta) Hud.I?.Aviso(e.faltasHoy == 1 ? "La directora pasó a tu salón y no estabas: hoy te pagan la mitad." : "Otra vez no estabas con tu grupo: hoy no te pagan.", 4.5f);
        }

        /// Si se la topa afuera en horas de clase, se lo dice.
        protected override void AlCaminar()
        {
            if (!DeRonda || laVioAfuera || CicloDiaNoche.I.Reloj.Periodo != Periodo.Clases) return;
            if (GestorZonas.I.EnInterior || VidaMaestra.I.Expediente.ConPermiso(MemoriaPapel.Ahora)) return;
            if (Vector3.Distance(jugador.position, transform.position) > 9f || !EnSuVista(jugador.position + Vector3.up * 1.1f)) return;
            laVioAfuera = true;
            Decir("directora-fuera");
        }

        IEnumerator Girar(Quaternion meta)
        {
            while (Quaternion.Angle(transform.rotation, meta) > 2f)
            {
                transform.rotation = Quaternion.RotateTowards(transform.rotation, meta, 240f * Time.deltaTime);
                yield return null;
            }
        }

        public void DarPermiso(Razon razon, string situacion)
        {
            float hasta = MemoriaPapel.Ahora + Permisos.Horas(razon);
            VidaMaestra.I.Expediente.DarPermiso(hasta);
            PrestaSuGabinete = razon == Razon.Toalla;
            Regañar(situacion);
            Hud.I?.Aviso($"Tienes permiso hasta las {Hud.Hora(hasta)}.{(PrestaSuGabinete ? " Hay toallas en su primer gabinete." : "")}", 4.5f);
        }

        /// Si es ella quien lo nota, además la manda a arreglarlo con permiso.
        public override void NotarOlor(Vector3 donde, bool porLaToalla)
        {
            base.NotarOlor(donde, porLaToalla);
            DarPermiso(porLaToalla ? Razon.Toalla : Razon.Limpiarse, porLaToalla ? "directora-toalla" : "directora-olor");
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
