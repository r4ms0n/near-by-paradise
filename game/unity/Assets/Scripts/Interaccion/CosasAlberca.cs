using System.Collections;
using UnityEngine;

namespace Nbp
{
    /// <summary>Algo que se lee o se revisa: cada vez que se usa sale el siguiente texto. De noche puede decir otra cosa.</summary>
    public class Leible : Interactuable
    {
        public string accion = "Leer";
        [TextArea] public string[] textos = new string[0], deNoche = new string[0];
        int va, vaNoche;

        public override string Accion => accion;
        public override Gesto Gesto => Gesto.Tomar;

        public override void Usar(Manos manos)
        {
            bool noche = deNoche.Length > 0 && Pozo.DeNoche;
            string t = noche ? deNoche[vaNoche++ % deNoche.Length] : textos[va++ % textos.Length];
            AudioSource.PlayClipAtPoint(Sonidos.Rasgar(), transform.position, 0.12f);
            Hud.I?.Aviso(t, Mathf.Clamp(t.Length * 0.065f, 3f, 7f));
        }
    }

    /// <summary>El teléfono que baja al fondo del pozo. De día solo tiene línea; de noche alguien descuelga.</summary>
    public class TelefonoPozo : Interactuable
    {
        AudioSource voz;
        float ocupado;
        public int Contesto { get; private set; }

        public override string Accion => "Descolgar: «Fondo»";
        public override Gesto Gesto => Gesto.Tomar;
        public override bool Disponible => Time.time >= ocupado;

        public override void Usar(Manos manos)
        {
            if (voz == null)
            {
                voz = gameObject.AddComponent<AudioSource>();
                voz.spatialBlend = 0.6f;
                voz.playOnAwake = false;
            }
            ocupado = Time.time + (Pozo.DeNoche ? 9f : 3f);
            StartCoroutine(Llamada());
        }

        IEnumerator Llamada()
        {
            voz.PlayOneShot(Sonidos.Palanca(), 0.5f);
            yield return new WaitForSeconds(0.7f);
            if (!Pozo.DeNoche)
            {
                voz.PlayOneShot(Sonidos.Tecla(), 0.35f);
                Hud.I?.Aviso(Pozo.Cantidad < 0.01f ? "Suena allá abajo, en el pozo vacío. Nadie contesta. Obvio." : "Da línea. Allá abajo hay quince metros de agua: ¿quién iba a contestar?", 4f);
                yield break;
            }
            Contesto++;
            for (int i = 0; i < 2; i++) { voz.PlayOneShot(Sonidos.Tecla(), 0.3f); yield return new WaitForSeconds(0.9f); }
            voz.PlayOneShot(Sonidos.RaspaElPozo(), 0.55f);
            Hud.I?.Aviso("Descolgaron. Se oye que respiran… debajo del agua.", 3.6f);
            yield return new WaitForSeconds(3.6f);
            voz.PlayOneShot(Sonidos.BurbujasDelPozo(), 0.7f);
            Hud.I?.Aviso("«…todavía falta una por subir…»", 3.2f);
            Debug.Log("[NBP] pozo: contestaron el teléfono");
        }
    }

    /// <summary>El malacate de la sonda: baja el plomo hasta el fondo y dice cuánta cuerda salió. El plano dice 15 metros. La cuerda, no.</summary>
    public class Malacate : Interactuable
    {
        public Transform manivela, cuerda, plomo;
        /// Metros de cuerda de la polea a la orilla, y hasta dónde llega de verdad.
        const float Arriba = 1.0f, Hondo = 19.4f, Rapidez = 2.3f;
        float sale = Arriba, meta = Arriba, gira;
        AudioSource sonido;
        Vector3 colgada;
        Quaternion quieta;
        public float Metros => sale;

        bool Abajo => meta > Arriba + 0.1f;
        public override string Accion => Mathf.Abs(sale - meta) > 0.05f ? "La sonda va en camino" : Abajo ? "Subir la sonda" : "Bajar la sonda";
        public override Gesto Gesto => Gesto.Girar;
        public override bool Disponible => Mathf.Abs(sale - meta) < 0.05f;

        void Start()
        {
            colgada = plomo.position - cuerda.position;
            quieta = manivela.localRotation;
            sonido = gameObject.AddComponent<AudioSource>();
            sonido.clip = Sonidos.Rechinido();
            sonido.spatialBlend = 1f;
            sonido.maxDistance = 14f;
            sonido.rolloffMode = AudioRolloffMode.Linear;
            sonido.loop = true;
            sonido.volume = 0.25f;
            sonido.playOnAwake = false;
        }

        public override void Usar(Manos manos) { meta = Abajo ? Arriba : Hondo; sonido.Play(); Debug.Log($"[NBP] malacate: {(Abajo ? "baja" : "sube")} la sonda"); }

        void Update()
        {
            if (Mathf.Abs(sale - meta) < 0.001f) return;
            float antes = sale;
            sale = Mathf.MoveTowards(sale, meta, Rapidez * Time.deltaTime);
            gira += (sale - antes) * 420f;
            manivela.localRotation = Quaternion.AngleAxis(gira, Vector3.right) * quieta;
            cuerda.localScale = new Vector3(1f, sale / Arriba, 1f);
            plomo.position = cuerda.position + colgada + Vector3.down * (sale - Arriba);
            float agua = Pozo.I != null ? Pozo.I.Nivel : -99f;
            if (antes < sale && plomo.position.y < agua && plomo.position.y + (sale - antes) >= agua) AudioSource.PlayClipAtPoint(Sonidos.Chapuzon(), plomo.position, 0.5f);
            if (Mathf.Abs(sale - meta) > 0.001f) return;
            sonido.Stop();
            if (Abajo) Hud.I?.Aviso("La cuerda marca 18 metros. El pozo mide 15.", 5f);
            else Hud.I?.Aviso(Pozo.DeNoche ? "El plomo sube con una marca de mano, chiquita y mojada." : "El plomo sube tibio.", 4f);
        }
    }
}
