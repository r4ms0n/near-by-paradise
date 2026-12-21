using UnityEngine;

namespace Nbp
{
    /// <summary>Bote de basura: el papel que cae adentro desaparece.</summary>
    public class Basurero : MonoBehaviour
    {
        public static int TotalTirado { get; private set; }
        float ultimoAviso = -99f;

        void OnTriggerEnter(Collider c)
        {
            var a = c.attachedRigidbody != null ? c.attachedRigidbody.GetComponent<Agarrable>() : null;
            if (a == null || a.nombre != "el papel") return;
            if (Manos.I != null && Manos.I.Cargando == a) Manos.I.Soltar();
            Destroy(a.gameObject);
            TotalTirado++;
            if (Time.time - ultimoAviso > 4f) { ultimoAviso = Time.time; Hud.I?.Aviso("Papel a la basura. ¡Muy bien!", 2f); }
            Debug.Log($"[NBP] mueble: papel a la basura ({TotalTirado})");
        }
    }
}
