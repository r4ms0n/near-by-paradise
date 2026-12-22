using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Nbp
{
    /// <summary>
    /// Inodoro: jalar la palanca descarga y el agua da vueltas. Se le puede echar papel, que se moja y se va con la descarga;
    /// si es demasiado, se tapa hasta que la intendenta lo destape. También se puede sacar el papel mojado.
    /// </summary>
    public class Inodoro : Interactuable, IRecibePapel, IEvidencia
    {
        /// Metros de papel que aguanta una descarga.
        public const float MaximoPorDescarga = 3f;
        public static bool SeTapa(float metros) => metros > MaximoPorDescarga;

        public Material materialAgua;
        public float radioAgua = 0.13f;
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

        public Vector3 Punto => transform.position;
        public string Zona => zona;
        public bool Sucio => true;
        public Motivo? Queja => null;
        public bool ALaVista => Tapado;

        void Start()
        {
            sonido = gameObject.AddComponent<AudioSource>();
            sonido.spatialBlend = 1f;
            sonido.rolloffMode = AudioRolloffMode.Linear;
            sonido.maxDistance = 14f;
            sonido.playOnAwake = false;
            Evidencias.Agregar(this);
        }

        void OnDestroy()
        {
            Evidencias.Quitar(this);
            foreach (var p in papeles) if (p != null) p.Limpiar();      // lo que quedó en la taza se va con la zona
        }

        public override bool Disponible => !Descargando;
        public override string Accion => "Jalar la palanca";
        public override Gesto Gesto => Gesto.JalarPalanca;
        public override Vector3? PuntoGesto => palanca != null ? palanca.position : null;
        public override string Accion2 => !Descargando && papeles.Count > 0 ? "Sacar el papel" : null;
        public override Gesto Gesto2 => Gesto.Tomar;
        public string AccionPapel => descompuesto ? null : "Echarlo a la taza";

        public override void Usar(Manos manos)
        {
            sonido.PlayOneShot(Sonidos.Palanca(), 0.6f);
            if (descompuesto) { Hud.I?.Aviso("No sirve. Hay que echarle agua con la cubeta."); Debug.Log($"[NBP] mueble: {name} descompuesto"); return; }
            if (Tapado) { Hud.I?.Aviso("Está tapado. Lo tiene que destapar la intendenta."); return; }
            if (SeTapa(papeles.Sum(p => p.Registro.largo))) { Tapar(); return; }
            StartCoroutine(Descargar());
        }

        /// Mete la mano y saca el último papel, ya mojado.
        public override void Usar2(Manos manos)
        {
            if (papeles.Count == 0) return;
            var p = papeles[papeles.Count - 1];
            papeles.RemoveAt(papeles.Count - 1);
            p.SalirDeTaza();
            p.transform.position = manos.PuntoCarga;
            manos.Tomar(p.Agarrable);
            Debug.Log($"[NBP] papel: sacado de {name}, mojado");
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
            foreach (var p in papeles.ToArray()) p.Desaparecer(porLaMaestra: false);
            papeles.Clear();
            StartCoroutine(Descargar());
            Evidencias.Resuelta(zona, porLaMaestra: false);
        }

        IEnumerator Descargar()
        {
            Descargando = true;
            Descargas++;
            sonido.PlayOneShot(descarga, 1f);
            Debug.Log($"[NBP] mueble: {name} descarga {Descargas}");

            // remolino: un disco de agua que gira y se hace chiquito
            var remolino = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            Destroy(remolino.GetComponent<Collider>());
            remolino.name = "remolino";
            SceneManager.MoveGameObjectToScene(remolino, gameObject.scene);
            remolino.transform.position = transform.position + Vector3.up * 0.004f;
            remolino.GetComponent<Renderer>().sharedMaterial = materialAgua;
            float t = 0;
            while (t < 2.6f)
            {
                t += Time.deltaTime;
                float r = radioAgua * 2f * Mathf.Lerp(1f, 0.25f, t / 2.6f);
                remolino.transform.localScale = new Vector3(r, 0.004f, r * 1.2f);
                remolino.transform.Rotate(0, 540f * Time.deltaTime, 0, Space.World);
                foreach (var p in papeles)
                {
                    p.transform.Rotate(0, 420f * Time.deltaTime, 0, Space.World);
                    p.transform.position += Vector3.down * (0.03f * Time.deltaTime);
                    p.Encoger(Mathf.Exp(-Time.deltaTime * (t > 0.8f ? 1.6f : 0f)));
                }
                yield return null;
            }
            Destroy(remolino);
            foreach (var p in papeles.ToArray()) p.Desaparecer(porLaMaestra: true);
            papeles.Clear();
            yield return new WaitForSeconds(0.8f);            // el tanque se sigue llenando de fondo
            Descargando = false;
        }
    }
}
