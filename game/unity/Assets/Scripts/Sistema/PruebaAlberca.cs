using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace Nbp
{
    /// Lo de la alberca, el pozo y la noche. Cada escenario dura cerca de un minuto: nbp.sh prueba oscuridad | noche | natacion | alarma | cristal | hondo
    public partial class PruebaAutomatica
    {
        /// Una toma con la mirada en un punto, en coordenadas de Unity.
        IEnumerator Toma(string nombre, Vector3 pie, Vector3 mira, float espera = 0.8f)
        {
            Maestra.Teleportar(pie, mira);
            yield return EsperarZonas();
            Maestra.Teleportar(pie, mira);
            yield return new WaitForSeconds(espera);
            Log($"{nombre}: «{GestorZonas.I.SalaActual?.nombre ?? "afuera"}» · {MedidorFps.Fps:F1} fps");
            yield return Captura(nombre);
        }

        static void Luz(string sala, bool si)
        {
            var a = FindObjectsByType<Apagador>().First(x => x.sala == sala);
            if (a.Luz != si) a.Usar(null);
        }

        /// Un cuarto a oscuras con la luz de junto prendida, y al revés; de noche y de día.
        IEnumerator ProbarOscuridad()
        {
            GestorTravesuras.I.sensibilidad = 0f;
            CicloDiaNoche.I.PonerHora(21f);
            yield return Toma("osc_pozo_prendido", new Vector3(-9.4f, 0.05f, 24.0f), new Vector3(-3.2f, 0.5f, 32f));
            Luz("pozo", false);
            yield return Toma("osc_pozo_apagado", new Vector3(-9.4f, 0.05f, 24.0f), new Vector3(-3.2f, 0.5f, 32f));
            yield return Toma("osc_pozo_apagado_2", new Vector3(-3.0f, 0.05f, 24.2f), new Vector3(-10.8f, 1.0f, 26f));
            Luz("alberca", false);
            yield return Toma("osc_todo_apagado", new Vector3(-9.4f, 0.05f, 24.0f), new Vector3(-3.2f, 0.5f, 32f));
            Luz("pozo", true);
            yield return Toma("osc_alberca_apagada", new Vector3(18f, 0.05f, 21.6f), new Vector3(2f, 0.6f, 30f));
            Luz("alberca", true);
            foreach (var (sala, hora) in new[] { ("salon_1", 21f), ("salon_1", 12.5f), ("banos_ninas", 21f), ("biblioteca", 21f) })
            {
                CicloDiaNoche.I.PonerHora(hora);
                yield return IrA(sala);
                Luz(sala, false);
                yield return new WaitForSeconds(0.8f);
                Log($"{sala} a las {hora}: claridad {FindObjectsByType<Apagador>().First(a => a.sala == sala).Nivel:F2} · {MedidorFps.Fps:F1} fps");
                yield return Captura($"osc_{sala}_{(hora > 20f ? "noche" : "dia")}");
                Luz(sala, true);
            }
        }

        /// Cierran a las 19:30: por fuera todo apagado, sin personal, y la luz al cruzar la puerta de la nave.
        IEnumerator ProbarNoche()
        {
            GestorTravesuras.I.sensibilidad = 0f;
            CuartoDeMaquinas.CierraEnPruebas = true;
            CicloDiaNoche.I.PonerHora(19.45f);
            yield return IrA("biblioteca");
            yield return new WaitForSeconds(8f);
            CicloDiaNoche.I.PonerHora(19.52f);
            yield return new WaitForSeconds(1f);
            Log($"pasó el cierre: sin luz [{string.Join(", ", Energia.Cortados)}]");
            Log($"Ivette presente {Ivette.I != null && Ivette.I.Presente} (debe ser False)");
            yield return Captura("noche_biblioteca");
            foreach (var p in FindObjectsByType<Personaje>().Where(p => p is not CuerpoMaestra and not Nino && p.PuedeNotar)) Log($"SIGUE AHÍ: {p.name}");
            yield return Toma("noche_salones", new Vector3(-9f, 0.05f, -2.4f), new Vector3(-13f, 1.4f, -6f));
            yield return Toma("noche_salones_lejos", new Vector3(-4f, 0.05f, 6f), new Vector3(-16f, 1.4f, -6f));
            yield return Toma("noche_biblioteca_afuera", new Vector3(-14.5f, 0.05f, -1.6f), new Vector3(-19f, 1.4f, 2f));
            foreach (var a in FindObjectsByType<Apagador>()) Log($"{a.sala}: lámpara {a.Lampara:F2} · claridad {a.Nivel:F2}");
            // de adentro de la nave (prendida) hacia afuera
            foreach (var c in Energia.PorPrender) Energia.Poner(c, true);
            CicloDiaNoche.I.PonerHora(21f);
            yield return Toma("noche_salida_1", new Vector3(18f, 0.05f, 13.4f), new Vector3(18f, 1.3f, 5f), 1.4f);
            var puerta = Buscar<Puerta>("puerta_alberca");
            int antes = Puerta.Cerradas;
            puerta.Abrir();
            yield return new WaitForSeconds(1.2f);
            yield return Captura("noche_salida_2");
            yield return Andar(new Vector3(18f, 0f, 10.6f), 3f);
            yield return Captura("noche_salida_3");
            yield return Andar(new Vector3(18f, 0f, 8.0f), 3f);
            Log($"afuera: adentro {CicloDiaNoche.I.Dentro:F2}");
            yield return Captura("noche_salida_4");
            Maestra.Teleportar(new Vector3(18f, 0.05f, 6.8f), new Vector3(18f, 1.3f, 14f));
            yield return new WaitForSeconds(0.8f);
            yield return Captura("noche_entrada");
            puerta.Cerrar();
            yield return new WaitForSeconds(1.6f);
            Log($"la puerta sonó al cerrar: {Puerta.Cerradas - antes} (debe ser 1)");
        }

        /// La clase completa, vista desde la orilla: cada fase con su toma.
        IEnumerator ProbarNatacion()
        {
            GestorTravesuras.I.sensibilidad = 0f;
            CicloDiaNoche.I.PonerHora(9.2f);
            var fps = new List<float>();
            yield return IrA("alberca");
            Maestra.Teleportar(new Vector3(21.4f, 0.05f, 18.6f), new Vector3(18f, 1.0f, 22f));
            yield return new WaitForSeconds(2f);
            CicloDiaNoche.I.PonerHora(PlanNatacion.Llega);
            yield return new WaitForSeconds(16f);
            Log($"antes de empezar: Selene {(MaestraNadadora.I.Dando ? "ya con su traje" : "sin llegar")} en {MaestraNadadora.I.transform.position:F1}");
            foreach (var (hora, nombre, pie, mira, espera) in new[]
            {
                (9.53f, "nat_calentar", new Vector3(21.4f, 0.05f, 18.6f), new Vector3(18f, 0.8f, 22f), 9f),
                (9.655f, "nat_entrar", new Vector3(25.6f, 0.05f, 22.9f), new Vector3(22.4f, 0.2f, 27.5f), 7f),
                (9.80f, "nat_burbujas", new Vector3(24.2f, 0.05f, 23.6f), new Vector3(20.2f, -0.1f, 27.5f), 4f),
                (9.92f, "nat_tabla", new Vector3(18.4f, 0.05f, 22.7f), new Vector3(17.8f, -0.1f, 25.6f), 6f),
                (9.98f, "nat_tabla_2", new Vector3(24.2f, 0.05f, 25.4f), new Vector3(16f, -0.1f, 28.6f), 3f),
                (10.14f, "nat_flotar", new Vector3(24.2f, 0.05f, 28.0f), new Vector3(19.6f, -0.1f, 28.6f), 6f),
                (10.27f, "nat_libre", new Vector3(17.6f, 0.05f, 22.7f), new Vector3(16.4f, -0.1f, 27.4f), 5f),
                (10.41f, "nat_salir", new Vector3(21.4f, 0.05f, 18.6f), new Vector3(21.6f, 0.6f, 24f), 8f),
            })
            {
                CicloDiaNoche.I.PonerHora(hora);
                Maestra.Teleportar(pie, mira);
                yield return new WaitForSeconds(espera);
                var n = MaestraNadadora.I;
                Log($"{nombre}: {ClaseNatacion.Fase} · en el agua {Nino.Todos.Count(x => x.Mojado)} de {Nino.Todos.Count(x => x.Estado == Nino.Modo.Nadando)} · maestra {(n.Dando ? n.Mojada ? "en el agua" : "en la orilla" : "NO ESTÁ")} en {n.transform.position:F1} · {MedidorFps.Fps:F1} fps");
                fps.Add(MedidorFps.Fps);
                yield return Captura(nombre);
            }
            Log($"natación: {fps.Average():F1} fps de promedio · mínimo {fps.Min():F1}");
            CicloDiaNoche.I.PonerHora(10.52f);
            yield return new WaitForSeconds(9f);
            Log($"en el recreo: quedan en la alberca {Nino.Todos.Count(x => x.Lugar != null && x.Lugar.StartsWith("alberca") && x.Estado != Nino.Modo.SeVa)} (debe ser 0) · maestra dando {MaestraNadadora.I.Dando}");
        }

        /// La alarma con niños y con la maestra adentro del agua; las corcheras cuelgan, los niños acaban en las gradas y se vuelve a llenar.
        IEnumerator ProbarAlarma()
        {
            GestorTravesuras.I.sensibilidad = 0f;
            CicloDiaNoche.I.PonerHora(9.95f);
            yield return IrA("alberca");
            yield return new WaitForSeconds(4f);
            Maestra.Teleportar(new Vector3(19f, -0.4f, 33.8f), new Vector3(23.5f, 0f, 30f));
            yield return new WaitForSeconds(1.5f);
            Log($"adentro del agua {Nado.I.EnAgua} · niños en el agua {Nino.Todos.Count(n => n.Mojado)}");
            FindObjectsByType<BotonEmergencia>().First().Usar(Manos);
            yield return new WaitForSeconds(6f);
            yield return Captura("ala_saliendo");
            yield return new WaitForSeconds(8f);
            Log($"vaciándose: queda {Alberca.Cantidad * 100f:F0} % · yo a {Maestra.transform.position.y:F2} m · en el agua {Nado.I.EnAgua} · pozo {Pozo.Cantidad * 100f:F0} % (debe ser 100)");
            yield return Andar(new Vector3(24.3f, 0f, 33.8f), 6f);
            Log($"salí por los escalones: altura {Maestra.transform.position.y:F2} (debe ser cerca de 0)");
            yield return Toma("ala_corcheras", new Vector3(24.3f, 0.05f, 27f), new Vector3(8f, -1.2f, 31f));
            float limite = Time.time + 22f;
            while (Time.time < limite && Nino.Todos.Any(n => n.Estado == Nino.Modo.Nadando)) yield return null;
            Log($"parados en la orilla: {Nino.Todos.Count(n => n.Estado == Nino.Modo.Nadando)} (debe ser 0) · sentados {Nino.Todos.Count(n => n.Estado == Nino.Modo.Sentado)}");
            yield return Toma("ala_gradas", new Vector3(13f, 0.05f, 34.8f + 1.8f), new Vector3(12f, 0.6f, 39f));
            CuartoDeMaquinas.I.Niveles.alberca = 0.42f;
            CuartoDeMaquinas.I.Niveles.Llenar();
            yield return Toma("ala_chorros", new Vector3(3.6f, 0.05f, 22.7f), new Vector3(8.6f, -1.1f, 35.6f), 2.4f);
            Log($"llenando {CuartoDeMaquinas.I.Niveles.llenando}: {Alberca.Cantidad * 100f:F0} % · pozo {Pozo.Cantidad * 100f:F0} %");
        }

        /// El cristal bajo el agua, de los dos lados, y la caja que ya no se ve.
        IEnumerator ProbarCristal()
        {
            GestorTravesuras.I.sensibilidad = 0f;
            CicloDiaNoche.I.PonerHora(15f);
            yield return Toma("cri_nave", new Vector3(12f, 0.05f, 22.6f), new Vector3(-1.2f, -1.2f, 29.65f));
            var m = Maestra;
            Maestra.Teleportar(new Vector3(3.6f, -2.45f, 29.65f), new Vector3(-3f, -1.5f, 29.65f));
            yield return new WaitForSeconds(0.25f);
            Log($"frente al cristal: sumergida {Nado.I.Sumergida}");
            Log("captura cri_bajo_el_agua");
            for (float t = 0; t < 2.2f; t += Time.deltaTime) { Maestra.Teleportar(new Vector3(2.2f, -2.45f, 29.65f), new Vector3(-3f, -1.4f, 29.65f)); yield return null; }
            yield return Toma("cri_caja", new Vector3(23.6f, 0.05f, 34.4f), new Vector3(26.9f, 1.2f, 37.9f));
            yield return Toma("cri_entrada", new Vector3(18f, 0.05f, 10.8f), new Vector3(21f, 0.9f, 20f));
            yield return Toma("cri_lado_pozo", new Vector3(-3.2f, 0.05f, 25.0f), new Vector3(-9.6f, 0.8f, 21.2f));
            yield return Toma("cri_malacate", new Vector3(-7.4f, 0.05f, 23.4f), new Vector3(-4.4f, 0.6f, 27f));
            var mal = FindObjectsByType<Malacate>().First();
            mal.Usar(Manos);
            yield return new WaitForSeconds(9.5f);
            Log($"la sonda bajó {mal.Metros:F1} m · {MedidorFps.Fps:F1} fps");
            yield return Toma("cri_mesa", new Vector3(-6.4f, 0.05f, 36.4f), new Vector3(-3.6f, 1.0f, 39f));
            // la credencial: se alcanza y se entiende
            var c = FindObjectsByType<Credencial>(FindObjectsInactive.Include).FirstOrDefault();
            Log(c == null ? "credencial: su cuarto no está cargado" : "credencial: está en su lugar");
        }

        /// Un niño se cansa a media clase: el aro cae de panza, flota acostado, él se agarra y llega a lo bajo. Luego se cuelga en su lugar.
        IEnumerator ProbarRescate()
        {
            GestorTravesuras.I.sensibilidad = 0f;
            ClaseNatacion.Forzar = true;
            CicloDiaNoche.I.PonerHora(9.93f);
            yield return IrA("alberca");
            Maestra.Teleportar(new Vector3(18f, 0.05f, 22.75f), new Vector3(17f, 0f, 26.5f));
            float limite = Time.time + 30f;
            while (ClaseNatacion.I.ElCansado == null && Time.time < limite) yield return null;
            var n = ClaseNatacion.I.ElCansado;
            if (n == null) { Log("NADIE se cansó"); yield break; }
            var aro = Salvavidas.I;
            Log($"se cansó {n.Quien} en {n.Centro:F1} · aro colgado {aro.Colgado}");
            Maestra.Teleportar(new Vector3(n.Centro.x, 0.05f, 22.85f), n.Centro + Vector3.up * 0.9f);
            yield return new WaitForSeconds(1f);
            yield return Captura("res_pide");
            aro.transform.position = aro.GetComponent<Rigidbody>().position = Manos.PuntoCarga;
            Manos.Tomar(aro.GetComponent<Agarrable>());
            yield return new WaitForSeconds(0.8f);
            Log($"con el aro en la mano: «{Manos.TextoAccion}»");
            Manos.Lanzar();
            limite = Time.time + 9f;
            while (!aro.Flota && !n.Agarrado && Time.time < limite) yield return null;
            Log($"cayó a {Vector3.Distance(aro.transform.position, n.Centro):F1} m de él");
            while (n.Cansado && Time.time < limite) yield return null;
            Log($"rescates {ClaseNatacion.I.Rescates} (debe ser 1) · tiene ${Expediente.dinero} · medalla {Expediente.Tiene(Medallas.Rescate)}");
            yield return Captura("res_agarrado");
            limite = Time.time + 25f;
            while (ClaseNatacion.I.ElCansado != null && Time.time < limite) yield return null;
            yield return new WaitForSeconds(2.5f);
            Log($"ya pisa: sigue cansado {ClaseNatacion.I.ElCansado != null} (debe ser False) · aro a {(aro.transform.position.y - Alberca.I.Nivel) * 100f:F0} cm del agua · inclinado {Vector3.Angle(aro.transform.right.y > 0 ? aro.transform.right : -aro.transform.right, Vector3.up):F0}° (debe ser casi 0)");
            Maestra.Teleportar(new Vector3(aro.transform.position.x, 0.05f, 22.9f), aro.transform.position);
            yield return new WaitForSeconds(0.6f);
            yield return Captura("res_flota");
            aro.transform.position = aro.GetComponent<Rigidbody>().position = Manos.PuntoCarga;
            Manos.Tomar(aro.GetComponent<Agarrable>());
            Maestra.Teleportar(new Vector3(25.9f, 0.05f, 21.34f), new Vector3(26.85f, 1.42f, 21.34f));
            aro.GetComponent<Rigidbody>().position = Manos.PuntoCarga;
            yield return new WaitForSeconds(0.8f);
            Log($"frente al gancho: «{Manos.TextoAccion}» (debe ser colgarlo)");
            Manos.Accion();
            yield return new WaitForSeconds(0.5f);
            Log($"colgado {aro.Colgado} (debe ser True)");
            Maestra.Teleportar(new Vector3(23.9f, 0.05f, 21.4f), new Vector3(26.9f, 1.4f, 20.6f));
            yield return new WaitForSeconds(0.6f);
            yield return Captura("res_colgado");
            yield return Toma("res_letrero", new Vector3(12.9f, 0.05f, 16.7f), new Vector3(12.1f, 0.3f, 18.3f));
            yield return Toma("res_banca", new Vector3(14.9f, 0.05f, 16.9f), new Vector3(14.8f, 0.45f, 18.9f));
        }

        /// Tomarla como lo haría quien juega, y que al guardar queden la credencial, la alberca a medias y la válvula. De paso, los fps del ciprés.
        IEnumerator ProbarCredencial()
        {
            GestorTravesuras.I.sensibilidad = 0f;
            CicloDiaNoche.I.PonerHora(15f);
            foreach (var (pie, mira) in new[] { (new Vector3(29.4f, 0.05f, -19.5f), new Vector3(27.6f, 1.3f, -15f)), (new Vector3(28.4f, 0.05f, -17.4f), new Vector3(28.4f, 2.2f, -15.5f)), (new Vector3(25.0f, 0.05f, -18.6f), new Vector3(28.4f, 1.8f, -15.5f)) })
            {
                Maestra.Teleportar(pie, mira);
                yield return EsperarZonas();
                yield return new WaitForSeconds(3f);
                Log($"junto al ciprés: {MedidorFps.Fps:F1} fps (peor {MedidorFps.PeorMs:F0} ms)");
            }
            yield return Captura("cre_cipres");
            var c = FindObjectsByType<Credencial>(FindObjectsInactive.Include).First();
            var d = c.transform.position;
            bool pudo = false;
            for (int k = 0; k < 8 && !pudo; k++)
            {
                var pie = new Vector3(d.x, 0.05f, d.z) + Quaternion.Euler(0f, k * 45f, 0f) * Vector3.forward * 0.8f;
                if (!Rutas.HayLugar(pie)) continue;
                Maestra.Teleportar(pie, d);
                yield return new WaitForSeconds(0.4f);
                pudo = Manos.Objetivo == c;
            }
            Log($"la mira la alcanza {pudo} (debe ser True): «{Manos.TextoAccion}»");
            yield return Captura("cre_credencial");
            Manos.Accion();
            yield return new WaitForSeconds(1f);
            Log($"la trae {Expediente.credencial} (debe ser True) · sigue en el piso {c.gameObject.activeSelf} (debe ser False)");
            CuartoDeMaquinas.I.Niveles.alberca = 0.5f;
            CuartoDeMaquinas.I.Niveles.p2Abierta = true;
            VidaMaestra.I.Guardar();
            Log("guardado con la alberca a la mitad y la P-2 abierta");
        }

        /// Ir al fondo sin aire y subir; de noche, el canto, el teléfono y el nombre.
        IEnumerator ProbarHondo()
        {
            GestorTravesuras.I.sensibilidad = 0f;
            CicloDiaNoche.I.PonerHora(15f);
            yield return Toma("hon_orilla", new Vector3(-8.9f, 0.05f, 25.6f), new Vector3(-4.6f, -1.4f, 29.8f));
            var esc = FindObjectsByType<EscaleraMarina>().First();
            Maestra.Teleportar(esc.salida.position, esc.transform.position);
            yield return new WaitForSeconds(0.4f);
            esc.Usar(Manos);
            Maestra.Simular = new Vector2(0, -1f);
            float limite = Time.time + 45f, hondo = 0f;
            while (!Nado.I.Aire.SinAire && Time.time < limite) { hondo = Mathf.Min(hondo, Maestra.transform.position.y); yield return null; }
            Maestra.Simular = null;
            Log($"sin aire {Nado.I.Aire.SinAire} a {hondo:F1} m (debe ser True)");
            yield return Captura("hon_sin_aire");
            limite = Time.time + 25f;
            while (Nado.I.Sumergida && Time.time < limite) yield return null;
            Log($"salió sola a respirar: sumergida {Nado.I.Sumergida} (debe ser False) · aire {Nado.I.Aire.Queda * 100f:F0} %");
            CicloDiaNoche.I.PonerHora(22f);
            Luz("pozo", false);
            Maestra.Teleportar(new Vector3(-9.4f, 0.05f, 26.2f), new Vector3(-4.7f, 0.3f, 29.5f));
            yield return new WaitForSeconds(12f);
            Log($"a oscuras: canta {Pozo.I.Cantando} (debe ser True)");
            yield return Captura("hon_canto");
            var tel = FindObjectsByType<TelefonoPozo>().First();
            tel.Usar(Manos);
            yield return new WaitForSeconds(4.6f);
            Log($"teléfono: contestaron {tel.Contesto} (debe ser 1)");
            yield return Captura("hon_telefono");
            Luz("pozo", true);
            yield return new WaitForSeconds(1f);
            Log($"con luz se calla: canta {Pozo.I.Cantando} (debe ser False)");
        }
    }
}
