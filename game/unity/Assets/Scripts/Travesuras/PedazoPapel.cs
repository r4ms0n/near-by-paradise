using System.Collections;
using UnityEngine;

namespace Nbp
{
    /// <summary>
    /// Pedazo de papel ya cortado. Se carga en la mano y se puede ensuciar, echar a la taza, al bote o dejar en el piso.
    /// Dejarlo tirado cuenta como maldad; si está sucio, peor. No rebota: seco cae, y mojado o sucio se queda pegado en la pared
    /// un momento y se escurre. Sucio, además, se puede embarrar.
    /// </summary>
    [RequireComponent(typeof(Agarrable))]
    public class PedazoPapel : MonoBehaviour, IEvidencia, IEmbarra
    {
        const float RadioFisico = 0.045f;

        public RegistroPapel Registro { get; private set; }
        public Agarrable Agarrable { get; private set; }
        /// En qué inodoro está, si está en alguno.
        public Inodoro Taza { get; private set; }

        MaterialesPapel materiales;
        Renderer dibujo;
        SphereCollider bola;
        float quieto;
        bool pegado, enMano;
        const float TintaLlena = 3f;
        float tinta = TintaLlena;             // metros que alcanza a manchar
        /// De dónde se vuelve a cargar solo (papel del bolso): lo que hay en el piso.
        public Necesidad Fuente { get; set; }
        Mesh mallaTrozos;
        static PhysicsMaterial sinRebote;

        public Vector3 Punto => transform.position;
        public string Zona => Registro.zona;
        public bool Sucio => Registro.Sucio;
        public Motivo? Queja => !Registro.toalla ? null : Registro.estado switch { EstadoPapel.Popo => Motivo.Cafe, EstadoPapel.Pipi => Motivo.Amarillo, _ => null };
        public bool EsToalla => Registro.toalla;
        float Radio => EsToalla ? 0.11f : CintaPapel.RadioMonton(Registro.largo);
        public bool ALaVista => Registro.enPiso;
        bool EnLaMano => Manos.I != null && Manos.I.Cargando == Agarrable;

        /// Se crea en la escena principal, que nunca se descarga: así no se pierde al alejarse.
        public static PedazoPapel Crear(RegistroPapel r, MaterialesPapel materiales, Vector3 posicion)
        {
            var go = new GameObject("papel_cortado");
            go.transform.SetPositionAndRotation(posicion, Quaternion.Euler(0, Random.Range(0f, 360f), 0));
            var bola = go.AddComponent<SphereCollider>();
            bola.radius = RadioFisico;
            if (sinRebote == null)
                sinRebote = new PhysicsMaterial("Papel") { bounciness = 0, bounceCombine = PhysicsMaterialCombine.Minimum, dynamicFriction = 0.9f, staticFriction = 0.9f, frictionCombine = PhysicsMaterialCombine.Maximum };
            bola.sharedMaterial = sinRebote;
            var rb = go.AddComponent<Rigidbody>();
            rb.mass = 0.02f;
            rb.linearDamping = 1.2f;
            rb.interpolation = RigidbodyInterpolation.Interpolate;
            rb.constraints = RigidbodyConstraints.FreezeRotationX | RigidbodyConstraints.FreezeRotationZ;   // no rueda: se arrastra
            rb.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;
            // la bola de papel, dibujada desde el piso
            var forma = new GameObject("forma", typeof(MeshFilter), typeof(MeshRenderer));
            forma.transform.SetParent(go.transform, false);
            forma.transform.localPosition = Vector3.down * RadioFisico;
            var malla = new Mesh { name = "papel" };
            if (r.toalla) ToallaSanitaria.Malla(malla); else CintaPapel.Malla(malla, CintaPapel.Monton(r.largo, r.semilla));
            forma.GetComponent<MeshFilter>().sharedMesh = malla;

            go.AddComponent<Agarrable>().nombre = r.toalla ? "la toalla sanitaria" : "el papel";
            var p = go.AddComponent<PedazoPapel>();
            p.materiales = materiales;
            r.pedazo = p;
            p.Registro = r;
            p.bola = bola;
            p.Agarrable = go.GetComponent<Agarrable>();
            p.dibujo = forma.GetComponent<Renderer>();
            p.Pintar();
            MemoriaPapel.Papeles.Add(r);
            Evidencias.Agregar(p);
            return p;
        }

        void Pintar()
        {
            dibujo.sharedMaterial = materiales.Elegir(Registro.estado, Registro.mojado);
            PonerTrozos();
        }

        void OnDestroy()
        {
            Evidencias.Quitar(this);
            if (mallaTrozos != null) Destroy(mallaTrozos);
            if (dibujo != null) Destroy(dibujo.GetComponent<MeshFilter>().sharedMesh);
        }

        void Update()
        {
            if (EnLaMano || Taza != null)
            {
                Registro.enPiso = false;
                quieto = 0;
                // en la mano va apretado; al soltarlo se abre
                if (EnLaMano) { dibujo.transform.localScale = Vector3.one * (EsToalla ? 0.8f : Mathf.Min(0.6f, 0.062f / Radio)); dibujo.transform.localPosition = Vector3.down * 0.02f; enMano = true; }
                if (EnLaMano && !pegado && Agarrable.Cuerpo.isKinematic) Agarrable.Cuerpo.isKinematic = false;
                return;
            }
            if (enMano) { enMano = false; if (!pegado) dibujo.transform.localScale = Vector3.one; dibujo.transform.localPosition = Vector3.down * RadioFisico; }
            if (Registro.enPiso || pegado) return;
            quieto = Agarrable.Cuerpo.linearVelocity.sqrMagnitude < 0.02f ? quieto + Time.deltaTime : 0;
            if (quieto < 0.7f) return;
            Registro.enPiso = true;
            Registro.zona = GestorZonas.I != null ? GestorZonas.I.ZonaEn(transform.position) : "";
            Registro.cuando = MemoriaPapel.Ahora;
            Agarrable.Cuerpo.isKinematic = true;      // si su zona se descarga, no se cae al vacío
            Travesura();
        }

        void Travesura()
        {
            string que = EsToalla ? "tu toalla sanitaria en el piso" : Sucio ? "papel sucio en el piso" : Registro.mojado ? "papel mojado en el piso" : "papel tirado en el piso";
            Debug.Log($"[NBP] maldad: {que} · {Registro.largo:F1} m · «{Zona}»");
            Hud.I?.Aviso($"Maldad: dejaste {que}.");
            GestorTravesuras.I?.Reportar(new EventoTravesura
            {
                tipo = TipoTravesura.Papel, nombre = que, posicion = transform.position, ruido = 0.02f, visibilidad = Sucio ? 0.95f : 0.7f, sucio = Sucio,
            });
        }

        public bool SePuedeEnsuciar => !Sucio || (EsToalla && Registro.estado == EstadoPapel.Rojo);

        /// Lo que pasa no se muestra (Disimulo): al terminar, el papel ya está manchado.
        /// cuanto = de 0 a 1, según lo que traía: mientras más, más alcanza a embarrar.
        public void Ensuciar(EstadoPapel como, float cuanto = 0.5f)
        {
            Registro.estado = como;
            ManosSucias.Ensuciar(como, 0.08f);
            tinta = TintaLlena * Mathf.Lerp(0.5f, 1.5f, cuanto);
            Pintar();
            Debug.Log($"[NBP] papel: ensuciado ({como})");
        }

        // ------------------------------------------------------------ embarrar y pegarse

        public bool SePuedeEmbarrar => Sucio && tinta > 0.05f;

        /// Empieza un camino en ese punto; Manos lo va alargando mientras la mano se mueve.
        public Mancha EmpezarEmbarre(RaycastHit donde) => Mancha.Empezar(Registro.estado, materiales, donde);

        /// Gasta lo que trae el papel. Devuelve si todavía mancha.
        public bool Gastar(float metros)
        {
            tinta -= metros;
            ManosSucias.Ensuciar(Registro.estado, metros * ManosSucias.PorMetro);
            if (tinta <= 0.05f && Fuente != null && Fuente.Cargar()) tinta = TintaLlena;
            return tinta > 0f;
        }

        public void TerminarEmbarre(Mancha m)
        {
            if (m == null || !m.Terminar()) return;
            ContarMancha(m);
            if (!SePuedeEmbarrar) Hud.I?.Aviso(EsToalla ? "Ya no tiene con qué embarrar." : "El papel ya no tiene con qué embarrar.");
        }

        public static void ContarMancha(Mancha m)
        {
            string que = $"embarrada en {m.Lugar}";
            Debug.Log($"[NBP] maldad: {que} · {m.Estado} · {m.Largo:F2} m · «{m.Zona}»");
            Hud.I?.Aviso($"Maldad: dejaste una {que}.");
            GestorTravesuras.I?.Reportar(new EventoTravesura
            {
                tipo = TipoTravesura.Papel, nombre = que, posicion = m.Punto, ruido = 0.03f, visibilidad = 0.9f, sucio = true,
            });
        }

        /// Los pegotes que trae el papel café.
        void PonerTrozos()
        {
            if (Registro.estado != EstadoPapel.Popo || mallaTrozos != null) return;
            var puntos = CintaPapel.Monton(Registro.largo, Registro.semilla);
            var t = new Trozos(Registro.semilla);
            float r = Radio;
            if (EsToalla) for (int k = 0; k < 6; k++) t.Poner(new Vector3(t.Azar(-0.02f, 0.02f), 0.014f, t.Azar(-0.06f, 0.06f)), Vector3.up, t.Azar(0.008f, 0.016f));
            for (int k = 0; k < 9 && !EsToalla; k++)
            {
                var p = puntos[(int)t.Azar(0, puntos.Count - 1)];
                var normal = Vector3.Lerp(Vector3.up, new Vector3(p.p.x, 0, p.p.z).normalized, 0.35f).normalized;
                t.Poner(new Vector3(p.p.x, Mathf.Max(p.p.y, r * 0.35f) + 0.03f, p.p.z) * 0.9f, normal, t.Azar(0.010f, 0.021f));
            }
            mallaTrozos = new Mesh { name = "trozos" };
            t.Malla(mallaTrozos);
            var go = new GameObject("trozos", typeof(MeshFilter), typeof(MeshRenderer));
            go.transform.SetParent(dibujo.transform, false);
            go.GetComponent<MeshFilter>().sharedMesh = mallaTrozos;
            go.GetComponent<MeshRenderer>().sharedMaterial = materiales.trozo;
        }

        void OnCollisionEnter(Collision c)
        {
            if (EnLaMano || pegado || Taza != null || c.rigidbody != null || c.collider.GetComponentInParent<Personaje>() != null) return;
            var normal = c.GetContact(0).normal;
            var rb = Agarrable.Cuerpo;
            bool pared = Mathf.Abs(normal.y) < 0.5f;
            if (pared && (Sucio || Registro.mojado) && Agarrable.RecienLanzado && c.relativeVelocity.magnitude > 1.5f) { StartCoroutine(Pegarse(c.GetContact(0).point, normal)); return; }
            // seco: pierde el vuelo y cae
            rb.linearVelocity = pared ? new Vector3(0, Mathf.Min(0, rb.linearVelocity.y), 0) + normal * 0.15f : Vector3.zero;
        }

        /// En el piso no patina: se frena casi al instante.
        void OnCollisionStay(Collision c)
        {
            if (EnLaMano || pegado || Agarrable.Cuerpo.isKinematic || c.rigidbody != null || c.GetContact(0).normal.y < 0.5f) return;
            var v = Agarrable.Cuerpo.linearVelocity;
            Agarrable.Cuerpo.linearVelocity = new Vector3(v.x * 0.7f, v.y, v.z * 0.7f);
        }

        /// ¡Plaf! Se queda en la pared, se escurre un poco y cae. Si está sucio deja el rastro.
        IEnumerator Pegarse(Vector3 punto, Vector3 normal)
        {
            pegado = true;
            Agarrable.LanzadoEn = -99f;           // una vez por lanzamiento: al caer ya no se vuelve a pegar
            var rb = Agarrable.Cuerpo;
            rb.linearVelocity = Vector3.zero;
            rb.isKinematic = true;
            transform.SetPositionAndRotation(punto + normal * RadioFisico, Quaternion.FromToRotation(Vector3.up, normal));
            dibujo.transform.localScale = new Vector3(1.15f, 0.45f, 1.15f);          // aplastado contra la pared
            AudioSource.PlayClipAtPoint(Sonidos.Chapuzon(), punto, 0.45f);
            Debug.Log($"[NBP] papel: pegado en la pared ({Registro.estado})");
            const float baja = 0.28f;
            Mancha rastro = null;
            if (Sucio && Mancha.Superficie(new Ray(punto + normal * 0.05f, -normal), 0.15f, out var h0)) rastro = Mancha.Empezar(Registro.estado, materiales, h0, 0.12f);
            yield return new WaitForSeconds(1.1f);
            for (float t = 0; t < 1f && !EnLaMano; t += Time.deltaTime / 1.6f)
            {
                var p = punto + Vector3.down * (baja * t * t);
                transform.position = p + normal * RadioFisico;
                if (rastro != null && Mancha.Superficie(new Ray(p + normal * 0.05f, -normal), 0.15f, out var h)) rastro.Extender(h);
                yield return null;
            }
            if (rastro != null && rastro.Terminar()) ContarMancha(rastro);
            dibujo.transform.localScale = Vector3.one;
            transform.rotation = Quaternion.Euler(0, Random.Range(0f, 360f), 0);
            rb.isKinematic = false;
            rb.useGravity = true;
            pegado = false;
        }

        // ------------------------------------------------------------ taza y bote

        public void EntrarATaza(Inodoro t, Vector3 lugar)
        {
            Taza = t;
            Registro.mojado = true;
            Registro.enPiso = false;
            Pintar();
            var rb = Agarrable.Cuerpo;
            if (!rb.isKinematic) rb.linearVelocity = rb.angularVelocity = Vector3.zero;
            rb.isKinematic = true;
            bola.enabled = false;                 // ya no estorba a la mira: se saca con el botón del inodoro
            transform.position = lugar;
            dibujo.transform.localPosition = Vector3.down * 0.01f;
            // cabe en la taza aunque sea mucho papel
            dibujo.transform.localScale = Vector3.one * Mathf.Min(1f, 0.085f / Radio);
        }

        public void SalirDeTaza()
        {
            Taza = null;
            bola.enabled = true;
            Agarrable.Cuerpo.isKinematic = false;
            dibujo.transform.localPosition = Vector3.down * RadioFisico;
            dibujo.transform.localScale = Vector3.one;
        }

        public void Encoger(float k) => dibujo.transform.localScale *= k;

        /// Quedó en su lugar (bote o drenaje): deja de existir.
        public void Desaparecer(bool porLaMaestra)
        {
            MemoriaPapel.Papeles.Remove(Registro);
            Evidencias.Quitar(this);
            Evidencias.Resuelta(Registro.origen, porLaMaestra);
            Destroy(gameObject);
        }

        public void Limpiar() => Desaparecer(porLaMaestra: false);
    }
}
