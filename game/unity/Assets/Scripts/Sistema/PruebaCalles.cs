using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace Nbp
{
    /// <summary>
    /// Escenarios de afuera (ver PruebaAutomatica):
    ///   tienda     cruzar, entrar, saludar, comprar de todo, comerse un dulce, poner el rollo nuevo, lavarse con jabón, y encontrarla cerrada
    ///   calles     una foto y los fps en cada parada de las dos calles, los callejones y la casona
    ///   movimiento cada quien camina frente a la cámara: cuánto patinan los pies, y luego qué hacen parados
    ///   calidad    de cerca, una foto y los fps de cada falla de docs/juego-calidad.md, y los espejos de los baños
    ///   borde      caminar contra todo el borde del mapa: nadie se sale
    /// </summary>
    public partial class PruebaAutomatica
    {
        static Mandado Mandado => VidaMaestra.I.Mandado;

        /// Camina de verdad (con choques) en línea recta. Devuelve qué tan cerca quedó.
        IEnumerator Andar(Vector3 meta, float velocidad = 3.2f)
        {
            var cc = Maestra.GetComponent<CharacterController>();
            float antes = float.MaxValue, atorada = 0f;
            while (atorada < 0.35f)
            {
                var d = meta - Maestra.transform.position;
                d.y = 0;
                if (d.magnitude < 0.15f) break;
                atorada = d.magnitude > antes - 0.002f ? atorada + Time.deltaTime : 0f;
                antes = Mathf.Min(antes, d.magnitude);
                cc.Move((Vector3.ClampMagnitude(d, 1f).normalized * velocidad + Vector3.down * 2f) * Time.deltaTime);
                yield return null;
            }
        }

        IEnumerator ProbarTienda()
        {
            GestorTravesuras.I.sensibilidad = 0f;
            CicloDiaNoche.I.PonerHora(9f);
            Expediente.dinero = 200;
            Maestra.Teleportar(new Vector3(0, 0.05f, -27f), new Vector3(-2.8f, 1.6f, -40f));
            yield return EsperarZonas();
            yield return Andar(new Vector3(-2.8f, 0, -39.6f));
            yield return EsperarZonas();
            var puerta = Buscar<Puerta>("puerta_tienda");
            Log($"cruzó la calle: en {Maestra.transform.position:F1} · «{GestorZonas.I.SalaActual?.nombre}» · tienda cargada {GestorZonas.I.Cargada("tienda")}");
            yield return Captura("tienda_fachada");
            yield return Usar(puerta, desdeAfuera: true);
            yield return new WaitForSeconds(1f);
            Maestra.Teleportar(new Vector3(-2.8f, 0.05f, -39.9f), new Vector3(-2.8f, 1.5f, -45f));
            yield return Andar(new Vector3(-2.8f, 0, -42.4f));
            yield return new WaitForSeconds(0.6f);
            Log($"adentro: en {Maestra.transform.position:F1} · «{GestorZonas.I.SalaActual?.nombre}» · {MedidorFps.Fps:F1} fps");
            Maestra.Teleportar(new Vector3(-0.6f, 0.05f, -41.7f), Teofila.I.transform.position + Vector3.up * 1.2f);
            yield return Captura("teofila");
            Maestra.Teleportar(new Vector3(0.9f, 0.05f, -43.0f), Teofila.I.transform.position + Vector3.up * 1.3f);
            yield return Captura("teofila_cerca");
            var mostrador = Buscar<Tiendita>("mostrador_tienda");
            yield return Usar(mostrador);
            yield return new WaitForSeconds(0.6f);
            Log($"lista abierta {Hud.I.PanelAbierto}");
            yield return Captura("tienda_lista");
            Hud.I.CerrarPaneles();
            int toallas = Higiene.bolso, dinero = Expediente.dinero;
            foreach (var a in Surtido.EnVenta) { Log($"compró {a.id}: {mostrador.Comprar(a)}"); yield return new WaitForSeconds(1.2f); }
            Log($"toallas {toallas} → {Higiene.bolso} · rollos {Mandado.rollos} · jabón {Mandado.jabon} · ${dinero} → ${Expediente.dinero}");
            foreach (var p in Menu.Dulces)
            {
                bool si = mostrador.Comprar(p);
                yield return new WaitForSeconds(0.5f);
                Log($"dulce {p.id}: {si} · en la mano «{Manos.Cargando?.nombre}» · «{Manos.TextoAccion2}»");
                if (p == Menu.Dulces[0]) yield return Captura("tienda_dulce");
                if (Manos.Cargando) { var g = Manos.Cargando.gameObject; Manos.Soltar(); Destroy(g); }
                yield return null;
            }
            Expediente.dinero = 3;
            Log($"sin dinero: {mostrador.Comprar(Surtido.Toallas)} (debe ser False)");
            yield return new WaitForSeconds(1f);

            // el rollo nuevo y el jabón, en el baño
            CicloDiaNoche.I.PonerHora(15f);
            yield return IrA("banos_ninas");
            var rollo = Buscar<RolloPapel>("papel_ninas_0");
            rollo.Tomar(20f);
            yield return Apuntar(rollo.transform, _ => Manos.Objetivo == rollo);
            Log($"rollo acabado: «{Manos.TextoAccion}» y «{Manos.TextoAccion2}»");
            Manos.Accion2();
            yield return new WaitForSeconds(0.6f);
            Log($"repuesto: {rollo.Metros:F1} m · le quedan {Mandado.rollos}");
            ManosSucias.Ensuciar(EstadoPapel.Popo, 0.4f);
            var lav = Buscar<Lavabo>("lavabo_ninas_0");
            yield return Usar(lav);
            yield return new WaitForSeconds(0.4f);
            Manos.Accion2();
            yield return new WaitForSeconds(3.2f);
            Log($"lavada con jabón: sucias {ManosSucias.Hay} · jabón {Mandado.jabon} · perfumada {Higiene.Perfumada(MemoriaPapel.Ahora)}");

            // de noche
            CicloDiaNoche.I.PonerHora(20.5f);
            Maestra.Teleportar(new Vector3(-2.8f, 0.05f, -39.6f), new Vector3(-2.8f, 1.2f, -40.6f));
            yield return EsperarZonas();
            yield return new WaitForSeconds(1.2f);
            if (puerta.Abierta) { puerta.Cerrar(); yield return new WaitForSeconds(1f); }
            yield return Usar(puerta, desdeAfuera: true);
            yield return new WaitForSeconds(0.5f);
            Log($"a las 20:30: abierta {puerta.Abierta} · Teófila presente {Teofila.I != null && Teofila.I.Presente} (deben ser False)");
            yield return Captura("calle_noche");
        }

        IEnumerator ProbarCalles()
        {
            CicloDiaNoche.I.PonerHora(15f);
            GestorTravesuras.I.sensibilidad = 0f;
            var fps = new List<float>();
            foreach (var n in new[] { "calle_1", "calle_1_este", "tienda_afuera", "calle_2", "callejon_1", "callejon_2", "casona", "entrada", "jardin" })
            {
                yield return IrA("_" + n);
                yield return new WaitForSeconds(2f);
                Log($"{n} · «{GestorZonas.I.SalaActual?.nombre}» · {MedidorFps.Fps:F1} fps (peor {MedidorFps.PeorMs:F0} ms)");
                fps.Add(MedidorFps.Fps);
                yield return Captura("afuera_" + n);
            }
            Log($"afuera: {fps.Average():F1} fps de promedio · mínimo {fps.Min():F1}");
        }

        static Espejo EspejoCerca() => FindObjectsByType<Espejo>().OrderBy(e => Vector3.Distance(e.transform.position, Maestra.transform.position)).First();

        /// Parada en (x, z) y viendo a (vx, vy, vz), en coordenadas de kinder.py.
        IEnumerator VerDeCerca(string n, float x, float z, float vx, float vy, float vz, List<float> fps)
        {
            Maestra.Teleportar(new Vector3(x, 0.05f, -z), new Vector3(vx, vy, -vz));
            yield return EsperarZonas();
            Maestra.Teleportar(new Vector3(x, 0.05f, -z), new Vector3(vx, vy, -vz));       // ya con el piso cargado
            yield return new WaitForSeconds(2f);
            Log($"{n} · «{GestorZonas.I.SalaActual?.nombre}» · {MedidorFps.Fps:F1} fps (peor {MedidorFps.PeorMs:F0} ms)");
            fps.Add(MedidorFps.Fps);
            yield return Captura("calidad_" + n);
        }

        /// Lo que reportó el usuario el 23 de diciembre: el espejo, la taza, el gas, la esquina, las mochilas, los faroles y los horarios.
        IEnumerator ProbarRevision()
        {
            GestorTravesuras.I.sensibilidad = 0f;
            CicloDiaNoche.I.PonerHora(15f);
            var fps = new List<float>();
            yield return IrA("banos_ninas");
            ManosSucias.Ensuciar(EstadoPapel.Popo, 0.4f);
            var lav = Buscar<Lavabo>("lavabo_ninas_0");
            yield return Usar(lav);
            yield return new WaitForSeconds(0.6f);
            var luna = EspejoCerca().GetComponent<Renderer>().bounds.center;
            Maestra.Orientar(Maestra.Yaw, 4f);
            lav.Usar2(Manos);
            ManoMaestra.I.Hacer(Gesto.Frotar, lav.transform.position + Vector3.up * 0.15f);
            yield return new WaitForSeconds(0.35f);
            yield return Captura("rev_espejo");
            var roto = FindObjectsByType<Inodoro>().First(w => w.name == "inodoro_ninas_2_roto").transform.position;
            yield return VerDeCerca("rev_taza", roto.x, -roto.z + 0.95f, roto.x, 0.4f, -roto.z, fps);
            yield return VerDeCerca("rev_gas", 25.4f, 18.7f, 26.0f, 0.95f, 17.3f, fps);
            yield return VerDeCerca("rev_esquina", 28.6f, 18.8f, 27.1f, 1.0f, 17.1f, fps);
            CicloDiaNoche.I.PonerHora(9.1f);
            yield return VerDeCerca("rev_mochilas", -23.6f, 11.6f, -21.1f, 1.0f, 12.2f, fps);
            CicloDiaNoche.I.PonerHora(15f);
            yield return VerDeCerca("rev_sin_mochilas", -23.6f, 11.6f, -21.1f, 1.0f, 12.2f, fps);
            CicloDiaNoche.I.PonerHora(16.95f);
            yield return VerDeCerca("rev_reja_abierta", 0f, 22f, 0f, 1.4f, 28f, fps);
            CicloDiaNoche.I.PonerHora(17.05f);
            yield return VerDeCerca("rev_reja_cerrada", 0f, 22f, 0f, 1.4f, 28f, fps);
            Maestra.Teleportar(new Vector3(0.6f, 0.05f, -29.6f), new Vector3(0.7f, 1.2f, -28f));
            yield return new WaitForSeconds(1.5f);
            Log($"afuera a las 17:05: «{Manos.TextoAccion}»");
            CicloDiaNoche.I.PonerHora(19.45f);
            yield return VerDeCerca("rev_farol_afuera", -10f, 3.4f, -4f, 1.6f, 4.4f, fps);
            CuartoDeMaquinas.CierraEnPruebas = true;
            CicloDiaNoche.I.PonerHora(19.6f);
            yield return new WaitForSeconds(1f);
            var salon = Buscar<Puerta>("puerta_salon_2");
            yield return Usar(salon, desdeAfuera: true);
            Log($"salón 2B a las 19:36 por fuera: abierta {salon.Abierta} (debe ser False) · luz en salones {Energia.Hay("salones")} · timbre {Energia.Hay(Energia.Timbre)}");
            yield return VerDeCerca("rev_farol_adentro", -5.4f, 8.6f, -5.6f, 1.6f, 4f, fps);
            CicloDiaNoche.I.PonerHora(20.3f);
            yield return VerDeCerca("rev_tienda_cerrada", -0.5f, 35.5f, -0.5f, 1.7f, 40.6f, fps);
            int dia = CicloDiaNoche.I.Reloj.Dia;
            VidaMaestra.I.Dormir();
            yield return new WaitForSeconds(1f);
            Log($"durmió: del día {dia} al {CicloDiaNoche.I.Reloj.Dia} · {CicloDiaNoche.I.Reloj.Texto} · reja abierta {Buscar<Reja>("puerta_reja_L").Abierta}");
            Log($"revisión: {fps.Average():F1} fps de promedio · mínimo {fps.Min():F1}");
        }

        /// La segunda tanda del 23 de diciembre: el brazo en la puerta, la tienda por atrás, los torniquetes, intendencia y la emergencia con llave.
        IEnumerator ProbarRevision2()
        {
            GestorTravesuras.I.sensibilidad = 0f;
            CicloDiaNoche.I.PonerHora(15f);
            var fps = new List<float>();
            yield return VerDeCerca("rev2_tienda", -0.3f, 35.2f, -0.3f, 1.75f, 40.6f, fps);
            yield return VerDeCerca("rev2_fruta", -0.3f, 38.2f, -0.1f, 0.75f, 40.2f, fps);
            yield return VerDeCerca("rev2_atras", 1.6f, 49.9f, -0.4f, 1.3f, 47.7f, fps);
            Maestra.Teleportar(new Vector3(-2.75f, 0.05f, -39.75f), new Vector3(-2.45f, 1.05f, -40.6f));
            yield return EsperarZonas();
            yield return new WaitForSeconds(1f);
            var tienda = Buscar<Puerta>("puerta_tienda");
            Manos.Accion();
            yield return new WaitForSeconds(0.30f);
            var ojos = Manos.camara.transform.position;
            Log($"mano en la puerta: a {Vector3.Angle(ManoMaestra.I.Palma - ojos, tienda.PuntoGesto.Value - ojos):F1}° de la manija, vista desde sus ojos · la hoja va en {tienda.Angulo:F0}°");
            yield return Captura("rev2_mano_puerta");
            yield return new WaitForSeconds(1f);
            Log($"puerta de la tienda: abierta {tienda.Abierta} · {tienda.Angulo:F0}°");

            yield return VerDeCerca("rev2_biblioteca", -20.2f, -2.8f, -20.6f, 1.0f, -9f, fps);
            int antes = Torniquete.Vueltas;
            Maestra.Teleportar(new Vector3(-21.3f, 0.05f, 4.0f), new Vector3(-21.3f, 1.3f, 9f));
            yield return new WaitForSeconds(0.6f);
            yield return Andar(new Vector3(-21.3f, 0, 5.45f), 1.4f);
            yield return Captura("rev2_torniquete");
            yield return Andar(new Vector3(-21.3f, 0, 7.0f), 1.4f);
            yield return new WaitForSeconds(0.5f);
            Log($"torniquete: {antes} → {Torniquete.Vueltas} vueltas · quedó en z {Maestra.transform.position.z:F1} (debe ser 7.0)");
            yield return VerDeCerca("rev2_rincon", -25.0f, -6.5f, -23.3f, 0.4f, -8.2f, fps);
            var camino = Rutas.Buscar(Ivette.I.transform.position, new Vector3(-22.4f, 0, 8.6f), Rutas.HayLugar);
            Log($"Ivette hasta la sala: {camino.Count} tramos · llega a {(camino.Count > 0 ? Vector3.Distance(camino[^1], new Vector3(-22.4f, camino[^1].y, 8.6f)) : 99f):F1} m");
            yield return VerDeCerca("rev2_intendencia", 22.3f, 6.7f, 25.4f, 0.8f, 7.5f, fps);
            yield return VerDeCerca("rev2_botes", -7.1f, 3.4f, -7.4f, 0.55f, 2.05f, fps);

            CicloDiaNoche.I.PonerHora(9.6f);
            yield return IrA("direccion");
            yield return new WaitForSeconds(1.5f);
            var llavero = FindObjectsByType<CosaDireccion>().First(c => c.cosa == Cosa.Llavero);
            Log($"llavero: «{llavero.Accion2}» · le toca {LlaveEmergencia.TocaAhora}");
            llavero.Usar2(Manos);
            yield return new WaitForSeconds(1.2f);
            Log($"trae la llave de emergencia {LlaveEmergencia.Trae} (debe ser True)");
            yield return VerDeCerca("rev2_caja_lejos", 24.4f, -34.4f, 26.9f, 1.2f, -37.9f, fps);
            Maestra.Teleportar(new Vector3(26.1f, 0.05f, 38.2f), new Vector3(26.9f, 1.22f, 37.95f));
            yield return new WaitForSeconds(1.5f);
            var caja = Buscar<CajaEmergencia>("puerta_emergencia");
            Log($"caja: «{caja.Accion}»");
            caja.Usar(Manos);
            yield return new WaitForSeconds(1.2f);
            yield return Captura("rev2_caja_abierta");
            var boton = FindObjectsByType<BotonEmergencia>().First();
            Log($"botón: disponible {boton.Disponible} · nadando {Nino.Todos.Count(n => n.Estado == Nino.Modo.Nadando)}");
            boton.Usar(Manos);
            Maestra.Teleportar(new Vector3(25.4f, 0.05f, 21.9f), new Vector3(16.0f, -1.0f, 29.5f));
            yield return new WaitForSeconds(4f);
            yield return Captura("rev2_salen_del_agua");
            yield return new WaitForSeconds(4f);
            Log($"a media alarma: queda {Alberca.Cantidad * 100f:F0} % · vaciando {CuartoDeMaquinas.I.Vaciando}");
            yield return Captura("rev2_remolino");
            yield return new WaitForSeconds(10f);
            Log($"tras la alarma: nadando {Nino.Todos.Count(n => n.Estado == Nino.Modo.Nadando)} (debe ser 0) · parados {Nino.Todos.Count(n => n.Estado == Nino.Modo.DePie)} · quejas {Quejas.Total} · sonando {boton.Sonando}");
            Log($"revisión 2: {fps.Average():F1} fps de promedio · mínimo {fps.Min():F1}");
        }

        /// La alberca y el pozo: vaciar con la alarma, llenar con el botón, y entrar, bajar, bucear y oír el pozo.
        IEnumerator ProbarPozo()
        {
            GestorTravesuras.I.sensibilidad = 0f;
            CicloDiaNoche.I.PonerHora(15f);
            var fps = new List<float>();
            var m = CuartoDeMaquinas.I;
            yield return VerDeCerca("pozo_nave", 25.4f, -21.6f, 2f, 0.4f, -32f, fps);
            yield return VerDeCerca("pozo_barda", 4.2f, -22.2f, -3.4f, 1.0f, -28.5f, fps);
            m.VaciarAlberca(0.5f, 6f);
            yield return new WaitForSeconds(3.4f);
            Log($"vaciándose: queda {Alberca.Cantidad * 100f:F0} % · nivel {Alberca.I.Nivel:F2} m");
            yield return Captura("pozo_remolino");
            yield return new WaitForSeconds(5f);
            Log($"vacía: {Alberca.Cantidad * 100f:F0} % (debe ser 0) · se puede nadar {m.Niveles.SePuedeNadar} (debe ser False)");
            yield return Captura("pozo_alberca_vacia");
            Maestra.Teleportar(new Vector3(20.5f, 0.05f - 1.05f, 29.5f), new Vector3(2f, -1f, 29.5f));
            yield return new WaitForSeconds(0.8f);
            yield return Andar(new Vector3(4f, 0, 29.6f), 3f);
            Log($"caminó por el fondo: x {Maestra.transform.position.x:F1} · altura {Maestra.transform.position.y:F2} (debe ser cerca de -2.5) · en el agua {Nado.I.EnAgua}");
            // el botón, en su cuarto
            Maestra.Teleportar(new Vector3(28.4f, 0.05f, 20.25f), new Vector3(27.4f, 1.36f, 20.42f));
            yield return EsperarZonas();
            yield return new WaitForSeconds(1f);
            var boton = FindObjectsByType<Aparato>().First(a => a.tipo == TipoAparato.LlenarAlberca);
            Log($"botón: «{boton.Accion}» · la mira apunta a «{Manos.TextoAccion}»");
            boton.Usar(Manos);
            yield return new WaitForSeconds(6f);
            Log($"llenando {m.Niveles.llenando}: va en {Alberca.Cantidad * 100f:F0} %");
            yield return Captura("pozo_tablero");
            m.Niveles.alberca = 0.55f;
            yield return VerDeCerca("pozo_llenandose", 8.0f, -22.2f, 5f, -1.0f, -29f, fps);
            m.Niveles.alberca = 1f;

            // la puerta pide acceso
            Maestra.Teleportar(new Vector3(-0.5f, 0.05f, 22.0f), new Vector3(-1.5f, 1.1f, 22.0f));
            yield return new WaitForSeconds(0.6f);
            var puerta = Buscar<PuertaPozo>("puerta_pozo");
            puerta.Usar(Manos);
            yield return new WaitForSeconds(0.6f);
            Log($"sin credencial: abierta {puerta.Abierta} (debe ser False)");
            Expediente.credencial = true;
            puerta.Usar(Manos);
            yield return new WaitForSeconds(1.4f);
            Log($"con credencial: abierta {puerta.Abierta} (debe ser True)");
            yield return VerDeCerca("pozo_desde_arriba", -8.9f, -25.6f, -4.6f, -1.4f, -29.8f, fps);

            // bucear con agua: la escalera lleva abajo aunque esté lleno
            var esc = FindObjectsByType<EscaleraMarina>().First();
            Maestra.Teleportar(esc.salida.position, esc.transform.position);
            yield return new WaitForSeconds(0.5f);
            esc.Usar(Manos);
            Maestra.Simular = new Vector2(0, -1f);
            yield return new WaitForSeconds(7f);
            Log($"en la escalera: altura {Maestra.transform.position.y:F1} m · sumergida {Nado.I.Sumergida} · {Nado.I.Metros:F1} m de agua encima · aire {Nado.I.Aire.Queda * 100f:F0} %");
            yield return Captura("pozo_bajo_el_agua");
            Maestra.Simular = null;
            EscaleraMarina.Soltar();
            yield return new WaitForSeconds(9f);
            Log($"se soltó y flotó: altura {Maestra.transform.position.y:F1} m · sumergida {Nado.I.Sumergida} (debe ser False)");
            // vacío: se baja hasta la placa
            m.Niveles.p2Abierta = true;
            m.Niveles.pozo = 0f;
            Maestra.Teleportar(esc.salida.position, esc.transform.position);
            yield return new WaitForSeconds(0.5f);
            esc.Usar(Manos);
            Maestra.Simular = new Vector2(0, -1f);
            float limite = Time.time + 18f;
            while (EscaleraMarina.En != null && Time.time < limite) yield return null;
            Maestra.Simular = null;
            yield return new WaitForSeconds(1f);
            Log($"en el fondo: altura {Maestra.transform.position.y:F1} m (debe ser -15) · «{GestorZonas.I.SalaActual?.nombre}» · {MedidorFps.Fps:F1} fps");
            yield return Captura("pozo_fondo");
            // de noche contesta
            CicloDiaNoche.I.PonerHora(22f);
            m.Niveles.p2Abierta = false;
            m.Niveles.pozo = 1f;
            Maestra.Teleportar(new Vector3(-9.4f, 0.05f, 26.2f), new Vector3(-4.7f, 0.3f, 29.5f));
            yield return new WaitForSeconds(0.6f);
            Pozo.I.Golpear(2);
            yield return new WaitForSeconds(5.5f);
            Log($"de noche: contestó {Pozo.I.Contesto} veces (debe ser 1)");
            yield return Captura("pozo_noche");
            Log($"pozo: {fps.Average():F1} fps de promedio · mínimo {fps.Min():F1}");
        }

        IEnumerator ProbarCalidad()
        {
            GestorTravesuras.I.sensibilidad = 0f;
            CicloDiaNoche.I.PonerHora(9f);
            var fps = new List<float>();
            foreach (var vista in new[] { "banos_ninas", "biblioteca" })
            {
                yield return IrA(vista);
                if (vista == "biblioteca") { Maestra.Teleportar(new Vector3(-24.6f, 0.05f, 3.0f), new Vector3(-25.9f, 1.4f, 3.0f)); yield return EsperarZonas(); }
                var e = EspejoCerca();
                var c = e.GetComponent<Renderer>().bounds.center;
                var pie = c + e.frente * 0.95f;
                yield return VerDeCerca("espejo_" + vista, pie.x, -pie.z, c.x, c.y, -c.z, fps);
                Log($"espejo «{e.name}» trabajando: {e.Activo}");
            }
            foreach (var (n, x, z, vx, vy, vz) in new[]
            {
                ("coladera", 16.9f, 23.2f, 16.4f, 0f, 22.2f),
                ("mostrador", 1.3f, 43.0f, 2.0f, 1.0f, 44.0f),
                ("anaquel", 2.2f, 45.9f, 2.0f, 1.15f, 47.4f),
                ("clientes", -3.0f, 45.9f, -3.0f, 1.0f, 47.4f),
                ("barda", 31.5f, 9.9f, 30.1f, 1.55f, 9.2f),
                ("bolsas", 24.2f, 3.6f, 25.4f, 0.1f, 2.6f),
                ("gas", 25.0f, 18.6f, 26.0f, 0.6f, 17.4f),
                ("teclado", -28.5f, 21.98f, -27.7f, 1.3f, 21.98f),
                ("esquina_salon", -0.8f, 3.2f, -3.0f, 1.0f, 6.0f),
                ("lampara_verde", 22.6f, 3.4f, 24.6f, 2.8f, 5.7f),
                ("placa_vestidor", 13.9f, -15.5f, 12.5f, 1.62f, -15.8f),
                ("regadera", 11.3f, -18.3f, 9.6f, 0.2f, -19.4f),
                ("audiovisual", 18.0f, 9.8f, 14.2f, 1.2f, 9.8f),
                ("computadora", 12.3f, 11.0f, 11.8f, 0.92f, 10.1f),
                ("caja_fuerte", 10.75f, 10.4f, 10.75f, 0.35f, 11.7f),
                ("caja_juana", 23.9f, 12.4f, 25.0f, 1.1f, 12.0f),
            }) yield return VerDeCerca(n, x, z, vx, vy, vz, fps);
            for (int k = 1; k <= 3; k++)
            {
                // se abren desde lejos: solo importa lo que hay adentro
                var hoja = Buscar<PuertaMueble>("casillero_" + k);
                if (hoja == null) continue;
                if (!hoja.Abierta) hoja.Usar(Manos);
                yield return VerDeCerca("casillero_" + k, 22.05f, 11.5f + (k - 0.5f) * 0.44f, 21.25f, k == 3 ? 0.7f : 1.25f, 11.5f + (k - 0.5f) * 0.44f, fps);
                if (hoja.Abierta) hoja.Usar(Manos);
            }
            Log($"calidad: {fps.Average():F1} fps de promedio · mínimo {fps.Min():F1}");
            CicloDiaNoche.I.PonerHora(20.5f);
            yield return VerDeCerca("noche_barda", 31.5f, 9.9f, 30.1f, 1.55f, 9.2f, fps);
            yield return VerDeCerca("noche_bolsas", 24.2f, 3.6f, 25.4f, 0.1f, 2.6f, fps);
            yield return VerDeCerca("noche_audiovisual", 18.0f, 9.8f, 14.2f, 1.2f, 9.8f, fps);
        }

        /// En el recreo: pasan de lado frente a la cámara, de ida y vuelta. El pie que pisa no debería moverse respecto al piso.
        IEnumerator ProbarMovimiento()
        {
            GestorTravesuras.I.sensibilidad = 0f;
            CicloDiaNoche.I.PonerHora(10.6f);
            yield return IrA("explanada");
            yield return new WaitForSeconds(1.5f);
            var quienes = Companera.Todas.Where(c => c.Presente).Cast<Personaje>().ToList();
            Vector3 a = new(13.2f, 0.03f, 4.2f), b = new(18.6f, 0.03f, 4.2f);
            Maestra.Teleportar(new Vector3(15.9f, 0.05f, 0.6f), new Vector3(15.9f, 0.9f, 4.2f));
            foreach (var p in quienes)
            {
                p.transform.position = a;
                p.Ensayar(new[] { b, a }, 1.3f);
                yield return new WaitForSeconds(0.8f);
                var pies = p.GetComponentsInChildren<Transform>().Where(t => t.name is "ball_l" or "ball_r").ToArray();
                var antes = pies.Select(t => t.position).ToArray();
                var cuerpo = p.transform.position;
                float patina = 0f, avanza = 0f, hunde = 1f, limite = Time.time + 16f;
                while (p.Ocupada && Time.time < limite)
                {
                    yield return new WaitForEndOfFrame();
                    int pisa = pies[0].position.y < pies[1].position.y ? 0 : 1;
                    Vector2 Plano(Vector3 v) => new(v.x, v.z);
                    patina += Vector2.Distance(Plano(pies[pisa].position), Plano(antes[pisa]));
                    avanza += Vector2.Distance(Plano(p.transform.position), Plano(cuerpo));
                    hunde = Mathf.Min(hunde, pies[pisa].position.y - p.transform.position.y);
                    antes = pies.Select(t => t.position).ToArray();
                    cuerpo = p.transform.position;
                }
                Log($"{p.name}: caminó {avanza:F1} m · el pie que pisa patinó {patina / Mathf.Max(0.1f, avanza) * 100f:F0} % · planta más baja {hunde * 100f:F0} cm · {MedidorFps.Fps:F1} fps");
                p.transform.position = new Vector3(a.x + quienes.IndexOf(p) * 1.4f, 0.03f, 5.6f);
            }
            Log("parados y jugando");
            Maestra.Teleportar(new Vector3(12.6f, 0.05f, -0.4f), new Vector3(17f, 0.7f, 5f));
            yield return new WaitForSeconds(9f);
            Log($"recreo: {MedidorFps.Fps:F1} fps (peor {MedidorFps.PeorMs:F0} ms)");
        }

        /// Avienta a la maestra contra el borde desde cada tramo de calle y callejón.
        IEnumerator ProbarBorde()
        {
            CicloDiaNoche.I.PonerHora(15f);
            var limite = FindAnyObjectByType<LimiteMapa>();
            int salidas = 0, empujes = 0;
            Time.timeScale = 8f;
            var puntos = new List<Vector3>();
            for (float x = -38; x <= 38; x += 6f) puntos.Add(new Vector3(x, 0.1f, -34.4f));
            for (float z = 26; z >= -26; z -= 6f) puntos.Add(new Vector3(-36, 0.1f, z));
            puntos.AddRange(new[] { new Vector3(31.5f, 0.1f, -24), new Vector3(31.5f, 0.1f, -9.2f), new Vector3(10.8f, 0.1f, -45), new Vector3(10.8f, 0.1f, -49.2f), new Vector3(-6, 0.1f, -49.2f), new Vector3(-17, 0.1f, -49.2f), new Vector3(-10.5f, 0.1f, -45.5f), new Vector3(-16, 0.1f, -43) });
            foreach (var p in puntos)
                for (int k = 0; k < 8; k++)
                {
                    Maestra.Teleportar(p, p + Vector3.forward);
                    yield return null;
                    var dir = Quaternion.Euler(0, k * 45f, 0) * Vector3.forward;
                    yield return Andar(p + dir * 14f, 6f);
                    empujes++;
                    var q = Maestra.transform.position;
                    if (LimiteMapa.Adentro(limite.mapa, q) && q.y > -0.4f && q.y < 0.9f) continue;
                    salidas++;
                    Log($"SE SALIÓ desde {p:F0} hacia {k * 45}°: quedó en {q:F1}");
                }
            Time.timeScale = 1f;
            Log($"borde: {empujes} empujes · {salidas} salidas · regresos {limite.Regresos}");
        }
    }
}
