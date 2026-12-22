using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace Nbp
{
    public enum EstadoPapel { Limpio, Pipi, Popo, Rojo }

    /// <summary>Un pedazo de papel que alguien sacó.</summary>
    public class RegistroPapel
    {
        /// De qué baño salió, y en qué zona está tirado (vacío = afuera).
        public string origen, zona;
        public float largo;
        public int semilla;
        public PedazoPapel pedazo;
        public EstadoPapel estado;
        public bool mojado, enPiso;
        /// No es papel: es la toalla sanitaria usada de la maestra.
        public bool toalla;
        /// Hora absoluta del juego (días × 24 + hora) en que quedó ahí.
        public float cuando;
        public bool Sucio => estado != EstadoPapel.Limpio;
    }

    /// <summary>Cuánto papel le queda a un rollo y cuánto cuelga sin cortar.</summary>
    public class RegistroRollo
    {
        public const float Lleno = 9f;
        public float metros = Lleno, fuera, cuando;
    }

    /// <summary>
    /// Memoria del papel: lo que dejas tirado sigue ahí aunque te alejes (los pedazos no se van al descargarse la zona) y hasta que
    /// alguien lo recoja. De los rollos se guarda cuánto les queda. En los baños públicos se borra cuando la intendenta ya pasó a su hora.
    /// </summary>
    public static class MemoriaPapel
    {
        public static readonly List<RegistroPapel> Papeles = new();
        static readonly Dictionary<string, RegistroRollo> rollos = new();

        /// Hora absoluta del juego.
        public static float Ahora
        {
            get { var r = CicloDiaNoche.I != null ? CicloDiaNoche.I.Reloj : null; return r == null ? 0 : r.Dia * 24f + r.Hora; }
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        public static void Olvidar()
        {
            Papeles.Clear();
            rollos.Clear();
        }

        public static RegistroRollo Rollo(string nombre)
        {
            if (!rollos.TryGetValue(nombre, out var r)) rollos[nombre] = r = new RegistroRollo();
            return r;
        }

        /// Papel que salió de ese baño y todavía no está en su lugar.
        public static bool FaltaDe(string origen) => Papeles.Any(p => p.origen == origen);

        /// La intendenta ya pasó mientras la zona estaba descargada: se lleva lo que quedó de antes.
        public static int LimpiarLoViejo(string zona, float ahora)
        {
            foreach (var r in rollos.Where(x => x.Key.StartsWith(zona + "/")).Select(x => x.Value))
                if (HorarioLimpieza.TerminoEntre(r.cuando, ahora)) { r.metros = RegistroRollo.Lleno; r.fuera = 0; r.cuando = ahora; }
            var viejos = Papeles.Where(p => p.enPiso && p.zona == zona && HorarioLimpieza.TerminoEntre(p.cuando, ahora)).ToArray();
            foreach (var p in viejos) p.pedazo.Limpiar();
            var manchas = Mancha.Todas.Where(m => m.Zona == zona && HorarioLimpieza.TerminoEntre(m.Cuando, ahora)).ToArray();
            foreach (var m in manchas) m.Limpiar();
            return viejos.Length + manchas.Length;
        }
    }

    /// <summary>La intendenta limpia los baños solo a las 12:00 y a las 16:00, de lunes a viernes.</summary>
    public static class HorarioLimpieza
    {
        public static readonly float[] Horas = { 12f, 16f };
        /// Horas del juego que tiene para terminar.
        public const float Dura = 1f;

        /// ¿Le toca estar limpiando a esta hora?
        public static bool EnTurno(float hora, bool finDeSemana)
        {
            if (finDeSemana) return false;
            foreach (var h in Horas) if (hora >= h && hora < h + Dura) return true;
            return false;
        }

        /// ¿Terminó algún turno entre dos horas absolutas (días × 24 + hora; el día 1 es lunes)?
        public static bool TerminoEntre(float antes, float ahora)
        {
            for (int dia = Mathf.FloorToInt(antes / 24f); dia <= Mathf.FloorToInt(ahora / 24f); dia++)
            {
                if ((dia - 1) % 7 >= 5) continue;
                foreach (var h in Horas)
                {
                    float fin = dia * 24f + h + Dura;
                    // lo que se tiró a media limpieza todavía le toca en ese turno
                    if (antes < fin && fin <= ahora) return true;
                }
            }
            return false;
        }
    }
}
