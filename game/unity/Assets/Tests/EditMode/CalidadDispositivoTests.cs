using NUnit.Framework;

namespace Nbp.Tests
{
    public class CalidadDispositivoTests
    {
        const int Bajo = 0, Medio = 1, Alto = 2;

        [Test]
        public void ElOppoDeReferenciaVaEnNivelMedio()
        {
            // Valores reales leídos del OPPO CPH2205 (Helio P95) con adb y el log del juego.
            Assert.AreEqual(Medio, CalidadDispositivo.Elegir(5611, 8, 1024, "PowerVR Rogue GM9446"));
        }

        [Test]
        public void TelefonosConPocaMemoriaVanEnNivelBajo()
        {
            Assert.AreEqual(Bajo, CalidadDispositivo.Elegir(3000, 8, 512, "Mali-G52"));
            Assert.AreEqual(Bajo, CalidadDispositivo.Elegir(4000, 4, 512, "Adreno (TM) 610"));
        }

        [Test]
        public void SoloGpuPotenteYMuchaMemoriaVanEnNivelAlto()
        {
            Assert.AreEqual(Alto, CalidadDispositivo.Elegir(8000, 8, 2048, "Adreno (TM) 740"));
            Assert.AreEqual(Alto, CalidadDispositivo.Elegir(12000, 8, 2048, "Immortalis-G715"));
            Assert.AreEqual(Medio, CalidadDispositivo.Elegir(12000, 8, 2048, "Mali-G57"), "mucha RAM pero GPU media");
            Assert.AreEqual(Medio, CalidadDispositivo.Elegir(6000, 8, 2048, "Adreno (TM) 740"), "GPU potente pero poca RAM");
        }

        [Test]
        public void NombreDeGpuDesconocidoONuloNoTruena()
        {
            Assert.AreEqual(Medio, CalidadDispositivo.Elegir(6000, 8, 1024, null));
        }
    }
}
