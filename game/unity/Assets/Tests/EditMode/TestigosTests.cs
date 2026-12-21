using NUnit.Framework;
using UnityEngine;

namespace Nbp.Tests
{
    public class TestigosTests
    {
        static Observador Rosi(Vector3 ojos, Vector3 frente) => new Observador
        {
            ojos = ojos, frente = frente, campoVisionGrados = 120f, alcanceVista = 14f, alcanceOido = 24f,
        };

        static EventoTravesura Agua(Vector3 pos) => new EventoTravesura { nombre = "agua", posicion = pos, ruido = 0.6f, visibilidad = 0.9f };

        static (int vista, int oido, int nada) Tirar(Observador o, EventoTravesura e, bool linea, int veces = 2000, int semilla = 7, float sens = 1f)
        {
            var azar = new System.Random(semilla);
            int v = 0, h = 0, n = 0;
            for (int i = 0; i < veces; i++)
            {
                switch (Testigos.Evaluar(o, e, linea, azar, sens))
                {
                    case Deteccion.Visto: v++; break;
                    case Deteccion.Oido: h++; break;
                    default: n++; break;
                }
            }
            return (v, h, n);
        }

        [Test]
        public void ConUnaParedEnMedioNuncaTeVen()
        {
            var r = Tirar(Rosi(Vector3.zero, Vector3.forward), Agua(new Vector3(0, 0, 2)), linea: false);
            Assert.AreEqual(0, r.vista);
            Assert.Greater(r.oido, 0, "a través de la pared sí se puede oír");
        }

        [Test]
        public void ADosMetrosYDeFrenteCasiSiempreTeAtrapan()
        {
            var r = Tirar(Rosi(Vector3.zero, Vector3.forward), Agua(new Vector3(0, 0, 2)), linea: true);
            Assert.Greater(r.vista + r.oido, 2000 * 0.9);
            Assert.Greater(r.vista, 2000 * 0.75);
        }

        [Test]
        public void DeEspaldasNoTeVenPeroTePuedenOir()
        {
            var r = Tirar(Rosi(Vector3.zero, Vector3.forward), Agua(new Vector3(0, 0, -3)), linea: true);
            Assert.AreEqual(0, r.vista);
            Assert.Greater(r.oido, 0);
        }

        [Test]
        public void MuyLejosNadieSeDaCuenta()
        {
            var r = Tirar(Rosi(Vector3.zero, Vector3.forward), Agua(new Vector3(0, 0, 30)), linea: true);
            Assert.AreEqual(2000, r.nada);
        }

        [Test]
        public void DesdeElMostradorHastaElBanoEsRaroPeroPosible()
        {
            // Distancias reales de la biblioteca: Rosi en el mostrador, el baño a ~22 m y con pared.
            var r = Tirar(Rosi(new Vector3(7.4f, 1.9f, -13f), Vector3.back), Agua(new Vector3(-14.8f, 1f, -19.6f)), linea: false);
            Assert.AreEqual(0, r.vista);
            Assert.Greater(r.oido, 0, "a veces sí lo oye: es aleatorio");
            Assert.Less(r.oido, 2000 * 0.08, "pero es raro");
        }

        [Test]
        public void LaSensibilidadDeDireccionAjustaLaFrecuencia()
        {
            var o = Rosi(Vector3.zero, Vector3.forward);
            var e = Agua(new Vector3(0, 0, 8));
            Assert.AreEqual(2000, Tirar(o, e, true, sens: 0f).nada, "sensibilidad 0: nadie se da cuenta");
            Assert.Greater(Tirar(o, e, true, sens: 2f).vista, Tirar(o, e, true, sens: 1f).vista);
        }

        [Test]
        public void MismaSemillaMismoResultado()
        {
            var o = Rosi(Vector3.zero, Vector3.forward);
            var e = Agua(new Vector3(1, 0, 6));
            Assert.AreEqual(Tirar(o, e, true, semilla: 42), Tirar(o, e, true, semilla: 42));
        }
    }
}
