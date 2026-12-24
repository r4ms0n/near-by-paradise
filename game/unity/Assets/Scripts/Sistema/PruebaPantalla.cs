using System.Collections;
using System.Linq;
using UnityEngine;

namespace Nbp
{
    /// <summary>
    /// Escenarios de la pantalla y del descubrimiento (ver PruebaAutomatica):
    ///   pantalla    la campanita, los medidores, las pastillas y las ventanas, ya con todo descubierto; y correr hasta cansarse
    ///   pantalla0   lo mismo como empieza la maestra: sin botón de travesuras ni medidores del cuerpo
    ///   descubrir   de santa a cochina: ir al baño de un toque, la toalla sola, el accidente, los tres inodoros y sacar el manual
    /// </summary>
    public partial class PruebaAutomatica
    {
        static Notificaciones Notas => Campanita.I.Notas;
        static string Lista() => string.Join(" | ", Notas.Todas.Select(n => n.titulo));

        IEnumerator ProbarPantalla()
        {
            GestorTravesuras.I.sensibilidad = 0f;
            CicloDiaNoche.I.PonerHora(9f);
            yield return IrA("entrada");
            yield return new WaitForSeconds(3.5f);
            Log($"sabe {Manual.Sabe} · {MedidorFps.Fps:F1} fps");
            yield return Captura("pantalla_limpia");
            VidaMaestra.I.Digestion.comida = 6f;
            ManosSucias.Ensuciar(EstadoPapel.Popo, 0.3f);
            yield return new WaitForSeconds(1.3f);
            Log($"pendientes: {Lista()} · sin leer {Notas.SinLeer}");
            yield return Captura("pantalla_llega");
            yield return new WaitForSeconds(3f);
            Campanita.I.Alternar();
            yield return new WaitForSeconds(0.6f);
            yield return Captura("pantalla_lista");
            Campanita.I.Alternar();
            ManosSucias.I.Lavar();
            VidaMaestra.I.Digestion.comida = 80f;
            yield return new WaitForSeconds(1.2f);
            Log($"cumplidos: quedan «{Lista()}» (debe ser vacío)");
            yield return Captura("pantalla_cumplida");
            yield return IrA("comedor");
            var caja = FindObjectsByType<Cafeteria>().First();
            yield return Apuntar(caja.transform, _ => Manos.Objetivo == caja);
            yield return new WaitForSeconds(0.5f);
            yield return Captura("pantalla_accion");
            Hud.I.AbrirMenu(caja);
            yield return new WaitForSeconds(0.4f);
            yield return Captura("pantalla_menu");
            Hud.I.CerrarPaneles();
            Hud.I.AbrirExpediente();
            yield return new WaitForSeconds(0.4f);
            yield return Captura("pantalla_expediente");
            Hud.I.CerrarPaneles();
            yield return ProbarCorrer();
        }

        /// En la explanada, con el botón: qué tan rápido va, cuánto aguanta y qué tan pronto se repone.
        IEnumerator ProbarCorrer()
        {
            Maestra.Teleportar(new Vector3(-20f, 0.05f, -4f), new Vector3(20f, 1.5f, -4f));
            yield return EsperarZonas();
            var al = new Aliento();
            float t = 0f;
            while (al.Avanzar(0.05f, true) && !al.Agotada) t += 0.05f;
            Log($"aliento: aguanta {t:F1} s");
            Maestra.QuiereCorrer = true;
            Maestra.Simular = Vector2.up;
            var desde = Maestra.transform.position;
            yield return new WaitForSeconds(1f);
            var medio = Maestra.transform.position;
            yield return new WaitForSeconds(1.5f);
            float v = Vector3.Distance(Maestra.transform.position, medio) / 1.5f;
            Log($"corriendo {Maestra.Corriendo}: {v:F1} m/s · avanzó {Vector3.Distance(desde, Maestra.transform.position):F1} m · aire {Maestra.Aliento.Queda:F2} · {MedidorFps.Fps:F1} fps");
            Log("captura pantalla_corriendo");
            yield return new WaitForSeconds(1f);
            Maestra.Simular = null;
            yield return new WaitForSeconds(0.6f);
            Log($"se detuvo: corriendo {Maestra.Corriendo} · quiere {Maestra.QuiereCorrer} (deben ser False)");
        }

        IEnumerator ProbarDescubrir()
        {
            GestorTravesuras.I.sensibilidad = 0f;
            CicloDiaNoche.I.PonerHora(15f);
            var ex = Expediente;
            Log($"empieza: sabe {Manual.Sabe} · pedo {Manual.PuedePedo} (deben ser False) · el manual está en {Manual.Taza}");
            Higiene.inicio = MemoriaPapel.Ahora - 11f;
            VidaMaestra.I.Digestion.amarillo = 90f;
            yield return new WaitForSeconds(1.5f);
            Log($"la toalla se cambió sola: lleva {Higiene.HorasPuesta(MemoriaPapel.Ahora):F1} h · repuestos {Higiene.bolso} · pendientes: {Lista()}");
            yield return IrA("banos_maestras");
            yield return Captura("descubrir_santa");
            var sana = FindObjectsByType<Inodoro>().Where(w => w.name.StartsWith("inodoro_maestras_") && !w.descompuesto).OrderBy(w => w.name).First();
            Log($"en la taza: «{sana.Accion}» y «{sana.Accion2}»");
            sana.Usar(Manos);
            yield return Escena();
            yield return new WaitForSeconds(3f);
            Log($"fue al baño: amarillo {VidaMaestra.I.Digestion.amarillo:F0} · sucia {Higiene.Sucia} · manos sucias {ManosSucias.Hay} · falta jalarle {sana.PorDescargar} · pendientes «{Lista()}»");

            Cuerpo.I.SeLeSale();
            yield return EsperarTarjeta("descubrir_risa");
            Log($"le dio risa: pedo {Manual.PuedePedo} · sabe {Manual.Sabe}");
            yield return Captura("descubrir_solo_pedo");
            foreach (var n in Manual.Tazas)
            {
                var w = FindObjectsByType<Inodoro>().First(x => x.name == n);
                yield return new WaitForSeconds(2f);
                yield return Apuntar(w.transform, _ => Manos.Objetivo == w);
                Cuerpo.I.Pedo();
                yield return new WaitForSeconds(2.8f);
                Log($"eco en {n}: contestó {ex.contesto} · «{Manos.TextoAccion2}»");
                if (n != Manual.Taza) continue;
                yield return Captura("descubrir_mano");
                yield return Apuntar(w.transform, _ => Manos.Objetivo == w);
                Manos.Accion2();
                yield return EsperarTarjeta("descubrir_manual");
                break;
            }
            Log($"tiene el manual: sabe {Manual.Sabe} · manos sucias {ManosSucias.Hay} (deben ser True)");
            yield return Captura("descubrir_completo");
        }

        IEnumerator EsperarTarjeta(string nombre)
        {
            float limite = Time.time + 12f;
            while (!Hud.I.Tarjeta.Abierta && Time.time < limite) yield return null;
            yield return new WaitForSeconds(0.8f);
            Log($"tarjeta abierta {Hud.I.Tarjeta.Abierta}");
            yield return Captura(nombre);
            Hud.I.Tarjeta.Cerrar();
            yield return new WaitForSeconds(0.5f);
        }
    }
}
