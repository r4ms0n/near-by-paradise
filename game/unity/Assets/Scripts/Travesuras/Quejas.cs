using System.Collections.Generic;
using UnityEngine;

namespace Nbp
{
    public enum Motivo { Amarillo, Cafe, Embarrada, Manos, Grabada, Puerta, Calumnia, Broma, Maldad }

    /// <summary>
    /// Quejas que le levantaron a la maestra en dirección. Mientras haya una pendiente tiene que ir a ver a la directora,
    /// que le dice una frase según lo que hizo.
    /// </summary>
    public static class Quejas
    {
        public readonly struct Queja
        {
            public readonly Motivo motivo; public readonly string lugar, zona;
            public Queja(Motivo m, string lugar, string zona) { motivo = m; this.lugar = lugar; this.zona = zona; }
        }

        static readonly Queue<Queja> pendientes = new();
        public static int Total { get; private set; }
        public static bool Hay => pendientes.Count > 0;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        public static void Olvidar() { pendientes.Clear(); Total = 0; }

        public static string Situacion(Motivo m) => m switch { Motivo.Amarillo => "directora-amarillo", Motivo.Cafe => "directora-cafe", Motivo.Manos => "directora-manos", Motivo.Grabada => "directora-grabada", Motivo.Puerta => "directora-puerta", Motivo.Calumnia => "directora-calumnia", Motivo.Broma => "directora-broma", Motivo.Maldad => "directora-maldad", _ => "directora-embarrada" };

        public static void Levantar(Motivo m, string lugar, string zona)
        {
            foreach (var q in pendientes) if (q.motivo == m && q.lugar == lugar) return;      // varias manchas en el mismo lugar son una sola queja
            pendientes.Enqueue(new Queja(m, lugar, zona));
            Total++;
            VidaMaestra.I?.Queja();
            Debug.Log($"[NBP] queja {Total}: {m} en {lugar}");
            Avisar();
        }

        /// Pone el aviso en pantalla en cuanto no haya otra consecuencia por cumplir.
        public static void Avisar()
        {
            if (Hay && Consecuencias.Pendiente == null) Consecuencias.Imponer("Te levantaron una queja: ve a dirección", Consecuencias.Direccion);
        }

        public static Queja Atender()
        {
            Consecuencias.Cumplir(Consecuencias.Direccion);
            return pendientes.Dequeue();
        }
    }
}
