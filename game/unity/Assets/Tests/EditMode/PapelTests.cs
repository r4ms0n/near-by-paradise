using System.Linq;
using NUnit.Framework;
using UnityEngine;

namespace Nbp.Tests
{
    public class CintaPapelTests
    {
        static System.Collections.Generic.List<CintaPapel.Punto> Tira(float largo, float alcance = 1.5f) =>
            CintaPapel.Tira(largo, new Vector3(0.05f, 0, 0), -0.6f, Vector3.forward, Vector3.right, Vector3.right, alcance);

        [TestCase(0.14f)]
        [TestCase(0.6f)]
        [TestCase(3f)]
        [TestCase(9f)]
        public void LaTiraMideLoQueSeDesenrollo(float largo)
        {
            Assert.AreEqual(largo, CintaPapel.Medir(Tira(largo)), 0.01f);
        }

        [Test]
        public void PocoPapelCuelgaSinTocarElPiso()
        {
            Assert.Greater(Tira(0.4f).Min(p => p.p.y), -0.6f + 0.1f);
        }

        [Test]
        public void ElPapelSeRiegaPeroNoAtraviesaElPisoNiSeVaMuyLejos()
        {
            var t = Tira(9f, alcance: 1.5f);
            Assert.GreaterOrEqual(t.Min(p => p.p.y), -0.6f - 0.002f);
            Assert.Less(t.Max(p => p.p.x), 1.5f + 0.6f, "al llegar al alcance se amontona");
            Assert.Greater(t.Max(p => p.p.x), 1.2f, "sí se despliega por el piso");
        }

        [Test]
        public void MasPapelHaceUnaBolaMasGrande()
        {
            Assert.Greater(CintaPapel.RadioMonton(3f), CintaPapel.RadioMonton(0.6f));
            var bola = CintaPapel.Monton(3f, 4);
            float r = CintaPapel.RadioMonton(3f);
            Assert.Less(bola.Max(p => new Vector2(p.p.x, p.p.z).magnitude), r * 1.8f);
            Assert.GreaterOrEqual(bola.Min(p => p.p.y), 0f);
        }

        [Test]
        public void LaMismaSemillaDaLaMismaForma()
        {
            Assert.AreEqual(CintaPapel.Monton(1f, 9)[20].p, CintaPapel.Monton(1f, 9)[20].p);
            Assert.AreNotEqual(CintaPapel.Monton(1f, 9)[20].p, CintaPapel.Monton(1f, 10)[20].p);
        }
    }

    public class HorarioLimpiezaTests
    {
        [TestCase(11.9f, false)]
        [TestCase(12f, true)]
        [TestCase(12.9f, true)]
        [TestCase(13.1f, false)]
        [TestCase(16.2f, true)]
        [TestCase(18f, false)]
        public void SoloLimpiaALas12YALas16(float hora, bool toca) => Assert.AreEqual(toca, HorarioLimpieza.EnTurno(hora, finDeSemana: false));

        [Test]
        public void ElFinDeSemanaNoViene() => Assert.IsFalse(HorarioLimpieza.EnTurno(12.5f, finDeSemana: true));

        [Test]
        public void LoTiradoSigueAhiHastaQuePaseElTurno()
        {
            float lunes9 = 24f + 9f;
            Assert.IsFalse(HorarioLimpieza.TerminoEntre(lunes9, 24f + 11.9f));
            Assert.IsTrue(HorarioLimpieza.TerminoEntre(lunes9, 24f + 13.1f));
            Assert.IsFalse(HorarioLimpieza.TerminoEntre(24f + 17.5f, 48f + 11f), "lo de la tarde espera hasta el martes a mediodía");
        }

        [Test]
        public void LoDelViernesEnLaTardeEsperaAlLunes()
        {
            float viernes = 5 * 24f + 18f;
            Assert.IsFalse(HorarioLimpieza.TerminoEntre(viernes, 7 * 24f + 20f));
            Assert.IsTrue(HorarioLimpieza.TerminoEntre(viernes, 8 * 24f + 13.5f));
        }
    }

    public class CochinadasTests
    {
        [Test]
        public void IvetteSoloSospechaSiTardasteYDejasteAlgo()
        {
            Assert.IsTrue(Sospecha.PorTardanza(20f, dejoAlgo: true));
            Assert.IsFalse(Sospecha.PorTardanza(20f, dejoAlgo: false), "tardarse no es travesura");
            Assert.IsFalse(Sospecha.PorTardanza(4f, dejoAlgo: true), "fue muy rápido, no se dio cuenta");
        }

        [Test]
        public void LaTazaSeTapaSoloConDemasiadoPapel()
        {
            Assert.IsFalse(Inodoro.SeTapa(1.2f));
            Assert.IsTrue(Inodoro.SeTapa(3.6f));
        }
    }
}
