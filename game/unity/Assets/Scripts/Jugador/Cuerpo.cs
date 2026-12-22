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
        bool amarilla, cafe;
        public bool Sucia => amarilla || cafe;
        public string Colores => DatosPrenda.Colorear(amarilla, cafe);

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
            foreach (var p in FindObjectsByType<Personaje>()) alguien |= p.OlerPedo(transform.position);
            if (alguien) return;
            var g = Ocupacion.Ahora(Sala);
            if (Ocupacion.HayNinos(g)) Hud.I?.Aviso("Se oyen risitas…", 2f);
            else if (g == Gente.SoloMaestros) Hud.I?.Aviso("Alguien volteó a verte…", 2f);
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
            Ocupacion.HayNinos(Ocupacion.Ahora(Sala)) ? "Aquí hay niños." :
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
        public void UsarTaza(System.Action<bool> alTerminar)
        {
            var porQue = PorQueAquiNo();
            if (porQue != null) { Hud.I?.Aviso(porQue + " Ve a otro baño."); return; }
            bool todo = VidaMaestra.I.Digestion.Catastrofe, suelta = Diarrea.Activa || todo, popo = VidaMaestra.I.Digestion.Alcanza(EstadoPapel.Popo);
            Disimulo.I.Hacer(todo ? Escena.Catastrofe : suelta ? Escena.Diarrea : popo ? Escena.Cafe : Escena.Amarillo, () =>
            {
                if (Diarrea.Activa) Diarrea.I.Terminar(enLaTaza: true);
                else foreach (var que in new[] { EstadoPapel.Pipi, EstadoPapel.Popo }) VidaMaestra.Gastar(que, Gasto.Taza);
                if (todo) VidaMaestra.I.Digestion.Vaciar();
                alTerminar(suelta);
            });
        }

        float ultimaToalla = -99f;

        /// Se quita la toalla sanitaria (fuera de cuadro) y le queda en la mano: al bote, al piso o a embarrar.
        public void QuitarseToalla()
        {
            if (Disimulo.I.Activo || Nado.I.EnAgua || Nado.I.Clavandose) return;
            if (Manos.I.Cargando != null) { Hud.I?.Aviso("Primero suelta lo que traes en la mano."); return; }
            if (Vestuario.ConTraje) { Hud.I?.Aviso("Con el traje de baño no traes."); return; }
            if (Ocupacion.HayNinos(Ocupacion.Ahora(Sala))) { Hud.I?.Aviso("Aquí hay niños. Espera a que no haya nadie."); return; }
            if (!ToallaSanitaria.YaToca(MemoriaPapel.Ahora, ultimaToalla)) { Hud.I?.Aviso("Te acabas de cambiar. Espera unas horas."); return; }
            Disimulo.I.Hacer(Escena.Toalla, () =>
            {
                ultimaToalla = MemoriaPapel.Ahora;
                string zona = GestorZonas.I.ZonaEn(transform.position);
                var p = PedazoPapel.Crear(new RegistroPapel { origen = zona, zona = zona, largo = ToallaSanitaria.ComoPapel, semilla = Random.Range(1, 1 << 20), estado = EstadoPapel.Rojo, toalla = true, cuando = MemoriaPapel.Ahora }, materiales, Manos.I.PuntoCarga);
                Manos.I.Tomar(p.Agarrable);
                ManosSucias.Ensuciar(EstadoPapel.Rojo, 0.15f);
                Debug.Log("[NBP] toalla sanitaria en la mano");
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
            if (que == EstadoPapel.Popo) cafe = true; else amarilla = true;
            ManosSucias.Ensuciar(que, 0.12f);
        }

        /// Con la toalla: ella queda limpia y la toalla se lleva los colores. No se muestra.
        public void LimpiarseCon(Prenda toalla)
        {
            if (!Sucia) return;
            Disimulo.I.Hacer(Escena.Limpieza, () =>
            {
                if (amarilla) toalla.Manchar(EstadoPapel.Pipi);
                if (cafe) toalla.Manchar(EstadoPapel.Popo);
                amarilla = cafe = false;
                Hud.I?.Aviso("Quedaste limpia. La toalla… ya no.");
            });
        }

        /// En la regadera.
        public void Enjuagar()
        {
            ManosSucias.I?.Lavar();
            if (!Sucia) return;
            amarilla = cafe = false;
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
