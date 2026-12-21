using UnityEngine;

namespace Nbp
{
    /// <summary>
    /// Lo que la maestra apunta con la mira (centro de la pantalla) y lo que carga.
    /// Un solo botón de acción contextual: tomar, soltar, abrir, prender, limpiar…
    /// </summary>
    public class Manos : MonoBehaviour
    {
        public static Manos I { get; private set; }

        public Camera camara;
        public float alcance = 2.8f;
        public float fuerzaLanzar = 9f;

        public Interactuable Objetivo { get; private set; }
        public Agarrable ObjetivoAgarrable { get; private set; }
        public Agarrable Cargando { get; private set; }

        Transform punto;
        readonly RaycastHit[] golpes = new RaycastHit[16];

        void Awake()
        {
            I = this;
            punto = new GameObject("PuntoMano").transform;
            punto.SetParent(camara.transform, false);
            punto.localPosition = new Vector3(0.22f, -0.22f, 0.8f);
        }

        void Update()
        {
            Objetivo = null;
            ObjetivoAgarrable = null;
            if (Cargando != null) return;
            // lo más cercano en la mira, sin contar el propio cuerpo de la maestra
            var rayo = camara.ViewportPointToRay(new Vector3(0.5f, 0.5f));
            int n = Physics.RaycastNonAlloc(rayo, golpes, alcance, ~0, QueryTriggerInteraction.Collide);
            RaycastHit hit = default;
            float mejor = float.MaxValue;
            for (int i = 0; i < n; i++)
            {
                if (golpes[i].transform.IsChildOf(transform) || golpes[i].distance >= mejor) continue;
                hit = golpes[i];
                mejor = hit.distance;
            }
            if (hit.collider == null) return;
            var agarrable = hit.collider.GetComponentInParent<Agarrable>();
            if (agarrable != null) { ObjetivoAgarrable = agarrable; return; }
            var usable = hit.collider.GetComponentInParent<Interactuable>();
            if (usable != null && usable.Disponible) Objetivo = usable;
        }

        void FixedUpdate()
        {
            if (Cargando == null) return;
            var rb = Cargando.Cuerpo;
            var d = punto.position - rb.position;
            if (d.magnitude > 1.6f) { Soltar(); return; }   // se atoró detrás de algo
            rb.linearVelocity = d * 14f;
            rb.angularVelocity *= 0.85f;
        }

        public string TextoAccion =>
            Cargando != null ? "Soltar" :
            ObjetivoAgarrable != null ? $"Tomar {ObjetivoAgarrable.nombre}" :
            Objetivo != null ? Objetivo.Accion : null;

        public void Accion()
        {
            if (Cargando != null) Soltar();
            else if (ObjetivoAgarrable != null) Tomar(ObjetivoAgarrable);
            else if (Objetivo != null) Objetivo.Usar(this);
        }

        void Tomar(Agarrable a)
        {
            Cargando = a;
            a.Cuerpo.useGravity = false;
            a.Cuerpo.linearDamping = 3f;
        }

        public void Soltar()
        {
            if (Cargando == null) return;
            Cargando.Cuerpo.useGravity = true;
            Cargando.Cuerpo.linearDamping = 0.05f;
            Cargando = null;
        }

        public void Lanzar()
        {
            if (Cargando == null) return;
            var rb = Cargando.Cuerpo;
            Soltar();
            rb.linearVelocity = camara.transform.forward * fuerzaLanzar + Vector3.up * 1.2f;
            rb.angularVelocity = Random.insideUnitSphere * 6f;
        }
    }
}
