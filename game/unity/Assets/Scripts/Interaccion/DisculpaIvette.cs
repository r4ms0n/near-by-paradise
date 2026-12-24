namespace Nbp
{
    /// <summary>Hablarle a Ivette para pedirle disculpas. Solo aparece cuando le debes una.</summary>
    public class DisculpaIvette : Interactuable
    {
        public override bool Disponible => Consecuencias.Clave == Consecuencias.Disculpa;
        public override string Accion => "Pedirle disculpas a Ivette";

        public override Gesto Gesto => Gesto.Ninguno;

        public override void Usar(Manos manos)
        {
            if (Consecuencias.Cumplir(Consecuencias.Disculpa)) Ivette.I.Perdonar();
        }
    }
}
