using System.Linq;
using NUnit.Framework;
using UnityEngine;

namespace Nbp.Tests
{
    public class SalpicadoTests
    {
        [Test]
        public void SalpicaParejoAlrededorYCasiTodoAbajoOAMediaAltura()
        {
            var d = Salpicado.Direcciones(34, new System.Random(3));
            Assert.AreEqual(34, d.Count);
            foreach (var v in d) Assert.AreEqual(1f, v.magnitude, 1e-3f);
            for (int c = 0; c < 4; c++)
                Assert.GreaterOrEqual(d.Count(v => Mathf.FloorToInt(Mathf.Repeat(Mathf.Atan2(v.x, v.z) * Mathf.Rad2Deg, 360f) / 90f) == c), 4, "cuadrante " + c);
            Assert.Less(d.Count(v => v.y > 0.35f), 6);
            Assert.Greater(d.Count(v => v.y < -0.4f), 8);
        }
    }

    public class JuanaTests
    {
        [Test]
        public void AtiendeEntreSemanaDeSieteYMediaACuatro()
        {
            Assert.IsTrue(Juana.LeToca(8f, false));
            Assert.IsFalse(Juana.LeToca(16.1f, false));
            Assert.IsFalse(Juana.LeToca(7f, false));
            Assert.IsFalse(Juana.LeToca(11f, true));
        }
    }

    public class TinacosTests
    {
        [Test]
        public void ElUsoLosVaciaYLaBombaLosLlena()
        {
            var t = new Tinacos { banos = 30f, alberca = 50f };
            t.Avanzar(6f, 6f, bomba: false, filtro: true);
            Assert.AreEqual(6f, t.banos, 0.01f);
            Assert.AreEqual(50f, t.alberca, 0.01f, "los niños no gastan el de la alberca");
            t.Gastar(Tinacos.Banos, 20f);
            Assert.IsFalse(t.Hay(Tinacos.Banos));
            Assert.IsTrue(t.Hay(Tinacos.Alberca));
            t.Avanzar(0.5f, 0f, bomba: true, filtro: true);
            Assert.AreEqual(Tinacos.BombaPorHora / 2f, t.banos, 0.01f);
        }

        [Test]
        public void SabeCuandoYaNoCabeMas()
        {
            var t = new Tinacos { banos = 30f, alberca = 90f };
            t.Avanzar(0.5f, 0f, true, true);
            Assert.IsFalse(t.Llenos);
            t.Avanzar(1f, 0f, true, true);
            Assert.IsTrue(t.Llenos);
            Assert.AreEqual(100f, t.banos, 0.01f);
        }

        [Test]
        public void ConLaLlaveDePasoCerradaNiSaleNiEntraAgua()
        {
            var t = new Tinacos { banos = 50f, alberca = 50f };
            t.Girar(Tinacos.Banos);
            Assert.IsFalse(t.Hay(Tinacos.Banos));
            t.Avanzar(5f, 5f, true, true);
            Assert.AreEqual(50f, t.banos, 0.01f);
            Assert.AreEqual(100f, t.alberca, 0.01f);
            Assert.IsTrue(t.Llenos, "el cerrado no cuenta: si no, la bomba no se apagaría nunca");
            t.Girar(Tinacos.Banos);
            Assert.IsTrue(t.Hay(Tinacos.Banos));
        }

        [Test]
        public void LavarElFiltroAclaraYGastaAgua()
        {
            var t = new Tinacos { turbia = 0.5f, alberca = 50f };
            t.LavarFiltro();
            Assert.AreEqual(0.5f - Tinacos.LavadoAclara, t.turbia, 0.001f);
            Assert.AreEqual(50f - Tinacos.LavadoGasta, t.alberca, 0.001f);
        }

        [Test]
        public void SinFiltroLaAlbercaSeEnturbiaYConElSeAclara()
        {
            var t = new Tinacos();
            t.Avanzar(15f, 0f, false, filtro: false);
            Assert.AreEqual(0.5f, t.turbia, 0.01f);
            t.Avanzar(8f, 0f, false, filtro: true);
            Assert.AreEqual(0f, t.turbia, 0.01f);
        }

        [Test]
        public void CadaZonaTieneSuTinaco()
        {
            Assert.AreEqual(Tinacos.Alberca, Tinacos.DeZona("alberca"));
            Assert.AreEqual(Tinacos.Banos, Tinacos.DeZona("banos"));
            Assert.AreEqual(Tinacos.Banos, Tinacos.DeZona("biblioteca"));
        }
    }

    public class EnergiaTests
    {
        [SetUp, TearDown]
        public void Normal() => Energia.Normal();

        [Test]
        public void ArrancaTodoPrendidoMenosLaBomba()
        {
            foreach (var c in Energia.Circuitos) Assert.AreEqual(c != Energia.Bomba, Energia.Hay(c), c);
            Assert.IsEmpty(Energia.PorPrender);
        }

        [Test]
        public void SinElGeneralNoHayNadaPeroLosBotonesSiguenComoEstaban()
        {
            Energia.Poner(Energia.General, false);
            foreach (var c in Energia.Circuitos) Assert.IsFalse(Energia.Hay(c), c);
            Assert.IsTrue(Energia.Arriba("salones"));
            Energia.Poner(Energia.General, true);
            Assert.IsTrue(Energia.Hay("salones"));
        }

        [Test]
        public void AlCerrarSeApaganLosEdificiosYLaIntendentaSabeQuePrender()
        {
            Energia.CerrarEdificios();
            Assert.IsFalse(Energia.Hay("biblioteca"));
            Assert.IsTrue(Energia.Hay(Energia.Faroles));
            Assert.IsTrue(Energia.Hay(Energia.Camaras));
            Energia.Poner(Energia.General, false);
            var lista = Energia.PorPrender;
            Assert.AreEqual(Energia.General, lista[0], "primero el general");
            CollectionAssert.DoesNotContain(lista, Energia.Bomba);
            foreach (var c in lista) Energia.Poner(c, true);
            Assert.IsEmpty(Energia.PorPrender);
        }

        [Test]
        public void SeGuardaYSeRestaura()
        {
            Energia.Poner(Energia.Timbre, false);
            var lista = Energia.Cortados;
            Energia.Normal();
            Energia.Restaurar(lista);
            Assert.IsFalse(Energia.Hay(Energia.Timbre));
        }
    }

    public class CalderaTests
    {
        [Test]
        public void CalientaPocoAPocoYSeEnfriaMasDespacio()
        {
            var c = new Caldera { nivel = Caldera.Tibia, temperatura = 20f };
            c.Avanzar(1f, true);
            float subio = c.temperatura - 20f;
            Assert.Greater(subio, 0f);
            c.Avanzar(10f, true);
            float tibia = c.temperatura;
            Assert.IsNull(c.AlEntrar, "tibia está rica");
            c.nivel = Caldera.Apagada;
            c.Avanzar(1f, true);
            Assert.Less(tibia - c.temperatura, subio);
            c.Avanzar(20f, true);
            StringAssert.Contains("helada", c.AlEntrar);
        }

        [Test]
        public void EnCalienteBrincaLaValvulaSiNadieLaPurga()
        {
            var c = new Caldera { nivel = Caldera.Caliente };
            bool brinco = false;
            for (int i = 0; i < 40 && !brinco; i++) brinco = c.Avanzar(0.25f, true);
            Assert.IsTrue(brinco);
            Assert.AreEqual(Caldera.Apagada, c.nivel);

            var otra = new Caldera { nivel = Caldera.Caliente };
            for (int i = 0; i < 40; i++) { Assert.IsFalse(otra.Avanzar(0.25f, true)); if (i % 6 == 5) otra.Purgar(); }
            StringAssert.Contains("caldo", otra.AlEntrar);
        }

        [Test]
        public void SinCorrienteNoCalienta()
        {
            var c = new Caldera { nivel = Caldera.Caliente, temperatura = 25f };
            c.Avanzar(5f, corriente: false);
            Assert.Less(c.temperatura, 25f);
        }
    }

    public class AperturaTests
    {
        [Test]
        public void LaIntendentaAbreALasSieteCincuentaEntreSemana()
        {
            Assert.IsFalse(Intendenta.TocaAbrir(7.75f, false));
            Assert.IsTrue(Intendenta.TocaAbrir(7.84f, false));
            Assert.IsFalse(Intendenta.TocaAbrir(7.84f, true));
            Assert.IsFalse(Intendenta.TocaAbrir(12f, false));
        }
    }

    public class GrabadoraTests
    {
        static Grabacion G(int dia, float hora, string que, bool grave = true, float x = 0f) => new() { dia = dia, hora = hora, que = que, grave = grave, punto = new Vector3(x, 0, 0) };

        [Test]
        public void LaMismaEscenaNoSeGrabaDosVeces()
        {
            var g = new Grabadora();
            Assert.IsTrue(g.Grabar(G(1, 10f, "a")));
            Assert.IsFalse(g.Grabar(G(1, 10.05f, "a")));
            Assert.IsTrue(g.Grabar(G(1, 11f, "a")));
            for (int i = 0; i < 30; i++) g.Grabar(G(2, i * 0.5f, "b"));
            Assert.AreEqual(Grabadora.Maximo, g.cinta.Count);
        }

        [Test]
        public void SoloLoGraveLlegaALaDirectoraYUnaVez()
        {
            var g = new Grabadora();
            g.Grabar(G(1, 10f, "timbre", grave: false));
            g.Grabar(G(1, 11f, "cochinada"));
            Assert.AreEqual(1, g.Revisar().Count);
            Assert.AreEqual(0, g.Revisar().Count);
        }

        [Test]
        public void SiSeBorraAntesNoHayPruebaNiQueja()
        {
            var g = new Grabadora();
            g.Grabar(G(1, 11f, "cochinada", x: 5f));
            Assert.IsTrue(g.HayPrueba(new Vector3(5.5f, 0, 0)));
            Assert.IsFalse(g.HayPrueba(new Vector3(9f, 0, 0)));
            g.BorrarTodo();
            Assert.IsFalse(g.HayPrueba(new Vector3(5.5f, 0, 0)));
            Assert.AreEqual(0, g.Revisar().Count);
        }

        [Test]
        public void SeRevisaPorLaMananaYEntreSemana()
        {
            Assert.IsTrue(Grabadora.TocaRevisar(24f + 8f, 24f + 9f));
            Assert.IsFalse(Grabadora.TocaRevisar(24f + 9f, 24f + 20f));
            Assert.IsFalse(Grabadora.TocaRevisar(6 * 24f + 8f, 6 * 24f + 9f));
        }

        [Test]
        public void SeGuardaYSeLeeIgual()
        {
            var g = new Grabadora();
            g.Grabar(G(3, 9.5f, "cochinada", x: 2f));
            var copia = JsonUtility.FromJson<Grabadora>(JsonUtility.ToJson(g));
            Assert.AreEqual("Miércoles 09:30", copia.cinta[0].Cuando);
            Assert.IsTrue(copia.HayPrueba(new Vector3(2f, 0, 0)));
        }

        [Test]
        public void LaCamaraBarreSinPasarseDeSuAngulo()
        {
            float min = 0, max = 0;
            for (float t = 0; t < CamaraSeguridad.Vuelta; t += 0.1f) { min = Mathf.Min(min, CamaraSeguridad.Giro(t)); max = Mathf.Max(max, CamaraSeguridad.Giro(t)); }
            Assert.AreEqual(CamaraSeguridad.Barrido, max, 0.1f);
            Assert.AreEqual(-CamaraSeguridad.Barrido, min, 0.1f);
        }
    }
}
