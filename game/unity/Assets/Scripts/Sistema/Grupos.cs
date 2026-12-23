using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace Nbp
{
    /// <summary>
    /// Reparte a los niños que se ven. Hay veinte para cuatro grupos: siempre están donde anda la maestra (doce en el lugar más cercano que
    /// tenga niños según la Agenda, y ocho en el siguiente). También lleva al grupo de la que juega: avisarles, formarlos y entregarlos en la reja.
    /// </summary>
    public class Grupos : MonoBehaviour
    {
        public static Grupos I { get; private set; }
        public const int Primeros = 12, Segundos = 8, ParaEntregar = 6;
        /// Desde esta hora se puede formar la fila para la salida.
        public const float SePuedeFormar = 12.75f;
        /// Cuánto aguantan solos en el salón (horas del juego): avisados, casi una hora; sin avisar, un cuarto.
        public const float AguantanAvisados = 0.9f, AguantanSolos = 0.25f;

        [Tooltip("La reja: por ahí se van")]
        public Transform reja;
        [Tooltip("Afuera de cada salón, y adentro")]
        public Transform[] afuera, dentro;

        float revisar, solosDesde = -1f, avisoSolos;
        string primero;
        readonly List<Vector3> rastro = new();
        public bool EnFila { get; private set; }
        public bool Avisados { get; private set; }
        public int Escandalos { get; private set; }

        void Awake() => I = this;

        static RelojJuego Reloj => CicloDiaNoche.I.Reloj;
        static Vector3 Yo => ControladorPrimeraPersona.I.transform.position;
        static IEnumerable<Nino> Con(Nino.Modo m) => Nino.Todos.Where(n => n.Estado == m);
        /// Cuántos van en la fila y no se quedaron atrás.
        public int Contigo => Con(Nino.Modo.Fila).Count(n => Vector3.Distance(n.transform.position, Yo) < 9f);

        /// El grupo de la que juega espera en su salón a que pase por ellos.
        static string Donde(int g)
        {
            float h = Reloj.Hora;
            bool entrego = VidaMaestra.I.Expediente.entregoHoy;
            if (g == Cuenta.Grupo && HorarioEscolar.En(h, Reloj.FinDeSemana) == Periodo.Salida) return entrego || h >= Agenda.SeFueron ? null : Cuenta.Salon;
            return Agenda.Ninos(g, h, Reloj.FinDeSemana);
        }

        /// Ya llegaron y todavía no se van (al formar la fila se llevan la mochila).
        public static bool EnLaEscuela(int g) => CicloDiaNoche.I != null && Donde(g) != null && !(g == Cuenta.Grupo && I != null && I.EnFila);

        /// ¿El grupo de la que juega está ahora en su propio salón?
        public static bool MiGrupoEnSuSalon => Donde(Cuenta.Grupo) == Cuenta.Salon;

        void Update()
        {
            if (!Cuenta.Elegida || VidaMaestra.I == null) return;
            if (EnFila) Guiar();
            revisar -= Time.deltaTime;
            if (revisar > 0f) return;
            revisar = 0.4f;
            Repartir();
            Solos();
        }

        // ------------------------------------------------------------ dónde poner a cada quien

        /// En el recreo, dos grupos van a los juegos y dos a la explanada.
        static RectZona Donde(string sala, int g) => Rect(sala == Agenda.Patio ? (g % 2 == 1 ? "patio_juegos" : "explanada") : sala);
        static float Lejania(string sala, int g) => Donde(sala, g).Distancia(new Vector2(Yo.x, Yo.z));

        static RectZona Rect(string sala) => GestorZonas.I.salas.First(s => s.id == sala).rect;
        static bool Lista(string sala)
        {
            var s = GestorZonas.I.salas.FirstOrDefault(x => x.id == sala);
            return s == null || string.IsNullOrEmpty(s.zona) || GestorZonas.I.Cargada(s.zona);
        }

        void Repartir()
        {
            var lugares = Enumerable.Range(1, Agenda.Grupos).Where(g => !(EnFila && g == Cuenta.Grupo)).Select(g => (g, sala: Donde(g))).Where(x => x.sala != null)
                .Select(x => (clave: $"{x.sala}/{x.g}", x.sala, lejos: Lejania(x.sala, x.g) - ($"{x.sala}/{x.g}" == primero ? 1f : 0f) - (GestorZonas.I.SalaActual?.id == x.sala ? 50f : 0f))).Where(x => x.lejos < 30f && Lista(x.sala)).OrderBy(x => x.lejos).ThenBy(x => x.clave).ToList();
            // desde adentro de un cuarto no se ve el de junto: con un grupo basta
            if (GestorZonas.I.EnInterior && lugares.Count > 1) lugares.RemoveRange(1, lugares.Count - 1);
            else if (lugares.Count > 2) lugares.RemoveRange(2, lugares.Count - 2);
            primero = lugares.Count > 0 ? lugares[0].clave : null;
            int libresDeFila = Nino.Todos.Count - Con(Nino.Modo.Fila).Count();
            // los que ya no van ahí
            foreach (var n in Nino.Todos)
            {
                if (n.Estado is Nino.Modo.Guardado or Nino.Modo.Fila or Nino.Modo.SeVa || lugares.Any(l => l.clave == n.Lugar)) continue;
                Despedir(n);
            }
            for (int i = 0; i < lugares.Count; i++)
            {
                int quiere = Mathf.Min(i == 0 ? Primeros : Segundos, libresDeFila), hay = Nino.Todos.Count(n => n.Lugar == lugares[i].clave && n.Estado != Nino.Modo.SeVa);
                if (hay <= quiere / 3) Poner(lugares[i].clave, lugares[i].sala, quiere - hay, hay);
            }
        }

        /// Si la maestra lo está viendo salir del salón, se para y camina a la puerta; si no, nada más desaparece.
        void Despedir(Nino n)
        {
            int k = n.Lugar != null && n.Lugar.StartsWith("salon_") ? n.Lugar["salon_".Length] - '1' : -1;
            bool cambioLaHora = k >= 0 && Donde(int.Parse(n.Lugar[^1..])) != n.Lugar.Split('/')[0];
            if (cambioLaHora && Vector3.Distance(n.transform.position, Yo) < 12f) n.Irse(new[] { dentro[k].position, afuera[k].position, afuera[k].position + Vector3.forward * 2f }, Random.Range(0f, 3.5f));
            // de la alberca salen en fila por la puerta, no se esfuman
            else if (n.Lugar != null && n.Lugar.StartsWith("alberca") && Vector3.Distance(n.transform.position, Yo) < 24f && GestorZonas.I.ZonaActual == "alberca" && !n.Mojado)
                n.Irse(n.transform.position.z > 30f ? new Vector3[] { new(n.transform.position.x, 0f, 37.05f), new(24.22f, 0f, 37.05f), new(24.22f, 0f, 22.3f), new(17.5f, 0f, 20.6f), new(17.6f, 0f, 11.4f), new(17.8f, 0f, 8.4f) }
                    : new Vector3[] { new(17.5f, 0f, 20.6f), new(17.6f, 0f, 11.4f), new(17.8f, 0f, 8.4f) }, Random.Range(0f, 5f));
            else n.Guardar();
        }

        void Poner(string clave, string sala, int cuantos, int yaHay)
        {
            var libres = new Queue<Nino>(Nino.Todos.Where(n => n.Estado == Nino.Modo.Guardado).Take(cuantos));
            if (libres.Count == 0) return;
            int antes = libres.Count;
            if (sala == "alberca")
            {
                // la mitad está en la clase; los demás esperan su turno en las gradas
                var a = Alberca.I;
                if (a == null) return;
                if (Time.time < fueraHasta) return;
                if (ClaseNatacion.I == null) return;
                // sin agua, todos a las gradas
                for (int k = 0; k < ClaseNatacion.Nadadores && libres.Count > 0 && ClaseNatacion.HayAgua; k++) if (!Nino.Todos.Any(n => n.Puesto == k)) libres.Dequeue().Nadar(clave, k);
                foreach (var s in Gradas()) { if (libres.Count == 0) break; libres.Dequeue().Sentar(clave, s, alAgua: true); }
            }
            else if (sala == Agenda.Patio)
            {
                int g = int.Parse(clave[^1..]);
                var r = Donde(sala, g);
                float lejos = Lejania(sala, g) + 15f;
                for (int k = 0; k < 90 && libres.Count > 0; k++)
                {
                    var q = new Vector3(Random.Range(r.min.x + 1f, r.max.x - 1f), 0f, Random.Range(r.min.y + 1f, r.max.y - 1f));
                    if (Vector3.Distance(q, Yo) < 3f || Vector3.Distance(q, Yo) > lejos || !Rutas.HayLugar(q)) continue;
                    libres.Dequeue().Jugar(clave, q, r);
                }
            }
            else if (sala == Agenda.Reja)
            {
                int g = int.Parse(clave[^1..]);
                float lado = g % 2 == 0 ? 1f : -1f;
                for (int k = yaHay; libres.Count > 0; k++) libres.Dequeue().Pararse(clave, new Vector3(lado * (0.65f + k % 2 * 0.45f), 0f, -(16.5f + g * 1.2f + k / 2 * 0.62f)), 180f);
            }
            else
            {
                string que = sala switch { "audiovisual" => "asiento_av_", "biblioteca" => "asiento_", _ => $"asiento_s_{sala["salon_".Length..]}_" };
                foreach (var s in Sillas(que).Where(s => sala != "biblioteca" || GestorZonas.I.ZonaEn(s.transform.position) == "biblioteca"))
                {
                    if (libres.Count == 0) break;
                    if (!Nino.Cerca(s.transform.position, 0.3f)) libres.Dequeue().Sentar(clave, s);
                }
            }
            if (antes > libres.Count) Debug.Log($"[NBP] niños: {antes - libres.Count} en {clave} · {Reloj.Texto}");
        }

        float fueraHasta;

        /// Lugares libres en la grada de abajo.
        static IEnumerable<Asiento> Gradas() => Sillas("asiento_grada_0").Where(s => !Nino.Todos.Any(n => n.Estado == Nino.Modo.Sentado && Vector3.Distance(n.transform.position, s.transform.position) < 0.6f));

        /// Sonó la emergencia: los que nadan salen por los escalones, ven cómo se va el agua y se sientan en las gradas. true = había alguien en el agua.
        public bool SacarDelAgua(float segundos)
        {
            var a = Alberca.I;
            var mojados = Con(Nino.Modo.Nadando).ToList();
            if (a == null || mojados.Count == 0) return false;
            fueraHasta = Time.time + segundos;
            var lugares = Gradas().Reverse().Take(mojados.Count).ToList();
            for (int k = 0; k < mojados.Count; k++) mojados[k].ALasGradas(k < lugares.Count ? lugares[k] : null, 0.25f * k);
            return true;
        }

        static IEnumerable<Asiento> Sillas(string prefijo) => FindObjectsByType<Asiento>().Where(a => a.name.StartsWith(prefijo)).OrderBy(a => a.name);

        // ------------------------------------------------------------ el grupo de la que juega

        /// Se les dice que ya vuelve: se quedan tranquilos un buen rato.
        public void Avisar()
        {
            Avisados = true;
            solosDesde = -1f;
            Hud.I?.Aviso("«¡Sí, maestraaa!» Se quedan tranquilos… un rato.", 3.5f);
            Debug.Log("[NBP] grupo: avisados");
        }

        /// Hacen la fila detrás de ella.
        public void Formar()
        {
            var mios = Nino.Todos.Where(n => n.Lugar == $"{Cuenta.Salon}/{Cuenta.Grupo}" && n.Estado == Nino.Modo.Sentado).ToList();
            if (mios.Count == 0) return;
            EnFila = true;
            rastro.Clear();
            for (int k = 24; k >= 0; k--) rastro.Add(Yo - ControladorPrimeraPersona.I.transform.forward * (k * 0.02f));
            foreach (var n in mios) n.Formarse("fila/" + Cuenta.Grupo);
            Hud.I?.Aviso("Ya hicieron la fila: llévalos a la reja, sin correr.", 4f);
            Debug.Log($"[NBP] grupo: {mios.Count} en la fila");
        }

        /// De dos en dos, por donde ella pasó.
        void Guiar()
        {
            if (rastro.Count == 0 || Vector3.Distance(rastro[^1], Yo) > 0.25f) { rastro.Add(Yo); if (rastro.Count > 120) rastro.RemoveAt(0); }
            int i = 0;
            foreach (var n in Con(Nino.Modo.Fila))
            {
                float atras = 1.1f + i / 2 * 0.62f;
                var p = rastro[^1];
                var dir = Vector3.back;
                for (int k = rastro.Count - 1; k > 0 && atras > 0f; k--)
                {
                    var d = rastro[k - 1] - rastro[k];
                    float l = d.magnitude;
                    if (l < 1e-3f) continue;
                    dir = d / l;
                    p = rastro[k] + dir * Mathf.Min(l, atras);
                    atras -= l;
                }
                var lado = Vector3.Cross(Vector3.up, dir) * (i % 2 == 0 ? 0.26f : -0.26f);
                n.Seguir(new Vector3(p.x + lado.x, 0.03f, p.z + lado.z));
                i++;
            }
            float h = Reloj.Hora;
            if (h >= Agenda.SeFueron || h < SePuedeFormar - 0.5f) Disolver();
        }

        public bool PuedeEntregar => EnFila && Contigo >= ParaEntregar && Vector3.Distance(Yo, reja.position) < 9f;

        /// Sus papás los recogen: salen por la reja.
        public void Entregar()
        {
            int k = 0;
            foreach (var n in Con(Nino.Modo.Fila).ToList()) n.Irse(new[] { reja.position + Vector3.right * Random.Range(-0.7f, 0.7f), reja.position + Vector3.back * 4f }, k++ * 0.35f);
            EnFila = false;
        }

        void Disolver()
        {
            foreach (var n in Con(Nino.Modo.Fila).ToList()) n.Guardar();
            EnFila = false;
        }

        /// Sin su maestra, los niños aguantan un rato. Luego hacen un escándalo y la directora va a ver.
        void Solos()
        {
            var r = Reloj;
            float ahora = MemoriaPapel.Ahora;
            bool conEllos = GestorZonas.I.SalaActual?.id == Donde(Cuenta.Grupo);
            if (r.Periodo != Periodo.Clases || conEllos || !MiGrupoEnSuSalon || PruebaAutomatica.EnPrueba && !Directora.RondaEnPruebas)
            {
                if (conEllos && solosDesde > 0f) Avisados = false;
                if (conEllos || r.Periodo != Periodo.Clases) solosDesde = -1f;
                return;
            }
            if (solosDesde < 0f) { solosDesde = ahora; return; }
            if (ahora - solosDesde < (Avisados ? AguantanAvisados : AguantanSolos) || ahora < avisoSolos) return;
            avisoSolos = ahora + 1.5f;
            Escandalos++;
            Hud.I?.Aviso(Avisados ? "Te tardaste: se oye un escándalo en tu salón." : "Te fuiste sin avisarle a tu grupo: se oye un escándalo en tu salón.", 4.5f);
            Debug.Log($"[NBP] grupo: escándalo · avisados {Avisados}");
            Directora.I?.IrAVer();
        }
    }
}
