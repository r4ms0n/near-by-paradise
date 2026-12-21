// Arma todo el kinder por código (reproducible; no se edita a mano):
//   game/unity/nbp.sh escena
// Crea la escena principal (patio, maestra, sistemas, interfaz) y una escena aditiva por zona
// (biblioteca, baños, salones, alberca, administración), y las deja en la lista de compilación.
// Antes hay que exportar los modelos: python3 game/blender/build_all.py
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace Nbp.EditorTools
{
    public static class NbpKinder
    {
        public const string Principal = "Assets/Scenes/Kinder.unity";
        const string Zonas = "Assets/Scenes/Zonas";
        const string Mats = NbpRebanada.Mats;
        static GameObject modelo;

        /// Lo que no proyecta sombra: pisos, techos, lámparas, vidrios… (menos trabajo para el teléfono).
        static readonly Regex SinSombra = new("^static_(techo$|cielo_raso|lampara|pasto|terreno|camino|piso|azulejo|arena|farol_luz|alfombra|hule|agua|lambrin|vidrio|teclado|plaza)|^tv_|^agua_");

        static readonly Dictionary<string, (string nombre, string zona)> Salas = new()
        {
            ["patio_juegos"] = ("Patio de juegos", ""),
            ["jardin"] = ("Jardín de la entrada", ""),
            ["pasillo"] = ("Pasillo del timbre", ""),
            ["biblioteca"] = ("Biblioteca", "biblioteca"),
            ["alberca"] = ("Alberca", "alberca"),
            ["direccion"] = ("Dirección", "administracion"),
            ["audiovisual"] = ("Sala audiovisual", "administracion"),
            ["sentencias"] = ("Cuarto de las sentencias", "administracion"),
            ["intendencia"] = ("Intendencia", "administracion"),
            ["banos_ninos"] = ("Baño de niños", "banos"),
            ["banos_ninas"] = ("Baño de niñas", "banos"),
            ["banos_maestras"] = ("Baño de maestras", "banos"),
            ["salon_1"] = ("Salón 1", "salones"),
            ["salon_2"] = ("Salón 2", "salones"),
            ["salon_3"] = ("Salón 3", "salones"),
        };

        static readonly string[] Colores = { "#3DA5F5", "#FFC93C", "#FF6B6B", "#5BC17F", "#A78BFA", "#FF9F45" };

        public static void Crear()
        {
            Directory.CreateDirectory(Zonas);
            var patio = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Modelos/kinder_patio.fbx");
            if (patio == null) throw new System.Exception("Falta kinder_patio.fbx: corre primero python3 game/blender/build_all.py");
            var ancla = patio.GetComponentsInChildren<Transform>(true).First(t => t.name == "ancla_biblioteca").position;

            var zonas = new Dictionary<string, string>
            {
                ["biblioteca"] = NbpRebanada.CrearZona(ancla),
                ["banos"] = CrearBanos(),
                ["salones"] = CrearSalones(),
                ["alberca"] = CrearAlberca(),
                ["administracion"] = CrearAdministracion(),
            };
            CrearPrincipal(zonas);

            // la escena suelta de la rebanada ya vive como zona del kinder
            if (File.Exists("Assets/Scenes/Biblioteca.unity")) AssetDatabase.DeleteAsset("Assets/Scenes/Biblioteca.unity");
            EditorBuildSettings.scenes = new[] { Principal }.Concat(zonas.Values)
                .Select(e => new EditorBuildSettingsScene(e, true)).ToArray();
            AssetDatabase.SaveAssets();
            Debug.Log($"[NBP] Kinder listo: {Principal} + {zonas.Count} zonas");
        }

        // ================================================================ escena principal

        static void CrearPrincipal(Dictionary<string, string> zonas)
        {
            Nueva("kinder_patio");

            var luz = new GameObject("Sol").AddComponent<Light>();
            luz.type = LightType.Directional;
            luz.shadows = LightShadows.Soft;
            luz.shadowStrength = 0.6f;

            // ---------------------------------------------------------- maestra (primera persona)
            var maestra = new GameObject("Maestra");
            maestra.transform.position = T("spawn_jugador").position + Vector3.up * 0.05f;
            var cc = maestra.AddComponent<CharacterController>();
            cc.height = 1.75f; cc.radius = 0.3f; cc.center = new Vector3(0, 0.875f, 0); cc.stepOffset = 0.3f; cc.skinWidth = 0.03f;
            var camGo = new GameObject("Camara") { tag = "MainCamera" };
            camGo.transform.SetParent(maestra.transform, false);
            camGo.transform.localPosition = new Vector3(0, 1.62f, 0);
            var cam = camGo.AddComponent<Camera>();
            cam.nearClipPlane = 0.05f; cam.farClipPlane = 100f; cam.fieldOfView = 62f;
            cam.clearFlags = CameraClearFlags.SolidColor;
            camGo.AddComponent<AudioListener>();
            camGo.AddComponent<UniversalAdditionalCameraData>();
            var control = maestra.AddComponent<ControladorPrimeraPersona>();
            control.camara = camGo.transform;
            var manos = maestra.AddComponent<Manos>();
            manos.camara = cam;
            maestra.AddComponent<Huellas>().materialHuella = NbpRebanada.Lit("Huella", "#24476B", 0.55f, 0.8f);
            maestra.AddComponent<Pasos>();

            // ---------------------------------------------------------- sistemas
            var sistema = new GameObject("Sistema");
            sistema.AddComponent<Entrada>();
            sistema.AddComponent<GestorTravesuras>();
            sistema.AddComponent<CalidadDispositivo>().niveles = new[] { "Bajo", "Medio", "Alto" }
                .Select(n => AssetDatabase.LoadAssetAtPath<UniversalRenderPipelineAsset>($"Assets/Settings/URP-{n}.asset")).ToArray();
            sistema.AddComponent<MedidorFps>();

            var ciclo = sistema.AddComponent<CicloDiaNoche>();
            ciclo.sol = luz;
            ciclo.camara = cam;
            ciclo.faroles = modelo.GetComponentsInChildren<Renderer>().Where(r => r.name == "static_farol_luz").ToArray();
            ciclo.farolApagado = NbpRebanada.Lit("Farol apagado", "#E9E3CF", 1f, 0.3f);
            ciclo.farolEncendido = ColorPlano("Farol encendido", "#FFE9A8");

            var gestor = sistema.AddComponent<GestorZonas>();
            gestor.jugador = maestra.transform;
            gestor.zonas = zonas.Select(z => new GestorZonas.Zona
            {
                id = z.Key, escena = z.Value, rect = Rect("zona_" + z.Key),
                cascaron = z.Key == "biblioteca" ? T("cascaron_biblioteca").gameObject : null,
            }).ToArray();
            gestor.salas = Salas.Select(s => new GestorZonas.Sala { id = s.Key, nombre = s.Value.nombre, zona = s.Value.zona, rect = Rect("sala_" + s.Key) }).ToArray();

            sistema.AddComponent<AmbienteSonoro>();
            var prueba = sistema.AddComponent<PruebaAutomatica>();
            var vistas = Todos("vista_").OrderBy(t => t.name).ToArray();
            prueba.vistas = vistas;
            prueba.mirar = vistas.Select(v => T("mirar_" + v.name.Substring("vista_".Length))).ToArray();

            var hud = new GameObject("Hud").AddComponent<Hud>();
            hud.manos = manos;
            hud.controlador = control;
            new GameObject("EventSystem", typeof(EventSystem), typeof(InputSystemUIInputModule));

            // ---------------------------------------------------------- puertas exteriores, timbre y juegos
            foreach (var t in Todos("puerta_").Where(t => !t.name.EndsWith("_dentro")))
                PuertaHacia(t, "la puerta");
            var timbre = T("timbre").gameObject;
            timbre.AddComponent<Timbre>();
            var zonaTimbre = timbre.AddComponent<BoxCollider>();   // toda la pieza (campana, caja y botón) se puede apuntar
            var bt = timbre.GetComponent<MeshFilter>().sharedMesh.bounds;
            zonaTimbre.isTrigger = true; zonaTimbre.center = bt.center; zonaTimbre.size = bt.size + Vector3.one * 0.12f;

            foreach (var t in Todos("columpio_").Where(t => Regex.IsMatch(t.name, @"^columpio_\d+$")))
            {
                var rb = Cuerpo(t.gameObject, 4f);
                rb.angularDamping = 0.06f;
                var caja = t.gameObject.AddComponent<BoxCollider>();
                caja.center = new Vector3(0, -1.95f, 0); caja.size = new Vector3(0.52f, 0.08f, 0.28f);
                var h = t.gameObject.AddComponent<HingeJoint>();
                h.anchor = Vector3.zero; h.axis = Vector3.right;
                t.gameObject.AddComponent<Columpio>();
            }
            var sube = T("subebaja").gameObject;
            var rs = Cuerpo(sube, 10f);
            rs.angularDamping = 0.3f;
            var bs = sube.AddComponent<BoxCollider>();
            var lim = sube.GetComponent<MeshFilter>().sharedMesh.bounds;
            bs.center = lim.center; bs.size = lim.size;
            var hs = sube.AddComponent<HingeJoint>();
            hs.anchor = Vector3.zero; hs.axis = Vector3.right; hs.useLimits = true;
            hs.limits = new JointLimits { min = -15f, max = 15f, bounciness = 0.1f };
            sube.AddComponent<SubeBaja>();

            var rebote = NbpRebanada.Rebote();
            var p = T("pelotas_patio").position;
            for (int i = 0; i < 4; i++)
                NbpRebanada.Objeto($"Pelota_patio_{i}", PrimitiveType.Sphere, p + new Vector3(i * 0.5f, 0.1f, (i % 2) * 0.4f), Vector3.one * 0.3f, Colores[i], "la pelota", 0.25f, rebote);

            // ---------------------------------------------------------- pasto con volumen
            var pasto = new GameObject("Pasto").AddComponent<Pasto>();
            pasto.materialClaro = Hojas("Pasto hojas", "#7FC862");
            pasto.materialOscuro = Hojas("Pasto hojas oscuro", "#62AF50");
            var campo = Rect("campus");
            pasto.campoMin = campo.min; pasto.campoMax = campo.max;

            // ---------------------------------------------------------- precalentar todos los materiales del juego
            var mats = Directory.GetFiles("Assets/Modelos", "*.fbx").SelectMany(f => AssetDatabase.LoadAllAssetsAtPath(f).OfType<Material>())
                .Concat(Directory.GetFiles(Mats, "*.mat").Select(AssetDatabase.LoadAssetAtPath<Material>))
                .Where(m => m != null).Distinct().ToArray();
            sistema.AddComponent<Precalentador>().materiales = mats;

            Guardar(Principal);
        }

        // ================================================================ zonas

        static string CrearBanos()
        {
            Nueva("kinder_banos");
            var agua = NbpRebanada.Lit("Agua", "#7CC8F8", 0.72f, 0.95f);
            var papel = NbpRebanada.Lit("Papel", "#FFFFFF", 1f, 0.1f);
            foreach (var t in Todos("puerta_cubiculo_").Where(t => !t.name.EndsWith("_dentro"))) PuertaHacia(t, "la puerta del cubículo");
            foreach (var t in Todos("lavabo_"))
            {
                var l = Marcar<Lavabo>(t, Vector3.zero, new Vector3(0.6f, 0.45f, 0.75f));
                l.salida = T("agua_" + t.name.Substring("lavabo_".Length));
                l.materialAgua = agua;
                l.largoChorro = 0.2f;
            }
            foreach (var t in Todos("inodoro_")) Marcar<Inodoro>(t, new Vector3(0, -0.1f, 0), new Vector3(0.5f, 0.6f, 0.7f)).materialAgua = agua;
            foreach (var t in Todos("papel_")) Marcar<Dispensador>(t, Vector3.zero, new Vector3(0.22f, 0.3f, 0.3f)).materialPapel = papel;
            foreach (var t in Todos("basura_")) Marcar<Basurero>(t, new Vector3(0, -0.12f, 0), new Vector3(0.38f, 0.3f, 0.38f));
            return Guardar($"{Zonas}/Banos.unity");
        }

        static string CrearSalones()
        {
            Nueva("kinder_salones");
            foreach (var t in Todos("tv_salon_")) Tele(t);
            var rebote = NbpRebanada.Rebote();
            foreach (var t in Todos("juguetes_salon_"))
            {
                for (int i = 0; i < 4; i++)
                    NbpRebanada.Objeto($"Bloque_{t.name}_{i}", PrimitiveType.Cube, t.position + new Vector3(0, i * 0.2f, (i % 2 - 0.5f) * 0.3f), Vector3.one * 0.17f, Colores[i], "el bloque", 0.15f, null);
                NbpRebanada.Objeto($"Pelota_{t.name}", PrimitiveType.Sphere, t.position + new Vector3(0, 0.1f, 0.9f), Vector3.one * 0.26f, Colores[4], "la pelota", 0.2f, rebote);
            }
            foreach (var t in Todos("crayones_salon_"))
                for (int i = 0; i < 6; i++)
                {
                    var c = NbpRebanada.Objeto($"Crayon_{t.name}_{i}", PrimitiveType.Cylinder, t.position + new Vector3((i - 2.5f) * 0.09f, 0.02f, 0), new Vector3(0.022f, 0.05f, 0.022f), Colores[i], "el crayón", 0.02f, null);
                    c.transform.rotation = Quaternion.Euler(90f, 0, 0);
                }
            return Guardar($"{Zonas}/Salones.unity");
        }

        static string CrearAlberca()
        {
            Nueva("kinder_alberca");
            var agua = T("agua_alberca").gameObject;
            Object.DestroyImmediate(agua.GetComponent<Collider>());   // se puede meter uno a la alberca (60 cm)
            agua.GetComponent<Renderer>().sharedMaterial = NbpRebanada.Lit("Agua alberca", "#55BEF2", 0.62f, 0.95f);
            var chorro = NbpRebanada.Lit("Agua", "#7CC8F8", 0.72f, 0.95f);
            foreach (var t in Todos("regadera_"))
            {
                var r = Marcar<Lavabo>(t, new Vector3(0, -0.2f, 0), new Vector3(0.5f, 2f, 0.5f));
                r.salida = T("agua_" + t.name);
                r.materialAgua = chorro;
                r.nombre = "la regadera";
                r.largoChorro = 2.0f;
                r.grosorChorro = 0.12f;
            }
            var p = T("flotadores").position;
            for (int i = 0; i < 3; i++)
                NbpRebanada.Objeto($"Flotador_{i}", PrimitiveType.Cylinder, p + new Vector3(i * 0.7f, i * 0.1f, 0), new Vector3(0.55f, 0.06f, 0.55f), Colores[i + 2], "el flotador", 0.3f, null);
            NbpRebanada.Objeto("Pelota_playa", PrimitiveType.Sphere, p + new Vector3(0, 0.3f, 1f), Vector3.one * 0.45f, Colores[1], "la pelota", 0.15f, NbpRebanada.Rebote());
            return Guardar($"{Zonas}/Alberca.unity");
        }

        static string CrearAdministracion()
        {
            Nueva("kinder_administracion");
            PuertaHacia(T("puerta_sentencias"), "la puerta", conClave: true);
            Tele(T("tv_audiovisual"));
            NbpRebanada.Objeto("Cubeta_intendencia", PrimitiveType.Cylinder, T("limpieza").position, new Vector3(0.34f, 0.18f, 0.34f), "#5BC17F", "la cubeta", 0.8f, null);
            return Guardar($"{Zonas}/Administracion.unity");
        }

        // ================================================================ ayudantes

        static void Nueva(string fbx)
        {
            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var asset = AssetDatabase.LoadAssetAtPath<GameObject>($"Assets/Modelos/{fbx}.fbx");
            if (asset == null) throw new System.Exception($"Falta {fbx}.fbx: corre primero python3 game/blender/build_all.py");
            modelo = (GameObject)PrefabUtility.InstantiatePrefab(asset);
            PrefabUtility.UnpackPrefabInstance(modelo, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
            modelo.name = fbx;
            foreach (var r in modelo.GetComponentsInChildren<Renderer>())
                if (SinSombra.IsMatch(r.name)) r.shadowCastingMode = ShadowCastingMode.Off;
        }

        static string Guardar(string ruta)
        {
            EditorSceneManager.SaveScene(UnityEngine.SceneManagement.SceneManager.GetActiveScene(), ruta);
            Debug.Log("[NBP] escena lista: " + ruta);
            return ruta;
        }

        static Transform T(string nombre)
        {
            var t = modelo.GetComponentsInChildren<Transform>(true).FirstOrDefault(x => x.name == nombre);
            if (t == null) throw new System.Exception($"No encontré «{nombre}» en {modelo.name}");
            return t;
        }

        static IEnumerable<Transform> Todos(string prefijo) =>
            modelo.GetComponentsInChildren<Transform>(true).Where(x => x.name.StartsWith(prefijo)).ToList();

        static RectZona Rect(string nombre) => RectZona.Desde(T(nombre + "_a").position, T(nombre + "_b").position);

        /// Pone un colisionador (para apuntarle con la mira) y el componente en un punto de referencia de Blender.
        static C Marcar<C>(Transform t, Vector3 centro, Vector3 tam) where C : Component
        {
            var col = t.gameObject.AddComponent<BoxCollider>();
            col.isTrigger = true;
            col.center = centro;
            col.size = tam;
            return t.gameObject.AddComponent<C>();
        }

        /// Puerta que abre hacia su punto «_dentro» (Blender lo pone del lado hacia el que debe abrir).
        static void PuertaHacia(Transform t, string nombre, bool conClave = false)
        {
            var dentro = T(t.name + "_dentro").position - t.position;
            var hoja = t.GetComponent<Renderer>().bounds.center - t.position;
            dentro.y = hoja.y = 0;
            float positivo = Vector3.Dot(Quaternion.Euler(0, 90f, 0) * hoja, dentro);
            float negativo = Vector3.Dot(Quaternion.Euler(0, -90f, 0) * hoja, dentro);
            var p = conClave ? t.gameObject.AddComponent<PuertaConClave>() : t.gameObject.AddComponent<Puerta>();
            p.anguloAbierta = positivo >= negativo ? 100f : -100f;
            p.nombre = nombre;
        }

        static void Tele(Transform t)
        {
            var tv = t.gameObject.AddComponent<Television>();
            tv.materialPantalla = NbpRebanada.Unlit("Pantalla TV");
            tv.prepararAlInicio = false;
        }

        static Rigidbody Cuerpo(GameObject go, float masa)
        {
            foreach (var mc in go.GetComponents<MeshCollider>()) Object.DestroyImmediate(mc);
            var rb = go.AddComponent<Rigidbody>();
            rb.mass = masa;
            rb.interpolation = RigidbodyInterpolation.Interpolate;
            return rb;
        }

        static Material Hojas(string nombre, string hex)
        {
            var m = NbpRebanada.Lit(nombre, hex, 1f, 0.15f);
            m.SetFloat("_Cull", (float)CullMode.Off);
            m.doubleSidedGI = true;
            m.enableInstancing = true;
            EditorUtility.SetDirty(m);
            return m;
        }

        static Material ColorPlano(string nombre, string hex)
        {
            var m = NbpRebanada.Unlit(nombre);
            ColorUtility.TryParseHtmlString(hex, out var c);
            m.SetColor("_BaseColor", c);
            EditorUtility.SetDirty(m);
            return m;
        }
    }
}
