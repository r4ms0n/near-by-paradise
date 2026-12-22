namespace Nbp
{
    /// <summary>Botón del timbre: está en dirección y es el único. Para tocarlo hay que entrar ahí.</summary>
    public class BotonTimbre : Interactuable
    {
        public override bool Disponible => Timbre.I != null && !Timbre.I.Sonando;
        public override string Accion => "Tocar el timbre";
        public override Gesto Gesto => Gesto.Presionar;
        public override void Usar(Manos manos) => Timbre.I.Tocar(transform.position);
    }
}
