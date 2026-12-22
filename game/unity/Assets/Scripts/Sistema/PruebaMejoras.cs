using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace Nbp
{
    /// <summary>
    /// Escenarios del bloque M y de J3 (ver PruebaAutomatica):
    ///   higiene    periodo, cambio de toalla con y sin repuesto, usar la taza con la puerta cerrada y abierta, y limpiarse
    ///   olor       Juana lo nota de cerca; y los pedos que se salen solos
    ///   ronda      la directora sale: no encuentra a la maestra, luego sí, y con permiso; su oficina se queda sola
    ///   guardar    casilleros y gabinetes: abrirlos, tomar, esconder y sacar, el candado y la libreta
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
