using UnityEngine;

namespace Nbp
{
    /// <summary>
    /// Lo que la maestra apunta con la mira (centro de la pantalla) y lo que carga.
    /// Un solo botón de acción contextual: tomar, soltar, abrir, prender, limpiar…
    /// </summary>
    public class Manos : MonoBehaviour
    {
        public static Manos I { get; private set; }

        public Camera camara;
        public float alcance = 2.8f;
        public float fuerzaLanzar = 9f;

        public Interactuable Objetivo { get; private set; }
        public Agarrable ObjetivoAgarrable { get; private set; }
        public Agarrable Cargando { get; private set; }

        Transform punto;
        readonly RaycastHit[] golpes = new RaycastHit[16];

        /// Donde queda lo que se carga.
        public Vector3 PuntoCarga => punto.position;
        /// Bote o taza a la que se apunta con papel en la mano.
        public IRecibePapel Receptor { get; private set; }
        /// Traje de baño o toalla que trae.
        public Prenda PrendaEnMano => Cargando != null ? Cargando.GetComponent<Prenda>() : null;
        /// Comida o bebida.
        public Alimento AlimentoEnMano => Cargando != null ? Cargando.GetComponent<Alimento>() : null;
        PedazoPapel PapelEnMano => Cargando != null ? Cargando.GetComponent<PedazoPapel>() : null;
        /// Lo sucio que trae y con lo que puede embarrar.
        IEmbarra ConQueEmbarrar => Cargando != null ? Cargando.GetComponent<IEmbarra>() : null;
        Vector3 puntoMira;
        RaycastHit superficie;
        bool haySuperficie;
        Mancha manchaMira;                    // la que está detrás de lo que se apunta (en el lavabo o la taza)
        Mancha embarre;                       // el camino que se está dejando
        float embarreHasta;
        const float DuraEmbarre = 2.6f;
        public bool Embarrando => embarre != null;

        void Awake()
        {
            I = this;
            punto = new GameObject("PuntoMano").transform;
            punto.SetParent(camara.transform, false);
            punto.localPosition = new Vector3(0.20f, -0.20f, 0.62f);
        }

        void Update()
        {
            Objetivo = null;
            ObjetivoAgarrable = null;
            Receptor = null;
            manchaMira = null;
            var papel = PapelEnMano;
            var sucio = ConQueEmbarrar;
            haySuperficie = sucio != null && sucio.SePuedeEmbarrar && Mancha.Superficie(camara.ViewportPointToRay(new Vector3(0.5f, 0.5f)), 1.9f, out superficie);
            if (Embarrando) { SeguirEmbarrando(sucio); return; }
            // lo más cercano en la mira, sin contar el propio cuerpo de la maestra ni lo que trae en la mano
            var rayo = camara.ViewportPointToRay(new Vector3(0.5f, 0.5f));
            int n = Physics.RaycastNonAlloc(rayo, golpes, alcance, ~0, QueryTriggerInteraction.Collide);
            RaycastHit hit = default;
            float mejor = float.MaxValue;
            for (int i = 0; i < n; i++)
            {
                if (golpes[i].transform.IsChildOf(transform) || golpes[i].distance >= mejor) continue;
                if (Cargando != null && golpes[i].transform == Cargando.transform) continue;
                hit = golpes[i];
                mejor = hit.distance;
            }
            if (hit.collider == null) return;
            puntoMira = hit.point;
            for (int i = 0; i < n && Cargando == null; i++)
                if (golpes[i].distance < mejor + 0.7f && golpes[i].collider.TryGetComponent<Mancha>(out var m)) { manchaMira = m; break; }
            if (papel != null)
            {
                Receptor = hit.collider.GetComponentInParent<IRecibePapel>();
                if (Receptor?.AccionPapel == null) Receptor = null;
                if (Receptor == null && hit.collider.GetComponentInParent<Interactuable>() is { } rincon && (rincon is Escondite or Cajon && rincon.Disponible || rincon is Travesura { CabeLoQueTrae: true })) Objetivo = rincon;
                return;
            }
            if (Cargando != null)
            {
                // con las manos ocupadas solo se empujan puertas, se usa el vestidor y se sienta una
                var paso = hit.collider.GetComponentInParent<Interactuable>();
                if (paso is Puerta or Cambiador or Asiento or Escondite or Cajon or GanchoSalvavidas && paso.Disponible || paso is Travesura { CabeLoQueTrae: true }) Objetivo = paso;
                return;
            }
            var agarrable = hit.collider.GetComponentInParent<Agarrable>();
            if (agarrable != null) { ObjetivoAgarrable = agarrable; return; }
            var usable = hit.collider.GetComponentInParent<Interactuable>();
            if (usable != null && usable.Disponible) Objetivo = usable;
        }

        /// La mano talla de lado a lado alrededor de donde se mira: al mover la vista, el camino la sigue.
        void SeguirEmbarrando(IEmbarra papel)
        {
            float t = DuraEmbarre - (embarreHasta - Time.time);
            var giro = Quaternion.Euler(3.2f * Mathf.Sin(t * 2.4f), 9f * Mathf.Sin(t * 4.2f), 0);
            var rayo = new Ray(camara.transform.position, camara.transform.rotation * giro * Vector3.forward);
            bool sigue = papel != null && Time.time < embarreHasta;
            if (sigue && Mancha.Superficie(rayo, 2.1f, out var hit))
            {
                ManoMaestra.I?.Seguir(hit.point);
                sigue = papel.Gastar(embarre.Extender(hit));
            }
            if (sigue) return;
            var m = embarre;
            embarre = null;
            if (papel != null) papel.TerminarEmbarre(m); else m.Terminar();
        }

        void FixedUpdate()
        {
            if (Cargando == null) return;
            var rb = Cargando.Cuerpo;
            if (rb.isKinematic) return;
            // mientras la mano hace un gesto con el papel, el papel va con ella
            var mano = ManoMaestra.I;
            bool conLaMano = mano != null && (mano.Actual == Gesto.Comer || (Cargando.GetComponent<IEmbarra>() != null && mano.Actual is Gesto.Embarrar or Gesto.Ensuciar));
            bool abajo = mano != null && Disimulo.I != null && Disimulo.I.ManoAbajo;
            var donde = conLaMano || abajo ? mano.Palma : punto.position;
            var d = donde - rb.position;
            // junto al cuerpo no choca con ella ni con la taza; vuelve a chocar cuando ya subió
            if (abajo) rb.detectCollisions = false; else if (!rb.detectCollisions && d.magnitude < 0.15f) rb.detectCollisions = true;
            if (d.magnitude > 1.6f) { Soltar(); return; }   // se atoró detrás de algo
            rb.linearVelocity = d * 14f;
            rb.angularVelocity *= 0.85f;
        }

        public string TextoAccion =>
            Embarrando ? null :
            Receptor != null ? Receptor.AccionPapel :
            Cargando != null && Objetivo != null ? Objetivo.Accion :
            Cargando != null ? (PapelEnMano != null ? (PapelEnMano.EsToalla ? "Dejarla en el piso" : "Dejarlo en el piso") : PrendaEnMano != null ? PrendaEnMano.TextoSoltar : "Soltar") :
            ObjetivoAgarrable != null ? $"Tomar {ObjetivoAgarrable.nombre}" :
            Objetivo != null ? Objetivo.Accion : Sentada ? "Levantarte" : null;

        static bool Sentada => Sentarse.I != null && Sentarse.I.Sentada;

        /// Papel limpio en la mano, junto a la taza y sin haberse limpiado.
        bool PuedeLimpiarse => PapelEnMano is { EsToalla: false, Sucio: false } && Cuerpo.I != null && Cuerpo.I.Sucia && CercaDeUnInodoro;

        public const string Amarillo = "Pipí", Cafe = "Popó";
        bool PuedeEnsuciar => Manual.Sabe && PapelEnMano is { SePuedeEnsuciar: true } p && (p.EsToalla || CercaDeUnInodoro);

        /// Segunda opción: cortar el papel, sacarlo de la taza, ensuciarlo de amarillo o embarrarlo.
        public string TextoAccion2 =>
            Embarrando ? null :
            AlimentoEnMano != null ? AlimentoEnMano.Accion :
            PrendaEnMano != null ? PrendaEnMano.Opcion2 ?? (haySuperficie ? "Embarrar" : null) :
            PuedeLimpiarse ? "Limpiarte" :
            Cargando != null ? (haySuperficie && PapelEnMano != null ? "Embarrar" : PuedeEnsuciar ? Amarillo : null) :
            Objetivo == null && ObjetivoAgarrable == null && Toallitas.Sirven ? Toallitas.Texto :
            Objetivo != null ? Objetivo.Accion2 ?? (manchaMira != null && Objetivo != manchaMira ? manchaMira.Accion : null) : null;

        /// Tercera: ensuciarlo de café.
        public string TextoAccion3 => PrendaEnMano != null ? PrendaEnMano.Opcion3 : !Embarrando && Cargando != null && PuedeEnsuciar ? Cafe : null;

        /// Solo en un baño.
        bool CercaDeUnInodoro
        {
            get
            {
                foreach (var w in FindObjectsByType<Inodoro>())
                    if ((w.transform.position - transform.position).sqrMagnitude < 2.6f * 2.6f) return true;
                return false;
            }
        }

        public void Accion()
        {
            var mano = ManoMaestra.I;
            if (Receptor != null) { mano?.Hacer(Gesto.Lanzar, puntoMira); Receptor.Recibir(PapelEnMano); }
            else if (Cargando != null && Objetivo == null)
            {
                mano?.Hacer(Gesto.Soltar, punto.position);
                if (PrendaEnMano == null || !PrendaEnMano.Colgar()) Soltar();
            }
            else if (ObjetivoAgarrable != null) { mano?.Hacer(Gesto.Tomar, ObjetivoAgarrable.transform.position); Tomar(ObjetivoAgarrable); }
            else if (Objetivo != null)
            {
                mano?.Hacer(Objetivo.Gesto, Objetivo.PuntoGesto ?? puntoMira, Objetivo is Puerta ? Objetivo.transform : null);
                Objetivo.Usar(this);
            }
            else if (Sentada) Sentarse.I.Levantarse();
        }

        public void Accion2()
        {
            if (TextoAccion2 == null) return;
            if (AlimentoEnMano != null) { AlimentoEnMano.Comer(); return; }
            if (PrendaEnMano != null)
            {
                if (PrendaEnMano.Opcion2 != null) PrendaEnMano.Usar2(); else Embarrar();
                return;
            }
            var papel = PapelEnMano;
            if (PuedeLimpiarse) { Cuerpo.I.LimpiarseConPapel(color => { if (papel != null) papel.Ensuciar(color, 0f); }); return; }
            if (papel != null)
            {
                if (!haySuperficie) { Ensuciar(papel, EstadoPapel.Pipi); return; }
                Embarrar();
                return;
            }
            if (Objetivo == null) { Toallitas.Limpiarse(); return; }
            if (Objetivo.Accion2 == null)
            {
                ManoMaestra.I?.Hacer(manchaMira.Gesto, manchaMira.Punto);
                manchaMira.Usar(this);
                return;
            }
            ManoMaestra.I?.Hacer(Objetivo.Gesto2, Objetivo.PuntoGesto ?? puntoMira);
            Objetivo.Usar2(this);
        }

        void Embarrar()
        {
            ManoMaestra.I?.Hacer(Gesto.Embarrar, superficie.point);
            embarre = ConQueEmbarrar.EmpezarEmbarre(superficie);
            embarreHasta = Time.time + DuraEmbarre;
        }

        public void Accion3()
        {
            if (PrendaEnMano != null) PrendaEnMano.Usar3();
            else if (TextoAccion3 != null) Ensuciar(PapelEnMano, EstadoPapel.Popo);
        }

        void Ensuciar(PedazoPapel papel, EstadoPapel como)
        {
            if (Ocupacion.HayNinosAqui) { Hud.I?.Aviso("Aquí hay niños. Espera a que no haya nadie."); return; }
            if (!VidaMaestra.Puede(como)) return;
            ManoMaestra.I?.Hacer(Gesto.Ensuciar, punto.position);
            Disimulo.I.Hacer(Cuerpo.De(como), () => { float cuanto = VidaMaestra.Gastar(como, Gasto.Papel); if (papel != null) papel.Ensuciar(como, cuanto); Hud.I?.Aviso("¡Qué cochina, maestra!", 1.8f); });
        }

        public void Tomar(Agarrable a)
        {
            Cargando = a;
            a.Cuerpo.isKinematic = false;
            a.Cuerpo.useGravity = false;
            a.Cuerpo.linearDamping = 3f;
        }

        public void Soltar()
        {
            if (Cargando == null) return;
            Cargando.Cuerpo.useGravity = true;
            Cargando.Cuerpo.detectCollisions = true;
            Cargando.Cuerpo.linearDamping = 0.05f;
            Cargando = null;
        }

        public void Lanzar()
        {
            if (Cargando == null || Embarrando) return;
            var rb = Cargando.Cuerpo;
            Cargando.LanzadoEn = Time.time;
            ManoMaestra.I?.Hacer(Gesto.Lanzar, punto.position + camara.transform.forward * 0.2f);
            // el papel pesa poco: vuela menos que una pelota
            float fuerza = PapelEnMano != null ? fuerzaLanzar * 0.5f : fuerzaLanzar;
            var aro = Cargando.GetComponent<Salvavidas>();
            Soltar();
            rb.linearVelocity = camara.transform.forward * fuerza + Vector3.up * 1.2f;
            rb.angularVelocity = Random.insideUnitSphere * 6f;
            if (aro != null) aro.Volar(camara.transform.forward);
        }
    }
}
