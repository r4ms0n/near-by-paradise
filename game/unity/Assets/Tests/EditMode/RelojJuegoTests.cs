using NUnit.Framework;

namespace Nbp.Tests
{
    public class RelojJuegoTests
    {
        [Test]
        public void ConUnDiaDe24MinutosCadaMinutoRealEsUnaHora()
        {
            var r = new RelojJuego(minutosRealesPorDia: 24f, horaInicial: 8f);
            r.Avanzar(60f);
            Assert.AreEqual(9f, r.Hora, 1e-4f);
            Assert.AreEqual("09:00", r.Texto);
        }

        [Test]
        public void LaDuracionDelDiaSeConfigura()
        {
            var r = new RelojJuego(minutosRealesPorDia: 48f, horaInicial: 8f);
            r.Avanzar(60f);
            Assert.AreEqual(8.5f, r.Hora, 1e-4f, "con días de 48 minutos, un minuto real es media hora");
            Assert.AreEqual("08:30", r.Texto);
        }

        [Test]
        public void AlPasarLaMedianocheEmpiezaOtroDia()
        {
            var r = new RelojJuego(24f, horaInicial: 23.5f, dia: 1);
            int vueltas = r.Avanzar(60f);   // una hora: 00:30 del martes
            Assert.AreEqual(1, vueltas);
            Assert.AreEqual(2, r.Dia);
            Assert.AreEqual("Martes", r.NombreDia);
            Assert.AreEqual("00:30", r.Texto);
        }

        [Test]
        public void VariosDiasDeGolpeYFinDeSemana()
        {
            var r = new RelojJuego(1f, horaInicial: 12f, dia: 1);
            int vueltas = r.Avanzar(60f * 5f);   // 5 días
            Assert.AreEqual(5, vueltas);
            Assert.AreEqual("Sábado", r.NombreDia);
            Assert.IsTrue(r.FinDeSemana);
            Assert.AreEqual(Periodo.FinDeSemana, r.Periodo);
        }

        [Test]
        public void LaHoraSiempreQuedaEntre0y24()
        {
            var r = new RelojJuego(24f, horaInicial: 25f);
            Assert.AreEqual(1f, r.Hora, 1e-4f);
            r.Hora = -1f;
            Assert.AreEqual(23f, r.Hora, 1e-4f);
            r.Avanzar(-10f);
            Assert.AreEqual(23f, r.Hora, 1e-4f, "el tiempo no retrocede");
        }

        [Test]
        public void ElTextoNuncaDice60Minutos()
        {
            var r = new RelojJuego(24f, horaInicial: 9.99999f);
            Assert.AreEqual("09:59", r.Texto);
        }
    }

    public class HorarioEscolarTests
    {
        [TestCase(3f, Periodo.Noche)]
        [TestCase(7.6f, Periodo.Entrada)]
        [TestCase(8f, Periodo.Clases)]
        [TestCase(9.75f, Periodo.Natacion)]
        [TestCase(10.6f, Periodo.Receso)]
        [TestCase(12f, Periodo.Clases)]
        [TestCase(13.5f, Periodo.Salida)]
        [TestCase(16f, Periodo.Tarde)]
        [TestCase(21f, Periodo.Noche)]
        public void QueTocaACadaHora(float hora, Periodo esperado)
        {
            Assert.AreEqual(esperado, HorarioEscolar.En(hora));
        }

        [Test]
        public void SoloHayNinosEnHorarioDeClases()
        {
            Assert.IsTrue(HorarioEscolar.HayNinos(HorarioEscolar.En(10.7f)));
            Assert.IsFalse(HorarioEscolar.HayNinos(HorarioEscolar.En(16f)));
            Assert.IsFalse(HorarioEscolar.HayNinos(HorarioEscolar.En(23f)));
            Assert.IsFalse(HorarioEscolar.HayNinos(HorarioEscolar.En(10.7f, finDeSemana: true)));
        }

        [Test]
        public void ElTimbreSuenaAlEntrarAlRecesoYNoAntes()
        {
            Assert.IsTrue(HorarioEscolar.TimbreEntre(10.45f, 10.55f), "inicio del receso");
            Assert.IsTrue(HorarioEscolar.TimbreEntre(7.9f, 8f), "justo a las 8 cuenta");
            Assert.IsFalse(HorarioEscolar.TimbreEntre(8f, 8.2f), "las 8 ya sonaron");
            Assert.IsFalse(HorarioEscolar.TimbreEntre(14f, 18f));
        }

        [TestCase(8f, "empiezan las clases")]
        [TestCase(10.5f, "receso")]
        [TestCase(11f, "se acabó el receso")]
        [TestCase(13f, "salida")]
        public void ElTimbreDiceParaQueSuena(float hora, string esperado)
        {
            StringAssert.Contains(esperado, HorarioEscolar.AvisoDeTimbre(hora));
        }

        [Test]
        public void ElTimbreNoSuenaElFinDeSemana()
        {
            Assert.IsFalse(HorarioEscolar.TimbreEntre(7.9f, 8.1f, finDeSemana: true));
            Assert.IsFalse(HorarioEscolar.EsHoraDeTimbre(8f, finDeSemana: true));
        }

        [Test]
        public void ElTimbreSeRevisaAunqueElTramoCruceLaMedianoche()
        {
            Assert.IsFalse(HorarioEscolar.TimbreEntre(23.9f, 0.1f), "de noche no hay timbres");
            Assert.IsTrue(HorarioEscolar.TimbreEntre(20f, 9f), "un salto grande que pasa por las 8");
        }

        [Test]
        public void TocarElTimbreFueraDeHorarioEsTravesura()
        {
            Assert.IsTrue(HorarioEscolar.EsHoraDeTimbre(10.52f), "a las 10:31 todavía es la hora del receso");
            Assert.IsFalse(HorarioEscolar.EsHoraDeTimbre(9f));
            Assert.IsFalse(HorarioEscolar.EsHoraDeTimbre(17f));
        }
    }

    public class SolTests
    {
        [Test]
        public void DeNocheElSolEstaBajoElHorizonte()
        {
            Assert.Less(Sol.Elevacion(2f), 0f);
            Assert.Less(Sol.Elevacion(22f), 0f);
            Assert.IsTrue(Sol.EsDeNoche(23f));
            Assert.IsFalse(Sol.EsDeNoche(12f));
        }

        [Test]
        public void AlMediodiaEstaEnLoMasAlto()
        {
            float medio = (Sol.Amanecer + Sol.Atardecer) / 2f;
            Assert.AreEqual(Sol.ElevacionMaxima, Sol.Elevacion(medio), 0.01f);
            Assert.Greater(Sol.Elevacion(medio), Sol.Elevacion(9f));
            Assert.AreEqual(1f, Sol.Luz(medio), 1e-4f);
            Assert.AreEqual(0f, Sol.Luz(1f), 1e-4f);
        }

        [Test]
        public void LaMananaYLaTardeSonSimetricas()
        {
            Assert.AreEqual(Sol.Elevacion(9f), Sol.Elevacion(17f), 0.01f);
        }

        [Test]
        public void SaleDelEsteYSePoneEnElOeste()
        {
            Assert.AreEqual(270f, Sol.Azimut(Sol.Amanecer), 0.01f, "la luz viaja hacia el oeste por la mañana");
            Assert.AreEqual(0f, Sol.Azimut((Sol.Amanecer + Sol.Atardecer) / 2f), 0.01f, "al mediodía viaja hacia el norte");
            Assert.AreEqual(90f, Sol.Azimut(Sol.Atardecer), 0.01f);
        }

        [Test]
        public void ElCieloSePoneNaranjaAlAtardecerNoAlMediodia()
        {
            Assert.Greater(Sol.Crepusculo(19.3f), 0.5f);
            Assert.AreEqual(0f, Sol.Crepusculo(13f), 1e-4f);
        }
    }

    public class RelojParedTests
    {
        [TestCase(3f, 90f, 0f)]
        [TestCase(15.5f, 105f, 180f)]
        [TestCase(0f, 0f, 0f)]
        [TestCase(11.75f, 352.5f, 270f)]
        public void LasManecillasMarcanLaHora(float hora, float gradosHora, float gradosMinuto)
        {
            var (h, m) = RelojPared.Angulos(hora);
            Assert.AreEqual(gradosHora, h, 0.01f);
            Assert.AreEqual(gradosMinuto, m, 0.01f);
        }
    }
}
