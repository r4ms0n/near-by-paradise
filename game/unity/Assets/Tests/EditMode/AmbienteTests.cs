using NUnit.Framework;

namespace Nbp.Tests
{
    public class AmbienteTests
    {
        [Test]
        public void EnElPatioDeNocheSeOyenGrillos()
        {
            Assert.AreEqual(Ambiente.PatioNoche, MezclaAmbiente.Elegir(null, Periodo.Noche, deNoche: true));
        }

        [Test]
        public void EnElRecreoSeOyenNinosYEnClasesSoloPajaros()
        {
            Assert.AreEqual(Ambiente.PatioRecreo, MezclaAmbiente.Elegir(null, Periodo.Receso, false));
            Assert.AreEqual(Ambiente.PatioDia, MezclaAmbiente.Elegir(null, Periodo.Clases, false));
            Assert.AreEqual(Ambiente.PatioDia, MezclaAmbiente.Elegir("", Periodo.Tarde, false));
        }

        [Test]
        public void CadaZonaTieneSuAmbiente()
        {
            Assert.AreEqual(Ambiente.Bano, MezclaAmbiente.Elegir("banos", Periodo.Clases, false));
            Assert.AreEqual(Ambiente.Silencio, MezclaAmbiente.Elegir("biblioteca", Periodo.Clases, false));
            Assert.AreEqual(Ambiente.Oficina, MezclaAmbiente.Elegir("administracion", Periodo.Clases, false));
            Assert.AreEqual(Ambiente.SalonClase, MezclaAmbiente.Elegir("salones", Periodo.Clases, false));
            Assert.AreEqual(Ambiente.Salon, MezclaAmbiente.Elegir("salones", Periodo.Noche, true));
        }

        [Test]
        public void LaAlbercaSuenaAClaseSoloEnLaHoraDeNatacion()
        {
            Assert.AreEqual(Ambiente.AlbercaClase, MezclaAmbiente.Elegir("alberca", Periodo.Natacion, false));
            Assert.AreEqual(Ambiente.Alberca, MezclaAmbiente.Elegir("alberca", Periodo.Clases, false));
        }

        [Test]
        public void LosAmbientesDeInteriorSonMasBajitosQueElRecreo()
        {
            Assert.Less(MezclaAmbiente.Volumen(Ambiente.Silencio), MezclaAmbiente.Volumen(Ambiente.PatioRecreo));
        }
    }

    public class SuperficiesTests
    {
        [TestCase("static_pasto", Superficie.Pasto)]
        [TestCase("static_terreno", Superficie.Pasto)]
        [TestCase("static_arena", Superficie.Arena)]
        [TestCase("static_azulejo_ninas", Superficie.Azulejo)]
        [TestCase("static_azulejo_alberca", Superficie.Azulejo)]
        [TestCase("static_piso_bib", Superficie.Madera)]
        [TestCase("static_piso_direccion", Superficie.Madera)]
        [TestCase("charco", Superficie.Agua)]
        [TestCase("static_camino", Superficie.Piso)]
        [TestCase("static_piso_salon_2", Superficie.Piso)]
        [TestCase(null, Superficie.Piso)]
        public void ElPisoSeReconocePorSuNombre(string nombre, Superficie esperada)
        {
            Assert.AreEqual(esperada, Superficies.Desde(nombre));
        }
    }
}
