using System;
using UnityEngine;

namespace Nbp
{
    /// <summary>
    /// La higiene de la maestra: su periodo, la toalla que trae puesta y si se limpió después de ir al baño. De aquí sale qué tanto huele.
    /// Sin escena: todas las horas son absolutas (días × 24 + hora; el día 1 es lunes).
    /// </summary>
    [Serializable]
    public class Higiene
    {
        /// Más corto que uno real, para que se note jugando: cada 14 días del juego, y dura 4.
        public const float Ciclo = 14f * 24f, Dura = 4f * 24f;
        /// Cuánto aguanta una toalla, y cuánto el papel cuando no hay de otra.
        public const float HorasToalla = 12f, HorasPapel = 4f;
        /// Desde cuándo avisa que ya casi toca.
        public const float Previo = 2f;
        /// Menos que esto nadie lo nota.
        public const float SeNota = 0.15f;
        public const float DuraPerfume = 1.5f;
        const float Nunca = -1000f;

        /// El primero empieza el martes, temprano.
        public float inicio = 2f * 24f + 7f;
        public float puesta = Nunca, sucia = Nunca, perfume = Nunca;
        public bool dePapel, pipi, popo;
        /// Toallas de repuesto: en el bolso y en su casillero.
        public int bolso = 1, casillero = 4;
        /// Último día que tomó una del gabinete de dirección, el remedio, y que usó el perfume.
        public int diaGabinete, diaRemedio, diaPerfume;

        // ------------------------------------------------------------ periodo

        public bool EnPeriodo(float ahora) => ahora >= inicio && Mathf.Repeat(ahora - inicio, Ciclo) < Dura;

        /// Cuándo empezó el de ahora (o el último).
        float Empezo(float ahora) => ahora < inicio ? inicio : ahora - Mathf.Repeat(ahora - inicio, Ciclo);

        /// Cuántas horas faltan para el siguiente (0 si está en sus días).
        public float Faltan(float ahora) => EnPeriodo(ahora) ? 0f : ahora < inicio ? inicio - ahora : Ciclo - Mathf.Repeat(ahora - inicio, Ciclo);

        /// Horas con la misma toalla. La primera se la puso en su casa, al empezar.
        public float HorasPuesta(float ahora) => EnPeriodo(ahora) ? ahora - Mathf.Max(puesta, Empezo(ahora)) : 0f;
        public float Aguanta(float ahora) => dePapel && puesta >= Empezo(ahora) ? HorasPapel : HorasToalla;
        public bool YaCasi(float ahora) => EnPeriodo(ahora) && HorasPuesta(ahora) >= Aguanta(ahora) - Previo;
        public bool Pasada(float ahora) => EnPeriodo(ahora) && HorasPuesta(ahora) > Aguanta(ahora);

        /// Se cambió. Devuelve si traía repuesto; si no, improvisó con papel.
        public bool Cambiarse(float ahora)
        {
            dePapel = bolso <= 0;
            if (!dePapel) bolso--;
            puesta = ahora;
            return !dePapel;
        }

        // ------------------------------------------------------------ limpiarse

        public bool Sucia => pipi || popo;

        public void Ensuciar(EstadoPapel que, float ahora)
        {
            if (!Sucia) sucia = ahora;
            if (que == EstadoPapel.Popo) popo = true; else pipi = true;
        }

        public void Limpiar() { pipi = popo = false; sucia = Nunca; }

        // ------------------------------------------------------------ olor

        /// El perfume tapa casi todo un rato… y después se revuelve.
        public bool Perfumada(float ahora) => ahora >= perfume && ahora < perfume + DuraPerfume;
        bool Rancia(float ahora) => ahora >= perfume + DuraPerfume && ahora < perfume + DuraPerfume * 2f;

        float OlorToalla(float ahora) => !Pasada(ahora) ? 0f : Mathf.Lerp(0.25f, 1f, (HorasPuesta(ahora) - Aguanta(ahora)) / 6f);
        float OlorSucia(float ahora) => !Sucia ? 0f : popo ? Mathf.Lerp(0.30f, 1f, (ahora - sucia) / 3f) : Mathf.Lerp(0.12f, 0.65f, (ahora - sucia) / 3f);

        /// De 0 (nada) a 1 (se huele desde la reja).
        public float Olor(float ahora)
        {
            float real = Mathf.Max(OlorToalla(ahora), OlorSucia(ahora));
            return real <= 0f ? 0f : Mathf.Clamp01(Perfumada(ahora) ? real * 0.25f : Rancia(ahora) ? real * 1.25f : real);
        }

        /// ¿Es más por la toalla que por no limpiarse?
        public bool EsPorLaToalla(float ahora) => OlorToalla(ahora) > OlorSucia(ahora);

        /// Pasó la noche en su casa: llega bañada, cambiada y con una de repuesto.
        public void EnSuCasa(float ahora)
        {
            Limpiar();
            perfume = Nunca;
            puesta = ahora;
            dePapel = false;
            bolso = Mathf.Max(bolso, 1);
        }
    }

    /// <summary>Qué tan fácil es que alguien se dé cuenta de que huele (sin escena, para probarlo).</summary>
    public static class Olfato
    {
        public static float Alcance(float olor) => olor < Higiene.SeNota ? 0f : Mathf.Lerp(1.5f, 5f, Mathf.Clamp01(olor));

        /// Probabilidad por segundo de una persona a esa distancia.
        public static float PorSegundo(float olor, float distancia)
        {
            float alcance = Alcance(olor);
            return distancia >= alcance ? 0f : 0.16f * olor * (1f - 0.7f * distancia / alcance);
        }

        /// Lo mismo en un cuarto con gente según el horario. Los niños no se callan nada.
        public static float PorSegundo(float olor, Gente g) => olor < Higiene.SeNota || g == Gente.Nadie ? 0f : (Ocupacion.HayNinos(g) ? 0.05f : 0.03f) * (0.3f + olor);
    }

    /// <summary>Usar la taza con la puerta abierta: qué tan probable es que una compañera se asome.</summary>
    public static class Indiscrecion
    {
        /// Mientras hay clases pasa mucha gente; en la tarde, casi nadie; de noche y en fin de semana, nadie.
        public static float Riesgo(bool cubiculoAbierto, bool entradaAbierta, float hora, bool finDeSemana)
        {
            if (!cubiculoAbierto || finDeSemana || hora < 7.5f || hora >= 19.5f) return 0f;
            return (hora < 14f ? 0.60f : 0.25f) * (entradaAbierta ? 1f : 0.55f);
        }

        /// Con la puerta cerrada lo más que pasa es que toquen.
        public static float Tocan(float hora, bool finDeSemana) => finDeSemana || hora < 7.5f || hora >= 14f ? 0f : 0.25f;
    }
}
