using NUnit.Framework;

namespace Nbp.Tests
{
    public class AgendaTests
    {
        [Test]
        public void CadaGrupoEstaEnUnSoloLugarYNuncaDosEnElMismoCuarto()
        {
            for (float h = 8f; h < 13f; h += 0.05f)
            {
                var vistos = new System.Collections.Generic.HashSet<string>();
                for (int g = 1; g <= Agenda.Grupos; g++)
                {
                    var s = Agenda.Ninos(g, h, false);
                    Assert.IsNotNull(s, $"grupo {g} a las {h:F2}");
                    if (s != Agenda.Patio) Assert.IsTrue(vistos.Add(s), $"dos grupos en {s} a las {h:F2}");
                }
            }
        }

        [Test]
        public void DianaDesayunaALasOnceYDejaLibreSuSalon()
        {
            Assert.AreEqual("comedor", Agenda.Maestra(4, 11.2f, false));
            Assert.AreEqual("biblioteca", Agenda.Ninos(4, 11.2f, false));
            Assert.AreEqual(Gente.Nadie, Ocupacion.En("salon_4", 11.2f, false));
            Assert.AreEqual(Gente.SoloMaestros, Ocupacion.En("comedor", 11.2f, false));
            Assert.AreEqual(Gente.MaestrosYNinos, Ocupacion.En("biblioteca", 11.2f, false));
            Assert.AreEqual(Gente.MaestrosYNinos, Ocupacion.En("salon_4", 11.6f, false));
        }

        [Test]
        public void SoloElGrupoUnoTieneNatacion()
        {
            Assert.AreEqual("alberca", Agenda.Ninos(1, 10f, false));
            for (int g = 2; g <= 4; g++) Assert.AreEqual("salon_" + g, Agenda.Ninos(g, 10f, false));
            Assert.AreEqual("alberca", Agenda.Maestra(1, 9.45f, false), "su maestra se adelanta a cambiarse");
            Assert.AreEqual("salon_1", Agenda.Ninos(1, 9.45f, false));
        }

        [Test]
        public void DespuesDeLaSalidaNoQuedaNadie()
        {
            for (int g = 1; g <= 4; g++)
            {
                Assert.AreEqual(Agenda.Reja, Agenda.Ninos(g, 13.1f, false));
                Assert.IsNull(Agenda.Ninos(g, 13.6f, false));
                Assert.IsNull(Agenda.Maestra(g, 15f, false));
                Assert.IsNull(Agenda.Ninos(g, 10f, true));
            }
            Assert.AreEqual(Gente.Nadie, Ocupacion.En("", 13.7f, false));
        }
    }
}
