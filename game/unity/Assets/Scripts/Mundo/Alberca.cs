using UnityEngine;

namespace Nbp
{
    /// <summary>
    /// El agua de la alberca: dónde está, qué tan honda es en cada punto y qué flota. Al apuntarle desde la orilla, con el traje puesto,
    /// deja echarse un clavado o una bombita. El nivel lo lleva <see cref="Niveles"/>: baja con la alarma y sube con el botón de máquinas. Lo hondo está al poniente (trampolín) y lo bajo al oriente (escalones).
    /// </summary>
    public class Alberca : Interactuable, IAgua
    {
        public static Alberca I { get; private set; }

        public RectZona rect;
        [Tooltip("Altura del agua con la alberca llena")]
        public float lleno = -0.1f;
        public float hondo = 2.5f, bajo = 1.05f;
        [Tooltip("Dónde empieza y termina la rampa del fondo (x)")]
        public float rampaDe = 8f, rampaA = 13f;
        public Material gotas;
        [Tooltip("La rejilla del fondo, por donde se va el agua")]
        public Transform desague;
        [Tooltip("Las bocas por donde entra al llenarse")]
        public Transform[] bocas;
        public Renderer[] adornos;

        /// Menos agua que esto y un clavado es peligroso.
        public const float MinimoClavado = 1.8f;

        Collider mira;
        Renderer dibujo;
        /// De 0 a 1. Sin sistema (pruebas del editor), llena.
        public static float Cantidad => CuartoDeMaquinas.I != null ? CuartoDeMaquinas.I.Niveles.alberca : 1f;
        public float Nivel => Mathf.Lerp(-hondo - 0.03f, lleno, Cantidad);
        public Material Gotas => gotas;
        public string Nombre => "alberca";
        readonly Collider[] flotando = new Collider[24];

        void Awake()
        {
            I = this;
            mira = GetComponent<Collider>();
            dibujo = GetComponent<Renderer>();
            Aguas.Agregar(this);
        }

        void OnDestroy() { Aguas.Quitar(this); if (I == this) I = null; }

        public bool Dentro(Vector3 p) => rect.Contiene(new Vector2(p.x, p.z));
        public float Profundidad(Vector3 p) => Profundidad(p.x, hondo, bajo, rampaDe, rampaA);
        public static float Profundidad(float x, float hondo, float bajo, float de, float a) => Mathf.Lerp(hondo, bajo, Mathf.InverseLerp(de, a, x));
        public static bool SePuedeClavar(float profundidad) => profundidad >= MinimoClavado;

        void Update()
        {
            bool hay = Cantidad > 0.005f;
            if (dibujo.enabled != hay) dibujo.enabled = hay;
            transform.position = new Vector3(transform.position.x, Nivel + Mathf.Sin(Time.time * 1.3f) * 0.006f, transform.position.z);
            mira.enabled = Cantidad > 0.5f && Nado.I != null && !Nado.I.EnAgua && !Nado.I.Clavandose;
        }

        /// Pelotas, flotadores y toallas flotan.
        void FixedUpdate()
        {
            var c = new Vector3(rect.Centro.x, Nivel - 0.6f, rect.Centro.y);
            int n = Physics.OverlapBoxNonAlloc(c, new Vector3((rect.max.x - rect.min.x) / 2f, 0.7f, (rect.max.y - rect.min.y) / 2f), flotando, Quaternion.identity, ~0, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < n; i++)
            {
                var rb = flotando[i].attachedRigidbody;
                if (rb == null || rb.isKinematic || !rb.useGravity || rb.TryGetComponent<Salvavidas>(out _)) continue;      // el aro flota a su modo
                float hundido = Mathf.Clamp01((Nivel - flotando[i].bounds.min.y) / 0.16f);
                if (hundido <= 0f) continue;
                rb.AddForce(Vector3.up * (9.81f * 1.7f * hundido) - rb.linearVelocity * (2.2f * hundido), ForceMode.Acceleration);
                rb.AddTorque(-rb.angularVelocity * hundido, ForceMode.Acceleration);
            }
        }

        // ------------------------------------------------------------ desde la orilla

        public override bool Disponible => Nado.I != null && !Nado.I.EnAgua && !Nado.I.Clavandose;
        public override string Accion => "Echarte un clavado";
        public override string Accion2 => Vestuario.ConTraje ? "De bombita" : null;
        public override Gesto Gesto => Gesto.Ninguno;
        public override Gesto Gesto2 => Gesto.Ninguno;
        public override void Usar(Manos manos) => Nado.I.ClavadoDesdeLaOrilla(bomba: false);
        public override void Usar2(Manos manos) => Nado.I.ClavadoDesdeLaOrilla(bomba: true);
    }
}
