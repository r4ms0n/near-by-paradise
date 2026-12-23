using NUnit.Framework;

namespace Nbp.Tests
{
    public class PozoTests
    {
        [Test]
        public void LaAlarmaVaciaYSoloElBotonLlena()
        {
            var n = new Niveles();
            var t = new Tinacos();
            n.Vaciar(0.6f); n.Vaciar(0.6f);
            Assert.AreEqual(0f, n.alberca);
            Assert.IsFalse(n.SePuedeNadar);
            n.Avanzar(5f, true, t);
            Assert.AreEqual(0f, n.alberca, "sola no se llena");
            Assert.IsTrue(n.Llenar());
            n.Avanzar(Niveles.LlenarAlberca / 2f, true, t);
            Assert.AreEqual(0.5f, n.alberca, 0.01f);
            n.Avanzar(1f, false, t);
            Assert.AreEqual(0.5f, n.alberca, 0.01f, "sin corriente se queda a medias");
            n.Avanzar(1f, true, t);
            Assert.AreEqual(1f, n.alberca);
            Assert.IsFalse(n.llenando, "y al llegar arriba se detiene");
            Assert.IsFalse(n.Llenar(), "ya no le cabe");
        }

        [Test]
        public void ElPozoTardaUnaNocheEnBajarYOtraEnSubirYGastaTinaco()
        {
            var n = new Niveles { p2Abierta = true };
            var t = new Tinacos { alberca = 100f };
            n.Avanzar(Niveles.MoverPozo * 0.5f, false, t);
            Assert.AreEqual(0.5f, n.pozo, 0.01f);
            n.Avanzar(Niveles.MoverPozo, false, t);
            Assert.AreEqual(0f, n.pozo);
            n.p2Abierta = false;
            n.Avanzar(Niveles.MoverPozo, false, t);
            Assert.AreEqual(1f, n.pozo, 0.001f);
            Assert.AreEqual(100f - Niveles.GastaPozo, t.alberca, 0.5f);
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
        public void ElEspejoSoloSeAtraviesaConLaAlbercaAOscuras()
        {
            Assert.IsTrue(EspejoFalso.Atraviesa(0.3f, 1f));
            Assert.IsFalse(EspejoFalso.Atraviesa(1f, 1f));
            Assert.IsFalse(EspejoFalso.Atraviesa(0.1f, 0.1f), "los dos a oscuras");
        }
    }
}
