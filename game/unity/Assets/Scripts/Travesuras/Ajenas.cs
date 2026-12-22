using System.Collections.Generic;
using UnityEngine;

namespace Nbp
{
    /// <summary>Lo que hacen las otras maestras cuando nadie las ve (sin escena, para probarlo): cada una con su estilo, su hora y su pista.</summary>
    public static class Culpa
    {
        public class Estilo { public string id, pista; public EstadoPapel que; public float desde, hasta; public Vector3 punto; }

        /// Siempre en clases, en un lugar donde a esa hora no hay niños. Los puntos son de Unity.
        public static readonly Estilo[] Estilos =
        {
            new() { id = "selene", que = EstadoPapel.Popo, desde = 12.05f, hasta = 12.6f, punto = new(24.0f, 0.031f, -22.3f), pista = "Junto quedó un cabello negro, largo y lacio." },
            new() { id = "miranda", que = EstadoPapel.Pipi, desde = 9.6f, hasta = 10.2f, punto = new(14.4f, 0.005f, -15.9f), pista = "Alguien se retocó aquí: hay un labial rojo sin tapa." },
            new() { id = "yunina", que = EstadoPapel.Pipi, desde = 8.4f, hasta = 9.2f, punto = new(19.4f, 0.031f, -7.6f), pista = "Se le cayó un botón de bata, de cuadritos naranjas." },
            new() { id = "diana", que = EstadoPapel.Popo, desde = 11.15f, hasta = 11.4f, punto = new(18.6f, 0.005f, -14.6f), pista = "Hay migajas de molletes todavía calientes." },
        };

        public static Estilo De(string id) => System.Array.Find(Estilos, e => e.id == id);

        static float Dado(int dia, int quien, int sal) => Mathf.Repeat(Mathf.Sin(dia * 91.7f + quien * 47.13f + sal * 13.37f) * 24634.63f, 1f);

        /// Cada una lo hace más o menos un día de cada tres.
        public static bool Toca(int dia, int grupo) => Dado(dia, grupo, 1) < 0.35f;
        public static float Hora(int dia, int grupo) { var e = Estilos[grupo - 1]; return Mathf.Lerp(e.desde, e.hasta, Dado(dia, grupo, 2)); }

        /// Lo encontraron y nadie vio quién fue: ¿se la echan a la que juega? Si estaba con su grupo, casi nunca. Si ya la traen contra ella, más.
        public static bool SeLaEchan(double dado, bool conSuGrupo, bool enojada) => dado < (conSuGrupo ? 0.12f : 0.5f) + (enojada ? 0.2f : 0f);

        public const int Premio = 20, PuntosPorAcertar = 10;
    }

    /// <summary>
    /// Lleva las maldades de las compañeras: aparece solo la evidencia, nunca se ve cómo pasó, y no cuando la maestra está ahí. La puede
    /// limpiar, buscarle pistas y acusar en dirección a quien crea que fue. Si se equivoca, la queja es para ella.
    /// </summary>
    public class Ajenas : MonoBehaviour
    {
        public static Ajenas I { get; private set; }

        public class Caso { public string autor, lugar; public int dia; public bool culpada, sabe; public Necesidad que; }

        /// Los de hoy y ayer que ella conoce (los vio, o se los echaron).
        public readonly List<Caso> casos = new();
        readonly HashSet<string> hechas = new();
        /// Quién le trae coraje, y hasta qué día.
        readonly Dictionary<string, int> enojo = new();
        readonly System.Random azar = new(System.Environment.TickCount + 83);
        float revisar;
        public int Hechas { get; private set; }

        void Awake() => I = this;

        public static bool EnPruebas { get; set; }
        static RelojJuego Reloj => CicloDiaNoche.I.Reloj;

        void Update()
        {
            revisar -= Time.deltaTime;
            if (revisar > 0f || !Cuenta.Elegida || (PruebaAutomatica.EnPrueba && !EnPruebas)) return;
            revisar = 2f;
            var r = Reloj;
            casos.RemoveAll(c => c.dia < r.Dia - 1);
            if (r.FinDeSemana) return;
            for (int g = 1; g <= Agenda.Grupos; g++)
            {
                if (g == Cuenta.Grupo || !Culpa.Toca(r.Dia, g)) continue;
                float h = Culpa.Hora(r.Dia, g);
                if (r.Hora < h || r.Hora > h + 0.4f || hechas.Contains($"{r.Dia}/{g}")) continue;
                if (Hacer(g)) hechas.Add($"{r.Dia}/{g}");
            }
        }

        /// Devuelve si se pudo: con niños o con la maestra cerca, mejor no.
        public bool Hacer(int g)
        {
            var e = Culpa.Estilos[g - 1];
            var sala = GestorZonas.I.SalaEn(e.punto);
            if (Ocupacion.HayNinos(Ocupacion.Ahora(sala?.id)) || Nino.Cerca(e.punto, Ocupacion.LejosDeUnNino)) return false;
            if (Vector3.Distance(ControladorPrimeraPersona.I.transform.position, e.punto) < 9f) return false;
            var n = Necesidad.Crear(e.que, Cuerpo.I.materiales, e.punto, (float)azar.NextDouble());
            n.Autor = e.id;
            Hechas++;
            Debug.Log($"[NBP] maldad ajena: {e.id} · {e.que} en {sala?.nombre ?? "el patio"} · {Reloj.Texto}");
            return true;
        }

        Caso De(Necesidad n)
        {
            var c = casos.Find(x => x.que == n);
            if (c == null) casos.Add(c = new Caso { autor = n.Autor, que = n, dia = Reloj.Dia, lugar = GestorZonas.I.SalaEn(n.Punto)?.nombre ?? "el patio" });
            return c;
        }

        /// Se agacha a ver: siempre queda algo de quien fue.
        public void Investigar(Necesidad n)
        {
            var c = De(n);
            c.sabe = true;
            Hud.I?.Aviso(Culpa.De(n.Autor).pista + " Puedes acusarla en dirección.", 5f);
            Debug.Log($"[NBP] culpa: pista de {n.Autor}");
        }

        /// Alguien más lo encontró primero.
        public void Descubrieron(Necesidad n)
        {
            var c = De(n);
            bool conSuGrupo = GestorZonas.I.SalaActual?.id == Agenda.Maestra(Cuenta.Grupo, Reloj.Hora, Reloj.FinDeSemana);
            c.culpada = Culpa.SeLaEchan(azar.NextDouble(), conSuGrupo, enojo.TryGetValue(n.Autor, out int hasta) && hasta >= Reloj.Dia);
            Debug.Log($"[NBP] culpa: encontraron lo de {n.Autor} en {c.lugar} · se la echan a ella {c.culpada}");
            if (!c.culpada) { Hud.I?.Aviso($"Encontraron algo en {c.lugar}. Esta vez no te miraron a ti."); return; }
            Hud.I?.Aviso($"¡Te echaron la culpa de lo de {c.lugar}! Tú no fuiste: busca quién.", 4.5f);
            Quejas.Levantar(n.Queja.Value, c.lugar, n.Zona);
        }

        public bool HayQueAcusar => casos.Count > 0;

        /// En dirección: escoge a quién. El caso es el último que conoce.
        public void Acusar()
        {
            var c = casos.FindLast(x => x.sabe) ?? casos[^1];
            var filas = new List<PanelLista.Renglon>();
            foreach (var id in Cuenta.Ids)
            {
                if (id == Cuenta.Quien) continue;
                string quien = id;
                filas.Add(new PanelLista.Renglon { titulo = Cuenta.Nombre(id), detalle = c.sabe ? Culpa.De(c.autor).pista : "No tienes pistas: es adivinar", boton = "Acusar", alTocar = () => { Hud.I.CerrarPaneles(); Resolver(c, quien); } });
            }
            Hud.I.AbrirLista($"¿Quién hizo lo de {c.lugar}?", filas);
        }

        public bool Resolver(Caso c, string quien)
        {
            casos.Remove(c);
            bool bien = quien == c.autor;
            Debug.Log($"[NBP] culpa: acusó a {quien} · fue {c.autor} · {(bien ? "acertó" : "se equivocó")}");
            if (bien)
            {
                enojo[quien] = Reloj.Dia + 3;
                VidaMaestra.I.Expediente.Aclarar(Culpa.Premio, Culpa.PuntosPorAcertar, c.culpada);
                Directora.I?.Regañar("directora-culpable");
                VidaMaestra.I.Avisar($"Era {Cuenta.Nombre(quien)}. +${Culpa.Premio + (c.culpada ? Expediente.MultaQueja : 0)}{(c.culpada ? " y te quitaron la queja" : "")}. Eso sí: ahora te trae ganas.");
            }
            else
            {
                Directora.I?.Regañar("directora-inocente");
                Quejas.Levantar(Motivo.Calumnia, "dirección", "");
            }
            return bien;
        }
    }
}
