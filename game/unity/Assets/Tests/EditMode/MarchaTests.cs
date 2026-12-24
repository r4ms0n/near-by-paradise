using NUnit.Framework;
using UnityEngine;

namespace Nbp.Tests
{
    /// La caminata: los pies van con lo que avanza el cuerpo.
    public class MarchaTests
    {
        [Test]
        public void MasRapidoEsPasoMasLargo()
        {
            float antes = 0f;
            foreach (float v in new[] { 0.4f, 0.8f, 1.3f, 2.0f, 3.0f })
            {
                float a = Marcha.Apertura(v, 0.78f, 1f, out _);
                Assert.GreaterOrEqual(a, antes);
                antes = a;
            }
        }

        [Test]
        public void UnNinoCorreAntesQueUnaMaestra()
        {
            Marcha.Apertura(2.3f, 0.45f, 1f, out float nino);
            Marcha.Apertura(1.4f, 0.78f, 1f, out float maestra);
            Assert.Greater(nino, 0.8f);
            Assert.AreEqual(0f, maestra, 1e-3f);
        }

        [Test]
        public void ElPiePisaPlanoYLaRodillaDoblaAlVolar()
        {
            var apoyo = Marcha.Pierna(Mathf.PI * 0.95f, 25f, 0f, 1f);
            var vuelo = Marcha.Pierna(Mathf.PI * 1.85f, 25f, 0f, 1f);
            Assert.AreEqual(0f, apoyo.pie, 0.5f);
            Assert.Less(apoyo.rodilla, 25f);
            Assert.Greater(vuelo.rodilla, 40f);
        }

        /// Con piernas de 0.8 m: mientras pisa, el pie se queda en su lugar aunque el cuerpo avance.
        [TestCase(0.9f)]
        [TestCase(1.3f)]
        public void ElPieQuePisaNoPatina(float v)
        {
            const float largo = 0.8f;
            float a = Marcha.Apertura(v, largo, 1f, out float corre), ciclo = Marcha.Ciclo(a, largo, corre), patina = 0f, avanza = 0f;
            float Pie(float u)
            {
                var (m, r, _) = Marcha.Pierna(Mathf.PI * 0.5f + u * Mathf.PI * 2f, a, corre, 1f);
                return largo * 0.5f * (Mathf.Sin(m * Mathf.Deg2Rad) + Mathf.Sin((m - r) * Mathf.Deg2Rad)) + u * ciclo;
            }
            for (float u = 0.02f; u < 0.46f; u += 0.01f) { patina += Mathf.Abs(Pie(u + 0.01f) - Pie(u)); avanza += 0.01f * ciclo; }
            Assert.Less(patina / avanza, 0.15f);
        }

        /// El pie se posa y la cadera no brinca al cambiar de pie. velocidad y largo de pierna de una maestra y de un niño corriendo.
        [TestCase(1.25f, 0.80f, 0.40f)]
        [TestCase(2.30f, 0.45f, 0.60f)]
        public void LaPisadaNoAzota(float v, float largo, float masRapido)
        {
            float a = Marcha.Apertura(v, largo, 1f, out float corre), dura = Marcha.Ciclo(a, largo, corre) / v, paso = 1f / 600f, cae = 0f, salto = 0f;
            float Fase(float u) => Mathf.PI * 0.5f + u * Mathf.PI * 2f;
            for (float u = 0.95f; u < 1f - paso; u += paso)
                cae = Mathf.Max(cae, (Marcha.Pie(Fase(u), a, corre, 1f).alto - Marcha.Pie(Fase(u + paso), a, corre, 1f).alto) * largo / (paso * dura));
            for (float u = 0f; u < 1f; u += paso)
                salto = Mathf.Max(salto, Mathf.Abs(Marcha.Cadera(Fase(u + paso), a, corre) - Marcha.Cadera(Fase(u), a, corre)) * largo);
            Assert.Less(cae, masRapido);
            Assert.Less(salto, 0.001f);
        }

        [Test]
        public void ArrancaYFrenaPocoAPoco()
        {
            Assert.Less(Marcha.Velocidad(0f, 1.3f, 10f, 0f, 0.033f), 0.3f);
            float cerca = Marcha.Velocidad(1.3f, 1.3f, 0.02f, 0f, 10f), lejos = Marcha.Velocidad(1.3f, 1.3f, 5f, 0f, 10f);
            Assert.Less(cerca, lejos);
            Assert.Greater(cerca, 0.1f);                       // no se queda a medio camino
            Assert.Less(Marcha.Velocidad(1.3f, 1.3f, 5f, 120f, 10f), 0.6f);
        }
    }
}
