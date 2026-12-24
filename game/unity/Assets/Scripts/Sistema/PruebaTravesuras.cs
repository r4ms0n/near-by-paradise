using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace Nbp
{
    /// Las travesuras 21 a 41: se ponen de madrugada y se deja correr el día hasta la junta. nbp.sh prueba travesuras (unos 3 minutos)
    public partial class PruebaAutomatica
    {
        static void Llenarse() { var d = VidaMaestra.I.Digestion; d.amarillo = d.cafe = Digestion.Lleno; d.riesgo = 0f; d.diarrea = false; }
        static string Puestas => string.Join(", ", VidaMaestra.I.Expediente.trampas.Select(t => t.Clave));

        /// ¿Se le puede apuntar a cada una? La avienta como la haría quien juega: cámara que voltea, barra que se gasta y manos sucias.
        IEnumerator PonerDe(string vista, params (string id, int de, EstadoPapel que)[] cuales)
        {
            yield return IrA(vista);
            foreach (var (id, de, que) in cuales)
            {
                var t = FindObjectsByType<Travesura>().FirstOrDefault(x => x.id == id && (x.grupo == de || x.grupo == 0));
                if (t == null) { Log($"FALTA el punto de {id} {de}"); continue; }
                if (id == Jugadas.Lonche) { Buscar<PuertaMueble>("refri_maestras")?.Abrir(); yield return new WaitForSeconds(1f); }
                if (t.cajon != null) { t.cajon.Mover(true); yield return new WaitForSeconds(0.5f); }
                if (id == Jugadas.Ventilador) { var a = FindObjectsByType<Apagador>().First(x => x.sala == "salon_" + de); if (Apagador.AireDe(a.sala)) a.Usar2(null); }
                else yield return Apuntar(t.transform, _ => Manos.Objetivo == t);
                Log($"{id}: {(Manos.Objetivo == t ? "se apunta" : id == Jugadas.Ventilador ? "en el techo" : "NO SE APUNTA")} · «{t.Accion}»");
                if (id == Jugadas.Lonche) yield return Captura("tra_refri");
                Llenarse();
                int antes = VidaMaestra.I.Expediente.trampas.Count;
                yield return t.Hacer(de, que);
                Log($"{id}: {(VidaMaestra.I.Expediente.trampas.Count > antes ? "puesta" : "NO SE PUSO")} · manos sucias {ManosSucias.Hay}");
            }
        }

        IEnumerator ProbarTravesuras()
        {
            GestorTravesuras.I.sensibilidad = 0f;
            var e = VidaMaestra.I.Expediente;
            CicloDiaNoche.I.PonerHora(6.2f);
            const EstadoPapel pipi = EstadoPapel.Pipi, popo = EstadoPapel.Popo;
            yield return PonerDe("junta", (Jugadas.Termo, 0, pipi), (Jugadas.Lonche, 3, popo), (Jugadas.Pastel, 0, popo), (Jugadas.Garrafon, 0, pipi), (Jugadas.Salsa, 0, popo), (Jugadas.Perfume, 0, pipi), (Jugadas.Checador, 0, popo));
            CicloDiaNoche.I.PonerHora(6.2f);
            yield return PonerDe("salon_2", (Jugadas.Bolsa, 2, pipi), (Jugadas.Zapatos, 2, popo), (Jugadas.Silla, 2, popo), (Jugadas.Sueter, 2, popo), (Jugadas.Cajon, 2, popo), (Jugadas.Ventilador, 2, popo));
            yield return Toma("tra_escritorio", new Vector3(-17.9f, 0.05f, -11.6f), new Vector3(-20f, 0.5f, -12.9f));
            CicloDiaNoche.I.PonerHora(6.2f);
            yield return PonerDe("direccion", (Jugadas.Aire, 0, popo));
            Llenarse();
            yield return Nbp.Travesura.En(Buscar<CosaDireccion>("telefono_direccion").transform, Jugadas.Telefono).Hacer(0, popo);
            yield return Toma("tra_foto", new Vector3(10.6f, 0.05f, -9.4f), new Vector3(9.1f, 1.7f, -9.1f));
            yield return PonerDe("cafeteria_barra", (Jugadas.Olla, 0, popo));
            CicloDiaNoche.I.PonerHora(6.2f);
            Llenarse();
            Trampas.I.Poner(Jugadas.Por(Jugadas.Trapeador), 0, popo, false);
            Trampas.I.Poner(Jugadas.Por(Jugadas.Foto), 4, popo, false);
            Trampas.TomarLlaves(3);
            Trampas.I.EcharLlaves("inodoro_maestras_0");
            Log($"puestas {e.trampas.Count} de 18: {Puestas}");
            ManosSucias.I.Lavar();

            CicloDiaNoche.I.PonerHora(7.69f);
            yield return new WaitForSeconds(3f);
            Log($"checador: descubierta {!Trampas.Hay(Jugadas.Checador)}");
            CicloDiaNoche.I.PonerHora(8.6f);
            yield return IrA("junta");
            yield return new WaitForSeconds(1f);
            FindObjectsByType<TelefonoSala>().First().Usar(Manos);
            yield return new WaitForSeconds(4f);
            Log($"teléfono: contestó embarrada {!Trampas.Hay(Jugadas.Telefono)} · directora en su oficina {Directora.I.EnSuOficina}");
            yield return IrA("cafeteria_barra");
            CicloDiaNoche.I.PonerHora(11.095f);
            yield return new WaitForSeconds(2f);
            Log($"olla: descubierta {!Trampas.Hay(Jugadas.Olla)} · comieron {e.enfermas}");
            yield return Captura("tra_olla");

            Maestra.Teleportar(new Vector3(16f, 0.05f, -3.6f), new Vector3(21f, 0.4f, -4.8f));
            yield return EsperarZonas();
            CicloDiaNoche.I.PonerHora(12f);
            yield return new WaitForSeconds(16f);
            Log($"trapeador: manchas en el piso {Mancha.Todas.Count(m => m.Lugar == "el piso")} · sigue sucio {Trampas.Hay(Jugadas.Trapeador)}");
            yield return Captura("tra_trapeador");
            yield return new WaitForSeconds(12f);

            CicloDiaNoche.I.PonerHora(13.5f);
            Maestra.Teleportar(new Vector3(-16.2f, 0.05f, -8.0f), new Vector3(-20f, 1.0f, -12.2f));
            yield return EsperarZonas();
            Maestra.Teleportar(new Vector3(-16.2f, 0.05f, -8.0f), new Vector3(-20f, 1.0f, -12.2f));
            foreach (var n in new[] { "tra_salon_1", "tra_salon_2", "tra_salon_3" }) { yield return new WaitForSeconds(6.5f); Log($"{CicloDiaNoche.I.Reloj.Texto}: descubiertas {Trampas.I.Descubiertas} · quedan [{Puestas}] · {MedidorFps.Fps:F1} fps"); yield return Captura(n); }
            Log($"salpicadas {Salpicado.Todos.Count} superficies · suéter de {Trampas.SueterDe}");

            CicloDiaNoche.I.PonerHora(13.985f);
            yield return IrA("junta_2");
            foreach (var n in new[] { "tra_junta_1", "tra_junta_2", "tra_junta_3", "tra_junta_4" })
            {
                yield return new WaitForSeconds(11f);
                Log($"{CicloDiaNoche.I.Reloj.Texto}: descubiertas {Trampas.I.Descubiertas} · directora en la junta {Directora.I.EnJunta} en {Directora.I.transform.position:F1} · maestras [{string.Join(", ", Companera.Todas.Where(c => c.Presente).Select(c => $"{c.name} {c.En} {c.transform.position:F1}"))}] · {MedidorFps.Fps:F1} fps");
                yield return Captura(n);
            }
            yield return new WaitForSeconds(10f);
            Log($"tanda: afuera del baño {Necesidad.Todas.Count(n => n.Autor != null)} · pendientes {e.enfermas}");
            Maestra.Teleportar(new Vector3(27.6f, 0.05f, -29.4f + 3.2f), new Vector3(24.2f, 0.1f, -25.6f));
            yield return EsperarZonas();
            yield return new WaitForSeconds(1f);
            yield return Captura("tra_tanda");
            Log($"foto: {(e.foto > 0 ? Cuenta.NombreDe(e.foto) : "NADIE")} · de cochina {e.cochina} · hechas {e.jugadas.Count} de 21 [{string.Join(", ", e.jugadas)}] · quedan [{Puestas}] · culpadas {Trampas.I.Culpadas}");
            var v = e.trampas.Find(t => t.id == Jugadas.Venganza);
            Log($"venganza: {(v != null ? Cuenta.NombreDe(v.grupo) : "NADIE")}");
            if (v != null) Trampas.I.Descubrir(v);
            yield return new WaitForSeconds(1.5f);
            Log($"después de la venganza: manos sucias {ManosSucias.Hay}");
            yield return Toma("tra_foto_2", new Vector3(10.0f, 0.05f, -9.5f), new Vector3(9.1f, 1.62f, -9.5f));
        }

        /// Lo que pide algo más que esperar: el ventilador, las llaves en la taza, la espalda, la foto, la intoxicación y que alguien llegue a la mitad.
        IEnumerator ProbarTravesuras2()
        {
            GestorTravesuras.I.sensibilidad = 0f;
            var e = VidaMaestra.I.Expediente;
            const EstadoPapel popo = EstadoPapel.Popo;
            CicloDiaNoche.I.PonerHora(6.2f);
            yield return PonerDe("salon_2", (Jugadas.Silla, 2, popo), (Jugadas.Cajon, 2, popo), (Jugadas.Ventilador, 2, popo));
            yield return Toma("tr2_vent_antes", new Vector3(-17.4f, 0.05f, -7.2f), new Vector3(-18.0f, 2.0f, -10.4f));
            FindObjectsByType<Apagador>().First(x => x.sala == "salon_2").Usar2(null);
            yield return new WaitForSeconds(1.2f);
            Log($"ventilador: descubierta {!Trampas.Hay(Jugadas.Ventilador, 2)} · salpicó {Salpicado.Todos.Count} superficies");
            yield return Captura("tr2_vent_despues");
            // las llaves: solo en una taza usada y sin jalar
            yield return IrA("banos_maestras");
            var taza = FindObjectsByType<Inodoro>().First(w => !w.descompuesto && w.name.Contains("maestras"));
            Trampas.TomarLlaves(3);
            Log($"llaves en taza limpia: «{taza.Accion2}» (no debe ofrecer echarlas)");
            Llenarse();
            taza.Usar2(Manos);
            for (float t = 0; t < 8f && taza.PorDescargar == 0; t += Time.deltaTime) yield return null;
            Log($"llaves en taza usada: «{taza.Accion2}»");
            taza.Usar2(Manos);
            yield return new WaitForSeconds(0.5f);
            Log($"llaves: puesta {Trampas.Hay(Jugadas.Llaves, 3)} · trae {Trampas.LlavesDe}");
            // con alguien ahí no se puede
            CicloDiaNoche.I.PonerHora(8.5f);
            yield return IrA("direccion");
            yield return new WaitForSeconds(1f);
            int antes = e.trampas.Count;
            FindObjectsByType<Nbp.Travesura>().First(x => x.id == Jugadas.Aire).Usar(Manos);
            yield return new WaitForSeconds(1f);
            Log($"con la directora presente: {(e.trampas.Count == antes && !Hud.I.PanelAbierto ? "no la dejó" : "SE PUDO")}");
            // la junta: por la espalda, y dos comidas malas a la vez
            foreach (var id in new[] { Jugadas.Garrafon, Jugadas.Pastel, Jugadas.Termo, Jugadas.Lonche }) { Trampas.I.Poner(Jugadas.Por(id), 3, id is Jugadas.Garrafon or Jugadas.Termo ? EstadoPapel.Pipi : popo, false); }
            CicloDiaNoche.I.PonerHora(14.0f);
            yield return IrA("junta_2");
            var ella = Companera.Todas.First(c => c.grupo == 3);
            for (float t = 0; t < 20f && !(ella.En == "junta" && ella.EnSuLugar); t += Time.deltaTime) yield return null;
            Llenarse();
            var espalda = ella.GetComponent<Espalda>();
            var frente = ella.transform.position - ella.transform.forward * 1.1f;
            Maestra.Teleportar(frente, ella.transform.position + Vector3.up);
            yield return null;
            Log($"de frente: {(espalda.Disponible ? "SE PUEDE" : "no se puede")}");
            Maestra.Teleportar(ella.transform.position + ella.transform.forward * 0.9f, ella.transform.position + Vector3.up * 1.2f);
            yield return new WaitForSeconds(0.3f);
            Log($"por atrás: {(espalda.Disponible ? "se puede" : "NO SE PUEDE")} · apunta {Manos.Objetivo == espalda}");
            yield return Captura("tr2_espalda");
            espalda.Usar(Manos);
            if (!Trampas.Hay(Jugadas.Foto, 3)) { Log("espalda: la estaban viendo"); Trampas.I.Poner(Jugadas.Por(Jugadas.Foto), 3, popo, false); }
            yield return IrA("junta_2");
            while (CicloDiaNoche.I.Reloj.Hora is >= 13f and < 14.72f) yield return null;
            Log($"foto: {(e.foto > 0 ? Cuenta.NombreDe(e.foto) : "NADIE")} · corrieron, afuera del baño {Necesidad.Todas.Count(n => n.Autor != null)} · pendientes {e.enfermas} · hechas [{string.Join(", ", e.jugadas)}]");
            yield return Toma("tr2_tanda", new Vector3(23.4f, 0.05f, -26.8f), new Vector3(20.6f, 0.05f, -25.4f));
            while (CicloDiaNoche.I.Reloj.Hora is >= 13f and < 14.92f) yield return null;
            for (float t = 0; t < 40f && Directora.I.EnJunta; t += Time.deltaTime) yield return null;
            Log($"acabó la junta: directora en junta {Directora.I.EnJunta} (debe ser False) · maestras presentes {Companera.Todas.Count(c => c.Presente)} (debe ser 0)");
            yield return Toma("tr2_foto", new Vector3(10.0f, 0.05f, -9.5f), new Vector3(9.1f, 1.62f, -9.5f));
        }

        /// La intendenta con el trapeador sucio: que el rastro se vea donde pisó.
        IEnumerator ProbarTrapeador()
        {
            GestorTravesuras.I.sensibilidad = 0f;
            CicloDiaNoche.I.PonerHora(11.9f);
            Trampas.I.Poner(Jugadas.Por(Jugadas.Trapeador), 0, EstadoPapel.Popo, false);
            CicloDiaNoche.I.PonerHora(11.99f);
            Maestra.Teleportar(new Vector3(19.4f, 0.05f, -2.2f), new Vector3(21.4f, 0.1f, -4.4f));
            yield return new WaitForSeconds(11f);
            Log($"rastro: {Mancha.Todas.Count} trazos · en [{string.Join(" ", Mancha.Todas.Select(m => m.Punto.ToString("F1")))}] · ella en {Intendenta.I.transform.position:F1}");
            var m = Mancha.Todas.FirstOrDefault(x => x.Punto.x > 24f);      // ya afuera
            if (m == null) yield break;
            yield return Apuntar(m.transform, _ => Manos.Objetivo == m);
            yield return new WaitForSeconds(0.5f);
            yield return Captura("trap_1");
            var ultimo = Mancha.Todas[^1].Punto;
            Maestra.Teleportar(new Vector3(m.Punto.x - 1.6f, 0.05f, m.Punto.z + 1.4f), Vector3.Lerp(m.Punto, ultimo, 0.25f));
            yield return new WaitForSeconds(0.5f);
            yield return Captura("trap_2");
        }

        /// Que se pueda llegar a todo lo del escritorio de una compañera, caminando por donde cabe.
        IEnumerator ProbarEscritorio()
        {
            GestorTravesuras.I.sensibilidad = 0f;
            CicloDiaNoche.I.PonerHora(6.2f);
            for (int g = 2; g <= 4; g++)
            {
                var piz = Buscar<AvisarGrupo>($"aviso_salon_{g}");
                if (piz == null) { yield return IrA("salon_4"); piz = Buscar<AvisarGrupo>($"aviso_salon_{g}"); }
                yield return Toma($"tr3_salon_{g}", new Vector3(piz.transform.position.x + 1.4f, 0.05f, -11.2f), new Vector3(piz.transform.position.x + 1f, 0.6f, -12.9f));
                var cajon = Buscar<Cajon>($"cajon_maestra_{g}");
                yield return Usar(cajon);
                yield return new WaitForSeconds(0.8f);
                Log($"salón {g}: cajón abierto {cajon.Abierto}");
                foreach (var id in new[] { Jugadas.Cajon, Jugadas.Silla, Jugadas.Bolsa, Jugadas.Zapatos, Jugadas.Sueter })
                {
                    var t = FindObjectsByType<Nbp.Travesura>().First(x => x.id == id && x.grupo == g);
                    yield return Apuntar(t.transform, _ => Manos.Objetivo == t);
                    Log($"salón {g} · {id}: {(Manos.Objetivo == t ? "se apunta" : "NO SE APUNTA")}");
                    if (g == 2 && id == Jugadas.Cajon) yield return Captura("tr3_cajon");
                }
            }
        }

        /// Vómito en cadena en la junta, quien juega que no se voltea, y con niños cerca, nada.
        IEnumerator ProbarVomito()
        {
            GestorTravesuras.I.sensibilidad = 0f;
            CicloDiaNoche.I.PonerHora(14.0f);
            yield return IrA("junta_2");
            for (float t = 0; t < 26f && Companera.Todas.Count(c => c.En == "junta" && c.EnSuLugar) < 3; t += Time.deltaTime) yield return null;
            var primera = Companera.Todas.First(c => c.En == "junta" && c.EnSuLugar);
            Maestra.Teleportar(new Vector3(7.7f, 0.05f, -7.4f), primera.transform.position + Vector3.up);
            yield return new WaitForSeconds(0.5f);
            Nauseas.Seguro = true;
            Nauseas.I.Quiza(primera, EstadoPapel.Popo, true);
            yield return new WaitForSeconds(3.4f);
            yield return Captura("vom_1");
            for (float t = 0; t < 25f && (Nauseas.I.Activa || Disimulo.I.Activo); t += Time.deltaTime) yield return null;
            Log($"cadena de {Nauseas.I.Ultima} · charcos {Vomitada.Vivas} · le tocó a quien juega {Nauseas.I.PropiasVeces} · medalla {VidaMaestra.I.Expediente.Tiene(Medallas.Cadena)} · {MedidorFps.Fps:F1} fps");
            yield return new WaitForSeconds(2f);
            yield return Toma("vom_2", new Vector3(7.7f, 0.05f, -7.6f), new Vector3(5.2f, 0.2f, -10.2f));
            Log($"ocupadas después: {string.Join(", ", Companera.Todas.Where(c => c.Presente).Select(c => $"{c.name} {c.En} {(c.EnSuLugar ? "en su lugar" : "caminando")}"))}");
            var charco = FindObjectsByType<Vomitada>().First();
            yield return Toma("vom_charco", charco.Punto + new Vector3(0.9f, 0.05f, 0.5f), charco.Punto);
            yield return Usar(charco);
            for (int k = 0; k < 3 && charco != null; k++) { yield return new WaitForSeconds(0.9f); charco.Usar(Manos); }
            yield return null;
            Log($"limpió uno: quedan {Vomitada.Vivas}");
            CicloDiaNoche.I.PonerHora(12.3f);
            yield return Toma("vom_ninos", new Vector3(-13.4f, 0.05f, -7.0f), new Vector3(-13.8f, 1.2f, -9.3f));
            for (float t = 0; t < 40f && !Companera.Todas.Exists(c => c.En == "salon_3" && c.EnSuLugar); t += Time.deltaTime) yield return null;
            var con = Companera.Todas.First(c => c.En == "salon_3");
            Nauseas.I.Quiza(con, EstadoPapel.Popo, true);
            yield return new WaitForSeconds(0.5f);
            Log($"con niños en el salón: {(Nauseas.I.Activa ? "LE GANÓ" : "nada")} (debe ser nada)");
        }

        IEnumerator Mirar(string nombre, Vector3 pie, Vector3 mira, float hasta, int cuantas, params Personaje[] quienes)
        {
            Maestra.Teleportar(pie, mira);
            yield return EsperarZonas();
            Maestra.Teleportar(pie, mira);
            int k = 0;
            float proxima = 0f;
            while (CicloDiaNoche.I.Reloj.Hora < hasta && CicloDiaNoche.I.Reloj.Hora > 5f && k < cuantas)
            {
                var actua = quienes.FirstOrDefault(q => q.Actuando);
                if (actua != null && Time.time > proxima)
                {
                    proxima = Time.time + 2.1f;
                    Maestra.Teleportar(pie, actua.transform.position + Vector3.up * 1.1f);
                    yield return null;
                    Log($"{nombre}_{k}: {actua.name} actúa · {CicloDiaNoche.I.Reloj.Texto} · quedan [{Puestas}] · {MedidorFps.Fps:F1} fps");
                    yield return Captura($"{nombre}_{k++}");
                }
                yield return null;
            }
        }

        /// Que se le vea hacerlo: lo de su salón, y la pista que se cae.
        IEnumerator ProbarActos()
        {
            GestorTravesuras.I.sensibilidad = 0f;
            var e = VidaMaestra.I.Expediente;
            CicloDiaNoche.I.PonerHora(6.2f);
            Trampas.SeCae = true;
            yield return PonerDe("salon_2", (Jugadas.Bolsa, 2, EstadoPapel.Pipi));
            yield return new WaitForSeconds(4.2f);
            var pista = FindObjectsByType<PistaCaida>().FirstOrDefault();
            Log($"pista: {(pista != null ? $"cayó en {pista.transform.position:F2}" : "NO CAYÓ")}");
            if (pista != null)
            {
                yield return Apuntar(pista.transform, _ => Manos.Objetivo == pista);
                Log($"pista: {(Manos.Objetivo == pista ? "se apunta" : "NO SE APUNTA")} · «{Manos.TextoAccion}»");
                yield return Captura("act_pista");
                pista.Usar(Manos);
                Log($"pista: quedó en la trampa {e.trampas[0].pista} (debe ser False)");
            }
            Trampas.SeCae = false;
            foreach (var id in new[] { Jugadas.Zapatos, Jugadas.Cajon, Jugadas.Silla, Jugadas.Sueter, Jugadas.Ventilador }) Trampas.I.Poner(Jugadas.Por(id), 2, EstadoPapel.Popo, false);
            FindObjectsByType<Apagador>().First(x => x.sala == "salon_2").Usar2(null);
            e.trampas[1].pista = true;                                 // esta no la recogió
            e.trampas[1].cayo = new Vector3(-18.9f, 0.04f, -11.4f);
            CicloDiaNoche.I.PonerHora(13.5f);
            yield return Mirar("act", new Vector3(-17.0f, 0.05f, -11.3f), new Vector3(-20f, 0.8f, -12.4f), 14.7f, 16, Companera.Todas.First(c => c.grupo == 2));
            Log($"salón: descubiertas {Trampas.I.Descubiertas} de 6 · quedan [{Puestas}] · suéter de {Trampas.SueterDe} · Miranda en {Companera.Todas.First(c => c.grupo == 2).En}");
        }

        /// En la junta, el teléfono, y las llaves en la taza.
        IEnumerator ProbarActos2()
        {
            GestorTravesuras.I.sensibilidad = 0f;
            Trampas.SeCae = false;
            var e = VidaMaestra.I.Expediente;
            CicloDiaNoche.I.PonerHora(8.4f);
            yield return IrA("direccion");
            Trampas.I.Poner(Jugadas.Por(Jugadas.Telefono), 0, EstadoPapel.Popo, false);
            yield return new WaitForSeconds(2f);
            e.trampas[0].cuando = MemoriaPapel.Ahora;
            yield return Mirar("act2_tel", new Vector3(10.6f, 0.05f, -8.6f), new Vector3(12.2f, 1f, -10.9f), 9.5f, 2, Directora.I);
            foreach (var id in new[] { Jugadas.Termo, Jugadas.Garrafon, Jugadas.Lonche, Jugadas.Salsa, Jugadas.Perfume }) Trampas.I.Poner(Jugadas.Por(id), 3, id is Jugadas.Lonche or Jugadas.Salsa ? EstadoPapel.Popo : EstadoPapel.Pipi, false);
            CicloDiaNoche.I.PonerHora(14.0f);
            yield return Mirar("act2", new Vector3(6.3f, 0.05f, -7.3f), new Vector3(5f, 1f, -10f), 14.86f, 14, Companera.Todas.Cast<Personaje>().Append(Directora.I).ToArray());
            // si alguien le jala
            Trampas.TomarLlaves(4);
            Trampas.I.EcharLlaves("inodoro_maestras_1");
            int antes = e.cochina;
            Trampas.Jalaron("inodoro_maestras_1");
            Trampas.I.Descubrir(e.trampas.Find(x => x.id == Jugadas.Llaves));
            Log($"jalada: puntos de más {e.cochina - antes} (debe ser 0) · quedan [{Puestas}]");
        }

        /// Cada quien de cerca, por el frente y por atrás; las cuatro maestras, además, con su suéter.
        IEnumerator ProbarRopa()
        {
            GestorTravesuras.I.sensibilidad = 0f;
            CicloDiaNoche.I.PonerHora(14.0f);
            yield return IrA("junta_2");
            for (float t = 0; t < 30f && (Companera.Todas.Count(c => c.En == "junta" && c.EnSuLugar) < 3 || Directora.I.transform.position.z > -8.9f); t += Time.deltaTime) yield return null;
            foreach (var p in Companera.Todas.Where(c => c.Presente).Cast<Personaje>().Append(Directora.I).ToArray())
                foreach (var (lado, dir) in new[] { ("frente", -1f), ("lado", 0f), ("atras", 1f) })
                {
                    if (lado == "lado" && p is Companera) p.PonerseSueter("nada");
                    var d = dir != 0f ? p.transform.forward * dir : p.transform.right;
                    Maestra.Teleportar(p.transform.position + d * 1.35f + Vector3.up * 0.05f, p.transform.position + Vector3.up * 0.95f);
                    yield return new WaitForSeconds(0.35f);
                    yield return Captura($"ropa_{p.name}_{lado}");
                }
            Log($"fps {MedidorFps.Fps:F1}");
        }

        /// La bolsa, el suéter, el ventilador, el refrigerador y el viaje por las llaves.
        IEnumerator ProbarActos3()
        {
            GestorTravesuras.I.sensibilidad = 0f;
            Trampas.SeCae = false;
            var e = VidaMaestra.I.Expediente;
            CicloDiaNoche.I.PonerHora(6.2f);
            yield return IrA("salon_2");
            FindObjectsByType<Apagador>().First(x => x.sala == "salon_2").Usar2(null);
            foreach (var id in new[] { Jugadas.Bolsa, Jugadas.Sueter, Jugadas.Ventilador }) Trampas.I.Poner(Jugadas.Por(id), 2, EstadoPapel.Pipi, false);
            CicloDiaNoche.I.PonerHora(13.55f);
            yield return Mirar("act3", new Vector3(-16.6f, 0.05f, -10.0f), new Vector3(-20f, 0.8f, -12.4f), 14.6f, 14, Companera.Todas.First(c => c.grupo == 2));
            Log($"salón: descubiertas {Trampas.I.Descubiertas} de 3 · suéter de {Trampas.SueterDe} · ventilador prendido {Apagador.AireDe("salon_2")}");
            Trampas.I.Poner(Jugadas.Por(Jugadas.Lonche), 3, EstadoPapel.Pipi, false);
            Trampas.TomarLlaves(3);
            Trampas.I.EcharLlaves("inodoro_maestras_0");
            e.trampas.Find(t => t.id == Jugadas.Lonche).cuando = MemoriaPapel.Ahora + 0.1f;
            var yunina = Companera.Todas.First(c => c.grupo == 3);
            yield return Mirar("act3_refri", new Vector3(7.7f, 0.05f, -11.2f), new Vector3(6f, 1f, -9f), 14.84f, 4, yunina);
            while (CicloDiaNoche.I.Reloj.Hora < 14.8f && CicloDiaNoche.I.Reloj.Hora > 5f) yield return null;
            for (float t = 0; t < 12f && !yunina.Actuando; t += Time.deltaTime) yield return null;
            Log($"llaves: Yunina las busca {yunina.Actuando} · {CicloDiaNoche.I.Reloj.Texto}");
            yield return Captura("act3_llaves_0");
            yield return IrA("banos_maestras");
            for (float t = 0; t < 70f && e.trampas.Exists(x => x.id == Jugadas.Llaves); t += Time.deltaTime) yield return null;
            Log($"llaves: {(e.jugadas.Contains(Jugadas.Llaves) ? "las encontró" : "NO")} · Yunina en {yunina.transform.position:F1} · {CicloDiaNoche.I.Reloj.Texto}");
            Maestra.Teleportar(yunina.transform.position + new Vector3(0.5f, 0.05f, -1.5f), yunina.transform.position + Vector3.up * 0.9f);
            foreach (var n in new[] { "act3_llaves_1", "act3_llaves_2", "act3_llaves_3" }) { yield return new WaitForSeconds(0.4f); yield return Captura(n); yield return new WaitForSeconds(1.7f); }
            for (float t = 0; t < 14f && yunina.Presente; t += Time.deltaTime) yield return null;
            Log($"se fue a su casa {!yunina.Presente}");
        }
    }
}
