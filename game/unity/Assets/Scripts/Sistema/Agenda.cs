namespace Nbp
{
    /// <summary>
    /// Dónde está cada grupo y cada maestra a cada hora. De aquí salen la gente que se ve, quién «está» en cada cuarto (Ocupacion) y dónde
    /// debe andar la que juega. El grupo 1 es el de natación; Diana, la del 4, desayuna a las 11 mientras su grupo está con Ivette.
    /// </summary>
    public static class Agenda
    {
        public const int Grupos = 4;
        /// Como en cualquier escuela: grado y grupo.
        public static string Salon(int g) => $"{UnityEngine.Mathf.Min(g, 3)}{(char)('A' + g - 1)}";
        /// A qué hora ya se fueron todos los niños.
        public const float SeFueron = 13.5f;
        /// La junta en la sala de maestras: ya sin niños en el kinder.
        public const string Junta = "junta";
        public const float JuntaDesde = 14f, JuntaHasta = 14.9f;
        public static bool EnJunta(float hora, bool finDeSemana) => !finDeSemana && hora >= JuntaDesde && hora < JuntaHasta;
        /// ¿Queda alguna maestra en el kinder?
        public static bool HayMaestras(float hora, bool finDeSemana) => !finDeSemana && hora >= 7.5f && hora < JuntaHasta;
        public const string Patio = "patio", Reja = "jardin";

        /// Sala donde está el grupo; null si no hay niños en el kinder.
        public static string Ninos(int g, float hora, bool finDeSemana)
        {
            switch (HorarioEscolar.En(hora, finDeSemana))
            {
                case Periodo.Entrada: case Periodo.Receso: return Patio;
                case Periodo.Salida: return hora < SeFueron ? Reja : null;
                case Periodo.Natacion when g == 1: return "alberca";
                case Periodo.Clases: case Periodo.Natacion:
                    if (g == 3 && hora >= 9f && hora < 9.5f || g == 4 && hora >= 11f && hora < 11.5f) return "biblioteca";
                    if (g == 2 && hora >= 11.5f && hora < 12f) return "audiovisual";
                    return "salon_" + g;
                default: return null;
            }
        }

        /// Sala donde está su maestra; null si no ha llegado o ya se fue.
        public static string Maestra(int g, float hora, bool finDeSemana)
        {
            if (EnJunta(hora, finDeSemana)) return Junta;
            var p = HorarioEscolar.En(hora, finDeSemana);
            if (!HorarioEscolar.HayNinos(p)) return null;
            if (p == Periodo.Entrada || p == Periodo.Salida && hora >= SeFueron) return "salon_" + g;
            if (g == 4 && hora >= 11f && hora < 11.5f) return "comedor";
            if (g == 1 && PlanNatacion.HoraDeMaestra(hora, finDeSemana)) return "alberca";
            return Ninos(g, hora, finDeSemana);
        }

        /// Quién está en esa sala, contando a la que juega como si estuviera donde le toca.
        public static Gente En(string sala, float hora, bool finDeSemana)
        {
            bool ninos = false, maestras = false;
            for (int g = 1; g <= Grupos; g++)
            {
                ninos |= Ninos(g, hora, finDeSemana) == sala;
                maestras |= Maestra(g, hora, finDeSemana) == sala;
            }
            return ninos ? (maestras ? Gente.MaestrosYNinos : Gente.SoloNinos) : maestras ? Gente.SoloMaestros : Gente.Nadie;
        }
    }
}
