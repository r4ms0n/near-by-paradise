using UnityEngine;

namespace Nbp
{
    /// <summary>Un lugar para sentarse: silla, banca, sillón, puff o grada. Blender pone el punto «asiento_…_g&lt;grados&gt;» encima del asiento.</summary>
    public class Asiento : Interactuable
    {
        [Tooltip("Hacia dónde queda viendo quien se sienta (grados alrededor de y)")]
        public float giro;

        public override string Accion => "Sentarte";
        public override Gesto Gesto => Gesto.Ninguno;
        public override bool Disponible => Sentarse.I != null && Sentarse.I.En != this;

        /// La silla de la directora mientras ella está, por ejemplo.
        bool Ocupado
        {
            get
            {
                foreach (var p in FindObjectsByType<Personaje>())
                {
                    if (p is CuerpoMaestra || !p.TryGetComponent<Collider>(out var c) || !c.enabled) continue;
                    var d = p.transform.position - transform.position;
                    if (new Vector2(d.x, d.z).magnitude < 0.5f) return true;
                }
                return false;
            }
        }

        public override void Usar(Manos manos)
        {
            if (Ocupado) { Hud.I?.Aviso("Ese lugar está ocupado."); return; }
            Sentarse.I.Tomar(this);
        }
    }
}
