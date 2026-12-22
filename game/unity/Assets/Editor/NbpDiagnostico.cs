// Renderiza las vistas del recorrido en la Mac, sin compilar ni teléfono: game/unity/nbp.sh previa [filtro]
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace Nbp.EditorTools
{
    public static class NbpDiagnostico
    {
        const string Salida = "Builds/previa";

        /// Acercamientos para revisar muebles (coordenadas de kinder.py: x este, y arriba, z sur): dónde se para la cámara y a dónde mira.
        static readonly (string nombre, Vector3 ojo, Vector3 mira)[] Detalles =
        {
            ("d_inodoro_ninas", new(19.20f, 1.35f, 20.65f), new(19.20f, 0.3f, 19.75f)),
            ("d_inodoro_maestras", new(23.55f, 1.45f, 20.80f), new(23.20f, 0.35f, 19.75f)),
            ("d_papel", new(19.02f, 0.95f, 20.35f), new(19.60f, 0.55f, 20.08f)),
            ("d_lavabo_ninas", new(21.55f, 1.2f, 22.45f), new(22.35f, 0.6f, 22.05f)),
            ("d_lavabo_maestras", new(25.55f, 1.5f, 22.45f), new(26.35f, 0.85f, 22.05f)),
            ("d_bano_biblioteca", new(-23.85f, 1.6f, -2.4f), new(-25.3f, 0.6f, -3.7f)),
            ("d_pc_publico", new(-16.35f, 1.6f, -4.05f), new(-15.95f, 1.2f, -5.05f)),
            ("d_pc_mostrador", new(-15.5f, 1.6f, -6.1f), new(-15.95f, 1.15f, -5.05f)),
            ("d_puerta_salon", new(-25.5f, 1.5f, 7.5f), new(-25.93f, 1.1f, 6.0f)),
            ("d_puerta_clave", new(-29.4f, 1.6f, 20.2f), new(-27.6f, 1.1f, 21.6f)),
            ("d_puerta_biblioteca", new(-20f, 1.5f, -4.0f), new(-20f, 1.05f, -2.0f)),
            ("d_puerta_bano", new(-22.0f, 1.5f, -3.3f), new(-23.6f, 1.05f, -3.3f)),
            ("d_timbre", new(12.9f, 1.5f, 11.3f), new(13.9f, 1.2f, 11.1f)),
            ("d_campana", new(4.0f, 1.62f, 4.6f), new(4.0f, 2.1f, 2.6f)),
            ("d_estantes", new(-21.4f, 1.62f, -9.2f), new(-19.4f, 1.3f, -13.5f)),
        };

        public static void Previa()
        {
            var args = System.Environment.GetCommandLineArgs();
            int i = System.Array.IndexOf(args, "-nbpVistas");
            var filtro = i >= 0 && i + 1 < args.Length ? args[i + 1].Split(',').Where(x => x.Length > 0 && x[0] != '-').ToArray() : new string[0];
            Directory.CreateDirectory(Salida);

            EditorSceneManager.OpenScene(NbpKinder.Principal, OpenSceneMode.Single);
            foreach (var s in EditorBuildSettings.scenes.Skip(1)) EditorSceneManager.OpenScene(s.path, OpenSceneMode.Additive);
            var ciclo = Object.FindAnyObjectByType<CicloDiaNoche>();
            var prueba = Object.FindAnyObjectByType<PruebaAutomatica>();
            var cam = ciclo.camara;
            cam.transform.SetParent(null);
            var mano = cam.GetComponentInChildren<ManoMaestra>(true);
            mano.gameObject.SetActive(false);
            var rt = new RenderTexture(1200, 540, 24, RenderTextureFormat.ARGB32) { antiAliasing = 2 };
            RenderSettings.ambientMode = AmbientMode.Trilight;
            var tomas = prueba.vistas.Select((v, k) => (n: v.name.Substring("vista_".Length), ojo: v.position + Vector3.up * 1.62f, mira: prueba.mirar[k].position))
                .Concat(Detalles.Select(d => (n: d.nombre, ojo: Unity(d.ojo), mira: Unity(d.mira))));
            foreach (var (n, ojo, mira) in tomas.Concat(TomasActuadas(mano)))
            {
                if (filtro.Length > 0 && !filtro.Any(n.Contains)) { continue; }
                float h = n.Contains("noche") ? 21f : 10f, luz = Sol.Luz(h);
                bool dentro = !new[] { "entrada", "patio", "juegos", "pasillo", "noche", "explanada", "jardin", "afuera", "sentencias", "clave", "Teclear" }.Any(n.Contains);
                ciclo.sol.transform.rotation = luz > 0.1f ? Quaternion.Euler(Sol.Elevacion(h), Sol.Azimut(h), 0) : Quaternion.Euler(55, 35, 0);
                ciclo.sol.intensity = luz > 0.1f ? 1.25f : 0.22f;
                CicloDiaNoche.Ambiente(luz, 0f, dentro);
                cam.transform.position = ojo;
                cam.transform.LookAt(mira);
                Actuar(n, mano);
                var pedido = new UniversalRenderPipeline.SingleCameraRequest { destination = rt };
                RenderPipeline.SubmitRenderRequest(cam, pedido);
                RenderPipeline.SubmitRenderRequest(cam, pedido);
                RenderTexture.active = rt;
                var tex = new Texture2D(rt.width, rt.height, TextureFormat.RGB24, false);
                tex.ReadPixels(new Rect(0, 0, rt.width, rt.height), 0, 0);
                File.WriteAllBytes($"{Salida}/{n}.jpg", tex.EncodeToJPG(88));
                Debug.Log($"[NBP] previa {n}");
            }
        }

        /// Tomas con alguien en pose: la cara de asco, agachada, y un momento de cada gesto de la mano.
        static (string n, Vector3 ojo, Vector3 mira)[] TomasActuadas(ManoMaestra mano)
        {
            Object.FindAnyObjectByType<Intendenta>().transform.position = new Vector3(24.6f, 0.03f, -22.5f);   // en el baño, para verla bien
            Vector3 iv = Object.FindAnyObjectByType<Ivette>().transform.position, inte = Object.FindAnyObjectByType<Intendenta>().transform.position;
            return new[]
            {
                ("a_asco_ivette", iv + new Vector3(0.35f, 1.5f, -1.15f), iv + Vector3.up * 1.42f),
                ("a_asco_intendenta", inte + new Vector3(0.3f, 1.42f, -1.1f), inte + Vector3.up * 1.32f),
                ("a_limpiar_intendenta", inte + new Vector3(1.6f, 1.3f, -0.9f), inte + Vector3.up * 0.75f),
                ("m_JalarPalanca", Unity(new(19.15f, 1.45f, 20.45f)), Unity(new(19.04f, 0.6f, 19.60f))),
                ("m_Desenrollar", Unity(new(19.10f, 1.25f, 20.50f)), Unity(new(19.58f, 0.6f, 20.15f))),
                ("m_Cortar", Unity(new(19.10f, 1.25f, 20.50f)), Unity(new(19.58f, 0.6f, 20.15f))),
                ("m_Teclear", Unity(new(-28.4f, 1.5f, 21.9f)), Unity(new(-27.74f, 1.3f, 21.98f))),
                ("m_AbrirPuerta", Unity(new(-22.8f, 1.5f, -3.1f)), Unity(new(-23.6f, 1.05f, -3.05f))),
                ("m_Presionar", Unity(new(13.25f, 1.5f, 11.0f)), Unity(new(13.88f, 1.13f, 11.1f))),
                ("m_Lanzar", Unity(new(20.20f, 1.62f, 23.40f)), Unity(new(20.60f, 1.2f, 20.80f))),
            };
        }

        static GameObject utileria;

        static void Actuar(string n, ManoMaestra mano)
        {
            if (utileria != null) Object.DestroyImmediate(utileria);
            mano.gameObject.SetActive(n.StartsWith("m_"));
            if (n == "a_asco_ivette") Object.FindAnyObjectByType<Ivette>().Posar(1f);
            if (n == "a_asco_intendenta") Object.FindAnyObjectByType<Intendenta>().Posar(1f);
            if (n == "a_limpiar_intendenta") Object.FindAnyObjectByType<Intendenta>().Posar(0.4f, 1f);
            if (n.StartsWith("m_") && System.Enum.TryParse<Gesto>(n.Substring(2), out var g))
                mano.Posar(g, g == Gesto.Lanzar ? 0.6f : 0.5f, mano.transform.position + mano.transform.forward * 0.6f);
            // el papel solo existe jugando: aquí se dibuja una tira regada y unos pedazos en cada estado
            if (n is not ("m_Desenrollar" or "04_banos_ninas" or "d_bano_biblioteca" or "d_papel")) return;
            utileria = new GameObject("utileria");
            var mats = NbpKinder.MaterialesDePapel();
            foreach (var r in Object.FindObjectsByType<RolloPapel>())
            {
                float largo = r.name == "papel_ninas_0" ? 6f : r.name == "papel_biblioteca_0" ? 3.2f : 0.14f;
                Papel(CintaPapel.Tira(largo, r.afuera * 0.055f, 0.032f - r.transform.position.y, Vector3.forward, r.afuera, r.direccion, r.alcance), r.transform.position, mats.limpio);
            }
            float x = 20f;
            foreach (var (m, l) in new[] { (mats.limpio, 0.6f), (mats.limpio, 2.4f), (mats.mojado, 1.2f), (mats.pipi, 1.2f), (mats.popo, 1.2f) })
                Papel(CintaPapel.Monton(l, (int)(x * 10)), Unity(new(x += 0.42f, 0.031f, 21.45f)), m);
        }

        static void Papel(System.Collections.Generic.List<CintaPapel.Punto> puntos, Vector3 donde, Material m)
        {
            var go = new GameObject("papel", typeof(MeshFilter), typeof(MeshRenderer));
            go.transform.SetParent(utileria.transform);
            go.transform.position = donde;
            var malla = new Mesh();
            CintaPapel.Malla(malla, puntos);
            go.GetComponent<MeshFilter>().sharedMesh = malla;
            go.GetComponent<MeshRenderer>().sharedMaterial = m;
        }

        /// De coordenadas de kinder.py a Unity (el sur de Blender es -z en Unity).
        static Vector3 Unity(Vector3 p) => new(p.x, p.y, -p.z);

        /// Abre cada puerta poco a poco y reporta contra qué mueble o muro choca: game/unity/nbp.sh puertas
        public static void Puertas()
        {
            EditorSceneManager.OpenScene(NbpKinder.Principal, OpenSceneMode.Single);
            foreach (var s in EditorBuildSettings.scenes.Skip(1)) EditorSceneManager.OpenScene(s.path, OpenSceneMode.Additive);
            int malas = 0;
            var puertas = Object.FindObjectsByType<Puerta>().OrderBy(p => p.name).ToArray();
            foreach (var p in puertas)
            {
                var inicial = p.transform.localRotation;
                var malla = p.GetComponent<MeshFilter>().sharedMesh.bounds;
                bool enX = malla.size.x > malla.size.z;
                // solo la hoja: sin los 12 cm junto a la bisagra (ahí siempre toca su marco) ni el filo de abajo
                var medio = malla.extents;
                var centro = malla.center;
                if (enX) { medio.x -= 0.06f; centro.x += Mathf.Sign(malla.center.x) * 0.06f; medio.z = 0.012f; centro.z = 0; }
                else { medio.z -= 0.06f; centro.z += Mathf.Sign(malla.center.z) * 0.06f; medio.x = 0.012f; centro.x = 0; }
                medio.y -= 0.05f;
                string choque = null;
                for (float a = 10f; a <= Mathf.Abs(p.anguloAbierta) && choque == null; a += 5f)
                {
                    p.transform.localRotation = inicial * Quaternion.Euler(0, Mathf.Sign(p.anguloAbierta) * a, 0);
                    Physics.SyncTransforms();
                    foreach (var c in Physics.OverlapBox(p.transform.TransformPoint(centro), medio, p.transform.rotation, ~0, QueryTriggerInteraction.Ignore))
                        if (!c.transform.IsChildOf(p.transform) && c.GetComponentInParent<Puerta>() == null && c.GetComponentInParent<Personaje>() == null) { choque = $"{c.name} a los {a:F0}°"; break; }
                }
                p.transform.localRotation = inicial;
                Physics.SyncTransforms();
                if (choque != null) malas++;
                Debug.Log($"[NBP] puerta {p.name}: {(choque == null ? "abre libre" : "CHOCA con " + choque)}");
            }
            Debug.Log($"[NBP] puertas: {puertas.Length - malas} de {puertas.Length} abren sin chocar");
        }
    }
}
