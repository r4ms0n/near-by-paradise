using System.Collections.Generic;
using UnityEngine;

namespace Nbp
{
    /// <summary>
    /// Apagador de un cuarto: una tecla para la luz y, si hay, otra para el ventilador. La luz de los cuartos viene horneada, así que
    /// apagarla oscurece las piezas fijas de ese cuarto (Blender las exporta aparte: «static_material__cuarto»). De día queda la claridad
    /// de las ventanas; de noche, casi nada. Se acuerda de cómo lo dejaste aunque la zona se descargue.
    /// </summary>
    public class Apagador : Interactuable
    {
        static readonly List<Apagador> todos = new();
        static readonly HashSet<string> sinLuz = new(), sinAire = new();

        public string sala;
        public RectZona rect;
        public Renderer[] piezas, lamparas;
        public Material tuboApagado;
        public LuzParpadeante[] tubos;
        public Ventilador[] ventiladores;
        public Transform teclaLuz, teclaVentilador;

        MaterialPropertyBlock bloque;
        Material[] tubosPrendidos;
        Quaternion reposoLuz, reposoVentilador;
        /// Cuánta luz queda en el cuarto: 1 = prendida.
        public float Nivel { get; private set; } = 1f;
        public bool Luz => !sinLuz.Contains(sala);
        public bool Aire => !sinAire.Contains(sala);
        /// La que da la caseta de máquinas. El apagador puede estar arriba y aun así no haber luz.
        bool Corriente => Energia.HayEn(transform.position);
        bool Alumbra => Luz && Corriente;
        bool habia = true;
        bool HayVentilador => ventiladores != null && ventiladores.Length > 0;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void Olvidar() { todos.Clear(); sinLuz.Clear(); sinAire.Clear(); }

        /// Lo que entra por las ventanas con la lámpara apagada (luzDeDia de 0 a 1).
        public static float Penumbra(float luzDeDia) => Mathf.Lerp(0.07f, 0.40f, Mathf.Clamp01(luzDeDia));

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

        /// Luz de ese cuarto por su nombre; 1 si no está cargado.
        public static float NivelDe(string sala) { foreach (var a in todos) if (a.sala == sala) return a.Nivel; return 1f; }

        void OnEnable() => todos.Add(this);
        void OnDisable() => todos.Remove(this);

        void Start()
        {
            bloque = new MaterialPropertyBlock();
            tubosPrendidos = System.Array.ConvertAll(lamparas, r => r.sharedMaterial);
            if (teclaLuz) reposoLuz = teclaLuz.localRotation;
            if (teclaVentilador) reposoVentilador = teclaVentilador.localRotation;
            Aplicar();
            Nivel = Meta;
            Pintar();
        }

        static float LuzDeDia => CicloDiaNoche.I != null && CicloDiaNoche.I.Reloj != null ? Sol.Luz(CicloDiaNoche.I.Reloj.Hora) : 1f;
        float Meta => Alumbra ? 1f : Penumbra(LuzDeDia);

        void Update()
        {
            if (Corriente != habia) Aplicar();
            float meta = Meta;
            if (Mathf.Abs(meta - Nivel) < 0.004f) return;
            Nivel = Mathf.MoveTowards(Nivel, meta, Time.deltaTime * 5f);
            Pintar();
        }

        void Pintar()
        {
            foreach (var r in piezas)
            {
                if (r == null) continue;
                if (Nivel > 0.996f) { r.SetPropertyBlock(null); continue; }
                var m = r.sharedMaterial;
                if (m == null || !m.HasProperty("_BaseColor")) continue;
                var c = m.GetColor("_BaseColor");
                bloque.Clear();
                bloque.SetColor("_BaseColor", new Color(c.r * Nivel, c.g * Nivel, c.b * Nivel, c.a));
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

        void Cambiar(HashSet<string> apagados, string que, bool estaba)
        {
            if (!apagados.Remove(sala)) apagados.Add(sala);
            Aplicar();
            if (!habia) Hud.I?.Aviso("No hay corriente: la cortaron en el tablero.");
            AudioSource.PlayClipAtPoint(Sonidos.Interruptor(), transform.position, 0.6f);
            Debug.Log($"[NBP] apagador {sala}: {que} {(estaba ? "apagado" : "prendido")}");
        }
    }
}
