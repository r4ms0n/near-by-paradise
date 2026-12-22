using System.Collections.Generic;
using UnityEngine;

namespace Nbp
{
    /// <summary>
    /// Traje de baño o toalla que la maestra trae en la mano o dejó por ahí. Se puede ensuciar (nunca se muestra cómo, ni donde haya niños)
    /// y abandonar donde sea. Como salió de un clóset que usa todo el mundo, si la encuentran nadie sabe de quién fue… a menos que la hayan visto dejarla.
    /// </summary>
    [RequireComponent(typeof(Agarrable))]
    public class Prenda : MonoBehaviour, IEvidencia, IEmbarra
    {
        public static readonly List<Prenda> Todas = new();
        const float EnLaMano = 0.5f;            // en la mano va doblada

        public DatosPrenda Datos { get; private set; }
        public Agarrable Agarrable { get; private set; }

        Transform forma;
        BoxCollider bulto;
        Bounds caja;
        float quieto;
        bool enPiso, enMano;

        public bool Sucio => Datos.Sucia;
        public Vector3 Punto => transform.position;
        public string Zona { get; private set; } = "";
        public bool ALaVista => enPiso && Sucio;
        public Motivo? Queja => !Sucio ? null : Datos.cafe ? Motivo.Cafe : Motivo.Amarillo;
        public bool Anonima => !Datos.vista;
        public bool VistaEnElActo => Datos.vista;
        string Nombre => Datos.tipo switch { TipoPrenda.Traje => "el traje de baño", TipoPrenda.Sueter => "el suéter", _ => "la toalla" };
        bool LaTraigo => Manos.I != null && Manos.I.Cargando == Agarrable;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void Olvidar() => Todas.Clear();

        /// Se crea en la escena principal: así no se pierde al alejarse de la alberca.
        public static Prenda Crear(DatosPrenda d, Vector3 donde)
        {
            var go = new GameObject("prenda_" + d.id);
            go.transform.position = donde;
            var forma = new GameObject("forma", typeof(MeshFilter), typeof(MeshRenderer));
            forma.transform.SetParent(go.transform, false);
            forma.GetComponent<MeshFilter>().sharedMesh = d.malla;
            forma.GetComponent<MeshRenderer>().sharedMaterials = d.telas;
            var rb = go.AddComponent<Rigidbody>();
            rb.mass = 0.3f;
            rb.interpolation = RigidbodyInterpolation.Interpolate;
            rb.constraints = RigidbodyConstraints.FreezeRotation;        // la tela no rueda
            rb.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;
            var p = go.AddComponent<Prenda>();                            // trae su Agarrable
            p.Datos = d;
            p.Agarrable = go.GetComponent<Agarrable>();
            p.Agarrable.nombre = p.Nombre;
            p.forma = forma.transform;
            p.caja = d.malla.bounds;
            p.bulto = go.AddComponent<BoxCollider>();
            // el traje cuelga parado: tirado va acostado sobre su lado plano
            if (d.tipo == TipoPrenda.Traje) p.acostada = Quaternion.Euler(0, 0, 90f);
            p.Acomodar(false);
            if (d.amarillo) p.PonerMancha(EstadoPapel.Pipi);
            if (d.cafe) p.PonerMancha(EstadoPapel.Popo);
            Todas.Add(p);
            Evidencias.Agregar(p);
            return p;
        }

        Quaternion acostada = Quaternion.identity;

        void OnDestroy()
        {
            Todas.Remove(this);
            Evidencias.Quitar(this);
        }

        void Acomodar(bool mano)
        {
            float k = mano ? EnLaMano : 1f;
            forma.localScale = Vector3.one * k;
            forma.localRotation = mano ? Quaternion.identity : acostada;
            // centrada en su propio bulto, para que se sostenga y se apoye por en medio
            forma.localPosition = -(forma.localRotation * (caja.center * k));
            var t = forma.localRotation * (caja.size * k);
            bulto.size = mano ? Vector3.one * 0.06f : Vector3.Max(new Vector3(Mathf.Abs(t.x), Mathf.Abs(t.y), Mathf.Abs(t.z)), Vector3.one * 0.03f);
        }

        void Update()
        {
            if (LaTraigo)
            {
                if (!enMano) { enMano = true; enPiso = false; quieto = 0; Datos.vista = false; Agarrable.Cuerpo.isKinematic = false; Acomodar(true); }
                // de frente a la cámara (el traje es ancho en su eje z)
                transform.rotation = Quaternion.Euler(0, Manos.I.camara.transform.eulerAngles.y + 90f, 0);
                return;
            }
            if (enMano) { enMano = false; Acomodar(false); }
            if (enPiso) return;
            quieto = Agarrable.Cuerpo.linearVelocity.sqrMagnitude < 0.02f ? quieto + Time.deltaTime : 0;
            if (quieto < 0.6f) return;
            enPiso = true;
            Agarrable.Cuerpo.isKinematic = true;         // si su zona se descarga, no se cae al vacío
            Zona = GestorZonas.I != null ? GestorZonas.I.ZonaEn(transform.position) : "";
            if (Sucio) Abandonada();
        }

        /// La tela no patina en el piso.
        void OnCollisionStay(Collision c)
        {
            if (LaTraigo || Agarrable.Cuerpo.isKinematic || c.GetContact(0).normal.y < 0.5f) return;
            var v = Agarrable.Cuerpo.linearVelocity;
            Agarrable.Cuerpo.linearVelocity = new Vector3(v.x * 0.7f, v.y, v.z * 0.7f);
        }

        /// Quedó sucia en el piso. Solo hay culpable si alguien la vio en ese momento.
        void Abandonada()
        {
            var sala = GestorZonas.I != null ? GestorZonas.I.SalaEn(transform.position) : null;
            var gente = Ocupacion.Ahora(sala?.id);
            if (Random.value < Ocupacion.Descubre(gente) * GestorTravesuras.I.sensibilidad) Datos.vista = true;
            Debug.Log($"[NBP] maldad: dejó {Nombre} ({Datos.Colores}) en {sala?.nombre ?? "el patio"} · {gente} · {(Datos.vista ? "la vieron" : "nadie la vio")}");
            Hud.I?.Aviso(Datos.vista ? $"¡Te vieron dejar {Nombre} ahí!" : $"Dejaste {Nombre} ahí. Si nadie te vio, no hay cómo saber que fuiste tú…");
            GestorTravesuras.I.Reportar(new EventoTravesura
            {
                tipo = TipoTravesura.Necesidad, nombre = "una prenda sucia", posicion = transform.position, ruido = 0f, visibilidad = 0.95f, sucio = true,
            });
        }

        // ------------------------------------------------------------ en la mano

        static string Sala => GestorZonas.I != null ? GestorZonas.I.SalaActual?.id : null;
        bool JuntoASuGancho => !Sucio && Vector2.Distance(new Vector2(transform.position.x, transform.position.z), new Vector2(Datos.casa.x, Datos.casa.z)) < 1.3f;
        bool PuedePonerselo => Datos.tipo == TipoPrenda.Traje && !Vestuario.ConTraje && Sala == "vestidor_maestras";
        bool PuedeLimpiarse => Datos.tipo == TipoPrenda.Toalla && Cuerpo.I != null && Cuerpo.I.Sucia;

        /// La toalla no se ensucia sola: se mancha al limpiarse con ella.
        bool SeEnsucia => Datos.tipo != TipoPrenda.Toalla && !Embarrable;
        /// Ya sucia y con tinta, la segunda opción es embarrar (el otro color sigue en el menú de travesuras).
        bool Embarrable => Sucio && tinta > 0.05f;

        // ------------------------------------------------------------ embarrar

        const float TintaLlena = 6f;                   // la tela carga más que el papel
        float tinta = TintaLlena;
        public bool SePuedeEmbarrar => Embarrable;
        public Mancha EmpezarEmbarre(RaycastHit donde) => Mancha.Empezar(Datos.cafe ? EstadoPapel.Popo : EstadoPapel.Pipi, Datos.materiales, donde, 0.13f);
        public bool Gastar(float metros)
        {
            ManosSucias.Ensuciar(Datos.cafe ? EstadoPapel.Popo : EstadoPapel.Pipi, metros * ManosSucias.PorMetro);
            return (tinta -= metros) > 0f;
        }

        public void TerminarEmbarre(Mancha m)
        {
            if (m != null && m.Terminar()) PedazoPapel.ContarMancha(m);
        }

        public string TextoSoltar => Datos.tipo != TipoPrenda.Toalla ? (JuntoASuGancho ? "Colgarlo en su lugar" : "Dejarlo aquí") : JuntoASuGancho ? "Colgarla en su lugar" : "Dejarla aquí";
        public string Opcion2 => PuedePonerselo ? "Ponértelo" : PuedeLimpiarse ? "Limpiarte" : SeEnsucia && !Datos.amarillo ? Manos.Amarillo : null;
        public string Opcion3 => SeEnsucia && !Datos.cafe ? Manos.Cafe : null;

        public void Usar2()
        {
            if (PuedePonerselo) Ponerselo();
            else if (PuedeLimpiarse) Cuerpo.I.LimpiarseCon(this);
            else if (Opcion2 != null) Ensuciar(EstadoPapel.Pipi);
        }

        public void Usar3() { if (Opcion3 != null) Ensuciar(EstadoPapel.Popo); }

        /// Si está junto a su gancho, la cuelga. Devuelve si lo hizo.
        public bool Colgar()
        {
            if (!JuntoASuGancho) return false;
            Manos.I.Soltar();
            PrendaColgada.Devolver(Datos.id);
            Destroy(gameObject);
            Hud.I?.Aviso("De vuelta en su lugar.", 1.8f);
            return true;
        }

        public void Ponerselo()
        {
            if (Datos.Sucia) { Hud.I?.Aviso("¡Así de sucio no! Toma otro del clóset."); return; }
            Cambiador.Cambiarse(() =>
            {
                Manos.I.Soltar();
                Vestuario.I.Poner(Datos);
                Destroy(gameObject);
            });
        }

        /// No se muestra: ella voltea a otro lado y, al terminar, el traje ya está manchado. Nunca donde haya niños.
        public void Ensuciar(EstadoPapel como)
        {
            if (Ocupacion.HayNinos(Ocupacion.Ahora(Sala))) { Hud.I?.Aviso("Aquí hay niños. Espera a que no haya nadie."); return; }
            if (Datos.Tiene(como) || !VidaMaestra.Puede(como)) return;
            Disimulo.I.Hacer(Cuerpo.De(como), () => { Manchar(como, VidaMaestra.Gastar(como, Gasto.Prenda)); Hud.I?.Aviso("¡Qué cochina, maestra!", 1.8f); });
        }

        public void Manchar(EstadoPapel como, float cuanto = 0.5f)
        {
            if (Datos.Tiene(como)) return;
            Datos.Manchar(como);
            tinta = TintaLlena * Mathf.Lerp(0.5f, 1.5f, cuanto);
            ManosSucias.Ensuciar(como, 0.10f);
            PonerMancha(como);
            Debug.Log($"[NBP] prenda: {Nombre} con {Datos.Colores}");
        }

        /// La mancha es la misma malla pintada encima con una textura transparente: se amolda a los pliegues.
        void PonerMancha(EstadoPapel como)
        {
            var go = new GameObject("mancha_" + como, typeof(MeshFilter), typeof(MeshRenderer));
            go.transform.SetParent(forma, false);
            go.GetComponent<MeshFilter>().sharedMesh = Datos.malla;
            var mats = new Material[Datos.malla.subMeshCount];
            System.Array.Fill(mats, Datos.materiales.Tela(como));
            var r = go.GetComponent<MeshRenderer>();
            r.sharedMaterials = mats;
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        }

        /// La intendenta se la lleva a lavar: regresa limpia a su gancho.
        public void Limpiar()
        {
            string zona = Zona;
            if (Sucio && !Vigilancia.I.Descubierta(this)) VidaMaestra.I?.Impune(enorme: false);
            PrendaColgada.Devolver(Datos.id);
            Todas.Remove(this);
            Evidencias.Quitar(this);
            Evidencias.Resuelta(zona, porLaMaestra: false);
            Destroy(gameObject);
        }
    }
}
