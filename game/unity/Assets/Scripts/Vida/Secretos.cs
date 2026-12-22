using UnityEngine;

namespace Nbp
{
    /// <summary>Los secretos del kinder (docs/juego-secretos.md). Se anotan en el expediente y, juntos, abren la sala secreta.</summary>
    public static class Secretos
    {
        public const int Total = 24;
        public const string Libreta = "libreta";

        public static void Encontrar(string id)
        {
            var e = VidaMaestra.I.Expediente;
            if (!e.Descubrir(id)) return;
            VidaMaestra.I.Avisar($"¡Secreto! Llevas {e.secretos.Count} de {Total}.");
            Debug.Log($"[NBP] secreto: {id} · {e.secretos.Count} de {Total}");
        }
    }
}
