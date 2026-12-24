using System.Linq;
using NUnit.Framework;
using UnityEngine;

namespace Nbp.Tests
{
    /// Lo que salió de la revisión del 23 de diciembre: manijas, torniquetes, llave de emergencia y el color de cada quien.
    public class RevisionTests
    {
        [Test]
        public void LaManoVaALaManijaDelLadoDeLaMaestra()
        {
            // hoja de 96 cm con la bisagra en el origen, a lo largo de +x; la palanca sale 5 cm por cada lado
            var hoja = new Bounds(new Vector3(0.48f, 0f, 0f), new Vector3(0.96f, 2.1f, 0.15f));
            var afuera = Puerta.PuntoManija(hoja, new Vector3(0.5f, 0f, -1f));
            var adentro = Puerta.PuntoManija(hoja, new Vector3(0.5f, 0f, 1f));
            Assert.Greater(afuera.x, 0.75f, "la palanca va en la orilla contraria a la bisagra");
            Assert.Less(afuera.x, 0.96f);
            Assert.AreEqual(-0.05f, afuera.y, 0.001f, "a un metro del piso");
            Assert.Less(afuera.z, 0f);
            Assert.Greater(adentro.z, 0f);
        }

        [Test]
        public void LaManijaTambienSaleBienSiLaHojaCorreHaciaElOtroLado()
        {
            var hoja = new Bounds(new Vector3(0f, 0f, -0.40f), new Vector3(0.10f, 0.84f, 0.80f));
            var p = Puerta.PuntoManija(hoja, new Vector3(1f, 0f, 0f));
            Assert.Less(p.z, -0.7f);
            Assert.Greater(p.x, 0f);
        }

        [Test]
        public void ElTorniqueteDaUnTercioDeVueltaYNoRegresaSolo()
        {
            Assert.AreEqual(0f, Torniquete.Giro(-0.6f), 0.01f);
            Assert.AreEqual(120f, Torniquete.Giro(0.6f), 0.01f);
            float antes = -1f;
            for (float d = -0.5f; d < 0.5f; d += 0.05f) { Assert.GreaterOrEqual(Torniquete.Giro(d), antes); antes = Torniquete.Giro(d); }
        }

        [Test]
        public void LaLlaveDeEmergenciaSoloEsDeQuienEstaNadando()
        {
            Assert.IsTrue(LlaveEmergencia.Toca(1, 9.7f, false), "el grupo 1 está en natación");
            Assert.IsTrue(LlaveEmergencia.Toca(1, 9.2f, false), "y la puede pedir un poco antes");
            Assert.IsFalse(LlaveEmergencia.Toca(1, 12f, false), "ya acabaron");
            Assert.IsFalse(LlaveEmergencia.Toca(1, 9.7f, true), "en fin de semana no hay natación");
            for (int g = 2; g <= Agenda.Grupos; g++)
                for (float h = 7f; h < 15f; h += 0.25f) Assert.IsFalse(LlaveEmergencia.Toca(g, h, false), $"el grupo {g} no nada");
        }

        [Test]
        public void CadaPersonaHablaConSuColor()
        {
            var gente = new[] { "Selene", "Miranda", "Yunina", "Diana", "Ivette", "Directora", "Intendenta", "Juana", "Doña Teófila" };
            Assert.AreEqual(gente.Length, gente.Select(Graficos.ColorDe).Distinct().Count());
            foreach (var g in gente) Assert.Greater(Graficos.ColorDe(g).grayscale, 0.45f, $"el nombre de {g} se tiene que leer sobre lo oscuro");
        }
    }
}
