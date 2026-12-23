using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace Nbp
{
    /// <summary>
    /// Escenarios del bloque M y de J3 (ver PruebaAutomatica):
    ///   higiene    periodo, cambio de toalla con y sin repuesto, usar la taza con la puerta cerrada y abierta, y limpiarse
    ///   banos      los tres baños: contar cubículos, entrar caminando a cada uno y usar el accesible con la puerta cerrada y abierta
    ///   banoslimpieza  un papel en cada cubículo y la taza accesible tapada: la intendenta limpia los tres baños
    ///   olor       Juana lo nota de cerca; y los pedos que se salen solos
    ///   ronda      la directora sale: no encuentra a la maestra, luego sí, y con permiso; su oficina se queda sola
    ///   guardar    casilleros y gabinetes: abrirlos, tomar, esconder y sacar, el candado y la libreta
    ///   gente      los niños y las maestras en el salón, la alberca, el recreo y el desayuno de Diana, con fps en cada lugar
    ///   salida     formar al grupo desde el pizarrón, llevarlo a la reja y entregarlo
    ///   culpa      las maldades de las otras maestras: pistas, acusar bien, acusar mal, y cuando se la echan a ella
    ///   costo      cuántos milisegundos cuesta cada cosa en un salón lleno (niños, cuartos de junto, maestra)
    ///   multitud   cuántas personas caminando aguanta el teléfono
    /// </summary>
    public partial class PruebaAutomatica
    {
        static Higiene Higiene => VidaMaestra.I.Higiene;

        IEnumerator Escena()
        {
            yield return null;
            while (Disimulo.I.Activo) yield return null;
            yield return new WaitForSeconds(0.4f);
        }

        IEnumerator Captura(string nombre)
        {
            Log("captura " + nombre);
            yield return new WaitForSeconds(2.2f);
        }

        IEnumerator ProbarHigiene()
        {
            GestorTravesuras.I.sensibilidad = 0f;
            CicloDiaNoche.I.PonerHora(15f);
            yield return IrA("comedor");
            Cuerpo.I.QuitarseToalla();
            yield return null;
            Log($"fuera de sus días: empezó {Disimulo.I.Activo} (debe ser False)");
            Higiene.inicio = MemoriaPapel.Ahora - 11f;
            yield return new WaitForSeconds(0.8f);
            Log($"en sus días · {Higiene.HorasPuesta(MemoriaPapel.Ahora):F0} h · ya casi {Higiene.YaCasi(MemoriaPapel.Ahora)} · olor {Higiene.Olor(MemoriaPapel.Ahora):F2}");
            yield return Captura("higiene_ya_casi");
            Higiene.inicio -= 5f;
            yield return new WaitForSeconds(0.8f);
            Log($"cinco horas más: olor {Higiene.Olor(MemoriaPapel.Ahora):F2}");
            Cuerpo.I.QuitarseToalla();
            yield return Escena();
            Log($"se cambió: repuestos {Higiene.bolso} · de papel {Higiene.dePapel} · olor {Higiene.Olor(MemoriaPapel.Ahora):F2} · en la mano {Manos.Cargando?.nombre}");
            Manos.Soltar();
            Higiene.puesta -= 5f;
            Cuerpo.I.QuitarseToalla();
            yield return Escena();
            Log($"sin repuesto: de papel {Higiene.dePapel} · aguanta {Higiene.Aguanta(MemoriaPapel.Ahora):F0} h");
            Manos.Soltar();

            // la taza, con la puerta cerrada y abierta; a esta hora hay compañeras y nadie de a de veras
            CicloDiaNoche.I.PonerHora(9f);
            yield return IrA("banos_ninas");
            GestorTravesuras.I.sensibilidad = 3f;
            Higiene.EnSuCasa(MemoriaPapel.Ahora);
            var wc = Buscar<Inodoro>("inodoro_maestras_0");
            var cub = FindObjectsByType<Puerta>().Where(p => p.name.StartsWith("puerta_cubiculo_maestras")).OrderBy(p => Vector3.Distance(p.transform.position, wc.transform.position)).First();
            foreach (bool abierta in new[] { false, true, true })
            {
                if (abierta) cub.Abrir(); else cub.Cerrar();
                yield return new WaitForSeconds(0.9f);
                Digestion.amarillo = Digestion.cafe = 60f;
                int antes = Cuerpo.I.Cachada, quejas = Quejas.Total;
                Maestra.Teleportar(new Vector3(wc.transform.position.x, 0.05f, wc.transform.position.z - 0.85f), wc.transform.position);
                yield return new WaitForSeconds(0.3f);
                Log($"puerta {(abierta ? "abierta" : "cerrada")}: «{Manos.TextoAccion}» y «{Manos.TextoAccion2}»");
                Manos.Accion2();
                yield return new WaitForSeconds(2.2f);
                if (abierta && quejas == 0 && Cuerpo.I.Cachada == 1) Log("captura puerta_abierta");
                yield return Escena();
                Log($"cacharon {Cuerpo.I.Cachada - antes} · quejas nuevas {Quejas.Total - quejas} · sucia {Cuerpo.I.Sucia} · sigue «{Manos.TextoAccion2}»");
                var rollo = FindObjectsByType<RolloPapel>().OrderBy(r => Vector3.Distance(r.transform.position, wc.transform.position)).First();
                float metros = rollo.Metros;
                Manos.Accion2();
                yield return Escena();
                Log($"se limpió: sucia {Cuerpo.I.Sucia} · gastó {metros - rollo.Metros:F1} m de papel");
                Manos.Accion();
                yield return new WaitForSeconds(6.5f);
            }

        }

        static readonly string[] losBanos = { "ninos", "ninas", "maestras" };

        static List<Inodoro> TazasDe(string bano) => FindObjectsByType<Inodoro>().Where(w => w.name.StartsWith($"inodoro_{bano}_")).OrderBy(w => w.transform.position.x).ToList();

        /// Los tres baños: cuántos cubículos hay, entrar caminando a cada uno, y usar el accesible con la puerta cerrada y abierta.
        IEnumerator ProbarBanos()
        {
            CicloDiaNoche.I.PonerHora(9f);
            GestorTravesuras.I.sensibilidad = 0f;
            var cc = Maestra.GetComponent<CharacterController>();
            foreach (var b in losBanos)
            {
                CicloDiaNoche.I.PonerHora(9f);                       // entre el minuto 20 y el 30 hay niños
                yield return IrA("banos_" + b);
                yield return new WaitForSeconds(1.5f);
                var tazas = TazasDe(b);
                Log($"baño {b}: {tazas.Count} cubículos · descompuestos {tazas.Count(t => t.descompuesto)} · accesible {tazas.Any(t => t.name.EndsWith("_accesible"))} · {MedidorFps.Fps:F1} fps");
                yield return Captura("bano_" + b);
                foreach (var t in tazas)
                {
                    var puerta = FindObjectsByType<Puerta>().FirstOrDefault(p => p.name == t.name.Replace("inodoro_", "puerta_cubiculo_").Replace("_roto", ""));
                    if (puerta == null) { Log($"{t.name}: sin puerta (la vencida)"); continue; }
                    float x = puerta.GetComponent<Renderer>().bounds.center.x, linea = puerta.transform.position.z;
                    puerta.Abrir();
                    yield return new WaitForSeconds(0.7f);
                    Maestra.Teleportar(new Vector3(x, 0.05f, linea - 0.6f), new Vector3(x, 1.2f, linea + 1f));
                    yield return null;
                    for (int k = 0; k < 45; k++) { cc.Move(new Vector3(0, -0.01f, 0.05f)); if (k % 5 == 0) yield return null; }
                    float adentro = Maestra.transform.position.z - linea;
                    Log($"{t.name}: puerta {puerta.Angulo:F0}° · entró {adentro:F2} m {(adentro > 0.3f ? "bien" : "NO CABE")}");
                    if (t.name.EndsWith("_accesible")) continue;
                    puerta.Cerrar();
                }
                var acc = tazas.First(t => t.name.EndsWith("_accesible"));
                var suya = Buscar<Puerta>($"puerta_cubiculo_{b}_accesible");
                Maestra.Teleportar(new Vector3(acc.transform.position.x - 0.55f, 0.05f, suya.transform.position.z - 0.95f), acc.transform.position + Vector3.up * 0.25f);
                yield return Captura("accesible_" + b);
                suya.Cerrar();
                yield return new WaitForSeconds(0.8f);
                float poste = suya.transform.position.x;
                foreach (var (lado, ojo, mira) in new[] { ("bisagra", -0.35f, 0.03f), ("jaladera", 0.55f, 0.95f) })      // de cerca: no se debe ver para adentro
                {
                    Maestra.Teleportar(new Vector3(poste + ojo, 0.05f, suya.transform.position.z - 0.75f), new Vector3(poste + mira, 1f, suya.transform.position.z));
                    yield return Captura($"orilla_{b}_{lado}");
                }
                bool abierta = b == "ninas";
                if (abierta) suya.Abrir(); else suya.Cerrar();
                yield return new WaitForSeconds(0.8f);
                Digestion.amarillo = Digestion.cafe = 60f;
                Maestra.Teleportar(new Vector3(acc.transform.position.x - 0.5f, 0.05f, acc.transform.position.z - 0.55f), acc.transform.position);
                yield return new WaitForSeconds(0.4f);
                Log($"accesible de {b}, puerta {(abierta ? "abierta" : "cerrada")}: «{Manos.TextoAccion}» y «{Manos.TextoAccion2}» · agua a {acc.transform.position.y:F2} m");
                Manos.Accion2();
                yield return Escena();
                var rollo = Buscar<RolloPapel>($"papel_{b}_accesible");
                float metros = rollo.Metros;
                Manos.Accion2();
                yield return Escena();
                Log($"se limpió: sucia {Cuerpo.I.Sucia} · gastó {metros - rollo.Metros:F1} m del rollo accesible");
                while (acc.PorDescargar > 0) { Manos.Accion(); yield return new WaitForSeconds(7.2f); }
            }
        }

        /// Un papel en cada cubículo y la taza accesible tapada, en los tres baños: la intendenta debe dejar todo limpio sin meterse en los paneles.
        IEnumerator ProbarLimpiezaDeBanos()
        {
            CicloDiaNoche.I.PonerHora(11.9f);
            GestorTravesuras.I.sensibilidad = 0f;
            yield return IrA("banos_ninas");
            var materiales = FindObjectsByType<PapelEnZona>().First(p => p.zona == "banos").materiales;
            PedazoPapel Papel(float largo, Vector3 donde) => PedazoPapel.Crear(new RegistroPapel { origen = "banos", zona = "banos", largo = largo, semilla = 5, estado = EstadoPapel.Limpio }, materiales, donde);
            foreach (var b in losBanos)
                foreach (var t in TazasDe(b))
                {
                    if (!t.name.EndsWith("_accesible")) { Papel(1.2f, t.transform.position + new Vector3(0, 0.1f, -0.42f)); continue; }
                    t.Recibir(Papel(4f, t.transform.position + Vector3.up * 0.2f));
                    t.Usar(Manos);
                }
            yield return new WaitForSeconds(2.5f);
            int Faltan(string b) => Evidencias.ALaVista("banos").Count(e => GestorZonas.I.SalaEn(e.Punto)?.id == "banos_" + b);
            Log($"antes: {string.Join(", ", losBanos.Select(b => $"{b} {Faltan(b)}"))} (6 en cada uno)");
            CicloDiaNoche.I.PonerHora(12f);
            var inte = Intendenta.I;
            yield return null;
            yield return null;
            var encimada = new Dictionary<string, int>();
            float limite = Time.realtimeSinceStartup + 110f, foto = 0f;
            Time.timeScale = 6f;
            while (inte.EnTurno && losBanos.Sum(Faltan) > 0 && Time.realtimeSinceStartup < limite)
            {
                var donde = inte.transform.position;
                if (GestorZonas.I.ZonaEn(donde) == "banos" && !Rutas.HayLugar(donde))
                {
                    string c = $"({donde.x:F1}, {donde.z:F1})";
                    encimada[c] = encimada.TryGetValue(c, out var n) ? n + 1 : 1;
                }
                var acc = Buscar<Inodoro>("inodoro_maestras_accesible").transform.position;
                if (foto == 0f && Vector3.Distance(donde, acc) < 1f)
                {
                    foto = 1f;
                    Maestra.Teleportar(new Vector3(acc.x - 0.9f, 0.05f, acc.z - 2.3f), acc + new Vector3(-0.4f, 0.8f, 0));
                    Time.timeScale = 1f;
                    yield return new WaitForSeconds(1.2f);
                    yield return Captura("intendenta_accesible");
                    Time.timeScale = 6f;
                }
                yield return null;
            }
            Time.timeScale = 1f;
            Log($"después: {string.Join(", ", losBanos.Select(b => $"{b} {Faltan(b)}"))} · limpió {inte.Limpiadas} · tapadas {FindObjectsByType<Inodoro>().Count(w => w.Tapado)} · {CicloDiaNoche.I.Reloj.Texto}");
            Log(encimada.Count == 0 ? "no se metió en ningún panel" : "encimada en: " + string.Join(", ", encimada.Select(e => $"{e.Key}×{e.Value}")));
        }

        /// El olor lo nota Juana de cerca; y los gases salen solos.
        IEnumerator ProbarOlor()
        {
            CicloDiaNoche.I.PonerHora(9f);
            GestorTravesuras.I.sensibilidad = 3f;
            yield return IrA("cafeteria_barra");
            Higiene.Ensuciar(EstadoPapel.Popo, MemoriaPapel.Ahora - 3f);
            ManosSucias.I.Lavar();
            int puntos = Expediente.puntos = 50, notadas = Olor.I.VecesNotada;
            Maestra.Teleportar(new Vector3(24.3f, 0.05f, -12.05f), Juana.I.transform.position + Vector3.up * 1.25f);
            float limite = Time.time + 25f;
            while (Olor.I.VecesNotada == notadas && Time.time < limite) yield return null;
            yield return new WaitForSeconds(0.6f);
            Log($"olor {Higiene.Olor(MemoriaPapel.Ahora):F2}: lo notaron {Olor.I.VecesNotada - notadas} · {puntos} → {Expediente.puntos} puntos");
            yield return Captura("juana_olor");
            Higiene.Limpiar();
            Digestion.gases = 80f;
            Digestion.proximoGas = 0.05f;
            int pedos = Cuerpo.I.Pedos;
            Time.timeScale = 8f;
            yield return new WaitForSeconds(120f);
            Time.timeScale = 1f;
            Log($"inflada, en una hora del juego: {Cuerpo.I.Pedos - pedos} pedos solos · gases {Digestion.gases:F0}");
        }

        IEnumerator ProbarRonda()
        {
            Directora.RondaEnPruebas = true;
            GestorTravesuras.I.sensibilidad = 0f;
            var reloj = CicloDiaNoche.I;
            IEnumerator Dia(string donde, bool permiso)
            {
                do reloj.Reloj.Dia++; while (reloj.Reloj.FinDeSemana || !Supervision.Sale(reloj.Reloj.Dia, 0));
                int dia = reloj.Reloj.Dia, hechas = Directora.I.RondasHechas;
                Expediente.faltasHoy = 0;
                reloj.PonerHora(permiso ? Supervision.Hora(dia, 0) - 0.15f : 8.05f);
                if (permiso) { Higiene.inicio = MemoriaPapel.Ahora - 11f; Higiene.puesta = -1000f; Higiene.bolso = 0; }
                yield return IrA("direccion");
                yield return new WaitForSeconds(0.6f);
                if (permiso)
                {
                    var p = Directora.I.GetComponent<PedirPermiso>();
                    yield return new WaitForSeconds(4f);
                    Maestra.Teleportar(new Vector3(12.2f, 0.05f, -9.45f), Directora.I.transform.position + Vector3.up * 1.0f);
                    yield return new WaitForSeconds(0.3f);
                    Log($"frente a la directora: «{Manos.TextoAccion}» · disponible {p.Disponible}");
                    p.Usar(Manos);
                    yield return new WaitForSeconds(0.4f);
                    Log($"le presta su gabinete {Directora.I.PrestaSuGabinete} · permiso hasta {Hud.Hora(Expediente.permisoHasta)}");
                    yield return Captura("permiso");
                }
                reloj.PonerHora(Supervision.Hora(dia, 0) + 0.005f);
                yield return new WaitForSeconds(1.2f);
                Log($"día {dia}, {reloj.Reloj.Texto}: de ronda {Directora.I.DeRonda} · su oficina sola {!Directora.I.EnSuOficina}");
                yield return IrA(donde);
                float limite = Time.time + 260f;
                bool foto = false;
                Time.timeScale = 6f;
                while (Directora.I.RondasHechas == hechas && Time.time < limite)
                {
                    if (!foto && donde == "salon_1" && GameObject.Find("puerta_salon_1").GetComponent<Puerta>().TerminoDeAbrir)
                    {
                        foto = true;
                        Time.timeScale = 0.4f;                         // que alcance la captura
                        Maestra.Teleportar(new Vector3(-24.6f, 0.05f, -9.2f), Directora.I.transform.position + Vector3.up * 1.2f);
                        yield return null;
                        Log("captura ronda");
                        yield return new WaitForSecondsRealtime(2.2f);
                        Time.timeScale = 6f;
                    }
                    yield return null;
                }
                Time.timeScale = 1f;
                Log($"en {donde}, permiso {permiso}: rondas {Directora.I.RondasHechas - hechas} · faltas {Expediente.faltasHoy} · bien {Expediente.rondasBien} · {reloj.Reloj.Texto} · a {Vector3.Distance(Directora.I.transform.position, new Vector3(12.2f, 0.03f, -10.98f)):F2} m de su silla");
            }
            yield return Dia("patio", false);
            int antes = Expediente.dinero;
            Expediente.horasHoy = 5f;
            Expediente.quejasHoy = 0;
            reloj.PonerHora(13.99f);
            yield return new WaitForSeconds(2.5f);
            Log($"con una falta cobró ${Expediente.dinero - antes} (la mitad de {Rangos.Sueldo(Expediente.Rango)})");
            yield return Dia("salon_1", false);
            yield return Dia("patio", true);
        }

        IEnumerator ProbarGuardar()
        {
            GestorTravesuras.I.sensibilidad = 0f;
            CicloDiaNoche.I.PonerHora(15f);
            yield return IrA("comedor");
            PuertaMueble De(string n) => Buscar<PuertaMueble>(n);
            CosaGuardada Que(TipoGuardado t) => FindObjectsByType<CosaGuardada>().First(c => c.tipo == t);
            yield return Usar(De("casillero_5"));
            Log($"con candado: abierta {De("casillero_5").Abierta} (debe ser False)");
            Log($"el 4 empieza abierto {De("casillero_4").Abierta}");
            De("casillero_4").Cerrar();
            Que(TipoGuardado.MisToallas).gameObject.name = "guarda_toallas";
            yield return new WaitForSeconds(1f);
            Maestra.Teleportar(new Vector3(22.35f, 0.05f, -11.72f), Que(TipoGuardado.MisToallas).transform.position);
            yield return new WaitForSeconds(0.3f);
            Log($"cerrado, apuntando adentro: «{Manos.TextoAccion}» (debe abrir el casillero)");
            Manos.Accion();
            yield return new WaitForSeconds(1f);
            Log($"abierto: «{Manos.TextoAccion}»");
            int bolso = Higiene.bolso;
            Manos.Accion();
            yield return new WaitForSeconds(0.5f);
            Log($"toallas en el bolso: de {bolso} a {Higiene.bolso} · en el casillero {Higiene.casillero}");
            yield return Captura("casillero_1");
            // esconder un papel sucio y sacarlo
            var papel = PedazoPapel.Crear(new RegistroPapel { origen = "administracion", zona = "administracion", largo = 0.5f, semilla = 7, estado = EstadoPapel.Popo, cuando = MemoriaPapel.Ahora }, Cuerpo.I.materiales, Manos.PuntoCarga);
            Manos.Tomar(papel.Agarrable);
            var rincon = Buscar<Escondite>("esconde_casillero_1");
            Maestra.Teleportar(new Vector3(22.25f, 0.05f, -11.72f), rincon.transform.position);
            papel.Agarrable.Cuerpo.position = Manos.PuntoCarga;
            yield return new WaitForSeconds(0.4f);
            Log($"con papel sucio: «{Manos.TextoAccion}»");
            Manos.Accion();
            yield return new WaitForSeconds(0.4f);
            Log($"escondido: en la mano {(Manos.Cargando ? Manos.Cargando.nombre : "nada")} · a la vista {papel.ALaVista} · ahora «{Manos.TextoAccion}»");
            Manos.Accion();
            yield return new WaitForSeconds(0.4f);
            Log($"de vuelta: {Manos.Cargando?.nombre} · activo {papel.gameObject.activeSelf}");
            papel.Desaparecer(true);
            De("casillero_2").Usar(Manos);
            Higiene.Ensuciar(EstadoPapel.Popo, MemoriaPapel.Ahora - 2f);
            float olor = Higiene.Olor(MemoriaPapel.Ahora);
            Que(TipoGuardado.Perfume).Usar(Manos);
            Log($"perfume: olor de {olor:F2} a {Higiene.Olor(MemoriaPapel.Ahora):F2}");
            Higiene.Limpiar();

            CicloDiaNoche.I.PonerHora(9.2f);
            yield return IrA("direccion");
            yield return new WaitForSeconds(0.8f);
            yield return Usar(De("gabinete_1"));
            Log($"con la directora: gabinete abierto {De("gabinete_1").Abierta} (debe ser False)");
            CicloDiaNoche.I.PonerHora(15.2f);
            yield return new WaitForSeconds(0.6f);
            foreach (var g in new[] { "gabinete_1", "gabinete_2", "gabinete_3" }) { yield return Usar(De(g)); yield return new WaitForSeconds(0.7f); }
            Digestion.riesgo = 70f;
            foreach (var t in new[] { TipoGuardado.ToallasDireccion, TipoGuardado.Remedio, TipoGuardado.Libreta })
            {
                var c = Que(t);
                Maestra.Teleportar(new Vector3(c.transform.position.x, 0.05f, -7.7f), c.transform.position);
                yield return new WaitForSeconds(0.3f);
                Log($"{t}: «{Manos.TextoAccion}»");
                Manos.Accion();
                yield return new WaitForSeconds(0.6f);
            }
            Log($"bolso {Higiene.bolso} · riesgo {Digestion.riesgo:F0} · secretos {Expediente.secretos.Count}");
            Maestra.Teleportar(new Vector3(12.4f, 0.05f, -8.1f), new Vector3(12.4f, 0.5f, -6.3f));
            yield return new WaitForSeconds(0.4f);
            yield return Captura("gabinetes");
            Hud.I.AbrirExpediente();
            yield return new WaitForSeconds(0.4f);
            yield return Captura("expediente_nuevo");
            Hud.I.CerrarPaneles();
        }

        // ------------------------------------------------------------ J3: la gente

        static string Resumen()
        {
            var ninos = string.Join(", ", Nino.Todos.Where(n => n.Estado != Nino.Modo.Guardado).GroupBy(n => $"{n.Lugar} {n.Estado}").Select(g => $"{g.Count()} {g.Key}"));
            var maestras = string.Join(", ", Companera.Todas.Where(c => c.Presente).Select(c => $"{c.name} en {c.En}"));
            return $"niños [{ninos}] · maestras [{maestras}]";
        }

        IEnumerator Foto(string nombre, float hora, string vista, Vector3? donde = null, Vector3? mira = null)
        {
            CicloDiaNoche.I.PonerHora(hora);
            yield return IrA(vista);
            if (donde != null) Maestra.Teleportar(donde.Value, mira.Value);
            yield return new WaitForSeconds(4.5f);
            Log($"{nombre} · {CicloDiaNoche.I.Reloj.Texto} · {MedidorFps.Fps:F1} fps (peor {MedidorFps.PeorMs:F0} ms) · {Resumen()}");
            yield return Captura(nombre);
        }

        IEnumerator ProbarGente()
        {
            GestorTravesuras.I.sensibilidad = 0f;
            Log($"juega {Cuenta.Quien} · salón {Cuenta.Grupo}");
            yield return Foto("gente_entrada", 7.7f, "patio");
            yield return Foto("gente_salon_1", 8.6f, "salon_1", new Vector3(-25.7f, 0.05f, -9.3f), new Vector3(-22f, 0.7f, -9.6f));
            Cuerpo.I.Dejar(EstadoPapel.Popo);
            yield return null;
            Log($"con niños: empezó {Disimulo.I.Activo} (debe ser False)");
            yield return Foto("gente_salon_2", 8.6f, "salon_2");
            yield return Foto("gente_salon_4", 8.6f, "salon_4");
            yield return Foto("gente_alberca", 9.7f, "alberca", new Vector3(22.2f, 0.05f, 13.6f), new Vector3(21.6f, -0.2f, 18.5f));
            yield return Foto("gente_recreo", 10.6f, "juegos");
            yield return Foto("gente_explanada", 10.6f, "explanada");
            CicloDiaNoche.I.PonerHora(11.05f);
            yield return IrA("comedor");
            Time.timeScale = 4f;
            for (float t = 0; t < 120f && !Companera.Todas.First(c => c.grupo == 4).Desayunando; t += Time.deltaTime) yield return null;
            Time.timeScale = 1f;
            Log($"Diana sentada a desayunar {Companera.Todas.First(c => c.grupo == 4).Desayunando} · {CicloDiaNoche.I.Reloj.Texto}");
            yield return Foto("gente_desayuno", 11.2f, "comedor", new Vector3(23.6f, 0.05f, -12.6f), new Vector3(23.05f, 1.0f, -14.45f));
            yield return Foto("gente_biblioteca", 11.15f, "biblioteca");
            // suena la salida al receso: se paran y salen por la puerta, y la maestra también
            yield return Foto("antes_del_receso", 10.40f, "salon_2");
            CicloDiaNoche.I.PonerHora(10.5f);
            yield return new WaitForSeconds(2.5f);
            Log($"suena el receso · {Resumen()}");
            yield return Captura("salen_al_receso");
            yield return new WaitForSeconds(9f);
            Log($"ya salieron · {Resumen()}");
        }

        /// Camina hacia la reja jalando la fila.
        IEnumerator LlevarALaReja()
        {
            Time.timeScale = 3f;
            foreach (var p in new[] { new Vector3(-25.9f, 0, -6.8f), new Vector3(-25.9f, 0, -4.4f), new Vector3(0f, 0, -4.2f), new Vector3(0f, 0, -21f) })
            {
                var q = new Vector3(Maestra.transform.position.x, 0f, Maestra.transform.position.z);
                while (q != p)
                {
                    q = Vector3.MoveTowards(q, p, 2.2f * Time.deltaTime);
                    Maestra.Teleportar(q + Vector3.up * 0.05f, p + Vector3.up * 1.5f + (p - q).normalized * 3f);
                    yield return null;
                }
            }
            Time.timeScale = 1f;
            yield return new WaitForSeconds(0.5f);
        }

        IEnumerator ProbarSalida()
        {
            GestorTravesuras.I.sensibilidad = 0f;
            CicloDiaNoche.I.PonerHora(12.2f);
            yield return IrA("salon_1");
            yield return new WaitForSeconds(2f);
            Maestra.Teleportar(new Vector3(-25.4f, 0.05f, -9.3f), new Vector3(-26.8f, 1.3f, -9.3f));
            yield return new WaitForSeconds(0.4f);
            Log($"frente al pizarrón a las 12:12: «{Manos.TextoAccion}»");
            Manos.Accion();
            CicloDiaNoche.I.PonerHora(12.9f);
            yield return new WaitForSeconds(0.5f);
            Log($"a las 12:54: «{Manos.TextoAccion}» · avisados {Grupos.I.Avisados}");
            Manos.Accion();
            yield return new WaitForSeconds(1.5f);
            Log($"en fila {Grupos.I.EnFila} · contigo {Grupos.I.Contigo}");
            GameObject.Find("puerta_salon_1").GetComponent<Puerta>().Abrir();
            CicloDiaNoche.I.PonerHora(13.02f);
            int antes = Expediente.dinero;
            yield return LlevarALaReja();
            Maestra.Teleportar(Maestra.transform.position, Maestra.transform.position + new Vector3(0.2f, 0.9f, 4f));
            yield return new WaitForSeconds(0.4f);
            Log($"en la reja · contigo {Grupos.I.Contigo} · en fila {Grupos.I.EnFila} · entregó {Expediente.entregoHoy} · +${Expediente.dinero - antes} · {MedidorFps.Fps:F1} fps");
            yield return Captura("entrega");
            yield return new WaitForSeconds(6f);
            Log($"después: {Resumen()}");
            CicloDiaNoche.I.PonerHora(13.6f);
            yield return new WaitForSeconds(1.5f);
            Log($"a las 13:36: {Resumen()}");
        }

        IEnumerator Medir(string que)
        {
            yield return new WaitForSeconds(0.8f);
            int cuadros = Time.frameCount;
            float t0 = Time.realtimeSinceStartup;
            yield return new WaitForSecondsRealtime(3f);
            float ms = (Time.realtimeSinceStartup - t0) * 1000f / (Time.frameCount - cuadros);
            Log($"costo · {que}: {ms:F1} ms ({1000f / ms:F1} fps)");
        }

        IEnumerator ProbarCosto()
        {
            GestorTravesuras.I.sensibilidad = 0f;
            CicloDiaNoche.I.PonerHora(8.6f);
            yield return IrA("salon_1");
            Maestra.Teleportar(new Vector3(-25.7f, 0.05f, -9.3f), new Vector3(-22f, 0.7f, -9.6f));
            Application.targetFrameRate = 60;
            yield return new WaitForSeconds(3f);
            yield return Medir("todo");
            CuartosTapados.Activo = false;
            yield return Medir("dibujando los cuartos de junto");
            CuartosTapados.Activo = true;
            Grupos.I.enabled = false;
            foreach (var n in Nino.Todos) n.gameObject.SetActive(false);
            yield return Medir("sin niños");
            foreach (var c in Companera.Todas) c.gameObject.SetActive(false);
            yield return Medir("sin niños ni maestras");
            Hud.I.gameObject.SetActive(false);
            yield return Medir("sin interfaz");
            Camera.main.GetComponent<UnityEngine.Rendering.Universal.UniversalAdditionalCameraData>().renderPostProcessing = false;
            yield return Medir("sin ajuste de color");
        }

        IEnumerator ProbarCulpa()
        {
            GestorTravesuras.I.sensibilidad = 0f;
            CicloDiaNoche.I.PonerHora(9.7f);
            yield return IrA("salon_4_afuera");
            Expediente.puntos = 100;
            // Miranda deja lo suyo en el jardín; la maestra lo encuentra y busca pistas
            Log($"Miranda pudo: {Ajenas.I.Hacer(2)} · Selene es la que juega");
            var n = Necesidad.Todas[^1];
            yield return Apuntar(n.transform, _ => Manos.Objetivo == n);
            Log($"frente a lo de otra: «{Manos.TextoAccion}» y «{Manos.TextoAccion2}»");
            Manos.Accion2();
            yield return new WaitForSeconds(0.5f);
            yield return Captura("pista");
            yield return IrA("direccion");
            yield return new WaitForSeconds(4f);
            Maestra.Teleportar(new Vector3(12.2f, 0.05f, -9.45f), Directora.I.transform.position + Vector3.up * 1.0f);
            yield return new WaitForSeconds(0.4f);
            Log($"con la directora: «{Manos.TextoAccion}» y «{Manos.TextoAccion2}»");
            Manos.Accion2();
            yield return new WaitForSeconds(0.5f);
            yield return Captura("acusar");
            int dinero = Expediente.dinero, puntos = Expediente.puntos;
            FindObjectsByType<UnityEngine.UI.Button>().First(b => b.name == "Boton Miranda").onClick.Invoke();
            yield return new WaitForSeconds(3f);
            Log($"acertó: +${Expediente.dinero - dinero} · +{Expediente.puntos - puntos} puntos · quejas {Quejas.Total}");
            // se la echan a ella, y luego acusa a la que no fue
            n.Limpiar();
            yield return IrA("patio");
            Log($"Diana pudo: {Ajenas.I.Hacer(4)}");
            n = Necesidad.Todas[^1];
            int van = Quejas.Total;
            for (int k = 0; k < 40 && Quejas.Total == van; k++) Ajenas.I.Descubrieron(n);
            Log($"se la echaron: quejas {Quejas.Total - van} · casos {Ajenas.I.casos.Count}");
            dinero = Expediente.dinero;
            Log($"acusa a la que no fue: acertó {Ajenas.I.Resolver(Ajenas.I.casos[^1], "yunina")} (debe ser False) · quejas {Quejas.Total - van} · ${Expediente.dinero - dinero}");
            // a las horas en que hay niños, no
            CicloDiaNoche.I.PonerHora(11.7f);
            yield return IrA("patio");
            Log($"en la sala audiovisual con niños: pudo {Ajenas.I.Hacer(3)} (debe ser False)");
        }

        // ------------------------------------------------------------ J3: cuánta gente aguanta

        /// Copias de la intendenta, que es de las más pesadas, caminando de verdad enfrente de la maestra.
        IEnumerator Multitud()
        {
            GestorTravesuras.I.sensibilidad = 0f;
            CicloDiaNoche.I.PonerHora(16.9f);
            yield return IrA("explanada");
            var original = Intendenta.I.gameObject;
            int tris = original.GetComponentsInChildren<SkinnedMeshRenderer>(true).Sum(m => Enumerable.Range(0, m.sharedMesh.subMeshCount).Sum(i => (int)m.sharedMesh.GetIndexCount(i)) / 3);
            Log($"cada persona: {tris} triángulos, {original.GetComponentsInChildren<SkinnedMeshRenderer>(true).Length} mallas · calidad {CalidadDispositivo.Nombres[CalidadDispositivo.Nivel]}");
            int limiteFps = Application.targetFrameRate;
            Application.targetFrameRate = 60;                             // sin el tope de 30 se ve cuánto margen queda
            var gente = new List<Comparsa>();
            var cam = Camera.main.transform;
            var frente = Vector3.ProjectOnPlane(cam.forward, Vector3.up).normalized;
            var lado = Vector3.Cross(Vector3.up, frente);
            foreach (int cuantos in new[] { 0, 6, 12, 18, 24 })
            {
                while (gente.Count < cuantos)
                {
                    int k = gente.Count;
                    gente.Add(Comparsa.De(original, Maestra.transform.position + frente * (3f + k / 6 * 1.5f) + lado * ((k % 6 - 2.5f) * 1.0f), lado));
                }
                yield return new WaitForSeconds(1.5f);
                int cuadros = Time.frameCount;
                float t0 = Time.realtimeSinceStartup, peor = 0f;
                while (Time.realtimeSinceStartup - t0 < 6f) { yield return null; peor = Mathf.Max(peor, Time.unscaledDeltaTime); }
                float fps = (Time.frameCount - cuadros) / (Time.realtimeSinceStartup - t0);
                Log($"multitud {cuantos}: {fps:F1} fps · {1000f / fps:F1} ms por cuadro · peor {peor * 1000f:F0} ms");
                if (cuantos is 12 or 24) yield return Captura($"multitud_{cuantos}");
            }
            foreach (var c in gente) Destroy(c.gameObject);
            Application.targetFrameRate = limiteFps;
        }
    }
}
