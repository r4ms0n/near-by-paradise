using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace Nbp
{
    /// <summary>
    /// Inodoro: jalar la palanca descarga (ver AguaTaza: escurre, remolino, sifón y se vuelve a llenar). Se le puede echar papel, que se moja y se va con la descarga;
    /// si es demasiado, se tapa hasta que la intendenta lo destape. También se puede sacar el papel mojado.
    /// </summary>
    public class Inodoro : Interactuable, IRecibePapel, IEvidencia
    {
        /// Metros de papel que aguanta una descarga.
        public const float MaximoPorDescarga = 3f;
        public static bool SeTapa(float metros) => metros > MaximoPorDescarga;

        [Tooltip("El agua de la taza y la que escurre del borde")]
        public Material superficie, corriente;
        public string zona;
        [Tooltip("Grabación de una descarga real (CC0)")]
        public AudioClip descarga;
        [Tooltip("Dónde está la palanca, para la mano")]
        public Transform palanca;
        [Tooltip("Clausurado: no baja el agua")]
        public bool descompuesto;

        public bool Descargando { get; private set; }
        public int Descargas { get; private set; }
        public bool Tapado { get; private set; }
        public int Papeles => papeles.Count;

        readonly List<PedazoPapel> papeles = new();
        AudioSource sonido;
        AguaTaza agua;

        public Vector3 Punto => transform.position;
        public string Zona => zona;
        public bool Sucio => true;
        public Motivo? Queja => null;
        /// Con llaves adentro, la intendenta no le jala: que las saque su dueña.
        public bool ALaVista => (Tapado || PorDescargar > 0) && !Trampas.TieneLlaves(name);
        /// Cuántas veces hay que jalarle para que se vaya lo que quedó.
        public int PorDescargar { get; private set; }

        void Start()
        {
            sonido = gameObject.AddComponent<AudioSource>();
            sonido.spatialBlend = 1f;
            sonido.rolloffMode = AudioRolloffMode.Linear;
            sonido.maxDistance = 14f;
            sonido.playOnAwake = false;
            Evidencias.Agregar(this);
            if (!descompuesto) agua = AguaTaza.Crear(transform, superficie, corriente);
            if (Trampas.TieneLlaves(name)) { PorDescargar = 1; agua.Tenir(new Color(0.45f, 0.32f, 0.16f, 0.85f)); }      // sigue como la dejó
        }

        void OnDestroy()
        {
            Evidencias.Quitar(this);
            foreach (var p in papeles) if (p != null) p.Limpiar();      // lo que quedó en la taza se va con la zona
        }

        public override bool Disponible => !Descargando;
        bool Urge => Diarrea.Activa && !descompuesto && !Tapado;
        /// Mientras no conoce el manual, un solo toque hace todo: se sienta, se limpia y jala.
        bool DeUna => !Manual.Sabe && SePuedeUsar;
        public override string Accion => Urge ? "¡Siéntate ya!" : DeUna ? "Ir al baño" : "Jalar la palanca";
        public override Gesto Gesto => Urge || DeUna ? Gesto.Ninguno : Gesto.JalarPalanca;
        public override Vector3? PuntoGesto => palanca != null ? palanca.position : null;
        bool CabenLlaves => Trampas.LlavesDe > 0 && PorDescargar > 0 && !descompuesto && !Tapado;
        public override string Accion2 => Descargando ? null : CabenLlaves ? $"Echar las llaves de {Cuenta.NombreDe(Trampas.LlavesDe)}" : Manual.Escondido(this) ? "Meter la mano" : DeUna ? null : papeles.Count > 0 ? "Sacar el papel" : SePuedeUsar ? "Usar la taza" : !descompuesto && Cuerpo.I != null && Cuerpo.I.Sucia ? "Limpiarte" : null;
        bool SePuedeUsar => !descompuesto && !Tapado && PorDescargar == 0 && VidaMaestra.I != null && (VidaMaestra.I.Digestion.Alcanza(EstadoPapel.Pipi) || VidaMaestra.I.Digestion.Alcanza(EstadoPapel.Popo));
        public override Gesto Gesto2 => papeles.Count > 0 || Manual.Escondido(this) ? Gesto.Tomar : Gesto.Ninguno;
        public string AccionPapel => descompuesto ? null : "Echarlo a la taza";

        public override void Usar(Manos manos)
        {
            if (Urge || DeUna) { Usarla(); return; }
            sonido.PlayOneShot(Sonidos.Palanca(), 0.6f);
            if (descompuesto) { Hud.I?.Aviso("No sirve. Hay que echarle agua con la cubeta."); Debug.Log($"[NBP] mueble: {name} descompuesto"); return; }
            if (Tapado) { Hud.I?.Aviso("Está tapado. Lo tiene que destapar la intendenta."); return; }
            if (!CuartoDeMaquinas.HayAgua(transform.position)) { Hud.I?.Aviso($"No baja: {CuartoDeMaquinas.PorQueNoHay(transform.position)}."); Debug.Log($"[NBP] mueble: {name} sin agua"); return; }
            if (SeTapa(papeles.Sum(p => p.Registro.largo))) { Tapar(); return; }
            StartCoroutine(Descargar());
        }

        /// Mete la mano y saca el último papel, ya mojado.
        public override void Usar2(Manos manos)
        {
            if (CabenLlaves) { sonido.PlayOneShot(Sonidos.Chapuzon(), 0.7f); Trampas.I.EcharLlaves(name); return; }
            if (Manual.Escondido(this))
            {
                if (Ocupacion.HayNinosAqui) { Hud.I?.Aviso("Aquí hay niños. Espera a que no haya nadie."); return; }
                sonido.PlayOneShot(Sonidos.Chapuzon(), 0.8f);
                Hud.I?.Aviso("Está frío… y blando… ¡y hay algo!", 2.2f);
                Manual.Sacar();
                return;
            }
            if (papeles.Count == 0) { if (SePuedeUsar) Usarla(); else Limpiarse(); return; }
            var p = papeles[papeles.Count - 1];
            papeles.RemoveAt(papeles.Count - 1);
            p.SalirDeTaza();
            p.transform.position = manos.PuntoCarga;
            manos.Tomar(p.Agarrable);
            if (p.Sucio) ManosSucias.Ensuciar(p.Registro.estado, 0.08f);
            Debug.Log($"[NBP] papel: sacado de {name}, mojado");
        }

        void Usarla() => Cuerpo.I.UsarTaza(transform.position, enorme =>
        {
            PorDescargar = enorme ? 2 : 1;
            agua.Tenir(enorme ? new Color(0.30f, 0.18f, 0.08f, 0.93f) : new Color(0.72f, 0.60f, 0.18f, 0.78f));
            Debug.Log($"[NBP] mueble: {name} usado · hay que jalarle {PorDescargar}");
            if (!Manual.Sabe)
            {
                VidaMaestra.I.Higiene.Limpiar();
                PorDescargar = 1;
                if (CuartoDeMaquinas.HayAgua(transform.position)) { StartCoroutine(JalarSola()); Hud.I?.Aviso("Qué alivio.", 1.8f); }
                else Hud.I?.Aviso($"No baja: {CuartoDeMaquinas.PorQueNoHay(transform.position)}.");
                return;
            }
            Hud.I?.Aviso(enorme ? "¡Por poco! Límpiate y jálale… dos veces." : "Qué alivio. Ahora límpiate y jálale.");
        });

        IEnumerator JalarSola()
        {
            yield return new WaitForSeconds(0.7f);
            sonido.PlayOneShot(Sonidos.Palanca(), 0.6f);
            if (!Descargando) yield return Descargar();
        }

        /// El que guarda el manual contesta con un «glup» (ver Manual).
        public void Contestar() => StartCoroutine(Glup());

        IEnumerator Glup()
        {
            yield return new WaitForSeconds(1.3f);
            sonido.PlayOneShot(Sonidos.Gorgoteo(), 1f);
            yield return new WaitForSeconds(0.9f);
            Hud.I?.Aviso("…¿glup? Algo te contestó desde la taza clausurada.", 3.5f);
        }

        /// Con papel del rollo de junto; lo usado se va a la taza.
        void Limpiarse()
        {
            float hace = VidaMaestra.I.Higiene.popo ? 1.2f : 0.6f;
            var rollo = FindObjectsByType<RolloPapel>().Where(r => Vector3.Distance(r.transform.position, transform.position) < 1.7f && r.Metros >= hace)
                .OrderBy(r => Vector3.Distance(r.transform.position, transform.position)).FirstOrDefault();
            if (rollo == null) { Hud.I?.Aviso("No hay papel. Trae de otro baño, usa una toalla o la regadera.", 4f); return; }
            Cuerpo.I.LimpiarseConPapel(_ =>
            {
                if (rollo != null) rollo.Tomar(hace);
                PorDescargar = Mathf.Max(PorDescargar, 1);
            });
        }

        public void Recibir(PedazoPapel p)
        {
            if (descompuesto || papeles.Contains(p)) return;
            if (Manos.I != null && Manos.I.Cargando == p.Agarrable) Manos.I.Soltar();
            p.EntrarATaza(this, transform.position + new Vector3(Random.Range(-0.02f, 0.02f), papeles.Count * 0.015f, Random.Range(-0.03f, 0.03f)));
            papeles.Add(p);
            sonido.PlayOneShot(Sonidos.Chapuzon(), 0.5f);
            Debug.Log($"[NBP] papel: a la taza {name} ({papeles.Sum(x => x.Registro.largo):F1} m)");
        }

        /// Lo que se avienta y cae adentro también cuenta.
        void OnTriggerStay(Collider c)
        {
            var p = c.attachedRigidbody != null ? c.attachedRigidbody.GetComponent<PedazoPapel>() : null;
            if (p == null || p.Taza != null || (Manos.I != null && Manos.I.Cargando == p.Agarrable)) return;
            var d = p.transform.position - transform.position;
            if (d.y < 0.16f && new Vector2(d.x, d.z).magnitude < 0.17f) Recibir(p);
        }

        void Tapar()
        {
            Tapado = true;
            sonido.PlayOneShot(Sonidos.Chapuzon(), 0.8f);
            Hud.I?.Aviso("¡Se tapó! Era demasiado papel.");
            Debug.Log($"[NBP] maldad: {name} tapado");
            GestorTravesuras.I?.Reportar(new EventoTravesura
            {
                tipo = TipoTravesura.Papel, nombre = "inodoro tapado", posicion = transform.position, ruido = 0.3f, visibilidad = 0.8f, sucio = true,
            });
        }

        public void Limpiar()
        {
            Tapado = false;
            PorDescargar = Mathf.Min(PorDescargar, 1);
            foreach (var p in papeles.ToArray()) p.Desaparecer(porLaMaestra: false);
            papeles.Clear();
            StartCoroutine(Descargar());
            Evidencias.Resuelta(zona, porLaMaestra: false);
        }

        IEnumerator Descargar()
        {
            Descargando = true;
            Trampas.Jalaron(name);
            Descargas++;
            CuartoDeMaquinas.Gastar(transform.position, Tinacos.Descarga);
            sonido.PlayOneShot(descarga, 1f);
            Debug.Log($"[NBP] mueble: {name} descarga {Descargas}");

            agua.Descargar();
            var desde = papeles.Select(p => p.transform.position - transform.position).ToArray();
            float t = 0, vuelta = 0;
            while (t < AguaTaza.Seco)
            {
                t += Time.deltaTime;
                float giro = AguaTaza.Giro(t), traga = Mathf.InverseLerp(AguaTaza.Traga - 0.25f, AguaTaza.Seco - 0.1f, t);
                vuelta += (60f + 560f * giro) * Time.deltaTime;
                for (int i = 0; i < papeles.Count && i < desde.Length; i++)
                {
                    // el papel flota, se junta al centro dando vueltas y el sifón se lo lleva
                    var p = papeles[i];
                    float lejos = (0.030f + 0.012f * i) * (1f - 0.55f * giro) * (1f - traga);
                    var d = Quaternion.Euler(0, vuelta + i * 97f, 0) * Vector3.forward * lejos;
                    var meta = new Vector3(transform.position.x + d.x, agua.Superficie(lejos / 0.10f) + 0.006f * i - traga * 0.05f, transform.position.z + d.z);
                    p.transform.position = Vector3.Lerp(transform.position + desde[i], meta, Mathf.Clamp01(t / 0.4f));
                    p.transform.Rotate(0, (120f + 420f * giro) * Time.deltaTime, 0, Space.World);
                    if (traga > 0f) p.Encoger(Mathf.Exp(-Time.deltaTime * 6f));
                }
                yield return null;
            }
            foreach (var p in papeles.ToArray()) p.Desaparecer(porLaMaestra: true);
            papeles.Clear();
            if (PorDescargar > 0)
            {
                PorDescargar--;
                if (PorDescargar == 0) { agua.Tenir(null); Evidencias.Resuelta(zona, porLaMaestra: true); }
                else { agua.Tenir(new Color(0.45f, 0.32f, 0.16f, 0.85f)); Hud.I?.Aviso("Todavía queda. Jálale otra vez."); }
            }
            yield return new WaitForSeconds(AguaTaza.Lleno - AguaTaza.Seco - 1.5f);            // casi llena: ya se puede volver a jalar
            Descargando = false;
        }
    }
}
