using UnityEngine;

namespace Nbp
{
    /// <summary>
    /// Reloj del juego: cuánto dura un día en minutos reales (24 por defecto: 1 minuto real = 1 hora del juego),
    /// qué hora es y qué día de la semana. Sin dependencias de la escena, para poder probarlo.
    /// </summary>
    public class RelojJuego
    {
        public static readonly string[] Dias = { "Lunes", "Martes", "Miércoles", "Jueves", "Viernes", "Sábado", "Domingo" };

        float minutosRealesPorDia;
        float hora;

        /// Minutos reales que dura un día completo del juego (mínimo 0.1).
        public float MinutosRealesPorDia
        {
            get => minutosRealesPorDia;
            set => minutosRealesPorDia = Mathf.Max(0.1f, value);
        }

        /// Hora del juego en [0, 24): 13.5 son las 13:30.
        public float Hora
        {
            get => hora;
            set => hora = Mathf.Repeat(value, 24f);
        }

        /// Días transcurridos: 1 = lunes, 6 = sábado, 8 = el lunes siguiente.
        public int Dia { get; set; }

        public RelojJuego(float minutosRealesPorDia = 24f, float horaInicial = 8f, int dia = 1)
        {
            MinutosRealesPorDia = minutosRealesPorDia;
            Hora = horaInicial;
            Dia = Mathf.Max(1, dia);
        }

        public float HorasPorSegundoReal => 24f / (MinutosRealesPorDia * 60f);

        /// Avanza el reloj. Devuelve cuántas medianoches cruzó.
        public int Avanzar(float segundosReales)
        {
            if (segundosReales <= 0) return 0;
            float nueva = hora + segundosReales * HorasPorSegundoReal;
            int vueltas = Mathf.FloorToInt(nueva / 24f);
            Dia += vueltas;
            hora = nueva - vueltas * 24f;
            return vueltas;
        }

        public int Horas => Mathf.FloorToInt(hora);
        public int Minutos => Mathf.Min(59, Mathf.FloorToInt((hora - Horas) * 60f));
        public string Texto => $"{Horas:00}:{Minutos:00}";
        public string NombreDia => Dias[(Dia - 1) % 7];
        public bool FinDeSemana => (Dia - 1) % 7 >= 5;
        public Periodo Periodo => HorarioEscolar.En(hora, FinDeSemana);
    }

    public enum Periodo { Noche, Entrada, Clases, Natacion, Receso, Salida, Tarde, FinDeSemana }

    /// <summary>Horario escolar: qué toca a cada hora y cuándo suena el timbre.</summary>
    public static class HorarioEscolar
    {
        /// Inicio de cada bloque del día, en orden.
        static readonly (float inicio, Periodo periodo)[] Bloques =
        {
            (0f, Periodo.Noche), (7.5f, Periodo.Entrada), (8f, Periodo.Clases), (9.5f, Periodo.Natacion),
            (10.5f, Periodo.Receso), (11f, Periodo.Clases), (13f, Periodo.Salida), (14f, Periodo.Tarde), (19.5f, Periodo.Noche),
        };

        /// Inicio de clases, inicio y fin del receso, y salida.
        public static readonly float[] Timbres = { 8f, 10.5f, 11f, 13f };

        public static Periodo En(float hora, bool finDeSemana = false)
        {
            hora = Mathf.Repeat(hora, 24f);
            if (finDeSemana) return hora >= 7.5f && hora < 19.5f ? Periodo.FinDeSemana : Periodo.Noche;
            var p = Periodo.Noche;
            foreach (var (inicio, periodo) in Bloques)
                if (hora >= inicio) p = periodo;
            return p;
        }

        /// ¿Hay niños en el kinder?
        public static bool HayNinos(Periodo p) => p is Periodo.Entrada or Periodo.Clases or Periodo.Natacion or Periodo.Receso or Periodo.Salida;

        /// ¿Toca timbre en el tramo (antes, ahora]? Contempla el paso por la medianoche.
        public static bool TimbreEntre(float antes, float ahora, bool finDeSemana = false)
        {
            if (finDeSemana) return false;
            foreach (var t in Timbres)
            {
                if (ahora >= antes) { if (t > antes && t <= ahora) return true; }
                else if (t > antes || t <= ahora) return true;
            }
            return false;
        }

        /// ¿Es momento de tocar el timbre? (dentro de unos minutos del horario). Tocarlo en otro momento es travesura.
        public static bool EsHoraDeTimbre(float hora, bool finDeSemana = false, float toleranciaHoras = 0.1f)
        {
            if (finDeSemana) return false;
            foreach (var t in Timbres)
                if (Mathf.Abs(Mathf.DeltaAngle(hora * 15f, t * 15f)) / 15f <= toleranciaHoras) return true;
            return false;
        }

        /// Qué anuncia el timbre que acaba de sonar, para que se sepa por qué sonó.
        public static string AvisoDeTimbre(float hora) => En(hora) switch
        {
            Periodo.Receso => "Timbre: ¡es hora del receso!",
            Periodo.Salida => "Timbre: hora de la salida.",
            Periodo.Clases when hora < 10f => "Timbre: empiezan las clases.",
            Periodo.Clases => "Timbre: se acabó el receso.",
            _ => "Timbre.",
        };

        public static string Nombre(Periodo p) => p switch
        {
            Periodo.Noche => "Noche",
            Periodo.Entrada => "Entrada",
            Periodo.Clases => "Clases",
            Periodo.Natacion => "Natación",
            Periodo.Receso => "Receso",
            Periodo.Salida => "Salida",
            Periodo.Tarde => "Tarde",
            _ => "Fin de semana",
        };
    }

    /// <summary>Posición del sol según la hora: sale a las 6:30 por el este y se pone a las 19:30 por el oeste.</summary>
    public static class Sol
    {
        public const float Amanecer = 6.5f, Atardecer = 19.5f, ElevacionMaxima = 68f;

        static float Avance(float hora) => (Mathf.Repeat(hora, 24f) - Amanecer) / (Atardecer - Amanecer);

        /// Grados sobre el horizonte (negativo de noche).
        public static float Elevacion(float hora)
        {
            float t = Avance(hora);
            if (t < 0f) t = Mathf.Max(t, -0.5f);
            if (t > 1f) t = Mathf.Min(t, 1.5f);
            return ElevacionMaxima * Mathf.Sin(t * Mathf.PI);
        }

        /// Hacia dónde viaja la luz (grados alrededor de y en Unity): por la mañana viene del este (+x) y va al oeste.
        public static float Azimut(float hora) => Mathf.Repeat(270f + 180f * Mathf.Clamp01(Avance(hora)), 360f);

        /// Cuánta luz de día hay: 0 de noche, 1 a pleno sol (con crepúsculo suave).
        public static float Luz(float hora) => Mathf.Clamp01((Elevacion(hora) + 6f) / 24f);

        /// Qué tan naranja se ve el cielo: máximo con el sol bajito, en el amanecer y el atardecer.
        public static float Crepusculo(float hora) => Mathf.Clamp01(1f - Mathf.Abs(Elevacion(hora) - 3f) / 12f);

        public static bool EsDeNoche(float hora) => Luz(hora) < 0.3f;
    }
}
