using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

namespace Nbp
{
    /// <summary>
    /// La vida de la maestra: junta su digestión y su expediente (dinero, rango y medallas) con el reloj del juego, le avisa lo que va pasando
    /// y lo guarda todo en el teléfono. Mientras no haya servidor, hay una sola cuenta.
    /// </summary>
    public class VidaMaestra : MonoBehaviour
    {
        public static VidaMaestra I { get; private set; }

        [Serializable]
        class Guardado { public int version = 1, dia = 1; public float hora; public Digestion digestion = new(); public Higiene higiene = new(); public Mandado mandado = new(); public Expediente expediente = new(); public Tinacos tinacos = new(); public Caldera caldera = new(); public Niveles niveles = new(); public Grabadora cinta = new(); public List<string> cortados = new() { Energia.Bomba }; public int llave; }

        public Digestion Digestion { get; private set; } = new();
        public Expediente Expediente { get; private set; } = new();
        public Higiene Higiene { get; private set; } = new();
        public Mandado Mandado { get; private set; } = new();

        readonly System.Random azar = new(Environment.TickCount + 53);
        float antes, proximoGuardado;
        bool hambre;
        Rango rango;
        AudioSource sonido;

        /// Las pruebas automáticas usan su propio archivo: nunca tocan el avance de quien juega.
        static string Archivo => Path.Combine(Application.persistentDataPath, PruebaAutomatica.EnPrueba ? "maestra-prueba.json" : $"maestra-{Cuenta.Quien}.json");

        void Awake()
        {
            I = this;
            sonido = gameObject.AddComponent<AudioSource>();
            sonido.playOnAwake = false;
        }

        void Start()
        {
            antes = MemoriaPapel.Ahora;
            if (Cuenta.Elegida) Entrar(); else Hud.I.EscogerMaestra();
        }

        bool dentro;

        /// Ya se sabe quién juega: su avance, su cuerpo en el espejo y su mano.
        public void Entrar()
        {
            string viejo = Path.Combine(Application.persistentDataPath, "maestra.json");       // de cuando solo había una
            if (!PruebaAutomatica.EnPrueba && File.Exists(viejo) && !File.Exists(Archivo)) File.Move(viejo, Archivo);
            CuerpoMaestra.Elegir(Cuenta.Quien);
            ManoMaestra.I?.Tono(Cuenta.Piel);
            ManoMaestra.I?.ConManga(!Vestuario.ConTraje);
            Debug.Log($"[NBP] cuenta: {Cuenta.Quien} · grupo {Cuenta.Grupo}");
            if (PruebaAutomatica.EnPrueba && !PruebaAutomatica.Sigue)
            {
                if (File.Exists(Archivo)) File.Delete(Archivo);
                Digestion.amarillo = Digestion.cafe = Digestion.Lleno;      // los escenarios de travesuras necesitan con qué
                if (!PruebaAutomatica.DesdeCero) { Expediente.malicia = Manual.Cochina; Expediente.paginas = new List<int> { 1, 2, 3, 4 }; }
            }
            else if (!Cargar()) Energia.CerrarEdificios();          // el primer día empieza temprano: la intendenta todavía no prende
            if (Expediente.semilla == 0) Expediente.semilla = azar.Next(1, 1 << 20);
            rango = Expediente.Rango;
            antes = MemoriaPapel.Ahora;
            dentro = true;
        }

        void Update()
        {
            float ahora = MemoriaPapel.Ahora, desde = antes;
            antes = ahora;
            if (!dentro) return;
            if (ahora > desde) Pasar(desde, ahora);
            Anuncios();
            var control = ControladorPrimeraPersona.I;
            if (control != null) control.Ritmo = (Digestion.ConHambre ? 0.8f : 1f) * (Diarrea.I != null ? Diarrea.I.Ritmo : 1f);
            if (Time.unscaledTime < proximoGuardado) return;
            Guardar();
        }

        void Pasar(float desde, float ahora)
        {
            Digestion.Avanzar(ahora - desde, azar.NextDouble);
            if (Digestion.Inflar(ahora - desde) && !Disimulo.I.Activo && !Diarrea.Activa) Cuerpo.I.SeLeSale();
            if (Digestion.ConHambre != hambre)
            {
                hambre = Digestion.ConHambre;
                if (hambre) sonido.PlayOneShot(Sonidos.Tripas(0), 0.5f);
            }
            if (!Manual.Sabe) Manual.CuidarseSola(Higiene, ahora);
            Expediente.Trabajar(Turno.HorasEntre(desde, ahora));
            if (Turno.TerminoEntre(desde, ahora))
            {
                bool sinQuejas = Expediente.quejasHoy == 0, trabajo = Expediente.horasHoy >= Turno.HorasParaCobrar;
                int faltas = Expediente.faltasHoy;
                int pago = Expediente.CerrarDia();
                if (pago > 0) { Cobrar(faltas > 0 ? $"Día trabajado: +${pago}. Te descontaron la mitad por no estar con tu grupo." : $"Día trabajado: +${pago}{(sinQuejas ? " y sin quejas" : "")}."); Debug.Log($"[NBP] vida: cobró ${pago} · tiene ${Expediente.dinero} · {Expediente.puntos} puntos · racha {Expediente.racha}"); }
                else if (trabajo) { Anunciar("Hoy no te pagaron: la directora no te encontró dos veces."); Debug.Log($"[NBP] vida: sin pago por {faltas} faltas"); }
            }
            EntregarGrupo();
        }

        void EntregarGrupo()
        {
            var r = CicloDiaNoche.I.Reloj;
            if (Expediente.entregoHoy || !Turno.TocaEntregar(r.Hora, r.FinDeSemana) || !Grupos.I.PuedeEntregar) return;
            Grupos.I.Entregar();
            int pago = Expediente.Entregar();
            Cobrar($"Entregaste a tu grupo a tiempo: +${pago}.");
            Debug.Log($"[NBP] vida: entregó al grupo · tiene ${Expediente.dinero}");
        }

        void Cobrar(string texto)
        {
            Anunciar(texto);
            sonido.PlayOneShot(Sonidos.Caja(), 0.5f);
        }

        // ------------------------------------------------------------ novedades, a la campanita

        public void Avisar(string texto) => Anunciar(texto);
        static void Anunciar(string texto) => Campanita.I?.Notas.Novedad(texto, Notificaciones.IconoDe(texto));

        void Anuncios()
        {
            while (Expediente.HayNueva(out var m)) { Anunciar($"¡Medalla! {m.nombre}: {Minuscula(m.como)}."); Debug.Log($"[NBP] vida: medalla {m.id}"); }
            if (Expediente.Rango != rango)
            {
                bool sube = Expediente.Rango > rango;
                rango = Expediente.Rango;
                Anunciar(sube ? $"¡Ahora eres maestra {rango}! Ganas ${Rangos.Sueldo(rango)} por día." : $"Bajaste a maestra {rango} por las quejas.");
                Debug.Log($"[NBP] vida: rango {rango}");
            }
        }

        static string Minuscula(string s) => char.ToLower(s[0]) + s.Substring(1);

        // ------------------------------------------------------------ lo que le avisan los demás

        /// ¿Trae con qué? Si no, se lo dice.
        public static bool Puede(EstadoPapel que)
        {
            if (I == null || I.Digestion.Alcanza(que)) return true;
            Hud.I?.Aviso(que == EstadoPapel.Popo ? "No traes nada. Come algo y espera unas tres horas." : "No tienes ganas. Toma algo y espera una hora.");
            return false;
        }

        /// Gasta la barra. Devuelve qué tanto salió, de 0 a 1.
        public static float Gastar(EstadoPapel que, Gasto en)
        {
            if (I == null) return 0.5f;
            float salio = I.Digestion.Gastar(que, en);
            Debug.Log($"[NBP] vida: gastó {salio:F0} de {(que == EstadoPapel.Popo ? "café" : "amarillo")} ({en}) · quedan {I.Digestion.De(que):F0}");
            return Digestion.Tamaño(salio, en);
        }

        public void Queja()
        {
            int multa = Expediente.Queja();
            Anunciar(multa > 0 ? $"Te descontaron ${multa} por la queja." : "Otra queja en tu expediente.");
            Debug.Log($"[NBP] vida: queja · −${multa} · tiene ${Expediente.dinero} · {Expediente.puntos} puntos");
        }

        /// Limpió algo por su mano.
        public void Limpio()
        {
            int pago = Expediente.Limpiar();
            if (pago > 0) Cobrar($"Por limpiar: +${pago}.");
        }

        /// Sacó a un niño cansado con el salvavidas.
        public void Rescato(string quien)
        {
            int pago = Expediente.Rescatar();
            Cobrar($"¡Sacaste a {quien} con el salvavidas! +${pago}.");
            Debug.Log($"[NBP] vida: rescató a {quien} · tiene ${Expediente.dinero}");
        }

        /// La intendenta recogió algo que nadie descubrió.
        public void Impune(bool enorme) => Expediente.Impune(enorme);

        public bool Comprar(Platillo p) => Pagar(p.id, p.precio);

        public bool Comprar(Articulo a)
        {
            if (!Pagar(a.id, a.precio)) return false;
            Surtido.Dar(a, Higiene, Mandado);
            Hud.I?.Aviso(a == Surtido.Toallas ? $"Al bolso: ya traes {Higiene.bolso} de repuesto." : a == Surtido.Papel ? "A la bolsa. Ponlo donde se haya acabado el papel." : "A la bolsa. Úsalo al lavarte las manos.", 3f);
            Guardar();
            return true;
        }

        bool Pagar(string que, int precio)
        {
            if (!Expediente.Pagar(precio)) { Hud.I?.Aviso($"No te alcanza: cuesta ${precio} y traes ${Expediente.dinero}."); return false; }
            sonido.PlayOneShot(Sonidos.Caja(), 0.5f);
            Debug.Log($"[NBP] vida: compró {que} por ${precio} · tiene ${Expediente.dinero}");
            Guardar();
            return true;
        }

        public void Comer(Platillo p)
        {
            Digestion.Comer(p);
            Debug.Log($"[NBP] vida: comió {p.id} · comida {Digestion.comida:F0} · riesgo {Digestion.riesgo:F0}");
            Hud.I?.Aviso(p.bebida ? "¡Qué fresco! En una hora se nota." : "¡Provecho! Eso baja en unas tres horas.");
            Guardar();
        }

        // ------------------------------------------------------------ guardar

        public void Guardar()
        {
            if (!dentro) return;
            proximoGuardado = Time.unscaledTime + 15f;
            var r = CicloDiaNoche.I != null ? CicloDiaNoche.I.Reloj : null;
            if (r == null) return;
            try
            {
                // primero a un archivo aparte: si la app se cierra a la mitad, el bueno sigue entero
                string nuevo = Archivo + ".nuevo";
                File.WriteAllText(nuevo, JsonUtility.ToJson(new Guardado { dia = r.Dia, hora = r.Hora, digestion = Digestion, higiene = Higiene, mandado = Mandado, expediente = Expediente, tinacos = CuartoDeMaquinas.I.Tinacos, caldera = CuartoDeMaquinas.I.Caldera, niveles = CuartoDeMaquinas.I.Niveles, cinta = SistemaCamaras.I.Cinta, cortados = Energia.Cortados, llave = PuertaCaseta.LlaveDelDia }));
                if (File.Exists(Archivo)) File.Delete(Archivo);
                File.Move(nuevo, Archivo);
            }
            catch (IOException e) { Debug.LogWarning($"[NBP] vida: no se pudo guardar: {e.Message}"); }
        }

        bool Cargar()
        {
            string de = File.Exists(Archivo) ? Archivo : Archivo + ".nuevo";
            if (!File.Exists(de)) return false;
            Guardado g;
            try { g = JsonUtility.FromJson<Guardado>(File.ReadAllText(de)); }
            catch (Exception e) when (e is IOException or ArgumentException) { Debug.LogWarning($"[NBP] vida: no se pudo leer lo guardado: {e.Message}"); return false; }
            if (g == null) return false;
            Digestion = g.digestion;
            Expediente = g.expediente;
            Higiene = g.higiene;
            Mandado = g.mandado;
            CuartoDeMaquinas.I.Restaurar(g.tinacos, g.caldera, g.niveles);
            SistemaCamaras.I.Restaurar(g.cinta);
            Energia.Restaurar(g.cortados);
            PuertaCaseta.LlaveDelDia = g.llave;
            // sigue el mismo día; si se quedó de noche, empieza la mañana siguiente
            var reloj = CicloDiaNoche.I.Reloj;
            var periodo = HorarioEscolar.En(g.hora);
            float inicio = CicloDiaNoche.I.horaInicial;
            reloj.Dia = g.dia + (periodo == Periodo.Noche && g.hora > 12f ? 1 : 0);
            CicloDiaNoche.I.PonerHora(periodo == Periodo.Noche ? inicio : g.hora);
            if (periodo == Periodo.Noche) Higiene.EnSuCasa(reloj.Dia * 24f + inicio);
            else if (Higiene.puesta < 0f) Higiene.puesta = reloj.Dia * 24f + g.hora;      // de una versión anterior: recién cambiada
            Debug.Log($"[NBP] vida: sigue el {reloj.NombreDia} {reloj.Texto} (día {reloj.Dia}) · ${Expediente.dinero} · {Expediente.Rango} · amarillo {Digestion.amarillo:F0} · café {Digestion.cafe:F0} · riesgo {Digestion.riesgo:F0}");
            return true;
        }

        /// Se va a su casa: cena, duerme y llega temprano al otro día.
        public void Dormir()
        {
            var r = CicloDiaNoche.I.Reloj;
            if (r.Hora > 12f) r.Dia++;
            CicloDiaNoche.I.PonerHora(7.6f);
            antes = MemoriaPapel.Ahora;
            Higiene.EnSuCasa(antes);
            Digestion.comida = Mathf.Max(Digestion.comida, 60f);
            Digestion.amarillo = Digestion.cafe = 20f;
            ManosSucias.I?.Lavar();
            foreach (var c in Energia.PorPrender) Energia.Poner(c, true);
            Guardar();
            Debug.Log($"[NBP] vida: durmió en su casa · {r.NombreDia} {r.Texto}");
            Hud.I?.Aviso($"Dormiste en tu casa. Es {r.NombreDia.ToLower()} y la reja ya está abierta.", 4f);
        }

        void OnApplicationPause(bool pausa) { if (pausa) Guardar(); }
        void OnApplicationQuit() => Guardar();
    }
}
