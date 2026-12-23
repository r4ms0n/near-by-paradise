using UnityEngine;

namespace Nbp
{
    /// <summary>
    /// Cómo descubre la maestra las travesuras (docs/juego-secretos.md). Empieza sin saber nada: no hay botón ni medidores, y lo del cuerpo se
    /// resuelve solo. 1) Se le sale uno y le da risa. 2) Uno de los inodoros clausurados le contesta. 3) Mete la mano y saca el manual.
    /// </summary>
    public static class Manual
    {
        public const int Santa = 0, Risa = 1, Cochina = 2;
        /// Los clausurados: el manual está en uno, y cambia con cada cuenta.
        public static readonly string[] Tazas = { "inodoro_ninos_2_roto", "inodoro_ninas_2_roto", "inodoro_maestras_3_roto" };

        static Expediente E => VidaMaestra.I != null ? VidaMaestra.I.Expediente : null;

        /// Ya sabe de todo: medidores, embarrar, dejar lo suyo donde sea.
        public static bool Sabe => E == null || E.malicia >= Cochina;
        public static bool PuedePedo => E == null || E.malicia >= Risa;
        public static string Taza => Tazas[Mathf.Abs(E.semilla) % Tazas.Length];

        /// Se le salió uno, o llegó (o no) al baño: la primera vez que se porta mal sin querer.
        public static void DarRisa(string comoFue)
        {
            if (E == null || E.malicia >= Risa) return;
            E.malicia = Risa;
            VidaMaestra.I.Guardar();
            Debug.Log("[NBP] manual: le dio risa · ya puede echarse uno");
            Hud.I.Descubrir("travesura", "¡Qué risa!", comoFue + "\n\nY si lo haces a propósito… ¿dónde hará más eco?", "Ahora puedes: echarte un pedo");
        }

        /// Cada pedo a propósito, mientras no tenga el manual: el inodoro que lo guarda contesta si está cerca.
        public static void Oir(Vector3 donde)
        {
            if (E == null || E.malicia != Risa) return;
            Inodoro mejor = null;
            float d = 4.5f;
            foreach (var w in Object.FindObjectsByType<Inodoro>())
            {
                if (!w.descompuesto) continue;
                float q = Vector3.Distance(w.transform.position, donde);
                if (q < d) { d = q; mejor = w; }
            }
            if (mejor == null) return;
            bool es = mejor.name == Taza;
            Debug.Log($"[NBP] manual: eco en {mejor.name} · {(es ? "contesta" : "nada")}");
            if (!es) { Hud.I?.Aviso("Silencio. Aquí nadie contesta.", 2.4f); return; }
            if (!E.contesto) { E.contesto = true; VidaMaestra.I.Guardar(); }
            mejor.Contestar();
        }

        public static bool Escondido(Inodoro w) => E != null && E.malicia == Risa && E.contesto && w.descompuesto && w.name == Taza;

        public static void Sacar()
        {
            if (E == null || E.malicia >= Cochina) return;
            E.malicia = Cochina;
            ManosSucias.Ensuciar(EstadoPapel.Popo, 0.30f);
            VidaMaestra.I.Guardar();
            Debug.Log("[NBP] manual: lo encontró · ya sabe de todo");
            Hud.I.Descubrir("manual", "Manual de la Cochina Mayor", "Una maestra de hace años dejó todo por escrito, con dibujos. La primera hoja dice: «Lo que entra, sale. Dónde sale, lo decides tú».\n\nLa mano te quedó hecha un asco.", "Ahora puedes: todas las travesuras del cuerpo");
        }

        /// Horas antes de que se pase la toalla en que se la cambia sola, mientras no sepa nada.
        const float ConTiempo = Higiene.Previo + 0.2f;

        /// Mientras es una santa, la toalla no es tema: se la cambia sola y no gasta repuestos.
        public static void CuidarseSola(Higiene h, float ahora)
        {
            if (h.EnPeriodo(ahora) && h.HorasPuesta(ahora) >= h.Aguanta(ahora) - ConTiempo) { h.puesta = ahora; h.dePapel = false; }
        }
    }
}
