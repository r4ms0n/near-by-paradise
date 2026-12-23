using UnityEngine;

namespace Nbp
{
    /// <summary>
    /// Doña Teófila, la señora grande de la tienda de enfrente. Abre de 7:00 a 20:00, todos los días menos el domingo. Cobra, no fía, y si ve a
    /// la maestra a la hora de clases le pregunta por sus niños.
    /// </summary>
    public class Teofila : Personaje
    {
        public static Teofila I { get; private set; }
        public const float Abre = 7f, Cierra = 20f;

        Renderer[] cuerpo;
        Collider bulto;
        bool presente = true, saludo;
        float cobrando;

        protected override string Nombre => "Doña Teófila";
        /// Ya grande: encorvada, pasitos cortos y sin prisa.
        static readonly Andares Modo = new() { zancada = 0.6f, braceo = 0.45f, codo = 12f, inclina = 11f, levanta = 0.5f, hombros = 4f, prisa = 0.6f, inquieta = 0.6f, ademanes = new Ademan[0] };
        protected override Andares Paso => Modo;
        protected override string Raiz => "teofila";
        protected override string SituacionPedo => "teofila-pedo";
        protected override string SituacionManos => "teofila-manos";
        protected override float BrazoOcupado => Time.time < cobrando ? 38f : 0f;
        public bool Presente => presente;
        public int Ventas { get; private set; }

        /// dia: 1 = lunes … 7 = domingo.
        public static bool Abierto(float hora, int dia) => (dia - 1) % 7 != 6 && hora >= Abre && hora < Cierra;
        public static bool AbiertoAhora => CicloDiaNoche.I == null || Abierto(CicloDiaNoche.I.Reloj.Hora, CicloDiaNoche.I.Reloj.Dia);

        protected override void Awake()
        {
            I = this;
            base.Awake();
            testigo.AlDetectar = (d, e) => { if (d == Deteccion.Visto && e.tipo == TipoTravesura.Necesidad) Acusar(e.posicion, "teofila-vio"); };
            cuerpo = GetComponentsInChildren<Renderer>(true);
            bulto = GetComponent<Collider>();
        }

        protected override void Update()
        {
            base.Update();
            bool toca = AbiertoAhora;
            if (toca != presente)
            {
                presente = toca;
                foreach (var r in cuerpo) r.enabled = toca;
                bulto.enabled = testigo.enabled = toca;
            }
            if (!presente || jugador == null) return;
            bool adentro = GestorZonas.I.SalaActual?.id == "tienda";
            if (!adentro) { saludo = false; return; }
            if (saludo) return;
            saludo = true;
            Voltear(jugador.position, 4f);
            Decir(CicloDiaNoche.I.Reloj.Periodo == Periodo.Clases && Grupos.MiGrupoEnSuSalon ? "teofila-clase" : "teofila-saludo");
        }

        /// ¿Le vende? Con las manos sucias, no.
        public bool Atiende()
        {
            if (!ManosSucias.Hay) return true;
            Voltear(jugador.position, 3f);
            Decir("teofila-manos");
            return false;
        }

        public void Vendio(string que)
        {
            Ventas++;
            cobrando = Time.time + 1.2f;
            Voltear(jugador.position, 3f);
            Decir("teofila-" + que);
        }

        public void NoFia() { Voltear(jugador.position, 3f); Decir("teofila-fia"); }
    }
}
