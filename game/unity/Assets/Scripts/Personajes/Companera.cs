using System.Collections;
using System.Linq;
using UnityEngine;

namespace Nbp
{
    /// <summary>
    /// Una de las cuatro maestras (personajes inventados) cuando la mueve el juego: da clase, cuida el recreo, lleva a su
    /// grupo y desayuna, según la Agenda. La que escogió quien juega no aparece. Vive en la escena principal; si nadie la ve, no camina: llega.
    /// </summary>
    public class Companera : Personaje
    {
        public static readonly System.Collections.Generic.List<Companera> Todas = new();

        [System.Serializable]
        public class Camino { public string sala; public Transform[] puntos; }

        public int grupo;
        [Tooltip("Cómo se entra a cada lugar: afuera, adentro y dónde se queda (el último)")]
        public Camino[] caminos;

        /// Más lejos que esto no hace falta que camine.
        const float SeNota = 26f;
        Renderer[] cuerpo;
        Collider bulto;
        bool seVe = true, sentada, senala;
        float callada;
        public string En { get; private set; }
        public bool Presente => En != null;
        public bool Desayunando => sentada;
        /// Ya llegó a donde le toca (no va caminando).
        public bool EnSuLugar => rutina == null || quieta;
        bool quieta;
        protected override bool SePuedeVoltear => EnSuLugar && !Cambiada && !Actuando;
        /// Se está cambiando: la que da natación es MaestraNadadora, con su traje.
        bool Cambiada => MaestraNadadora.I != null && grupo == 1 && MaestraNadadora.I.Dando;

        protected override string Nombre => Cuenta.NombreDe(grupo);
        protected override string Raiz => "companera";
        protected override string Voz(string id) => id.Replace("companera", Cuenta.Ids[grupo - 1]);
        protected override string SituacionPedo => "companera-pedo";
        protected override string SituacionManos => "companera-manos";
        protected override bool Sentada => sentada;
        protected override bool SinPose => !seVe;
        /// Cada una camina a su modo: Selene con prisa, Miranda derechita, Yunina firme y mirando todo, Diana sin apuro.
        static readonly Andares[] Modos =
        {
            new() { zancada = 1.06f, braceo = 1.25f, codo = 9f, inclina = 5f, hombros = 6f, prisa = 1.22f, mira = 5f, inquieta = 1.5f, ademanes = new[] { Ademan.Reloj } },
            new() { zancada = 0.92f, braceo = 0.75f, codo = 5f, inclina = -1.5f, barbilla = 4f, hombros = 3.5f, levanta = 1.05f, peso = 0.010f, mira = 3f, inquieta = 0.8f, ademanes = new[] { Ademan.Pelo } },
            new() { zancada = 1.04f, braceo = 0.9f, codo = 6f, inclina = 0f, barbilla = 1f, hombros = 4f, levanta = 1.1f, mira = 32f, inquieta = 0.7f, ademanes = new Ademan[0] },
            new() { zancada = 0.80f, braceo = 0.70f, codo = 5f, inclina = 3f, hombros = 5f, levanta = 0.65f, peso = 0.020f, prisa = 0.86f, mira = 9f, inquieta = 0.6f, ademanes = new Ademan[0] },
        };
        /// Después de desayunar, Diana arrastra los pies.
        static readonly Andares Llena = new() { zancada = 0.66f, braceo = 0.50f, codo = 4f, inclina = -1f, hombros = 6f, levanta = 0.30f, peso = 0.026f, prisa = 0.72f, mira = 9f, inquieta = 0.4f, ademanes = new Ademan[0] };
        protected override Andares Paso => grupo == 4 && CicloDiaNoche.I != null && Reloj.Hora is >= 11.4f and < 13f ? Llena : Modos[Mathf.Clamp(grupo - 1, 0, 3)];
        protected override float BrazoOcupado => sentada ? 40f : senala ? 74f : 0f;

        protected override void Awake()
        {
            Todas.RemoveAll(c => c == null);
            Todas.Add(this);
            base.Awake();
            testigo.AlDetectar = (d, e) => { if (d == Deteccion.Visto && e.tipo == TipoTravesura.Necesidad) Acusar(e.posicion, "companera-vio"); };
            cuerpo = GetComponentsInChildren<Renderer>(true);
            bulto = GetComponent<Collider>();
            Mostrar();
        }

        void OnDestroy() => Todas.Remove(this);

        bool Soy => Cuenta.Elegida && Cuenta.Grupo == grupo;
        static RelojJuego Reloj => CicloDiaNoche.I.Reloj;
        Transform[] Puntos(string sala) => caminos.FirstOrDefault(c => c.sala == sala)?.puntos;
        bool Cerca(Vector3 p) => jugador != null && Vector3.Distance(jugador.position, p) < SeNota;

        protected override void Update()
        {
            base.Update();
            Mostrar();
            if (rutina != null || jugador == null || !Cuenta.Elegida || Cambiada) return;
            string toca = Soy ? null : Agenda.Maestra(grupo, Reloj.Hora, Reloj.FinDeSemana);
            // no se va hasta acabar con lo que le espera ahí
            if (toca != En && !(En != null && !Actuando && Trampas.I != null && Trampas.I.LeFalta(this))) rutina = StartCoroutine(Mudarse(toca));
            else if (En != null) rutina = StartCoroutine(Estar());
        }

        /// Adentro de un edificio que no está cargado, o muy lejos, no hay nada que dibujar.
        void Mostrar()
        {
            bool ver = En != null && !Soy && !Cambiada && SePuedeVer(transform.position, 40f);
            if (ver == seVe) return;
            seVe = ver;
            foreach (var r in cuerpo) r.enabled = ver;
            bulto.enabled = testigo.enabled = ver;
        }

        IEnumerator Mudarse(string sala)
        {
            quieta = false;
            sentada = senala = false;
            var antes = Puntos(En);
            var hacia = Puntos(sala);
            string de = En;
            if (hacia != null && antes != null && sala == "alberca" && !Cerca(transform.position) && Cerca(hacia[0].position))
            {
                // nadie la vio salir de su salón: se le ve entrar por la puerta
                En = sala;
                transform.position = hacia[0].position + Vector3.forward * -1.5f;
                yield return Caminar(hacia.Select(t => t.position).ToArray(), 1.5f, cerrarAlFinal: true);
            }
            else if (hacia != null && antes != null && (Cerca(transform.position) || Cerca(hacia[^1].position)))
            {
                yield return Caminar(antes.Reverse().Skip(1).Select(t => t.position).ToArray(), 1.3f, cerrarAlFinal: true);
                En = sala;
                yield return IrPorElPatio(hacia[0].position, 1.5f);
                yield return Caminar(hacia.Skip(1).Select(t => t.position).ToArray(), 1.3f, cerrarAlFinal: true);
            }
            else if (hacia == null && antes != null && LaVen)
            {
                // se va a su casa: sale por la puerta y camina a la reja. No se esfuma enfrente de quien la está viendo
                yield return Caminar(antes.Reverse().Skip(1).Select(t => t.position).ToArray(), 1.3f, cerrarAlFinal: true);
                yield return IrPorElPatio(Puntos(Agenda.Reja)[0].position, 1.7f);
                En = null;
            }
            else
            {
                En = sala;
                if (hacia != null) transform.position = new Vector3(hacia[^1].position.x, hacia[^1].position.y, hacia[^1].position.z);
            }
            Debug.Log($"[NBP] {Nombre}: de {de ?? "su casa"} a {sala ?? "su casa"} · {Reloj.Texto}");
            rutina = null;
        }

        /// Un ratito de lo que hace en ese lugar.
        IEnumerator Estar()
        {
            quieta = true;
            var p = Puntos(En);
            if (!seVe || p == null) { yield return new WaitForSeconds(1f); rutina = null; yield break; }
            var lugar = p[^1];
            if (Vector2.Distance(new Vector2(transform.position.x, transform.position.z), new Vector2(lugar.position.x, lugar.position.z)) is > 0.6f and < 9f) { yield return IrPorElPatio(lugar.position, 1.3f); }
            if (En.StartsWith("salon_") || En == "audiovisual" || En == "biblioteca")
            {
                // al frente, explicando; de vez en cuando se da una vuelta entre las mesas
                yield return Encarar(lugar.position + lugar.forward * 3f);
                senala = Random.value < 0.6f;
                Platicar("companera-clase");
                yield return new WaitForSeconds(Random.Range(3f, 6f));
                senala = false;
                if (En.StartsWith("salon_") && Random.value < 0.5f)
                {
                    yield return Caminar(new[] { lugar.position + lugar.forward * 2.35f }, 0.9f);
                    yield return MirarAlrededor(2.2f);
                    yield return Caminar(new[] { lugar.position }, 0.9f);
                }
            }
            else if (En == Agenda.Junta)
            {
                yield return Encarar(lugar.position + lugar.forward * 2f);
                senala = Random.value < 0.3f;
                Platicar(Trampas.SueterDe > 0 && Trampas.SueterDe != grupo ? "companera-nariz" : "companera-junta");
                yield return new WaitForSeconds(Random.Range(3f, 5f));
                senala = false;
            }
            else if (En == "comedor")
            {
                yield return Encarar(lugar.position + lugar.forward * 2f);
                sentada = true;
                Platicar("companera-desayuno");
                yield return new WaitForSeconds(5f);
            }
            else
            {
                yield return Encarar(lugar.position + lugar.forward * 3f);
                Platicar(En == "alberca" ? "companera-alberca" : "companera-recreo");
                yield return MirarAlrededor(2.8f);
                yield return new WaitForSeconds(Random.Range(2f, 4f));
            }
            rutina = null;
        }

        void Platicar(string situacion)
        {
            if (Time.time < callada || !SeOye) return;
            callada = Time.time + Random.Range(14f, 26f);
            Decir(situacion);
        }
    }
}
