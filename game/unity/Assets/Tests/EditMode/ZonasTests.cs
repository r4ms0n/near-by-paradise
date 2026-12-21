using NUnit.Framework;
using UnityEngine;

namespace Nbp.Tests
{
    public class ZonasTests
    {
        static readonly RectZona Banos = new(new Vector2(20, -6), new Vector2(50, 8));

        [Test]
        public void DentroDeLaZonaLaDistanciaEsCero()
        {
            Assert.AreEqual(0f, Banos.Distancia(new Vector2(30, 0)));
            Assert.IsTrue(Banos.Contiene(new Vector2(20, -6)), "el borde cuenta");
        }

        [Test]
        public void LaDistanciaSeMideAlBordeMasCercano()
        {
            Assert.AreEqual(5f, Banos.Distancia(new Vector2(15, 0)), 1e-4f);
            Assert.AreEqual(5f, Banos.Distancia(new Vector2(53, 12)), 1e-4f, "en diagonal desde la esquina (3, 4, 5)");
        }

        [Test]
        public void ElRectanguloSeOrdenaSoloAunqueLasEsquinasVenganAlReves()
        {
            // Blender exporta z al revés que Unity: las esquinas pueden llegar invertidas
            var r = RectZona.Desde(new Vector3(50, 0, 8), new Vector3(20, 0, -6));
            Assert.AreEqual(Banos.min, r.min);
            Assert.AreEqual(Banos.max, r.max);
        }

        [Test]
        public void SeCargaAlAcercarseYSeDescargaAlAlejarse()
        {
            Assert.AreEqual(AccionZona.Cargar, Zonas.Decidir(9f, cargada: false, radioCarga: 10f, radioDescarga: 16f));
            Assert.AreEqual(AccionZona.Nada, Zonas.Decidir(12f, cargada: false, 10f, 16f), "todavía lejos");
            Assert.AreEqual(AccionZona.Descargar, Zonas.Decidir(17f, cargada: true, 10f, 16f));
        }

        [Test]
        public void EnElBordeNoSeCargaYDescargaSinParar()
        {
            // entre los dos radios no cambia nada, esté cargada o no
            Assert.AreEqual(AccionZona.Nada, Zonas.Decidir(13f, cargada: true, 10f, 16f));
            Assert.AreEqual(AccionZona.Nada, Zonas.Decidir(13f, cargada: false, 10f, 16f));
        }

        [Test]
        public void UnRadioDeDescargaMenorQueElDeCargaSeCorrige()
        {
            Assert.AreEqual(AccionZona.Nada, Zonas.Decidir(9f, cargada: true, radioCarga: 10f, radioDescarga: 5f));
        }

        [Test]
        public void GanaLaSalaMasPequenaCuandoEstanEncimadas()
        {
            var salas = new[]
            {
                new RectZona(new Vector2(-56, -50), new Vector2(56, 50)),   // todo el kinder
                new RectZona(new Vector2(30, -6), new Vector2(40, 8)),      // baño de niñas
            };
            Assert.AreEqual(1, Zonas.SalaEn(salas, new Vector2(35, 0)));
            Assert.AreEqual(0, Zonas.SalaEn(salas, new Vector2(0, 0)));
            Assert.AreEqual(-1, Zonas.SalaEn(salas, new Vector2(100, 0)));
        }
    }
}
