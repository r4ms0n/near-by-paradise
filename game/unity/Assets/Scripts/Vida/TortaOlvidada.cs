using UnityEngine;

namespace Nbp
{
    /// <summary>La torta que alguien dejó en su casillero. Es gratis, hay una por día y cae como bomba.</summary>
    public class TortaOlvidada : Interactuable
    {
        Renderer dibujo;

        void Awake() => dibujo = GetComponent<Renderer>();

        static int Hoy => CicloDiaNoche.I != null ? CicloDiaNoche.I.Reloj.Dia : 1;
        bool Hay => VidaMaestra.I == null || VidaMaestra.I.Expediente.diaOlvidada < Hoy;

        void Update() { if (dibujo.enabled != Hay) dibujo.enabled = Hay; }

        public override bool Disponible => Hay;
        public override string Accion => "Tomar la torta olvidada";
        public override Gesto Gesto => Gesto.Tomar;

        public override void Usar(Manos manos)
        {
            VidaMaestra.I.Expediente.diaOlvidada = Hoy;
            Cafeteria.Dar(Menu.TortaOlvidada, GetComponent<MeshFilter>());
            Hud.I?.Aviso("Huele a… hace dos semanas.");
        }
    }
}
