namespace Nbp
{
    public enum Gente { Nadie, SoloMaestros, SoloNinos, MaestrosYNinos }

    /// <summary>
    /// Quién está en cada espacio según el horario. De aquí salen el sonido de fondo y el riesgo de que te descubran.
    /// Los salones y los lugares de paso de cada grupo salen de la Agenda, la misma que mueve a la gente que se ve.
    /// </summary>
    public static class Ocupacion
    {
        /// <param name="sala">Id de la sala (salon_1, banos_ninas, alberca…); vacío o patio = al aire libre.</param>
        public static Gente En(string sala, float hora, bool finDeSemana)
        {
            if (sala == Agenda.Junta) return Agenda.En(sala, hora, finDeSemana);
            var p = HorarioEscolar.En(hora, finDeSemana);
            if (p is Periodo.Noche or Periodo.FinDeSemana or Periodo.Tarde) return Gente.Nadie;
            float minuto = (hora - (int)hora) * 60f;
            bool clases = p is Periodo.Clases or Periodo.Natacion;
            switch (sala)
            {
                case "salon_1" or "salon_2" or "salon_3" or "salon_4" or "alberca" or "audiovisual" or "comedor": return Agenda.En(sala, hora, finDeSemana);
                // en clases van al baño solos, a ratos; en el receso siempre hay
                case "banos_ninos" or "banos_ninas": return p == Periodo.Receso || (clases && minuto is >= 20f and < 30f) ? Gente.SoloNinos : Gente.Nadie;
                case "banos_maestras": return p == Periodo.Receso ? Gente.SoloMaestros : Gente.Nadie;
                case "biblioteca": return p == Periodo.Receso ? Gente.SoloNinos : Ocupacion.HayNinos(Agenda.En(sala, hora, finDeSemana)) ? Gente.MaestrosYNinos : Gente.SoloMaestros;      // Ivette siempre está
                case "direccion": return Gente.SoloMaestros;
                case "tienda" or "calle_1" or "calle_2" or "callejon_1" or "callejon_2" or "callejon_2b" or "casona": return Gente.Nadie;      // en la tienda está doña Teófila en persona
                case "alberca_entrada": return En("alberca", hora, finDeSemana);
                case "pozo" or "sentencias" or "intendencia" or "maquinas" or "vestidor_ninas" or "vestidor_ninos" or "vestidor_maestras": return Gente.Nadie;
                default: return clases || p == Periodo.Salida && hora >= Agenda.SeFueron ? Gente.Nadie : Gente.MaestrosYNinos;      // patio, jardín, pasillo y explanada
            }
        }

        public static Gente Ahora(string sala)
        {
            var r = CicloDiaNoche.I != null ? CicloDiaNoche.I.Reloj : null;
            return r == null ? Gente.Nadie : En(sala, r.Hora, r.FinDeSemana);
        }

        /// A menos de esto de un niño que se vea, no se hace nada del cuerpo, diga lo que diga el horario.
        public const float LejosDeUnNino = 12f;
        /// ¿Hay niños donde está la maestra? Por horario o porque ahí se ven.
        public static bool HayNinosAqui => HayNinos(Ahora(GestorZonas.I?.SalaActual?.id)) || (ControladorPrimeraPersona.I != null && Nino.Cerca(ControladorPrimeraPersona.I.transform.position, LejosDeUnNino));

        public static bool HayNinos(Gente g) => g is Gente.SoloNinos or Gente.MaestrosYNinos;

        /// Qué tan probable es que esa gente encuentre lo que dejaste.
        public static float Descubre(Gente g) => g switch { Gente.MaestrosYNinos => 0.95f, Gente.SoloMaestros => 0.85f, Gente.SoloNinos => 0.6f, _ => 0f };
    }
}
