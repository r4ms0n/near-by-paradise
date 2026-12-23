using UnityEngine;

namespace Nbp
{
    /// <summary>Puerta con bisagra (el pivote viene de Blender): se abre y se cierra con animación y sonido.</summary>
    public class Puerta : Interactuable
    {
        public string nombre = "la puerta";
        [Tooltip("Grados al abrir; el signo decide hacia qué lado")]
        public float anguloAbierta = 100f;
        public float velocidad = 170f;
        [Tooltip("Alguien la dejó abierta")]
        public bool empiezaAbierta;

        public bool Abierta { get; private set; }
        public float Angulo => angulo;
        float angulo;
        Quaternion inicial;
        AudioSource sonido;

        void Awake()
        {
            inicial = transform.localRotation;
            if (!empiezaAbierta) return;
            Abierta = true;
            angulo = anguloAbierta;
            transform.localRotation = inicial * Quaternion.Euler(0, angulo, 0);
        }

        public override string Accion => Abierta ? $"Cerrar {nombre}" : $"Abrir {nombre}";

        public override Gesto Gesto => Gesto.AbrirPuerta;
        public override Vector3? PuntoGesto => Manija;

        /// Dónde está la palanca, del lado de la maestra. Las puertas de nbp.puerta() llevan el pivote en la bisagra y la manija en la otra orilla.
        protected virtual Vector3? Manija
        {
            get
            {
                if (ControladorPrimeraPersona.I == null || !TryGetComponent<MeshFilter>(out var f) || f.sharedMesh == null) return null;
                return transform.TransformPoint(PuntoManija(f.sharedMesh.bounds, transform.InverseTransformPoint(ControladorPrimeraPersona.I.transform.position)));
            }
        }

        /// b = la hoja en sus propios ejes; quien = la maestra, en los mismos.
        public static Vector3 PuntoManija(Bounds b, Vector3 quien)
        {
            bool enX = b.extents.x > b.extents.z;
            float centro = enX ? b.center.x : b.center.z, medio = enX ? b.extents.x : b.extents.z, grueso = enX ? b.extents.z : b.extents.x;
            bool chica = b.size.y < 1.8f;                            // la de un cubículo trae perilla
            float largo = centro + Mathf.Sign(centro) * (medio - (chica ? 0.035f : 0.115f));
            float alto = b.center.y + (chica ? 0.02f * b.size.y : Mathf.Min(1f, b.size.y * 0.55f) - b.size.y * 0.5f);
            float lado = (enX ? b.center.z : b.center.x) + Mathf.Sign(enX ? quien.z : quien.x) * grueso * 0.88f;
            return enX ? new Vector3(largo, alto, lado) : new Vector3(lado, alto, largo);
        }

        /// La hoja espera a que la mano llegue a la palanca. Los personajes no: ellos ya traen la mano puesta.
        const float LlegaLaMano = 0.24f, Empuja = 0.35f;
        float arranca = -9f;

        /// De noche las principales tienen llave por fuera; adentro del edificio siempre abren.
        bool ConLlave => !Abierta && Cierre.LlaveAhora && Cierre.Principal(name) && GestorZonas.I != null && !GestorZonas.I.EnInterior;
        bool echaron;

        public override void Usar(Manos manos)
        {
            if (ConLlave)
            {
                AudioSource.PlayClipAtPoint(Sonidos.Palanca(), transform.position, 0.5f);
                Hud.I?.Aviso("Tiene llave. La vigilanta cerró todo a las 7:30.", 3f);
                return;
            }
            Abierta = !Abierta;
            arranca = Time.time + LlegaLaMano;
            Sonar();
        }

        /// Para personajes: abre o cierra con su sonido (ellos tienen llave, así que ignora cerraduras).
        public void Abrir()
        {
            if (Abierta) return;
            Abierta = true;
            Sonar();
        }

        public void Cerrar()
        {
            if (!Abierta) return;
            Abierta = false;
            Sonar();
        }

        /// Ya terminó de abrir (para no cruzarla a medio giro).
        public bool TerminoDeAbrir => Abierta && Mathf.Abs(angulo) >= Mathf.Abs(anguloAbierta) * 0.85f;

        bool porCerrar;

        /// Al abrir suenan la palanca y la bisagra. Al cerrar, primero la bisagra bajita, y el golpe del pestillo hasta que la hoja llega al marco.
        void Sonar()
        {
            if (sonido == null)
            {
                sonido = gameObject.AddComponent<AudioSource>();
                sonido.spatialBlend = 1f;
                sonido.rolloffMode = AudioRolloffMode.Linear;
                sonido.maxDistance = 14f;
                sonido.playOnAwake = false;
            }
            sonido.pitch = Random.Range(0.9f, 1.1f);
            porCerrar = !Abierta;
            sonido.PlayOneShot(RuidoAlMoverse, Abierta ? 0.5f : 0.16f);
        }

        void Golpe()
        {
            porCerrar = false;
            if (sonido == null) return;
            sonido.pitch = Random.Range(0.94f, 1.05f);
            sonido.PlayOneShot(RuidoAlCerrar, 0.85f);
            Cerradas++;
        }

        /// Cuántas han llegado a cerrar con su golpe (pruebas).
        public static int Cerradas { get; private set; }

        protected virtual AudioClip RuidoAlMoverse => Sonidos.Puerta(true);
        protected virtual AudioClip RuidoAlCerrar => Sonidos.Puerta(false);

        protected virtual void Update()
        {
            bool noche = Cierre.LlaveAhora;
            if (noche != echaron) { echaron = noche; if (noche && Cierre.Principal(name)) Cerrar(); }
            float meta = Abierta ? anguloAbierta : 0f;
            if (Mathf.Approximately(angulo, meta) || Time.time < arranca) return;   // quieta: no se mueve su colisionador
            // con la mano en la palanca empieza despacio y luego agarra vuelo
            angulo = Mathf.MoveTowards(angulo, meta, velocidad * Mathf.Lerp(0.22f, 1f, (Time.time - arranca) / Empuja) * Time.deltaTime);
            transform.localRotation = inicial * Quaternion.Euler(0, angulo, 0);
            if (porCerrar && !Abierta && Mathf.Abs(angulo) < 0.5f) Golpe();
        }
    }
}
