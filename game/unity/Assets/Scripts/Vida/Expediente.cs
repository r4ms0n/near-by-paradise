using System;
using System.Collections.Generic;
using UnityEngine;

namespace Nbp
{
    public enum Rango { Junior, Mid, Senior }

    /// <summary>Lo que abre cada rango: el llavero y la caseta de máquinas, y ver las grabaciones enfrente de la directora.</summary>
    public enum Permiso { Llaves, Caseta, Camaras }

    public static class Rangos
    {
        public const int ParaMid = 200, ParaSenior = 600;
        public static Rango De(int puntos) => puntos >= ParaSenior ? Rango.Senior : puntos >= ParaMid ? Rango.Mid : Rango.Junior;
        public static int Sueldo(Rango r) => r switch { Rango.Senior => 150, Rango.Mid => 110, _ => 80 };
        public static bool Abre(Rango r, Permiso p) => p switch { Permiso.Camaras => r >= Rango.Senior, _ => r >= Rango.Mid };
        /// Puntos que faltan para subir; 0 si ya es Senior.
        public static int Faltan(int puntos) => puntos >= ParaSenior ? 0 : (puntos >= ParaMid ? ParaSenior : ParaMid) - puntos;
    }

    public class Medalla
    {
        public readonly string id, nombre, como;
        /// No se dice cómo se gana hasta que se gana.
        public readonly bool secreta;
        public Medalla(string id, string nombre, string como, bool secreta = false) { this.id = id; this.nombre = nombre; this.como = como; this.secreta = secreta; }
    }

    public static class Medallas
    {
        public const string Mes = "mes", Semana = "semana", Manos = "manos", Salvavidas = "salvavidas", Fantasma = "fantasma", Perfecto = "perfecto", Desastre = "desastre", Fresca = "fresca", Puntual = "puntual", Rescate = "rescate", Mayor = "mayor", Cadena = "cadena";

        public static readonly Medalla[] Todas =
        {
            new(Mes, "Maestra ejemplar del mes", "20 días trabajados con 2 quejas o menos"),
            new(Semana, "Semana sin quejas", "5 días trabajados seguidos sin una queja"),
            new(Manos, "Manos limpias", "Lávate las manos 5 veces antes de que te delaten"),
            new(Salvavidas, "Salvavidas del baño", "Prende la bomba cuando el tinaco esté por acabarse"),
            new(Fresca, "Fresca como lechuga", "5 días trabajados seguidos sin que nadie note un olor"),
            new(Puntual, "Nunca falta", "10 rondas de la directora con tu grupo"),
            new(Rescate, "Guardavidas", "Aviéntale el salvavidas a un niño que se cansó de nadar"),
            new(Mayor, "La Cochina Mayor", "Todas las travesuras del manual, sin faltar una", secreta: true),
            new(Cadena, "Nadie se salva", "4 vomitaron una tras otra", secreta: true),
            new(Fantasma, "La fantasma", "3 maldades que nadie descubrió", secreta: true),
            new(Perfecto, "Crimen perfecto", "10 maldades que nadie descubrió", secreta: true),
            new(Desastre, "Desastre anónimo", "Un accidente enorme del que nadie supo", secreta: true),
        };

        public static Medalla Por(string id) => Array.Find(Todas, m => m.id == id);
    }

    /// <summary>El turno de la maestra: de lunes a viernes, de 8 a 14 h. Las horas son absolutas (días × 24 + hora; el día 1 es lunes).</summary>
    public static class Turno
    {
        public const float Entra = 8f, Sale = 14f, HorasParaCobrar = 3f;
        /// La entrega del grupo en la reja: desde el timbre de salida y hasta 20 minutos después.
        public const float Entrega = 13f, EntregaHasta = 13.34f;

        static bool Laboral(int dia) => (dia - 1) % 7 < 5;

        /// Horas de trabajo que hubo en ese tramo.
        public static float HorasEntre(float antes, float ahora)
        {
            float total = 0f;
            for (int dia = Mathf.FloorToInt(antes / 24f); dia <= Mathf.FloorToInt(ahora / 24f); dia++)
                if (Laboral(dia)) total += Mathf.Max(0f, Mathf.Min(ahora, dia * 24f + Sale) - Mathf.Max(antes, dia * 24f + Entra));
            return total;
        }

        /// ¿Terminó el turno en ese tramo?
        public static bool TerminoEntre(float antes, float ahora)
        {
            for (int dia = Mathf.FloorToInt(antes / 24f); dia <= Mathf.FloorToInt(ahora / 24f); dia++)
                if (Laboral(dia) && antes < dia * 24f + Sale && dia * 24f + Sale <= ahora) return true;
            return false;
        }

        public static bool TocaEntregar(float hora, bool finDeSemana) => !finDeSemana && hora >= Entrega && hora < EntregaHasta;
    }

    /// <summary>
    /// Dinero, puntos de maestra ejemplar, rango y medallas. Sin escena: el juego le avisa lo que pasó y él lleva la cuenta.
    /// </summary>
    [Serializable]
    public class Expediente
    {
        public const int PagoLimpiar = 5, PagoEntrega = 15, MultaQueja = 30;
        public const int PuntosDia = 10, PuntosLimpiar = 3, PuntosEntrega = 5, PuntosQueja = 20, PuntosRonda = 3, PuntosFalta = 10, PuntosPena = 3;
        /// Más limpiezas que estas en un día ya no se pagan: si no, convendría ensuciar para cobrar.
        public const int LimpiezasPagadas = 2;

        public int dinero = 100, puntos;
        public float horasHoy;
        public int quejasHoy, limpiezasHoy;
        public bool entregoHoy;
        /// Rondas de la directora: cuántas veces no la encontró hoy, y cuántas sí en total.
        public int faltasHoy, rondasBien;
        public int permisosHoy;
        /// Hasta cuándo puede andar fuera del salón (hora absoluta).
        public float permisoHasta;
        /// Veces que hoy la vieron en la taza con la puerta abierta, y que le notaron un olor.
        public int vistaHoy, penasHoy, rachaFresca;
        /// Secretos que ya encontró (docs/juego-secretos.md).
        public List<string> secretos = new();
        /// Credencial de buceo: abre la puerta del pozo.
        public bool credencial;
        /// Cuánto sabe de travesuras (ver Manual): 0 nada, 1 ya le dio risa, 2 tiene el manual.
        public int malicia;
        /// Reparte lo que cambia de una cuenta a otra, como en qué inodoro está el manual.
        public int semilla;
        /// El inodoro ya le contestó.
        public bool contesto;
        public int diasTrabajados, racha, diasMes, quejasMes, quejasTotal;
        public int lavadas, impunes;
        /// Último día que tomó toallitas del casillero 4.
        public int diaToallitas;
        public List<string> medallas = new();
        /// Páginas del manual que encontró (1 a 4), maldades puestas, y cuáles ya le salieron (ver Jugadas).
        public List<int> paginas = new();
        public List<Trampa> trampas = new();
        public List<string> jugadas = new();
        /// Puntos de cochina: no suben de rango, son otra fama.
        public int cochina;
        /// Cuántas le ha hecho a cada maestra, por grupo.
        public int[] contra = new int[5];
        /// Quién salió con algo pegado en la foto del ciclo (0 = nadie).
        public int foto;
        /// Cuántas comieron de lo que no debían y a qué hora les hace efecto.
        public int enfermas;
        public float corren;

        public bool SabeLa(int pagina) => malicia >= Manual.Cochina && paginas.Contains(pagina);
        public int Contra(int grupo) => grupo > 0 && contra != null && grupo < contra.Length ? contra[grupo] : 0;
        public int Molestar(int grupo) { if (contra == null || contra.Length < 5) contra = new int[5]; return ++contra[grupo]; }
        /// Le salió una. Devuelve si es la primera vez que la hace.
        public bool Cometer(string id, int cuantos)
        {
            cochina += cuantos;
            if (jugadas.Contains(id)) return false;
            jugadas.Add(id);
            if (Array.TrueForAll(Jugadas.Todas, j => jugadas.Contains(j.id))) Ganar(Medallas.Mayor);
            return true;
        }

        /// Cuatro vomitaron una tras otra.
        public void CadenaCompleta() => Ganar(Medallas.Cadena);

        public Rango Rango => Rangos.De(puntos);
        public bool Tiene(string medalla) => medallas.Contains(medalla);

        /// Las que se ganaron desde la última vez que se preguntó (para anunciarlas).
        [NonSerialized] readonly Queue<Medalla> nuevas = new();
        public bool HayNueva(out Medalla m) => nuevas.TryDequeue(out m);

        void Ganar(string id)
        {
            if (Tiene(id)) return;
            medallas.Add(id);
            nuevas.Enqueue(Medallas.Por(id));
        }

        public bool Pagar(int cuanto)
        {
            if (cuanto > dinero) return false;
            dinero -= cuanto;
            return true;
        }

        public void Trabajar(float horas) => horasHoy += horas;

        /// Se acabó el turno. Devuelve lo que cobró (0 si casi no trabajó).
        public int CerrarDia()
        {
            int pago = 0;
            if (horasHoy >= Turno.HorasParaCobrar)
            {
                pago = Supervision.Pago(Rangos.Sueldo(Rango), faltasHoy);
                dinero += pago;
                diasTrabajados++;
                diasMes++;
                if (quejasHoy == 0) { puntos += PuntosDia; racha++; } else racha = 0;
                rachaFresca = penasHoy == 0 ? rachaFresca + 1 : 0;
                if (rachaFresca >= 5) Ganar(Medallas.Fresca);
                if (racha >= 5) Ganar(Medallas.Semana);
                if (diasMes >= 20)
                {
                    if (quejasMes <= 2) Ganar(Medallas.Mes);
                    diasMes = quejasMes = 0;
                }
            }
            horasHoy = 0f;
            quejasHoy = limpiezasHoy = faltasHoy = permisosHoy = vistaHoy = penasHoy = 0;
            entregoHoy = false;
            return pago;
        }

        /// Limpió algo. Devuelve lo que le pagaron.
        public int Limpiar()
        {
            if (++limpiezasHoy > LimpiezasPagadas) return 0;
            dinero += PagoLimpiar;
            puntos += PuntosLimpiar;
            return PagoLimpiar;
        }

        /// Llevó a su grupo a la reja a tiempo. Una vez al día.
        public int Entregar()
        {
            if (entregoHoy) return 0;
            entregoHoy = true;
            dinero += PagoEntrega;
            puntos += PuntosEntrega;
            return PagoEntrega;
        }

        void Perder(int cuantos) => puntos = Mathf.Max(0, puntos - cuantos);

        /// La directora pasó por su salón.
        public void Ronda(bool estaba)
        {
            if (estaba) { puntos += PuntosRonda; if (++rondasBien >= 10) Ganar(Medallas.Puntual); }
            else { faltasHoy++; Perder(PuntosFalta); }
        }

        public bool ConPermiso(float ahora) => ahora < permisoHasta;

        public void DarPermiso(float hasta) { permisoHasta = hasta; permisosHoy++; }

        /// Alguien le notó el olor: no es queja, pero qué pena.
        public void Pena() { penasHoy++; Perder(PuntosPena); }

        /// La vieron en la taza con la puerta abierta. Devuelve si ya es para queja (la segunda del día).
        public bool Vista() { Perder(PuntosPena); return ++vistaHoy >= 2; }

        /// Se supo quién había sido. Si se la habían echado a ella, le regresan la multa y los puntos.
        public void Aclarar(int premio, int gana, bool laCulparon)
        {
            dinero += premio + (laCulparon ? MultaQueja : 0);
            puntos += gana + (laCulparon ? PuntosQueja : 0);
            if (!laCulparon) return;
            quejasHoy = Mathf.Max(0, quejasHoy - 1);
            ArrancarQueja();
        }

        /// Devuelve si es nuevo.
        public bool Descubrir(string secreto)
        {
            if (secretos.Contains(secreto)) return false;
            secretos.Add(secreto);
            return true;
        }

        /// Queja en dirección. Devuelve lo que le descontaron (nunca queda debiendo).
        public int Queja()
        {
            quejasHoy++; quejasMes++; quejasTotal++;
            racha = 0;
            int multa = Mathf.Min(MultaQueja, dinero);
            dinero -= multa;
            Perder(PuntosQueja);
            return multa;
        }

        /// Se lavó las manos sin que nadie se las viera sucias.
        public void ManosLavadas() { if (++lavadas >= 5) Ganar(Medallas.Manos); }

        /// Prendió la bomba cuando ya casi no quedaba agua.
        public void SalvoElAgua() => Ganar(Medallas.Salvavidas);

        public const int PagoRescate = 40, PuntosRescate = 15;
        /// Le aventó el salvavidas a un niño cansado. Devuelve lo que le dieron.
        public int Rescatar()
        {
            dinero += PagoRescate;
            puntos += PuntosRescate;
            Ganar(Medallas.Rescate);
            return PagoRescate;
        }

        /// Una hoja menos en el archivero.
        public void ArrancarQueja()
        {
            quejasMes = Mathf.Max(0, quejasMes - 1);
            quejasTotal = Mathf.Max(0, quejasTotal - 1);
        }

        /// La intendenta limpió algo que nadie descubrió.
        public void Impune(bool enorme)
        {
            impunes++;
            if (impunes >= 3) Ganar(Medallas.Fantasma);
            if (impunes >= 10) Ganar(Medallas.Perfecto);
            if (enorme) Ganar(Medallas.Desastre);
        }
    }
}
