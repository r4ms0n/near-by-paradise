using System.Linq;
using NUnit.Framework;
using UnityEngine;

namespace Nbp.Tests
{
    public class RutasTests
    {
        [Test]
        public void SinEstorbosLlegaDerecho()
        {
            var r = Rutas.Buscar(Vector3.zero, new Vector3(3f, 0, 0), _ => true);
            Assert.AreEqual(1, r.Count);
            Assert.AreEqual(3f, r[0].x, Rutas.Celda);
        }

        [Test]
        public void RodeaUnEstante()
        {
            // un estante de 4 m atravesado entre los dos puntos
            bool Libre(Vector3 p) => !(p.x > 1.2f && p.x < 1.9f && Mathf.Abs(p.z) < 2f);
            var r = Rutas.Buscar(Vector3.zero, new Vector3(3f, 0, 0), Libre);
            Assert.Greater(r.Max(p => Mathf.Abs(p.z)), 1.9f);
            Assert.Less(Vector3.Distance(r[^1], new Vector3(3f, 0, 0)), Rutas.Celda * 1.5f);
            var antes = Vector3.zero;
            foreach (var p in r)
            {
                for (float t = 0; t <= 1f; t += 0.05f) Assert.IsTrue(Libre(Vector3.Lerp(antes, p, t)), "no atraviesa el estante");
                antes = p;
            }
        }

        [Test]
        public void SiElPuntoEstaPegadoALaParedSeQuedaCerca()
        {
            var r = Rutas.Buscar(Vector3.zero, new Vector3(3f, 0, 0), p => p.x < 2.5f && Mathf.Abs(p.z) < 4f);
            Assert.AreEqual(2.4f, r[^1].x, Rutas.Celda);
        }
    }
}
