using UnityEngine;

namespace Nbp
{
    /// <summary>Los secretos del kinder (docs/juego-secretos.md). Se anotan en el expediente y, juntos, abren la sala secreta.</summary>
    public static class Secretos
    {
        public const int Total = 60;
        /// Cuántos pide cada subnivel, del archivo al del directivo.
        public static readonly int[] PorSubnivel = { 12, 22, 35, 48, Total };
        /// Hasta qué subnivel llega (0 = todavía ninguno).
        public static int Subnivel(int encontrados) { int n = 0; foreach (int pide in PorSubnivel) if (encontrados >= pide) n++; return n; }

        public const string Libreta = "libreta", Placa = "placa", Credencial = "credencial";

        public static void Encontrar(string id)
        {
            var e = VidaMaestra.I.Expediente;
            if (!e.Descubrir(id)) return;
            VidaMaestra.I.Avisar($"¡Secreto! Llevas {e.secretos.Count} de {Total}.");
            Debug.Log($"[NBP] secreto: {id} · {e.secretos.Count} de {Total}");
        }
    }
}
