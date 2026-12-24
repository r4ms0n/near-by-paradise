using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace Nbp
{
    /// La revisión travesura por travesura, sin atajos: camina hasta la cosa, toca los botones de la pantalla y escucha lo que dicen.
    /// nbp.sh prueba rev_salon | rev_junta | rev_resto | rev_no | rev_culpa | rev_hojas | rev_guarda y luego rev_guarda2 --es nbpSigue 1. Con --es nbpQuien miranda, otra maestra.
    public partial class PruebaAutomatica
    {
        int pasan, fallan;
        readonly List<string> dicho = new();
        readonly Dictionary<string, (bool culpada, int puntos)> repartidas = new();
        static Expediente Exp => VidaMaestra.I.Expediente;
        const EstadoPapel Pi = EstadoPapel.Pipi, Po = EstadoPapel.Popo;

        void Punto(string que, bool bien, string extra = "")
        {
            if (bien) pasan++; else fallan++;
            Log($"{(bien ? "PASA" : "FALLA")} · {que}{(extra != "" ? " · " + extra : "")}");
        }

        IEnumerator Revisar(IEnumerator cual)
        {
            Application.logMessageReceived += Oir;
            Trampas.I.AlRepartir += (t, culpada, puntos) => repartidas[t.id] = (culpada, puntos);
            GestorTravesuras.I.sensibilidad = 0f;
            Trampas.SeCae = false;
            yield return cual;
            Application.logMessageReceived -= Oir;
            Log($"RESULTADO: pasan {pasan} · fallan {fallan}");
        }

        void Oir(string texto, string _, LogType __) { if (texto.StartsWith("[NBP]") && !texto.Contains("prueba:")) dicho.Add(texto); }
        /// Y lo tiene que decir quien le toca: «directora-…» la directora, «companera-…» una maestra.
        bool SeDijo(string que) => dicho.Any(d => d.Contains(que) && (!que.StartsWith("[") || LeToca(d, que)));
        static bool LeToca(string linea, string que)
        {
            string quien = linea.Substring(6, linea.IndexOf(" [", 6) - 6), raiz = que.Substring(1, que.IndexOf('-') - 1);
            return raiz switch { "companera" => System.Array.IndexOf(Cuenta.Ids, quien.ToLowerInvariant()) >= 0, _ => quien.ToLowerInvariant() == raiz };
        }

        // ------------------------------------------------------------ manos y pies de verdad

        /// Toca con el dedo el centro de ese botón: tiene que verse y no estar tapado por nada.
        IEnumerator Tocar(string nombre, System.Action<bool> listo)
        {
            yield return null;
            yield return null;
            var b = FindObjectsByType<Button>().FirstOrDefault(x => x.isActiveAndEnabled && x.name == nombre);
            if (b == null) { Log($"no está el botón «{nombre}»: hay [{string.Join(", ", FindObjectsByType<Button>().Where(x => x.isActiveAndEnabled && x.name.StartsWith("Boton")).Select(x => x.name))}]"); listo(false); yield break; }
            var ev = new PointerEventData(EventSystem.current) { position = RectTransformUtility.WorldToScreenPoint(null, b.transform.position) };
            var toca = new List<RaycastResult>();
            EventSystem.current.RaycastAll(ev, toca);
            bool bien = toca.Count > 0 && ExecuteEvents.GetEventHandler<IPointerClickHandler>(toca[0].gameObject) == b.gameObject;
            if (bien) ExecuteEvents.Execute(b.gameObject, ev, ExecuteEvents.pointerClickHandler);
            listo(bien);
        }

        static readonly Collider[] estorba = new Collider[16];
        /// ¿Cabe ella ahí? Mide 60 cm de ancho.
        static bool Quepo(Vector3 p)
        {
            int n = Physics.OverlapCapsuleNonAlloc(new Vector3(p.x, 0.42f, p.z), new Vector3(p.x, 1.45f, p.z), 0.30f, estorba, ~0, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < n; i++) if (estorba[i] is not CharacterController && estorba[i].attachedRigidbody == null && estorba[i].GetComponentInParent<Personaje>() == null) return false;
            return true;
        }

        /// Desde donde está, camina rodeando los muebles hasta un lugar desde donde de verdad se le puede apuntar.
        IEnumerator Llegar(Interactuable t, System.Action<bool> listo)
        {
            var col = t.GetComponentInChildren<Collider>();
            var centro = col.bounds.center;
            foreach (float d in new[] { 0.8f, 1.0f, 0.65f, 1.3f, 0.55f, 1.7f })
                for (int k = 0; k < 16; k++)
                {
                    var pie = new Vector3(centro.x, 0.05f, centro.z) + Quaternion.Euler(0, k * 22.5f, 0) * Vector3.forward * d;
                    if (!Quepo(pie) || GestorZonas.I.SalaEn(pie) != GestorZonas.I.SalaEn(centro)) continue;
                    var ojos = pie + Vector3.up * 1.62f;
                    var golpe = Physics.RaycastAll(ojos, (centro - ojos).normalized, Manos.alcance, ~0, QueryTriggerInteraction.Collide).Where(h => h.collider is not CharacterController).OrderBy(h => h.distance).FirstOrDefault();
                    if (golpe.collider == null || golpe.collider.GetComponentInParent<Interactuable>() != t) continue;
                    var sala = GestorZonas.I.SalaEn(centro);
                    var camino = Rutas.Buscar(Maestra.transform.position, pie, p => Quepo(p) && GestorZonas.I.SalaEn(p) == sala);
                    if (camino.Count == 0 || Vector2.Distance(new Vector2(camino[^1].x, camino[^1].z), new Vector2(pie.x, pie.z)) > 0.4f) continue;
                    foreach (var p in camino) yield return Andar(p, 4f);
                    yield return Andar(pie, 2f);
                    if (Vector2.Distance(new Vector2(Maestra.transform.position.x, Maestra.transform.position.z), new Vector2(pie.x, pie.z)) > 0.45f) continue;
                    Maestra.Teleportar(Maestra.transform.position, centro);          // solo gira la vista
                    yield return null;
                    yield return null;
                    if (Manos.Objetivo == t) { listo(true); yield break; }
                }
            listo(false);
        }

        /// Entra por la puerta de ese cuarto.
        IEnumerator Entrar(string sala)
        {
            if (sala.StartsWith("salon_")) { var p = new Vector3(-27f + (sala[^1] - '1') * 6f + 1.075f, 0.05f, -6.85f); Maestra.Teleportar(p, p + new Vector3(1f, 1f, -4f)); yield return EsperarZonas(); Maestra.Teleportar(p, p + new Vector3(1f, 1f, -4f)); yield return new WaitForSeconds(0.4f); }
            else if (sala == "junta") { var p = new Vector3(6.325f, 0.05f, -7.0f); Maestra.Teleportar(p, p + new Vector3(0, 1f, -4f)); yield return EsperarZonas(); Maestra.Teleportar(p, p + new Vector3(0, 1f, -4f)); yield return new WaitForSeconds(0.4f); }
            else yield return IrA(sala);
        }

        /// Se acaba el día: se va lejos hasta que no quede nadie, y amanece otro.
        IEnumerator OtroDia(bool pasa = true)
        {
            Maestra.Teleportar(new Vector3(0f, 0.05f, -26f), new Vector3(0f, 1f, -20f));
            CicloDiaNoche.I.PonerHora(17.1f);                            // ya pasó el turno de la intendenta
            for (float s = 0; s < 60f && (Companera.Todas.Any(c => c.Presente) || Directora.I.EnJunta || Intendenta.I.EnTurno); s += Time.deltaTime) yield return null;
            if (pasa) CicloDiaNoche.I.Reloj.Dia++;
            while (CicloDiaNoche.I.Reloj.FinDeSemana) CicloDiaNoche.I.Reloj.Dia++;
            CicloDiaNoche.I.PonerHora(6.2f);
            yield return new WaitForSeconds(0.5f);
        }

        static Travesura Donde(string id, int de) => FindObjectsByType<Travesura>().FirstOrDefault(x => x.id == id && (x.grupo == de || x.grupo == 0));

        /// Todo el camino hasta dejarla puesta.
        IEnumerator Ponerla(string id, int de, EstadoPapel que, bool foto = false)
        {
            string n = $"{Jugadas.Por(id).numero} {id} {(que == Po ? "popó" : "pipí")}";
            var t = Donde(id, de);
            if (t == null) { Punto($"{n}: existe", false); yield break; }
            Llenarse();
            ManosSucias.I.Lavar();
            VidaMaestra.I.Higiene.Limpiar();
            bool bien = false;
            if (t.cajon != null && !t.cajon.Abierto)
            {
                yield return Llegar(t.cajon, b => bien = b);
                Punto($"{n}: se llega al cajón", bien);
                if (bien) Manos.Accion();
                yield return new WaitForSeconds(0.7f);
                Punto($"{n}: el cajón abre", t.cajon.Abierto);
            }
            if (id == Jugadas.Lonche)
            {
                var refri = Buscar<PuertaMueble>("refri_maestras");
                yield return Llegar(refri, b => bien = b);
                Punto($"{n}: se llega al refrigerador", bien);
                if (!refri.Abierta) Manos.Accion();
                yield return new WaitForSeconds(1.2f);
            }
            if (id == Jugadas.Ventilador)
            {
                var a = FindObjectsByType<Apagador>().First(x => x.sala == "salon_" + de);
                if (Apagador.AireDe(a.sala)) { yield return Llegar(a, b => bien = b); Punto($"{n}: se llega al apagador", bien); Manos.Accion2(); yield return new WaitForSeconds(0.4f); }
                Punto($"{n}: ventilador apagado", !Apagador.AireDe(a.sala));
            }
            yield return Llegar(t, b => bien = b);
            Punto($"{n}: se llega caminando y se apunta", bien, $"«{Manos.TextoAccion}»");
            if (!bien) yield break;
            Manos.Accion();
            if (id == Jugadas.Lonche)
            {
                yield return Tocar("Boton " + Cuenta.NombreDe(de), b => bien = b);
                Punto($"{n}: se escoge de quién", bien);
            }
            yield return null;
            bool abierto = Hud.I.PanelAbierto;
            yield return null;
            var botones = FindObjectsByType<Button>().Where(x => x.isActiveAndEnabled && x.name is "Boton Pipí" or "Boton Popó").Select(x => x.name).ToArray();
            Punto($"{n}: el menú ofrece lo que debe", abierto && botones.Length == (Jugadas.Por(id).solo == null ? 2 : 1), string.Join(", ", botones));
            if (foto) yield return Captura($"rev_menu_{id}");
            float barra = VidaMaestra.I.Digestion.De(que);
            yield return Tocar(que == Po ? "Boton Popó" : "Boton Pipí", b => bien = b);
            Punto($"{n}: se escoge con el dedo", bien);
            yield return new WaitForSeconds(0.5f);
            bool volteo = Disimulo.I.Activo;
            for (float s = 0; s < 6f && Disimulo.I.Activo; s += Time.deltaTime) yield return null;
            yield return null;
            Punto($"{n}: voltea la cámara y queda puesta", volteo && Trampas.Hay(id, de));
            Punto($"{n}: gasta la barra y ensucia las manos", VidaMaestra.I.Digestion.De(que) < barra - 5f && ManosSucias.Hay, $"{barra:F0} → {VidaMaestra.I.Digestion.De(que):F0}");
        }

        /// Se queda viendo desde ahí hasta que caigan todas; cada una se tiene que ver y oír.
        IEnumerator VerCaer(string foto, Vector3 pie, Vector3 mira, float tope, params (string id, int de, EstadoPapel que)[] cuales)
        {
            foreach (var (id, _, _) in cuales) repartidas.Remove(id);
            dicho.Clear();
            var vistas = new HashSet<string>();
            string ultima = null;
            float limite = Time.time + tope, actua = 0f;
            Maestra.Teleportar(pie, mira);
            while (Time.time < limite && cuales.Any(c => Trampas.Hay(c.id, c.de)))
            {
                var quien = FindObjectsByType<Personaje>().FirstOrDefault(p => p.Actuando);
                actua = quien != null ? actua + Time.deltaTime : 0f;
                var va = dicho.LastOrDefault(d => d.Contains("va a caer") || d.Contains("viene a marcar"));
                if (va != null && va != ultima) { ultima = va; actua = 0f; foreach (var c in cuales) if (va.Contains($"travesura {Jugadas.Por(c.id).numero}")) vistas.Add(c.id); }
                if (quien != null && Time.frameCount % 12 == 0) Maestra.Teleportar(pie, quien.transform.position + Vector3.up * 1.15f);
                yield return null;
            }
            yield return Captura($"rev_{foto}_fin");
            yield return new WaitForSeconds(1f);
            foreach (var (id, de, que) in cuales)
            {
                var j = Jugadas.Por(id);
                string n = $"{j.numero} {id} {(que == Po ? "popó" : "pipí")}";
                Punto($"{n}: la descubren a su hora", !Trampas.Hay(id, de));
                if (id is not Jugadas.Aire and not Jugadas.Foto) Punto($"{n}: se le ve hacerlo", vistas.Contains(id));
                Punto($"{n}: dice lo suyo", SeDijo($"[{j.frase}"));
                Punto($"{n}: da sus puntos", repartidas.TryGetValue(id, out var r) && !r.culpada && r.puntos == Jugadas.Puntos(j, que, false), repartidas.TryGetValue(id, out r) ? $"{r.puntos}" : "nada");
            }
        }

        static int Otra => Cuenta.Grupo == 2 ? 3 : 2;

        // ------------------------------------------------------------ 21, 22, 24, 25, 26 y 34: en el salón de otra

        IEnumerator RevSalon()
        {
            int de = Otra;
            string sala = "salon_" + de;
            float x = -27f + (de - 1) * 6f;
            Log($"juega {Cuenta.Quien} · víctima {Cuenta.NombreDe(de)}");
            foreach (var que in new[] { Pi, Po })
            {
                CicloDiaNoche.I.PonerHora(6.2f);
                yield return Entrar(sala);
                var cuales = new[] { Jugadas.Bolsa, Jugadas.Zapatos, Jugadas.Silla, Jugadas.Sueter, Jugadas.Cajon, Jugadas.Ventilador }.Where(id => Jugadas.Por(id).solo == null || Jugadas.Por(id).solo == que).Select(id => (id, de, que)).ToArray();
                foreach (var (id, _, _) in cuales) yield return Ponerla(id, de, que, foto: que == Pi && id == Jugadas.Bolsa);
                int manchas = Mancha.Todas.Count, salpicadas = Salpicado.Todos.Count;
                ManosSucias.I.Lavar();
                CicloDiaNoche.I.PonerHora(13.5f);
                yield return VerCaer($"salon_{Cuenta.Quien}_{que}", new Vector3(x + 3.9f, 0.05f, -11.6f), new Vector3(x + 1f, 1f, -12.4f), 75f, cuales);
                Punto($"22 zapatos {que}: quedan pisadas", Mancha.Todas.Count > manchas, $"{Mancha.Todas.Count - manchas}");
                var ella = Companera.Todas.First(c => c.grupo == de);
                Punto($"25 sueter {que}: lo trae puesto", Trampas.SueterDe == de && ella.GetComponentsInChildren<SkinnedMeshRenderer>().Any(r => r.name.EndsWith("sueter")));
                if (que == Po) Punto("34 ventilador: salpica y queda prendido", Salpicado.Todos.Count > salpicadas && Apagador.AireDe(sala), $"{Salpicado.Todos.Count - salpicadas} superficies");
                yield return OtroDia();
                Punto($"25 sueter {que}: se lo quita al irse", Trampas.SueterDe == 0);
                foreach (var m in Mancha.Todas.ToArray()) m.Limpiar();
                foreach (var m in Salpicado.Todos.ToArray()) m.Limpiar();
                Exp.trampas.Clear();
            }
            // lo que trae en la mano: un papel usado y un objeto
            foreach (var (id, cosa) in new[] { (Jugadas.Bolsa, "papel"), (Jugadas.Cajon, "papel"), (Jugadas.Bolsa, "objeto"), (Jugadas.Cajon, "objeto") })
            {
                string n = $"{Jugadas.Por(id).numero} {id} con {cosa}";
                CicloDiaNoche.I.PonerHora(6.2f);
                yield return Entrar(sala);
                Agarrable a;
                if (cosa == "papel") a = PedazoPapel.Crear(new RegistroPapel { origen = "salones", zona = "salones", largo = 0.5f, semilla = 9, estado = Po, cuando = MemoriaPapel.Ahora }, Cuerpo.I.materiales, Manos.PuntoCarga).Agarrable;
                else a = FindObjectsByType<Agarrable>().First(q => q.nombre == "la pelota" && GestorZonas.I.SalaEn(q.transform.position)?.id == sala);
                a.Cuerpo.position = Manos.PuntoCarga;
                Manos.Tomar(a);
                yield return new WaitForSeconds(0.3f);
                var t = Donde(id, de);
                bool bien = false;
                if (t.cajon != null) { yield return Llegar(t.cajon, b => bien = b); Punto($"{n}: abre el cajón con las manos ocupadas", bien); Manos.Accion(); yield return new WaitForSeconds(0.7f); }
                yield return Llegar(t, b => bien = b);
                Punto($"{n}: se apunta con eso en la mano", bien, $"«{Manos.TextoAccion}»");
                Manos.Accion();
                yield return new WaitForSeconds(0.5f);
                Punto($"{n}: queda adentro y se vacía la mano", Trampas.Hay(id, de) && Manos.Cargando == null);
                CicloDiaNoche.I.PonerHora(13.5f);
                Maestra.Teleportar(new Vector3(x + 3.9f, 0.05f, -11.6f), new Vector3(x + 1f, 1f, -12.4f));
                dicho.Clear();
                repartidas.Clear();
                for (float s = 0; s < 45f && Trampas.Hay(id, de); s += Time.deltaTime) yield return null;
                yield return new WaitForSeconds(1.2f);
                Punto($"{n}: lo descubre y lo dice", !Trampas.Hay(id, de) && SeDijo(cosa == "papel" ? $"[companera-{id}" : "[companera-escondido"));
                Punto($"{n}: mitad de puntos", repartidas.TryGetValue(id, out var r) && r.puntos == Jugadas.Puntos(Jugadas.Por(id), Po, true), $"{r.puntos}");
                if (cosa == "objeto") { Punto($"{n}: lo saca y queda en el salón", a != null && a.gameObject.activeInHierarchy && GestorZonas.I.SalaEn(a.transform.position)?.id == sala); yield return Captura($"rev_objeto_{id}"); }
                Exp.trampas.Clear();
                yield return OtroDia();
            }
        }

        // ------------------------------------------------------------ 23, 27, 29, 30, 31, 32, 35 y 37: la sala de maestras

        IEnumerator RevJunta()
        {
            int de = Otra;
            var sigue = new[] { (Jugadas.Termo, 0, Pi), (Jugadas.Lonche, de, Pi), (Jugadas.Pastel, 0, Pi), (Jugadas.Garrafon, 0, Pi), (Jugadas.Salsa, 0, Po), (Jugadas.Perfume, 0, Pi) };
            for (int dia = 0; dia < 2; dia++)
            {
                CicloDiaNoche.I.PonerHora(6.2f);
                yield return Entrar("junta");
                if (dia == 1) sigue = new[] { (Jugadas.Lonche, de, Po), (Jugadas.Pastel, 0, Po) };
                foreach (var (id, g, que) in sigue) yield return Ponerla(id, g, que, foto: dia == 0 && id is Jugadas.Lonche or Jugadas.Pastel);
                if (dia == 0)
                {
                    yield return Ponerla(Jugadas.Checador, 0, Po);
                    ManosSucias.I.Lavar();
                    CicloDiaNoche.I.PonerHora(7.6f);
                    yield return VerCaer("checador", new Vector3(4.6f, 0.05f, -7.4f), new Vector3(7.4f, 1.2f, -6.2f), 60f, (Jugadas.Checador, 0, Po));
                }
                ManosSucias.I.Lavar();
                CicloDiaNoche.I.PonerHora(13.97f);
                yield return VerCaer($"junta_{Cuenta.Quien}_{dia}", new Vector3(7.75f, 0.05f, -7.3f), new Vector3(5f, 1f, -9.6f), 75f, sigue);
                int antes = Exp.jugadas.Count(q => q == Jugadas.Tanda);
                if (dia == 0)
                {
                    for (float s = 0; s < 45f && Exp.enfermas > 0; s += Time.deltaTime) yield return null;
                    yield return new WaitForSeconds(1f);
                    var fuera = Necesidad.Todas.Where(q => q.Autor != null).ToArray();
                    Punto("32 tanda: corren y no todas llegan", Exp.jugadas.Contains(Jugadas.Tanda) && fuera.Length > 0, $"{fuera.Length} charcos");
                    Punto("32 tanda: quedan afuera del baño de maestras", fuera.All(q => q.Punto.x is > 18f and < 23f && q.Punto.z < -25f));
                    Punto("32 tanda: alguien lo dice", SeDijo("[companera-tanda"));
                    foreach (var q in fuera) q.Limpiar();
                }
                else
                {
                    for (float s = 0; s < 45f && Exp.enfermas > 0; s += Time.deltaTime) yield return null;
                    Log($"segundo día: corrieron, charcos {Necesidad.Todas.Count(q => q.Autor != null)}");
                    foreach (var q in Necesidad.Todas.Where(q => q.Autor != null).ToArray()) q.Limpiar();
                }
                Exp.trampas.Clear();
                Exp.enfermas = 0;
                yield return OtroDia();
            }
        }

        // ------------------------------------------------------------ 28, 33, 36, 38, 39, 40 y 41

        IEnumerator RevResto()
        {
            int de = Otra;
            bool bien = false;
            // 33 y 39, en dirección sin la directora
            CicloDiaNoche.I.PonerHora(6.2f);
            yield return Entrar("direccion");
            yield return Ponerla(Jugadas.Aire, 0, Po, foto: true);
            var tel = Buscar<CosaDireccion>("telefono_direccion");
            Llenarse();
            yield return Llegar(tel, b => bien = b);
            Punto("33 telefono: se llega y ofrece embarrarlo", bien && Manos.TextoAccion2 == "Embarrar la bocina", $"«{Manos.TextoAccion2}»");
            Manos.Accion2();
            yield return Tocar("Boton Popó", b => bien = b);
            yield return new WaitForSeconds(0.5f);
            for (float s = 0; s < 6f && Disimulo.I.Activo; s += Time.deltaTime) yield return null;
            Punto("33 telefono: queda puesta", Trampas.Hay(Jugadas.Telefono));
            // 28, con Juana fuera
            foreach (var que in new[] { Pi, Po })
            {
                CicloDiaNoche.I.PonerHora(6.2f);
                yield return IrA("cafeteria_barra");
                yield return Ponerla(Jugadas.Olla, 0, que);
                if (que == Pi)
                {
                    // de una vez, la llamada
                    ManosSucias.I.Lavar();
                    CicloDiaNoche.I.PonerHora(8.6f);
                    yield return Entrar("junta");
                    dicho.Clear();
                    var otro = FindObjectsByType<TelefonoSala>().First();
                    yield return Llegar(otro, b => bien = b);
                    Punto("33 telefono: se llega al de la sala de maestras", bien, $"«{Manos.TextoAccion}»");
                    Manos.Accion();
                    yield return new WaitForSeconds(4.5f);
                    Punto("33 telefono: contesta embarrada", !Trampas.Hay(Jugadas.Telefono) && Exp.jugadas.Contains(Jugadas.Telefono) && SeDijo("[directora-telefono"));
                }
                ManosSucias.I.Lavar();
                CicloDiaNoche.I.PonerHora(11.04f);
                yield return IrA("cafeteria_barra");
                yield return VerCaer($"olla_{que}", Maestra.transform.position, Juana.I.transform.position + Vector3.up, 20f, (Jugadas.Olla, 0, que));
                if (que == Pi) { yield return OtroDia(); Exp.enfermas = 0; }
            }
            // 39: tres días de trabajo seguidos, y también al prenderlo con ella ahí
            var aire = Exp.trampas.Find(t => t.id == Jugadas.Aire);
            Log($"aire: ya apestó {aire?.probaron} días");
            Punto("39 aire: sigue apestando al otro día", aire != null && aire.probaron is 1 or 2);
            Punto("39 aire: dio puntos una sola vez", repartidas.TryGetValue(Jugadas.Aire, out var ra) && ra.puntos == Jugadas.Puntos(Jugadas.Por(Jugadas.Aire), Po, false), $"{ra.puntos}");
            CicloDiaNoche.I.PonerHora(12.4f);
            yield return IrA("direccion");
            dicho.Clear();
            var ap = Donde(Jugadas.Aire, 0);
            yield return Llegar(ap, b => bien = b);
            Manos.Accion2();
            yield return new WaitForSeconds(1f);
            Punto("39 aire: al prenderlo, la directora se queja", bien && SeDijo("[directora-aire"), $"«{Manos.TextoAccion2}»");
            for (int k = 0; k < 4 && Trampas.Hay(Jugadas.Aire); k++) { CicloDiaNoche.I.Reloj.Dia++; CicloDiaNoche.I.PonerHora(10.05f); yield return new WaitForSeconds(1.2f); }
            Punto("39 aire: al tercer día se acaba", !Trampas.Hay(Jugadas.Aire));
            // 38
            yield return OtroDia();
            Maestra.Teleportar(new Vector3(22.2f, 0.05f, -6.9f), new Vector3(24f, 1f, -7.5f));
            yield return EsperarZonas();
            Maestra.Teleportar(new Vector3(22.2f, 0.05f, -6.9f), new Vector3(24f, 1f, -7.5f));
            yield return new WaitForSeconds(0.4f);
            yield return Ponerla(Jugadas.Trapeador, 0, Po);
            ManosSucias.I.Lavar();
            dicho.Clear();
            Maestra.Teleportar(new Vector3(25.2f, 0.05f, -2.9f), new Vector3(25f, 0.1f, -5.2f));
            CicloDiaNoche.I.PonerHora(11.99f);
            for (float s = 0; s < 14f && Trampas.Hay(Jugadas.Trapeador); s += Time.deltaTime) { if (Time.frameCount % 20 == 0 && Intendenta.I.EnTurno) Maestra.Teleportar(new Vector3(Mathf.Min(Intendenta.I.transform.position.x + 2.2f, 28.6f), 0.05f, Intendenta.I.transform.position.z + 2.4f), Intendenta.I.transform.position); yield return null; }
            Punto("38 trapeador: va dejando la franja", Mancha.Todas.Count(m => m.Lugar == "el piso") >= 4, $"{Mancha.Todas.Count}");
            yield return Captura("rev_trapeador");
            for (float s = 0; s < 70f && Trampas.Hay(Jugadas.Trapeador); s += Time.deltaTime) { Maestra.Teleportar(Intendenta.I.transform.position + new Vector3(2.5f, 0.05f, 1.5f), Intendenta.I.transform.position + Vector3.up); yield return new WaitForSeconds(0.5f); s += 0.5f; }
            yield return new WaitForSeconds(0.5f);
            Punto("38 trapeador: se da cuenta y lo dice", !Trampas.Hay(Jugadas.Trapeador) && SeDijo("[intendenta-trapeador"));
            Punto("38 trapeador: da sus puntos", repartidas.TryGetValue(Jugadas.Trapeador, out var rt) && rt.puntos == 36, $"{rt.puntos}");
            foreach (var m in Mancha.Todas.ToArray()) m.Limpiar();
            // 40: las llaves del gancho, a una taza usada
            yield return OtroDia();
            yield return Entrar("junta");
            var gancho = Donde(Jugadas.Llaves, 0);
            yield return Llegar(gancho, b => bien = b);
            Punto("40 llaves: se llega al llavero", bien, $"«{Manos.TextoAccion}»");
            Manos.Accion();
            yield return Tocar("Boton " + Cuenta.NombreDe(de), b => bien = b);
            Punto("40 llaves: se escoge de quién", bien && Trampas.LlavesDe == de);
            yield return IrA("banos_maestras");
            var taza = FindObjectsByType<Inodoro>().Where(w => !w.descompuesto && w.name.Contains("maestras")).OrderBy(w => w.name).First();
            var (tazaNombre, tazaPunto) = (taza.name, taza.transform.position);      // el baño se descarga y se vuelve a cargar
            var puerta = FindObjectsByType<Puerta>().Where(p => p.name.StartsWith("puerta_cubiculo")).OrderBy(p => Vector3.Distance(p.transform.position, taza.transform.position)).First();
            if (!puerta.Abierta) puerta.Abrir();
            yield return new WaitForSeconds(1.2f);
            Llenarse();
            yield return Llegar(taza, b => bien = b);
            Punto("40 llaves: se llega a la taza", bien, $"«{Manos.TextoAccion2}»");
            Manos.Accion2();
            yield return new WaitForSeconds(0.5f);
            for (float s = 0; s < 7f && Disimulo.I.Activo; s += Time.deltaTime) yield return null;
            yield return new WaitForSeconds(0.4f);
            Punto("40 llaves: ofrece echarlas en la taza usada", Manos.TextoAccion2 == "Echar las llaves de " + Cuenta.NombreDe(de), $"«{Manos.TextoAccion2}»");
            Manos.Accion2();
            yield return new WaitForSeconds(0.4f);
            Punto("40 llaves: quedan adentro", Trampas.Hay(Jugadas.Llaves, de) && Trampas.LlavesDe == 0);
            VidaMaestra.I.Higiene.Limpiar();
            ManosSucias.I.Lavar();
            // la intendenta pasa a mediodía y no le jala
            CicloDiaNoche.I.PonerHora(11.99f);
            yield return new WaitForSeconds(35f);
            Punto("40 llaves: la intendenta no le jala", Exp.trampas.Find(t => t.id == Jugadas.Llaves)?.taza == tazaNombre);
            // 36: por la espalda, cuando está sola en su salón
            CicloDiaNoche.I.PonerHora(13.5f);
            yield return Entrar("salon_" + de);
            var ella = Companera.Todas.First(c => c.grupo == de);
            for (float s = 0; s < 30f && !(ella.En == "salon_" + de && ella.EnSuLugar); s += Time.deltaTime) yield return null;
            Llenarse();
            bien = false;
            for (int k = 0; k < 14 && !bien; k++)
            {
                var tras = ella.transform.position + ella.transform.forward * 0.8f;
                foreach (var p in Rutas.Buscar(Maestra.transform.position, tras, Quepo)) yield return Andar(p, 4f);
                Maestra.Teleportar(Maestra.transform.position, ella.transform.position + Vector3.up * 1.2f);
                yield return new WaitForSeconds(0.2f);
                if (Manos.Objetivo is Espalda) { if (k == 0 || !bien) yield return Captura("rev_espalda"); Manos.Accion(); yield return new WaitForSeconds(0.2f); bien = Trampas.Hay(Jugadas.Foto, de); }
            }
            Punto("36 foto: se le llega por la espalda y se le pega", bien);
            CicloDiaNoche.I.PonerHora(13.98f);
            yield return Entrar("junta");
            ManosSucias.I.Lavar();
            dicho.Clear();
            Maestra.Teleportar(new Vector3(7.75f, 0.05f, -7.3f), new Vector3(5f, 1.2f, -9.6f));
            while (CicloDiaNoche.I.Reloj.Hora is > 13f and < 14.64f) yield return null;
            for (float s = 0; s < 6f && Trampas.Hay(Jugadas.Foto, de); s += Time.deltaTime) yield return null;
            yield return new WaitForSeconds(1f);
            Punto("36 foto: sale en la foto y la directora lo dice", Exp.foto == de && SeDijo("[directora-foto"));
            Punto("36 foto: da sus puntos", repartidas.TryGetValue(Jugadas.Foto, out var rf) && rf.puntos == 39, $"{rf.puntos}");
            // las llaves, al irse
            for (float s = 0; s < 45f && !ella.Actuando; s += Time.deltaTime) yield return null;
            Punto("40 llaves: las busca al irse", ella.Actuando && SeDijo("[companera-sinllaves"));
            yield return IrA("banos_maestras");
            for (float s = 0; s < 60f && Trampas.Hay(Jugadas.Llaves, de); s += Time.deltaTime) yield return null;
            yield return new WaitForSeconds(0.5f);
            Punto("40 llaves: llega a la taza y las ve", !Trampas.Hay(Jugadas.Llaves, de) && SeDijo("[companera-llaves") && Vector3.Distance(ella.transform.position, tazaPunto) < 1.6f, $"a {Vector3.Distance(ella.transform.position, tazaPunto):F1} m");
            Punto("40 llaves: da sus puntos", repartidas.TryGetValue(Jugadas.Llaves, out var rl) && rl.puntos == 36, $"{rl.puntos}");
            yield return IrA("direccion");
            var foto = FindObjectsByType<FotoPersonal>().First();
            yield return Llegar(foto, b => bien = b);
            yield return Captura("rev_foto");
            Punto("36 foto: colgada en dirección con su mancha", bien && foto.transform.childCount > 0);
            // 41: a la tercera, se venga al día siguiente y sin que nadie la empuje
            Log($"contra {Cuenta.NombreDe(de)}: {Exp.Contra(de)}");
            yield return OtroDia();
            while (Exp.Contra(de) % 3 != 2) Exp.Molestar(de);
            yield return Entrar("salon_" + de);
            yield return Ponerla(Jugadas.Silla, de, Pi);
            ManosSucias.I.Lavar();
            CicloDiaNoche.I.PonerHora(13.6f);
            yield return Entrar("junta");
            for (float s = 0; s < 30f && Trampas.Hay(Jugadas.Silla, de); s += Time.deltaTime) yield return null;
            var v = Exp.trampas.Find(t => t.id == Jugadas.Venganza);
            Punto("24 silla: si estás lejos, avisa la campanita", SeDijo("Se oyó un grito en el salón de " + Cuenta.NombreDe(de)));
            Punto("41 venganza: a la tercera queda pendiente para otro día", v != null && v.cuando > MemoriaPapel.Ahora + 8f, v != null ? $"día {Mathf.FloorToInt(v.cuando / 24f)} a las {v.cuando % 24f:F1}" : "nada");
            if (v != null)
            {
                CicloDiaNoche.I.Reloj.Dia = Mathf.FloorToInt(v.cuando / 24f);
                CicloDiaNoche.I.PonerHora(7.86f);
                ManosSucias.I.Lavar();
                for (float s = 0; s < 8f && Exp.trampas.Contains(v); s += Time.deltaTime) yield return null;
                yield return new WaitForSeconds(0.6f);
                Punto("41 venganza: llega sola y te deja las manos sucias", !Exp.trampas.Contains(v) && ManosSucias.Hay && SeDijo("Huele a venganza de " + Cuenta.NombreDe(de)));
            }
        }

        /// El destello de la foto dura un cuarto de segundo: aquí, tres.
        IEnumerator RevDestello()
        {
            Trampas.I.Poner(Jugadas.Por(Jugadas.Foto), Otra, Po, false);
            CicloDiaNoche.I.PonerHora(14.0f);
            yield return Entrar("junta");
            Maestra.Teleportar(new Vector3(7.75f, 0.05f, -7.3f), new Vector3(5f, 1.2f, -9.6f));
            yield return new WaitForSeconds(24f);
            CicloDiaNoche.I.PonerHora(14.6f);
            Trampas.Obturador = 0.08f;
            for (float s = 0; s < 50f && GameObject.Find("flash") == null; s += Time.deltaTime) yield return null;
            Punto("36 foto: se ve el destello", GameObject.Find("flash") != null, CicloDiaNoche.I.Reloj.Texto);
            yield return Captura("rev_flash");
            Trampas.Obturador = 1f;
            Punto("36 foto: lo dice la directora", SeDijo("[directora-foto"));
            // le limpian la mancha cuando ya va hacia ella: en el patio, y mientras la está tallando
            yield return OtroDia();
            var lejos = Necesidad.Crear(Po, Cuerpo.I.materiales, new Vector3(16f, 0.02f, -4.6f));
            var cerca = Necesidad.Crear(Po, Cuerpo.I.materiales, new Vector3(12f, 0.02f, -4.6f));
            CicloDiaNoche.I.PonerHora(11.99f);
            Maestra.Teleportar(new Vector3(14f, 0.05f, -2.6f), new Vector3(16f, 0.5f, -4.6f));
            for (float s = 0; s < 120f && lejos != null; s += Time.deltaTime) { if (Vector3.Distance(Intendenta.I.transform.position, lejos.transform.position) < 3f && Intendenta.I.Limpiadas == 0 && CicloDiaNoche.I.Reloj.Hora > 12.1f) { lejos.Limpiar(); break; } yield return null; }
            for (float s = 0; s < 60f && cerca != null; s += Time.deltaTime) { if (SeDijo("[intendenta-ni-modo")) { cerca.Limpiar(); break; } yield return null; }
            for (float s = 0; s < 60f && Intendenta.I.EnTurno; s += Time.deltaTime) yield return null;
            Punto("intendenta: si le ganan la mancha, sigue con lo suyo y acaba su turno", !Intendenta.I.EnTurno, CicloDiaNoche.I.Reloj.Texto);
        }

        // ------------------------------------------------------------ cuando no se puede

        IEnumerator RevNoSePuede()
        {
            bool bien = false;
            int de = Otra;
            // con gente ahí, ni se abre el menú
            foreach (var (sala, hora, id, g) in new[] { ("direccion", 8.8f, Jugadas.Aire, 0), ("cafeteria_barra", 9.2f, Jugadas.Olla, 0), ("salon_" + de, 9.2f, Jugadas.Silla, de), ("junta", 14.4f, Jugadas.Pastel, 0) })
            {
                CicloDiaNoche.I.PonerHora(hora);
                yield return sala == "cafeteria_barra" ? IrA(sala) : Entrar(sala);
                yield return new WaitForSeconds(sala == "junta" ? 24f : 5f);
                Llenarse();
                var t = Donde(id, g);
                dicho.Clear();
                int antes = Exp.trampas.Count;
                yield return Llegar(t, b => bien = b);
                if (bien) Manos.Accion(); else t.Usar(Manos);
                yield return null;
                yield return null;
                Punto($"no se puede: {id} en {sala} con gente", !Hud.I.PanelAbierto && Exp.trampas.Count == antes && (SeDijo("Hay alguien aquí") || SeDijo("Aquí hay niños")), dicho.LastOrDefault(d => d.Contains("aviso")) ?? "sin aviso");
                Hud.I.CerrarPaneles();
            }
            // alguien entra a la mitad
            foreach (var (sala, hora, id, g) in new[] { ("direccion", 7.488f, Jugadas.Aire, 0), ("cafeteria_barra", 7.488f, Jugadas.Olla, 0), ("junta", 13.99f, Jugadas.Pastel, 0), ("salon_" + de, 13.49f, Jugadas.Silla, de) })
            {
                yield return OtroDia();
                yield return sala == "cafeteria_barra" ? IrA(sala) : Entrar(sala);
                Llenarse();
                var t = Donde(id, g);
                yield return Llegar(t, b => bien = b);
                yield return new WaitForSeconds(1f);
                CicloDiaNoche.I.PonerHora(hora);
                if (sala == "junta") for (float s = 0; s < 25f && !FindObjectsByType<Personaje>().Any(p => p.PuedeNotar && Vector3.Distance(p.transform.position, new Vector3(6.3f, 0f, -5f)) < 0.9f); s += Time.deltaTime) yield return null;
                if (sala.StartsWith("salon_")) for (float s = 0; s < 40f && !Companera.Todas.Any(c => c.PuedeNotar && Vector3.Distance(c.transform.position, new Vector3(-27f + (de - 1) * 6f + 1.075f, 0f, -5f)) < 0.9f); s += Time.deltaTime) yield return null;
                dicho.Clear();
                int antes = Exp.trampas.Count;
                Manos.Accion();
                yield return Tocar("Boton Popó", b => bien = b);
                yield return new WaitForSeconds(0.3f);
                bool empezo = Disimulo.I.Activo;
                for (float s = 0; s < 6f && Disimulo.I.Activo; s += Time.deltaTime) yield return null;
                yield return null;
                Punto($"se interrumpe: {id} en {sala}", empezo && Exp.trampas.Count == antes && SeDijo("interrumpida"), $"empezó {empezo} · puestas {Exp.trampas.Count - antes} · {CicloDiaNoche.I.Reloj.Texto}");
                Punto($"se interrumpe: {id} no gasta la barra", VidaMaestra.I.Digestion.De(Po) > 95f, $"{VidaMaestra.I.Digestion.De(Po):F0}");
                Exp.trampas.Clear();
            }
            // la propia no
            yield return OtroDia();
            yield return Entrar(Cuenta.Salon);
            foreach (var id in new[] { Jugadas.Bolsa, Jugadas.Silla, Jugadas.Ventilador }) Punto($"la propia {id} no se ofrece", !Donde(id, Cuenta.Grupo).Disponible);
        }

        // ------------------------------------------------------------ la culpa y la pista

        IEnumerator RevCulpa()
        {
            GestorTravesuras.I.sensibilidad = 1f;
            int de = Otra;
            bool bien = false;
            float x = -27f + (de - 1) * 6f;
            // se le cae la pista, y la recoge
            Trampas.SeCae = true;
            CicloDiaNoche.I.PonerHora(6.2f);
            yield return Entrar("salon_" + de);
            yield return Ponerla(Jugadas.Bolsa, de, Pi);
            yield return new WaitForSeconds(4.2f);
            Punto("pista: se oye caer", SeDijo("se te cayó algo"));
            var pista = FindObjectsByType<PistaCaida>().FirstOrDefault();
            Punto("pista: está en el piso", pista != null);
            if (pista != null)
            {
                yield return Llegar(pista, b => bien = b);
                Punto("pista: se llega y se recoge", bien, $"«{Manos.TextoAccion}»");
                yield return Captura("rev_pista");
                Manos.Accion();
                yield return new WaitForSeconds(0.5f);
                Punto("pista: ya no está", !Exp.trampas[0].pista && FindObjectsByType<PistaCaida>().Length == 0);
            }
            Exp.trampas.Clear();
            // esta vez se queda: casi seguro la culpan (se repite hasta tres veces, por el azar)
            for (int k = 0; k < 3; k++)
            {
                CicloDiaNoche.I.PonerHora(6.2f);
                yield return Entrar("salon_" + de);
                yield return Ponerla(Jugadas.Silla, de, Pi);
                ManosSucias.I.Lavar();
                yield return new WaitForSeconds(1f);
                Punto("pista: quedó tirada", Exp.trampas.Find(t => t.id == Jugadas.Silla)?.pista == true);
                int quejas = Quejas.Total, cochina = Exp.cochina, puntos = Exp.puntos, dinero = Exp.dinero;
                repartidas.Clear();
                dicho.Clear();
                CicloDiaNoche.I.PonerHora(13.5f);
                Maestra.Teleportar(new Vector3(x + 3.9f, 0.05f, -11.6f), new Vector3(x + 1f, 1f, -12.4f));
                for (float s = 0; s < 40f && Trampas.Hay(Jugadas.Silla, de); s += Time.deltaTime) yield return null;
                yield return new WaitForSeconds(0.6f);
                yield return Captura("rev_culpa_1");
                yield return new WaitForSeconds(3.6f);
                bool culpada = repartidas.TryGetValue(Jugadas.Silla, out var r) && r.culpada;
                if (!culpada) { Log("esta vez no la culparon (5 de cada 100)"); yield return OtroDia(); continue; }
                Punto("culpa: con la pista la culpan", true);
                Punto("culpa: levanta queja y no da puntos", Quejas.Total == quejas + 1 && Exp.cochina == cochina, $"quejas {Quejas.Total - quejas} · dinero {Exp.dinero - dinero}");
                Punto("culpa: enseña la pista y lo dice", SeDijo("[companera-pista") && SeDijo("Encontraron " + PistaCaida.Cosa(Cuenta.Quien)));
                yield return Captura("rev_culpa_2");
                break;
            }
            yield return OtroDia();
            CicloDiaNoche.I.PonerHora(8.7f);
            dicho.Clear();
            yield return IrA("direccion");
            Maestra.Teleportar(new Vector3(12.2f, 0.05f, -8.2f), Directora.I.transform.position + Vector3.up);
            yield return new WaitForSeconds(9f);
            Punto("culpa: la directora la regaña por la maldad", SeDijo("[directora-maldad") && !Quejas.Hay);
            yield return Captura("rev_culpa_3");
            // cuántas veces la culpan sin pista: manos limpias y manos sucias
            Trampas.SeCae = false;
            Exp.trampas.Clear();
            int[] veces = new int[2];
            for (int sucias = 0; sucias < 2; sucias++)
                for (int k = 0; k < 40; k++)
                {
                    if (sucias == 1) ManosSucias.Ensuciar(Po, 0.4f); else ManosSucias.I.Lavar();
                    for (int g = 1; g < Exp.contra.Length; g++) Exp.contra[g] = 0;
                    repartidas.Clear();
                    Trampas.I.Descubrir(Trampas.I.Poner(Jugadas.Por(Jugadas.Aire), 0, Po, false));
                    Exp.trampas.Clear();
                    if (repartidas[Jugadas.Aire].culpada) veces[sucias]++;
                    if (k % 10 == 9) yield return null;
                }
            Quejas.Olvidar();
            Punto("culpa: con las manos limpias, rara vez", veces[0] is >= 1 and <= 14, $"{veces[0]} de 40");
            Punto("culpa: con las manos sucias, seguido", veces[1] is >= 14 and <= 34, $"{veces[1]} de 40");
        }

        // ------------------------------------------------------------ las cuatro hojas, desde una partida sin nada

        IEnumerator RevHojas()
        {
            Punto("hojas: empieza sin ninguna", Exp.paginas.Count == 0 && !Manual.Sabe);
            CicloDiaNoche.I.PonerHora(6.2f);
            yield return Entrar("salon_" + Otra);
            Punto("hojas: sin ellas no se ofrece ninguna maldad", FindObjectsByType<Travesura>().All(t => t.Accion is not "Hacer la maldad"));
            for (int vuelta = 0; vuelta < 2; vuelta++)
            {
                if (vuelta == 1) Exp.malicia = Manual.Cochina;
                foreach (var (n, sala) in new[] { (1, "junta"), (2, "comedor"), (3, "salon_4"), (4, "casona") })
                {
                    if (sala is "junta" or "salon_4") yield return Entrar(sala); else yield return IrA(sala);
                    yield return new WaitForSeconds(0.5f);
                    var hoja = FindObjectsByType<PaginaManual>().FirstOrDefault(h => h.numero == n);
                    if (hoja == null) { Punto($"hoja {n}: existe", false); continue; }
                    bool bien = false;
                    yield return Llegar(hoja, b => bien = b);
                    if (vuelta == 0)
                    {
                        Punto($"hoja {n}: se llega caminando", bien);
                        dicho.Clear();
                        Manos.Accion();
                        yield return new WaitForSeconds(0.3f);
                        Punto($"hoja {n}: sin el manual no se entiende", SeDijo("Sin el resto no se entiende") && hoja.Disponible);
                        continue;
                    }
                    Manos.Accion();
                    yield return new WaitForSeconds(3.4f);
                    Punto($"hoja {n}: se recoge y enseña lo suyo", bien && Exp.SabeLa(n) && !hoja.isActiveAndEnabled);
                    yield return Captura($"rev_carta_{n}");
                    yield return Tocar("Seguir", b => bien = b);
                    Punto($"hoja {n}: la tarjeta se cierra con «Seguir»", bien);
                    yield return new WaitForSeconds(0.4f);
                }
            }
            yield return Entrar("salon_" + Otra);
            Punto("hojas: ya se ofrecen las maldades", Donde(Jugadas.Bolsa, Otra).Accion == "Hacer la maldad");
        }

        // ------------------------------------------------------------ cerrar y volver a abrir

        IEnumerator RevGuarda()
        {
            int de = Otra;
            CicloDiaNoche.I.PonerHora(6.2f);
            yield return Entrar("salon_" + de);
            Trampas.SeCae = true;
            yield return Ponerla(Jugadas.Bolsa, de, Po);
            Trampas.SeCae = false;
            yield return Ponerla(Jugadas.Silla, de, Pi);
            yield return Entrar("junta");
            yield return Ponerla(Jugadas.Termo, 0, Pi);
            Exp.foto = 4;
            Exp.Molestar(3);
            CicloDiaNoche.I.PonerHora(9f);
            VidaMaestra.I.Guardar();
            Log($"guarda {Puestas}");
        }

        IEnumerator RevGuarda2()
        {
            int de = Otra;
            Punto("guardado: siguen las tres puestas", Trampas.Hay(Jugadas.Bolsa, de) && Trampas.Hay(Jugadas.Silla, de) && Trampas.Hay(Jugadas.Termo), Puestas);
            Punto("guardado: hojas, foto y cuentas pendientes", Exp.paginas.Count == 4 && Exp.foto == 4 && Exp.Contra(3) == 1);
            CicloDiaNoche.I.PonerHora(12.9f);
            yield return Entrar("salon_" + de);
            yield return new WaitForSeconds(1f);
            Punto("guardado: la pista sigue tirada", FindObjectsByType<PistaCaida>().Length == 1);
            float x = -27f + (de - 1) * 6f;
            CicloDiaNoche.I.PonerHora(13.5f);
            yield return VerCaer("guardado", new Vector3(x + 3.9f, 0.05f, -11.6f), new Vector3(x + 1f, 1f, -12.4f), 50f, (Jugadas.Bolsa, de, Po), (Jugadas.Silla, de, Pi));
            CicloDiaNoche.I.PonerHora(13.97f);
            yield return VerCaer("guardado2", new Vector3(7.75f, 0.05f, -7.3f), new Vector3(5f, 1f, -9.6f), 50f, (Jugadas.Termo, 0, Pi));
        }
    }
}
