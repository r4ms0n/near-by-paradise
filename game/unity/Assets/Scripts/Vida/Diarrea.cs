using UnityEngine;

namespace Nbp
{
    /// <summary>
    /// Cuando algo le cayó mal: retortijones cada vez más seguidos (suenan, la doblan y la frenan) y poco tiempo para llegar a un baño.
    /// Si no llega, pasa donde esté, siempre fuera de cuadro. Donde hay niños nunca: se aguanta hasta salir de ahí.
    /// </summary>
    public class Diarrea : MonoBehaviour
    {
        public static Diarrea I { get; private set; }

        public static bool Activa => I != null && I.activa;
        /// Segundos que le quedan.
        public float Queda { get; private set; }
        public int Retortijones { get; private set; }
        public int Llegadas { get; private set; }
        public int Accidentes { get; private set; }
        /// Qué tanto camina: se dobla con cada retortijón.
        public float Ritmo => Time.time < dobladaHasta ? Retortijon.Freno : 1f;

        bool activa;
        float proximo, dobladaHasta, avisar;
        AudioSource sonido;

        void Awake()
        {
            I = this;
            sonido = gameObject.AddComponent<AudioSource>();
            sonido.playOnAwake = false;
        }

        void Update()
        {
            var control = ControladorPrimeraPersona.I;
            control.Temblor = Time.time < dobladaHasta ? Mathf.Sin((dobladaHasta - Time.time) / Retortijon.Dura * Mathf.PI) * Retortijon.Fuerza(Queda) : 0f;
            if (!activa)
            {
                if (VidaMaestra.I.Digestion.Suelta && !Disimulo.I.Activo) Empezar();
                return;
            }
            if (Disimulo.I.Activo) return;
            Queda = Mathf.Max(0f, Queda - Time.deltaTime);
            if (Time.time >= proximo) Dar();
            if (Queda > 0f) return;
            string porQue = Cuerpo.I.PorQueAquiNo();
            if (porQue == null) { Hud.I?.CerrarPaneles(); Accidentes++; Cuerpo.I.Accidente(); }
            else if (Time.time > avisar) { avisar = Time.time + 4f; Hud.I?.Aviso(porQue + " ¡Aguanta y sal de aquí!"); }
        }

        void Empezar()
        {
            activa = true;
            Queda = Retortijon.Limite;
            Debug.Log($"[NBP] diarrea: empieza · {Queda:F0} s para llegar");
            Hud.I?.Aviso("¡Retortijón! Algo te cayó mal: corre a un baño.", 4.5f);
            Dar();
        }

        void Dar()
        {
            proximo = Time.time + Retortijon.Cada(Queda);
            dobladaHasta = Time.time + Retortijon.Dura;
            sonido.pitch = Random.Range(0.92f, 1.08f);
            sonido.PlayOneShot(Sonidos.Tripas(Retortijones % Sonidos.VariantesTripas), Mathf.Lerp(0.5f, 1f, Retortijon.Fuerza(Queda)));
            Retortijones++;
        }

        /// Ya salió, en la taza o donde haya sido.
        public void Terminar(bool enLaTaza)
        {
            activa = false;
            dobladaHasta = 0f;
            VidaMaestra.I.Digestion.Soltar();
            if (enLaTaza) Llegadas++;
            Debug.Log($"[NBP] diarrea: {(enLaTaza ? "llegó al baño" : "no llegó")} · {Retortijones} retortijones · sobraron {Queda:F0} s");
        }
    }
}
