using UnityEngine;

namespace Nbp
{
    /// <summary>Lo que hace el cuerpo de la maestra: pedos y dejar lo amarillo o lo café donde ella decida (nunca donde haya niños).</summary>
    public class Cuerpo : MonoBehaviour
    {
        public static Cuerpo I { get; private set; }

        [Tooltip("Materiales del papel: comparten los colores")]
        public MaterialesPapel materiales;

        AudioSource sonido;
        float proximoPedo, proximaVez;
        int ultimo = -1;
        public int Pedos { get; private set; }

        void Awake()
        {
            I = this;
            sonido = gameObject.AddComponent<AudioSource>();
            sonido.spatialBlend = 0.2f;
            sonido.playOnAwake = false;
        }

        static string Sala => GestorZonas.I?.SalaActual?.id;

        public void Pedo()
        {
            if (Time.time < proximoPedo) return;
            proximoPedo = Time.time + 1.6f;
            int cual = Random.Range(0, Sonidos.Pedos);
            if (cual == ultimo) cual = (cual + 1) % Sonidos.Pedos;
            ultimo = cual;
            Pedos++;
            sonido.pitch = Random.Range(0.92f, 1.1f);
            sonido.PlayOneShot(Sonidos.Pedo(cual), 0.9f);
            Debug.Log($"[NBP] pedo {Pedos} (tipo {cual})");
            // lo oye quien esté cerca de verdad; si el lugar está ocupado, se nota
            bool alguien = false;
            foreach (var p in FindObjectsByType<Personaje>()) alguien |= p.OlerPedo(transform.position);
            if (alguien) return;
            var g = Ocupacion.Ahora(Sala);
            if (Ocupacion.HayNinos(g)) Hud.I?.Aviso("Se oyen risitas…", 2f);
            else if (g == Gente.SoloMaestros) Hud.I?.Aviso("Alguien volteó a verte…", 2f);
        }

        /// Deja lo suyo en el piso, frente a ella. No se muestra: la pantalla se oscurece un momento.
        public void Dejar(EstadoPapel que)
        {
            if (Time.time < proximaVez) return;
            if (Ocupacion.HayNinos(Ocupacion.Ahora(Sala))) { Hud.I?.Aviso("Aquí hay niños. Espera a que no haya nadie."); return; }
            var desde = transform.position + transform.forward * 0.55f + Vector3.up * 1.1f;
            if (Physics.Linecast(transform.position + Vector3.up * 1.1f, desde, ~0, QueryTriggerInteraction.Ignore)) desde = transform.position + Vector3.up * 1.1f;
            if (!Mancha.Superficie(new Ray(desde, Vector3.down), 2.5f, out var hit) || hit.normal.y < 0.7f) { Hud.I?.Aviso("Aquí no se puede."); return; }
            proximaVez = Time.time + 4f;
            Hud.I.Fundido(() => Aparece(que, hit.point), "…");
        }

        void Aparece(EstadoPapel que, Vector3 donde)
        {
            var n = Necesidad.Crear(que, materiales, donde);
            var sala = GestorZonas.I.SalaEn(donde);
            Debug.Log($"[NBP] maldad: dejó lo {(que == EstadoPapel.Popo ? "café" : "amarillo")} en {sala?.nombre ?? "el patio"} · {Ocupacion.Ahora(sala?.id)}");
            Hud.I?.Aviso("Maldad hecha. Ojalá nadie lo encuentre antes que la intendenta…");
            GestorTravesuras.I?.Reportar(new EventoTravesura
            {
                tipo = TipoTravesura.Necesidad, nombre = "una cochinada en el piso", posicion = n.Punto, ruido = 0.05f, visibilidad = 0.95f, sucio = true,
            });
        }
    }
}
