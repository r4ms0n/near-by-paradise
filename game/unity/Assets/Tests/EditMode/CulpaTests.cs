using NUnit.Framework;

namespace Nbp.Tests
{
    public class CulpaTests
    {
        [Test]
        public void CadaUnaTieneSuEstiloYNuncaDondeHayNinos()
        {
            for (int g = 1; g <= Agenda.Grupos; g++)
            {
                var e = Culpa.Estilos[g - 1];
                Assert.AreEqual(Cuenta.Ids[g - 1], e.id);
                string sala = e.id switch { "selene" => "banos_maestras", "yunina" => "audiovisual", _ => "" };
                for (float h = e.desde; h <= e.hasta + 0.4f && h < 13f; h += 0.05f)
                    if (h <= e.hasta) Assert.IsFalse(Ocupacion.HayNinos(Ocupacion.En(sala, h, false)), $"{e.id} a las {h:F2}");
                for (int dia = 1; dia < 40; dia++) Assert.That(Culpa.Hora(dia, g), Is.InRange(e.desde, e.hasta));
            }
        }

        [Test]
        public void NoPasaTodosLosDiasPeroSiPasa()
        {
            for (int g = 1; g <= Agenda.Grupos; g++)
            {
                int n = 0;
                for (int dia = 1; dia <= 60; dia++) if (Culpa.Toca(dia, g)) n++;
                Assert.That(n, Is.InRange(8, 36), "grupo " + g);
            }
        }

        [Test]
        public void ConSuGrupoTieneCoartada()
        {
            Assert.IsFalse(Culpa.SeLaEchan(0.3, conSuGrupo: true, enojada: false));
            Assert.IsTrue(Culpa.SeLaEchan(0.3, conSuGrupo: false, enojada: false));
            Assert.IsTrue(Culpa.SeLaEchan(0.3, conSuGrupo: true, enojada: true));
        }

        [Test]
        public void AlAclararseLeRegresanLoQueLeQuitaron()
        {
            var e = new Expediente { dinero = 100, puntos = 50 };
            e.Queja();
            e.Aclarar(Culpa.Premio, Culpa.PuntosPorAcertar, laCulparon: true);
            Assert.AreEqual((100 + Culpa.Premio, 50 + Culpa.PuntosPorAcertar, 0, 0), (e.dinero, e.puntos, e.quejasHoy, e.quejasTotal));
        }
    }
}
