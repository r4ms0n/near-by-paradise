using UnityEngine;

namespace Nbp
{
    /// <summary>Un botón del tablero, con su foco piloto: verde si hay corriente, apagado si no.</summary>
    public class Interruptor : Interactuable
    {
        public string circuito, nombre;
        public Transform palanca;
        public Renderer foco;
        public Material apagado;

        Material prendido;
        Quaternion reposo;
        bool visto;

        void Awake()
        {
            prendido = foco.sharedMaterial;
            reposo = palanca.localRotation;
            Pintar(visto = Energia.Hay(circuito));
        }

        void Update()
        {
            bool hay = Energia.Hay(circuito);
            if (hay != visto) Pintar(visto = hay);
        }

        void Pintar(bool hay)
        {
            foco.sharedMaterial = hay ? prendido : apagado;
            palanca.localRotation = reposo * Quaternion.Euler(hay ? 18f : -18f, 0f, 0f);
        }

        public override string Accion => $"{(Energia.Hay(circuito) ? "Apagar" : "Prender")}: {nombre}";
        public override Gesto Gesto => Gesto.Presionar;
        public override Vector3? PuntoGesto => palanca.position;

        public override void Usar(Manos manos)
        {
            bool si = !Energia.Hay(circuito);
            Energia.Poner(circuito, si);
            AudioSource.PlayClipAtPoint(Sonidos.Interruptor(), transform.position, 0.9f);
            CuartoDeMaquinas.I.Cambio(circuito, si);
            if (!si && circuito is not (Energia.Bomba or Energia.Filtro)) Hud.I?.Aviso($"Dejaste sin corriente: {nombre.ToLower()}.");
        }
    }
}
