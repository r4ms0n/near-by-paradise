using System.Collections;
using UnityEngine;

namespace Nbp
{
    public enum TipoAparato { Bomba, ValvulaBanos, ValvulaAlberca, Filtro, Caldera, Purga, Radio, Extintor, Extractor, Transformador }

    /// <summary>Lo que se usa con la mano en el cuarto de máquinas. Todo suena y casi todo hace algo de verdad.</summary>
    public class Aparato : Interactuable
    {
        public TipoAparato tipo;
        [Tooltip("La pieza que se mueve al usarlo (volante, perilla, palanca)")]
        public Transform gira;

        AudioSource sonido, radio;
        Quaternion reposo;
        float ocupado, giro, meta;
        static bool sonandoRadio;

        static CuartoDeMaquinas M => CuartoDeMaquinas.I;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void Olvidar() { sonandoRadio = false; Medidores.Extractor = true; }

        void Start()
        {
            sonido = Fuente(12f);
            if (gira != null) reposo = gira.localRotation;
            if (tipo == TipoAparato.Radio)
            {
                radio = Fuente(9f);
                radio.clip = Sonidos.Cumbia();
                radio.loop = true;
                radio.volume = 0.5f;
            }
            giro = meta = Meta();
            Acomodar();
        }

        AudioSource Fuente(float alcance)
        {
            var a = gameObject.AddComponent<AudioSource>();
            a.spatialBlend = 1f;
            a.rolloffMode = AudioRolloffMode.Linear;
            a.maxDistance = alcance;
            a.playOnAwake = false;
            return a;
        }

        string Tinaco => tipo == TipoAparato.ValvulaBanos ? Tinacos.Banos : Tinacos.Alberca;
        bool EsValvula => tipo is TipoAparato.ValvulaBanos or TipoAparato.ValvulaAlberca;

        /// En qué ángulo descansa su pieza.
        float Meta() => EsValvula ? (M.Tinacos.Cerrada(Tinaco) ? 270f : 0f) : tipo == TipoAparato.Caldera ? (M.Caldera.nivel - 1) * 55f : 0f;

        void Acomodar()
        {
            if (gira == null || tipo == TipoAparato.Bomba) return;
            var eje = EsValvula ? Vector3.right : tipo == TipoAparato.Filtro ? Vector3.up : tipo == TipoAparato.Purga ? Vector3.right : Vector3.back;
            gira.localRotation = Quaternion.AngleAxis(giro, eje) * reposo;
        }

        void Update()
        {
            if (radio != null)
            {
                bool toca = sonandoRadio && Energia.Hay("maquinas");
                if (toca != radio.isPlaying) { if (toca) radio.Play(); else radio.Stop(); }
            }
            if (gira == null || tipo == TipoAparato.Bomba) return;
            if (Time.time >= ocupado) meta = Meta();
            if (Mathf.Approximately(giro, meta)) return;
            giro = Mathf.MoveTowards(giro, meta, Time.deltaTime * (EsValvula ? 210f : 160f));
            Acomodar();
        }

        public override bool Disponible => Time.time >= ocupado;

        public override Gesto Gesto => tipo switch
        {
            TipoAparato.ValvulaBanos or TipoAparato.ValvulaAlberca or TipoAparato.Filtro or TipoAparato.Caldera => Gesto.Girar,
            TipoAparato.Purga => Gesto.JalarPalanca,
            TipoAparato.Bomba or TipoAparato.Transformador => Gesto.Empujar,
            _ => Gesto.Presionar,
        };

        public override string Accion => tipo switch
        {
            TipoAparato.Bomba => "Darle un golpe a la bomba",
            TipoAparato.ValvulaBanos => M.Tinacos.Cerrada(Tinaco) ? "Abrir el paso: baños" : "Cerrar el paso: baños",
            TipoAparato.ValvulaAlberca => M.Tinacos.Cerrada(Tinaco) ? "Abrir el paso: alberca" : "Cerrar el paso: alberca",
            TipoAparato.Filtro => "Lavar el filtro",
            TipoAparato.Caldera => $"Caldera: poner {Caldera.Nombre((M.Caldera.nivel + 1) % 3)}",
            TipoAparato.Purga => "Purgar el vapor",
            TipoAparato.Radio => sonandoRadio ? "Apagar el radio" : "Prender el radio",
            TipoAparato.Extintor => "Probar el extintor",
            TipoAparato.Extractor => Medidores.Extractor ? "Apagar el extractor" : "Prender el extractor",
            _ => "Tocar el transformador",
        };

        public override void Usar(Manos manos)
        {
            var c = M.Caldera;
            switch (tipo)
            {
                case TipoAparato.Bomba:
                    Sonar(Sonidos.Golpazo(), 0.9f, 0.5f);
                    Hud.I?.Aviso(Energia.Hay(Energia.Bomba) ? "¡TONG! Sigue jalando." : "¡TONG! Suena hueca: está apagada.", 2.2f);
                    break;
                case TipoAparato.ValvulaBanos:
                case TipoAparato.ValvulaAlberca:
                    M.Tinacos.Girar(Tinaco);
                    Sonar(Sonidos.Rechinido(), 0.7f, 1.3f);
                    meta = Meta();
                    Hud.I?.Aviso(M.Tinacos.Cerrada(Tinaco) ? $"Cerraste el agua de {(Tinaco == Tinacos.Banos ? "los baños" : "las regaderas")}." : "Ya corre el agua otra vez.");
                    break;
                case TipoAparato.Filtro:
                    if (!Energia.Hay(Energia.Filtro)) { Hud.I?.Aviso("El filtro está apagado en el tablero."); return; }
                    M.Tinacos.LavarFiltro();
                    Sonar(Sonidos.Gorgoteo(), 0.9f, 3.4f);
                    meta = 90f;
                    Hud.I?.Aviso(M.Tinacos.turbia > 0.02f ? "Sale agua verde… la alberca se va aclarando." : "Filtro limpio: la alberca está transparente.");
                    break;
                case TipoAparato.Caldera:
                    c.Girar();
                    Sonar(Sonidos.Interruptor(), 0.9f, 0.4f);
                    meta = Meta();
                    if (!Energia.Hay(Energia.Caldera)) Hud.I?.Aviso("No prende: está apagada en el tablero.");
                    else
                    {
                        if (c.nivel > 0) sonido.PlayOneShot(Sonidos.Encendido(), 0.8f);
                        Hud.I?.Aviso($"Caldera {Caldera.Nombre(c.nivel)}. El agua está a {c.temperatura:F0} °C.{(c.nivel == Caldera.Caliente ? " ¡No olvides purgarla!" : "")}", 3.5f);
                    }
                    break;
                case TipoAparato.Purga:
                    bool habia = c.presion > 0.05f;
                    c.Purgar();
                    meta = -40f;
                    Sonar(habia ? Sonidos.Vapor() : Sonidos.Palanca(), habia ? 0.9f : 0.5f, habia ? 2f : 0.6f);
                    Hud.I?.Aviso(habia ? "¡FSSSSSH! Le bajaste la presión." : "Ni un suspiro: no tenía presión.", 2.5f);
                    break;
                case TipoAparato.Radio:
                    sonandoRadio = !sonandoRadio;
                    Sonar(Sonidos.Interruptor(), 0.6f, 0.3f);
                    if (sonandoRadio) Hud.I?.Aviso(Energia.Hay("maquinas") ? "«…y seguimos con más música, aquí en su estación favorita.»" : "No agarra: no hay corriente.");
                    break;
                case TipoAparato.Extintor:
                    Sonar(Sonidos.Vapor(), 0.8f, 2.2f);
                    Hud.I?.Aviso("¡FSSSH! Sí sirve. Ojalá nadie haya contado eso.");
                    break;
                case TipoAparato.Extractor:
                    Medidores.Extractor = !Medidores.Extractor;
                    Sonar(Sonidos.Interruptor(), 0.7f, 0.3f);
                    break;
                default:
                    if (!Energia.Hay(Energia.General)) { Sonar(Sonidos.Golpazo(), 0.4f, 0.5f); Hud.I?.Aviso("Sin corriente ya no zumba.", 2f); break; }
                    Sonar(Sonidos.Chispa(), 0.9f, 1.2f);
                    Hud.I?.Aviso("¡TZZZT! El letrero lo decía muy claro.", 2.5f);
                    StartCoroutine(Sacudida());
                    break;
            }
            Debug.Log($"[NBP] máquinas: {tipo} · caldera {Caldera.Nombre(c.nivel)} a {c.temperatura:F0} °C, presión {c.presion:F2} · llaves cerradas [{string.Join(", ", M.Tinacos.cerradas)}]");
        }

        void Sonar(AudioClip clip, float volumen, float tarda)
        {
            ocupado = Time.time + tarda;
            sonido.PlayOneShot(clip, volumen);
        }

        IEnumerator Sacudida()
        {
            var control = ControladorPrimeraPersona.I;
            for (float t = 0; t < 0.6f; t += Time.deltaTime) { control.Sacudir(1f - t / 0.6f); yield return null; }
            control.Sacudir(0f);
        }
    }
}
