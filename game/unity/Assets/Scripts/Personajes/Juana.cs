using UnityEngine;

namespace Nbp
{
    /// <summary>
    /// Juana atiende la cafetería de 7:30 a 16:00, de lunes a viernes. Saluda, cobra y opina de lo que uno come. Con las manos sucias no
    /// le vende a nadie. Fuera de su horario, la cafetería es de autoservicio.
    /// </summary>
    public class Juana : Personaje
    {
        public static Juana I { get; private set; }
        public const float Entra = 7.5f, Sale = 16f;

        Renderer[] cuerpo;
        Collider bulto;
        bool saludo, presente = true;
        float cobrando;

        protected override string Nombre => "Juana";
        /// Atrás de la barra se queda viendo a los clientes: nada más la arcada.
        protected override bool SePuedeVoltear => false;
        static readonly Andares Modo = new() { inquieta = 1.3f, peso = 0.018f, ademanes = new Ademan[0] };
        protected override Andares Paso => Modo;
        protected override string SituacionPedo => "juana-pedo";
        protected override string SituacionManos => "juana-manos";
        /// Estira la mano al cobrar.
        protected override float BrazoOcupado => Time.time < cobrando ? 38f : 0f;
        public bool Presente => presente;
        public int Ventas { get; private set; }

        public static bool LeToca(float hora, bool finDeSemana) => !finDeSemana && hora >= Entra && hora < Sale;

        protected override void Awake()
        {
            I = this;
            base.Awake();
            testigo.AlDetectar = (d, e) => { if (d == Deteccion.Visto && e.tipo == TipoTravesura.Necesidad) Acusar(e.posicion, "juana-vio"); };
            cuerpo = GetComponentsInChildren<Renderer>(true);
            bulto = GetComponent<Collider>();
        }

        protected override void Update()
        {
            base.Update();
            var reloj = CicloDiaNoche.I.Reloj;
            bool toca = LeToca(reloj.Hora, reloj.FinDeSemana);
            if (toca != presente)
            {
                presente = toca;
                foreach (var r in cuerpo) r.enabled = toca;
                bulto.enabled = testigo.enabled = toca;
            }
            if (!presente || jugador == null) return;
            float d = Vector3.Distance(jugador.position, transform.position);
            if (d > 7f) saludo = false;
            else if (d < 4f && !saludo && GestorZonas.I.SalaActual?.id == "comedor") { saludo = true; Decir("juana-saludo"); }
        }

        /// ¿Le vende? Con esas manos, no.
        public bool Atiende()
        {
            if (!presente || !ManosSucias.Hay) return true;
            Voltear(jugador.position, 3f);
            Decir("juana-manos");
            return false;
        }

        public void Vendio(Platillo p, bool enAyunas)
        {
            if (!presente) return;
            Ventas++;
            cobrando = Time.time + 1.2f;
            Decir(enAyunas ? "juana-ayunas" : p.chatarra ? "juana-chatarra" : "juana-venta");
        }
    }
}
