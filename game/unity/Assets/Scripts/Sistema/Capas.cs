namespace Nbp
{
    /// <summary>Capas de dibujo: qué cámara ve qué.</summary>
    public static class Capas
    {
        /// El cuerpo completo de la maestra: solo lo ve el espejo (ella, en primera persona, no se ve a sí misma).
        public const int SoloEspejo = 30;
        /// Su mano en primera persona: el espejo no la ve (ahí ya sale el cuerpo entero).
        public const int SoloOjos = 29;
        /// Lo fijo de los cuartos, con su luz horneada: la luna no le pega.
        public const int Cuartos = 28;
    }
}
