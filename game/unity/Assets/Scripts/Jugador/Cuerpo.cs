using UnityEngine;

namespace Nbp
{
    /// <summary>
    /// Lo que hace el cuerpo de la maestra: pedos y dejar lo amarillo o lo café donde ella decida (nunca donde haya niños). Después queda
    /// sucia hasta que se limpie con una toalla o se enjuague en la regadera. Con el traje de baño puesto, o en la mano, lo que se ensucia es el traje.
    /// </summary>
    public class Cuerpo : MonoBehaviour
    {
        public static Cuerpo I { get; private set; }

        [Tooltip("Materiales del papel: comparten los colores")]
        public MaterialesPapel materiales;

        AudioSource sonido;
        float proximoPedo, proximaVez;
        int ultimo = -1;
        public int Pedos { get; private set; }
        static Higiene H => VidaMaestra.I.Higiene;
        /// Después de hacer lo suyo, y hasta que se limpie.
        public bool Sucia => VidaMaestra.I != null && H.Sucia;
        public string Colores => DatosPrenda.Colorear(H.pipi, H.popo);
        /// Cuántas veces la cacharon con la puerta abierta.
        public int Cachada { get; private set; }

        void Awake()
        {
            I = this;
            sonido = gameObject.AddComponent<AudioSource>();
            sonido.spatialBlend = 0.2f;
            sonido.playOnAwake = false;
        }

        static string Sala => GestorZonas.I?.SalaActual?.id;

        public void Pedo()
        {
            if (Time.time < proximoPedo) return;
            proximoPedo = Time.time + 1.6f;
            int cual = Random.Range(0, Sonidos.Pedos);
            if (cual == ultimo) cual = (cual + 1) % Sonidos.Pedos;
            ultimo = cual;
            Pedos++;
            sonido.pitch = Random.Range(0.94f, 1.07f);
            sonido.PlayOneShot(Sonidos.Pedo(cual), 0.9f);
            Debug.Log($"[NBP] pedo {Pedos} (tipo {cual})");
            // lo oye quien esté cerca de verdad; si el lugar está ocupado, se nota
            bool alguien = false;
            // de los niños, solo los dos más cercanos: si no, hablarían todos a la vez
            int ninos = 0;
            foreach (var p in System.Linq.Enumerable.OrderBy(FindObjectsByType<Personaje>(), p => Vector3.Distance(p.transform.position, transform.position)))
                if (p is not Nino || ninos++ < 2) alguien |= p.OlerPedo(transform.position);
            Manual.Oir(transform.position);
            if (alguien) return;
            var g = Ocupacion.Ahora(Sala);
            if (Ocupacion.HayNinos(g)) Hud.I?.Aviso("Se oyen risitas…", 2f);
            else if (g == Gente.SoloMaestros) Hud.I?.Aviso("Alguien volteó a verte…", 2f);
        }

        /// Se le salió solo, por algo que comió.
        public void SeLeSale()
        {
            if (Time.time < proximoPedo) return;
            Hud.I?.Aviso("Ups… se te salió. Algo te inflamó.", 2f);
            bool testigos = Personaje.HayAlguienCon(transform.position);
            Pedo();
            Manual.DarRisa(testigos ? "Se te salió uno. Todos voltearon… a ver a otra persona. Te tapaste la boca para que no se te notara la risa." : "Se te salió uno. Miraste a los dos lados: nadie. Y te dio un ataque de risa.");
        }

        /// Deja lo suyo en el piso, frente a ella. No se muestra: mientras, ella voltea a ver que no venga nadie (Disimulo).
        public void Dejar(EstadoPapel que)
        {
            if (Time.time < proximaVez || Disimulo.I.Activo) return;
            var porQue = PorQueAquiNo();
            if (porQue != null) { Hud.I?.Aviso(porQue + " Espera a otro momento."); return; }
            if (Sentarse.I.Sentada) { Hud.I?.Aviso("Primero levántate."); return; }
            if (VidaMaestra.I.Digestion.Catastrofe) { proximaVez = Time.time + 8f; Reventar(); return; }
            var enMano = Manos.I.PrendaEnMano;
            if (enMano != null && enMano.Datos.tipo != TipoPrenda.Toalla && !enMano.Datos.Tiene(que)) { proximaVez = Time.time + 2f; enMano.Ensuciar(que); return; }
            if (!VidaMaestra.Puede(que)) return;
            if (Vestuario.ConTraje)
            {
                proximaVez = Time.time + 4f;
                Disimulo.I.Hacer(De(que), () => { VidaMaestra.Gastar(que, Gasto.Prenda); EnElTraje(que); });
                return;
            }
            if (!Piso(out var donde)) { Hud.I?.Aviso("Aquí no se puede."); return; }
            proximaVez = Time.time + 4f;
            Disimulo.I.Hacer(De(que), () => Aparece(que, donde, VidaMaestra.Gastar(que, Gasto.Piso)));
        }

        /// Donde hay niños nunca, ni en el agua donde nadan. null = aquí sí se puede.
        public string PorQueAquiNo() =>
            Ocupacion.HayNinosAqui ? "Aquí hay niños." :
            Nado.I != null && (Nado.I.EnAgua || Nado.I.Clavandose) ? "En la alberca no: ahí nadan los niños." : null;

        /// El piso frente a ella.
        bool Piso(out Vector3 donde)
        {
            var desde = transform.position + transform.forward * 0.55f + Vector3.up * 1.1f;
            if (Physics.Linecast(transform.position + Vector3.up * 1.1f, desde, ~0, QueryTriggerInteraction.Ignore)) desde = transform.position + Vector3.up * 1.1f;
            bool hay = Mancha.Superficie(new Ray(desde, Vector3.down), 2.5f, out var hit) && hit.normal.y >= 0.7f;
            donde = hay ? hit.point : transform.position;
            return hay;
        }

        /// No llegó al baño. Igual que lo demás, no se ve: solo queda la evidencia.
        public void Accidente()
        {
            Sentarse.I.Levantarse();
            if (VidaMaestra.I.Digestion.Catastrofe) { Reventar(); return; }
            bool conTraje = Vestuario.ConTraje;
            Piso(out var donde);                                       // si no hay piso enfrente, donde está parada
            Disimulo.I.Hacer(Escena.Diarrea, () =>
            {
                Diarrea.I.Terminar(enLaTaza: false);
                ManosSucias.Ensuciar(EstadoPapel.Popo, 0.15f);
                if (conTraje) EnElTraje(EstadoPapel.Popo);
                Aparece(EstadoPapel.Popo, donde, 1f, enorme: true);
                Manual.DarRisa("No llegaste. Fue lo más asqueroso que te ha pasado en la vida… y aun así no puedes dejar de reírte.");
            });
        }

        /// Con las tres barras hasta el tope: sale todo junto y salpica lo que haya cerca. Tampoco se ve; se oye, y queda la evidencia.
        void Reventar()
        {
            Piso(out var donde);
            var pies = transform.position;
            bool conTraje = Vestuario.ConTraje;
            Disimulo.I.Hacer(Escena.Catastrofe, () =>
            {
                if (Diarrea.Activa) Diarrea.I.Terminar(enLaTaza: false);
                VidaMaestra.I.Digestion.Vaciar();
                foreach (var que in new[] { EstadoPapel.Pipi, EstadoPapel.Popo })
                {
                    Ensuciarse(que);
                    ManosSucias.Ensuciar(que, 0.2f);
                    if (conTraje) Vestuario.Traje.Manchar(que);
                }
                int superficies = Salpicado.Reventar(pies, materiales, Random.Range(1, 1 << 20));
                Aparece(EstadoPapel.Popo, donde, 1f, enorme: true);
                Debug.Log($"[NBP] catástrofe: {superficies} superficies salpicadas");
                Hud.I?.Aviso("¡Catástrofe! Quedó por todos lados…", 4.5f);
            });
        }

        /// En la taza, como se debe: no deja evidencia si después jala la palanca. alTerminar(enorme).
        public void UsarTaza(Vector3 taza, System.Action<bool> alTerminar)
        {
            var porQue = PorQueAquiNo();
            if (porQue != null) { Hud.I?.Aviso(porQue + " Ve a otro baño."); return; }
            bool todo = VidaMaestra.I.Digestion.Catastrofe, suelta = Diarrea.Activa || todo, popo = VidaMaestra.I.Digestion.Alcanza(EstadoPapel.Popo), pipi = VidaMaestra.I.Digestion.Alcanza(EstadoPapel.Pipi);
            StartCoroutine(PorSiAlguienPasa(taza));
            Disimulo.I.Hacer(todo ? Escena.Catastrofe : suelta ? Escena.Diarrea : popo ? Escena.Cafe : Escena.Amarillo, () =>
            {
                if (Diarrea.Activa) Diarrea.I.Terminar(enLaTaza: true);
                else foreach (var que in new[] { EstadoPapel.Pipi, EstadoPapel.Popo }) VidaMaestra.Gastar(que, Gasto.Taza);
                if (todo) VidaMaestra.I.Digestion.Vaciar();
                if (pipi || todo) H.Ensuciar(EstadoPapel.Pipi, MemoriaPapel.Ahora);
                if (popo || suelta) H.Ensuciar(EstadoPapel.Popo, MemoriaPapel.Ahora);
                alTerminar(suelta);
                if (suelta) Manual.DarRisa("Llegaste de milagro. Los ruidos se oyeron hasta el patio, y afuera le echaron la culpa a la tubería. Te dio un ataque de risa.");
            });
        }

        /// Las puertas que tapan esa taza: la del cubículo (si no tiene, está abierta) y la del baño. La bisagra de cada cubículo queda al poniente
        /// de su taza (a menos de 1.15 m, también en el accesible), así que la de junto nunca se confunde con la suya.
        static (bool cubiculo, bool entrada) Puertas(Vector3 taza)
        {
            Puerta cub = null, baño = null;
            var sala = GestorZonas.I.SalaEn(taza);
            bool publico = sala != null && sala.zona == "banos";
            float dc = 1.15f, db = 6f;
            foreach (var p in FindObjectsByType<Puerta>())
            {
                var c = p.TryGetComponent<Renderer>(out var r) && !p.Abierta ? r.bounds.center : p.transform.position;
                float d = Vector2.Distance(new Vector2(c.x, c.z), new Vector2(taza.x, taza.z));
                if (p.name.StartsWith("puerta_cubiculo"))
                {
                    var bisagra = p.transform.position;
                    float dx = taza.x - bisagra.x;
                    if (dx > 0f && dx < dc && Mathf.Abs(taza.z - bisagra.z) < 1.8f) { dc = dx; cub = p; }
                }
                else if (publico) { if (p.name == "puerta_" + sala.id) baño = p; }
                else if (p.name.StartsWith("puerta_ban") && d < db) { db = d; baño = p; }
            }
            bool entrada = baño == null || baño.Abierta;
            return publico ? (cub == null || cub.Abierta, entrada) : (entrada, entrada);
        }

        /// Con la puerta abierta, a media escena se puede asomar una compañera (nunca un niño: con niños no se puede usar). La primera vez la
        /// regañan; la segunda del día hay queja. Con la puerta cerrada, si acaso tocan.
        System.Collections.IEnumerator PorSiAlguienPasa(Vector3 taza)
        {
            var (cubiculo, entrada) = Puertas(taza);
            var reloj = CicloDiaNoche.I.Reloj;
            float riesgo = Indiscrecion.Riesgo(cubiculo, entrada, reloj.Hora, reloj.FinDeSemana) * GestorTravesuras.I.sensibilidad, dado = Random.value;
            Debug.Log($"[NBP] baño: cubículo {(cubiculo ? "abierto" : "cerrado")}, entrada {(entrada ? "abierta" : "cerrada")} · riesgo {riesgo:F2}");
            yield return new WaitForSeconds(1.5f);
            if (dado >= riesgo)
            {
                if (cubiculo || Random.value >= Indiscrecion.Tocan(reloj.Hora, reloj.FinDeSemana) * GestorTravesuras.I.sensibilidad) yield break;
                AudioSource.PlayClipAtPoint(Sonidos.Toquidos(), taza + Vector3.up, 0.8f);
                Hud.I?.Aviso("Toc, toc, toc… «¡Ocupado!»", 2.4f);
                yield break;
            }
            Cachada++;
            Personaje quien = null;
            foreach (var p in FindObjectsByType<Personaje>())
                if (p.PuedeNotar && Vector3.Distance(p.transform.position, taza) < 9f && GestorZonas.I.ZonaEn(p.transform.position) == GestorZonas.I.ZonaEn(taza)) quien = p;      // del otro lado del muro no cuenta
            if (quien != null) quien.CacharEnLaTaza(taza);
            else Hud.I?.Subtitulo("Una compañera", compañera[Random.Range(0, compañera.Length)], 3.6f);
            bool queja = VidaMaestra.I.Expediente.Vista();
            Debug.Log($"[NBP] baño: la cacharon con la puerta abierta ({(quien != null ? quien.name : "una compañera")}) · queja {queja}");
            if (queja) Quejas.Levantar(Motivo.Puerta, "el baño", "");
        }

        static readonly string[] compañera = { "¡Ay, cochina! ¡Cierre la puerta!", "¡Maestra! ¡Para eso hay puerta!", "¡No vi nada! ¡No vi nada! ¡Guácala!", "¿Qué, en su casa no hay puertas?", "¡Qué cochina, maestra! Ya no voy a poder comer." };

        /// Con papel de baño, junto a la taza.
        public void LimpiarseConPapel(System.Action<EstadoPapel> alTerminar)
        {
            var porQue = PorQueAquiNo();
            if (porQue != null) { Hud.I?.Aviso(porQue + " Espera a otro momento."); return; }
            if (!Sucia) return;
            var color = H.popo ? EstadoPapel.Popo : EstadoPapel.Pipi;
            Disimulo.I.Hacer(Escena.Limpieza, () =>
            {
                H.Limpiar();
                Debug.Log("[NBP] higiene: se limpió con papel");
                Hud.I?.Aviso("Quedaste limpia. Ahora, a lavarse las manos.", 2.2f);
                ManosSucias.Ensuciar(color, 0.05f);
                alTerminar?.Invoke(color);
            });
        }


        /// Se quita la toalla sanitaria (fuera de cuadro) y le queda en la mano: al bote, al piso o a embarrar.
        public void QuitarseToalla()
        {
            if (Disimulo.I.Activo || Nado.I.EnAgua || Nado.I.Clavandose) return;
            if (Manos.I.Cargando != null) { Hud.I?.Aviso("Primero suelta lo que traes en la mano."); return; }
            if (Vestuario.ConTraje) { Hud.I?.Aviso("Con el traje de baño no traes."); return; }
            if (Ocupacion.HayNinosAqui) { Hud.I?.Aviso("Aquí hay niños. Espera a que no haya nadie."); return; }
            float ahora = MemoriaPapel.Ahora;
            if (!H.EnPeriodo(ahora)) { Hud.I?.Aviso("No estás en tus días: no hace falta."); return; }
            if (!ToallaSanitaria.YaToca(H.HorasPuesta(ahora)) && !(H.dePapel && H.bolso > 0)) { Hud.I?.Aviso("Te acabas de cambiar. Espera unas horas."); return; }
            Disimulo.I.Hacer(Escena.Toalla, () =>
            {
                bool repuesto = H.Cambiarse(MemoriaPapel.Ahora);
                string zona = GestorZonas.I.ZonaEn(transform.position);
                var p = PedazoPapel.Crear(new RegistroPapel { origen = zona, zona = zona, largo = ToallaSanitaria.ComoPapel, semilla = Random.Range(1, 1 << 20), estado = EstadoPapel.Rojo, toalla = true, cuando = MemoriaPapel.Ahora }, materiales, Manos.I.PuntoCarga);
                Manos.I.Tomar(p.Agarrable);
                ManosSucias.Ensuciar(EstadoPapel.Rojo, 0.15f);
                Hud.I?.Aviso(repuesto ? $"Te cambiaste. Te queda {Olor.Cuantas(H.bolso)} de repuesto. La usada, al bote." : "No traías repuesto: te pusiste papel. Aguanta unas 4 horas.", 4f);
                Debug.Log($"[NBP] toalla sanitaria en la mano · repuesto {repuesto} · quedan {H.bolso}");
            });
        }

        public static Escena De(EstadoPapel que) => que == EstadoPapel.Popo ? Escena.Cafe : Escena.Amarillo;

        void EnElTraje(EstadoPapel que)
        {
            Vestuario.Traje.Manchar(que);
            Ensuciarse(que);
            Debug.Log($"[NBP] maldad: ensució el traje que trae puesto ({Vestuario.Traje.Colores})");
            Hud.I?.Aviso("Ensuciaste el traje. Quítatelo en el vestidor de maestras y déjalo donde quieras…", 4.5f);
        }

        void Ensuciarse(EstadoPapel que)
        {
            H.Ensuciar(que, MemoriaPapel.Ahora);
            ManosSucias.Ensuciar(que, 0.12f);
        }

        /// Con la toalla: ella queda limpia y la toalla se lleva los colores. No se muestra.
        public void LimpiarseCon(Prenda toalla)
        {
            if (!Sucia) return;
            Disimulo.I.Hacer(Escena.Limpieza, () =>
            {
                if (H.pipi) toalla.Manchar(EstadoPapel.Pipi);
                if (H.popo) toalla.Manchar(EstadoPapel.Popo);
                H.Limpiar();
                Hud.I?.Aviso("Quedaste limpia. La toalla… ya no.");
            });
        }

        /// En la regadera.
        public void Enjuagar()
        {
            ManosSucias.I?.Lavar();
            if (!Sucia) return;
            H.Limpiar();
            Hud.I?.Aviso("Te enjuagaste: ya quedaste limpia.");
        }

        void Aparece(EstadoPapel que, Vector3 donde, float cuanto, bool enorme = false)
        {
            Ensuciarse(que);
            var n = Necesidad.Crear(que, materiales, donde, cuanto, enorme);
            var sala = GestorZonas.I.SalaEn(donde);
            Debug.Log($"[NBP] maldad: dejó lo {(que == EstadoPapel.Popo ? "café" : "amarillo")} en {sala?.nombre ?? "el patio"} · {Ocupacion.Ahora(sala?.id)}");
            Hud.I?.Aviso(enorme ? "No llegaste… Límpialo antes de que alguien lo encuentre." : "Maldad hecha. Ojalá nadie lo encuentre antes que la intendenta…");
            GestorTravesuras.I?.Reportar(new EventoTravesura
            {
                tipo = TipoTravesura.Necesidad, nombre = "una cochinada en el piso", posicion = n.Punto, ruido = 0.05f, visibilidad = 0.95f, sucio = true,
            });
        }
    }
}
