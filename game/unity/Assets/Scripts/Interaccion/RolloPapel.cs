using System.Collections;
using UnityEngine;

namespace Nbp
{
    /// <summary>
    /// Rollo de papel de baño. Cada jalón desenrolla un tramo que cuelga, llega al piso y se va regando; el rollo gira y
    /// adelgaza hasta que se acaba. El papel sigue unido al rollo hasta que la maestra decide cortarlo.
    /// </summary>
    public class RolloPapel : Interactuable, IEvidencia
    {
        public const float Jalon = 0.6f;
        /// Punta que siempre cuelga.
        const float Punta = 0.14f;
        /// Más que esto colgando y regado ya es una maldad, aunque no se haya cortado.
        const float Regado = 2.2f;
        const float RadioLleno = 0.055f, RadioCarton = 0.0215f;

        public string zona;
        [Tooltip("El cilindro que gira y adelgaza")]
        public Transform rollo;
        [Tooltip("Hacia dónde sale de la pared y hacia dónde se riega por el piso")]
        public Vector3 afuera = Vector3.right, direccion = Vector3.right;
        [Tooltip("Metros que avanza por el piso antes de amontonarse")]
        public float alcance = 1.5f;

        RegistroRollo estado;
        PapelEnZona papel;
        Mesh malla;
        MeshRenderer tira;
        AudioSource sonido;
        Quaternion giroInicial;
        float giro, piso, mostrado;
        bool avisado;
        Coroutine jalando;

        public float Metros => estado.metros;
        public float Fuera => estado.fuera;
        public int Cortes { get; private set; }

        public Vector3 Punto => transform.position + direccion * Mathf.Min(alcance, 0.5f);
        public string Zona => zona;
        public bool Sucio => false;
        public Motivo? Queja => null;
        public bool ALaVista => estado != null && estado.fuera > Regado;

        void Start()
        {
            estado = MemoriaPapel.Rollo($"{zona}/{name}");
            papel = PapelEnZona.De(gameObject.scene);
            giroInicial = rollo.localRotation;
            piso = Physics.Raycast(transform.position + afuera * 0.12f, Vector3.down, out var hit, 3f, ~0, QueryTriggerInteraction.Ignore) ? hit.point.y : 0f;

            var go = new GameObject("tira", typeof(MeshFilter), typeof(MeshRenderer));
            go.transform.SetParent(transform, false);
            go.transform.SetPositionAndRotation(transform.position, Quaternion.identity);
            malla = new Mesh { name = "tira" };
            malla.MarkDynamic();
            go.GetComponent<MeshFilter>().sharedMesh = malla;
            tira = go.GetComponent<MeshRenderer>();
            tira.sharedMaterial = papel.materiales.limpio;

            sonido = gameObject.AddComponent<AudioSource>();
            sonido.spatialBlend = 1f;
            sonido.rolloffMode = AudioRolloffMode.Linear;
            sonido.maxDistance = 8f;
            sonido.playOnAwake = false;
            mostrado = estado.fuera;
            avisado = ALaVista;
            Evidencias.Agregar(this);
            Dibujar();
        }

        void OnDestroy()
        {
            Evidencias.Quitar(this);
            if (malla != null) Destroy(malla);
        }

        public override bool Disponible => jalando == null && (estado.metros > 0.01f || estado.fuera > 0.01f || PuedePoner);
        /// Se acabó (o casi) y ella trae un rollo de la tienda.
        bool PuedePoner => estado.fuera < 0.01f && estado.metros < RegistroRollo.Lleno * 0.1f && VidaMaestra.I != null && VidaMaestra.I.Mandado.rollos > 0;
        public override string Accion => estado.metros > 0.01f ? (estado.fuera > 0.01f ? "Jalar más papel" : "Desenrollar el papel") : "Ya no hay papel";
        public override Gesto Gesto => Gesto.Desenrollar;
        public override string Accion2 => jalando == null && estado.fuera > 0.2f ? "Cortar" : jalando == null && PuedePoner ? "Poner el rollo nuevo" : null;
        public override Gesto Gesto2 => Gesto.Cortar;

        public override void Usar(Manos manos)
        {
            if (estado.metros <= 0.01f) { Hud.I?.Aviso("Se acabó el papel. Puedes cortar lo que cuelga."); return; }
            float sale = Mathf.Min(Jalon, estado.metros);
            estado.metros -= sale;
            estado.fuera += sale;
            estado.cuando = MemoriaPapel.Ahora;
            sonido.PlayOneShot(Sonidos.Desenrollar(), 0.55f);
            jalando = StartCoroutine(Jalar());
            Debug.Log($"[NBP] papel: {name} fuera {estado.fuera:F1} m · quedan {estado.metros:F1} m");
            if (estado.metros <= 0.01f) Hud.I?.Aviso("¡Te acabaste el rollo!");
            else if (ALaVista && !avisado) Hud.I?.Aviso("Maldad: el papel ya se está regando por el piso.");
            if (!ALaVista || avisado) return;
            avisado = true;
            GestorTravesuras.I?.Reportar(new EventoTravesura
            {
                tipo = TipoTravesura.Papel, nombre = "papel regado por el piso", posicion = Punto, ruido = 0.05f, visibilidad = 0.8f,
            });
        }

        /// Lo que se usa para limpiarse: sale del rollo sin regarse.
        public void Tomar(float metros)
        {
            estado.metros = Mathf.Max(0f, estado.metros - metros);
            estado.cuando = MemoriaPapel.Ahora;
            sonido.PlayOneShot(Sonidos.Rasgar(), 0.6f);
            giro += metros / Radio * Mathf.Rad2Deg;
            Dibujar();
        }

        IEnumerator Jalar()
        {
            while (!Mathf.Approximately(mostrado, estado.fuera))
            {
                float antes = mostrado;
                mostrado = Mathf.MoveTowards(mostrado, estado.fuera, Time.deltaTime * 1.5f);
                giro += (mostrado - antes) / Radio * Mathf.Rad2Deg;
                Dibujar();
                yield return null;
            }
            jalando = null;
        }

        public override void Usar2(Manos manos)
        {
            if (Accion2 == null) return;
            if (PuedePoner)
            {
                VidaMaestra.I.Mandado.rollos--;
                Reponer();
                sonido.PlayOneShot(Sonidos.Palanca(), 0.4f);
                Hud.I?.Aviso("Rollo nuevo. ¡Qué detalle, maestra!");
                Debug.Log($"[NBP] papel: {name} repuesto por ella · le quedan {VidaMaestra.I.Mandado.rollos}");
                VidaMaestra.I.Guardar();
                return;
            }
            float largo = estado.fuera;
            estado.fuera = mostrado = 0;
            estado.cuando = MemoriaPapel.Ahora;
            avisado = false;
            Cortes++;
            sonido.PlayOneShot(Sonidos.Rasgar(), 0.7f);
            Dibujar();
            var r = new RegistroPapel { origen = zona, zona = zona, largo = largo, semilla = Random.Range(1, 1 << 20), cuando = MemoriaPapel.Ahora };
            var pedazo = PedazoPapel.Crear(r, papel.materiales, manos.PuntoCarga);
            manos.Tomar(pedazo.Agarrable);
            Debug.Log($"[NBP] papel: cortado {largo:F1} m");
        }

        /// Radio del rollo según lo que le queda: el área de papel es proporcional a los metros.
        float Radio => Mathf.Sqrt(Mathf.Lerp(RadioCarton * RadioCarton, RadioLleno * RadioLleno, estado.metros / RegistroRollo.Lleno));

        void Dibujar()
        {
            bool hay = estado.metros > 0.01f;
            rollo.gameObject.SetActive(hay);
            float r = Radio;
            // el eje del rollo corre a lo largo de la pared (z)
            rollo.localRotation = Quaternion.AngleAxis(-giro * Mathf.Sign(afuera.x), Vector3.forward) * giroInicial;
            rollo.localScale = new Vector3(r / RadioLleno, r / RadioLleno, 1f);
            float largo = mostrado + (hay ? Punta : 0f);
            tira.enabled = largo > 0.02f;
            if (tira.enabled)
                CintaPapel.Malla(malla, CintaPapel.Tira(largo, afuera * r, piso - transform.position.y, Vector3.forward, afuera, direccion, alcance));
        }

        /// La intendenta recoge lo regado y pone un rollo nuevo.
        public void Limpiar()
        {
            Reponer();
            Evidencias.Resuelta(zona, porLaMaestra: false);
        }

        public void Reponer()
        {
            estado.metros = RegistroRollo.Lleno;
            estado.fuera = mostrado = 0;
            estado.cuando = MemoriaPapel.Ahora;
            avisado = false;
            Dibujar();
        }
    }
}
