namespace Nbp
{
    /// <summary>Donde se puede echar el papel que se trae en la mano: la taza o el bote.</summary>
    public interface IRecibePapel
    {
        string AccionPapel { get; }
        void Recibir(PedazoPapel papel);
    }
}
