using System.Linq;
using NUnit.Framework;

namespace Nbp.Tests
{
    public class TravesurasTests
    {
        [Test]
        public void EstanLasVeintiunaConSuPaginaYSuFrase()
        {
            CollectionAssert.AreEqual(Enumerable.Range(21, 21), Jugadas.Todas.Select(j => j.numero));
            foreach (var j in Jugadas.Todas)
            {
                Assert.That(j.pagina, Is.InRange(1, 4), j.id);
                Assert.IsTrue(Frases.Por.ContainsKey(j.frase), $"{j.id}: falta «{j.frase}»");
            }
        }

        [Test]
        public void NadieLasDescubreConNinosEnEseCuarto()
        {
            foreach (var j in Jugadas.Todas.Where(j => j.hora > 0f))
                foreach (var que in new[] { EstadoPapel.Pipi, EstadoPapel.Popo })
                {
                    float hora = Jugadas.Proxima(j, 24f + 0.1f, que) % 24f;
                    var salas = j.lugar == "su salón" ? new[] { "salon_1", "salon_2", "salon_3", "salon_4" } : j.lugar == "la junta" || j.lugar == "la sala de maestras" ? new[] { "junta" } : j.lugar == "la cafetería" ? new[] { "comedor" } : j.lugar == "el baño" ? new[] { "banos_maestras" } : new[] { "direccion" };
                    foreach (var s in salas) Assert.IsFalse(Ocupacion.HayNinos(Ocupacion.En(s, hora, false)), $"{j.id} a las {hora:F2} en {s}");
                }
        }

        [Test]
        public void LasDelSalonYLaJuntaSeDescubrenConSuDuenaAhi()
        {
            foreach (var j in Jugadas.Todas.Where(j => j.lugar == "su salón"))
                foreach (var que in new[] { EstadoPapel.Pipi, EstadoPapel.Popo })
                    for (int g = 1; g <= 4; g++) Assert.AreEqual("salon_" + g, Agenda.Maestra(g, Jugadas.Proxima(j, 24.1f, que) % 24f, false), j.id);
            foreach (var j in Jugadas.Todas.Where(j => j.lugar == "la junta"))
                for (int g = 1; g <= 4; g++) Assert.AreEqual("junta", Agenda.Maestra(g, j.hora, false), j.id);
        }

        [Test]
        public void EsperaASuHoraYNoCaeEnFinDeSemana()
        {
            var bolsa = Jugadas.Por(Jugadas.Bolsa);
            Assert.AreEqual(24f + 13.70f, Jugadas.Proxima(bolsa, 24f + 9f, EstadoPapel.Pipi), 0.001f);
            Assert.Less(Jugadas.Proxima(bolsa, 24f + 9f, EstadoPapel.Popo), 24f + 13.70f, "lo café huele y se descubre antes");
            Assert.AreEqual(8 * 24f + 13.70f, Jugadas.Proxima(bolsa, 5 * 24f + 15f, EstadoPapel.Pipi), 0.001f, "del viernes en la tarde al lunes");
        }

        [Test]
        public void LoCafeValeMasYElPapelMenos()
        {
            var j = Jugadas.Por(Jugadas.Bolsa);
            Assert.Greater(Jugadas.Puntos(j, EstadoPapel.Popo, false), Jugadas.Puntos(j, EstadoPapel.Pipi, false));
            Assert.Less(Jugadas.Puntos(j, EstadoPapel.Popo, true), Jugadas.Puntos(j, EstadoPapel.Pipi, false));
        }

        [Test]
        public void ConDosComidasMalasYaNoAlcanzanLosCubiculos()
        {
            int pastel = Jugadas.Comensales(Jugadas.Por(Jugadas.Pastel)), agua = Jugadas.Comensales(Jugadas.Por(Jugadas.Garrafon));
            Assert.AreEqual(0, Jugadas.NoLlegan(pastel));
            Assert.Greater(Jugadas.NoLlegan(pastel + agua), 0);
        }

        [Test]
        public void ElVomitoSeContagiaCadaVezMenosYSeAcaba()
        {
            for (int k = 1; k < 8; k++) Assert.LessOrEqual(Asco.Contagio(k + 1), Asco.Contagio(k));
            Assert.AreEqual(0f, Asco.Contagio(8));
            Assert.Greater(Asco.LeGana(EstadoPapel.Popo, true), Asco.LeGana(EstadoPapel.Popo, false));
            Assert.Greater(Asco.LeGana(EstadoPapel.Popo, false), Asco.LeGana(EstadoPapel.Pipi, false));
            Assert.Less(Asco.LeGana(EstadoPapel.Popo, true), 1f);
        }

        [Test]
        public void DespuesDeVomitarYaNoDuelePeroDaHambre()
        {
            var d = new Digestion { comida = 60f, riesgo = 80f };
            d.Devolver();
            Assert.AreEqual(25f, d.comida);
            Assert.AreEqual(20f, d.riesgo);
        }

        [Test]
        public void LasManosSuciasYLaMalaFamaDelatan()
        {
            Assert.IsFalse(Jugadas.LaCulpan(0.4, false, 0, 1f));
            Assert.IsTrue(Jugadas.LaCulpan(0.4, true, 0, 1f));
            Assert.IsTrue(Jugadas.LaCulpan(0.35, false, 3, 1f));
            Assert.IsFalse(Jugadas.LaCulpan(0.35, false, 0, 1f));
            Assert.IsFalse(Jugadas.LaCulpan(0.0, true, 3, 0f));
            Assert.IsTrue(Jugadas.LaCulpan(0.9, false, 0, 1f, pista: true), "con su labial ahí tirado, casi seguro");
            Assert.IsFalse(Jugadas.LaCulpan(0.2, false, 0, 1f), "sin pista y con las manos limpias, rara vez");
        }

        [Test]
        public void LasPuestasSiguenAhiAlVolverAAbrirElJuego()
        {
            var e = new Expediente { cochina = 40, foto = 3, enfermas = 5 };
            e.paginas.Add(2);
            e.Molestar(4);
            e.trampas.Add(new Trampa { id = Jugadas.Olla, que = EstadoPapel.Popo, cuando = 35.1f, pista = true, cayo = new UnityEngine.Vector3(1f, 2f, 3f), taza = "x" });
            var otra = UnityEngine.JsonUtility.FromJson<Expediente>(UnityEngine.JsonUtility.ToJson(e));
            Assert.AreEqual(1, otra.trampas.Count);
            Assert.AreEqual(Jugadas.Olla, otra.trampas[0].id);
            Assert.AreEqual(35.1f, otra.trampas[0].cuando, 0.001f);
            Assert.AreEqual("", otra.trampas[0].autor);
            Assert.IsTrue(otra.trampas[0].pista);
            Assert.AreEqual(3f, otra.trampas[0].cayo.z);
            Assert.AreEqual("x", otra.trampas[0].taza);
            Assert.AreEqual((40, 3, 5, 1), (otra.cochina, otra.foto, otra.enfermas, otra.Contra(4)));
            // una partida guardada antes de que existieran
            var vieja = UnityEngine.JsonUtility.FromJson<Expediente>("{\"dinero\":70}");
            Assert.AreEqual(0, vieja.trampas.Count);
            Assert.AreEqual(1, vieja.Molestar(2));
        }

        [Test]
        public void NadieCaeEnSuPropiaTravesura()
        {
            foreach (var j in Jugadas.Todas) for (int yo = 1; yo <= 4; yo++) if (j.quien != Jugadas.Victima.Duena) Assert.AreNotEqual(yo, Jugadas.Grupo(j, 0, yo), $"{j.id} jugando con {yo}");
        }

        [Test]
        public void ElExpedienteLasRecuerda()
        {
            var e = new Expediente();
            Assert.IsFalse(e.SabeLa(1));
            e.paginas.Add(1);
            Assert.IsFalse(e.SabeLa(1), "la hoja sin el manual no se entiende");
            e.malicia = Manual.Cochina;
            Assert.IsTrue(e.SabeLa(1));
            Assert.IsTrue(e.Cometer(Jugadas.Bolsa, 15));
            Assert.IsFalse(e.Cometer(Jugadas.Bolsa, 15));
            Assert.AreEqual(30, e.cochina);
            for (int k = 1; k <= Jugadas.Paciencia; k++) Assert.AreEqual(k, e.Molestar(2));
            foreach (var j in Jugadas.Todas) e.Cometer(j.id, 0);
            Assert.IsTrue(e.Tiene(Medallas.Mayor));
        }
    }
}
