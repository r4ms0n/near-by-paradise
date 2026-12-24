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
    ///   correcciones   puerta y taza del baño de la biblioteca, pelotazos a Ivette y que no vaya al baño sin sospechar
    ///   papel, intendenta, asco   desenrollar, cortar, ensuciar y tirar; el turno de las 12; Ivette ante una cochinada
    ///   alberca    tomar un traje, cambiarse, clavado, bucear, salir, ensuciar el traje y abandonarlo; toalla
    ///   apagadores luz y ventilador de un salón, y su DVD
    ///   vida       sin barra no se puede; comprar, sentarse a comer, que baje y gastarlo
    ///   diarrea    llegar a tiempo a la taza, aguantarse donde hay niños y el accidente
    ///   dinero     entregar al grupo, cobrar, la multa por queja, subir de rango y medallas; «guardado» lo lee en otra corrida (nbpSigue 1)
    ///   catastrofe con las tres barras llenas en un salón vacío; limpiar una parte
    ///   juana      saluda, vende, opina y no atiende con las manos sucias
    ///   timbre     la directora se levanta y lo toca; sin corriente no suena
    ///   camaras    la graban, la directora la ve al otro día; borrar la cinta a tiempo
    ///   caseta     cuarto de máquinas: llave, tablero, bomba que se apaga sola, llaves de paso, caldera y demás aparatos
    ///   apertura   a las 19:30 se apaga todo; a las 7:50 la intendenta lo prende y llena los tinacos
    ///   direccion  todo lo que se usa en la oficina
    ///   higiene, olor, ronda, guardar, multitud, gente, salida, culpa   en PruebaMejoras.cs
    ///   sentarse   todos los asientos del mapa: que se les pueda apuntar, que la vista no quede dentro de nada y que haya dónde pararse
    ///   travesura, tv, objetos   los de la biblioteca (primero camina hasta ella para que cargue)
    /// Todo se reporta en el log con la etiqueta [NBP] prueba.
    /// </summary>
    public partial class PruebaAutomatica : MonoBehaviour
    {
        [Tooltip("Paradas del recorrido (puntos vista_NN_* del modelo del patio) y a dónde mirar en cada una")]
        public Transform[] vistas, mirar;

        static string pedido;
        /// Los escenarios que empiezan con la maestra sin saber nada de travesuras.
        public static bool DesdeCero => pedido is "descubrir" or "pantalla0" or "rev_hojas";
        /// La app se abrió para una prueba (con «nbpSigue 1» conserva lo que guardó la prueba anterior).
        public static bool EnPrueba => (pedido ??= Leer("nbpPrueba") ?? "").Length > 0;
        /// Con cuál de las cuatro se prueba.
        public static string Quien => Leer("nbpQuien") is { Length: > 0 } q ? q : "selene";
        public static bool Sigue => Leer("nbpSigue") == "1";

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
                case "papel": yield return Papel(); break;
                case "cuerpo": yield return ProbarCuerpo(); break;
                case "embarrar": yield return Embarrar(); break;
                case "intendenta": yield return VerIntendenta(); break;
                case "asco": yield return IrABiblioteca(); yield return AscoDeIvette(); break;
                case "correcciones": yield return IrABiblioteca(); yield return Correcciones(); break;
                case "alberca": yield return ProbarAlberca(); break;
                case "toalla": yield return ProbarToalla(); break;
                case "manos": yield return ProbarManos(); break;
                case "taza": yield return ProbarTaza(); break;
                case "apagadores": yield return ProbarApagadores(); break;
                case "vida": yield return ProbarVida(); break;
                case "diarrea": yield return ProbarDiarrea(); break;
                case "dinero": yield return ProbarDinero(); break;
                case "guardado": VerGuardado(); break;
                case "catastrofe": yield return ProbarCatastrofe(); break;
                case "juana": yield return ProbarJuana(); break;
                case "timbre": yield return ProbarTimbre(); break;
                case "camaras": yield return ProbarCamaras(); break;
                case "caseta": yield return ProbarCaseta(); break;
                case "apertura": yield return ProbarApertura(); break;
                case "direccion": yield return ProbarDireccion(); break;
                case "sentarse": yield return ProbarAsientos(); break;
                case "higiene": yield return ProbarHigiene(); break;
                case "olor": yield return ProbarOlor(); break;
                case "ronda": yield return ProbarRonda(); break;
                case "guardar": yield return ProbarGuardar(); break;
                case "gente": yield return ProbarGente(); break;
                case "culpa": yield return ProbarCulpa(); break;
                case "costo": yield return ProbarCosto(); break;
                case "salida": yield return ProbarSalida(); break;
                case "multitud": yield return Multitud(); break;
                case "banos": yield return ProbarBanos(); break;
                case "tienda": yield return ProbarTienda(); break;
                case "movimiento": yield return ProbarMovimiento(); break;
                case "calles": yield return ProbarCalles(); break;
                case "descubrir": yield return ProbarDescubrir(); break;
                case "pantalla": case "pantalla0": yield return ProbarPantalla(); break;
                case "revision": yield return ProbarRevision(); break;
                case "calidad": yield return ProbarCalidad(); break;
                case "revision2": yield return ProbarRevision2(); break;
                case "pozo": yield return ProbarPozo(); break;
                case "borde": yield return ProbarBorde(); break;
                case "oscuridad": yield return ProbarOscuridad(); break;
                case "noche": yield return ProbarNoche(); break;
                case "natacion": yield return ProbarNatacion(); break;
                case "alarma": yield return ProbarAlarma(); break;
                case "cristal": yield return ProbarCristal(); break;
                case "trapeador": yield return ProbarTrapeador(); break;
                case "actos": yield return ProbarActos(); break;
                case "ropa": yield return ProbarRopa(); break;
                case "actos3": yield return ProbarActos3(); break;
                case "actos2": yield return ProbarActos2(); break;
                case "rev_salon": yield return Revisar(RevSalon()); break;
                case "rev_junta": yield return Revisar(RevJunta()); break;
                case "rev_resto": yield return Revisar(RevResto()); break;
                case "rev_destello": yield return Revisar(RevDestello()); break;
                case "rev_no": yield return Revisar(RevNoSePuede()); break;
                case "rev_culpa": yield return Revisar(RevCulpa()); break;
                case "rev_hojas": yield return Revisar(RevHojas()); break;
                case "rev_guarda": yield return Revisar(RevGuarda()); break;
                case "rev_guarda2": yield return Revisar(RevGuarda2()); break;
                case "vomito": yield return ProbarVomito(); break;
                case "escritorio": yield return ProbarEscritorio(); break;
                case "travesuras2": yield return ProbarTravesuras2(); break;
                case "travesuras": yield return ProbarTravesuras(); break;
                case "rescate": yield return ProbarRescate(); break;
                case "credencial": yield return ProbarCredencial(); break;
                case "hondo": yield return ProbarHondo(); break;
                case "banoslimpieza": yield return ProbarLimpiezaDeBanos(); break;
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
            Maestra.Teleportar(vistas[i].position, mirar[i].position);       // otra vez, ya con piso: mientras cargaba se pudo caer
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

            yield return IrA("direccion");
            var timbre = Timbre.I;
            yield return Usar(Buscar<BotonTimbre>("boton_timbre"));
            yield return new WaitForSeconds(0.5f);
            Log($"timbre sonando: {timbre.Sonando} · sonadas {timbre.Sonadas} · fuera de horario {timbre.FueraDeHorario}");

            yield return IrA("patio");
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

        IEnumerator Apuntar(Transform objetivo, System.Func<Agarrable, bool> listo, bool desdeAfuera = false, bool conCarga = false)
        {
            var col = objetivo.GetComponentInChildren<Collider>();
            var centro = col != null ? col.bounds.center : objetivo.position;
            var orden = Enumerable.Range(0, 12).Select(k => k * 30f).ToList();
            if (desdeAfuera) orden.Reverse();
            foreach (float d in new[] { 1.0f, 0.75f, 0.6f, 1.4f, 0.5f, 1.9f })
            foreach (float ang in orden)
            {
                var dir = Quaternion.Euler(0, ang, 0) * Vector3.forward;
                var pie = new Vector3(centro.x, 0.05f, centro.z) + dir * d;
                if (Physics.CheckCapsule(pie + Vector3.up * 0.4f, pie + Vector3.up * 1.5f, 0.3f, ~0, QueryTriggerInteraction.Ignore)) continue;
                Maestra.Teleportar(pie, centro);
                // lo que trae en la mano viaja con ella
                if (conCarga && Manos.Cargando) Manos.Cargando.Cuerpo.position = Manos.PuntoCarga;
                yield return null;
                if (conCarga && Manos.Cargando) Manos.Cargando.Cuerpo.position = Manos.PuntoCarga;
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

        /// J1: puerta del baño, descarga y papel de la biblioteca, pelotazos con disculpa, e Ivette quieta mientras no sospeche.
        IEnumerator Correcciones()
        {
            GestorTravesuras.I.sensibilidad = 0f;                  // que el grifo o el azar no se metan en la prueba
            var iv = Ivette.I;
            var puerta = Buscar<Puerta>("puerta_bano");
            yield return Usar(puerta);
            yield return new WaitForSeconds(1f);
            Log($"puerta del baño abierta: {puerta.Abierta} · ángulo {puerta.Angulo:F0}°");
            var wc = Buscar<Inodoro>("inodoro_biblioteca_0");
            yield return Usar(wc);
            yield return new WaitForSeconds(0.3f);
            Log($"inodoro de la biblioteca descargando: {wc.Descargando}");

            var pelota = FindObjectsByType<Agarrable>().First(a => a.nombre == "la pelota" && a.gameObject.scene.name == "Biblioteca");
            for (int k = 1; k <= 2; k++)
            {
                var pecho = iv.transform.position + Vector3.up * 1.4f;
                var pie = iv.transform.position - iv.transform.forward * 2.3f;      // ella mira hacia su -z
                Maestra.Teleportar(new Vector3(pie.x, 0.05f, pie.z), pecho);
                yield return new WaitForSeconds(0.2f);
                // la pelota se pone frente a la mira y se toma como lo haría el jugador
                pelota.Cuerpo.linearVelocity = Vector3.zero;
                pelota.Cuerpo.position = Camera.main.transform.position + Camera.main.transform.forward * 0.9f;
                for (int c = 0; c < 10 && Manos.ObjetivoAgarrable != pelota; c++) yield return null;
                Manos.Accion();
                yield return new WaitForSeconds(0.3f);
                Log($"cargando: {(Manos.Cargando ? Manos.Cargando.nombre : "nada")}");
                Manos.Lanzar();
                yield return new WaitForSeconds(0.25f);
                if (k == 2) Log("captura pelotazo");
                yield return new WaitForSeconds(2.5f);
                Log($"pelotazo {k}: golpes {iv.Golpes} · consecuencia «{Consecuencias.Pendiente}»");
            }
            var disculpa = iv.GetComponent<DisculpaIvette>();
            yield return Usar(disculpa);
            Log($"disculpa pedida · consecuencia pendiente «{Consecuencias.Pendiente}»");

            // dos minutos de juego sin travesuras (acelerados): antes daba una ronda cada 50 a 95 s
            Vector3 lugar = iv.transform.position;
            float lejos = 0, fin = Time.time + 120f;
            Time.timeScale = 6f;
            while (Time.time < fin) { lejos = Mathf.Max(lejos, Vector3.Distance(lugar, iv.transform.position)); yield return null; }
            Time.timeScale = 1f;
            Log($"sin sospecha durante 120 s: se movió {lejos:F1} m del mostrador");

            GestorTravesuras.I.sensibilidad = 2f;
            Timbre.I.Tocar(new Vector3(13.8f, 1.15f, -11.1f));   // el botón de dirección, sin salir de la biblioteca
            yield return new WaitForSeconds(3f);
            Log($"timbre desde dirección: Ivette va al baño {iv.Ocupada}");
            var grifo = Grifo.I;
            if (puerta.Abierta) puerta.Usar(Manos);                 // con la puerta cerrada no lo ve: tiene que oírlo
            yield return new WaitForSeconds(1f);
            grifo.Usar(Manos);
            float limite = Time.time + 40f;
            while (!iv.Ocupada && Time.time < limite) yield return null;
            Log($"grifo abierto: Ivette va a revisar {iv.Ocupada}");
            while (iv.Ocupada && Time.time < limite + 40f) yield return null;
            Log($"revisión terminada · grifo abierto {grifo.Abierto}");
        }

        /// Jala el rollo tantas veces, corta y se queda con el pedazo en la mano.
        IEnumerator SacarPapel(RolloPapel rollo, int jalones)
        {
            for (int k = 0; k < jalones; k++)
            {
                if (k == 0) yield return Usar(rollo); else if (Manos.Objetivo == rollo) Manos.Accion();
                yield return new WaitForSeconds(0.7f);
            }
        }

        IEnumerator Echar(Component a)
        {
            yield return Apuntar(a.transform, _ => Manos.Receptor as Component == a, conCarga: true);
            Log($"con papel frente a {a.name}: «{Manos.TextoAccion}»");
            Manos.Accion();
            yield return new WaitForSeconds(0.8f);
        }

        IEnumerator Papel()
        {
            CicloDiaNoche.I.PonerHora(9f);
            yield return IrA("banos_ninas");
            var rollo = Buscar<RolloPapel>("papel_ninas_0");
            yield return SacarPapel(rollo, 6);
            Log($"desenrollado {rollo.Fuera:F1} m · quedan {rollo.Metros:F1} m · regado {rollo.ALaVista} · segunda opción «{Manos.TextoAccion2}»");
            Log("captura papel_regado");
            yield return new WaitForSeconds(3f);
            Manos.Accion2();
            yield return new WaitForSeconds(0.9f);
            Log($"cortado · en la mano: {(Manos.Cargando ? Manos.Cargando.nombre : "nada")} · opciones «{Manos.TextoAccion}» y «{Manos.TextoAccion2}»");
            Log("captura papel_en_la_mano");
            yield return new WaitForSeconds(3f);
            Log($"colores: «{Manos.TextoAccion2}» y «{Manos.TextoAccion3}»");
            Manos.Accion3();
            foreach (float espera in new[] { 0.35f, 1.1f })                       // la mano ya bajó; y luego, vigilando
            {
                yield return new WaitForSeconds(espera);
                var v = Camera.main.WorldToViewportPoint(Manos.Cargando.transform.position);
                bool seVe = v.z > 0f && v.x is > 0f and < 1f && v.y is > 0f and < 1f;
                Log($"disimulo: el papel está {Camera.main.transform.position.y - Manos.Cargando.transform.position.y:F2} m abajo de los ojos · se ve {seVe} ({(espera < 1f ? "va bajando" : "debe ser False")})");
                Time.timeScale = 0f;
                Log($"captura disimulo_{(espera < 1f ? "baja" : "vigila")}");
                yield return new WaitForSecondsRealtime(2.5f);
                Time.timeScale = 1f;
            }
            while (Disimulo.I.Activo) yield return null;
            yield return new WaitForSeconds(0.5f);
            Log($"terminó: chocan otra vez {Manos.Cargando != null && Manos.Cargando.Cuerpo.detectCollisions}");
            Log("captura disimulo_sube");
            yield return new WaitForSeconds(2.5f);
            var sucio = MemoriaPapel.Papeles.Count > 0 ? MemoriaPapel.Papeles[^1] : null;
            if (sucio == null) { Log("FALLA: no hay papel en la mano"); yield break; }
            Log($"ensuciado: {sucio.estado}");
            // embarrar: en la pared de atrás y en el borde de la taza
            var taza = Buscar<Inodoro>("inodoro_ninas_0").transform.position;
            foreach (var (que, mira) in new[] { ("pared", taza + new Vector3(-0.28f, 0.75f, 0.3f)), ("borde", taza + new Vector3(0.02f, 0.10f, -0.17f)) })
            {
                Maestra.Teleportar(new Vector3(taza.x, 0.05f, taza.z - 0.62f), mira);
                if (Manos.Cargando) Manos.Cargando.Cuerpo.position = Manos.PuntoCarga;
                yield return new WaitForSeconds(0.4f);
                int antes = Mancha.Todas.Count;
                Log($"embarrar en {que}: «{Manos.TextoAccion2}»");
                Manos.Accion2();
                yield return new WaitForSeconds(3.2f);
                Log($"manchas nuevas en {que}: {Mancha.Todas.Count - antes}" + (Mancha.Todas.Count > antes ? $" · en {Mancha.Todas[^1].Lugar} · {Mancha.Todas[^1].Largo:F2} m" : ""));
                Log($"captura mancha_{que}");
                yield return new WaitForSeconds(3f);
            }
            // demasiado papel: la taza se tapa
            var wc = Buscar<Inodoro>("inodoro_ninas_0");
            yield return Echar(wc);
            Log($"en la taza: {wc.Papeles} · mojado {sucio.mojado}");
            yield return Usar(wc);
            yield return new WaitForSeconds(1f);
            Log($"con {sucio.largo:F1} m: tapado {wc.Tapado}");

            // poco papel: se va con la descarga
            var otro = Buscar<Inodoro>("inodoro_ninas_1");
            yield return SacarPapel(Buscar<RolloPapel>("papel_ninas_1"), 2);
            Manos.Accion2();
            yield return new WaitForSeconds(0.6f);
            yield return Echar(otro);
            yield return Usar(otro);
            yield return new WaitForSeconds(1f);
            Log($"captura descarga · descargando {otro.Descargando}");
            yield return new WaitForSeconds(3.5f);
            Log($"tras la descarga: papel en la taza {otro.Papeles} · tapado {otro.Tapado}");

            // al bote y al piso
            yield return SacarPapel(Buscar<RolloPapel>("papel_ninas_1"), 1);
            Manos.Accion2();
            yield return new WaitForSeconds(0.6f);
            yield return Echar(Buscar<Basurero>("basura_ninas"));
            Log($"al bote: tirados {Basurero.TotalTirado}");
            yield return SacarPapel(Buscar<RolloPapel>("papel_ninas_1"), 2);
            Manos.Accion2();
            yield return new WaitForSeconds(0.6f);
            // sucio de amarillo y contra la pared: no rebota, se pega y se escurre (a la hora en punto no hay niñas en el baño)
            CicloDiaNoche.I.PonerHora(10f);
            yield return new WaitForSeconds(0.5f);
            Manos.Accion2();
            yield return new WaitForSeconds(2f);
            Maestra.Teleportar(new Vector3(15.00f, 0.05f, -23.20f), new Vector3(13.50f, 1.5f, -23.20f));
            if (Manos.Cargando) Manos.Cargando.Cuerpo.position = Manos.PuntoCarga;
            yield return new WaitForSeconds(0.5f);
            int manchas = Mancha.Todas.Count;
            Manos.Lanzar();
            yield return new WaitForSeconds(0.9f);
            var volado = MemoriaPapel.Papeles[^1].pedazo;
            Log($"contra la pared: a {volado.transform.position.x - 13.48f:F2} m de ella · alto {volado.transform.position.y:F1} m · manchas nuevas {Mancha.Todas.Count - manchas}");
            Log("captura papel_pegado");
            yield return new WaitForSeconds(4.5f);
            for (int k = 0; k < 4 && !volado.ALaVista; k++)
            {
                Log($"todavía se mueve: en {volado.transform.position:F2} a {volado.Agarrable.Cuerpo.linearVelocity.magnitude:F2} m/s");
                yield return new WaitForSeconds(0.7f);
            }
            Log($"aventado al piso: a la vista {MemoriaPapel.Papeles.Count(p => p.enPiso)} · zona «{MemoriaPapel.Papeles[^1].zona}»");
            Log($"gestos de la mano: {string.Join(", ", ManoMaestra.I.Hechos.Select(h => $"{h.Key} {h.Value}"))}");
        }

        /// Pedo en la biblioteca, no se puede con niños, lo deja en un salón vacío, lo encuentran, queja y regaño; y uno que alcanza a limpiar la intendenta.
        IEnumerator ProbarCuerpo()
        {
            var reloj = CicloDiaNoche.I;
            reloj.PonerHora(9.6f);
            yield return IrA("biblioteca");
            yield return new WaitForSeconds(0.8f);
            Maestra.Teleportar(Ivette.I.transform.position + new Vector3(-0.3f, 0.05f - Ivette.I.transform.position.y, -2.3f), Ivette.I.transform.position + Vector3.up * 1.4f);
            yield return new WaitForSeconds(1f);
            Cuerpo.I.Pedo();
            yield return new WaitForSeconds(0.8f);
            Log("captura pedo");
            yield return new WaitForSeconds(2.5f);
            reloj.PonerHora(9f);
            yield return IrA("salon_1");
            yield return new WaitForSeconds(1.5f);
            Log($"salón 1 a las 9:00 · gente {AmbienteSonoro.I.GenteActual}");
            Cuerpo.I.Dejar(EstadoPapel.Popo);
            yield return new WaitForSeconds(2f);
            Log($"con niños: dejó {Necesidad.Todas.Count}");
            GestorTravesuras.I.sensibilidad = 2f;                 // para que siempre lo encuentren
            reloj.PonerHora(10.6f);
            yield return new WaitForSeconds(1.5f);
            for (float t = 0; t < 30f && Ocupacion.HayNinosAqui; t += Time.deltaTime) yield return null;      // que acaben de salir
            Log($"en el receso · gente {AmbienteSonoro.I.GenteActual} · quedan niños cerca {Ocupacion.HayNinosAqui}");
            Cuerpo.I.Dejar(EstadoPapel.Popo);
            while (Disimulo.I.Activo) yield return null;
            yield return new WaitForSeconds(1.8f);
            Cuerpo.I.Dejar(EstadoPapel.Pipi);
            while (Disimulo.I.Activo) yield return null;
            Log($"vacío: dejó {Necesidad.Todas.Count} · quejas {Quejas.Total}");
            if (Necesidad.Todas.Count > 0) Maestra.Teleportar(Maestra.transform.position, Necesidad.Todas[0].Punto);
            yield return new WaitForSeconds(0.5f);
            Log("captura necesidad");
            yield return new WaitForSeconds(2.5f);
            // papel del bolso: recoge lo del piso y embarra la pared del salón varias veces
            if (Necesidad.Todas.Count > 0)
            {
                var piso = Necesidad.Todas[0];
                yield return Apuntar(piso.transform, _ => Manos.Objetivo == piso);
                Log($"junto a lo del piso: «{Manos.TextoAccion}» y «{Manos.TextoAccion2}»");
                Manos.Accion2();
                yield return new WaitForSeconds(0.5f);
                for (int k = 0; k < 3; k++)
                {
                    Maestra.Teleportar(new Vector3(-22.6f, 0.05f, -12.2f - k * 0.5f), new Vector3(-21.1f, 1.5f - k * 0.3f, -12.4f - k * 0.5f));
                    if (Manos.Cargando) Manos.Cargando.Cuerpo.position = Manos.PuntoCarga;
                    yield return new WaitForSeconds(0.4f);
                    Manos.Accion2();
                    yield return new WaitForSeconds(3f);
                }
                Log($"embarradas con papel del bolso: {Mancha.Todas.Count} · queda en el piso {(piso != null ? piso.Queda : 0)} de {Necesidad.Cargas}");
                Manos.Soltar();
            }
            reloj.PonerHora(11.02f);
            yield return new WaitForSeconds(2.5f);
            Log($"regresan a clase · quejas {Quejas.Total} · consecuencia «{Consecuencias.Pendiente}»");
            yield return IrA("direccion");
            Maestra.Teleportar(new Vector3(11.9f, 0.05f, -8.1f), Directora.I.transform.position + Vector3.up * 1.1f);
            yield return new WaitForSeconds(1.2f);
            Log($"captura directora · regaños {Directora.I.Regaños}");
            yield return new WaitForSeconds(8f);
            Log($"tras el regaño · consecuencia «{Consecuencias.Pendiente}»");
            yield return new WaitForSeconds(9f);
            Log($"regaños {Directora.I.Regaños} · consecuencia «{Consecuencias.Pendiente}»");
            // la intendenta sale a las 12 y llega hasta el salón
            GestorTravesuras.I.sensibilidad = 0f;
            reloj.PonerHora(12f);
            yield return null;
            Time.timeScale = 4f;
            yield return new WaitForSeconds(1f);
            float limite = Time.time + 170f;
            while (Intendenta.I.EnTurno && Time.time < limite) yield return null;
            Time.timeScale = 1f;
            Log($"turno terminado {!Intendenta.I.EnTurno} · {reloj.Reloj.Texto} · limpió {Intendenta.I.Limpiadas} · quedan {Necesidad.Todas.Count}");
        }

        /// Lleva papel café a un salón y embarra pizarrón, pared, banca y la manija; luego el lavabo. Al final limpia una.
        IEnumerator Embarrar()
        {
            CicloDiaNoche.I.PonerHora(9f);
            yield return IrA("banos_ninas");
            var materiales = FindObjectsByType<PapelEnZona>().First(p => p.zona == "banos").materiales;
            IEnumerator En(string que, Vector3 pie, Vector3 mira)
            {
                Maestra.Teleportar(pie, mira);
                yield return EsperarZonas();
                yield return new WaitForSeconds(0.3f);
                if (Manos.Cargando) Destroy(Manos.Cargando.gameObject);
                yield return null;
                var p = PedazoPapel.Crear(new RegistroPapel { origen = "banos", zona = "banos", largo = 1.2f, semilla = 21, estado = que == "lavabo" ? EstadoPapel.Pipi : EstadoPapel.Popo }, materiales, Manos.PuntoCarga);
                Manos.Tomar(p.Agarrable);
                yield return new WaitForSeconds(0.4f);
                int antes = Mancha.Todas.Count;
                string opcion = Manos.TextoAccion2;
                Manos.Accion2();
                yield return new WaitForSeconds(1.3f);
                if (que == "pizarron") Log($"captura embarrar_{que}");
                yield return new WaitForSeconds(2.0f);
                var m = Mancha.Todas.Count > antes ? Mancha.Todas[^1] : null;
                Log($"{que}: opción «{opcion}» · " + (m == null ? "NO manchó" : $"embarrada en {m.Lugar} · {m.Largo:F2} m · zona «{m.Zona}»"));
                MemoriaPapel.Papeles.Remove(p.Registro);
                Manos.Soltar();
                Destroy(p.gameObject);
                yield return new WaitForSeconds(0.3f);
                Log($"captura rastro_{que}");
                yield return new WaitForSeconds(2.5f);
            }
            yield return En("lavabo", new Vector3(18.15f, 0.05f, -22.05f), new Vector3(19.02f, 0.56f, -22.05f));
            int conLavabo = Mancha.Todas.Count;
            Log($"en el lavabo: «{Manos.TextoAccion}» y «{Manos.TextoAccion2}»");
            for (int i = 0; i < 3; i++) { Manos.Accion2(); yield return new WaitForSeconds(0.4f); }
            Log($"limpiar el lavabo: de {conLavabo} a {Mancha.Todas.Count} manchas");
            yield return En("pizarron", new Vector3(-25.6f, 0.05f, -9.3f), new Vector3(-26.88f, 1.3f, -9.3f));
            var pizarron = Mancha.Todas[^1];
            yield return En("banca", new Vector3(-24.55f, 0.05f, -9.3f), new Vector3(-24.55f, 0.53f, -8.35f));
            yield return En("manija", new Vector3(-25.7f, 0.05f, -7.0f), new Vector3(-25.63f, 1.0f, -6.06f));
            yield return En("pared", new Vector3(-22.6f, 0.05f, -13.0f), new Vector3(-21.1f, 1.4f, -13.2f));
            Maestra.Teleportar(new Vector3(-25.6f, 0.05f, -9.3f), pizarron.Punto);
            yield return new WaitForSeconds(0.4f);
            int total = Mancha.Todas.Count;
            for (int i = 0; i < 3; i++) { if (i == 0) Log($"frente a la mancha: «{Manos.TextoAccion}» y «{Manos.TextoAccion2}»"); if (Manos.TextoAccion == "Limpiar la mancha") Manos.Accion(); else Manos.Accion2(); yield return new WaitForSeconds(0.4f); }
            Log($"limpiar el pizarrón: de {total} a {Mancha.Todas.Count} manchas · {MedidorFps.Fps:F1} fps");
        }

        /// A las 11:58 no está; a las 12 sale, encuentra papel sucio, hace la cara y lo limpia. El papel de otra hora sigue ahí hasta entonces.
        IEnumerator VerIntendenta()
        {
            CicloDiaNoche.I.PonerHora(11.9f);
            yield return IrA("banos_ninas");
            var materiales = FindObjectsByType<PapelEnZona>().First(p => p.zona == "banos").materiales;
            PedazoPapel Tirar(float x, float z, EstadoPapel e) => PedazoPapel.Crear(new RegistroPapel { origen = "banos", zona = "banos", largo = 1.4f, semilla = 5, estado = e }, materiales, new Vector3(x, 0.2f, z));
            Tirar(15.8f, -21.9f, EstadoPapel.Popo);
            Tirar(16.3f, -22.7f, EstadoPapel.Limpio);
            Mancha.Trazo(EstadoPapel.Popo, materiales, new Vector3(14.00f, 1.25f, -23.50f), new Vector3(14.00f, 1.1f, -22.90f), Vector3.left);
            yield return new WaitForSeconds(2f);
            var inte = Intendenta.I;
            Log($"{CicloDiaNoche.I.Reloj.Texto} · en turno {inte.EnTurno} · papeles a la vista {MemoriaPapel.Papeles.Count(p => p.enPiso)}");
            CicloDiaNoche.I.PonerHora(12f);
            GestorTravesuras.I.sensibilidad = 0f;
            bool foto = false, fotoLimpia = false;
            float limite = Time.time + 150f;
            Time.timeScale = 3f;
            yield return null;
            while (inte.EnTurno && Time.time < limite)
            {
                if (!foto && inte.Asco > 0.95f)
                {
                    foto = true;
                    Time.timeScale = 0.05f;                 // casi congelada, para la foto
                    var frente = inte.transform.position - inte.transform.forward * 1.25f;
                    Maestra.Teleportar(new Vector3(frente.x, 0.05f, frente.z), inte.transform.position + Vector3.up * 1.3f);
                    yield return new WaitForSecondsRealtime(0.6f);
                    Log("captura asco_intendenta");
                    yield return new WaitForSecondsRealtime(3f);
                    Time.timeScale = 3f;
                }
                else if (foto && !fotoLimpia && inte.Limpiadas > 0)
                {
                    fotoLimpia = true;
                    Log($"limpió la primera · papeles a la vista {MemoriaPapel.Papeles.Count(p => p.enPiso)}");
                    Maestra.Teleportar(vistas[4].position, mirar[4].position);
                }
                yield return null;
            }
            Time.timeScale = 1f;
            Log($"fin del turno {CicloDiaNoche.I.Reloj.Texto}: limpió {inte.Limpiadas} · papeles a la vista {MemoriaPapel.Papeles.Count(p => p.enPiso)} · manchas {Mancha.Todas.Count} · en turno {inte.EnTurno}");
            CicloDiaNoche.I.PonerHora(14f);
            yield return new WaitForSeconds(1f);
            Log($"14:00 · en turno {inte.EnTurno}");
        }

        /// Deja papel sucio en el baño de la biblioteca, tarda y sale: Ivette va a ver, hace la cara y manda a la maestra a recogerlo.
        IEnumerator AscoDeIvette()
        {
            GestorTravesuras.I.sensibilidad = 0f;
            var iv = Ivette.I;
            var rollo = Buscar<RolloPapel>("papel_biblioteca_0");
            yield return SacarPapel(rollo, 2);
            Manos.Accion2();
            yield return new WaitForSeconds(0.6f);
            Manos.Accion2();                                // ensuciarlo
            while (Disimulo.I.Activo) yield return null;
            var bano = iv.ruta[^1].position;
            Maestra.Teleportar(new Vector3(bano.x + 0.3f, 0.05f, bano.z), bano + new Vector3(-0.6f, 0.4f, -0.4f));
            yield return new WaitForSeconds(0.5f);
            Manos.Soltar();
            Time.timeScale = 3f;
            yield return new WaitForSeconds(11f);
            Time.timeScale = 1f;
            var pedazo = MemoriaPapel.Papeles[^1].pedazo;
            Log($"papel {pedazo.Registro.estado} en el piso: {pedazo.ALaVista}");
            Maestra.Teleportar(new Vector3(bano.x + 4.5f, 0.05f, bano.z - 0.6f), bano + Vector3.up);
            float limite = Time.time + 30f;
            while (iv.Asco < 0.95f && Time.time < limite) yield return null;
            Log($"Ivette con asco: {iv.Asco:F1}");
            var frente = iv.transform.position - iv.transform.forward * 1.2f;
            Maestra.Teleportar(new Vector3(frente.x, 0.05f, frente.z), iv.transform.position + Vector3.up * 1.42f);
            yield return new WaitForSeconds(0.4f);
            Log("captura asco_ivette");
            while (iv.Ocupada && Time.time < limite + 20f) yield return null;
            Log($"consecuencia «{Consecuencias.Pendiente}» · sigue tirado {pedazo.ALaVista}");
            // la maestra lo recoge y lo tira al bote
            yield return Apuntar(pedazo.transform, a => a == pedazo.Agarrable);
            Manos.Accion();
            yield return new WaitForSeconds(0.5f);
            yield return Echar(Buscar<Basurero>("basura_biblioteca"));
            Log($"al bote · consecuencia pendiente «{Consecuencias.Pendiente}»");

            // ahora en la sala, entre los estantes: tiene que ir hasta allá, no hacer la cara en el mostrador
            while (iv.Ocupada) yield return null;
            var mostrador = iv.transform.position;
            var lugar = new Vector3(-21.3f, 0.2f, 8.2f);
            var tirado = PedazoPapel.Crear(new RegistroPapel { origen = "biblioteca", zona = "biblioteca", largo = 1.2f, semilla = 8, estado = EstadoPapel.Popo },
                FindObjectsByType<PapelEnZona>().First(p => p.zona == "biblioteca").materiales, lugar);
            iv.GetComponent<Testigo>().AlDetectar(Deteccion.Visto, new EventoTravesura { tipo = TipoTravesura.Papel, nombre = "papel sucio en el piso", posicion = lugar, sucio = true });
            limite = Time.time + 25f;
            while (iv.Asco < 0.95f && Time.time < limite) yield return null;
            Log($"en la sala: asco a {Vector3.Distance(iv.transform.position, tirado.transform.position):F1} m del papel y a {Vector3.Distance(iv.transform.position, mostrador):F1} m del mostrador");
            while (iv.Ocupada && Time.time < limite + 20f) yield return null;
            Log($"de regreso a {Vector3.Distance(iv.transform.position, mostrador):F1} m del mostrador · consecuencia «{Consecuencias.Pendiente}»");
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
            var tv = Buscar<Television>("tv_pantalla");             // la de la biblioteca
            var b = tv.GetComponent<Renderer>().bounds;
            yield return PonerDvd(Buscar<ReproductorDvd>("dvd_pantalla"));
            Maestra.Teleportar(new Vector3(b.center.x + 1.6f, 0, b.center.z), b.center);
            yield return new WaitForSeconds(1f);
            Log($"frente a la TV · acción: «{Manos.TextoAccion}»");
            Log($"video reproduciendo: {tv.Video.isPlaying} · tiempo {tv.Video.time:F1} s · acción: «{Manos.TextoAccion}»");
            Manos.Accion();
            yield return new WaitForSeconds(4f);
            Log($"pantalla completa · reproduciendo {tv.Video.isPlaying} · tiempo {tv.Video.time:F1} s");
        }

        IEnumerator PonerDvd(ReproductorDvd dvd)
        {
            yield return Usar(dvd);
            yield return new WaitForSeconds(4.5f);
            Log($"DVD {dvd.name}: disco {dvd.Puesto} de {dvd.discos.Length} · reproduciendo {dvd.tv.Video.isPlaying} · {dvd.tv.Video.time:F1} s · opciones «{dvd.Accion}» y «{dvd.Accion2}»");
        }

        /// La toalla sanitaria: con niños no; embarrarla, mancharla de café, y a la basura del patio. Y el siguiente cambio tiene que esperar.
        IEnumerator ProbarToalla()
        {
            GestorTravesuras.I.sensibilidad = 0f;
            CicloDiaNoche.I.PonerHora(9f);
            Higiene.inicio = MemoriaPapel.Ahora - 5f;
            Higiene.bolso = 3;
            yield return IrA("salon_2");
            yield return new WaitForSeconds(1f);
            Cuerpo.I.QuitarseToalla();
            yield return null;
            Log($"con niños: empezó {Disimulo.I.Activo}");
            CicloDiaNoche.I.PonerHora(15f);
            yield return new WaitForSeconds(1f);
            for (float t = 0; t < 20f && Ocupacion.HayNinosAqui; t += Time.deltaTime) yield return null;      // apenas van saliendo
            Cuerpo.I.QuitarseToalla();
            while (Disimulo.I.Activo) yield return null;
            yield return new WaitForSeconds(0.6f);
            Log($"en la mano: {Manos.Cargando?.nombre} · «{Manos.TextoAccion}», «{Manos.TextoAccion2}», «{Manos.TextoAccion3}»");
            Log("captura toalla_mano");
            yield return new WaitForSeconds(3f);
            var p = Manos.Cargando.GetComponent<PedazoPapel>();
            foreach (var como in new[] { EstadoPapel.Rojo, EstadoPapel.Popo })
            {
                Maestra.Teleportar(new Vector3(-16.6f, 0.05f, como == EstadoPapel.Rojo ? -12.9f : -12.2f), new Vector3(-15.1f, 1.45f, como == EstadoPapel.Rojo ? -13.0f : -12.2f));
                Manos.Cargando.Cuerpo.position = Manos.PuntoCarga;
                yield return new WaitForSeconds(0.4f);
                if (como != EstadoPapel.Rojo) { p.Ensuciar(como); yield return new WaitForSeconds(0.2f); }
                int antes = Mancha.Todas.Count;
                Manos.Accion2();
                yield return new WaitForSeconds(3.2f);
                Log($"embarrar {como}: manchas nuevas {Mancha.Todas.Count - antes} · {(Mancha.Todas.Count > antes ? Mancha.Todas[^1].Estado + " en " + Mancha.Todas[^1].Lugar : "")}");
            }
            Log("captura toalla_embarrada");
            yield return new WaitForSeconds(3f);
            Maestra.Teleportar(new Vector3(-7.4f, 0.05f, -3.6f), new Vector3(-7.38f, 0.85f, -2.2f));
            Manos.Cargando.Cuerpo.position = Manos.PuntoCarga;
            yield return new WaitForSeconds(0.6f);
            Log($"en el bote del patio: «{Manos.TextoAccion}»");
            Manos.Accion();
            yield return new WaitForSeconds(0.6f);
            Log($"tirada: en la mano {(Manos.Cargando ? Manos.Cargando.nombre : "nada")} · papeles {MemoriaPapel.Papeles.Count}");
            Cuerpo.I.QuitarseToalla();
            yield return null;
            Log($"otra enseguida: {Disimulo.I.Activo} (debe ser False)");
            CicloDiaNoche.I.PonerHora(19f);
            Maestra.Teleportar(new Vector3(-4f, 0.05f, -7.5f), new Vector3(-4f, 0f, -9f));
            Cuerpo.I.QuitarseToalla();
            while (Disimulo.I.Activo) yield return null;
            yield return new WaitForSeconds(0.4f);
            Manos.Soltar();
            yield return new WaitForSeconds(1.8f);
            var tirada = MemoriaPapel.Papeles.Count > 0 ? MemoriaPapel.Papeles[^1].pedazo : null;
            Log($"a las 19:00 otra, tirada en el patio: a la vista {tirada != null && tirada.ALaVista}");
            if (tirada != null) Maestra.Teleportar(Maestra.transform.position, tirada.Punto);
            yield return new WaitForSeconds(0.4f);
            Log("captura toalla_piso");
            yield return new WaitForSeconds(3f);
            // el agua de la regadera y del lavabo
            yield return IrA("vestidores");
            var reg = Buscar<Lavabo>("regadera_1");
            yield return Usar(reg);
            Maestra.Teleportar(new Vector3(11.4f, 0.05f, 18.25f), new Vector3(9.5f, 1.0f, 18.25f));
            yield return new WaitForSeconds(2.8f);
            Log($"captura regadera · abierta {reg.Abierto} · {MedidorFps.Fps:F1} fps");
            yield return new WaitForSeconds(3f);
            reg.Usar(Manos);
            yield return IrA("banos_ninas");
            var lav = Buscar<Lavabo>("lavabo_ninas_0");
            yield return Usar(lav);
            Maestra.Teleportar(new Vector3(18.55f, 0.05f, -22.05f), new Vector3(19.05f, 0.62f, -22.05f));
            yield return new WaitForSeconds(1.5f);
            Log($"captura lavabo · abierto {lav.Abierto}");
            yield return new WaitForSeconds(3f);
            lav.Usar(Manos);
            // el suéter que un maestro olvidó: se ensucia y embarra
            yield return IrA("salon_1");
            yield return Usar(Buscar<PrendaColgada>("sueter_1"));
            yield return new WaitForSeconds(0.4f);
            Log($"suéter: «{Manos.TextoAccion}», «{Manos.TextoAccion2}», «{Manos.TextoAccion3}»");
            Manos.Accion3();
            while (Disimulo.I.Activo) yield return null;
            Maestra.Teleportar(new Vector3(-22.6f, 0.05f, -13.1f), new Vector3(-21.1f, 1.7f, -13.2f));
            Manos.Cargando.Cuerpo.position = Manos.PuntoCarga;
            yield return new WaitForSeconds(0.4f);
            int van = Mancha.Todas.Count;
            Log($"con el suéter sucio: «{Manos.TextoAccion2}»");
            Manos.Accion2();
            yield return new WaitForSeconds(3.2f);
            Log($"embarrada con el suéter: {Mancha.Todas.Count - van} · en {(Mancha.Todas.Count > van ? Mancha.Todas[^1].Lugar : "nada")}");
            Log("captura sueter");
            yield return new WaitForSeconds(3f);
        }

        /// La descarga por momentos: escurre, remolino, casi vacía y llenándose. Con un papel adentro.
        IEnumerator ProbarTaza()
        {
            CicloDiaNoche.I.PonerHora(15f);
            yield return IrA("banos_ninas");
            var wc = Buscar<Inodoro>("inodoro_ninas_0");
            var c = wc.transform.position;
            Maestra.Teleportar(new Vector3(c.x, 0.05f, c.z - 0.62f), c + Vector3.up * 0.05f);
            var materiales = FindObjectsByType<PapelEnZona>().First(p => p.zona == "banos").materiales;
            var papel = PedazoPapel.Crear(new RegistroPapel { origen = "banos", zona = "banos", largo = 0.8f, semilla = 4, estado = EstadoPapel.Popo }, materiales, c + Vector3.up * 0.3f);
            wc.Recibir(papel);
            yield return new WaitForSeconds(1f);
            Log("captura taza_quieta");
            yield return new WaitForSeconds(2.5f);
            wc.Usar(Manos);
            foreach (var (nombre, espera) in new[] { ("escurre", 0.45f), ("remolino", 1.1f), ("vacia", 1.35f), ("llenando", 1.6f) })
            {
                yield return new WaitForSeconds(espera);
                Time.timeScale = 0f;                              // congelada para la foto
                Log($"captura taza_{nombre}");
                yield return new WaitForSecondsRealtime(3f);
                Time.timeScale = 1f;
            }
            yield return new WaitForSeconds(3f);
            Log($"descargó: papeles en la taza {wc.Papeles} · descargando {wc.Descargando} · {MedidorFps.Fps:F1} fps");
        }

        /// Embarrar ensucia la mano, Ivette se da cuenta, queja, regaño y lavarse.
        IEnumerator ProbarManos()
        {
            GestorTravesuras.I.sensibilidad = 0f;
            CicloDiaNoche.I.PonerHora(15f);
            yield return IrA("banos_ninas");
            var materiales = FindObjectsByType<PapelEnZona>().First(p => p.zona == "banos").materiales;
            foreach (var (estado, x) in new[] { (EstadoPapel.Pipi, 14.7f), (EstadoPapel.Popo, 15.7f), (EstadoPapel.Popo, 16.1f) })
            {
                Maestra.Teleportar(new Vector3(x, 0.05f, -23.4f), new Vector3(x, 1.3f, -25.0f));
                yield return null;
                var p = PedazoPapel.Crear(new RegistroPapel { origen = "banos", zona = "banos", largo = 1f, semilla = 9, estado = estado }, materiales, Manos.PuntoCarga);
                Manos.Tomar(p.Agarrable);
                yield return new WaitForSeconds(0.4f);
                Manos.Accion2();
                yield return new WaitForSeconds(3.2f);
                Log($"tras embarrar {estado}: amarillo {ManosSucias.I.De(EstadoPapel.Pipi):F2} · café {ManosSucias.I.De(EstadoPapel.Popo):F2}");
                if (x < 16f) { Manos.Soltar(); MemoriaPapel.Papeles.Remove(p.Registro); Destroy(p.gameObject); }
                yield return null;
            }
            Log("captura manos_sucias");
            yield return new WaitForSeconds(3f);
            if (Manos.Cargando) { var g = Manos.Cargando; Manos.Soltar(); Destroy(g.gameObject); }
            CicloDiaNoche.I.PonerHora(9.6f);
            yield return IrA("biblioteca");
            var iv = Ivette.I.transform.position;
            Maestra.Teleportar(new Vector3(iv.x - 0.3f, 0.05f, iv.z - 2.2f), iv + Vector3.up * 1.4f);
            GestorTravesuras.I.sensibilidad = 2f;
            float limite = Time.time + 20f;
            while (ManosSucias.I.VecesDelatada == 0 && Time.time < limite) yield return null;
            Log($"frente a Ivette: delatada {ManosSucias.I.VecesDelatada} · quejas {Quejas.Total} · consecuencia «{Consecuencias.Pendiente}»");
            yield return new WaitForSeconds(0.6f);
            Log("captura manos_ivette");
            yield return new WaitForSeconds(3f);
            GestorTravesuras.I.sensibilidad = 0f;
            yield return IrA("direccion");
            Maestra.Teleportar(new Vector3(11.9f, 0.05f, -8.1f), Directora.I.transform.position + Vector3.up * 1.1f);
            yield return new WaitForSeconds(9f);
            Log($"tras el regaño: «{Consecuencias.Pendiente}»");
            yield return IrA("banos_ninas");
            var lav = Buscar<Lavabo>("lavabo_ninas_0");
            yield return Usar(lav);
            yield return new WaitForSeconds(0.6f);
            Log($"con el agua abierta: «{Manos.TextoAccion}» y «{Manos.TextoAccion2}»");
            Manos.Accion2();
            yield return new WaitForSeconds(1.1f);
            Log("captura manos_lavando");
            yield return new WaitForSeconds(3f);
            Log($"lavadas: sucias {ManosSucias.Hay} · consecuencia «{Consecuencias.Pendiente}»");
        }

        IEnumerator ProbarApagadores()
        {
            CicloDiaNoche.I.PonerHora(9f);
            yield return IrA("salon_1");
            var a = Buscar<Apagador>("apagador_salon_1");
            var aspas = a.ventiladores[0];
            float antes = aspas.transform.eulerAngles.y;
            yield return Usar(a);
            Manos.Accion2();
            yield return new WaitForSeconds(4f);
            antes = aspas.transform.eulerAngles.y;
            yield return new WaitForSeconds(0.5f);
            Log($"salón 1 · luz {a.Luz} · nivel {a.Nivel:F2} · ventilador {a.Aire} · aspas quietas {Mathf.Abs(Mathf.DeltaAngle(antes, aspas.transform.eulerAngles.y)) < 0.5f}");
            Maestra.Teleportar(vistas[6].position, mirar[6].position);
            yield return new WaitForSeconds(0.6f);
            Log("captura luz_apagada_dia");
            yield return new WaitForSeconds(3f);
            CicloDiaNoche.I.PonerHora(21f);
            yield return new WaitForSeconds(1f);
            Log($"de noche · nivel {a.Nivel:F2} · salón 2 prendido {Buscar<Apagador>("apagador_salon_2").Luz}");
            Log("captura luz_apagada_noche");
            yield return new WaitForSeconds(3f);
            yield return Usar(a);
            yield return new WaitForSeconds(1f);
            Log($"prendida otra vez · nivel {a.Nivel:F2}");
            yield return PonerDvd(Buscar<ReproductorDvd>("dvd_salon_1"));
            Maestra.Teleportar(new Vector3(-24.6f, 0.05f, -11.9f), new Vector3(-26.8f, 1.65f, -12.4f));
            yield return new WaitForSeconds(0.6f);
            Log($"captura dvd_salon · {MedidorFps.Fps:F1} fps");
            yield return new WaitForSeconds(3f);
        }

        /// Todo el ciclo del traje de baño y la toalla, con la alberca vacía.
        IEnumerator ProbarAlberca()
        {
            GestorTravesuras.I.sensibilidad = 0f;
            CicloDiaNoche.I.PonerHora(15f);
            yield return IrA("closet");
            Log("captura closet");
            yield return new WaitForSeconds(3f);
            var a = Alberca.I;
            Maestra.Teleportar(new Vector3(3.4f, 0.05f, 22.4f), new Vector3(3.4f, -0.1f, 24.4f));
            yield return new WaitForSeconds(0.4f);
            Log($"en la orilla sin traje: «{Manos.TextoAccion}» · {Manos.TextoAccion2 ?? "sin segunda opción"}");
            Manos.Accion();
            yield return new WaitForSeconds(0.5f);
            Log($"sin traje no se puede: clavándose {Nado.I.Clavandose}");

            yield return Usar(Buscar<PrendaColgada>("traje_1"));
            yield return new WaitForSeconds(0.5f);
            Log($"en la mano: {Manos.Cargando?.nombre} · «{Manos.TextoAccion}», «{Manos.TextoAccion2}», «{Manos.TextoAccion3}»");
            Log("captura traje_en_la_mano");
            yield return new WaitForSeconds(3f);
            var percha = Buscar<Cambiador>("cambiador").transform.position;
            Maestra.Teleportar(percha + new Vector3(1.1f, 0.05f - percha.y, 0f), percha);
            if (Manos.Cargando) Manos.Cargando.Cuerpo.position = Manos.PuntoCarga;
            yield return new WaitForSeconds(0.6f);
            Log($"en el vestidor: «{Manos.TextoAccion}» · «{Manos.TextoAccion2}»");
            Manos.Accion();
            yield return new WaitForSeconds(1.2f);
            Log("captura cambiandose");
            while (Disimulo.I.Activo) yield return null;
            Log($"con traje {Vestuario.ConTraje} · el espejo trabaja {EspejoCerca().Activo} · {MedidorFps.Fps:F1} fps");
            var luna = EspejoCerca().transform.position;
            Maestra.Teleportar(new Vector3(luna.x + 0.15f, 0.05f, luna.z + 1.25f), luna);
            yield return new WaitForSeconds(2.5f);
            Log($"frente al espejo · {MedidorFps.Fps:F1} fps (peor {MedidorFps.PeorMs:F0} ms)");
            Log("captura espejo_traje");
            yield return new WaitForSeconds(3f);

            Maestra.Teleportar(new Vector3(3.4f, 0.05f, 22.4f), new Vector3(3.4f, -0.1f, 24.4f));
            yield return new WaitForSeconds(0.4f);
            Log($"en la orilla con traje: «{Manos.TextoAccion}» y «{Manos.TextoAccion2}»");
            Manos.Accion();
            yield return new WaitForSeconds(1.5f);
            while (Nado.I.Clavandose) { if (Nado.I.Sumergida) { Log("captura bajo_el_agua"); yield return new WaitForSeconds(0.4f); break; } yield return null; }
            while (Nado.I.Clavandose) yield return null;
            yield return new WaitForSeconds(2.5f);
            Log($"tras el clavado: en el agua {Nado.I.EnAgua} · ojos a {Camera.main.transform.position.y - a.Nivel:F2} m del agua · clavados {Nado.I.Clavados}");
            Log("captura flotando");
            yield return new WaitForSeconds(3f);
            var esc = Buscar<Escalerilla>("escalerilla");
            esc.Usar(Manos);
            yield return new WaitForSeconds(0.8f);
            Log($"salió por la escalerilla: en el agua {Nado.I.EnAgua} · altura {Maestra.transform.position.y:F2}");
            var tram = Buscar<Trampolin>("trampolin");
            tram.Usar2(Manos);
            yield return null;
            while (Nado.I.Clavandose) yield return null;
            yield return new WaitForSeconds(1f);
            Log($"bombita del trampolín: clavados {Nado.I.Clavados} · en el agua {Nado.I.EnAgua} · y {Maestra.transform.position.y:F2}");
            Maestra.Teleportar(new Vector3(23.3f, -0.35f, 29.6f), new Vector3(16f, 0f, 29.6f));
            yield return new WaitForSeconds(0.8f);
            Log($"en los escalones: en el agua {Nado.I.EnAgua} · altura {Maestra.transform.position.y:F2}");

            // el traje se ensucia puesto, se lo quita y lo deja tirado en el pasillo
            Maestra.Teleportar(new Vector3(18f, 0.05f, 12.5f), new Vector3(18f, 1f, 14f));
            yield return new WaitForSeconds(0.4f);
            Cuerpo.I.Dejar(EstadoPapel.Popo);
            yield return new WaitForSeconds(0.8f);
            Log("captura vigilando");
            while (Disimulo.I.Activo) yield return null;
            Log($"traje {Vestuario.Traje.Colores} · maestra sucia {Cuerpo.I.Sucia}");
            Maestra.Teleportar(percha + new Vector3(1.1f, 0.05f - percha.y, 0f), percha);
            yield return new WaitForSeconds(0.5f);
            Manos.Accion();
            while (Disimulo.I.Activo) yield return null;
            Log($"se cambió: con traje {Vestuario.ConTraje} · en la mano {Manos.PrendaEnMano?.Datos.Colores}");
            Maestra.Teleportar(new Vector3(2f, 0.05f, -3.4f), new Vector3(3.2f, 0f, -4.4f));
            if (Manos.Cargando) Manos.Cargando.Cuerpo.position = Manos.PuntoCarga;
            yield return new WaitForSeconds(0.6f);
            Log($"en el pasillo: «{Manos.TextoAccion}»");
            var tirado = Manos.PrendaEnMano;
            Manos.Accion();
            yield return new WaitForSeconds(2.5f);
            Log($"tirado: a la vista {tirado.ALaVista} · anónimo {tirado.Anonima} · queja {tirado.Queja} · zona «{tirado.Zona}»");
            Maestra.Teleportar(Maestra.transform.position, tirado.Punto);
            yield return new WaitForSeconds(0.4f);
            Log("captura traje_tirado");
            yield return new WaitForSeconds(3f);
            GestorTravesuras.I.sensibilidad = 2f;
            int quejas = Quejas.Total;
            ManosSucias.I.Lavar();                                      // con las manos sucias sí la culparían
            yield return new WaitForSeconds(3f);
            CicloDiaNoche.I.PonerHora(10.6f);
            yield return new WaitForSeconds(2.5f);
            Log($"en el receso lo encuentran: descubierto {Vigilancia.I.Descubierta(tirado)} · quejas nuevas {Quejas.Total - quejas} (con las manos limpias deben ser 0)");
            GestorTravesuras.I.sensibilidad = 0f;

            // la toalla la limpia y se queda con la mancha
            CicloDiaNoche.I.PonerHora(15f);
            yield return IrA("vestidores");
            yield return Usar(Buscar<PrendaColgada>("toalla_2"));
            yield return new WaitForSeconds(0.5f);
            Log($"toalla: «{Manos.TextoAccion2}»");
            Manos.Accion2();
            while (Disimulo.I.Activo) yield return null;
            Log($"maestra sucia {Cuerpo.I.Sucia} · toalla {Manos.PrendaEnMano?.Datos.Colores}");
            Manos.Soltar();
            yield return new WaitForSeconds(1.5f);
            Maestra.Teleportar(Maestra.transform.position, Prenda.Todas[^1].Punto);
            yield return new WaitForSeconds(0.4f);
            Log($"captura toalla_tirada · {MedidorFps.Fps:F1} fps · pasos dados {FindAnyObjectByType<Pasos>().Dados}");
            yield return new WaitForSeconds(3f);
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

        // ------------------------------------------------------------ V1: vida de la maestra

        static Digestion Digestion => VidaMaestra.I.Digestion;
        static Expediente Expediente => VidaMaestra.I.Expediente;
        static string Barras => $"comida {Digestion.comida:F0} · amarillo {Digestion.amarillo:F0} · café {Digestion.cafe:F0} · riesgo {Digestion.riesgo:F0}";

        IEnumerator ProbarVida()
        {
            GestorTravesuras.I.sensibilidad = 0f;
            var reloj = CicloDiaNoche.I;
            reloj.PonerHora(14.5f);
            yield return IrA("comedor");
            yield return null;
            Digestion.amarillo = Digestion.cafe = Digestion.riesgo = 0f;
            Digestion.comida = 6f;
            yield return new WaitForSeconds(0.5f);
            Cuerpo.I.Dejar(EstadoPapel.Popo);
            yield return null;
            Log($"sin comer: empezó {Disimulo.I.Activo} (debe ser False) · ritmo al caminar {Maestra.Ritmo:F2}");
            Log("captura vida_sin_nada");
            yield return new WaitForSeconds(3f);

            // comprar un licuado desde el menú, con los botones de verdad
            yield return Usar(Buscar<Cafeteria>("menu_cafeteria"));
            yield return new WaitForSeconds(0.4f);
            Log($"menú abierto {Hud.I.PanelAbierto} · trae ${Expediente.dinero}");
            Log("captura menu");
            yield return new WaitForSeconds(3f);
            int antes = Expediente.dinero;
            FindObjectsByType<UnityEngine.UI.Button>().First(b => b.name.StartsWith("Boton Licuado")).onClick.Invoke();
            yield return new WaitForSeconds(0.5f);
            Log($"compró {Manos.Cargando?.nombre} · pagó ${antes - Expediente.dinero} · menú abierto {Hud.I.PanelAbierto} · opciones «{Manos.TextoAccion}» y «{Manos.TextoAccion2}»");
            Log("captura licuado_en_la_mano");
            yield return new WaitForSeconds(3f);

            var silla = FindObjectsByType<Asiento>().First(a => a.name.StartsWith("asiento_com_s00"));
            yield return Apuntar(silla.transform, _ => Manos.Objetivo == silla, conCarga: true);
            Log($"con el licuado frente a la silla: «{Manos.TextoAccion}»");
            Manos.Accion();
            yield return new WaitForSeconds(1f);
            Log($"sentada {Sentarse.I.Sentada} · ojos a {Camera.main.transform.position.y:F2} m · «{Manos.TextoAccion}» y «{Manos.TextoAccion2}»");
            Manos.Accion2();
            yield return new WaitForSeconds(1.2f);
            Log("captura bebiendo_sentada");
            yield return new WaitForSeconds(3f);
            Log($"se lo acabó: en la mano {(Manos.Cargando ? Manos.Cargando.nombre : "nada")} · {Barras}");
            Sentarse.I.Levantarse();
            yield return new WaitForSeconds(0.5f);
            Digestion.riesgo = 0f;                                        // aquí no toca enfermarse
            reloj.PonerHora(reloj.Reloj.Hora + 1.4f);
            yield return new WaitForSeconds(0.3f);
            Log($"una hora y media después: {Barras}");
            reloj.PonerHora(reloj.Reloj.Hora + 2.4f);
            yield return new WaitForSeconds(1.5f);
            Log($"casi cuatro horas después: {Barras}");
            Cuerpo.I.Dejar(EstadoPapel.Popo);
            while (Disimulo.I.Activo) yield return null;
            Log($"con {(Necesidad.Todas.Count > 0 ? "algo" : "nada")} en el piso · {Barras}");
            float chico = Necesidad.Todas.Count > 0 ? Necesidad.Todas[^1].transform.localScale.x : 0f;
            Digestion.cafe = 100f;
            yield return new WaitForSeconds(1.5f);
            Cuerpo.I.Dejar(EstadoPapel.Popo);
            while (Disimulo.I.Activo) yield return null;
            Log($"tamaño con 35 de café: {chico:F2} · con 100: {Necesidad.Todas[^1].transform.localScale.x:F2} · {Barras}");

            // las toallitas del casillero 4: una vez al día, y limpian las manos sin lavabo
            var bote = FindAnyObjectByType<Toallitas>();
            yield return Usar(bote);
            yield return new WaitForSeconds(0.5f);
            ManosSucias.Ensuciar(EstadoPapel.Popo, 0.4f);
            Maestra.Teleportar(new Vector3(23f, 0.05f, -11f), new Vector3(23f, 2.6f, -14f));
            yield return new WaitForSeconds(0.6f);
            Log($"toallitas: trae {VidaMaestra.I.Mandado.toallitas} · «{Manos.TextoAccion2}»");
            yield return Captura("toallitas");
            Manos.Accion2();
            yield return new WaitForSeconds(2.5f);
            Log($"manos sucias {ManosSucias.Hay} (debe ser False) · quedan {VidaMaestra.I.Mandado.toallitas}");
        }

        IEnumerator ProbarDiarrea()
        {
            GestorTravesuras.I.sensibilidad = 0f;
            CicloDiaNoche.I.PonerHora(15f);
            yield return IrA("banos_ninas");
            // cuando le toca, llega a la taza
            Digestion.Comer(Menu.TortaOlvidada);
            Digestion.riesgo = 100f;
            CicloDiaNoche.I.PonerHora(16.6f);
            yield return new WaitForSeconds(0.4f);
            Log($"retortijones {Diarrea.Activa} · le quedan {Diarrea.I.Queda:F0} s · ritmo {Maestra.Ritmo:F2}");
            Log("captura retortijon");
            yield return new WaitForSeconds(3f);
            var wc = Buscar<Inodoro>("inodoro_ninas_0");
            yield return Usar(wc);
            yield return new WaitForSeconds(2f);
            Log("captura diarrea_disimulo");
            while (Disimulo.I.Activo) yield return null;
            Log($"llegadas {Diarrea.I.Llegadas} · accidentes {Diarrea.I.Accidentes} · por descargar {wc.PorDescargar} · {Barras}");
            for (int k = 0; k < 2; k++)
            {
                while (wc.Descargando) yield return null;
                yield return Usar(wc);
                yield return new WaitForSeconds(7f);
                Log($"descarga {k + 1}: por descargar {wc.PorDescargar}");
            }

            // en un salón con niños se aguanta; al quedarse solo, ahí queda
            CicloDiaNoche.I.PonerHora(9f);
            yield return IrA("salon_1");
            Digestion.cafe = 60f;
            Digestion.diarrea = true;
            yield return null;
            Time.timeScale = 6f;
            while (Diarrea.I.Queda > 0f) yield return null;
            yield return new WaitForSeconds(5f);
            Time.timeScale = 1f;
            Log($"con niños y sin tiempo: sigue {Diarrea.Activa} · accidentes {Diarrea.I.Accidentes} (deben ser 0)");
            Log("captura aguantando");
            yield return new WaitForSeconds(3f);
            CicloDiaNoche.I.PonerHora(15f);
            yield return new WaitForSeconds(0.5f);
            while (Disimulo.I.Activo) yield return null;
            var n = Necesidad.Todas.Count > 0 ? Necesidad.Todas[^1] : null;
            Log($"solo: accidentes {Diarrea.I.Accidentes} · enorme {n != null && n.Enorme} · maestra sucia {Cuerpo.I.Sucia} · manos {ManosSucias.Colores}");
            if (n == null) yield break;
            Maestra.Teleportar(Maestra.transform.position, n.Punto);
            yield return new WaitForSeconds(0.5f);
            Log("captura accidente");
            yield return new WaitForSeconds(3f);
            int dinero = Expediente.dinero, tallones = 0;
            yield return Apuntar(n.transform, _ => Manos.Objetivo == n);
            while (n != null && tallones < 20) { Manos.Accion(); tallones++; yield return new WaitForSeconds(0.35f); }
            Log($"limpiarlo tomó {tallones} tallones · le pagaron ${Expediente.dinero - dinero}");
        }

        IEnumerator ProbarDinero()
        {
            GestorTravesuras.I.sensibilidad = 0f;
            var ciclo = CicloDiaNoche.I;
            IEnumerator Dia(bool entrega)
            {
                if (ciclo.Reloj.Hora > 8f) ciclo.Reloj.Dia++;
                if (ciclo.Reloj.FinDeSemana) ciclo.Reloj.Dia += 2;
                ciclo.PonerHora(7.9f);
                yield return null;
                ciclo.PonerHora(12.95f);
                yield return IrA(entrega ? "salon_1" : "patio");
                if (entrega) { yield return new WaitForSeconds(1f); Grupos.I.Formar(); }
                ciclo.PonerHora(13.05f);
                if (entrega) yield return LlevarALaReja();
                yield return new WaitForSeconds(0.3f);
                ciclo.PonerHora(14.01f);
                yield return new WaitForSeconds(0.3f);
            }
            int antes = Expediente.dinero;
            yield return Dia(entrega: true);
            Log($"día con entrega: +${Expediente.dinero - antes} · {Expediente.puntos} puntos");
            yield return new WaitForSeconds(1f);
            Log("captura cobrar");
            yield return new WaitForSeconds(3f);
            antes = Expediente.dinero;
            yield return Dia(entrega: false);
            Log($"día sin entrega: +${Expediente.dinero - antes} · {Expediente.puntos} puntos");
            antes = Expediente.dinero;
            Quejas.Levantar(Motivo.Cafe, "el patio", "");
            yield return null;
            Log($"queja: −${antes - Expediente.dinero} · {Expediente.puntos} puntos · racha {Expediente.racha}");
            for (int k = 0; k < 6; k++) yield return Dia(entrega: true);
            Log($"seis días después: ${Expediente.dinero} · {Expediente.puntos} puntos · {Expediente.Rango} · medallas [{string.Join(", ", Expediente.medallas)}]");
            yield return new WaitForSeconds(1f);
            Hud.I.AbrirExpediente();
            yield return new WaitForSeconds(0.5f);
            Log("captura expediente");
            yield return new WaitForSeconds(3f);
            Hud.I.CerrarPaneles();
            VidaMaestra.I.Guardar();
            VerGuardado();
        }

        IEnumerator ProbarCatastrofe()
        {
            GestorTravesuras.I.sensibilidad = 0f;
            CicloDiaNoche.I.PonerHora(15f);
            yield return IrA("salon_1");
            Maestra.Teleportar(new Vector3(-25.45f, 0.05f, -7.2f), new Vector3(-25.45f, 1.2f, -6f));      // junto a la puerta, el pizarrón y las bancas
            Digestion.amarillo = Digestion.cafe = Digestion.riesgo = 100f;
            yield return new WaitForSeconds(0.6f);
            Log($"barras: {Barras} · catástrofe {Digestion.Catastrofe}");
            Log("captura barras_llenas");
            yield return new WaitForSeconds(3f);
            Cuerpo.I.Dejar(EstadoPapel.Popo);
            yield return new WaitForSeconds(2.5f);
            Log("captura catastrofe_disimulo");
            while (Disimulo.I.Activo) yield return null;
            yield return null;
            var yo = Maestra.transform.position;
            float lejos = Salpicado.Todos.Count == 0 ? 0f : Salpicado.Todos.SelectMany(s => s.GetComponents<BoxCollider>()).Max(c => Vector3.Distance(c.bounds.center, yo + Vector3.up * 0.8f));
            Log($"superficies [{string.Join(", ", Salpicado.Todos.Select(s => $"{s.name.Substring(10)} {s.Manchas}"))}] · la más lejana a {lejos:F1} m · en el piso {Necesidad.Todas.Count} · {Barras} · {MedidorFps.Fps:F1} fps");
            foreach (var (que, mira) in new[] { ("puerta", new Vector3(-25.6f, 1.0f, -6f)), ("piso", new Vector3(-25.2f, 0f, -8.4f)), ("pared", new Vector3(-26.9f, 1.0f, -7.6f)) })
            {
                Maestra.Teleportar(new Vector3(-24.9f, 0.05f, -8.1f), mira);
                yield return new WaitForSeconds(0.6f);
                Log($"captura catastrofe_{que}");
                yield return new WaitForSeconds(3f);
            }
            if (Salpicado.Todos.Count == 0) yield break;
            var uno = Salpicado.Todos[0];
            int antes = Salpicado.Todos.Count, t = 0;
            Maestra.Teleportar(yo, uno.GetComponent<BoxCollider>().bounds.center);
            yield return new WaitForSeconds(0.4f);
            Log($"frente a una: «{Manos.TextoAccion}»");
            while (uno != null && t < 10) { uno.Usar(Manos); t++; yield return new WaitForSeconds(0.3f); }
            Log($"limpiar una superficie: {t} tallones · de {antes} a {Salpicado.Todos.Count}");
            // que la intendenta también pueda
            CicloDiaNoche.I.PonerHora(16f);
            yield return null;
            Time.timeScale = 5f;
            float limite = Time.time + 400f;
            while (Intendenta.I.EnTurno && Time.time < limite) yield return null;
            Time.timeScale = 1f;
            Log($"después del turno de las 16:00: superficies {Salpicado.Todos.Count} · en el piso {Necesidad.Todas.Count}");
        }

        IEnumerator ProbarJuana()
        {
            GestorTravesuras.I.sensibilidad = 0f;
            CicloDiaNoche.I.PonerHora(9f);
            yield return IrA("cafeteria_barra");
            Digestion.riesgo = 0f;
            Digestion.enCamino.Clear();
            var caja = Buscar<Cafeteria>("caja_cafeteria");
            Maestra.Teleportar(new Vector3(23.9f, 0.05f, -12.05f), Juana.I.transform.position + Vector3.up * 1.25f);
            yield return new WaitForSeconds(1.4f);
            Log($"Juana presente {Juana.I.Presente} · frente a la caja: «{Manos.TextoAccion}»");
            Log("captura juana");
            yield return new WaitForSeconds(3f);
            bool compro = caja.Comprar(Menu.Por("papaya"));
            yield return new WaitForSeconds(0.6f);
            Log($"papaya: vendida {compro} · ventas {Juana.I.Ventas}");
            Log("captura juana_vende");
            yield return new WaitForSeconds(3f);
            Manos.Accion2();
            yield return new WaitForSeconds(3.2f);
            Log($"papaya en ayunas: riesgo {Digestion.riesgo:F0} (deben ser {Menu.Por("papaya").riesgo + Digestion.EnAyunas:F0})");
            Hud.I.AbrirMenu(caja);
            yield return new WaitForSeconds(0.5f);
            Log("captura menu_nuevo");
            yield return new WaitForSeconds(3f);
            Hud.I.CerrarPaneles();
            ManosSucias.Ensuciar(EstadoPapel.Popo, 0.5f);
            yield return new WaitForSeconds(0.3f);
            Log($"con las manos sucias: vendida {caja.Comprar(Menu.Por("agua"))} (debe ser False)");
            CicloDiaNoche.I.PonerHora(17f);
            yield return new WaitForSeconds(0.5f);
            Log($"a las 17:00: presente {Juana.I.Presente} · autoservicio {caja.Comprar(Menu.Por("agua"))}");
        }

        IEnumerator ProbarTimbre()
        {
            var ciclo = CicloDiaNoche.I;
            ciclo.PonerHora(10.45f);
            yield return IrA("direccion");
            Maestra.Teleportar(new Vector3(10.4f, 0.05f, -9.0f), new Vector3(12.9f, 1.1f, -11f));
            yield return new WaitForSeconds(1f);
            var sentada = Directora.I.transform.position;
            int antes = Timbre.I.Sonadas;
            ciclo.PonerHora(10.495f);
            float limite = Time.time + 25f;
            while (Directora.I.VecesQueToco == 0 && Time.time < limite) yield return null;
            Log($"directora tocó {Directora.I.VecesQueToco} · a {Vector3.Distance(sentada, Directora.I.transform.position):F1} m de su silla · sonó {Timbre.I.Sonadas - antes} · {ciclo.Reloj.Texto}");
            Log("captura directora_timbre");
            while (Directora.I.Ocupada && Time.time < limite + 10f) yield return null;
            yield return new WaitForSeconds(1.5f);
            Log($"de regreso a {Vector3.Distance(sentada, Directora.I.transform.position):F2} m de su silla");
            Log("captura directora_sentada");
            yield return new WaitForSeconds(3f);
            Energia.Poner(Energia.Timbre, false);
            antes = Timbre.I.Sonadas;
            ciclo.PonerHora(10.995f);
            limite = Time.time + 25f;
            while (Directora.I.VecesQueToco == 1 && Time.time < limite) yield return null;
            yield return new WaitForSeconds(1f);
            Log($"sin corriente: lo tocó {Directora.I.VecesQueToco == 2} · sonó {Timbre.I.Sonadas - antes} (deben ser 0)");
            Energia.Normal();
            yield return IrA("patio");
            antes = Timbre.I.Sonadas;
            ciclo.PonerHora(12.995f);
            yield return new WaitForSeconds(4f);
            Log($"lejos de la oficina también suena: {Timbre.I.Sonadas - antes}");
        }

        IEnumerator ProbarCamaras()
        {
            GestorTravesuras.I.sensibilidad = 0f;
            var ciclo = CicloDiaNoche.I;
            ciclo.PonerHora(15f);
            yield return IrA("explanada");
            var cam = CamaraSeguridad.Todas.First(c => c.id == "explanada");
            Log($"cámaras a la vista: {string.Join(", ", CamaraSeguridad.Todas.Select(c => c.id))}");
            Maestra.Teleportar(new Vector3(17.2f, 0.05f, 0.6f), cam.transform.position);
            float limite = Time.time + 20f;
            while (!cam.Ve(Maestra.transform.position + Vector3.up * 1.2f) && Time.time < limite) yield return null;
            yield return new WaitForSeconds(0.4f);
            Log($"la ve: {SistemaCamaras.I.LaVe?.id}");
            Log("captura camara_te_ve");
            yield return new WaitForSeconds(3f);
            // debajo de la cámara no la alcanza
            Maestra.Teleportar(new Vector3(21.8f, 0.05f, -5.1f), new Vector3(20.6f, 2f, -5f));
            bool abajo = false;
            for (float t = 0; t < CamaraSeguridad.Vuelta; t += 0.5f) { abajo |= cam.Ve(Maestra.transform.position + Vector3.up * 1.2f); yield return new WaitForSeconds(0.05f); }
            Log($"a un lado de la cámara: la ve {abajo} (debe ser False)");

            IEnumerator Cochinada()
            {
                yield return IrA("explanada");
                Maestra.Teleportar(new Vector3(17.2f, 0.05f, 0.6f), new Vector3(17.2f, 1f, -6f));
                Digestion.cafe = 60f;
                for (int k = 0; k < 6; k++)
                {
                    int van = SistemaCamaras.I.Cinta.cinta.Count;
                    Digestion.cafe = 60f;
                    Cuerpo.I.Dejar(EstadoPapel.Popo);
                    while (Disimulo.I.Activo) yield return null;
                    if (SistemaCamaras.I.Cinta.cinta.Count > van) break;
                    yield return new WaitForSeconds(3.4f);
                }
                foreach (var n in Necesidad.Todas.ToArray()) n.Limpiar();       // que solo quede la grabación
            }
            yield return Cochinada();
            Log($"grabado: {string.Join(" | ", SistemaCamaras.I.Cinta.cinta.Select(g => $"{g.Cuando} {g.camara} {g.que}"))}");
            int quejas = Quejas.Total;
            ciclo.Reloj.Dia++;
            ciclo.PonerHora(8.8f);
            yield return new WaitForSeconds(1f);
            Log($"al otro día la directora la revisa: quejas nuevas {Quejas.Total - quejas} (debe ser 1)");
            // esta vez la borra en la tarde, con la oficina sola
            ciclo.PonerHora(15f);
            yield return Cochinada();
            yield return IrA("direccion");
            var monitor = FindAnyObjectByType<Monitoreo>();
            Maestra.Teleportar(new Vector3(12.1f, 0.05f, -9.58f), monitor.transform.position);
            yield return new WaitForSeconds(4f);
            Log($"monitoreo: «{Manos.TextoAccion}» · [{monitor.EnPantalla}] · dibujó {monitor.Dibujadas} · alberca cargada {GestorZonas.I.Cargada("alberca")} · {MedidorFps.Fps:F1} fps (peor {MedidorFps.PeorMs:F0} ms)");
            Log("captura monitoreo");
            yield return new WaitForSeconds(3f);
            Manos.Accion();
            yield return new WaitForSeconds(2f);
            Log("captura monitoreo_2");
            yield return new WaitForSeconds(3f);
            var cinta = FindObjectsByType<CosaDireccion>().First(c => c.cosa == Cosa.Grabadora);
            yield return Usar(cinta);
            yield return new WaitForSeconds(0.5f);
            Log($"lista abierta {Hud.I.PanelAbierto} · grabaciones {SistemaCamaras.I.Cinta.cinta.Count}");
            Log("captura grabaciones");
            yield return new WaitForSeconds(3f);
            for (int k = 0; k < 12 && SistemaCamaras.I.Cinta.cinta.Count > 0; k++)
            {
                FindObjectsByType<UnityEngine.UI.Button>().First(b => b.name.StartsWith("Boton ")).onClick.Invoke();
                yield return null;
                yield return null;
            }
            Hud.I.CerrarPaneles();
            quejas = Quejas.Total;
            ciclo.Reloj.Dia++;
            ciclo.PonerHora(8.8f);
            yield return new WaitForSeconds(1f);
            Log($"borrada: quedan {SistemaCamaras.I.Cinta.cinta.Count} · quejas nuevas {Quejas.Total - quejas} (deben ser 0)");
        }

        static Interruptor Boton(string id) => FindObjectsByType<Interruptor>().First(i => i.circuito == id);

        IEnumerator Oprimir(string id)
        {
            var b = Boton(id);
            Maestra.Teleportar(new Vector3(28.65f, 0.05f, b.transform.position.z), b.transform.position);
            yield return new WaitForSeconds(0.35f);
            Log($"botón {id}: «{Manos.TextoAccion}»");
            if (Manos.Objetivo == b) Manos.Accion(); else Log($"FALLA: apunta a {(Manos.Objetivo ? Manos.Objetivo.name : "nada")}");
            yield return new WaitForSeconds(0.35f);
        }

        IEnumerator ProbarCaseta()
        {
            GestorTravesuras.I.sensibilidad = 0f;
            var ciclo = CicloDiaNoche.I;
            var m = CuartoDeMaquinas.I;
            ciclo.PonerHora(14.5f);
            yield return IrA("direccion");
            var puerta = Buscar<PuertaCaseta>("puerta_maquinas");
            puerta.Usar(Manos);
            yield return new WaitForSeconds(0.4f);
            Log($"sin llave ni rango: abre {puerta.Abierta} (debe ser False)");
            yield return Usar(FindObjectsByType<CosaDireccion>().First(c => c.cosa == Cosa.Llavero));
            Log($"trae la llave: {PuertaCaseta.TraeLlave}");
            yield return IrA("maquinas_afuera");
            yield return new WaitForSeconds(0.8f);
            Log("captura maquinas_afuera");
            yield return new WaitForSeconds(3f);
            puerta.Usar(Manos);
            yield return IrA("_maquinas");
            Log($"con llave: abierta {puerta.Abierta} · lugar «{GestorZonas.I.SalaActual?.nombre}»");
            Log("captura maquinas_adentro");
            yield return new WaitForSeconds(3f);
            foreach (var id in new[] { "salones", "camaras", "faroles" }) yield return Oprimir(id);
            Log("captura tablero");
            yield return new WaitForSeconds(3f);
            Log($"salones con luz {Energia.Hay("salones")} · cámaras prendidas {CamaraSeguridad.Todas.Count(c => c.Prendida)}");
            yield return Oprimir("general");
            Log($"general abajo: algo con corriente {Energia.Circuitos.Any(Energia.Hay)} (debe ser False)");
            Boton("general").Usar(Manos);

            // la bomba: se oye y se apaga sola
            m.Tinacos.banos = 12f;
            m.Tinacos.alberca = 90f;
            yield return Oprimir("bomba");
            yield return new WaitForSeconds(2.5f);
            var motor = m.bomba.GetComponents<AudioSource>().First(a => a.loop);
            Log($"bomba prendida: suena {motor.isPlaying} a volumen {motor.volume:F2} · medallas [{string.Join(", ", Expediente.medallas)}]");
            Maestra.Teleportar(new Vector3(28.75f, 0.05f, 23.9f), new Vector3(27.7f, 0.5f, 25.0f));
            yield return new WaitForSeconds(0.5f);
            Log("captura bomba");
            yield return new WaitForSeconds(3f);
            for (int k = 0; k < 12 && Energia.Hay(Energia.Bomba); k++) { ciclo.PonerHora(ciclo.Reloj.Hora + 0.25f); yield return new WaitForSeconds(0.1f); }
            yield return new WaitForSeconds(2.5f);
            Log($"llenos {m.Tinacos.banos:F0} y {m.Tinacos.alberca:F0} · se apagó sola {m.ApagadasSolas} · sigue sonando {motor.isPlaying} (debe ser False)");

            // lo demás
            foreach (var tipo in new[] { TipoAparato.Bomba, TipoAparato.ValvulaBanos, TipoAparato.Filtro, TipoAparato.Caldera, TipoAparato.Purga, TipoAparato.Radio, TipoAparato.Extractor, TipoAparato.Extintor, TipoAparato.Transformador })
            {
                var a = FindObjectsByType<Aparato>().First(x => x.tipo == tipo);
                if (tipo == TipoAparato.Purga) m.Caldera.presion = 0.7f;
                yield return Usar(a);
                yield return new WaitForSeconds(tipo == TipoAparato.Caldera ? 1.2f : 0.6f);
                if (tipo == TipoAparato.Caldera) { Log("captura caldera"); yield return new WaitForSeconds(3f); }
            }
            Log($"llave de los baños cerrada {m.Tinacos.Cerrada(Tinacos.Banos)} · caldera {Caldera.Nombre(m.Caldera.nivel)} · presión {m.Caldera.presion:F1} · {MedidorFps.Fps:F1} fps");
            yield return IrA("banos_ninas");
            var lav = Buscar<Lavabo>("lavabo_ninas_0");
            lav.Usar(Manos);
            var wc = Buscar<Inodoro>("inodoro_ninas_0");
            wc.Usar(Manos);
            yield return new WaitForSeconds(0.3f);
            Log($"sin paso de agua: lavabo {lav.Abierto} · descarga {wc.Descargando} (deben ser False)");
            yield return IrA("salon_1");
            yield return new WaitForSeconds(1.2f);
            var ap = FindObjectsByType<Apagador>().First(a => a.sala == "salon_1");
            Log($"salón sin corriente: nivel de luz {ap.Nivel:F2} · apagador arriba {ap.Luz}");
            Log("captura salon_sin_luz");
            yield return new WaitForSeconds(3f);
        }

        /// A las 19:30 se apagan los edificios; a las 7:50 la intendenta camina hasta el tablero, prende todo y llena los tinacos.
        IEnumerator ProbarApertura()
        {
            GestorTravesuras.I.sensibilidad = 0f;
            CuartoDeMaquinas.CierraEnPruebas = true;
            var ciclo = CicloDiaNoche.I;
            var m = CuartoDeMaquinas.I;
            ciclo.PonerHora(19.4f);
            yield return null;
            ciclo.PonerHora(19.6f);
            yield return new WaitForSeconds(0.5f);
            Log($"cerrado: por prender [{string.Join(", ", Energia.PorPrender)}] · faroles {Energia.Hay(Energia.Faroles)}");
            m.Tinacos.banos = 55f;
            m.Tinacos.alberca = 80f;
            m.Tinacos.Girar(Tinacos.Alberca);
            ciclo.Reloj.Dia++;
            ciclo.PonerHora(7.8f);
            yield return IrA("maquinas_afuera");
            Log($"antes: por prender {Energia.PorPrender.Count} · intendenta trabajando {Intendenta.I.EnTurno}");
            float inicio = Time.time, limite = Time.time + 150f;
            while (!Intendenta.I.EnTurno && Time.time < limite) yield return null;
            Log($"sale a las {ciclo.Reloj.Texto}");
            while (Energia.PorPrender.Count > 0 && Vector3.Distance(Intendenta.I.transform.position, m.bomba.position) > 6.5f && Time.time < limite) yield return null;
            yield return IrA("_maquinas");
            Maestra.Teleportar(new Vector3(28.0f, 0.05f, 23.2f), new Vector3(28.9f, 1.2f, 21.2f));
            while (Energia.PorPrender.Count > 3 && Time.time < limite) yield return null;
            Log("captura intendenta_abre");
            while (Energia.PorPrender.Count > 0 && Time.time < limite) yield return null;
            yield return new WaitForSeconds(3f);
            Log($"prendió todo a las {ciclo.Reloj.Texto} ({Time.time - inicio:F0} s) · bomba {Energia.Hay(Energia.Bomba)} · llaves cerradas {m.Tinacos.cerradas.Count}");
            limite = Time.time + 170f;
            Time.timeScale = 3f;
            while (Intendenta.I.EnTurno && Time.time < limite) yield return null;
            Time.timeScale = 1f;
            Log($"terminó a las {ciclo.Reloj.Texto} · tinacos {m.Tinacos.banos:F0} y {m.Tinacos.alberca:F0} · bomba {Energia.Hay(Energia.Bomba)} · se apagó sola {m.ApagadasSolas}");
            CuartoDeMaquinas.CierraEnPruebas = false;
        }

        IEnumerator ProbarDireccion()
        {
            GestorTravesuras.I.sensibilidad = 0f;
            CicloDiaNoche.I.PonerHora(9.2f);
            yield return IrA("direccion");
            yield return new WaitForSeconds(1f);
            CosaDireccion De(Cosa c) => FindObjectsByType<CosaDireccion>().First(x => x.cosa == c);
            De(Cosa.Llavero).Usar(Manos);
            Log($"con la directora: toma la llave {PuertaCaseta.TraeLlave} (debe ser False)");
            yield return new WaitForSeconds(1f);
            De(Cosa.Grabadora).Usar(Manos);
            Log($"con la directora: abre las grabaciones {Hud.I.PanelAbierto} (debe ser False)");
            CicloDiaNoche.I.PonerHora(15f);
            Quejas.Levantar(Motivo.Cafe, "el patio", "");
            yield return new WaitForSeconds(1f);
            foreach (var c in new[] { Cosa.Telefono, Cosa.Impresora, Cosa.CajaFuerte, Cosa.Microfono, Cosa.Expedientes })
            {
                yield return Usar(De(c));
                yield return new WaitForSeconds(0.8f);
                if (c == Cosa.Impresora) { Log($"en la mano: {Manos.Cargando?.nombre}"); Manos.Soltar(); }
                if (c == Cosa.Microfono) { Manos.Accion2(); yield return new WaitForSeconds(1f); }
                if (c != Cosa.Expedientes) continue;
                Hud.I.CerrarPaneles();
                yield return null;
                int antes = Expediente.quejasMes;
                Log($"expedientes: segunda opción «{Manos.TextoAccion2}»");
                Manos.Accion2();
                Log($"quejas del mes: de {antes} a {Expediente.quejasMes}");
            }
            Maestra.Teleportar(new Vector3(11.4f, 0.05f, -9.0f), new Vector3(11.1f, 0.6f, -11.8f));
            yield return new WaitForSeconds(0.5f);
            Log("captura oficina_sur");
            yield return new WaitForSeconds(3f);
        }

        void VerGuardado() => Log($"guardado: ${Expediente.dinero} · {Expediente.puntos} puntos · {Expediente.Rango} · medallas [{string.Join(", ", Expediente.medallas)}] · {Barras} · {CicloDiaNoche.I.Reloj.NombreDia} {CicloDiaNoche.I.Reloj.Texto} (día {CicloDiaNoche.I.Reloj.Dia}) · alberca {CuartoDeMaquinas.I.Niveles.alberca * 100f:F0} % · pozo {CuartoDeMaquinas.I.Niveles.pozo * 100f:F0} % · P-2 abierta {CuartoDeMaquinas.I.Niveles.p2Abierta} · credencial {Expediente.credencial}");

        /// Se sienta en todos: tiene que poder apuntarles, ver sin quedar dentro de nada y pararse en un lugar libre.
        IEnumerator ProbarAsientos()
        {
            CicloDiaNoche.I.PonerHora(16f);
            var vistos = new HashSet<string>();
            int bien = 0, pendientes = 0;
            foreach (var vista in new[] { "patio", "comedor", "direccion", "audiovisual", "salon_1", "salon_2", "alberca", "biblioteca", "sentencias" })
            {
                yield return IrA(vista);
                string zona = GestorZonas.I.ZonaActual ?? vista;
                foreach (var a in FindObjectsByType<Asiento>().Where(a => (GestorZonas.I.ZonaEn(a.transform.position) == (GestorZonas.I.ZonaActual ?? (vista == "sentencias" ? vista : ""))) && vistos.Add(a.gameObject.scene.name + a.name)).OrderBy(a => a.name).ToArray())
                {
                    // su zona se descargó por andar lejos: le toca cuando se llegue a ella
                    if (a == null) { pendientes++; continue; }
                    string nombre = a.name;
                    yield return Apuntar(a.transform, _ => Manos.Objetivo == a);
                    if (a == null || Manos.Objetivo != a) { Log($"asiento {nombre}: NO SE LE PUEDE APUNTAR"); continue; }
                    Manos.Accion();
                    Time.timeScale = 5f;
                    yield return new WaitForSeconds(0.6f);
                    Time.timeScale = 1f;
                    bool sentada = Sentarse.I.Sentada, tapada = Physics.CheckSphere(Camera.main.transform.position, 0.10f, ~0, QueryTriggerInteraction.Ignore);
                    if (nombre.Contains("com_s10") || nombre.Contains("dir_sof_0") || nombre.Contains("grada_0_5")) { yield return new WaitForSeconds(0.4f); Log($"captura sentada_{nombre}"); yield return new WaitForSeconds(2.5f); }
                    if (nombre.Contains("ves_maestras_0"))
                    {
                        // de paso, que en el espejo también se vea sentada
                        var luna = EspejoCerca().GetComponent<Renderer>().bounds.center - Camera.main.transform.position;
                        Maestra.Orientar(Mathf.Atan2(luna.x, luna.z) * Mathf.Rad2Deg, 4f);
                        yield return new WaitForSeconds(0.6f);
                        Log("captura sentada_espejo");
                        yield return new WaitForSeconds(2.5f);
                    }
                    Sentarse.I.Levantarse();
                    yield return null;
                    var pie = Maestra.transform.position;
                    bool cabe = !Physics.OverlapCapsule(pie + Vector3.up * 0.36f, pie + Vector3.up * 1.40f, 0.26f, ~0, QueryTriggerInteraction.Ignore).Any(c => c is not CharacterController);
                    if (sentada && !tapada && cabe) bien++;
                    else Log($"asiento {nombre}: MAL · sentada {sentada} · vista tapada {tapada} · cabe de pie {cabe}");
                }
                Log($"{vista} ({zona}): {bien} de {vistos.Count} bien hasta ahora");
            }
            Log($"asientos: {bien} de {vistos.Count} bien · sin probar {pendientes}");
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
