using UnityEngine;

namespace Nbp
{
    /// <summary>
    /// Timbre del receso. Suena solo según el horario (entrada, receso y salida). Tocarlo fuera de horario
    /// es travesura: se reporta y los testigos tiran su dado, como con el grifo.
    /// </summary>
    public class Timbre : Interactuable
    {
        public static Timbre I { get; private set; }

        public int Sonadas { get; private set; }
        public int FueraDeHorario { get; private set; }
        public bool Sonando => Time.time < sonandoHasta;

        AudioSource sonido;
        Quaternion inicial;
        float sonandoHasta;

        void Awake()
        {
            I = this;
            inicial = transform.localRotation;
            sonido = gameObject.AddComponent<AudioSource>();
            sonido.spatialBlend = 0.65f;          // se oye en todo el kinder, más fuerte cerca
            sonido.rolloffMode = AudioRolloffMode.Linear;
            sonido.minDistance = 4f;
            sonido.maxDistance = 90f;
            sonido.playOnAwake = false;
        }

        public override bool Disponible => !Sonando;
        public override string Accion => "Tocar el timbre";

        public override void Usar(Manos manos)
        {
            var reloj = CicloDiaNoche.I != null ? CicloDiaNoche.I.Reloj : null;
            bool enHorario = reloj != null && HorarioEscolar.EsHoraDeTimbre(reloj.Hora, reloj.FinDeSemana);
            Sonar();
            if (enHorario) return;
            FueraDeHorario++;
            Hud.I?.Aviso("¡Riiing! Tocaste el timbre fuera de horario.");
            GestorTravesuras.I?.Reportar(new EventoTravesura
            {
                nombre = "timbre fuera de horario", posicion = transform.position, ruido = 1f, visibilidad = 0.8f,
            });
        }

        public void Sonar(bool automatico = false)
        {
            Sonadas++;
            sonandoHasta = Time.time + 2.6f;
            sonido.PlayOneShot(Sonidos.Timbre(), 0.9f);
            Debug.Log($"[NBP] timbre: {(automatico ? "horario" : "tocado")} · {(CicloDiaNoche.I != null ? CicloDiaNoche.I.Reloj.Texto : "")}");
        }

        void Update()
        {
            if (!Sonando) { transform.localRotation = inicial; return; }
            transform.localRotation = inicial * Quaternion.Euler(0, 0, Mathf.Sin(Time.time * 140f) * 2.5f);
        }
    }
}
