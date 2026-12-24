using System.Collections.Generic;
using UnityEngine;

namespace Nbp
{
    /// <summary>
    /// Apagador de un cuarto: una tecla para la luz y, si hay, otra para el ventilador. La luz de los cuartos viene horneada dos veces: con las
    /// lámparas prendidas, y a oscuras (lo que entra por las ventanas y lo que llega del cuarto de junto, cada cosa en su mapa). Al apagar se
    /// cambia de una a otra, así que las sombras siguen ahí. Se acuerda de cómo lo dejaste aunque la zona se descargue.
    /// </summary>
    public class Apagador : Interactuable
    {
        static readonly List<Apagador> todos = new();
        static readonly HashSet<string> sinLuz = new(), sinAire = new();

        /// Una pieza fija con sus mapas a oscuras (los llena GuardarZona al hornear).
        [System.Serializable]
        public class Pieza { public Renderer dibujo; public Texture2D ventana, vecino; public Vector4 ventanaST, vecinoST; }

        public string sala;
        public RectZona rect;
        public Renderer[] piezas, lamparas;
        public Pieza[] horneadas = new Pieza[0];
        [Tooltip("De qué cuarto le llega luz por un cristal o por arriba del muro")]
        public string vecino;
        [Tooltip("Brillo promedio de sus mapas a oscuras: con eso se alumbra lo que se mueve")]
        public float claroVentana, claroVecino;
        public Material tuboApagado;
        public LuzParpadeante[] tubos;
        public Ventilador[] ventiladores;
        public Transform teclaLuz, teclaVentilador;

        MaterialPropertyBlock bloque;
        Material[] tubosPrendidos;
        Renderer[] sueltas;
        Quaternion reposoLuz, reposoVentilador;
        Color ventanaVista, vecinoVisto;
        float ambienteVisto = 1f;
        /// De 0 (apagada) a 1 (prendida).
        public float Lampara { get; private set; } = 1f;
        /// Cuánta claridad queda en el cuarto: 1 = con la lámpara prendida.
        public float Nivel { get; private set; } = 1f;
        public bool Luz => !sinLuz.Contains(sala);
        public bool Aire => !sinAire.Contains(sala);
        /// La que da la caseta de máquinas. El apagador puede estar arriba y aun así no haber luz.
        bool Corriente => Energia.HayEn(transform.position);
        bool Alumbra => Luz && Corriente;
        bool habia = true;
        bool HayVentilador => ventiladores != null && ventiladores.Length > 0;

        static readonly int Apagon = Shader.PropertyToID("_Apagon"), MapaVentana = Shader.PropertyToID("_MapaVentana"), MapaVecino = Shader.PropertyToID("_MapaVecino"),
            VentanaST = Shader.PropertyToID("_VentanaST"), VecinoST = Shader.PropertyToID("_VecinoST"), LuzVentana = Shader.PropertyToID("_LuzVentana"), LuzVecino = Shader.PropertyToID("_LuzVecino");

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void Olvidar() { todos.Clear(); sinLuz.Clear(); sinAire.Clear(); }

        // ------------------------------------------------------------ cuánta luz queda a oscuras (sin escena, para probarlo)

        /// Lo que entra por las ventanas: de día la claridad del cielo; de noche, la luna y los faroles, azul y poquita, pero se alcanza a ver.
        public static Color PorLaVentana(float luzDeDia)
        {
            float u = Mathf.Clamp01(luzDeDia);
            return Color.Lerp(new Color(0.30f, 0.38f, 0.62f), new Color(0.98f, 1.00f, 1.02f), u) * Mathf.Lerp(0.86f, 1.25f, u);
        }

        /// Lo que se cuela del cuarto de junto, según qué tan prendida esté su lámpara. Es la luz cálida de los tubos.
        public static Color DelVecino(float lampara) => new Color(1f, 0.95f, 0.86f) * Mathf.Clamp01(lampara);

        /// Claridad del cuarto a oscuras, para lo que se mueve. Nunca es cero: algo se distingue.
        public static float Penumbra(float luzDeDia, float claroVentana = 0.30f, float claroVecino = 0f, float lamparaVecina = 0f) =>
            Mathf.Clamp((PorLaVentana(luzDeDia).grayscale * claroVentana + claroVecino * lamparaVecina) * AlaVista, 0.10f, 0.70f);
        /// El promedio de los mapas cuenta también lo que nadie ve (atrás de los muebles): lo que se ve está más claro.
        const float AlaVista = 2.2f;

        /// ¿Está ese punto en un cuarto sin ventanas? Ahí el sol no puede dibujar ninguna mancha de luz.
        public static bool SinVentanas(Vector3 p)
        {
            foreach (var a in todos) if (a.sala == "bano_biblioteca" && a.rect.Contiene(new Vector2(p.x, p.z))) return true;
            return false;
        }

        /// Luz del cuarto donde cae ese punto (para lo que se mueve: personas, pelotas, la mano). Gana el cuarto más chico.
        public static float NivelEn(Vector3 p)
        {
            float nivel = 1f, area = float.MaxValue;
            foreach (var a in todos)
            {
                if (a.rect.Area >= area || !a.rect.Contiene(new Vector2(p.x, p.z))) continue;
                area = a.rect.Area;
                nivel = a.Nivel;
            }
            return nivel;
        }

        static Apagador De(string sala) { foreach (var a in todos) if (a.sala == sala) return a; return null; }
        /// Qué tan prendida está la lámpara de ese cuarto, de 0 a 1; 1 si no está cargado.
        public static float LamparaDe(string sala) => De(sala) is { } a ? a.Lampara : 1f;

        void OnEnable() => todos.Add(this);
        void OnDisable() => todos.Remove(this);

        void Start()
        {
            bloque = new MaterialPropertyBlock();
            tubosPrendidos = System.Array.ConvertAll(lamparas, r => r.sharedMaterial);
            if (teclaLuz) reposoLuz = teclaLuz.localRotation;
            if (teclaVentilador) reposoVentilador = teclaVentilador.localRotation;
            var con = new HashSet<Renderer>();
            foreach (var h in horneadas) con.Add(h.dibujo);
            sueltas = System.Array.FindAll(piezas, r => r != null && !con.Contains(r));      // letreros, vidrios y calcas: no llevan mapa
            Aplicar();
            Lampara = Alumbra ? 1f : 0f;
            Pintar();
        }

        static float LuzDeDia => CicloDiaNoche.I != null && CicloDiaNoche.I.Reloj != null ? Sol.Luz(CicloDiaNoche.I.Reloj.Hora) : 1f;
        float DeJunto => !string.IsNullOrEmpty(vecino) && De(vecino) is { } v ? v.Lampara : 0f;

        void Update()
        {
            if (Corriente != habia) Aplicar();
            float meta = Alumbra ? 1f : 0f;
            bool cambia = !Mathf.Approximately(meta, Lampara);
            if (cambia) Lampara = Mathf.MoveTowards(Lampara, meta, Time.deltaTime * 6f);
            // a oscuras hay que seguir el paso del día y la lámpara de junto
            if (cambia || Lampara < 0.999f && (Distinto(ventanaVista, PorLaVentana(LuzDeDia)) || Distinto(vecinoVisto, DelVecino(DeJunto))) || Mathf.Abs(ambienteVisto - CicloDiaNoche.NivelAmbiente) > 0.03f) Pintar();
        }

        static bool Distinto(Color a, Color b) => Mathf.Abs(a.r - b.r) + Mathf.Abs(a.g - b.g) + Mathf.Abs(a.b - b.b) > 0.012f;

        void Pintar()
        {
            ventanaVista = PorLaVentana(LuzDeDia);
            vecinoVisto = DelVecino(DeJunto);
            Nivel = Mathf.Lerp(Penumbra(LuzDeDia, claroVentana, claroVecino, DeJunto), 1f, Lampara);
            bool prendida = Lampara > 0.997f;
            foreach (var h in horneadas)
            {
                if (h.dibujo == null) continue;
                if (prendida) { h.dibujo.SetPropertyBlock(null); continue; }
                bloque.Clear();
                bloque.SetFloat(Apagon, 1f - Lampara);
                bloque.SetTexture(MapaVentana, h.ventana != null ? h.ventana : Texture2D.blackTexture);
                bloque.SetTexture(MapaVecino, h.vecino != null ? h.vecino : Texture2D.blackTexture);
                bloque.SetVector(VentanaST, h.ventanaST);
                bloque.SetVector(VecinoST, h.vecinoST);
                bloque.SetColor(LuzVentana, ventanaVista);
                bloque.SetColor(LuzVecino, vecinoVisto);
                h.dibujo.SetPropertyBlock(bloque);
            }
            // letreros, plantas y vidrios toman la luz ambiente, que ya viene con la claridad del cuarto donde está la maestra: se corrige la diferencia
            ambienteVisto = CicloDiaNoche.NivelAmbiente;
            float suelta = Mathf.Clamp(Nivel / Mathf.Max(0.05f, ambienteVisto), 0f, 5f);
            foreach (var r in sueltas)
            {
                if (r == null) continue;
                if (Mathf.Abs(suelta - 1f) < 0.02f) { r.SetPropertyBlock(null); continue; }
                var m = r.sharedMaterial;
                if (m == null || !m.HasProperty("_BaseColor")) continue;
                var c = m.GetColor("_BaseColor");
                bloque.Clear();
                bloque.SetColor("_BaseColor", new Color(c.r * suelta, c.g * suelta, c.b * suelta, c.a));
                r.SetPropertyBlock(bloque);
            }
        }

        void Aplicar()
        {
            habia = Corriente;
            for (int i = 0; i < lamparas.Length; i++) lamparas[i].sharedMaterial = Alumbra ? tubosPrendidos[i] : tuboApagado;
            foreach (var t in tubos) t.Corriente(Alumbra);
            foreach (var v in ventiladores) v.encendido = Aire && habia;
            // la tecla se inclina hacia un lado o hacia el otro
            if (teclaLuz) teclaLuz.localRotation = reposoLuz * Inclinar(teclaLuz, Luz);
            if (teclaVentilador) teclaVentilador.localRotation = reposoVentilador * Inclinar(teclaVentilador, Aire);
        }

        static Quaternion Inclinar(Transform t, bool prendida)
        {
            var b = t.GetComponent<MeshFilter>().sharedMesh.bounds.size;
            float g = prendida ? 9f : -9f;
            return b.x < b.z ? Quaternion.Euler(0, 0, g) : Quaternion.Euler(g, 0, 0);
        }

        public override string Accion => Luz ? "Apagar la luz" : "Prender la luz";
        public override string Accion2 => !HayVentilador ? null : Aire ? "Apagar el ventilador" : "Prender el ventilador";
        public override Gesto Gesto => Gesto.Presionar;
        public override Gesto Gesto2 => Gesto.Presionar;
        public override void Usar(Manos manos) => Cambiar(sinLuz, "luz", Luz);
        public override void Usar2(Manos manos) { if (HayVentilador) Cambiar(sinAire, "ventilador", Aire); }

        /// Lo prende alguien más.
        public static void Prender(string sala) { if (sinAire.Remove(sala) && De(sala) is { } a) a.Aplicar(); }

        /// ¿Está prendido el ventilador de ese cuarto?
        public static bool AireDe(string sala) => !sinAire.Contains(sala);

        void Cambiar(HashSet<string> apagados, string que, bool estaba)
        {
            if (que == "ventilador" && !estaba && habia && Trampas.I != null && !Trampas.I.PrenderVentilador(sala)) return;
            if (!apagados.Remove(sala)) apagados.Add(sala);
            Aplicar();
            if (!habia) Hud.I?.Aviso("No hay corriente: la cortaron en el tablero.");
            AudioSource.PlayClipAtPoint(Sonidos.Interruptor(), transform.position, 0.6f);
            if (que == "luz" && estaba) Comentarios.Decir("luz", transform.position, 9f);
            Debug.Log($"[NBP] apagador {sala}: {que} {(estaba ? "apagado" : "prendido")}");
        }
    }
}
