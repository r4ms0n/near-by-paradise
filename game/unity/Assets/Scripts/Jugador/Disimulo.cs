using System;
using System.Collections;
using UnityEngine;

namespace Nbp
{
    public enum Escena { Amarillo, Cafe, Cambio, Limpieza, Toalla, Diarrea, Catastrofe, Vomito }

    /// <summary>
    /// Lo que la maestra hace sin que se vea: en vez de poner la pantalla negra, la cámara se va con ella a otra parte. En la travesura
    /// voltea al techo y a los lados, vigilando que no venga nadie; al cambiarse se queda viendo la puerta del vestidor y termina frente al
    /// espejo. Lo que pasa se entiende por el sonido. Nunca se muestra a nadie desvestido ni haciendo del baño.
    /// </summary>
    public class Disimulo : MonoBehaviour
    {
        public static Disimulo I { get; private set; }

        public bool Activo => pendiente != null || rutina != null;
        public int Hechos { get; private set; }
        /// Lo que trae en la mano (papel o prenda) está abajo, junto al cuerpo y fuera de cuadro; sube cuando regresa la vista.
        public bool ManoAbajo { get; private set; }
        const float BajaLaMano = 0.4f;              // segundos: primero baja la mano y luego voltea

        ControladorPrimeraPersona control;
        AudioSource sonido;
        Coroutine rutina;
        Action pendiente;

        void Awake()
        {
            I = this;
            control = GetComponent<ControladorPrimeraPersona>();
            sonido = gameObject.AddComponent<AudioSource>();
            sonido.playOnAwake = false;
        }

        /// Cuánto dura y en qué momento «ya pasó» (0 a 1).
        public static (float dura, float momento) Tiempos(Escena e) => e switch
        {
            Escena.Amarillo => (3.0f, 0.80f), Escena.Cafe => (3.2f, 0.72f), Escena.Cambio => (3.2f, 0.70f), Escena.Diarrea => (4.8f, 0.80f), Escena.Catastrofe => (6.6f, 0.84f), Escena.Vomito => (3.0f, 0.62f), _ => (1.8f, 0.6f),
        };

        /// <param name="mirar">Al cambiarse: primero la puerta y después el espejo.</param>
        public void Hacer(Escena e, Action alTerminar, Vector3? puerta = null, Vector3? espejo = null)
        {
            if (Activo) return;
            pendiente = alTerminar;
            Hechos++;
            rutina = StartCoroutine(Actuar(e, puerta, espejo));
        }

        /// Lo da por hecho en este instante (si la mueven de lugar a media escena).
        public void Terminar()
        {
            if (!Activo) return;
            if (rutina != null) StopCoroutine(rutina);
            rutina = null;
            ManoAbajo = false;
            sonido.Stop();
            control.Bloqueado = false;
            Consumar();
        }

        /// Llegó alguien a la mitad: no pasó nada.
        public void Cancelar()
        {
            if (!Activo) return;
            pendiente = null;
            Terminar();
        }

        void Consumar()
        {
            var p = pendiente;
            pendiente = null;
            p?.Invoke();
        }

        IEnumerator Actuar(Escena e, Vector3? puerta, Vector3? espejo)
        {
            var (dura, momento) = Tiempos(e);
            control.Bloqueado = true;
            bool conAlgo = e != Escena.Cambio && Manos.I != null && Manos.I.Cargando != null && Manos.I.Cargando.GetComponent<IEmbarra>() != null;
            ManoAbajo = conAlgo;
            float yaw0 = control.Yaw, pitch0 = control.Pitch, yaw = yaw0, pitch = pitch0;
            sonido.pitch = UnityEngine.Random.Range(0.96f, 1.05f);
            sonido.PlayOneShot(Sonidos.De(e), 0.85f);
            for (float t = 0; t < 1f; t += Time.deltaTime / dura)
            {
                float metaYaw = yaw0, metaPitch = pitch0, s = t * dura;
                switch (e)
                {
                    case Escena.Amarillo:                 // al techo, silbando de lado a lado
                        metaPitch = -46f + Mathf.Sin(s * 2.1f) * 5f;
                        metaYaw = yaw0 + Mathf.Sin(s * 1.9f) * 34f;
                        break;
                    case Escena.Cafe:                     // a un lado, al otro, y el esfuerzo se le nota en la cabeza
                        metaPitch = -14f + Mathf.Sin(s * 31f) * 0.9f * Mathf.Clamp01(1.6f - s);
                        metaYaw = yaw0 + (s < 0.9f ? -52f : s < 1.9f ? 55f : 0f);
                        break;
                    case Escena.Diarrea:                  // al techo, apretando los ojos, con sacudidas que van cediendo
                        metaPitch = -34f + Mathf.Sin(s * 29f) * 1.6f * Mathf.Clamp01(3.4f - s);
                        metaYaw = yaw0 + Mathf.Sin(s * 1.3f) * 20f;
                        break;
                    case Escena.Catastrofe:               // se agarra de donde puede: al techo, a un lado, al otro, y tiembla con cada trueno
                        metaPitch = -52f + Mathf.Sin(s * 1.7f) * 12f + Mathf.Sin(s * 33f) * 2.4f * Mathf.Clamp01(5.2f - s);
                        metaYaw = yaw0 + Mathf.Sin(s * 2.3f) * 46f;
                        break;
                    case Escena.Vomito:                   // dos arcadas mirando a un lado, y al techo mientras pasa
                        metaPitch = s < 1.3f ? -8f + Mathf.Abs(Mathf.Sin(s * 4.6f)) * 16f : -42f + Mathf.Sin(s * 24f) * 1.5f;
                        metaYaw = yaw0 + (s < 1.3f ? 48f : 62f);
                        break;
                    case Escena.Cambio:                   // que nadie abra la puerta… y al espejo
                        if (t < momento) { if (puerta != null) (metaYaw, metaPitch) = Hacia(puerta.Value); metaPitch += Mathf.Sin(s * 5f) * 1.5f; }
                        else if (espejo != null) (metaYaw, metaPitch) = Hacia(espejo.Value);
                        break;
                    default:
                        metaPitch = -28f;
                        metaYaw = yaw0 + Mathf.Sin(s * 2.5f) * 18f;
                        break;
                }
                if (t > Mathf.Max(momento, Mathf.Min(0.86f, 1f - 0.65f / dura)) && e != Escena.Cambio) { metaYaw = yaw0; metaPitch = pitch0; ManoAbajo = false; }       // y como si nada
                else if (conAlgo && s < BajaLaMano) { metaYaw = yaw0; metaPitch = pitch0; }
                float k = 1f - Mathf.Exp(-Time.deltaTime * 6f);
                yaw = Mathf.LerpAngle(yaw, metaYaw, k);
                pitch = Mathf.Lerp(pitch, metaPitch, k);
                control.Orientar(yaw, pitch);
                if (t >= momento && pendiente != null) Consumar();
                yield return null;
            }
            if (pendiente != null) Consumar();
            ManoAbajo = false;
            control.Bloqueado = false;
            rutina = null;
        }

        (float yaw, float pitch) Hacia(Vector3 punto)
        {
            var d = punto - control.camara.position;
            return (Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg, -Mathf.Atan2(d.y, new Vector2(d.x, d.z).magnitude) * Mathf.Rad2Deg);
        }
    }
}
