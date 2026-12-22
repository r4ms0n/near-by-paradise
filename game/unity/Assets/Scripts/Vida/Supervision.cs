using UnityEngine;

namespace Nbp
{
    /// <summary>
    /// La ronda de la directora: dos veces al día, a una hora que nadie sabe, puede salir a ver si cada maestra está con su grupo. Y los
    /// permisos para salir del salón. Sin escena, para probarlo.
    /// </summary>
    public static class Supervision
    {
        /// El grupo de la maestra que se controla (en J3 dependerá de la cuenta).
        public const string Salon = "salon_1";
        /// En qué tramo del día puede salir cada ronda: siempre en clases, y con tiempo de volver antes del timbre.
        static readonly (float desde, float hasta)[] Tramos = { (8.25f, 8.75f), (11.25f, 12.25f) };
        public static int Rondas => Tramos.Length;
        public const float Seguido = 0.8f;

        /// Un número de 0 a 1 que depende solo del día y la ronda: el mismo aunque se cierre la app.
        static float Dado(int dia, int ronda, int sal) => Mathf.Repeat(Mathf.Sin(dia * 12.9898f + ronda * 78.233f + sal * 37.719f) * 43758.547f, 1f);

        public static bool Sale(int dia, int ronda) => Dado(dia, ronda, 1) < Seguido;
        public static float Hora(int dia, int ronda) => Mathf.Lerp(Tramos[ronda].desde, Tramos[ronda].hasta, Dado(dia, ronda, 2));

        /// ¿Le toca salir ahora? Tiene un cuarto de hora para hacerlo; si estaba ocupada más tiempo, ya no va.
        public static bool Toca(int dia, int ronda, float hora, bool finDeSemana) =>
            !finDeSemana && Sale(dia, ronda) && hora >= Hora(dia, ronda) && hora < Hora(dia, ronda) + 0.25f;

        /// Lo que se paga del día según las veces que no la encontró: una, la mitad; dos, nada.
        public static int Pago(int sueldo, int faltas) => faltas <= 0 ? sueldo : faltas == 1 ? sueldo / 2 : 0;
    }

    public enum Razon { Ninguna, Toalla, Limpiarse, Normal }

    public static class Permisos
    {
        /// Horas del juego que da para cada cosa.
        public static float Horas(Razon r) => r switch { Razon.Toalla => 1f, Razon.Limpiarse => 0.75f, Razon.Normal => 0.5f, _ => 0f };

        /// Por qué se lo daría. Lo urgente siempre; el normal, una vez al día (dos con la medalla de la semana sin quejas).
        public static Razon Para(Higiene h, Expediente e, float ahora)
        {
            if (h.YaCasi(ahora) || (h.EnPeriodo(ahora) && h.bolso == 0)) return Razon.Toalla;
            if (h.Olor(ahora) >= Higiene.SeNota) return Razon.Limpiarse;
            return e.permisosHoy < (e.Tiene(Medallas.Semana) ? 2 : 1) ? Razon.Normal : Razon.Ninguna;
        }
    }
}
