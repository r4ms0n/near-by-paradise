using NUnit.Framework;

namespace Nbp.Tests
{
    public class AmbienteTests
    {
        [Test]
        public void CadaEspacioTieneSuSonidoDeFondo()
        {
            Assert.AreEqual(Ambiente.PatioNoche, MezclaAmbiente.Elegir(null, deNoche: true));
            Assert.AreEqual(Ambiente.Patio, MezclaAmbiente.Elegir("", deNoche: false));
            Assert.AreEqual(Ambiente.Bano, MezclaAmbiente.Elegir("banos", false));
            Assert.AreEqual(Ambiente.Alberca, MezclaAmbiente.Elegir("alberca", false));
            Assert.AreEqual(Ambiente.Salon, MezclaAmbiente.Elegir("salones", true));
            Assert.AreEqual(Ambiente.Oficina, MezclaAmbiente.Elegir("administracion", false));
            Assert.AreEqual(Ambiente.Silencio, MezclaAmbiente.Elegir("biblioteca", false));
        }

        [Test]
        public void LosNinosSolosHacenMasRuidoQueConSuMaestra()
        {
            float solos = MezclaAmbiente.VolumenGente(Gente.SoloNinos, Ambiente.Patio), clase = MezclaAmbiente.VolumenGente(Gente.MaestrosYNinos, Ambiente.Patio);
            Assert.Greater(solos, clase);
            Assert.Greater(clase, MezclaAmbiente.VolumenGente(Gente.SoloMaestros, Ambiente.Patio));
            Assert.AreEqual(0f, MezclaAmbiente.VolumenGente(Gente.Nadie, Ambiente.Patio));
            Assert.Less(MezclaAmbiente.VolumenGente(Gente.SoloNinos, Ambiente.Silencio), solos, "en la biblioteca bajan la voz");
        }
    }

    public class OcupacionTests
    {
        [TestCase("salon_1", 9f, Gente.MaestrosYNinos)]
        [TestCase("salon_1", 9.75f, Gente.Nadie)]
        [TestCase("salon_2", 9.75f, Gente.MaestrosYNinos)]
        [TestCase("alberca", 9.75f, Gente.MaestrosYNinos)]
        [TestCase("alberca", 12f, Gente.Nadie)]
        [TestCase("salon_2", 10.7f, Gente.Nadie)]
        [TestCase("banos_ninas", 10.7f, Gente.SoloNinos)]
        [TestCase("banos_maestras", 10.7f, Gente.SoloMaestros)]
        [TestCase("direccion", 12f, Gente.SoloMaestros)]
        [TestCase("direccion", 15f, Gente.Nadie)]
        [TestCase("", 10.7f, Gente.MaestrosYNinos)]
        [TestCase("", 12f, Gente.Nadie)]
        [TestCase("salon_3", 16f, Gente.Nadie)]
        public void QuienEstaEnCadaEspacio(string sala, float hora, Gente esperada) => Assert.AreEqual(esperada, Ocupacion.En(sala, hora, false));

        [Test]
        public void ElFinDeSemanaNoHayNadie() => Assert.AreEqual(Gente.Nadie, Ocupacion.En("salon_1", 9f, true));

        [Test]
        public void SiNoHayNadieNoTeDescubren()
        {
            Assert.AreEqual(0f, Ocupacion.Descubre(Gente.Nadie));
            Assert.Greater(Ocupacion.Descubre(Gente.MaestrosYNinos), Ocupacion.Descubre(Gente.SoloNinos));
        }
    }

    public class QuejasTests
    {
        [Test]
        public void CadaMotivoTieneSuRegano()
        {
            var usadas = new System.Collections.Generic.HashSet<string>();
            foreach (Motivo m in System.Enum.GetValues(typeof(Motivo)))
            {
                Assert.IsTrue(usadas.Add(Quejas.Situacion(m)));
                Assert.GreaterOrEqual(Frases.Por[Quejas.Situacion(m)].Length, 5);
            }
        }

        [Test]
        public void LaQuejaEsperaSiHayOtraConsecuencia()
        {
            Quejas.Olvidar();
            Consecuencias.Imponer("Limpia el charco", Consecuencias.Charco);
            Quejas.Levantar(Motivo.Cafe, "Salón 1", "salones");
            Quejas.Levantar(Motivo.Cafe, "Salón 1", "salones");
            Assert.AreEqual(1, Quejas.Total, "en el mismo lugar y por lo mismo es una sola queja");
            Assert.AreEqual(Consecuencias.Charco, Consecuencias.Clave);
            Consecuencias.Cumplir(Consecuencias.Charco);
            Quejas.Avisar();
            Assert.AreEqual(Consecuencias.Direccion, Consecuencias.Clave);
            Assert.AreEqual(Motivo.Cafe, Quejas.Atender().motivo);
            Assert.IsNull(Consecuencias.Pendiente);
            Quejas.Olvidar();
        }
    }

    public class SuperficiesTests
    {
        [TestCase("static_pasto_tierra", Superficie.Pasto)]
        [TestCase("static_terreno", Superficie.Pasto)]
        [TestCase("static_arena", Superficie.Arena)]
        [TestCase("static_azpiso", Superficie.Azulejo)]
        [TestCase("static_azalberca", Superficie.Azulejo)]
        [TestCase("static_madera", Superficie.Madera)]
        [TestCase("static_madera_clara", Superficie.Madera)]
        [TestCase("charco", Superficie.Agua)]
        [TestCase("static_concreto", Superficie.Piso)]
        [TestCase("static_granito", Superficie.Piso)]
        [TestCase(null, Superficie.Piso)]
        public void ElPisoSeReconocePorSuNombre(string nombre, Superficie esperada)
        {
            Assert.AreEqual(esperada, Superficies.Desde(nombre));
        }
    }
}
