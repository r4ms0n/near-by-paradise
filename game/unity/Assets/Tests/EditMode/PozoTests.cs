using NUnit.Framework;

namespace Nbp.Tests
{
    public class PozoTests
    {
        [Test]
        public void LaAlarmaVaciaYSoloElBotonLlena()
        {
            var n = new Niveles();
            n.Vaciar(0.6f); n.Vaciar(0.6f);
            Assert.AreEqual(0f, n.alberca);
            Assert.IsFalse(n.SePuedeNadar);
            n.Avanzar(5f, true);
            Assert.AreEqual(0f, n.alberca, "sola no se llena");
            Assert.IsTrue(n.Llenar());
            n.Avanzar(Niveles.LlenarAlberca / 2f, true);
            Assert.AreEqual(0.5f, n.alberca, 0.01f);
            n.Avanzar(1f, false);
            Assert.AreEqual(0.5f, n.alberca, 0.01f, "sin corriente se queda a medias");
            n.Avanzar(1f, true);
            Assert.AreEqual(1f, n.alberca);
            Assert.IsFalse(n.llenando, "y al llegar arriba se detiene");
            Assert.IsFalse(n.Llenar(), "ya no le cabe");
        }

        [Test]
        public void ElPozoTardaUnaNocheEnBajarYOtraEnSubir()
        {
            var n = new Niveles { p2Abierta = true };
            n.Avanzar(Niveles.MoverPozo * 0.5f, false);
            Assert.AreEqual(0.5f, n.pozo, 0.01f);
            n.Avanzar(Niveles.MoverPozo, false);
            Assert.AreEqual(0f, n.pozo);
            n.p2Abierta = false;
            n.Avanzar(Niveles.MoverPozo, false);
            Assert.AreEqual(1f, n.pozo, 0.001f);
        }

        [Test]
        public void ElAireSeAcabaYVuelveEnLaSuperficie()
        {
            var a = new Aire();
            a.Avanzar(Aire.Dura * 0.9f, true);
            Assert.IsFalse(a.SinAire);
            a.Avanzar(Aire.Dura * 0.2f, true);
            Assert.IsTrue(a.SinAire);
            a.Avanzar(Aire.Vuelve, false);
            Assert.IsFalse(a.SinAire);
            Assert.AreEqual(1f, a.Queda, 0.01f);
            Assert.Less(Aire.Oido(14f), Aire.Oido(1f), "mientras más hondo, más apagado se oye");
        }

        [Test]
        public void LaAlbercaYElPozoSonAguasSeparadas()
        {
            var n = new Niveles();
            n.Vaciar(1f);
            n.Avanzar(3f, true);
            Assert.AreEqual(0f, n.alberca);
            Assert.AreEqual(1f, n.pozo, "vaciar la alberca no toca el pozo");
            n.Llenar();
            n.p2Abierta = true;
            n.Avanzar(Niveles.MoverPozo, true);
            Assert.AreEqual(1f, n.alberca, "vaciar el pozo no toca la alberca");
            Assert.AreEqual(0f, n.pozo);
        }

        [Test]
        public void LasCorcherasFlotanLlenasYCuelganVacias()
        {
            for (float u = -1f; u <= 1f; u += 0.1f) Assert.AreEqual(0f, Corcheras.Baja(u, 0f, -2.4f), 1e-4f, "con agua van derechas");
            Assert.AreEqual(0f, Corcheras.Baja(1f, -2.5f, -2.4f), 1e-4f, "de la argolla no se sueltan");
            Assert.AreEqual(-Corcheras.Panza, Corcheras.Baja(0f, -2.5f, -2.4f), 1e-3f, "al centro cuelgan");
            Assert.Greater(Corcheras.Baja(0f, -2.5f, -0.95f), -0.95f, "y no atraviesan el fondo");
            Assert.AreEqual(-0.3f, Corcheras.Baja(0f, -0.3f, -2.4f), 1e-3f, "a media agua, el agua las sostiene");
        }
    }

    public class NatacionTests
    {
        [Test]
        public void LaClaseVaEnOrdenYAcabaAfuera()
        {
            var antes = FaseClase.Ninguna;
            for (float h = PlanNatacion.Empieza; h < PlanNatacion.Empieza + PlanNatacion.Dura; h += 0.01f)
            {
                var f = PlanNatacion.En(h, false);
                Assert.IsTrue(f == antes || f == PlanNatacion.Sigue(antes) || antes == FaseClase.Ninguna, $"a las {h:F2} brincó de {antes} a {f}");
                Assert.IsNotNull(PlanNatacion.Situacion(f));
                Assert.GreaterOrEqual(Frases.Por[PlanNatacion.Situacion(f)].Length, 4);
                antes = f;
            }
            Assert.AreEqual(FaseClase.Salir, antes);
            Assert.AreEqual(FaseClase.Ninguna, PlanNatacion.En(9f, false));
            Assert.AreEqual(FaseClase.Ninguna, PlanNatacion.En(9.8f, true), "el sábado no hay clase");
        }

        [Test]
        public void AlNadarLasRodillasNuncaDoblanAlReves()
        {
            foreach (Estilo e in System.Enum.GetValues(typeof(Estilo)))
                for (float t = 0f; t < 6f; t += 0.03f)
                {
                    var (b, k) = Brazada.Ritmo(e);
                    var p = Brazada.Pose(e, b * t, k * t, 0.5f + 0.5f * UnityEngine.Mathf.Sin(t));
                    Assert.GreaterOrEqual(p.rodillaIzq, -0.01f, $"{e} en {t:F2}");
                    Assert.GreaterOrEqual(p.rodillaDer, -0.01f, $"{e} en {t:F2}");
                    Assert.Less(p.rodillaIzq, 90f);
                    Assert.GreaterOrEqual(p.codoIzq, 0f); Assert.GreaterOrEqual(p.codoDer, 0f);
                }
        }

        [Test]
        public void EnCrolLosBrazosVanAlRevesYSeRespiraDeLado()
        {
            bool respiro = false;
            for (float b = 0f; b < 2f; b += 0.02f)
            {
                var p = Brazada.Pose(Estilo.Crol, b, b * 3f);
                Assert.AreEqual(180f, UnityEngine.Mathf.Abs(UnityEngine.Mathf.DeltaAngle(p.brazoIzqX, p.brazoDerX)), 0.5f);
                respiro |= p.voltea > 50f;
            }
            Assert.IsTrue(respiro);
        }
    }

    public class CierreDeNocheTests
    {
        [TestCase(7f, false)] [TestCase(8f, true)] [TestCase(15.9f, true)] [TestCase(16f, false)] [TestCase(21f, false)]
        public void IvetteSoloEstaEnSuHorario(float hora, bool esta) => Assert.AreEqual(esta, Ivette.LeToca(hora, false));

        [Test]
        public void ElSabadoNoTrabaja() => Assert.IsFalse(Ivette.LeToca(10f, true));

        [Test]
        public void ConLaLuzDeJuntoPrendidaElCuartoOscuroSeAclara()
        {
            float solo = Apagador.Penumbra(0f, 0.1f), conVecino = Apagador.Penumbra(0f, 0.1f, 0.35f, 1f);
            Assert.Greater(conVecino, solo * 1.8f);
            Assert.Greater(solo, 0.05f, "nunca negro parejo");
            Assert.Less(conVecino, 0.75f);
        }
    }
}
