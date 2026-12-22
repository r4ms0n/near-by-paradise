using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace Nbp
{
    /// <summary>
    /// Recorridos automáticos para probar en el teléfono desde la Mac, sin jugar a mano.
    /// Solo se activan si la app se abre con un parámetro (un usuario normal nunca lo ve):
    ///   adb shell am start -n com.nearbyparadise.biblioteca/com.unity3d.player.UnityPlayerGameActivity --es nbpPrueba recorrido
    /// Escenarios:
    ///   recorrido  visita cada zona del kinder (carga por zonas, fps por parada) y avisa cuándo tomar la captura
    ///   muebles    puertas, cubículos, lavabo, inodoro, papel y basura, timbre, columpio, sube y baja, puerta con clave
    ///   dianoche   un día completo en 48 s: hora, periodo, sol, faroles, ambiente y timbres
    ///   travesura, tv, objetos   los de la biblioteca (primero camina hasta ella para que cargue)
    /// Todo se reporta en el log con la etiqueta [NBP] prueba.
    /// </summary>
    public class PruebaAutomatica : MonoBehaviour
    {
        [Tooltip("Paradas del recorrido (puntos vista_NN_* del modelo del patio) y a dónde mirar en cada una")]
        public Transform[] vistas, mirar;

        IEnumerator Start()
        {
            var escenario = Leer("nbpPrueba");
            if (string.IsNullOrEmpty(escenario)) yield break;
            if (float.TryParse(Leer("nbpSens"), System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out var sens))
                GestorTravesuras.I.sensibilidad = sens;
            if (float.TryParse(Leer("nbpHora"), System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out var hora))
                CicloDiaNoche.I.PonerHora(hora);
            Log($"inicia «{escenario}» · sensibilidad {GestorTravesuras.I.sensibilidad} · {CicloDiaNoche.I.Reloj.Texto}");
            yield return new WaitForSeconds(2f);
            switch (escenario)
            {
                case "recorrido": yield return Recorrido(); break;
                case "muebles": yield return Muebles(); break;
                case "dianoche": yield return DiaNoche(); break;
                case "travesura": yield return IrABiblioteca(); yield return Travesura(); break;
                case "tv": yield return IrABiblioteca(); yield return Tv(); break;
                case "objetos": yield return IrABiblioteca(); yield return Objetos(); break;
                case "ivette": yield return IrABiblioteca(); yield return VerIvette(); break;
                default: Log("escenario desconocido"); break;
            }
            Log("termina");
        }

        static void Log(string m) => Debug.Log($"[NBP] prueba: {m}");
        static ControladorPrimeraPersona Maestra => ControladorPrimeraPersona.I;
        static Manos Manos => Manos.I;

        // ------------------------------------------------------------ kinder

        IEnumerator Recorrido()
        {
            var fps = new List<float>();
            for (int i = 0; i < vistas.Length; i++)
            {
                string nombre = vistas[i].name.Substring("vista_".Length);
                CicloDiaNoche.I.PonerHora(nombre.Contains("noche") ? 21f : nombre.Contains("alberca") ? 9.8f : 9f);
                Maestra.Teleportar(vistas[i].position, mirar[i].position);
                yield return EsperarZonas();
                yield return new WaitForSeconds(2.5f);
                var g = GestorZonas.I;
                Log($"parada {nombre} · lugar «{g.SalaActual?.nombre ?? "afuera"}» · zonas cargadas [{g.ZonasCargadas}] · " +
                    $"ambiente {AmbienteSonoro.I.Actual} · {CicloDiaNoche.I.Reloj.Texto} · {MedidorFps.Fps:F1} fps (peor {MedidorFps.PeorMs:F0} ms)");
                fps.Add(MedidorFps.Fps);
                Log($"captura {nombre}");
                yield return new WaitForSeconds(3.5f);
            }
            Log($"recorrido completo · fps promedio {fps.Average():F1} · mínimo {fps.Min():F1}");
        }

        IEnumerator EsperarZonas()
        {
            GestorZonas.I.Revisar();
            yield return null;
            float limite = Time.time + 15f;
            while (GestorZonas.I.Ocupado && Time.time < limite) yield return null;
        }

        IEnumerator IrA(string vista)
        {
            int i = System.Array.FindIndex(vistas, v => v.name.EndsWith(vista));
            Maestra.Teleportar(vistas[i].position, mirar[i].position);
            yield return EsperarZonas();
            yield return new WaitForSeconds(0.5f);
        }

        IEnumerator IrABiblioteca()
        {
            yield return IrA("biblioteca");
            Log($"biblioteca cargada: {GestorZonas.I.Cargada("biblioteca")}");
        }

        IEnumerator Muebles()
        {
            CicloDiaNoche.I.PonerHora(9f);
            yield return IrA("banos_ninas");
            Log($"lugar «{GestorZonas.I.SalaActual?.nombre}» · zonas [{GestorZonas.I.ZonasCargadas}]");

            var cubiculo = Buscar<Puerta>("puerta_cubiculo_ninas_0");
            yield return Usar(cubiculo);
            yield return new WaitForSeconds(1f);
            Log($"cubículo abierto: {cubiculo.Abierta} · ángulo {cubiculo.Angulo:F0}°");

            var lavabo = Buscar<Lavabo>("lavabo_ninas_0");
            yield return Usar(lavabo);
            yield return new WaitForSeconds(0.5f);
            Log($"lavabo abierto: {lavabo.Abierto}");
            yield return Usar(lavabo);
            var roto = FindObjectsByType<Lavabo>().FirstOrDefault(l => l.descompuesto);
            yield return Usar(roto);
            Log($"lavabo descompuesto ({roto?.name}): abierto {roto?.Abierto}");

            var inodoro = Buscar<Inodoro>("inodoro_ninas_0");
            yield return Usar(inodoro);
            yield return new WaitForSeconds(0.5f);
            Log($"inodoro descargando: {inodoro.Descargando} · descargas {inodoro.Descargas}");

            var papel = Buscar<Dispensador>("papel_ninas_0");
            yield return Usar(papel);
            yield return new WaitForSeconds(1.2f);
            var pedazo = FindObjectsByType<Agarrable>().FirstOrDefault(a => a.nombre == "el papel");
            Log($"papel sacado: {papel.Sacados} · en el piso: {pedazo != null}");
            if (pedazo != null)
            {
                yield return Apuntar(pedazo.transform, a => a == pedazo);
                Manos.Accion();
                yield return new WaitForSeconds(0.6f);
                Log($"cargando: {(Manos.Cargando ? Manos.Cargando.nombre : "nada")}");
                // se suelta justo encima del bote
                var bote = FindObjectsByType<Basurero>().First(b => b.name.Contains("ninas"));
                Manos.Soltar();
                pedazo.Cuerpo.position = bote.transform.position + Vector3.up * 0.45f;
                pedazo.Cuerpo.linearVelocity = Vector3.zero;
                yield return new WaitForSeconds(1.5f);
                Log($"papel en la basura: {pedazo == null} · tirados {Basurero.TotalTirado}");
            }

            yield return IrA("patio");
            var timbre = Timbre.I;
            yield return Usar(timbre);
            yield return new WaitForSeconds(0.5f);
            Log($"timbre sonando: {timbre.Sonando} · sonadas {timbre.Sonadas} · fuera de horario {timbre.FueraDeHorario}");

            var columpio = FindObjectsByType<Columpio>().First();
            yield return Usar(columpio);
            float maximo = 0;
            for (float t = 0; t < 3f; t += Time.deltaTime) { maximo = Mathf.Max(maximo, Mathf.Abs(columpio.Angulo)); yield return null; }
            Log($"columpio se balanceó hasta {maximo:F0}°");

            var subebaja = FindObjectsByType<SubeBaja>().First();
            float antes = subebaja.Angulo;
            yield return Usar(subebaja);
            yield return new WaitForSeconds(1.5f);
            Log($"sube y baja: de {antes:F0}° a {subebaja.Angulo:F0}°");

            yield return IrA("salon_1");
            var salon = Buscar<Puerta>("puerta_salon_1");
            yield return Usar(salon, desdeAfuera: true);
            yield return new WaitForSeconds(1f);
            Log($"puerta del salón 1 abierta: {salon.Abierta} · ángulo {salon.Angulo:F0}°");

            yield return IrA("sentencias");
            var clave = Buscar<PuertaConClave>("puerta_sentencias");
            yield return Usar(clave);
            yield return new WaitForSeconds(0.5f);
            Log($"cuarto de las sentencias: sigue cerrado {clave.cerrada && !clave.Abierta}");
        }

        IEnumerator DiaNoche()
        {
            var ciclo = CicloDiaNoche.I;
            float antes = ciclo.minutosRealesPorDia;
            Maestra.Teleportar(vistas[1].position, mirar[1].position);
            ciclo.PonerHora(0f);
            int timbres = ciclo.TimbresAutomaticos;
            ciclo.minutosRealesPorDia = 0.8f;     // un día en 48 s
            int ultima = -1;
            int diaInicial = ciclo.Reloj.Dia;
            while (ciclo.Reloj.Dia == diaInicial)
            {
                int h = ciclo.Reloj.Horas;
                if (h != ultima)
                {
                    ultima = h;
                    var r = ciclo.Reloj;
                    Log($"{r.Texto} · {HorarioEscolar.Nombre(r.Periodo)} · sol {Sol.Elevacion(r.Hora):F0}° · luz {ciclo.sol.intensity:F2} · " +
                        $"faroles {(ciclo.FarolesEncendidos ? "prendidos" : "apagados")} · ambiente {AmbienteSonoro.I.Actual} · timbres {ciclo.TimbresAutomaticos - timbres}");
                }
                yield return null;
            }
            ciclo.minutosRealesPorDia = antes;
            Log($"día completo · timbres automáticos {ciclo.TimbresAutomaticos - timbres} (esperados {HorarioEscolar.Timbres.Length})");
        }

        static T Buscar<T>(string nombre) where T : Component
        {
            var c = FindObjectsByType<T>().FirstOrDefault(x => x.name == nombre || x.transform.parent != null && x.transform.parent.name == nombre);
            if (c == null) Log($"no encontré «{nombre}»");
            return c;
        }

        /// Se para frente al mueble (busca un lugar libre alrededor) y lo usa con el botón de acción.
        IEnumerator Usar(Interactuable cosa, bool desdeAfuera = false)
        {
            if (cosa == null) yield break;
            yield return Apuntar(cosa.transform, _ => Manos.Objetivo == cosa, desdeAfuera);
            Log($"acción frente a {cosa.name}: «{Manos.TextoAccion}»");
            if (Manos.Objetivo == cosa) Manos.Accion();
        }

        IEnumerator Apuntar(Transform objetivo, System.Func<Agarrable, bool> listo, bool desdeAfuera = false)
        {
            var col = objetivo.GetComponentInChildren<Collider>();
            var centro = col != null ? col.bounds.center : objetivo.position;
            var orden = Enumerable.Range(0, 12).Select(k => k * 30f).ToList();
            if (desdeAfuera) orden.Reverse();
            foreach (float d in new[] { 1.0f, 0.75f, 1.4f })
            foreach (float ang in orden)
            {
                var dir = Quaternion.Euler(0, ang, 0) * Vector3.forward;
                var pie = new Vector3(centro.x, 0.05f, centro.z) + dir * d;
                if (Physics.CheckCapsule(pie + Vector3.up * 0.4f, pie + Vector3.up * 1.5f, 0.3f, ~0, QueryTriggerInteraction.Ignore)) continue;
                Maestra.Teleportar(pie, centro);
                yield return null;
                yield return null;
                if (listo(Manos.ObjetivoAgarrable)) yield break;
            }
            Log($"no pude apuntarle a {objetivo.name}");
        }

        // ------------------------------------------------------------ biblioteca (rebanada)

        IEnumerator Travesura()
        {
            var grifo = Grifo.I;
            Maestra.Teleportar(grifo.transform.position + new Vector3(1.05f, -grifo.transform.position.y, 0), grifo.transform.position + Vector3.up * 0.12f);
            yield return new WaitForSeconds(1f);
            Log($"frente al lavabo · acción disponible: «{Manos.TextoAccion}»");
            Manos.Accion();
            Log($"grifo abierto: {grifo.Abierto}");
            yield return new WaitForSeconds(9f);
            Log($"charco existe: {grifo.Charco.Existe} · radio {grifo.Charco.Radio:F2} m");

            // salir del baño, pisando el charco (huellas), y cerrar la puerta
            var puerta = FindObjectsByType<Puerta>().First(p => p.name == "puerta_bano");
            Maestra.Teleportar(grifo.Charco.transform.position + Vector3.right * 0.2f, puerta.transform.position);
            yield return new WaitForSeconds(0.5f);
            var fuera = puerta.transform.position + new Vector3(3f, -puerta.transform.position.y, 0.8f);
            Maestra.Teleportar(fuera, Ivette.I.transform.position + Vector3.up * 1.5f);
            Log($"huellas recientes: {Huellas.I.Recientes} · puerta del baño abierta: {puerta.Abierta}");

            float limite = Time.time + 75f;
            while (Time.time < limite && Consecuencias.Pendiente == null && grifo.Abierto) yield return new WaitForSeconds(1f);
            Log($"tras esperar: grifo abierto {grifo.Abierto} · consecuencia «{Consecuencias.Pendiente}» · Ivette ocupada {Ivette.I.Ocupada}");
            while (Ivette.I.Ocupada && Time.time < limite + 30f) yield return new WaitForSeconds(1f);

            // limpiar el charco
            yield return Apuntar(grifo.Charco.transform, _ => Manos.Objetivo == grifo.Charco);
            Log($"acción frente al charco: «{Manos.TextoAccion}»");
            for (int i = 0; i < 4 && grifo.Charco.Existe; i++) { Manos.Accion(); yield return new WaitForSeconds(0.4f); }
            Log($"charco limpio: {!grifo.Charco.Existe} · estrellas {Consecuencias.Estrellas} · consecuencia «{Consecuencias.Pendiente}»");
        }

        /// Capturas de Ivette: de frente en el mostrador y caminando en su ronda.
        IEnumerator VerIvette()
        {
            var iv = Ivette.I;
            var frente = iv.transform.position - iv.transform.forward * 2.3f;   // ella mira hacia su -z
            Maestra.Teleportar(new Vector3(frente.x, 0.05f, frente.z), iv.transform.position + Vector3.up * 1.35f);
            yield return new WaitForSeconds(2.5f);
            Log("captura ivette_mostrador");
            yield return new WaitForSeconds(3.5f);
            var cerca = iv.transform.position - iv.transform.forward * 1.45f;
            Maestra.Teleportar(new Vector3(cerca.x, 0.05f, cerca.z), iv.transform.position + Vector3.up * 1.55f);
            yield return new WaitForSeconds(2f);
            Log("captura ivette_cara");
            yield return new WaitForSeconds(3.5f);
            iv.IniciarRonda();
            yield return new WaitForSeconds(3f);
            var p = iv.transform.position;
            Maestra.Teleportar(p + new Vector3(2.6f, 0.05f - p.y, 1.2f), p + Vector3.up * 1.1f);
            yield return new WaitForSeconds(0.4f);
            Log($"captura ivette_caminando · ocupada {iv.Ocupada}");
            yield return new WaitForSeconds(3.5f);
            // que termine su ronda: debe abrir y cerrar la puerta del baño
            float fin = Time.time + 60f;
            while (iv.Ocupada && Time.time < fin) yield return null;
            var bano = FindObjectsByType<Puerta>().First(x => x.name == "puerta_bano");
            Log($"ronda terminada · puerta del baño abierta al final: {bano.Abierta}");
        }

        IEnumerator Tv()
        {
            var tv = FindObjectsByType<Television>().First(t => t.prepararAlInicio);   // la de la biblioteca
            var b = tv.GetComponent<Renderer>().bounds;
            Maestra.Teleportar(new Vector3(b.center.x + 2.2f, 0, b.center.z), b.center);
            yield return new WaitForSeconds(1f);
            Log($"frente a la TV · acción: «{Manos.TextoAccion}»");
            Manos.Accion();
            yield return new WaitForSeconds(3f);
            Log($"video reproduciendo: {tv.Video.isPlaying} · tiempo {tv.Video.time:F1} s · acción: «{Manos.TextoAccion}»");
            Manos.Accion();
            yield return new WaitForSeconds(4f);
            Log($"pantalla completa · reproduciendo {tv.Video.isPlaying} · tiempo {tv.Video.time:F1} s");
        }

        IEnumerator Objetos()
        {
            var pelota = FindObjectsByType<Agarrable>().First(a => a.nombre == "la pelota" && a.gameObject.scene.name == "Biblioteca");
            var p = pelota.transform.position;
            yield return Apuntar(pelota.transform, a => a == pelota);
            Log($"pelota en {p} · acción: «{Manos.TextoAccion}»");
            Manos.Accion();
            yield return new WaitForSeconds(1f);
            Log($"cargando: {(Manos.Cargando ? Manos.Cargando.nombre : "nada")} · acción: «{Manos.TextoAccion}»");
            var antes = pelota.transform.position;
            Manos.Lanzar();
            yield return new WaitForSeconds(0.15f);
            Log($"lanzada a {pelota.Cuerpo.linearVelocity.magnitude:F1} m/s");
            yield return new WaitForSeconds(2.5f);
            Log($"recorrió {Vector3.Distance(antes, pelota.transform.position):F1} m");
        }

        static string Leer(string clave)
        {
#if UNITY_ANDROID && !UNITY_EDITOR
            try
            {
                using var jugador = new AndroidJavaClass("com.unity3d.player.UnityPlayer");
                using var actividad = jugador.GetStatic<AndroidJavaObject>("currentActivity");
                using var intent = actividad.Call<AndroidJavaObject>("getIntent");
                return intent.Call<string>("getStringExtra", clave);
            }
            catch (System.Exception e)
            {
                Debug.LogWarning($"[NBP] prueba: no pude leer {clave}: {e.Message}");
                return null;
            }
#else
            var args = System.Environment.GetCommandLineArgs();
            int i = System.Array.IndexOf(args, "-" + clave);
            return i >= 0 && i + 1 < args.Length ? args[i + 1] : null;
#endif
        }
    }
}
