using System.Collections;
using System.Linq;
using UnityEngine;

namespace Nbp
{
    /// <summary>
    /// La intendenta (personaje ficticio). A las 7:50 abre: va al cuarto de máquinas, prende las luces y llena los tinacos. Limpia solo a las 12:00 y a las 16:00: sale de su cuarto, entra a cada baño, y después va
    /// a donde haya otra cochinada en el kinder. Hace cara de asco… y la limpia, porque a ella sí le toca. El resto del día no se le ve.
    /// Vive en la escena principal: camina por todo el kinder aunque los edificios estén descargados.
    /// </summary>
    public class Intendenta : Personaje
    {
        const string Zona = "banos";
        public static Intendenta I { get; private set; }

        /// Último turno que ya cumplió (día × 100 + hora), para no repetirlo si la zona se vuelve a cargar.
        static int ultimoTurno = -1, ultimaApertura = -1;

        public Transform casa, salida;
        [Tooltip("Cuarto de máquinas: afuera de la puerta, adentro y frente al tablero")]
        public Transform maquinasAfuera, maquinasDentro, tablero;
        public bool Abriendo { get; private set; }
        public int Aperturas { get; private set; }
        bool operando;
        protected override float BrazoOcupado => operando ? 68f : 0f;
        [System.Serializable]
        public class Bano
        {
            public string nombre;
            [Tooltip("accesible = el espacio libre dentro del cubículo para personas con discapacidad")]
            public Transform afuera, dentro, centro, accesible;
            public RectZona sala;
        }
        public Bano[] banos;
        [Tooltip("Lo que quede en la calle no le toca")]
        public RectZona campus;

        Renderer[] cuerpo;
        Collider bulto;

        protected override string Nombre => "Intendenta";
        /// Práctica: paso parejo, brazos sueltos y la vista en el piso buscando qué limpiar.
        static readonly Andares Modo = new() { zancada = 1.02f, braceo = 1.1f, codo = 7f, inclina = 4f, barbilla = -7f, hombros = 6f, peso = 0.016f, mira = 24f, inquieta = 1.2f, ademanes = new[] { Ademan.Pelo } };
        protected override Andares Paso => Modo;
        protected override string SituacionPedo => "intendenta-pedo";
        protected override string SituacionManos => "intendenta-manos";
        public bool EnTurno => rutina != null;
        public int Limpiadas { get; private set; }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        public static void Olvidar() => ultimoTurno = ultimaApertura = -1;

        /// ¿Le toca abrir? Entre semana, desde las 7:50.
        public static bool TocaAbrir(float hora, bool finDeSemana) => !finDeSemana && hora >= CuartoDeMaquinas.Apertura && hora < CuartoDeMaquinas.AperturaHasta;

        protected override void Awake()
        {
            I = this;
            base.Awake();
            testigo.AlDetectar = AlDetectar;
            cuerpo = GetComponentsInChildren<Renderer>(true);
            bulto = GetComponent<Collider>();
            Mostrar(false);
        }

        void Mostrar(bool si)
        {
            foreach (var r in cuerpo) r.enabled = si;
            bulto.enabled = si;
            testigo.enabled = si;
        }

        protected override void Update()
        {
            base.Update();
            if (rutina != null || CicloDiaNoche.I == null) return;
            var reloj = CicloDiaNoche.I.Reloj;
            if (CuartoDeMaquinas.ConHorario && TocaAbrir(reloj.Hora, reloj.FinDeSemana) && ultimaApertura != reloj.Dia) { ultimaApertura = reloj.Dia; rutina = StartCoroutine(Abrir()); return; }
            if (!HorarioLimpieza.EnTurno(reloj.Hora, reloj.FinDeSemana)) return;
            int turno = reloj.Dia * 100 + (int)HorarioLimpieza.Horas.Last(h => h <= reloj.Hora);
            if (turno == ultimoTurno) return;
            ultimoTurno = turno;
            rutina = StartCoroutine(Limpiar());
        }

        /// Sube uno por uno los botones que falten, deja todo listo y se regresa. La bomba se apaga sola cuando termina.
        IEnumerator Abrir()
        {
            Abriendo = true;
            Debug.Log($"[NBP] Intendenta: va a abrir · {CicloDiaNoche.I.Reloj.Texto}");
            transform.position = new Vector3(casa.position.x, 0, casa.position.z);
            Mostrar(true);
            yield return Caminar(new[] { salida.position }, velocidadCaminar);
            yield return IrPorElPatio(maquinasAfuera.position);
            yield return Caminar(new[] { maquinasDentro.position, tablero.position }, velocidadCaminar);
            yield return Encarar(tablero.position + Vector3.right * 2f);
            operando = true;
            yield return new WaitForSeconds(0.6f);
            int subio = 0;
            foreach (var c in Energia.PorPrender)
            {
                Energia.Poner(c, true);
                AudioSource.PlayClipAtPoint(Sonidos.Interruptor(), tablero.position + Vector3.up * 1.4f, 0.9f);
                subio++;
                yield return new WaitForSeconds(0.45f);
            }
            CuartoDeMaquinas.I.DejarListo();
            bool bombea = Energia.Hay(Energia.Bomba);
            yield return new WaitForSeconds(0.8f);
            operando = false;
            Decir("intendenta-abre");
            Debug.Log($"[NBP] Intendenta: abrió · subió {subio} botones · bomba {bombea} · {CicloDiaNoche.I.Reloj.Texto}");
            // se asegura: espera a que se llenen, pero no se queda toda la mañana
            for (float t = 0; t < 90f && Energia.Hay(Energia.Bomba); t += Time.deltaTime) yield return null;
            Aperturas++;
            Abriendo = false;
            yield return Caminar(new[] { maquinasDentro.position, maquinasAfuera.position }, velocidadCaminar, cerrarAlFinal: true);
            yield return IrPorElPatio(salida.position);
            yield return Caminar(new[] { salida.position, casa.position }, velocidadCaminar, cerrarAlFinal: true);
            Mostrar(false);
            rutina = null;
        }

        IEnumerator Limpiar()
        {
            Debug.Log($"[NBP] Intendenta: empieza su turno · {CicloDiaNoche.I.Reloj.Texto}");
            transform.position = new Vector3(casa.position.x, 0, casa.position.z);
            Mostrar(true);
            yield return Caminar(new[] { salida.position }, velocidadCaminar);
            foreach (var b in banos)
            {
                yield return IrPorElPatio(b.afuera.position);
                yield return Caminar(new[] { b.dentro.position }, velocidadCaminar);
                yield return MirarAlrededor(1.6f);
                // de una en una: mientras limpia, la maestra puede ensuciar más
                for (int k = 0; k < 20; k++)
                {
                    var e = Evidencias.ALaVista(Zona).Where(x => EsDeEsteBano(b, x.Punto))
                        .OrderBy(x => Vector3.Distance(x.Punto, transform.position)).FirstOrDefault();
                    if (e == null) break;
                    yield return Atender(b, e);
                }
                foreach (var r in FindObjectsByType<RolloPapel>())
                    if (r.zona == Zona && r.Metros < RegistroRollo.Lleno * 0.3f && r.Fuera < 0.01f && EsDeEsteBano(b, r.transform.position)) r.Reponer();
                yield return Caminar(new[] { b.centro.position, b.dentro.position, b.afuera.position }, velocidadCaminar);
            }
            // el resto del kinder: lo que nadie encontró (o sí, pero sigue ahí)
            for (int k = 0; k < 25; k++)
            {
                var e = Evidencias.TodasALaVista.Where(x => x.Zona != Zona && !inalcanzables.Contains(x) && campus.Contiene(new Vector2(x.Punto.x, x.Punto.z)))
                    .OrderBy(x => Vector3.Distance(x.Punto, transform.position)).FirstOrDefault();
                if (e == null) break;
                System.Collections.Generic.List<Vector3> camino = null;
                var punto = e.Punto;
                yield return Rutas.BuscarPorPartes(transform.position, punto, Rutas.HayLugar, c => camino = c);
                while (camino.Count > 1 && Plano(camino[^2], punto) < 0.8f) camino.RemoveAt(camino.Count - 1);
                yield return Caminar(camino, velocidadPrisa);
                if (!Sigue(e)) continue;                                      // se la ganaron en el camino
                if (Plano(transform.position, e.Punto) > 2f) { inalcanzables.Add(e); continue; }
                yield return AscoYLimpiar(e);
            }
            inalcanzables.Clear();
            yield return IrPorElPatio(salida.position);
            yield return Caminar(new[] { salida.position, casa.position }, velocidadCaminar, cerrarAlFinal: true);
            Mostrar(false);
            Debug.Log($"[NBP] Intendenta: termina su turno · limpió {Limpiadas} · {CicloDiaNoche.I.Reloj.Texto}");
            rutina = null;
        }

        Vector3 ultimoTrapazo;
        int trapazos;
        const int Trapazos = 12;
        /// Si le ensuciaron el trapeador, va dejando el rastro por donde pasa hasta que se da cuenta.
        protected override void AlCaminar()
        {
            if (Abriendo || !Trampas.TrapeadorSucio || Plano(transform.position, ultimoTrapazo) < 1.2f) return;
            Vector3 desde = ultimoTrapazo, hasta = transform.position;
            ultimoTrapazo = hasta;
            // por el pasillo y el patio: en los baños andan los niños
            if (GestorZonas.I.SalaEn(transform.position)?.id is { } sala && (sala == "intendencia" || sala.StartsWith("banos_")) || Nino.Cerca(transform.position, 4f)) return;
            if (Plano(desde, hasta) > 2.4f) return;                          // apenas empieza: todavía no hay de dónde venir
            // de lado a lado, como se trapea: una sola pasada ancha que sigue donde acabó la anterior
            var lado = Vector3.Cross(Vector3.up, (hasta - desde).normalized) * 0.30f;
            Mancha m = null;
            for (int i = 0; i <= 14; i++)
            {
                float u = i / 14f;
                if (!Mancha.Superficie(new Ray(Vector3.Lerp(desde, hasta, u) + lado * Mathf.Sin(u * Mathf.PI * 2f) + Vector3.up * 0.6f, Vector3.down), 1.5f, out var h)) continue;
                if (m == null) m = Mancha.Empezar(EstadoPapel.Popo, Cuerpo.I.materiales, h, 0.24f); else m.Extender(h);
            }
            if (m != null) m.Terminar();
            if (++trapazos < Trapazos) return;
            trapazos = 0;
            Trampas.I.RepartioTrapeador(this, transform.position);
        }

        readonly System.Collections.Generic.HashSet<IEvidencia> inalcanzables = new();
        static float Plano(Vector3 a, Vector3 b) => Vector2.Distance(new Vector2(a.x, a.z), new Vector2(b.x, b.z));

        IEnumerator IrPorElPatio(Vector3 meta) => IrPorElPatio(meta, velocidadPrisa);

        static bool EsDeEsteBano(Bano b, Vector3 p) => b.sala.Contiene(new Vector2(p.x, p.z));

        /// El cubículo accesible: su puerta da al espacio libre junto a la taza, no enfrente de ella.
        static bool EnElAccesible(Bano b, Vector3 p) => p.x > b.accesible.position.x - 0.52f && p.z > b.accesible.position.z - 0.78f;

        IEnumerator Atender(Bano b, IEvidencia e)
        {
            // por el pasillo del baño hasta quedar enfrente, y luego se acerca (si está en un cubículo, abre su puerta)
            float x = Mathf.Clamp(e.Punto.x, b.sala.min.x + 0.45f, b.sala.max.x - 0.6f);      // lo de las paredes, desde adentro
            bool accesible = EnElAccesible(b, e.Punto);
            if (accesible) x = b.accesible.position.x;
            var frente = new Vector3(x, 0, b.centro.position.z);
            float lado = Mathf.Sign(e.Punto.z - frente.z);
            var cerca = accesible ? new Vector3(x, 0, Mathf.Clamp(e.Punto.z, b.accesible.position.z - 0.35f, b.accesible.position.z + 0.35f)) : new Vector3(x, 0, e.Punto.z - lado * 0.75f);
            bool adentro = accesible || (lado > 0 && e.Punto.z - frente.z > 1.1f);          // detrás de la puerta de un cubículo
            yield return Caminar(new[] { frente }, velocidadCaminar);
            if (adentro) yield return Caminar(new[] { cerca }, velocidadCaminar);
            if (!Sigue(e)) yield break;                                      // la maestra se le adelantó

            yield return AscoYLimpiar(e, adentro ? null : cerca);
            yield return Caminar(new[] { frente }, velocidadCaminar);
        }

        IEnumerator AscoYLimpiar(IEvidencia e, Vector3? cerca = null)
        {
            if (!Sigue(e)) yield break;
            yield return PonerCaraDeAsco(e.Punto, Frase(e), 2.8f, e.Sucio ? 1f : 0.55f);
            if (!Sigue(e)) { asco = 0f; yield break; }
            asco = e.Sucio ? 0.45f : 0f;                                     // lo limpia con la cara todavía torcida
            if (cerca != null && Vector3.Distance(cerca.Value, transform.position) > 0.3f) yield return Caminar(new[] { cerca.Value }, velocidadCaminar);
            if (!Sigue(e)) { asco = 0f; yield break; }
            yield return Encarar(e.Punto);
            if (!Sigue(e)) { asco = 0f; yield break; }
            Decir(e.Sucio ? "intendenta-ni-modo" : "intendenta-rutina");
            agachada = Mathf.InverseLerp(1.3f, 0.5f, e.Punto.y);             // en la pared talla de pie
            yield return new WaitForSeconds(e.Sucio ? 3f : 2f);
            if (!Sigue(e)) { agachada = asco = 0f; yield break; }      // se la ganaron
            e.Limpiar();
            Limpiadas++;
            Debug.Log($"[NBP] Intendenta limpió ({Limpiadas})");
            agachada = asco = 0f;
            yield return new WaitForSeconds(0.6f);
        }

        /// ¿Sigue ahí? Si alguien la limpió mientras ella iba, ya no existe, y preguntarle su lugar la dejaba congelada toda la partida.
        static bool Sigue(IEvidencia e) => !(e is Object o && o == null) && e.ALaVista;

        static string Frase(IEvidencia e) => e is Inodoro ? "intendenta-tapada" : e is Mancha ? "intendenta-embarrada" : e.Sucio ? "intendenta-sucio" : "intendenta-papel";

        /// Si te ve tirándolo mientras limpia, te toca recogerlo a ti.
        void AlDetectar(Deteccion d, EventoTravesura e)
        {
            if (d != Deteccion.Visto || !EnTurno || e.tipo is not (TipoTravesura.Papel or TipoTravesura.Necesidad)) return;
            Voltear(e.posicion);
            Decir(e.sucio ? "intendenta-vio-sucio" : "intendenta-vio");
            if (e.tipo == TipoTravesura.Papel) { Evidencias.Imponer(GestorZonas.I.ZonaEn(e.posicion)); return; }
            var suyo = Evidencias.TodasALaVista.Where(x => x.Queja != null).OrderBy(x => Plano(x.Punto, e.posicion)).FirstOrDefault();
            if (suyo == null || Vigilancia.I.Descubierta(suyo)) return;
            Vigilancia.I.Marcar(suyo);
            Quejas.Levantar(suyo.Queja.Value, GestorZonas.I.SalaEn(suyo.Punto)?.nombre ?? "el patio", suyo.Zona);
        }
    }
}
