using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace Nbp
{
    /// <summary>
    /// Lleva las maldades puestas (ver Jugadas): espera a su hora, hace que la víctima se la encuentre, reparte la culpa, junta a quienes comieron
    /// de lo que no debían y le avisa a cada una cuándo le toca vengarse. Se guardan con el expediente, así que siguen ahí al otro día.
    /// </summary>
    public class Trampas : MonoBehaviour
    {
        public static Trampas I { get; private set; }

        /// De quién son las llaves que trae en la bolsa (0 = ninguna).
        public static int LlavesDe { get; private set; }
        /// Quién anda hoy con el suéter embarrado.
        public static int SueterDe { get; private set; }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void Olvidar() { LlavesDe = SueterDe = 0; }

        readonly System.Random azar = new(System.Environment.TickCount + 101);
        float revisar;
        public int Descubiertas { get; private set; }
        public int Culpadas { get; private set; }
        /// Cómo acabó cada una: (cuál, si la culparon, cuántos puntos).
        public System.Action<Trampa, bool, int> AlRepartir;

        void Awake() => I = this;

        static Expediente E => VidaMaestra.I != null ? VidaMaestra.I.Expediente : null;
        static float Ahora => MemoriaPapel.Ahora;
        static Trampa Buscar(string id, int de) => E?.trampas.Find(t => t.id == id && t.autor == "" && t.grupo == Jugadas.Grupo(Jugadas.Por(id), de, Cuenta.Grupo));
        public static bool Hay(string id, int de = 0) => Buscar(id, de) != null;

        public Trampa Poner(Jugadas.Jugada j, int de, EstadoPapel que, bool papel)
        {
            var t = new Trampa { id = j.id, grupo = Jugadas.Grupo(j, de, Cuenta.Grupo), que = que, papel = papel, cuando = Jugadas.Proxima(j, Ahora, que) };
            if (j.id == Jugadas.Llaves) t.taza = enTaza;
            E.trampas.Add(t);
            if (SeCae ?? azar.NextDouble() < Jugadas.SeCaeAlgo) StartCoroutine(Caerse(t));
            Hud.I?.Aviso(papel ? "Adentro. Ahora, a hacerte la occisa." : j.puesta, 4f);
            Debug.Log($"[NBP] travesura {j.numero} {t.Clave}: puesta ({que}) · la descubren el día {Mathf.FloorToInt(t.cuando / 24f)} a las {t.cuando % 24f:F2}");
            VidaMaestra.I.Guardar();
            return t;
        }

        readonly Dictionary<Trampa, Agarrable> escondidos = new();

        /// Lo que se le metió a la bolsa o al cajón: espera ahí hasta que lo saque. (Si se cierra la app, el objeto vuelve a su lugar de siempre.)
        public void Esconder(Trampa t, Agarrable que)
        {
            que.transform.SetParent(null);
            UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(que.gameObject, gameObject.scene);
            que.gameObject.SetActive(false);
            escondidos[t] = que;
        }

        /// Lo saca, lo ve y lo deja junto a ella.
        void Sacar(Trampa t, Vector3 donde)
        {
            if (!escondidos.Remove(t, out var a) || a == null) return;
            a.transform.position = donde + Vector3.up * 0.35f;
            a.gameObject.SetActive(true);
            a.Cuerpo.useGravity = true;
            a.Cuerpo.linearVelocity = new Vector3(0.7f, 0.9f, 0.5f);
            Debug.Log($"[NBP] travesura: sacó {a.nombre}");
        }

        /// Para las pruebas: siempre o nunca se le cae algo. null = al azar.
        public static bool? SeCae { get; set; }
        string enTaza = "";

        /// No se le dice qué ni dónde: nada más que lo oyó.
        IEnumerator Caerse(Trampa t)
        {
            var yo = ControladorPrimeraPersona.I.transform;
            var desde = yo.position + yo.right * (Random.value < 0.5f ? -0.38f : 0.38f) + yo.forward * 0.12f + Vector3.up;
            if (!Mancha.Superficie(new Ray(desde, Vector3.down), 2f, out var h) || h.normal.y < 0.7f || h.point.y > yo.position.y + 0.15f) yield break;
            t.pista = true;
            t.cayo = h.point;
            yield return new WaitForSeconds(3.4f);
            AudioSource.PlayClipAtPoint(Sonidos.Tecla(), t.cayo, 0.35f);
            Hud.I?.Aviso("Tic… Como que se te cayó algo.", 2.6f);
            Debug.Log($"[NBP] pista: se le cayó algo en {t.cayo:F1} ({t.Clave})");
        }

        readonly Dictionary<Trampa, PistaCaida> caidas = new();

        void PonerPistas()
        {
            foreach (var k in caidas.Keys.Where(k => !k.pista || !E.trampas.Contains(k)).ToArray()) { if (caidas[k] != null) Destroy(caidas[k].gameObject); caidas.Remove(k); }
            foreach (var t in E.trampas)
            {
                if (!t.pista) continue;
                if (!caidas.TryGetValue(t, out var p) || p == null) p = caidas[t] = PistaCaida.Crear(t);
                string zona = GestorZonas.I.ZonaEn(t.cayo);
                p.gameObject.SetActive(zona == "" || GestorZonas.I.Cargada(zona));
            }
        }

        void Update()
        {
            if ((revisar -= Time.deltaTime) > 0f) return;
            revisar = 0.4f;
            if (!Cuenta.Elegida || E == null) return;
            if (SueterDe > 0 && !Agenda.HayMaestras(CicloDiaNoche.I.Reloj.Hora, CicloDiaNoche.I.Reloj.FinDeSemana)) { De(SueterDe)?.QuitarseSueter(); SueterDe = 0; }
            if (E.enfermas > 0 && Ahora >= E.corren) Correr();
            PonerPistas();
            // cada quien de una en una: así se alcanza a ver y a oír. La del trapeador la reparte la intendenta en su turno
            foreach (var t in E.trampas.Where(t => t.id != Jugadas.Trapeador && Ahora >= t.cuando).OrderBy(t => t.cuando).ToArray()) if (Intentar(t)) break;
        }

        /// ¿Le queda algo por encontrarse ahí donde está? Entonces todavía no se va.
        public bool LeFalta(Companera c) => E != null && c.LaVen && E.trampas.Exists(t => t.autor == "" && t.grupo == c.grupo && Jugadas.Por(t.id).quien is not Jugadas.Victima.Todas && Ahora >= t.cuando - 0.06f && Ahora < t.cuando + Paciencia);
        /// Horas que se espera a que llegue a su lugar; después, se la encuentra sin que se vea.
        const float Paciencia = 0.6f;

        /// Devuelve si con eso basta por ahora.
        bool Intentar(Trampa t)
        {
            var j = Jugadas.Por(t.id);
            if (t.autor != "" || t.id == Jugadas.Aire || t.id == Jugadas.Foto) { Descubrir(t); return true; }
            var quien = Quien(j, t);
            // a marcar entrada llega la del salón más cercano; si no hay nadie viendo el reloj, no hace falta que venga
            if (t.id == Jugadas.Checador)
            {
                if (GestorZonas.I.SalaActual?.id != Agenda.Junta) { Descubrir(t); return true; }
                quien = Companera.Todas.Where(c => c != null && c.Presente && c.grupo != Cuenta.Grupo).OrderByDescending(c => c.transform.position.x).FirstOrDefault();
                if (quien == null || quien.Actuando || !quien.PuedeActuar) { if (Ahora < t.cuando + Paciencia) return false; Descubrir(t); return true; }
                Debug.Log($"[NBP] travesura 37: {quien.name} viene a marcar · {CicloDiaNoche.I.Reloj.Texto}");
                return quien.Representar(t.id, Donde(t, quien), () => { if (E.trampas.Contains(t)) Descubrir(t, quien); });
            }
            if (quien != null && quien.Actuando) return false;
            // quien juega ya está ahí y la víctima todavía viene en camino: se le espera
            var cuarto = GestorZonas.I.SalaEn(Donde(t, quien));
            if (quien is Companera falta && t.id != Jugadas.Llaves && cuarto != null && cuarto == GestorZonas.I.SalaActual && GestorZonas.I.SalaEn(falta.transform.position) != cuarto && Ahora < t.cuando + Paciencia) return false;
            bool seVe = quien != null && quien.LaVen;
            if (seVe && !quien.PuedeActuar && quien is Companera && Ahora < t.cuando + Paciencia) return false;      // va llegando: que llegue
            if (!seVe || quien is Companera && !quien.PuedeActuar) { Descubrir(t); return true; }
            var punto = t.id == Jugadas.Ventilador ? DondeElApagador(t.grupo) : t.id == Jugadas.Llaves ? DondeLaTaza(t) : Donde(t, quien);
            if (t.id == Jugadas.Llaves && t.taza == SeFueron) { Perdidas(t, quien); return true; }
            Debug.Log($"[NBP] travesura {j.numero} {t.Clave}: {quien.name} va a caer · {CicloDiaNoche.I.Reloj.Texto}");
            return quien.Representar(t.id, punto, () => { if (E.trampas.Contains(t)) Descubrir(t, quien); });
        }

        static Vector3 DondeElApagador(int g)
        {
            foreach (var a in FindObjectsByType<Apagador>()) if (a.sala == "salon_" + g) return a.transform.position;
            return Vector3.zero;
        }

        // ------------------------------------------------------------ la descubren

        static Vector3 Donde(Trampa t, Personaje quien)
        {
            foreach (var x in FindObjectsByType<Travesura>()) if (x.id == t.id && (x.grupo == t.grupo || x.grupo == 0)) return x.transform.position;
            return quien != null ? quien.transform.position - quien.transform.forward : Vector3.zero;
        }

        static Personaje Quien(Jugadas.Jugada j, Trampa t) => j.quien switch
        {
            Jugadas.Victima.Directora => Directora.I,
            Jugadas.Victima.Juana => Juana.I,
            Jugadas.Victima.Intendenta => Intendenta.I,
            Jugadas.Victima.Todas => Companera.Todas.Where(c => c != null && c.PuedeNotar).OrderBy(c => Vector3.Distance(c.transform.position, ControladorPrimeraPersona.I.transform.position)).FirstOrDefault(),
            _ => De(t.grupo),
        };

        static Personaje De(int grupo) => Companera.Todas.Find(c => c != null && c.grupo == grupo);

        public void Descubrir(Trampa t) => Descubrir(t, null);

        /// actuo = a quién se le vio hacerlo.
        void Descubrir(Trampa t, Personaje actuo)
        {
            var j = Jugadas.Por(t.id);
            if (t.autor != "") { E.trampas.Remove(t); Vengarse(t); return; }
            var quien = actuo != null ? actuo : Quien(j, t);
            if (t.id == Jugadas.Llaves && t.taza == SeFueron) { Perdidas(t, quien); return; }
            var donde = Donde(t, quien);
            Descubiertas++;
            Debug.Log($"[NBP] travesura {j.numero} {t.Clave}: la descubren · {CicloDiaNoche.I.Reloj.Texto}");
            // la foto la toma y la comenta la directora, no la que salió volteada
            Reaccionar(t.id == Jugadas.Foto ? Directora.I : quien, donde, t.que == EstadoPapel.Limpio ? "companera-escondido" : j.frase, Lugar(j, t), t.id == Jugadas.Aire);

            Sacar(t, donde);
            // el aire no lo encuentran: apesta varios días, cada vez que lo prenden
            if (t.id == Jugadas.Aire && ++t.probaron < Jugadas.DiasDeAire) t.cuando = Jugadas.Proxima(j, Ahora, t.que);
            else E.trampas.Remove(t);
            if (t.id == Jugadas.Aire && t.probaron > 1) return;

            if (j.comida) { if (E.enfermas == 0) E.corren = Ahora + Jugadas.MediaHora; E.enfermas += Jugadas.Comensales(j); }
            switch (t.id)
            {
                case Jugadas.Zapatos: Pisadas(donde, t.que); break;
                case Jugadas.Sueter: SueterDe = t.grupo; De(t.grupo)?.PonerseSueter("sueter_" + t.grupo); break;
                case Jugadas.Ventilador: Apagador.Prender("salon_" + t.grupo); Salpicar(donde); break;
                case Jugadas.Foto: E.foto = t.grupo; StartCoroutine(Destello()); break;
                case Jugadas.Pastel when GestorZonas.I.SalaActual?.id == "junta" && azar.NextDouble() < 0.2f:
                    VidaMaestra.I.Digestion.riesgo = Mathf.Min(Digestion.Lleno, VidaMaestra.I.Digestion.riesgo + 45f);
                    Hud.I?.Aviso("Todas te miran: tuviste que comerte tu rebanada. Y era ESA rebanada.", 4.5f);
                    Invoke(nameof(LeGana), 5f);
                    break;
            }
            Repartir(j, t);
            Nauseas.I?.Quiza(quien, t.que, j.comida);
        }

        /// «su salón» no dice de quién.
        static string Lugar(Jugadas.Jugada j, Trampa t) => j.lugar == "su salón" && t.grupo > 0 ? $"el salón de {Cuenta.NombreDe(t.grupo)}" : j.lugar;

        void LeGana() => Nauseas.I?.Vomitar();

        void Reaccionar(Personaje quien, Vector3 donde, string frase, string lugar, bool sinHallarlo)
        {
            if (quien != null && quien.PuedeNotar && quien.SeOye) { quien.Sorprenderse(donde, frase); return; }
            VidaMaestra.I.Avisar(sinHallarlo ? "Prendieron el aire de dirección. Apesta… y nadie sabe de dónde sale." : $"Se oyó un grito en {lugar}: ya encontraron tu sorpresa.");
        }

        /// ¿Le atinan a quién fue? Si no, suma puntos de cochina.
        void Repartir(Jugadas.Jugada j, Trampa t)
        {
            int antes = E.Contra(t.grupo);
            bool culpada = Jugadas.LaCulpan(azar.NextDouble(), ManosSucias.Hay, antes, GestorTravesuras.I.sensibilidad, t.pista);
            if (culpada)
            {
                Culpadas++;
                Quejas.Levantar(Motivo.Maldad, Lugar(j, t), "");
                Hud.I?.Aviso(t.pista ? $"Encontraron {PistaCaida.Cosa(Cuenta.Quien)} ahí mismo. Ya saben quién fue." : "Todas voltearon a verte. Te echaron la culpa… y sí fuiste.", 4.5f);
                if (t.pista) StartCoroutine(Mostrarla(t.grupo));
            }
            else
            {
                int puntos = Jugadas.Puntos(j, t.que, t.papel);
                bool nueva = E.Cometer(j.id, puntos);
                VidaMaestra.I.Avisar($"{j.titulo}: +{puntos} de cochina{(nueva ? ", y es de las que no habías hecho" : "")}. Nadie sabe quién fue.");
            }
            AlRepartir?.Invoke(t, culpada, culpada ? 0 : Jugadas.Puntos(j, t.que, t.papel));
            Debug.Log($"[NBP] travesura {j.numero}: culpada {culpada} · con pista {t.pista} · {E.cochina} de cochina");
            if (t.grupo > 0 && E.Molestar(t.grupo) % Jugadas.Paciencia == 0 && !E.trampas.Exists(x => x.id == Jugadas.Venganza && x.grupo == t.grupo))
            {
                E.trampas.Add(new Trampa { id = Jugadas.Venganza, grupo = t.grupo, autor = Cuenta.Ids[t.grupo - 1], que = EstadoPapel.Popo, cuando = Jugadas.Proxima(Jugadas.Por(Jugadas.Venganza), Ahora, EstadoPapel.Limpio) });
                Debug.Log($"[NBP] travesura 41: {Cuenta.NombreDe(t.grupo)} se va a vengar");
            }
            VidaMaestra.I.Guardar();
        }

        /// Llega temprano y mete la mano en su propia bolsa, su cajón…
        void Vengarse(Trampa t)
        {
            string[] como = { "Metiste la mano a tu bolsa por el celular y… no era el celular.", "Abriste tu cajón por una pluma. Metiste la mano completa.", "Te pusiste tu suéter. Tibio. Demasiado tibio.", "Te sentaste en tu silla. Hizo un ruido que las sillas no hacen." };
            ManosSucias.Ensuciar(EstadoPapel.Popo, 0.35f);
            VidaMaestra.I.Avisar($"{como[azar.Next(como.Length)]} Huele a venganza de {Cuenta.NombreDe(t.grupo)}.");
            var ella = De(t.grupo);
            if (ella != null && ella.PuedeNotar && ella.SeOye) ella.Sorprenderse(ControladorPrimeraPersona.I.transform.position, "companera-venganza", asco: 0f);
            E.Cometer(Jugadas.Venganza, 0);
            Debug.Log($"[NBP] travesura 41: se vengó {Cuenta.NombreDe(t.grupo)}");
            VidaMaestra.I.Guardar();
        }

        // ------------------------------------------------------------ lo que dejan

        /// Del escritorio hacia el pizarrón, un pie y luego el otro.
        static void Pisadas(Vector3 desde, EstadoPapel que)
        {
            if (!GestorZonas.I.Cargada("salones")) return;
            for (int k = 0; k < 8; k++)
            {
                var p = desde + new Vector3(0.35f + (k % 2) * 0.16f, 0.6f, 0.5f + k * 0.42f);
                Mancha.Trazo(que, Cuerpo.I.materiales, p, p + Vector3.forward * 0.20f, Vector3.down);
            }
        }

        static void Salpicar(Vector3 aspas)
        {
            if (!GestorZonas.I.Cargada("salones")) return;
            int n = Salpicado.Reventar(aspas + Vector3.down * 1.5f, Cuerpo.I.materiales, Random.Range(1, 1 << 20));
            AudioSource.PlayClipAtPoint(Sonidos.Chapuzon(), aspas, 1f);
            Debug.Log($"[NBP] travesura 34: salpicó {n} superficies");
        }

        /// La prendió quien juega. Con niños adentro no gira: devuelve false.
        public bool PrenderVentilador(string sala)
        {
            if (E == null || !sala.StartsWith("salon_") || Buscar(Jugadas.Ventilador, sala[^1] - '0') is not { } t) return true;
            if (Ocupacion.HayNinos(Ocupacion.Ahora(sala)) || Ocupacion.HayNinosAqui) { Hud.I?.Aviso("Con niños aquí, ni de broma. Espera a que el salón esté vacío.", 3.5f); return false; }
            Descubrir(t);
            return true;
        }

        /// Contestó con la bocina embarrada. Devuelve si había trampa.
        public bool Llamar()
        {
            if (Buscar(Jugadas.Telefono, 0) is not { } t) return false;
            Descubrir(t);
            return true;
        }

        /// La enseña y dice de quién es.
        IEnumerator Mostrarla(int grupo)
        {
            yield return new WaitForSeconds(3.6f);
            var ella = De(grupo);
            if (ella != null && ella.PuedeNotar && ella.SeOye) ella.Sorprenderse(ControladorPrimeraPersona.I.transform.position, "companera-pista", asco: 0f);
        }

        /// Para poder fotografiar el destello en las pruebas.
        public static float Obturador { get; set; } = 1f;

        /// «¡Digan whisky!»
        IEnumerator Destello()
        {
            if (GestorZonas.I.SalaActual?.id != Agenda.Junta || Directora.I == null) yield break;
            var luz = new GameObject("flash").AddComponent<Light>();
            luz.type = LightType.Point;
            luz.range = 11f;
            luz.transform.position = Directora.I.transform.position + new Vector3(0.3f, 2.25f, 1.7f);
            AudioSource.PlayClipAtPoint(Sonidos.Interruptor(), luz.transform.position, 0.7f);
            for (float t = 0.25f; t > 0f; t -= Time.deltaTime * Obturador) { luz.intensity = 26f * t / 0.25f; yield return null; }
            Destroy(luz.gameObject);
        }

        // ------------------------------------------------------------ las llaves

        const string SeFueron = "se fueron";
        public static bool TieneLlaves(string taza) => E != null && E.trampas.Exists(t => t.id == Jugadas.Llaves && t.taza == taza);

        /// Alguien le jaló a esa taza.
        public static void Jalaron(string taza)
        {
            var t = E?.trampas.Find(x => x.id == Jugadas.Llaves && x.taza == taza);
            if (t == null) return;
            t.taza = SeFueron;
            Hud.I?.Aviso($"Clin, clin, glup… Se fueron las llaves de {Cuenta.NombreDe(t.grupo)} por el caño.", 3.5f);
            Debug.Log($"[NBP] llaves: se fueron las de {t.grupo}");
        }

        /// Dónde está la suya, si el baño ya está cargado.
        public static Vector3? TazaConLlaves(Personaje quien)
        {
            var t = quien is Companera c ? E?.trampas.Find(x => x.id == Jugadas.Llaves && x.grupo == c.grupo) : null;
            if (t == null) return null;
            foreach (var w in FindObjectsByType<Inodoro>()) if (w.name == t.taza) return w.transform.position;
            return null;
        }

        static Vector3 DondeLaTaza(Trampa t)
        {
            foreach (var w in FindObjectsByType<Inodoro>()) if (w.name == t.taza) return w.transform.position;
            var b = Intendenta.I != null ? Intendenta.I.banos.FirstOrDefault(x => x.nombre == "maestras") : null;
            return b != null ? b.dentro.position : Vector3.zero;             // el baño no está cargado: hasta la puerta
        }

        /// Ya no hay nada que encontrar: se queda sin llaves, y no cuenta.
        void Perdidas(Trampa t, Personaje quien)
        {
            E.trampas.Remove(t);
            if (quien != null && quien.PuedeNotar && quien.SeOye) quien.Sorprenderse(ControladorPrimeraPersona.I.transform.position, "companera-sinllaves", asco: 0f);
            VidaMaestra.I.Avisar($"{Cuenta.NombreDe(t.grupo)} se fue a pie: nunca encontró sus llaves. Sin sorpresa no hay puntos.");
            Debug.Log("[NBP] travesura 40: se perdieron, no cuenta");
            VidaMaestra.I.Guardar();
        }

        public static void TomarLlaves(int de)
        {
            LlavesDe = de;
            AudioSource.PlayClipAtPoint(Sonidos.Tecla(), ControladorPrimeraPersona.I.transform.position + Vector3.up, 0.4f);
            Hud.I?.Aviso($"Traes las llaves de {Cuenta.NombreDe(de)}. Van en una taza… sin jalarle antes.", 4f);
        }

        /// En una taza que alguien usó y no jaló.
        public void EcharLlaves(string taza)
        {
            enTaza = taza;
            int de = LlavesDe;
            LlavesDe = 0;
            Poner(Jugadas.Por(Jugadas.Llaves), de, EstadoPapel.Popo, papel: false);
        }

        // ------------------------------------------------------------ intoxicación en cadena

        /// Media hora después: todas al baño a la vez. Las que no alcanzan cubículo, no llegan.
        void Correr()
        {
            int corren = E.enfermas, afuera = Jugadas.NoLlegan(corren);
            E.enfermas = 0;
            var j = Jugadas.Por(Jugadas.Tanda);
            var puerta = Intendenta.I != null ? Intendenta.I.banos.FirstOrDefault(b => b.nombre.Contains("aestras"))?.afuera : null;
            Debug.Log($"[NBP] travesura 32: corren {corren} · no llegan {afuera}");
            if (corren < 2) return;
            foreach (var c in Companera.Todas) if (c != null && c.PuedeNotar && c.SeOye) { c.Sorprenderse(c.transform.position - c.transform.forward, j.frase); break; }
            if (puerta == null || afuera == 0 || Nino.Cerca(puerta.position, Ocupacion.LejosDeUnNino) || Ocupacion.HayNinos(Ocupacion.Ahora("patio")))
            {
                VidaMaestra.I.Avisar($"{corren} personas corrieron al baño al mismo tiempo. Alcanzaron lugar… apenas.");
                return;
            }
            AudioSource.PlayClipAtPoint(Sonidos.De(Escena.Diarrea), puerta.position + Vector3.up, 1f);
            for (int k = 0; k < Mathf.Min(afuera, 3); k++)
            {
                var n = Necesidad.Crear(EstadoPapel.Popo, Cuerpo.I.materiales, puerta.position + new Vector3(-0.9f + k * 0.9f, 0f, -0.5f - (k % 2) * 0.5f), 1f, enorme: true);
                n.Autor = Cuenta.Ids.Where(x => x != Cuenta.Quien).ElementAt(k % 3);
            }
            E.Cometer(Jugadas.Tanda, j.puntos);
            VidaMaestra.I.Avisar($"Intoxicación en cadena: corrieron {corren} y {afuera} no llegaron. +{j.puntos} de cochina.");
        }

        // ------------------------------------------------------------ el trapeador

        /// La intendenta empieza a trapear: ¿lo trae sucio?
        public static bool TrapeadorSucio => Hay(Jugadas.Trapeador) && Ahora >= Buscar(Jugadas.Trapeador, 0).cuando;
        public void RepartioTrapeador(Personaje ella, Vector3 donde)
        {
            if (Buscar(Jugadas.Trapeador, 0) is not { } t) return;
            Descubrir(t);
        }
    }
}
