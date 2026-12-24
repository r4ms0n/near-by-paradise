using UnityEngine;

namespace Nbp
{
    /// <summary>La espalda de una compañera (travesura 36): por atrás y sin que nadie vea, se le pega un papel usado. El día de la foto lo trae puesto.</summary>
    public class Espalda : Interactuable
    {
        Companera ella;
        void Awake() => ella = GetComponent<Companera>();

        static Expediente E => VidaMaestra.I != null ? VidaMaestra.I.Expediente : null;
        /// Los modelos miran hacia su -z.
        bool PorAtras
        {
            get
            {
                var hacia = ControladorPrimeraPersona.I.transform.position - transform.position;
                hacia.y = 0f;
                return Vector3.Dot(transform.forward, hacia.normalized) > 0.35f;
            }
        }

        public override bool Disponible => ella != null && ella.Presente && E != null && E.SabeLa(3) && E.foto != ella.grupo && !Trampas.Hay(Jugadas.Foto, ella.grupo) && PorAtras && !Ocupacion.HayNinosAqui;
        public override string Accion => "Pegarle un papel usado";
        public override Gesto Gesto => Gesto.Tomar;

        public override void Usar(Manos manos)
        {
            var que = VidaMaestra.I.Digestion.Alcanza(EstadoPapel.Popo) ? EstadoPapel.Popo : EstadoPapel.Pipi;
            foreach (var p in FindObjectsByType<Personaje>())
                if (p != ella && p.PuedeNotar && Vector3.Distance(p.transform.position, transform.position) < 9f && p.VeAlgo(transform.position + Vector3.up)) { Hud.I?.Aviso("Te están viendo. Mejor cuando esté sola en su salón, al irse los niños.", 2.5f); return; }
            if (!VidaMaestra.Puede(que)) return;
            VidaMaestra.Gastar(que, Gasto.Papel);
            ManosSucias.Ensuciar(que, 0.06f);
            Trampas.I.Poner(Jugadas.Por(Jugadas.Foto), ella.grupo, que, papel: false);
        }
    }
}
