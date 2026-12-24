using NUnit.Framework;

namespace Nbp.Tests
{
    public class PantallaTests
    {
        [Test]
        public void ElPendienteSeQuitaSoloAlCumplirse()
        {
            var n = new Notificaciones();
            int llegaron = 0, cumplidas = 0;
            n.Llego += _ => llegaron++;
            n.Cumplida += _ => cumplidas++;
            for (int i = 0; i < 5; i++) n.Pendiente("manos", true, "Lávate las manos", "En un lavabo", "agua");
            Assert.AreEqual(1, llegaron, "no debe sonar en cada revisión");
            Assert.AreEqual(1, n.Todas.Count);
            n.Leer(); n.Cerrar();
            Assert.AreEqual(1, n.Todas.Count, "leerla no la cumple");
            n.Pendiente("manos", false, null, null, null);
            Assert.AreEqual(0, n.Todas.Count);
            Assert.AreEqual(1, cumplidas);
        }

        [Test]
        public void LaNovedadSeVaDespuesDeLeerla()
        {
            var n = new Notificaciones();
            n.Novedad("Día trabajado: +$80", "moneda");
            Assert.AreEqual(1, n.SinLeer);
            n.Cerrar();
            Assert.AreEqual(1, n.Todas.Count, "sin leerla no se borra");
            n.Leer();
            Assert.AreEqual(0, n.SinLeer);
            n.Cerrar();
            Assert.AreEqual(0, n.Todas.Count);
        }

        [Test]
        public void LoUrgenteVaPrimeroYAvisaOtraVezSiSeAgrava()
        {
            var n = new Notificaciones();
            int llegaron = 0;
            n.Llego += _ => llegaron++;
            n.Novedad("Medalla", "medalla");
            n.Pendiente("hambre", true, "Tienes hambre", "", "comida");
            n.Pendiente("toalla", true, "Ya casi", "", "toalla");
            n.Leer();
            n.Pendiente("toalla", true, "Cámbiate", "", "toalla", urgente: true);
            Assert.AreEqual("toalla", n.Todas[0].id);
            Assert.AreEqual("hambre", n.Todas[1].id);
            Assert.IsTrue(n.Todas[2].novedad);
            Assert.AreEqual(4, llegaron);
            Assert.AreEqual(1, n.SinLeer);
            Assert.IsTrue(n.Urge);
        }

        [Test]
        public void MuchasNovedadesNoLlenanLaLista()
        {
            var n = new Notificaciones();
            n.Pendiente("hambre", true, "Tienes hambre", "", "comida");
            for (int i = 0; i < 40; i++) n.Novedad("aviso " + i, "sobre");
            Assert.AreEqual(Notificaciones.Tope, n.Todas.Count);
            Assert.AreEqual("hambre", n.Todas[0].id);
        }

        [Test]
        public void ElAlientoSeAcabaYTieneQueReponerse()
        {
            var a = new Aliento();
            float t = 0f;
            while (!a.Agotada && t < 60f) { a.Avanzar(0.1f, true); t += 0.1f; }
            Assert.AreEqual(Aliento.Dura, t, 0.3f);
            Assert.IsFalse(a.Avanzar(0.1f, true), "sin aire no corre");
            for (float q = 0f; q < Aliento.Recupera * Aliento.Minimo + 0.3f; q += 0.1f) a.Avanzar(0.1f, false);
            Assert.IsTrue(a.Avanzar(0.1f, true));
        }

        [Test]
        public void MientrasEsSantaLaToallaSeCambiaSolaSinGastarRepuestos()
        {
            var h = new Higiene { inicio = 0f };
            for (float ahora = 0f; ahora < 90f; ahora += 0.25f)
            {
                Manual.CuidarseSola(h, ahora);
                Assert.IsFalse(h.YaCasi(ahora), $"a las {ahora} h");
                Assert.AreEqual(0f, h.Olor(ahora));
            }
            Assert.AreEqual(1, h.bolso);
        }

        [Test]
        public void CadaAccionTieneSuIcono()
        {
            Assert.AreEqual("agua", Graficos.IconoDe("Abrir la llave"));
            Assert.AreEqual("puerta", Graficos.IconoDe("Abrir la puerta"));
            Assert.AreEqual("taza", Graficos.IconoDe("Usar la taza"));
            Assert.AreEqual("limpiar", Graficos.IconoDe("Ponerte perfume"));
            Assert.AreEqual("ropa", Graficos.IconoDe("Ponerte el traje"));
            Assert.AreEqual("usar", Graficos.IconoDe("Empujar el columpio"));
            foreach (var i in new[] { "campana", "agua", "manual", "correr", "travesura", "usar" }) Assert.IsNotNull(Graficos.Icono(i), i);
        }

        [Test]
        public void LaRejaCierraALasCincoYTodoALasSieteYMedia()
        {
            Assert.IsFalse(Cierre.RejaCerrada(16.9f));
            Assert.IsTrue(Cierre.RejaCerrada(17f));
            Assert.IsFalse(Cierre.ConLlave(17f));
            Assert.IsTrue(Cierre.ConLlave(19.5f));
            Assert.IsTrue(Cierre.ConLlave(3f));
            Assert.IsFalse(Cierre.ConLlave(7.6f));
            Assert.IsTrue(Cierre.Principal("puerta_salon_2"));
            Assert.IsFalse(Cierre.Principal("puerta_cubiculo_ninas_0"));
            Assert.AreEqual("1A 2B 3C 3D", $"{Agenda.Salon(1)} {Agenda.Salon(2)} {Agenda.Salon(3)} {Agenda.Salon(4)}");
        }

        [Test]
        public void CobrarNoEsUnaAlerta()
        {
            Assert.AreEqual("moneda", Notificaciones.IconoDe("Día trabajado: +$80 y sin quejas."));
            Assert.AreEqual("alerta", Notificaciones.IconoDe("Te descontaron $30 por la queja."));
            Assert.AreEqual("medalla", Notificaciones.IconoDe("¡Medalla! La fantasma"));
        }

        [Test]
        public void CadaCuentaTieneSuInodoro()
        {
            Assert.AreEqual(3, Manual.Tazas.Length);
            foreach (var t in Manual.Tazas) StringAssert.EndsWith("_roto", t);
        }
    }
}
