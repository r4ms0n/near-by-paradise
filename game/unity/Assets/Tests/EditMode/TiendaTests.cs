using System.Linq;
using NUnit.Framework;
using UnityEngine;

namespace Nbp.Tests
{
    /// La tienda de doña Teófila y el límite del mapa.
    public class TiendaTests
    {
        [TestCase(6.9f, 1, false)]
        [TestCase(7f, 1, true)]
        [TestCase(19.9f, 6, true)]
        [TestCase(20f, 3, false)]
        [TestCase(12f, 7, false)]
        [TestCase(12f, 8, true)]
        public void AbreDeLunesASabado(float hora, int dia, bool abierta) => Assert.AreEqual(abierta, Teofila.Abierto(hora, dia));

        [Test]
        public void LoQueSeCompraLlegaALaBolsa()
        {
            var h = new Higiene { bolso = 1 };
            var m = new Mandado();
            foreach (var a in Surtido.EnVenta) { Assert.IsNull(Surtido.PorQueNo(a, h, m)); Surtido.Dar(a, h, m); }
            Assert.AreEqual(1 + Surtido.PorPaquete, h.bolso);
            Assert.AreEqual(1, m.rollos);
            Assert.AreEqual(Mandado.UsosJabon, m.jabon);
        }

        [Test]
        public void LaBolsaTieneTope()
        {
            var h = new Higiene { bolso = Mandado.TopeToallas - 1 };
            var m = new Mandado { rollos = Mandado.TopeRollos, jabon = Mandado.TopeJabon };
            foreach (var a in Surtido.EnVenta) Assert.IsNotNull(Surtido.PorQueNo(a, h, m), a.id);
        }

        [Test]
        public void LosDulcesSeEncuentranPorSuNombre()
        {
            foreach (var p in Menu.Dulces) Assert.AreSame(p, Menu.Por(p.id));
            Assert.IsEmpty(Menu.Dulces.Select(p => p.id).Intersect(Menu.EnVenta.Select(p => p.id)));
        }

        [Test]
        public void ElMapaTermina()
        {
            var mapa = new RectZona(new Vector2(-41, -50), new Vector2(41, 28));
            Assert.IsTrue(LimiteMapa.Adentro(mapa, new Vector3(0, 0, -34)));
            Assert.IsFalse(LimiteMapa.Adentro(mapa, new Vector3(60, 0, 0)));
            Assert.IsFalse(LimiteMapa.Adentro(mapa, new Vector3(0, -9, 0)));
        }

        [TestCase("calle_1")]
        [TestCase("callejon_2")]
        [TestCase("tienda")]
        public void AfueraNoHayNinos(string sala) => Assert.IsFalse(Ocupacion.HayNinos(Ocupacion.En(sala, 10.6f, false)));
    }
}
