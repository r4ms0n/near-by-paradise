using UnityEngine;

namespace Nbp
{
    /// <summary>
    /// Puerta cerrada con clave (cuarto de las sentencias). Solo dirección tiene la clave; en la entrega F2.3
    /// dirección la da al levantar la queja, válida para 3 usos.
    /// </summary>
    public class PuertaConClave : Puerta
    {
        public bool cerrada = true;
        public string mensaje = "Cerrada con clave. Solo dirección tiene la clave.";

        [Tooltip("Teclado junto a la puerta")]
        public Transform teclado;

        public override Gesto Gesto => cerrada ? Gesto.Teclear : base.Gesto;
        public override Vector3? PuntoGesto => cerrada && teclado != null ? teclado.position : base.PuntoGesto;
        public override string Accion => cerrada ? "Teclear la clave" : base.Accion;

        public override void Usar(Manos manos)
        {
            if (!cerrada) { base.Usar(manos); return; }
            Hud.I?.Aviso(mensaje);
            Debug.Log($"[NBP] mueble: {name} cerrada con clave");
        }
    }
}
