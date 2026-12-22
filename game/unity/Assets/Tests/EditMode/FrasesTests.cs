using System.IO;
using System.Linq;
using NUnit.Framework;

namespace Nbp.Tests
{
    public class FrasesTests
    {
        [Test]
        public void SalenTodasAntesDeRepetirYNuncaDosVecesSeguidas()
        {
            var azar = new System.Random(5);
            int n = Frases.Por["ivette-sucio"].Length;
            string antes = null;
            for (int vuelta = 0; vuelta < 6; vuelta++)
            {
                var ids = Enumerable.Range(0, n).Select(_ => Frases.Siguiente("ivette-sucio", azar).id).ToArray();
                Assert.AreEqual(n, ids.Distinct().Count());
                Assert.AreNotEqual(antes, ids[0]);
                antes = ids[^1];
            }
        }

        [Test]
        public void CadaPersonajeTieneSusPropiasFrasesDeAsco()
        {
            foreach (var que in new[] { "papel", "sucio", "embarrada", "tapada" })
            {
                Assert.GreaterOrEqual(Frases.Por["ivette-" + que].Length, 3);
                Assert.IsEmpty(Frases.Por["ivette-" + que].Intersect(Frases.Por["intendenta-" + que]));
            }
        }

        [Test]
        public void ElGuionTraeTodasLasFrasesConSuNombreDeArchivo()
        {
            var guion = File.ReadAllText("../../docs/juego-guion-voces.md");
            foreach (var f in Frases.Por)
                for (int i = 0; i < f.Value.Length; i++)
                    StringAssert.Contains($"| `{Frases.Id(f.Key, i)}` | {f.Value[i]} |", guion);
        }
    }
}
