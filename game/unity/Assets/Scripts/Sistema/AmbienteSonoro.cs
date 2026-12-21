using UnityEngine;

namespace Nbp
{
    public enum Ambiente { Silencio, PatioDia, PatioRecreo, PatioNoche, Bano, Alberca, AlbercaClase, Salon, SalonClase, Oficina }

    /// <summary>Qué ambiente suena según la zona y la hora (sin depender de la escena, para probarlo).</summary>
    public static class MezclaAmbiente
    {
        /// <param name="zona">Zona del edificio (biblioteca, banos, salones, alberca, administracion) o null al aire libre.</param>
        public static Ambiente Elegir(string zona, Periodo periodo, bool deNoche)
        {
            switch (zona)
            {
                case null or "":
                    if (deNoche) return Ambiente.PatioNoche;
                    return periodo is Periodo.Receso or Periodo.Entrada or Periodo.Salida ? Ambiente.PatioRecreo : Ambiente.PatioDia;
                case "banos": return Ambiente.Bano;
                case "alberca": return periodo == Periodo.Natacion ? Ambiente.AlbercaClase : Ambiente.Alberca;
                case "salones": return periodo == Periodo.Clases ? Ambiente.SalonClase : Ambiente.Salon;
                case "administracion": return Ambiente.Oficina;
                default: return Ambiente.Silencio;   // la biblioteca
            }
        }

        /// Volumen de cada ambiente (los de interior más bajitos).
        public static float Volumen(Ambiente a) => a switch
        {
            Ambiente.PatioDia => 0.45f,
            Ambiente.PatioRecreo => 0.5f,
            Ambiente.PatioNoche => 0.35f,
            Ambiente.Bano => 0.4f,
            Ambiente.Alberca => 0.4f,
            Ambiente.AlbercaClase => 0.5f,
            Ambiente.SalonClase => 0.35f,
            _ => 0.25f,
        };
    }

    /// <summary>
    /// Sonido ambiental por zona y por hora: pájaros en el patio, niños en el recreo, grillos de noche,
    /// goteo en los baños, eco y chapoteo en la alberca, silencio en la biblioteca. Cambia con un fundido.
    /// </summary>
    public class AmbienteSonoro : MonoBehaviour
    {
        public static AmbienteSonoro I { get; private set; }

        public float segundosFundido = 1.5f;
        public Ambiente Actual { get; private set; } = (Ambiente)(-1);

        AudioSource a, b;
        float revisar;

        void Awake()
        {
            I = this;
            a = Fuente();
            b = Fuente();
        }

        AudioSource Fuente()
        {
            var s = gameObject.AddComponent<AudioSource>();
            s.loop = true;
            s.playOnAwake = false;
            s.spatialBlend = 0f;
            s.volume = 0f;
            return s;
        }

        void Update()
        {
            revisar -= Time.deltaTime;
            if (revisar <= 0)
            {
                revisar = 0.5f;
                var reloj = CicloDiaNoche.I != null ? CicloDiaNoche.I.Reloj : null;
                var periodo = reloj?.Periodo ?? Periodo.Clases;
                bool noche = reloj != null && Sol.EsDeNoche(reloj.Hora);
                var nuevo = MezclaAmbiente.Elegir(GestorZonas.I != null ? GestorZonas.I.ZonaActual : null, periodo, noche);
                if (nuevo != Actual) Cambiar(nuevo);
            }
            // fundido: «a» sube hasta su volumen, «b» (el anterior) baja hasta apagarse
            float paso = Time.deltaTime / Mathf.Max(0.05f, segundosFundido);
            a.volume = Mathf.MoveTowards(a.volume, MezclaAmbiente.Volumen(Actual), paso);
            b.volume = Mathf.MoveTowards(b.volume, 0f, paso);
            if (b.isPlaying && b.volume <= 0f) b.Stop();
        }

        void Cambiar(Ambiente nuevo)
        {
            Actual = nuevo;
            (a, b) = (b, a);
            a.clip = Sonidos.Ambiente(nuevo);
            a.time = Random.Range(0f, a.clip.length * 0.9f);
            a.Play();
            Debug.Log($"[NBP] ambiente: {nuevo}");
        }
    }
}
