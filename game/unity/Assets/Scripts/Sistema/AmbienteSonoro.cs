using UnityEngine;

namespace Nbp
{
    public enum Ambiente { Silencio, Patio, PatioNoche, Bano, Alberca, Salon, Oficina }

    /// <summary>Qué suena en cada espacio: el lugar en sí (goteo, eco, pájaros) y, encima, la gente que haya (sin escena, para probarlo).</summary>
    public static class MezclaAmbiente
    {
        /// <param name="zona">Zona del edificio (biblioteca, banos, salones, alberca, administracion) o null al aire libre.</param>
        public static Ambiente Elegir(string zona, bool deNoche) => zona switch
        {
            null or "" => deNoche ? Ambiente.PatioNoche : Ambiente.Patio,
            "banos" => Ambiente.Bano,
            "alberca" => Ambiente.Alberca,
            "salones" => Ambiente.Salon,
            "administracion" => Ambiente.Oficina,
            _ => Ambiente.Silencio,                 // la biblioteca
        };

        public static float Volumen(Ambiente a) => a switch
        {
            Ambiente.Patio => 0.4f, Ambiente.PatioNoche => 0.35f, Ambiente.Bano => 0.4f, Ambiente.Alberca => 0.4f, _ => 0.25f,
        };

        /// Los niños solos arman más ruido que con su maestra; los adultos platican bajito. En la biblioteca todos bajan la voz.
        public static float VolumenGente(Gente g, Ambiente lugar)
        {
            float v = g switch { Gente.SoloNinos => 0.55f, Gente.MaestrosYNinos => 0.42f, Gente.SoloMaestros => 0.22f, _ => 0f };
            return lugar == Ambiente.Silencio ? v * 0.4f : v;
        }
    }

    /// <summary>
    /// Sonido ambiental en dos capas que cambian con un fundido: la del lugar y la de la gente
    /// (maestros con niños, solo niños, solo maestros o nadie), según el espacio y el horario.
    /// </summary>
    public class AmbienteSonoro : MonoBehaviour
    {
        public static AmbienteSonoro I { get; private set; }

        public float segundosFundido = 1.5f;
        public Ambiente Actual { get; private set; } = (Ambiente)(-1);
        public Gente GenteActual { get; private set; } = (Gente)(-1);

        /// Dos fuentes por capa: una sube mientras la otra se apaga.
        class Capa
        {
            public AudioSource entra, sale;
            public float volumen;

            public void Cambiar(AudioClip clip, float v)
            {
                (entra, sale) = (sale, entra);
                volumen = v;
                entra.clip = clip;
                if (clip == null) { entra.Stop(); return; }
                entra.time = Random.Range(0f, clip.length * 0.9f);
                entra.Play();
            }

            public void Fundir(float paso)
            {
                entra.volume = Mathf.MoveTowards(entra.volume, volumen, paso);
                sale.volume = Mathf.MoveTowards(sale.volume, 0f, paso);
                if (sale.isPlaying && sale.volume <= 0f) sale.Stop();
            }
        }

        Capa lugar, gente;
        float revisar;

        void Awake()
        {
            I = this;
            lugar = new Capa { entra = Fuente(), sale = Fuente() };
            gente = new Capa { entra = Fuente(), sale = Fuente() };
            Sonidos.PrepararGente();            // tarda: se genera aparte, sin detener el juego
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
                bool noche = reloj != null && Sol.EsDeNoche(reloj.Hora);
                var g = GestorZonas.I;
                var a = MezclaAmbiente.Elegir(g != null ? g.ZonaActual : null, noche);
                var q = Ocupacion.Ahora(g != null ? g.SalaActual?.id : null);
                if (!Sonidos.HayFondo(q)) q = Gente.Nadie;
                if (a != Actual) { lugar.Cambiar(Sonidos.Ambiente(a), MezclaAmbiente.Volumen(a)); Debug.Log($"[NBP] ambiente: {a}"); }
                if (q != GenteActual || a != Actual)
                {
                    var clip = q == Gente.Nadie ? null : Sonidos.Gente(q, a);
                    if (q == Gente.Nadie || clip != null)
                    {
                        gente.Cambiar(clip, MezclaAmbiente.VolumenGente(q, a));
                        if (q != GenteActual) Debug.Log($"[NBP] gente: {q} en «{g?.SalaActual?.nombre ?? "afuera"}»");
                        GenteActual = q;
                    }
                    else GenteActual = (Gente)(-1);         // todavía se está generando: se intenta en medio segundo
                }
                Actual = a;
            }
            float paso = Time.deltaTime / Mathf.Max(0.05f, segundosFundido);
            lugar.Fundir(paso);
            gente.Fundir(paso);
        }
    }
}
