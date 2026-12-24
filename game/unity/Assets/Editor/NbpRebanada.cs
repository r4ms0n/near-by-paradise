// Arma la zona de la biblioteca por código (reproducible; no se edita a mano). La llama NbpKinder.Crear,
// que arma todo el kinder: game/unity/nbp.sh escena
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;

namespace Nbp.EditorTools
{
    public static class NbpRebanada
    {
        public const string Escena = "Assets/Scenes/Zonas/Biblioteca.unity";
        public const string Mats = "Assets/Settings/Juego";
        static GameObject biblioteca;

        /// Arma la biblioteca como zona del kinder: solo su contenido (modelo, Ivette, puertas, grifo, TV, objetos).
        /// La maestra, la luz, la interfaz y los sistemas viven en la escena principal (NbpKinder).
        public static string CrearZona()
        {
            Directory.CreateDirectory(Mats);
            Directory.CreateDirectory(Path.GetDirectoryName(Escena));
            // ---------------------------------------------------------- modelo (Blender ya lo pone en su lugar del kinder)
            biblioteca = NbpKinder.Nueva("kinder_biblioteca");

            // ---------------------------------------------------------- Ivette (persona realista de MPFB2)
            var rosi = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Modelos/Personajes/ivette.fbx"));
            rosi.name = "Ivette";
            var npc = T("npc_bibliotecaria").position;
            rosi.transform.position = new Vector3(npc.x, 0f, npc.z);   // en el piso (la tarima era solo de la demo web)
            var cap = rosi.AddComponent<CapsuleCollider>();
            cap.center = new Vector3(0, 0.85f, 0); cap.height = 1.7f; cap.radius = 0.3f;
            rosi.AddComponent<Testigo>();
            var r0 = rosi.AddComponent<Ivette>();
            rosi.AddComponent<DisculpaIvette>();
            r0.ruta = Enumerable.Range(0, 6).Select(i => T($"ruta_rosi_{i}")).ToArray();
            r0.voces = NbpKinder.Voces("ivette");
            r0.jugador = null;   // se busca al arrancar: la maestra está en la escena principal

            // ---------------------------------------------------------- puertas (abren hacia su punto «_dentro»)
            NbpKinder.PuertaHacia(T("puerta_entrada_L"), "la puerta");
            NbpKinder.PuertaHacia(T("puerta_entrada_R"), "la puerta");
            NbpKinder.PuertaHacia(T("puerta_bano"), "la puerta del baño");
            NbpKinder.PuertaHacia(T("puerta_ivette"), "la puertita de Ivette", grados: 85f);
            NbpKinder.Ambientar();

            // ---------------------------------------------------------- grifo (travesura) y TV
            var grifoGo = T("grifo_bano").gameObject;
            var grifo = grifoGo.AddComponent<Grifo>();
            grifo.salidaAgua = T("salida_agua");
            grifo.puntoCharco = T("punto_charco");
            grifo.materialAgua = Lit("Agua", "#7CC8F8", 0.72f, 0.95f);
            grifo.materialChorro = NbpKinder.AguaCorriente();
            var apuntar = grifoGo.AddComponent<BoxCollider>();   // más fácil de apuntar que la llave sola
            apuntar.center = new Vector3(0.12f, 0.1f, 0); apuntar.size = new Vector3(0.5f, 0.35f, 0.6f);

            // el inodoro, el papel y el bote del baño de la biblioteca también se usan
            NbpKinder.PapelDeZona("biblioteca", pasaLaIntendenta: false);
            NbpKinder.Reflejar(T("bespejo"), Vector3.right);
            NbpKinder.Wc(T("inodoro_biblioteca_0"), grifo.materialAgua, "biblioteca");
            NbpKinder.Papel(T("papel_biblioteca_0"), "biblioteca", Vector3.right, new Vector3(1f, 0, -0.1f), 1.5f);
            NbpKinder.Bote(T("basura_biblioteca"), 0.125f, 0.38f);

            var tv = T("tv_pantalla").gameObject.AddComponent<Television>();
            tv.materialPantalla = Unlit("Pantalla TV");
            NbpKinder.Dvds();

            // ---------------------------------------------------------- objetos con física
            var rebote = Rebote();
            string[] colores = { "#3DA5F5", "#FFC93C", "#FF6B6B", "#5BC17F", "#A78BFA", "#FF9F45" };
            var p = T("spawn_pelotas").position;
            for (int i = 0; i < 6; i++)
                Objeto($"Pelota_{i}", PrimitiveType.Sphere, p + new Vector3((i % 3) * 0.45f, 0.1f + i / 3 * 0.4f, (i / 3) * 0.4f), Vector3.one * (0.24f + i % 2 * 0.06f),
                    colores[i], "la pelota", 0.25f, rebote);
            Suelto("objeto_libro_", 6, 0.3f, "el libro");
            Suelto("objeto_cojin_", 3, 0.4f, "el cojín");
            for (int i = 0; i < 2; i++)
            {
                var brazos = T($"gira_torniquete_{i}").gameObject;
                foreach (var c in brazos.GetComponents<Collider>()) Object.DestroyImmediate(c);      // se pasa empujando: no detiene a nadie
                brazos.AddComponent<Torniquete>();
            }

            return NbpKinder.GuardarZona(Escena);
        }

        /// Lo que Blender ya modeló con su forma y aquí se vuelve cosa que se toma y se avienta.
        static void Suelto(string prefijo, int cuantos, float masa, string etiqueta)
        {
            for (int i = 0; i < cuantos; i++)
            {
                var go = T(prefijo + i).gameObject;
                var rb = NbpKinder.Cuerpo(go, masa);
                rb.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;
                rb.interpolation = RigidbodyInterpolation.Interpolate;
                var b = go.GetComponent<MeshFilter>().sharedMesh.bounds;
                var caja = go.AddComponent<BoxCollider>();
                caja.center = b.center;
                caja.size = b.size * 0.97f;
                go.AddComponent<Agarrable>().nombre = etiqueta;
            }
        }

        public static PhysicsMaterial Rebote()
        {
            var ruta = $"{Mats}/Rebote.physicMaterial";
            var existente = AssetDatabase.LoadAssetAtPath<PhysicsMaterial>(ruta);
            if (existente != null) return existente;
            var rebote = new PhysicsMaterial("Rebote") { bounciness = 0.65f, bounceCombine = PhysicsMaterialCombine.Maximum, dynamicFriction = 0.4f };
            AssetDatabase.CreateAsset(rebote, ruta);
            return rebote;
        }

        static Transform T(string nombre)
        {
            var t = biblioteca.GetComponentsInChildren<Transform>(true).FirstOrDefault(x => x.name == nombre);
            if (t == null) throw new System.Exception($"No encontré «{nombre}» en el modelo de Blender");
            return t;
        }

        public static GameObject Objeto(string nombre, PrimitiveType tipo, Vector3 pos, Vector3 escala, string color, string etiqueta, float masa, PhysicsMaterial material)
        {
            var go = GameObject.CreatePrimitive(tipo);
            go.name = nombre;
            go.transform.position = pos;
            go.transform.localScale = escala;
            go.GetComponent<Renderer>().sharedMaterial = Lit($"Objeto-{color.TrimStart('#')}", color, 1f, 0.35f);
            if (tipo == PrimitiveType.Cylinder)
            {
                // el cilindro primitivo trae cápsula: para la cubeta va mejor una malla convexa
                Object.DestroyImmediate(go.GetComponent<Collider>());
                go.AddComponent<MeshCollider>().convex = true;
            }
            if (material != null) go.GetComponent<Collider>().sharedMaterial = material;
            var rb = go.AddComponent<Rigidbody>();
            rb.mass = masa;
            rb.interpolation = RigidbodyInterpolation.Interpolate;
            rb.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;
            rb.angularDamping = tipo == PrimitiveType.Sphere ? 0.6f : 0.2f;   // que las pelotas no rueden para siempre
            go.AddComponent<Agarrable>().nombre = etiqueta;
            return go;
        }

        public static Material Lit(string nombre, string hex, float alpha, float suavidad)
        {
            var ruta = $"{Mats}/{nombre}.mat";
            var existente = AssetDatabase.LoadAssetAtPath<Material>(ruta);
            if (existente != null) return existente;
            var m = new Material(Shader.Find("Universal Render Pipeline/Lit"));
            ColorUtility.TryParseHtmlString(hex, out var c);
            c.a = alpha;
            m.SetColor("_BaseColor", c);
            m.SetFloat("_Smoothness", suavidad);
            if (alpha < 1f)
            {
                m.SetFloat("_Surface", 1);
                m.SetFloat("_Blend", 0);
                m.SetOverrideTag("RenderType", "Transparent");
                m.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha);
                m.SetFloat("_DstBlend", (float)BlendMode.OneMinusSrcAlpha);
                m.SetFloat("_ZWrite", 0);
                m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
                m.renderQueue = (int)RenderQueue.Transparent;
            }
            AssetDatabase.CreateAsset(m, ruta);
            return m;
        }

        public static Material Unlit(string nombre)
        {
            var ruta = $"{Mats}/{nombre}.mat";
            var existente = AssetDatabase.LoadAssetAtPath<Material>(ruta);
            if (existente != null) return existente;
            var m = new Material(Shader.Find("Universal Render Pipeline/Unlit"));
            AssetDatabase.CreateAsset(m, ruta);
            return m;
        }
    }
}
