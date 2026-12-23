using System.Collections.Generic;
using UnityEngine;

namespace Nbp
{
    /// <summary>Qué tan rápido la delatan las manos sucias (sin escena, para probarlo).</summary>
    public static class Delacion
    {
        /// Menos que esto no se nota.
        public const float SeNota = 0.08f;
        public const float AlcanceVista = 5f;

        /// A más mugre, de más lejos se huele.
        public static float AlcanceOlor(float nivel) => nivel < SeNota ? 0f : Mathf.Lerp(1.6f, 5.5f, Mathf.Clamp01(nivel));

        /// Probabilidad por segundo de que alguien a esa distancia se dé cuenta. Viéndola es mucho más fácil que solo oliéndola.
        public static float PorSegundo(float nivel, float distancia, bool laVe)
        {
            if (nivel < SeNota) return 0f;
            float vista = laVe && distancia < AlcanceVista ? Mathf.Lerp(0.20f, 0.65f, nivel) * (1f - 0.6f * distancia / AlcanceVista) : 0f;
            float huele = AlcanceOlor(nivel), olor = distancia < huele ? 0.22f * nivel * (1f - distancia / huele) : 0f;
            return Mathf.Clamp01(vista + olor);
        }

        /// Lo mismo cuando el cuarto está ocupado según el horario y no hay un personaje de verdad.
        public static float PorSegundo(float nivel, Gente gente) => nivel < SeNota || gente == Gente.Nadie ? 0f : (gente == Gente.SoloNinos ? 0.05f : 0.10f) * (0.4f + nivel);
    }

    /// <summary>
    /// Las manos de la maestra se quedan con lo que embarró: amarillo, café o rojo, según cuánto. Se ve en su mano, apesta, y si alguien se
    /// da cuenta hay queja, aunque lo que dejó fuera anónimo. Se quita lavándose en un lavabo o en la regadera.
    /// </summary>
    public class ManosSucias : MonoBehaviour
    {
        public static ManosSucias I { get; private set; }

        [Tooltip("Amarillo, café y rojo: recorte de manchas; el nivel mueve cuánto se cubre")]
        public Material[] materiales;

        readonly float[] nivel = new float[3];
        readonly float[] visto = new float[3];
        readonly Renderer[] capas = new Renderer[3];
        MaterialPropertyBlock bloque;
        readonly System.Random azar = new(System.Environment.TickCount + 41);
        readonly List<Personaje> gente = new();
        float revisar, buscar, calma;
        float lavando;
        bool avisoOlor, delatada;

        public static float Nivel => I == null ? 0f : Mathf.Max(I.nivel[0], I.nivel[1], I.nivel[2]);
        public static bool Hay => Nivel >= Delacion.SeNota;
        public bool LavandoSe => lavando > 0f;
        public int VecesDelatada { get; private set; }
        public float De(EstadoPapel e) => nivel[Indice(e)];

        static int Indice(EstadoPapel e) => e switch { EstadoPapel.Popo => 1, EstadoPapel.Rojo => 2, _ => 0 };

        public static string Colores
        {
            get
            {
                if (I == null) return "";
                var c = new List<string>();
                if (I.nivel[0] >= Delacion.SeNota) c.Add("pipí");
                if (I.nivel[1] >= Delacion.SeNota) c.Add("popó");
                if (I.nivel[2] >= Delacion.SeNota) c.Add("rojo");
                return c.Count > 1 ? string.Join(", ", c.GetRange(0, c.Count - 1)) + " y " + c[^1] : string.Join("", c);
            }
        }

        void Awake() => I = this;

        /// Embarrar un metro ensucia más o menos un octavo de la mano.
        public const float PorMetro = 0.12f;
        public static void Ensuciar(EstadoPapel con, float cuanto)
        {
            if (I == null || con == EstadoPapel.Limpio || cuanto <= 0f) return;
            int k = Indice(con);
            bool antes = Hay;
            I.nivel[k] = Mathf.Clamp01(I.nivel[k] + cuanto);
            if (!antes && Hay) Debug.Log($"[NBP] manos: sucias de {Colores}");
        }

        public void Lavar()
        {
            if (!Hay || LavandoSe) return;
            lavando = 2.6f;
            Tallarse();
        }

        /// La mano se asoma y talla mientras dure el lavado.
        void Tallarse()
        {
            var c = Manos.I.camara.transform;
            if (ManoMaestra.I != null && ManoMaestra.I.Actual != Gesto.Frotar) ManoMaestra.I.Hacer(Gesto.Frotar, c.position + c.forward * 0.50f - c.up * 0.04f);
        }

        void Update()
        {
            if (lavando > 0f)
            {
                if (lavando > 0.5f) Tallarse();
                lavando -= Time.deltaTime;
                for (int k = 0; k < 3; k++) nivel[k] = Mathf.MoveTowards(nivel[k], 0f, Time.deltaTime / 2.2f);
                if (lavando <= 0f) Limpias();
            }
            for (int k = 0; k < 3; k++) if (Mathf.Abs(visto[k] - nivel[k]) > 0.004f) { visto[k] = Mathf.MoveTowards(visto[k], nivel[k], Time.deltaTime * 0.9f); Pintar(k); }

            revisar -= Time.deltaTime;
            if (revisar > 0f) return;
            revisar = 0.5f;
            if (Hay && !LavandoSe) Oler();
        }

        void Limpias()
        {
            for (int k = 0; k < 3; k++) nivel[k] = 0f;
            avisoOlor = false;
            calma = 0f;
            if (!delatada) VidaMaestra.I?.Expediente.ManosLavadas();
            delatada = false;
            var bolsa = VidaMaestra.I?.Mandado;
            if (bolsa != null && bolsa.jabon > 0)
            {
                bolsa.jabon--;
                VidaMaestra.I.Higiene.perfume = MemoriaPapel.Ahora;      // tapa el olor un rato, como el perfume
                Hud.I?.Aviso($"Manos limpias y con olor a rosas. Jabón para {bolsa.jabon} más.", 2.4f);
            }
            else Hud.I?.Aviso("Manos limpias.", 1.8f);
            Debug.Log("[NBP] manos: limpias");
            if (Consecuencias.Cumplir(Consecuencias.Manos)) Hud.I?.Aviso("Manos limpias. Consecuencia cumplida.");
        }

        // ------------------------------------------------------------ que se vea

        void Pintar(int k)
        {
            if (capas[k] == null)
            {
                var piel = ManoMaestra.I != null ? ManoMaestra.I.Piel : null;
                if (piel == null) return;
                // la misma malla de la mano, con sus huesos, y un material que solo pinta las manchas
                var go = new GameObject("mugre_" + k) { layer = piel.gameObject.layer };
                go.transform.SetParent(piel.transform.parent, false);
                go.transform.SetLocalPositionAndRotation(piel.transform.localPosition, piel.transform.localRotation);
                go.transform.localScale = piel.transform.localScale;
                var r = go.AddComponent<SkinnedMeshRenderer>();
                r.sharedMesh = piel.sharedMesh; r.bones = piel.bones; r.rootBone = piel.rootBone;
                r.updateWhenOffscreen = true;
                r.sharedMaterial = materiales[k];
                r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                capas[k] = r;
                ManoMaestra.I.Agregar(r);
                bloque ??= new MaterialPropertyBlock();
            }
            // conforme baja el corte, crecen las manchas
            bloque.Clear();
            bloque.SetFloat("_Cutoff", Mathf.Lerp(1.01f, 0.36f, Mathf.Pow(visto[k], 0.7f)));
            capas[k].SetPropertyBlock(bloque);
        }

        // ------------------------------------------------------------ que se huela

        void Oler()
        {
            float fuerza = Nivel, sensible = GestorTravesuras.I != null ? GestorTravesuras.I.sensibilidad : 1f;
            if (Time.time < calma) return;
            if (Time.time > buscar) { buscar = Time.time + 3f; gente.Clear(); gente.AddRange(FindObjectsByType<Personaje>()); }
            foreach (var p in gente)
            {
                if (p == null || !p.PuedeNotar) continue;
                float d = Vector3.Distance(p.transform.position, transform.position);
                if (d > 6f) continue;
                bool ve = p.VeAlgo(transform.position + Vector3.up * 1.1f);
                if (azar.NextDouble() >= Delacion.PorSegundo(fuerza, d, ve) * 0.5f * sensible) continue;
                p.NotarManos(transform.position);
                Delatar(p.name);
                return;
            }
            var sala = GestorZonas.I != null ? GestorZonas.I.SalaActual : null;
            if (sala?.id is "biblioteca" or "direccion" || Personaje.HayAlguienCon(transform.position)) return;       // ahí hay alguien de verdad
            var g = Ocupacion.Ahora(sala?.id);
            if (azar.NextDouble() < Delacion.PorSegundo(fuerza, g) * 0.5f * sensible) { Delatar(sala?.nombre ?? "el patio"); return; }
            if (!avisoOlor && fuerza > 0.45f) { avisoOlor = true; Hud.I?.Aviso("Las manos te apestan. Lávatelas antes de que alguien se dé cuenta."); }
        }

        void Delatar(string quien)
        {
            VecesDelatada++;
            delatada = true;
            calma = Time.time + 60f;                                              // no la acusan a cada paso
            Debug.Log($"[NBP] manos: la delataron ({quien}) · {Colores} · nivel {Nivel:F2}");
            Hud.I?.Aviso($"¡Se dieron cuenta de tus manos! ({Colores})");
            Quejas.Levantar(Motivo.Manos, "las manos", "");
        }
    }
}
