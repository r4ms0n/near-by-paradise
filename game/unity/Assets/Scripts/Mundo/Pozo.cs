using System.Collections;
using UnityEngine;

namespace Nbp
{
    /// <summary>
    /// El pozo de buceo: un cilindro de 6 m de ancho y 15 de hondo. Su nivel lo mueve la válvula P-2. De noche contesta si uno golpea el barandal,
    /// suelta burbujas sin que haya nadie, y canta bajito mientras su lado esté a oscuras.
    /// </summary>
    public class Pozo : MonoBehaviour, IAgua
    {
        public static Pozo I { get; private set; }
        public const string Sala = "pozo";

        public float radio = 3f, hondo = 15f, lleno = -0.22f;
        public Material gotas;
        public Transform barandal;

        Renderer dibujo;
        AudioSource voz, canto;
        Vector3 centro;
        float proximo, oscuro;
        readonly System.Random azar = new();
        /// Cuántas veces ha contestado (pruebas).
        public int Contesto { get; private set; }
        public bool Cantando => canto != null && canto.isPlaying && canto.volume > 0.02f;

        public static float Cantidad => CuartoDeMaquinas.I != null ? CuartoDeMaquinas.I.Niveles.pozo : 1f;
        public float Nivel => Mathf.Lerp(-hondo - 0.03f, lleno, Cantidad);
        public float Profundidad(Vector3 p) => hondo;
        public Material Gotas => gotas;
        public string Nombre => "pozo";
        public bool Dentro(Vector3 p) => new Vector2(p.x - centro.x, p.z - centro.z).sqrMagnitude < radio * radio;

        public static bool DeNoche => CicloDiaNoche.I != null && Sol.EsDeNoche(CicloDiaNoche.I.Reloj.Hora);

        void Awake()
        {
            I = this;
            centro = transform.position;
            dibujo = GetComponent<Renderer>();
            Aguas.Agregar(this);
            voz = Fuente(-6f, 26f);
            canto = Fuente(-11f, 24f);
            canto.loop = true;
            canto.volume = 0f;
            proximo = Time.time + 6f;
        }

        void OnDestroy() { Aguas.Quitar(this); if (I == this) I = null; }

        AudioSource Fuente(float y, float alcance)
        {
            var go = new GameObject("voz_pozo");
            go.transform.SetParent(transform.parent, false);
            go.transform.position = new Vector3(transform.position.x, y, transform.position.z);
            var a = go.AddComponent<AudioSource>();
            a.spatialBlend = 1f;
            a.rolloffMode = AudioRolloffMode.Linear;
            a.minDistance = 5f;
            a.maxDistance = alcance;
            a.playOnAwake = false;
            return a;
        }

        void Update()
        {
            bool hay = Cantidad > 0.003f;
            if (dibujo.enabled != hay) dibujo.enabled = hay;
            transform.position = new Vector3(centro.x, Nivel + Mathf.Sin(Time.time * 0.7f) * 0.004f, centro.z);
            var m = ControladorPrimeraPersona.I;
            if (m == null) return;
            bool cerca = Vector3.Distance(m.transform.position, new Vector3(centro.x, m.transform.position.y, centro.z)) < 16f;
            bool noche = DeNoche && cerca, sinLuz = Apagador.LamparaDe(Sala) < 0.5f;
            // el canto: tarda en empezar y se calla de golpe al prender la luz
            oscuro = noche && sinLuz ? oscuro + Time.deltaTime : 0f;
            if (oscuro > 7f && !canto.isPlaying) { canto.clip = Sonidos.CantoDelPozo(); canto.Play(); Debug.Log("[NBP] pozo: canta"); }
            if (canto.isPlaying)
            {
                canto.volume = oscuro > 7f ? Mathf.MoveTowards(canto.volume, 0.5f, Time.deltaTime * 0.06f) : 0f;
                if (oscuro <= 7f) canto.Stop();
            }
            if (!noche || Time.time < proximo) return;
            proximo = Time.time + 9f + (float)azar.NextDouble() * 16f;
            int cual = azar.Next(10);
            if (cual < 4) voz.PlayOneShot(Sonidos.GolpeDelPozo(), 0.55f);
            else if (cual < 8) voz.PlayOneShot(Sonidos.BurbujasDelPozo(), 0.7f);
            else Llamar();
        }

        /// Su nombre a medias, entre el eco.
        void Llamar()
        {
            string n = Cuenta.Nombre(Cuenta.Elegida ? Cuenta.Quien : "selene");
            voz.PlayOneShot(Sonidos.RaspaElPozo(), 0.4f);
            Hud.I?.Aviso($"«…{n.Substring(n.Length / 2)}…»", 2.4f);
            Debug.Log("[NBP] pozo: dijo su nombre a medias");
        }

        /// Golpean el barandal. De día no pasa nada; de noche contesta, y una vez de más.
        public void Golpear(int cuantos)
        {
            if (!DeNoche) return;
            StartCoroutine(Contestar(cuantos + 1));
        }

        IEnumerator Contestar(int cuantos)
        {
            yield return new WaitForSeconds(2.6f);
            for (int i = 0; i < cuantos; i++) { voz.PlayOneShot(Sonidos.GolpeDelPozo(), 0.8f); yield return new WaitForSeconds(0.62f); }
            Contesto++;
            proximo = Time.time + 12f;
            Debug.Log($"[NBP] pozo: contestó {cuantos} golpes");
        }
    }
}
