using NUnit.Framework;
using UnityEngine;

namespace Nbp.Tests
{
    public class SospechaTests
    {
        static readonly Vector3 Bano = new(-24.4f, 0, 3.25f), Mostrador = new(-17f, 0, 5.8f);

        [Test]
        public void SiOyeElAguaVaAlBano()
        {
            Assert.AreEqual(RespuestaRuido.IrAlBano, Sospecha.AlOir(new Vector3(-25.7f, 0.97f, 2.85f), Bano, Mostrador));
        }

        [Test]
        public void UnRuidoEnLaSalaSoloLaHaceVoltear()
        {
            Assert.AreEqual(RespuestaRuido.Voltear, Sospecha.AlOir(new Vector3(-20f, 0, 12f), Bano, Mostrador));
        }

        [Test]
        public void ElTimbreDelPasilloNoLaMandaAlBano()
        {
            Assert.AreEqual(RespuestaRuido.Ignorar, Sospecha.AlOir(new Vector3(0, 2f, -4f), Bano, Mostrador));
        }
    }

    public class PelotazoTests
    {
        [Test]
        public void SoloCuentaSiLaMaestraLoAventoConFuerza()
        {
            Assert.IsTrue(Pelotazo.Cuenta(6f, true));
            Assert.IsFalse(Pelotazo.Cuenta(1f, true), "apenas la rozó");
            Assert.IsFalse(Pelotazo.Cuenta(6f, false), "la pelota venía rebotando sola");
        }

        [Test]
        public void PrimeroAdvierteYDespuesCastiga()
        {
            Assert.AreEqual(ReaccionGolpe.Advierte, Pelotazo.Reaccion(true, 1));
            Assert.AreEqual(ReaccionGolpe.Castiga, Pelotazo.Reaccion(true, 2));
            Assert.AreEqual(ReaccionGolpe.Castiga, Pelotazo.Reaccion(true, 3));
        }

        [Test]
        public void SiNoVioQuienFueNoHayCastigo()
        {
            Assert.AreEqual(ReaccionGolpe.Pregunta, Pelotazo.Reaccion(false, 5));
        }
    }

    public class ConsecuenciasTests
    {
        [SetUp, TearDown]
        public void Limpiar()
        {
            Consecuencias.Cumplir(Consecuencias.Charco);
            Consecuencias.Cumplir(Consecuencias.Disculpa);
        }

        [Test]
        public void LimpiarElCharcoNoPagaLaDisculpa()
        {
            Consecuencias.Imponer("Pide una disculpa", Consecuencias.Disculpa);
            Assert.IsFalse(Consecuencias.Cumplir(Consecuencias.Charco));
            Assert.IsNotNull(Consecuencias.Pendiente);
            Assert.IsTrue(Consecuencias.Cumplir(Consecuencias.Disculpa));
            Assert.IsNull(Consecuencias.Pendiente);
        }

        [Test]
        public void UnaNuevaNoBorraLaQueFaltaCumplir()
        {
            Consecuencias.Imponer("Limpia el charco", Consecuencias.Charco);
            Assert.IsFalse(Consecuencias.Imponer("Pide una disculpa", Consecuencias.Disculpa));
            Assert.AreEqual("Limpia el charco", Consecuencias.Pendiente);
        }
    }
}
