using NUnit.Framework;
using UnityEngine;

namespace Nbp.Tests
{
    public class HigieneTests
    {
        static Higiene En(float inicio = 0f) => new() { inicio = inicio };

        [Test]
        public void ElPeriodoDuraCuatroDiasYRegresa()
        {
            var h = En(48f);
            Assert.IsFalse(h.EnPeriodo(47f));
            Assert.IsTrue(h.EnPeriodo(48f));
            Assert.IsTrue(h.EnPeriodo(48f + 95f));
            Assert.IsFalse(h.EnPeriodo(48f + 97f));
            Assert.IsTrue(h.EnPeriodo(48f + Higiene.Ciclo + 1f));
            Assert.AreEqual(8f, h.Faltan(40f), 0.01f);
            Assert.AreEqual(Higiene.Ciclo - 100f, h.Faltan(148f), 0.01f);
        }

        [Test]
        public void LaToallaAguantaDoceHorasYDespuesHuele()
        {
            var h = En();
            Assert.IsFalse(h.YaCasi(9f));
            Assert.IsTrue(h.YaCasi(10.5f));
            Assert.AreEqual(0f, h.Olor(12f));
            Assert.Greater(h.Olor(12.5f), Higiene.SeNota);
            Assert.Greater(h.Olor(17f), h.Olor(13f));
            Assert.IsTrue(h.EsPorLaToalla(14f));
            Assert.IsTrue(h.Cambiarse(14f));
            Assert.AreEqual(0f, h.Olor(20f));
            Assert.AreEqual(0, h.bolso);
        }

        [Test]
        public void SinRepuestoElPapelAguantaMenos()
        {
            var h = En();
            h.bolso = 0;
            Assert.IsFalse(h.Cambiarse(3f));
            Assert.AreEqual(0f, h.Olor(6.9f));
            Assert.Greater(h.Olor(7.5f), 0f);
            h.bolso = 1;
            Assert.IsTrue(h.Cambiarse(8f));
            Assert.AreEqual(Higiene.HorasToalla, h.Aguanta(9f));
        }

        [Test]
        public void FueraDeSusDiasNoHuelePorLaToalla()
        {
            var h = En();
            Assert.AreEqual(0f, h.Olor(Higiene.Dura + 1f));
            Assert.AreEqual(0f, h.HorasPuesta(Higiene.Dura + 1f));
        }

        [Test]
        public void SiNoSeLimpiaHueleCadaVezMas()
        {
            var h = En(1000f);
            h.Ensuciar(EstadoPapel.Pipi, 10f);
            float pipi = h.Olor(11f);
            h.Ensuciar(EstadoPapel.Popo, 11f);
            Assert.Greater(h.Olor(11f), pipi, "lo café huele más");
            Assert.Greater(h.Olor(12.5f), h.Olor(11f));
            Assert.LessOrEqual(h.Olor(50f), 1f);
            h.Limpiar();
            Assert.AreEqual(0f, h.Olor(50f));
        }

        [Test]
        public void ElPerfumeTapaUnRatoYLuegoEmpeora()
        {
            var h = En(1000f);
            h.Ensuciar(EstadoPapel.Popo, 10f);
            float sin = h.Olor(12f);
            h.perfume = 11.9f;
            Assert.Less(h.Olor(12f), sin * 0.5f);
            Assert.Greater(h.Olor(12f + Higiene.DuraPerfume), sin);
        }

        [Test]
        public void AMasOlorDeMasLejosYNadaNoSeNota()
        {
            Assert.AreEqual(0f, Olfato.PorSegundo(0.1f, 0.5f));
            Assert.Greater(Olfato.PorSegundo(1f, 1f), Olfato.PorSegundo(0.4f, 1f));
            Assert.Greater(Olfato.PorSegundo(1f, 1f), Olfato.PorSegundo(1f, 4f));
            Assert.AreEqual(0f, Olfato.PorSegundo(1f, 5.1f));
            Assert.AreEqual(0f, Olfato.PorSegundo(1f, Gente.Nadie));
        }

        [Test]
        public void ConLaPuertaCerradaNadieLaVe()
        {
            Assert.AreEqual(0f, Indiscrecion.Riesgo(false, true, 10f, false));
            Assert.AreEqual(0f, Indiscrecion.Riesgo(true, true, 22f, false));
            Assert.AreEqual(0f, Indiscrecion.Riesgo(true, true, 10f, true));
            Assert.Greater(Indiscrecion.Riesgo(true, true, 10f, false), Indiscrecion.Riesgo(true, false, 10f, false));
            Assert.Greater(Indiscrecion.Riesgo(true, true, 10f, false), Indiscrecion.Riesgo(true, true, 16f, false));
        }

        [Test]
        public void SeGuardaYSeLeeIgual()
        {
            var h = En(31f);
            h.Cambiarse(33f);
            h.Ensuciar(EstadoPapel.Popo, 34f);
            var c = JsonUtility.FromJson<Higiene>(JsonUtility.ToJson(h));
            Assert.AreEqual((h.inicio, h.puesta, h.popo, h.bolso), (c.inicio, c.puesta, c.popo, c.bolso));
        }
    }

    public class GasesTests
    {
        static int Pedos(Digestion d, float horas) { int n = 0; for (float t = 0; t < horas; t += 0.02f) if (d.Inflar(0.02f)) n++; return n; }

        [Test]
        public void LaComidaPesadaInflaYLaLigeraNo()
        {
            var d = new Digestion();
            d.Comer(Menu.Por("agua"));
            Assert.AreEqual(0, Pedos(d, 5f));
            d.Comer(Menu.Por("nachos"));
            d.Comer(Menu.Por("molletes"));
            Assert.That(Pedos(d, 6f), Is.InRange(2, 10));
            Assert.AreEqual(0, Pedos(d, 5f), "se le pasa solo");
        }

        [Test]
        public void ElRemedioQuitaLosGasesYBajaElRiesgo()
        {
            var d = new Digestion();
            d.Comer(Menu.TortaOlvidada);
            float riesgo = d.riesgo;
            d.Remedio();
            Assert.AreEqual(0f, d.gases);
            Assert.Less(d.riesgo, riesgo);
        }
    }

    public class SupervisionTests
    {
        [Test]
        public void LaRondaCaeSiempreEnClasesYNoTodosLosDias()
        {
            int salen = 0;
            for (int dia = 1; dia <= 60; dia++)
                for (int k = 0; k < Supervision.Rondas; k++)
                {
                    float h = Supervision.Hora(dia, k);
                    Assert.AreEqual(Periodo.Clases, HorarioEscolar.En(h));
                    Assert.AreEqual(Periodo.Clases, HorarioEscolar.En(h + 0.5f), "le da tiempo de llegar al último salón");
                    if (Supervision.Sale(dia, k)) { salen++; Assert.IsTrue(Supervision.Toca(dia, k, h + 0.01f, false)); }
                    else Assert.IsFalse(Supervision.Toca(dia, k, h + 0.01f, false));
                    Assert.IsFalse(Supervision.Toca(dia, k, h + 0.01f, true));
                }
            Assert.That(salen, Is.InRange(70, 115));
        }

        [Test]
        public void UnaFaltaPagaLaMitadYDosNada()
        {
            foreach (var (faltas, pago) in new[] { (0, Rangos.Sueldo(Rango.Junior)), (1, Rangos.Sueldo(Rango.Junior) / 2), (2, 0) })
            {
                var e = new Expediente();
                for (int i = 0; i < faltas; i++) e.Ronda(false);
                e.Trabajar(6f);
                Assert.AreEqual(pago, e.CerrarDia());
                Assert.AreEqual(0, e.faltasHoy);
            }
        }

        [Test]
        public void ElPermisoUrgenteSiempreYElNormalUnaVez()
        {
            var e = new Expediente();
            var h = new Higiene { inicio = 1000f };
            Assert.AreEqual(Razon.Normal, Permisos.Para(h, e, 33f));
            e.DarPermiso(33.5f);
            Assert.IsTrue(e.ConPermiso(33.2f));
            Assert.IsFalse(e.ConPermiso(33.6f));
            Assert.AreEqual(Razon.Ninguna, Permisos.Para(h, e, 34f));
            h.Ensuciar(EstadoPapel.Popo, 33f);
            Assert.AreEqual(Razon.Limpiarse, Permisos.Para(h, e, 34f));
            h.inicio = 24f;
            Assert.AreEqual(Razon.Ninguna, Permisos.Para(new Higiene { inicio = 24f, bolso = 1 }, e, 30f));
            Assert.AreEqual(Razon.Toalla, Permisos.Para(h, e, 35f));
        }

        [Test]
        public void LaSegundaVezConLaPuertaAbiertaEsQueja()
        {
            var e = new Expediente();
            Assert.IsFalse(e.Vista());
            Assert.IsTrue(e.Vista());
        }

        [Test]
        public void UnSecretoCuentaUnaVez()
        {
            var e = new Expediente();
            Assert.IsTrue(e.Descubrir(Secretos.Libreta));
            Assert.IsFalse(e.Descubrir(Secretos.Libreta));
            Assert.AreEqual(1, e.secretos.Count);
            Assert.AreEqual(0, Secretos.Subnivel(11));
            Assert.AreEqual(1, Secretos.Subnivel(12));
            Assert.AreEqual(4, Secretos.Subnivel(Secretos.Total - 1));
            Assert.AreEqual(5, Secretos.Subnivel(Secretos.Total));
        }

        [Test]
        public void CadaSonidoTieneSuArchivo()
        {
            Assert.AreEqual("bomba", BancoSonidos.Archivo("motor"));
            Assert.AreEqual("tripas", BancoSonidos.Archivo("tripas_2"));
            Assert.AreEqual("clave_mal", BancoSonidos.Archivo("clave_mal"));
        }
    }
}
