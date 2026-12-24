using System.Collections;
using System.Linq;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Nbp
{
    /// <summary>
    /// Carga por zonas: cada edificio (biblioteca, baños, salones, alberca, administración) es una escena aditiva
    /// que se carga al acercarse y se descarga al alejarse. El patio siempre está cargado.
    /// También dice en qué sala está la maestra (para el letrero en pantalla, la luz y el sonido ambiental).
    /// </summary>
    public class GestorZonas : MonoBehaviour
    {
        public static GestorZonas I { get; private set; }

        [System.Serializable]
        public class Zona
        {
            public string id;
            public string escena;
            public RectZona rect;
            [Tooltip("Modelo simple que se ve de lejos y se esconde cuando la zona está cargada (opcional)")]
            public GameObject cascaron;
            [System.NonSerialized] public bool cargada, ocupada;
        }

        [System.Serializable]
        public class Sala
        {
            public string id;
            public string nombre;
            [Tooltip("Zona a la que pertenece (vacío = al aire libre)")]
            public string zona;
            public RectZona rect;
        }

        public Transform jugador;
        public Zona[] zonas;
        public Sala[] salas;
        public float radioCarga = 7f;
        public float radioDescarga = 11f;

        public Sala SalaActual { get; private set; }
        /// Zona del edificio donde está la maestra; null si está al aire libre.
        public string ZonaActual => SalaActual?.zona is { Length: > 0 } z ? z : null;
        public bool EnInterior => ZonaActual != null;
        public bool Ocupado => zonas.Any(z => z.ocupada);

        readonly System.Collections.Generic.HashSet<string> retenidas = new();
        /// Mantiene cargada una zona aunque la maestra esté lejos (se ve por las cámaras).
        public void Retener(string id, bool si) { if (si) retenidas.Add(id); else retenidas.Remove(id); }

        RectZona[] rectsSalas;
        float revisar;

        void Awake()
        {
            I = this;
            rectsSalas = salas.Select(s => s.rect).ToArray();
            Application.backgroundLoadingPriority = ThreadPriority.Low;   // reparte la carga en varios cuadros
        }

        void Start()
        {
            if (jugador == null && ControladorPrimeraPersona.I != null) jugador = ControladorPrimeraPersona.I.transform;
            Revisar();
        }

        void Update()
        {
            revisar -= Time.unscaledDeltaTime;
            if (revisar > 0) return;
            revisar = 0.2f;
            Revisar();
        }

        /// Revisa ya (después de teletransportar a la maestra no hay que esperar).
        public void Revisar()
        {
            if (jugador == null) return;
            var p = new Vector2(jugador.position.x, jugador.position.z);
            foreach (var z in zonas)
            {
                if (z.ocupada) continue;
                switch (Zonas.Decidir(retenidas.Contains(z.id) ? 0f : z.rect.Distancia(p), z.cargada, radioCarga, radioDescarga))
                {
                    case AccionZona.Cargar: StartCoroutine(Cargar(z)); break;
                    case AccionZona.Descargar: StartCoroutine(Descargar(z)); break;
                }
            }

            int i = Zonas.SalaEn(rectsSalas, p);
            var sala = i >= 0 ? salas[i] : null;
            if (sala != SalaActual)
            {
                SalaActual = sala;
                if (sala != null) Hud.I?.Lugar(sala.nombre);
            }
        }

        /// Sala donde cae un punto; null si es afuera de todas.
        public Sala SalaEn(Vector3 p)
        {
            int i = Zonas.SalaEn(rectsSalas, new Vector2(p.x, p.z));
            return i >= 0 ? salas[i] : null;
        }

        /// Edificio donde cae un punto; vacío si es afuera.
        public string ZonaEn(Vector3 p)
        {
            if (SalaEn(p) is { } s && string.IsNullOrEmpty(s.zona)) return "";       // la alberca está en escuadra: en el hueco hay patio
            foreach (var z in zonas) if (z.rect.Distancia(new Vector2(p.x, p.z)) <= 0.001f) return z.id;
            return "";
        }

        public bool Cargada(string id) => zonas.Any(z => z.id == id && z.cargada && !z.ocupada);

        IEnumerator Cargar(Zona z)
        {
            z.ocupada = true;
            float t = Time.realtimeSinceStartup;
            var op = SceneManager.LoadSceneAsync(z.escena, LoadSceneMode.Additive);
            while (!op.isDone) yield return null;
            if (z.cascaron != null) z.cascaron.SetActive(false);
            z.cargada = true;
            z.ocupada = false;
            Debug.Log($"[NBP] zona: cargada «{z.id}» en {(Time.realtimeSinceStartup - t) * 1000f:F0} ms");
        }

        IEnumerator Descargar(Zona z)
        {
            z.ocupada = true;
            if (z.cascaron != null) z.cascaron.SetActive(true);
            var op = SceneManager.UnloadSceneAsync(z.escena);
            while (op != null && !op.isDone) yield return null;
            z.cargada = false;
            z.ocupada = false;
            Debug.Log($"[NBP] zona: descargada «{z.id}»");
        }

        public string ZonasCargadas => string.Join(", ", zonas.Where(z => z.cargada).Select(z => z.id));
    }
}
