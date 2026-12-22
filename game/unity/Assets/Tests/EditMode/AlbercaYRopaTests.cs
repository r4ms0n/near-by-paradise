using System.Linq;
using NUnit.Framework;
using UnityEngine;

namespace Nbp.Tests
{
    public class AlbercaTests
    {
        static float En(float x) => Alberca.Profundidad(x, 2.5f, 1.05f, 18f, 20.6f);

        [Test]
        public void ElFondoBajaDelLadoDeLosEscalonesAlDelTrampolin()
        {
            Assert.AreEqual(2.5f, En(15f), 1e-4f);
            Assert.AreEqual(1.05f, En(23f), 1e-4f);
            Assert.Less(En(20f), En(19f));
        }

        [Test]
        public void SoloSeEchanClavadosEnLoHondo()
        {
            Assert.IsTrue(Alberca.SePuedeClavar(En(15f)));
            Assert.IsFalse(Alberca.SePuedeClavar(En(22f)));
        }
    }

    public class ApagadorTests
    {
        [Test]
        public void DeDiaQuedaLaClaridadDeLaVentanaYDeNocheCasiNada()
        {
            Assert.Greater(Apagador.Penumbra(1f), Apagador.Penumbra(0f) * 3f);
            Assert.Less(Apagador.Penumbra(1f), 0.6f);
            Assert.Greater(Apagador.Penumbra(0f), 0f);
        }
    }

    public class DvdTests
    {
        [TestCase("videos/mi_cancion-1.mp4", "Mi cancion 1")]
        [TestCase("videos/prueba.mp4", "Prueba")]
        public void ElTituloSaleDelArchivo(string ruta, string esperado) => Assert.AreEqual(esperado, ReproductorDvd.Titulo(ruta));

        [Test]
        public void DespuesDelUltimoDiscoSeQuedaVacio()
        {
            Assert.AreEqual(1, ReproductorDvd.Siguiente(0, 3));
            Assert.AreEqual(-1, ReproductorDvd.Siguiente(2, 3));
        }
    }

    public class PrendaTests
    {
        [Test]
        public void LaRopaDelClosetNoDelataANadie()
        {
            for (int k = 0; k < 10; k++) Assert.IsFalse(Vigilancia.LaAcusan(anonima: true, vista: false, k / 10.0, 2f));
        }

        [Test]
        public void SiLaVieronDejarlaSiLaAcusan() => Assert.IsTrue(Vigilancia.LaAcusan(anonima: true, vista: true, 0.99, 1f));

        [Test]
        public void LoQueNoEsAnonimoCasiSiempreSeSabe()
        {
            Assert.IsTrue(Vigilancia.LaAcusan(false, false, 0.5, 1f));
            Assert.IsFalse(Vigilancia.LaAcusan(false, false, 0.95, 1f));
        }

        [Test]
        public void SeAcuerdaDeLosColores()
        {
            var d = new DatosPrenda();
            Assert.IsFalse(d.Sucia);
            d.Manchar(EstadoPapel.Pipi);
            Assert.AreEqual("amarillo", d.Colores);
            d.Manchar(EstadoPapel.Popo);
            Assert.AreEqual("amarillo y café", d.Colores);
        }
    }

    public class ToallaTests
    {
        [Test]
        public void TardaUnasHorasEnHaberOtra()
        {
            Assert.IsFalse(ToallaSanitaria.YaToca(33f, 32f));
            Assert.IsTrue(ToallaSanitaria.YaToca(35f, 32f));
        }

        [Test]
        public void TieneAlasEnMedioYPuntasCerradas()
        {
            Assert.Greater(ToallaSanitaria.MedioAncho(0f), ToallaSanitaria.MedioAncho(0.6f) * 1.3f);
            Assert.Less(ToallaSanitaria.MedioAncho(1f), 0.002f);
        }
    }

    public class ChorroTests
    {
        [Test]
        public void ElChorroSeAdelgazaAlCaer()
        {
            Assert.AreEqual(0.01f, Chorro.Grosor(0.01f, 0.75f, 0f), 1e-5f);
            Assert.Less(Chorro.Grosor(0.01f, 0.75f, 0.2f), 0.008f);
        }

        [Test]
        public void LaGotaTardaLoQueTardaEnCaer() => Assert.AreEqual(1.95f, Chorro.Caida(1.9f, Chorro.Tarda(1.9f, 1.95f)), 1e-3f);
    }

    public class DisimuloTests
    {
        [Test]
        public void ElSonidoAlcanzaATerminarYLoHechoAparecePorDentroDeLaEscena()
        {
            foreach (Escena e in System.Enum.GetValues(typeof(Escena)))
            {
                var (dura, momento) = Disimulo.Tiempos(e);
                Assert.That(momento, Is.InRange(0.4f, 0.95f));
                Assert.GreaterOrEqual(dura, Sonidos.De(e).length - 0.01f, e.ToString());
            }
        }
    }

    public class SonidosDelCuerpoTests
    {
        /// Cuántas veces cruza el cero por segundo: una medida simple de qué tan agudo suena.
        static float Agudeza(float[] d, int desde, int hasta)
        {
            int n = 0;
            for (int i = desde + 1; i < hasta; i++) if (d[i] >= 0 != d[i - 1] >= 0) n++;
            return n / ((hasta - desde) / 22050f);
        }

        [Test]
        public void LosPedosSonGravesYDistintosEntreSi()
        {
            var todos = Enumerable.Range(0, Sonidos.PedosGenerados).Select(Sonidos.GenerarPedo).ToArray();
            foreach (var d in todos)
            {
                Assert.IsFalse(d.Any(float.IsNaN));
                Assert.Greater(d.Max(Mathf.Abs), 0.05f);
                Assert.Less(Agudeza(d, 0, d.Length), 1500f, "no debe zumbar como chicharra");
            }
            Assert.AreEqual(todos.Length, todos.Select(d => d.Length).Distinct().Count());
        }

        [Test]
        public void ElTaconSuenaSecoEnPisoDuroYSordoEnElPasto()
        {
            float Energia(float[] d, int a, int b) { float s = 0; for (int i = a; i < b && i < d.Length; i++) s += d[i] * d[i]; return s; }
            var duro = Sonidos.GenerarPaso(Superficie.Piso, 0);
            Assert.Greater(Energia(duro, 0, 1100), Energia(duro, 1100, duro.Length) * 2f, "el golpe del tacón va al principio");
            Assert.Greater(Energia(duro, 1700, 2600), 0f, "y luego la punta");
            Assert.Greater(Agudeza(Sonidos.GenerarPaso(Superficie.Azulejo, 0), 60, 700), Agudeza(Sonidos.GenerarPaso(Superficie.Madera, 0), 60, 700), "el azulejo suena más agudo que la madera");
        }

        [Test]
        public void NingunPasoEsIgualAOtro()
        {
            var a = Sonidos.GenerarPaso(Superficie.Piso, 0);
            for (int k = 1; k < Sonidos.VariantesPaso; k++) Assert.IsFalse(a.SequenceEqual(Sonidos.GenerarPaso(Superficie.Piso, k)));
        }
    }
}
