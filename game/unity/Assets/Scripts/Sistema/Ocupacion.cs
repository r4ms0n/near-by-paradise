namespace Nbp
{
    public enum Gente { Nadie, SoloMaestros, SoloNinos, MaestrosYNinos }

    /// <summary>
    /// Quién está en cada espacio según el horario. De aquí salen el sonido de fondo y el riesgo de que te descubran.
    /// Mientras no haya niños y maestras caminando (entrega J3), esta tabla es la que dice quién «está».
    /// </summary>
    public static class Ocupacion
    {
        /// <param name="sala">Id de la sala (salon_1, banos_ninas, alberca…); vacío o patio = al aire libre.</param>
        public static Gente En(string sala, float hora, bool finDeSemana)
        {
            var p = HorarioEscolar.En(hora, finDeSemana);
            if (p is Periodo.Noche or Periodo.FinDeSemana or Periodo.Tarde) return Gente.Nadie;
            float minuto = (hora - (int)hora) * 60f;
            bool clases = p is Periodo.Clases or Periodo.Natacion;
            switch (sala)
            {
                case "salon_1": return p == Periodo.Clases ? Gente.MaestrosYNinos : p is Periodo.Entrada or Periodo.Salida ? Gente.SoloMaestros : Gente.Nadie;   // en natación, su grupo está en la alberca
                case "salon_2" or "salon_3": return clases ? Gente.MaestrosYNinos : p is Periodo.Entrada or Periodo.Salida ? Gente.SoloMaestros : Gente.Nadie;
                case "alberca": return p == Periodo.Natacion ? Gente.MaestrosYNinos : Gente.Nadie;
                // en clases van al baño solos, a ratos; en el receso siempre hay
                case "banos_ninos" or "banos_ninas": return p == Periodo.Receso || (clases && minuto is >= 20f and < 30f) ? Gente.SoloNinos : Gente.Nadie;
                case "banos_maestras": return p == Periodo.Receso ? Gente.SoloMaestros : Gente.Nadie;
                case "biblioteca": return p == Periodo.Receso ? Gente.SoloNinos : hora is >= 9f and < 9.5f ? Gente.MaestrosYNinos : Gente.SoloMaestros;
                case "direccion": return Gente.SoloMaestros;
                case "audiovisual": return hora is >= 11.5f and < 12f ? Gente.MaestrosYNinos : Gente.Nadie;
                case "comedor": return hora is >= 11f and < 11.5f ? Gente.SoloMaestros : Gente.Nadie;
                case "sentencias" or "intendencia" or "maquinas" or "vestidor_ninas" or "vestidor_ninos" or "vestidor_maestras": return Gente.Nadie;
                default: return clases ? Gente.Nadie : Gente.MaestrosYNinos;      // patio, jardín, pasillo y explanada
            }
        }

        public static Gente Ahora(string sala)
        {
            var r = CicloDiaNoche.I != null ? CicloDiaNoche.I.Reloj : null;
            return r == null ? Gente.Nadie : En(sala, r.Hora, r.FinDeSemana);
        }

        public static bool HayNinos(Gente g) => g is Gente.SoloNinos or Gente.MaestrosYNinos;

        /// Qué tan probable es que esa gente encuentre lo que dejaste.
        public static float Descubre(Gente g) => g switch { Gente.MaestrosYNinos => 0.95f, Gente.SoloMaestros => 0.85f, Gente.SoloNinos => 0.6f, _ => 0f };
    }
}
