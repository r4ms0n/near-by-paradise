namespace Nbp
{
    public enum ReaccionGolpe { Pregunta, Advierte, Castiga }

    /// <summary>
    /// Reglas de aventarle algo a alguien: si no vio quién fue, solo pregunta; la primera vez que te ve, te llama la
    /// atención, y a la segunda le debes una disculpa.
    /// </summary>
    public static class Pelotazo
    {
        /// Más despacio que esto (m/s) solo la rozó.
        public const float VelocidadMinima = 2.5f;

        public static bool Cuenta(float velocidad, bool lanzadoPorLaMaestra) => lanzadoPorLaMaestra && velocidad >= VelocidadMinima;

        /// <param name="vecesQueLaVio">Cuántas veces la vio, contando esta.</param>
        public static ReaccionGolpe Reaccion(bool vioQuienFue, int vecesQueLaVio) =>
            !vioQuienFue ? ReaccionGolpe.Pregunta : vecesQueLaVio <= 1 ? ReaccionGolpe.Advierte : ReaccionGolpe.Castiga;
    }
}
