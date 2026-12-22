using UnityEngine;

namespace Nbp
{
    /// <summary>
    /// La campana del pasillo. Suena sola según el horario (entrada, receso y salida), corto y con un aviso de qué toca.
    /// Solo se puede tocar con el botón que está en dirección (<see cref="BotonTimbre"/>).
    /// </summary>
    public class Timbre : MonoBehaviour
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
            sonido.rolloffMode = AudioRolloffMode.Linear;
            sonido.minDistance = 4f;
            sonido.playOnAwake = false;
        }

        /// Lo tocaron con el botón de dirección. Fuera de horario es travesura y la ve quien esté cerca del botón.
        public void Tocar(Vector3 boton)
        {
            var reloj = CicloDiaNoche.I != null ? CicloDiaNoche.I.Reloj : null;
            bool enHorario = reloj != null && HorarioEscolar.EsHoraDeTimbre(reloj.Hora, reloj.FinDeSemana);
            Sonar();
            if (!Energia.Hay(Energia.Timbre)) { Hud.I?.Aviso("No suena: el timbre no tiene corriente."); return; }
            if (enHorario) return;
            FueraDeHorario++;
            Hud.I?.Aviso("¡Riiing! Tocaste el timbre fuera de horario.");
            GestorTravesuras.I?.Reportar(new EventoTravesura
            {
                nombre = "timbre fuera de horario", posicion = boton, ruido = 1f, visibilidad = 0.8f,
            });
        }

        /// El de cada bloque del día, con el aviso de qué toca.
        public void SonarPorHorario()
        {
            Sonar(automatico: true);
            if (Energia.Hay(Energia.Timbre)) Hud.I?.Aviso(HorarioEscolar.AvisoDeTimbre(CicloDiaNoche.I.Reloj.Hora));
        }

        public void Sonar(bool automatico = false)
        {
            if (!Energia.Hay(Energia.Timbre)) { Debug.Log("[NBP] timbre: sin corriente"); return; }
            Sonadas++;
            float dura = Sonidos.Timbre().length;
            sonandoHasta = Time.time + dura + 0.1f;
            // el del horario es discreto; el de la travesura se oye en todo el kinder
            sonido.spatialBlend = automatico ? 0.85f : 0.65f;
            sonido.maxDistance = automatico ? 45f : 90f;
            sonido.PlayOneShot(Sonidos.Timbre(), automatico ? 0.6f : 0.9f);
            Debug.Log($"[NBP] timbre: {(automatico ? "horario" : "tocado")} · {(CicloDiaNoche.I != null ? CicloDiaNoche.I.Reloj.Texto : "")}");
        }

        void Update()
        {
            if (!Sonando) { transform.localRotation = inicial; return; }
            transform.localRotation = inicial * Quaternion.Euler(0, 0, Mathf.Sin(Time.time * 60f) * 1.2f);
        }
    }
}
