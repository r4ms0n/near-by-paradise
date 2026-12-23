using System.Collections;
using UnityEngine;

namespace Nbp
{
    /// <summary>El teléfono de la sala de maestras: solo tiene línea a dirección.</summary>
    public class TelefonoSala : Interactuable
    {
        float ocupado;
        public override string Accion => "Llamar a dirección";
        public override Gesto Gesto => Gesto.Tomar;
        public override bool Disponible => Time.time >= ocupado;

        public override void Usar(Manos manos)
        {
            ocupado = Time.time + 6f;
            AudioSource.PlayClipAtPoint(Sonidos.Tecla(), transform.position, 0.5f);
            StartCoroutine(Marcar());
        }

        IEnumerator Marcar()
        {
            Hud.I?.Aviso("Está llamando…", 2.4f);
            yield return new WaitForSeconds(2.6f);
            if (Directora.I == null || !Directora.I.EnSuOficina) { Hud.I?.Aviso("Nadie contesta. La directora no está en su oficina.", 3f); yield break; }
            if (Trampas.I.Llamar()) { Hud.I?.Aviso("«¿Bueno? ¿Buen…? ¡¿QUÉ ES ESTO?!» Colgaste muerta de risa.", 4.5f); yield break; }
            Hud.I?.Aviso("«¿Bueno? ¿Quién habla?» Colgaste.", 3f);
        }
    }
}
