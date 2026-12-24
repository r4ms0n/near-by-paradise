using System.Collections;
using System.Linq;
using UnityEngine;

namespace Nbp
{
    /// <summary>
    /// Ivette, la cuidadora de la biblioteca (nombre real, usado con su consentimiento). Atiende el mostrador, sigue a la maestra con la mirada
    /// y solo va al baño si sospecha: si oye una travesura ahí, o si la maestra tardó mucho y dejó algo. Si encuentra una cochinada
    /// lo dice con asco, pero no la limpia: le toca a la maestra. Solo hay consecuencia si se da cuenta.
    /// </summary>
    public class Ivette : Personaje
    {
        const string Zona = "biblioteca";
        public static Ivette I { get; private set; }

        [Tooltip("Del mostrador al baño, en orden")]
        public Transform[] ruta;

        int vecesQueLaVio;                      // cuántas veces vio que la maestra le aventó algo
        bool saludo;
        float adentro, irA = -1f;               // cuánto lleva la maestra en el baño y cuándo se levanta a ver
        readonly System.Random azar = new System.Random(System.Environment.TickCount + 7);

        public const float Entra = 7.5f, Sale = 16f;
        public static bool LeToca(float hora, bool finDeSemana) => !finDeSemana && hora >= Entra && hora < Sale;
        Renderer[] cuerpo;
        Collider bulto;
        Vector3 lugar;
        bool presente = true;
        public bool Presente => presente;

        protected override string Nombre => "Ivette";
        /// Es biblioteca: camina quedito, con pasos cortos.
        static readonly Andares Modo = new() { zancada = 0.90f, braceo = 0.60f, codo = 6f, inclina = 2f, hombros = 3.5f, levanta = 0.95f, mira = 16f };
        protected override Andares Paso => Modo;
        protected override string SituacionPedo => "ivette-pedo";
        protected override string SituacionManos => "ivette-manos";
        protected override float BrazoOcupado => !Ocupada && Time.time % 24f < 7f ? 24f : 0f;      // apunta algo un ratito y suelta la pluma
        public int Golpes { get; private set; }
        Vector3 Bano => ruta[ruta.Length - 1].position;

        protected override void Awake()
        {
            I = this;
            base.Awake();
            testigo.AlDetectar = AlDetectar;
            cuerpo = GetComponentsInChildren<Renderer>(true);
            bulto = GetComponent<Collider>();
            lugar = transform.position;
            if (CicloDiaNoche.I != null && CicloDiaNoche.I.Reloj is { } r && !LeToca(r.Hora, r.FinDeSemana)) Estar(false);      // de noche la biblioteca se carga sola
        }

        void Estar(bool si)
        {
            presente = si;
            foreach (var r in cuerpo) r.enabled = si;
            bulto.enabled = testigo.enabled = si;
            if (!si) return;
            transform.SetPositionAndRotation(lugar, Quaternion.LookRotation(Vector3.forward));
            saludo = false;
        }

        /// A las 16:00 apaga su lámpara, se despide y sale por la puerta. Si nadie la ve, nada más ya no está.
        IEnumerator IrseASuCasa()
        {
            if (jugador != null && Vector3.Distance(jugador.position, transform.position) < 16f && SePuedeVer(transform.position, 16f))
            {
                Decir("ivette-despide");
                yield return Encarar(jugador.position);
                yield return new WaitForSeconds(2.2f);
                yield return Caminar(Rutas.Buscar(transform.position, new Vector3(-20f, 0f, 3.6f), Rutas.HayLugar).Append(new Vector3(-20f, 0f, 3.2f)).Append(new Vector3(-20f, 0f, 0.2f)).ToArray(), 1.3f, cerrarAlFinal: true);
            }
            Estar(false);
            Terminar();
        }

        /// Va a revisar el baño sin motivo (solo para las pruebas automáticas).
        public void IniciarRonda()
        {
            if (!Ocupada) rutina = StartCoroutine(Ronda());
        }

        protected override void Update()
        {
            base.Update();
            var reloj = CicloDiaNoche.I.Reloj;
            bool toca = LeToca(reloj.Hora, reloj.FinDeSemana);
            if (toca && !presente) Estar(true);
            else if (!toca && presente && !Ocupada) { rutina = StartCoroutine(IrseASuCasa()); return; }
            if (!presente) return;
            if (!saludo && !Ocupada && jugador != null && Vector3.Distance(jugador.position, transform.position) < 7.5f) { saludo = true; Decir("ivette-saludo"); }
            VigilarTardanza();
        }

        /// Si la maestra se tardó en el baño y dejó algo tirado, a los pocos segundos de salir va a ver.
        void VigilarTardanza()
        {
            if (jugador == null) return;
            var d = jugador.position - Bano;
            if (new Vector2(d.x, d.z).magnitude < 1.7f) { adentro += Time.deltaTime; irA = -1f; return; }
            if (adentro > 0)
            {
                if (Sospecha.PorTardanza(adentro, CochinadasEnElBano().Any())) irA = Time.time + 3f + (float)azar.NextDouble() * 5f;
                adentro = 0;
            }
            if (irA < 0 || Time.time < irA || Ocupada) return;
            irA = -1f;
            Decir("ivette-tardanza");
            rutina = StartCoroutine(Investigar(yaLaVio: true));
        }

        System.Collections.Generic.IEnumerable<IEvidencia> CochinadasEnElBano() =>
            Evidencias.ALaVista(Zona).Where(e => Sospecha.AlOir(e.Punto, Bano, transform.position) == RespuestaRuido.IrAlBano);

        // ------------------------------------------------------------ comportamiento

        void AlDetectar(Deteccion d, EventoTravesura e)
        {
            var respuesta = Sospecha.AlOir(e.posicion, Bano, transform.position);
            if (d == Deteccion.Visto)
            {
                if (e.tipo is TipoTravesura.Papel or TipoTravesura.Necesidad)
                {
                    if (!Ocupada && respuesta != RespuestaRuido.Ignorar) rutina = StartCoroutine(VerCochinada(e));
                    return;
                }
                if (e.tipo != TipoTravesura.Agua) { Voltear(e.posicion); Decir("ivette-sala"); return; }
                if (Consecuencias.Clave != Consecuencias.Charco) Atrapar("ivette-agua-vio");   // regaña una vez, no a cada rato
                if (!Ocupada) rutina = StartCoroutine(Investigar(yaLaVio: true));
            }
            else if (!Ocupada)
            {
                switch (respuesta)
                {
                    case RespuestaRuido.IrAlBano: rutina = StartCoroutine(Investigar(yaLaVio: false)); break;
                    case RespuestaRuido.Voltear: Voltear(e.posicion); Decir("ivette-sala"); break;
                }
            }
        }

        /// Lo vio desde el mostrador: camina hasta donde está la cochinada, y es ahí donde hace la cara y lo dice.
        IEnumerator VerCochinada(EventoTravesura e)
        {
            Decir("ivette-extrana");
            yield return Encarar(e.posicion);
            // rodea mesas y estantes, y se para a un paso
            var camino = Rutas.Buscar(transform.position, e.posicion, Rutas.HayLugar);
            while (camino.Count > 0 && Plano(camino[^1], e.posicion) < 0.7f)
            {
                var previo = camino.Count > 1 ? camino[^2] : transform.position;
                if (Plano(previo, e.posicion) < 0.7f) { camino.RemoveAt(camino.Count - 1); continue; }
                camino[^1] = e.posicion + (previo - e.posicion).normalized * 0.8f;
                break;
            }
            yield return Caminar(camino, velocidadPrisa);
            yield return PonerCaraDeAsco(e.posicion, e.nombre != null && e.nombre.StartsWith("embarrada") ? "ivette-embarrada" : e.nombre == "inodoro tapado" ? "ivette-tapada" : e.sucio ? "ivette-sucio" : "ivette-papel", 3f, e.sucio ? 1f : 0.45f);
            var suyo = Evidencias.ALaVista(Zona).Where(x => x.Queja != null && Plano(x.Punto, e.posicion) < 0.9f).FirstOrDefault();
            if (suyo != null) Quejarse(suyo, laVio: true);
            else if (Evidencias.Imponer(Zona)) Decir("ivette-recoja");
            yield return new WaitForSeconds(2.5f);
            yield return Caminar(Rutas.Buscar(transform.position, ruta[0].position, Rutas.HayLugar).Append(ruta[0].position).ToArray(), velocidadCaminar, cerrarAlFinal: true);
            transform.rotation = Quaternion.LookRotation(Vector3.forward);
            Terminar();
        }

        /// Eso ya no se arregla con un regaño: lo reporta en dirección (una vez por cada cochinada).
        void Quejarse(IEvidencia e, bool laVio = false)
        {
            if (Vigilancia.I == null || Vigilancia.I.Descubierta(e)) return;
            Vigilancia.I.Marcar(e);
            if (!laVio && !Vigilancia.LaAcusan(e.Anonima && !ManosSucias.Hay, e.VistaEnElActo, 0, 1f)) { Hud.I?.Aviso("Ivette lo encontró… pero no sabe de quién es."); return; }
            Decir("ivette-queja");
            Quejas.Levantar(e.Queja.Value, "la biblioteca", Zona);
        }

        static float Plano(Vector3 a, Vector3 b) => Vector2.Distance(new Vector2(a.x, a.z), new Vector2(b.x, b.z));

        /// El papel le cayó encima: ahí mismo.
        IEnumerator PapelEncima(bool sucio)
        {
            yield return PonerCaraDeAsco(jugador.position, sucio ? "ivette-encima-sucio" : "ivette-encima", 2.6f, sucio ? 1f : 0.45f);
            transform.rotation = Quaternion.LookRotation(Vector3.forward);
            Terminar();
        }

        // ------------------------------------------------------------ pelotazos

        void OnCollisionEnter(Collision c)
        {
            var objeto = c.rigidbody != null ? c.rigidbody.GetComponent<Agarrable>() : null;
            if (objeto == null || !objeto.RecienLanzado) return;
            var papel = objeto.GetComponent<PedazoPapel>();
            if (papel != null)                  // el papel no duele, pero da asco
            {
                objeto.LanzadoEn = -99f;
                if (!Ocupada) rutina = StartCoroutine(PapelEncima(papel.Sucio || papel.Registro.mojado));
                return;
            }
            if (!Pelotazo.Cuenta(c.relativeVelocity.magnitude, objeto.RecienLanzado)) return;
            objeto.LanzadoEn = -99f;            // cada lanzamiento cuenta una vez, aunque rebote
            Golpes++;
            golpeHasta = Time.time + 0.7f;
            bool vio = jugador != null && EnSuVista(jugador.position + Vector3.up * 1.4f);
            if (vio) vecesQueLaVio++;
            var reaccion = Pelotazo.Reaccion(vio, vecesQueLaVio);
            Debug.Log($"[NBP] pelotazo {Golpes} con {objeto.nombre} a {c.relativeVelocity.magnitude:F1} m/s · la vio {(vio ? "sí" : "no")} · {reaccion}");
            switch (reaccion)
            {
                case ReaccionGolpe.Pregunta:
                    Decir("ivette-quien");
                    if (jugador != null) Voltear(jugador.position);
                    break;
                case ReaccionGolpe.Advierte:
                    Decir("ivette-cuidado");
                    break;
                case ReaccionGolpe.Castiga:
                    Decir("ivette-disculpa");
                    Consecuencias.Imponer("Pídele una disculpa a Ivette", Consecuencias.Disculpa);
                    break;
            }
        }

        public void Perdonar()
        {
            vecesQueLaVio = 0;
            Decir("ivette-perdon");
        }

        // ------------------------------------------------------------ ir al baño

        IEnumerator Ronda()
        {
            yield return Ir();
            yield return MirarAlrededor(2.5f);
            yield return Volver();
            Terminar();
        }

        /// Va al baño, cierra la llave y revisa. yaLaVio = ya habló desde el mostrador: no pregunta por el ruido.
        IEnumerator Investigar(bool yaLaVio)
        {
            if (!yaLaVio) Decir("ivette-ruido");
            yield return new WaitForSeconds(yaLaVio ? 2.5f : 1.2f);
            yield return Ir(velocidadPrisa);
            yield return MirarAlrededor(1.2f);

            var grifo = Grifo.I;
            bool agua = grifo.Abierto || grifo.Charco.Existe;
            var cochinadas = CochinadasEnElBano().OrderByDescending(e => e.Sucio).ToArray();
            bool maestraAhi = jugador != null && Vector3.Distance(jugador.position, transform.position) < 4.5f && testigo.Ve(jugador.position + Vector3.up * 1.2f);
            if (agua && Consecuencias.Pendiente == null)
            {
                if (maestraAhi) Atrapar("ivette-agua-ahi");
                else if (grifo.Charco.Existe && Huellas.I != null && Huellas.I.Recientes && azar.NextDouble() < 0.5)
                    Atrapar("ivette-agua-huellas");
                else Decir("ivette-agua-nadie");
            }
            if (grifo.Abierto) { yield return new WaitForSeconds(1f); grifo.Cerrar(); }

            if (cochinadas.Length > 0)
            {
                var peor = cochinadas[0];
                yield return PonerCaraDeAsco(peor.Punto, Asqueroso(peor), 3.2f, peor.Sucio ? 1f : 0.45f);
                // ella no lo recoge: la última que entró fue la maestra
                if (peor.Queja != null) Quejarse(peor);
                else if (Evidencias.Imponer(Zona)) Decir("ivette-recoja");
            }
            else if (!agua) Decir("ivette-nada");
            yield return new WaitForSeconds(2f);
            yield return Volver();
            Terminar();
        }

        static string Asqueroso(IEvidencia e) => e is Inodoro ? "ivette-tapada" : e is Mancha ? "ivette-embarrada" : e.Sucio ? "ivette-sucio" : "ivette-papel";

        void Atrapar(string situacion)
        {
            Decir(situacion);
            Consecuencias.Imponer("Limpia el charco del baño (Ivette te vio)", Consecuencias.Charco);
            if (Grifo.I != null && Grifo.I.Abierto && Vector3.Distance(transform.position, Grifo.I.transform.position) < 5f) Grifo.I.Cerrar();
        }

        protected override void AlCaminar()
        {
            // si ve una travesura en curso, la descubre
            if (Consecuencias.Clave != Consecuencias.Charco && GestorTravesuras.I.Revisar(testigo, out _) == Deteccion.Visto)
                Atrapar("ivette-agua-vio");
        }

        IEnumerator Ir(float velocidad = 0) => Caminar(ruta.Skip(1).Select(p => p.position).ToArray(), velocidad > 0 ? velocidad : velocidadCaminar);

        IEnumerator Volver()
        {
            yield return Caminar(ruta.Reverse().Skip(1).Select(p => p.position).ToArray(), velocidadCaminar, cerrarAlFinal: true);
            transform.rotation = Quaternion.LookRotation(Vector3.forward);     // de regreso en el mostrador, mira hacia la entrada
        }

        void Terminar() => rutina = null;
    }
}
