using NUnit.Framework;
using UnityEngine;

namespace Nbp.Tests
{
    public class DigestionTests
    {
        static Digestion Vacia() => new() { comida = 50f, amarillo = 0f, cafe = 0f, riesgo = 0f };
        static double Nunca() => 0.999;
        static double Siempre() => 0.0;

        static void Pasar(Digestion d, float horas, System.Func<double> dado)
        {
            for (float t = 0f; t < horas - 1e-4f; t += 0.05f) d.Avanzar(0.05f, dado);
        }

        [Test]
        public void ElMenuTraeLosPreciosYEfectosAcordados()
        {
            (string id, int precio, float amarillo, float cafe, float riesgo)[] tabla =
            {
                ("agua", 10, 25, 0, 0), ("cafe", 15, 30, 10, 10), ("torta", 35, 0, 30, 5), ("molletes", 30, 0, 25, 5),
                ("tacos", 25, 0, 35, 25), ("licuado", 30, 20, 35, 40), ("olvidada", 0, 0, 45, 85),
                ("hotdog", 30, 0, 30, 20), ("papaya", 20, 10, 30, 30), ("refresco", 18, 35, 0, 10),
            };
            foreach (var f in tabla)
            {
                var p = Menu.Por(f.id);
                Assert.AreEqual((f.precio, f.amarillo, f.cafe, f.riesgo), (p.precio, p.amarillo, p.cafe, p.riesgo), f.id);
            }
            Assert.IsNull(System.Array.Find(Menu.EnVenta, p => p.id == Menu.Olvidada), "la olvidada no se vende");
        }

        [Test]
        public void LoAmarilloTardaUnaHoraYLoCafeTres()
        {
            var d = Vacia();
            d.Comer(Menu.Por("licuado"));
            Pasar(d, 0.7f, Nunca);
            Assert.AreEqual(0f, d.amarillo, 0.01f);
            Pasar(d, 0.6f, Nunca);
            Assert.AreEqual(20f, d.amarillo, 0.1f);
            Assert.AreEqual(0f, d.cafe, 0.01f);
            Pasar(d, 2.4f, Nunca);
            Assert.AreEqual(35f, d.cafe, 0.1f);
            Assert.IsEmpty(d.enCamino);
        }

        [Test]
        public void DaIgualSiElTiempoPasaDeGolpeOPocoAPoco()
        {
            var poco = Vacia(); var golpe = Vacia();
            poco.Comer(Menu.Por("tacos")); golpe.Comer(Menu.Por("tacos"));
            Pasar(poco, 4f, Nunca); golpe.Avanzar(4f, Nunca);
            Assert.AreEqual(poco.cafe, golpe.cafe, 0.1f);
        }

        [Test]
        public void SinBarraNoSaleNada()
        {
            var d = Vacia();
            d.amarillo = Digestion.Minimo - 1f;
            Assert.IsFalse(d.Alcanza(EstadoPapel.Pipi));
            Assert.AreEqual(0f, d.Gastar(EstadoPapel.Pipi, Gasto.Piso));
            Assert.AreEqual(Digestion.Minimo - 1f, d.amarillo, 1e-4f);
        }

        [Test]
        public void MientrasMasHabiaMasSaleYNuncaQuedaEnNegativo()
        {
            foreach (Gasto g in System.Enum.GetValues(typeof(Gasto)))
            {
                float antes = 0f;
                for (float hay = Digestion.Minimo; hay <= 100f; hay += 4f)
                {
                    var d = Vacia();
                    d.cafe = hay;
                    float sale = d.Gastar(EstadoPapel.Popo, g);
                    Assert.GreaterOrEqual(sale, antes);
                    Assert.GreaterOrEqual(d.cafe, 0f);
                    Assert.AreEqual(hay, d.cafe + sale, 1e-3f);
                    Assert.That(Digestion.Tamaño(sale, g), Is.InRange(0f, 1f));
                    antes = sale;
                }
            }
        }

        [Test]
        public void GastarUnaBarraNoTocaLaOtra()
        {
            var d = Vacia();
            d.amarillo = d.cafe = 80f;
            d.Gastar(EstadoPapel.Pipi, Gasto.Piso);
            Assert.AreEqual(80f, d.cafe);
            Assert.Less(d.amarillo, 80f);
        }

        [Test]
        public void ConAguaNuncaHayDiarrea()
        {
            var d = Vacia();
            for (int i = 0; i < 5; i++) d.Comer(Menu.Por("agua"));
            Pasar(d, 4f, Siempre);
            Assert.IsFalse(d.Suelta);
            Assert.AreEqual(0f, d.riesgo);
        }

        [Test]
        public void ElRiesgoEsLaProbabilidadDeQueLeToque()
        {
            int tocaron = 0;
            var azar = new System.Random(4);
            for (int i = 0; i < 2000; i++)
            {
                var d = Vacia();
                d.Comer(Menu.TortaOlvidada);
                Pasar(d, 2f, azar.NextDouble);
                if (d.Suelta) tocaron++;
            }
            Assert.That(tocaron / 2000f, Is.InRange(0.74f, 0.86f));       // 85 % menos lo que baja en hora y media
        }

        [Test]
        public void RevolverCaePeorQueLaSuma()
        {
            var d = Vacia();
            d.Comer(Menu.Por("tacos"));
            d.Comer(Menu.Por("licuado"));
            Assert.AreEqual(25f + 40f + Digestion.Revoltura, d.riesgo, 0.01f);
            var igual = Vacia();
            igual.Comer(Menu.Por("tacos"));
            igual.Comer(Menu.Por("tacos"));
            Assert.AreEqual(50f, igual.riesgo, 0.01f);
        }

        [Test]
        public void PapayaOCafeEnAyunasAflojanMas()
        {
            foreach (var id in new[] { "papaya", "cafe", "licuado" })
            {
                var solo = Vacia(); solo.Comer(Menu.Por(id));
                Assert.AreEqual(Menu.Por(id).riesgo + Digestion.EnAyunas, solo.riesgo, 0.01f, id);
                var con = Vacia(); con.Comer(Menu.Por("torta")); float antes = con.riesgo; con.Comer(Menu.Por(id));
                Assert.Less(con.riesgo - antes, solo.riesgo, id + " con comida cae mejor");
            }
            var fruta = Vacia(); fruta.Comer(Menu.Por("sandia"));
            Assert.AreEqual(Menu.Por("sandia").riesgo, fruta.riesgo, 0.01f);
        }

        [Test]
        public void LaCatastrofeNecesitaLasTresBarrasLlenas()
        {
            var d = new Digestion { amarillo = 100f, cafe = 100f, riesgo = 100f };
            Assert.IsTrue(d.Catastrofe);
            d.riesgo = 60f; Assert.IsFalse(d.Catastrofe);
            d.riesgo = 100f; d.amarillo = 60f; Assert.IsFalse(d.Catastrofe);
            d.amarillo = 100f; d.cafe = 60f; Assert.IsFalse(d.Catastrofe);
            d.cafe = 100f;
            d.Vaciar();
            Assert.AreEqual((0f, 0f, 0f), (d.amarillo, d.cafe, d.riesgo));
        }

        [Test]
        public void ElPizarronDeBlenderDiceLosMismosPrecios()
        {
            var modelo = System.IO.File.ReadAllText("../blender/kinder.py");
            foreach (var p in Menu.EnVenta) StringAssert.Contains($"(\"{p.id}\", \"{p.nombre}\", {p.precio})", modelo);
        }

        [Test]
        public void AlSoltarseSeVaTodoLoCafeYElRiesgo()
        {
            var d = Vacia();
            d.cafe = 60f;
            d.Comer(Menu.TortaOlvidada);
            Pasar(d, 1.6f, Siempre);
            Assert.IsTrue(d.Suelta);
            d.Soltar();
            Assert.IsFalse(d.Suelta);
            Assert.AreEqual(0f, d.cafe);
            Assert.AreEqual(0f, d.riesgo);
            Pasar(d, 3f, Siempre);
            Assert.AreEqual(0f, d.cafe, "lo que venía en camino ya salió");
        }

        [Test]
        public void DaHambre()
        {
            var d = Vacia();
            Pasar(d, 9f, Nunca);
            Assert.IsTrue(d.ConHambre);
            d.Comer(Menu.Por("torta"));
            Assert.IsFalse(d.ConHambre);
        }

        [Test]
        public void SeGuardaYSeLeeIgual()
        {
            var d = Vacia();
            d.Comer(Menu.Por("tacos"));
            Pasar(d, 1f, Nunca);
            var copia = JsonUtility.FromJson<Digestion>(JsonUtility.ToJson(d));
            Pasar(d, 3f, Nunca); Pasar(copia, 3f, Nunca);
            Assert.AreEqual(d.cafe, copia.cafe, 0.01f);
            Assert.AreEqual(d.riesgo, copia.riesgo, 0.01f);
        }

        [Test]
        public void LosRetortijonesSonCadaVezMasSeguidosYFuertes()
        {
            Assert.Less(Retortijon.Cada(2f), Retortijon.Cada(Retortijon.Limite));
            Assert.Greater(Retortijon.Fuerza(2f), Retortijon.Fuerza(Retortijon.Limite));
        }
    }

    public class ExpedienteTests
    {
        static float Hora(int dia, float h) => dia * 24f + h;

        static int Dia(Expediente e) { e.Trabajar(6f); return e.CerrarDia(); }

        [Test]
        public void ElTurnoEsDeOchoADosYEntreSemana()
        {
            Assert.AreEqual(6f, Turno.HorasEntre(Hora(1, 0f), Hora(1, 23f)), 1e-3f);
            Assert.AreEqual(1f, Turno.HorasEntre(Hora(1, 7f), Hora(1, 9f)), 1e-3f);
            Assert.AreEqual(0f, Turno.HorasEntre(Hora(6, 0f), Hora(7, 23f)), 1e-3f);
            Assert.AreEqual(12f, Turno.HorasEntre(Hora(5, 0f), Hora(8, 23f)), 1e-3f, "viernes y lunes");
            Assert.IsTrue(Turno.TerminoEntre(Hora(2, 13.9f), Hora(2, 14.1f)));
            Assert.IsFalse(Turno.TerminoEntre(Hora(2, 14.1f), Hora(3, 13.9f)));
            Assert.IsFalse(Turno.TerminoEntre(Hora(6, 13f), Hora(6, 15f)));
        }

        [Test]
        public void SeEntregaAlGrupoSoloEnLaSalida()
        {
            Assert.IsTrue(Turno.TocaEntregar(13.1f, false));
            Assert.IsFalse(Turno.TocaEntregar(13.1f, true));
            Assert.IsFalse(Turno.TocaEntregar(13.5f, false));
            Assert.IsFalse(Turno.TocaEntregar(12.9f, false));
        }

        [Test]
        public void CobraPorDiaTrabajadoYNoPorDiaPerdido()
        {
            var e = new Expediente();
            int antes = e.dinero;
            Assert.AreEqual(Rangos.Sueldo(Rango.Junior), Dia(e));
            Assert.AreEqual(antes + Rangos.Sueldo(Rango.Junior), e.dinero);
            e.Trabajar(1f);
            Assert.AreEqual(0, e.CerrarDia());
            Assert.AreEqual(1, e.diasTrabajados);
        }

        [Test]
        public void LimpiarPagaPeroNoSinFin()
        {
            var e = new Expediente();
            int antes = e.dinero;
            for (int i = 0; i < 10; i++) e.Limpiar();
            Assert.AreEqual(antes + Expediente.LimpiezasPagadas * Expediente.PagoLimpiar, e.dinero);
            Dia(e);
            Assert.AreEqual(Expediente.PagoLimpiar, e.Limpiar(), "al otro día vuelve a pagar");
        }

        [Test]
        public void EntregarPagaUnaVezAlDia()
        {
            var e = new Expediente();
            Assert.AreEqual(Expediente.PagoEntrega, e.Entregar());
            Assert.AreEqual(0, e.Entregar());
        }

        [Test]
        public void LaQuejaDescuentaSinDejarlaDebiendo()
        {
            var e = new Expediente { dinero = 40, puntos = 30 };
            Assert.AreEqual(Expediente.MultaQueja, e.Queja());
            Assert.AreEqual(40 - Expediente.MultaQueja, e.Queja());
            Assert.AreEqual(0, e.Queja());
            Assert.AreEqual(0, e.dinero);
            Assert.AreEqual(0, e.puntos);
        }

        [Test]
        public void NoSePuedeComprarSinDinero()
        {
            var e = new Expediente { dinero = 20 };
            Assert.IsFalse(e.Pagar(35));
            Assert.AreEqual(20, e.dinero);
            Assert.IsTrue(e.Pagar(20));
        }

        [Test]
        public void SubeDeRangoConBuenosDiasYBajaConQuejas()
        {
            var e = new Expediente();
            int dias = 0;
            void Bueno() { e.Entregar(); e.Ronda(true); e.Ronda(true); e.Limpiar(); Dia(e); dias++; }
            while (e.Rango == Rango.Junior) Bueno();
            Assert.That(dias, Is.InRange(7, 15), "subir a Mid toma entre una y tres semanas de clases");
            e.Queja();
            Assert.AreEqual(Rango.Junior, e.Rango);
            while (e.Rango != Rango.Senior) Bueno();
            Assert.That(dias, Is.InRange(20, 45), "Senior, uno o dos meses");
        }

        [Test]
        public void CadaRangoGanaMasYAbreMas()
        {
            Assert.Less(Rangos.Sueldo(Rango.Junior), Rangos.Sueldo(Rango.Mid));
            Assert.Less(Rangos.Sueldo(Rango.Mid), Rangos.Sueldo(Rango.Senior));
            Assert.IsFalse(Rangos.Abre(Rango.Junior, Permiso.Llaves));
            Assert.IsTrue(Rangos.Abre(Rango.Mid, Permiso.Caseta));
            Assert.IsFalse(Rangos.Abre(Rango.Mid, Permiso.Camaras));
            Assert.IsTrue(Rangos.Abre(Rango.Senior, Permiso.Camaras));
            Assert.AreEqual(Rangos.ParaMid, Rangos.Faltan(0));
            Assert.AreEqual(0, Rangos.Faltan(Rangos.ParaSenior));
        }

        [Test]
        public void LaSemanaSinQuejasSonCincoDiasSeguidos()
        {
            var e = new Expediente();
            for (int i = 0; i < 4; i++) Dia(e);
            e.Queja();
            Dia(e);
            Assert.IsFalse(e.Tiene(Medallas.Semana));
            for (int i = 0; i < 5; i++) Dia(e);
            Assert.IsTrue(e.Tiene(Medallas.Semana));
        }

        [Test]
        public void MaestraDelMesPerdonaDosQuejas()
        {
            Expediente Mes(int quejas)
            {
                var e = new Expediente();
                for (int i = 0; i < 20; i++) { if (i < quejas) e.Queja(); Dia(e); }
                return e;
            }
            Assert.IsTrue(Mes(2).Tiene(Medallas.Mes));
            Assert.IsFalse(Mes(3).Tiene(Medallas.Mes));
        }

        [Test]
        public void LasMedallasSeAnuncianUnaSolaVez()
        {
            var e = new Expediente();
            for (int i = 0; i < 7; i++) e.ManosLavadas();
            Assert.IsTrue(e.HayNueva(out var m));
            Assert.AreEqual(Medallas.Manos, m.id);
            Assert.IsFalse(e.HayNueva(out _));
        }

        [Test]
        public void LasSecretasPremianLoQueNadieDescubrio()
        {
            var e = new Expediente();
            e.Impune(false); e.Impune(false);
            Assert.IsEmpty(e.medallas);
            e.Impune(true);
            CollectionAssert.AreEquivalent(new[] { Medallas.Fantasma, Medallas.Desastre }, e.medallas);
            foreach (var id in e.medallas) Assert.IsTrue(Medallas.Por(id).secreta);
        }

        [Test]
        public void SeGuardaYSeLeeIgual()
        {
            var e = new Expediente();
            e.Entregar(); Dia(e); e.Impune(true);
            var copia = JsonUtility.FromJson<Expediente>(JsonUtility.ToJson(e));
            Assert.AreEqual((e.dinero, e.puntos, e.racha, e.impunes), (copia.dinero, copia.puntos, copia.racha, copia.impunes));
            CollectionAssert.AreEqual(e.medallas, copia.medallas);
        }
    }
}
