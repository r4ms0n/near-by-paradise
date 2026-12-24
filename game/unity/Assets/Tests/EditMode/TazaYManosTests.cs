using NUnit.Framework;

namespace Nbp.Tests
{
    public class AguaTazaTests
    {
        [Test]
        public void ElAguaSubeSeLaTragaElSifonYVuelveASuLugar()
        {
            Assert.AreEqual(AguaTaza.Reposo, AguaTaza.Nivel(0f), 1e-4f);
            Assert.Greater(AguaTaza.Nivel(AguaTaza.Entra), AguaTaza.Reposo);
            Assert.AreEqual(AguaTaza.Vacio, AguaTaza.Nivel(AguaTaza.Seco), 1e-3f);
            Assert.AreEqual(AguaTaza.Reposo, AguaTaza.Nivel(AguaTaza.Lleno), 1e-3f);
        }

        [Test]
        public void ElNivelNoDaBrincos()
        {
            for (float t = 0; t < AguaTaza.Lleno + 1f; t += 0.02f) Assert.Less(System.Math.Abs(AguaTaza.Nivel(t + 0.02f) - AguaTaza.Nivel(t)), 0.008f, $"en {t:F2} s");
        }

        [Test]
        public void ElRemolinoSeApagaCuandoYaNoHayAgua()
        {
            Assert.Greater(AguaTaza.Giro(1.5f), 0.9f);
            Assert.AreEqual(0f, AguaTaza.Giro(AguaTaza.Seco + 0.1f));
        }

        [Test]
        public void LaTazaEsMasAnchaArriba() => Assert.Greater(AguaTaza.Seccion(0.39f).x, AguaTaza.Seccion(0.22f).x * 2f);
    }

    public class DelacionTests
    {
        [Test]
        public void ConLasManosLimpiasNadieSeDaCuenta()
        {
            Assert.AreEqual(0f, Delacion.PorSegundo(0f, 0.5f, true));
            Assert.AreEqual(0f, Delacion.PorSegundo(0.02f, Gente.MaestrosYNinos));
        }

        [Test]
        public void VerlasDelataMasQueOlerlasYDeCercaMasQueDeLejos()
        {
            Assert.Greater(Delacion.PorSegundo(0.5f, 2f, true), Delacion.PorSegundo(0.5f, 2f, false));
            Assert.Greater(Delacion.PorSegundo(0.5f, 1f, true), Delacion.PorSegundo(0.5f, 4f, true));
        }

        [Test]
        public void AunqueNoLaVeanLaDelataElOlorYAMasMugreLlegaMasLejos()
        {
            Assert.Greater(Delacion.PorSegundo(1f, 3f, false), 0f);
            Assert.AreEqual(0f, Delacion.PorSegundo(0.1f, 3f, false));
        }

        [Test]
        public void SinGenteNoHayQuienLaDelate() => Assert.AreEqual(0f, Delacion.PorSegundo(1f, Gente.Nadie));
    }
}
