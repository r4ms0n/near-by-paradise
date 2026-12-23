using UnityEngine;

namespace Nbp
{
    /// <summary>El cajón del escritorio de una maestra: se jala y se empuja.</summary>
    public class Cajon : Interactuable
    {
        [Tooltip("Cuánto sale y hacia dónde (local)")]
        public Vector3 sale = new(-0.24f, 0f, 0f);
        Vector3 cerrado;
        float abre;
        public bool Abierto { get; private set; }

        void Awake() => cerrado = transform.localPosition;
        public override string Accion => Abierto ? "Cerrar el cajón" : "Abrir el cajón";
        public override Gesto Gesto => Gesto.Empujar;
        public override void Usar(Manos manos) => Mover(!Abierto);

        public void Mover(bool abrir)
        {
            if (abrir == Abierto) return;
            Abierto = abrir;
            AudioSource.PlayClipAtPoint(Sonidos.PuertaDeMueble(), transform.position, 0.5f);
        }

        void Update()
        {
            float meta = Abierto ? 1f : 0f;
            if (Mathf.Approximately(abre, meta)) return;
            abre = Mathf.MoveTowards(abre, meta, Time.deltaTime * 3f);
            transform.localPosition = cerrado + sale * Mathf.SmoothStep(0f, 1f, abre);
        }
    }
}
