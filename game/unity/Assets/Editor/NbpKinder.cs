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
        static readonly Regex SinSombra = new("^static_(lampara|pasto|terreno|arena|farol_luz|vidrio|calca|letra|cartulina|dibujo|garrafon|dvd_led|impermeable|agua|tubo)|^tv_|^agua_|^tecla_|^monitor_|^nivel_|^foco_|^palanca_|^gira_");

        static readonly Dictionary<string, (string nombre, string zona)> Salas = new()
        {
            ["patio_juegos"] = ("Patio de juegos", ""),
            ["jardin"] = ("Jardín de la entrada", ""),
            ["pasillo"] = ("Pasillo del timbre", ""),
            ["biblioteca"] = ("Biblioteca", "biblioteca"),
            ["alberca"] = ("Alberca semiolímpica", "alberca"),
            ["alberca_entrada"] = ("Alberca", "alberca"),
            ["pozo"] = ("Pozo de buceo", "alberca"),
            ["junta"] = ("Sala de maestras", "administracion"),
            ["direccion"] = ("Dirección", "administracion"),
            ["audiovisual"] = ("Sala audiovisual", "administracion"),
            ["sentencias"] = ("Cuarto de las sentencias", "sentencias"),
            ["maquinas"] = ("Cuarto de máquinas", "maquinas"),
            ["comedor"] = ("Cafetería", "administracion"),
            ["explanada"] = ("Explanada", ""),
            ["vestidor_maestras"] = ("Vestidor de maestras", "alberca"),
            ["vestidor_ninas"] = ("Vestidor de niñas", "alberca"),
            ["vestidor_ninos"] = ("Vestidor de niños", "alberca"),
            ["intendencia"] = ("Intendencia", "administracion"),
            ["banos_ninos"] = ("Baño de niños", "banos"),
            ["banos_ninas"] = ("Baño de niñas", "banos"),
            ["banos_maestras"] = ("Baño de maestras", "banos"),
            ["salon_1"] = ("Salón 1A", "salones"),
            ["salon_2"] = ("Salón 2B", "salones"),
            ["salon_3"] = ("Salón 3C", "salones"),
            ["salon_4"] = ("Salón 3D", "salones"),
            ["tienda"] = ("Abarrotes Doña Teófila", "tienda"),
            ["calle_1"] = ("Calle de la escuela", ""),
            ["calle_2"] = ("Calle de la capilla", ""),
            ["callejon_1"] = ("Callejón de la obra", ""),
            ["callejon_2"] = ("Callejón de atrás", ""),
            ["callejon_2b"] = ("Callejón de atrás", ""),
            ["casona"] = ("Casona abandonada", ""),
        };

        static readonly string[] Colores = { "#3DA5F5", "#FFC93C", "#FF6B6B", "#5BC17F", "#A78BFA", "#FF9F45" };

        public static void Crear()
        {
            Directory.CreateDirectory(Zonas);
            var patio = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Modelos/kinder_patio.fbx");
            if (patio == null) throw new System.Exception("Falta kinder_patio.fbx: corre primero python3 game/blender/build_all.py");
            // «escena banos,salones» rehace solo esas zonas; las demás se quedan como estaban
            var args = System.Environment.GetCommandLineArgs();
            int k = System.Array.IndexOf(args, "-nbpZonas");
            var solo = k >= 0 && k + 1 < args.Length ? args[k + 1].Split(',').Where(x => x.Length > 0 && x[0] != '-').ToArray() : new string[0];
            string Zona(string id, string ruta, System.Func<string> crear) =>
                solo.Length > 0 && !solo.Contains(id) && File.Exists(ruta) ? ruta : crear();
            var zonas = new Dictionary<string, string>
            {
                ["biblioteca"] = Zona("biblioteca", NbpRebanada.Escena, NbpRebanada.CrearZona),
                ["banos"] = Zona("banos", $"{Zonas}/Banos.unity", CrearBanos),
                ["salones"] = Zona("salones", $"{Zonas}/Salones.unity", CrearSalones),
                ["alberca"] = Zona("alberca", $"{Zonas}/Alberca.unity", CrearAlberca),
                ["administracion"] = Zona("administracion", $"{Zonas}/Administracion.unity", CrearAdministracion),
                ["sentencias"] = Zona("sentencias", $"{Zonas}/Sentencias.unity", CrearSentencias),
                ["maquinas"] = Zona("maquinas", $"{Zonas}/Maquinas.unity", CrearZonaMaquinas),
                ["tienda"] = Zona("tienda", $"{Zonas}/Tienda.unity", CrearTienda),
            };
            foreach (var z in solo.Where(z => z != "patio" && !zonas.ContainsKey(z))) throw new System.Exception($"No conozco la zona «{z}»");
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
            MovilesDelPatio();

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
            cam.nearClipPlane = 0.08f; cam.farClipPlane = 100f; cam.fieldOfView = 62f;
            cam.clearFlags = CameraClearFlags.Skybox;
            camGo.AddComponent<AudioListener>();
            camGo.AddComponent<UniversalAdditionalCameraData>().renderPostProcessing = true;
            var control = maestra.AddComponent<ControladorPrimeraPersona>();
            control.camara = camGo.transform;
            var manos = maestra.AddComponent<Manos>();
            manos.camara = cam;
            CrearMano(camGo.transform);
            var mojado = NbpRebanada.Lit("Huella", "#2A2F33", 0.42f, 0.85f);
            mojado.SetColor("_BaseColor", new Color(0.15f, 0.17f, 0.19f, 0.42f));       // piso mojado: más oscuro, no azul
            EditorUtility.SetDirty(mojado);
            maestra.AddComponent<Huellas>().materialHuella = mojado;
            maestra.AddComponent<Pasos>();
            maestra.AddComponent<Vestuario>();
            maestra.AddComponent<Nado>();
            maestra.AddComponent<Disimulo>();
            maestra.AddComponent<Sentarse>();
            maestra.AddComponent<Diarrea>();
            maestra.AddComponent<Olor>();
            maestra.AddComponent<ManosSucias>().materiales = new[] { "pipi", "popo", "rojo" }.Select(MaterialMugre).ToArray();
            foreach (var q in Cuenta.Ids) CuerpoEntero(maestra.transform, q, traje: false).quien = q;       // en el espejo se ve la que juega
            foreach (var q in Cuenta.Ids) CuerpoEntero(maestra.transform, q + "_traje", traje: true).quien = q;
            cam.cullingMask = ~(1 << Capas.SoloEspejo);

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
            ciclo.faroles = modelo.GetComponentsInChildren<Renderer>().Where(r => r.name.StartsWith("static_farol_luz")).ToArray();
            ciclo.farolApagado = ColorPlano("Farol sin luz", "#E9E3CF");
            string rutaBrillo = $"{Mats}/Resplandor.mat";
            var brillo = AssetDatabase.LoadAssetAtPath<Material>(rutaBrillo);
            if (brillo == null) { brillo = new Material(Shader.Find("Nbp/Resplandor")); AssetDatabase.CreateAsset(brillo, rutaBrillo); }
            foreach (var t in Todos("luz_farol_")) t.gameObject.AddComponent<LuzFarol>().material = brillo;
            ciclo.farolEncendido = ColorPlano("Farol encendido", "#FFE9A8");

            // cielo de foto (HDRI) para el fondo y los reflejos, y ajuste de color de cámara
            ciclo.cielo = Cielo();
            RenderSettings.skybox = ciclo.cielo;
            RenderSettings.defaultReflectionMode = DefaultReflectionMode.Custom;
            RenderSettings.customReflectionTexture = AssetDatabase.LoadAssetAtPath<Cubemap>(CieloHdr);
            var post = new GameObject("Postproceso").AddComponent<Volume>();
            post.isGlobal = true;
            post.sharedProfile = PerfilPost();

            var gestor = sistema.AddComponent<GestorZonas>();
            sistema.AddComponent<CuartosTapados>();
            sistema.AddComponent<LimiteMapa>().mapa = Rect("mapa");
            gestor.jugador = maestra.transform;
            gestor.zonas = zonas.Select(z => new GestorZonas.Zona
            {
                id = z.Key, escena = z.Value, rect = Rect("zona_" + z.Key),
            }).ToArray();
            gestor.salas = Salas.Select(s => new GestorZonas.Sala { id = s.Key, nombre = s.Value.nombre, zona = s.Value.zona, rect = Rect("sala_" + s.Key) }).ToArray();

            var banco = sistema.AddComponent<BancoSonidos>();
            banco.grupos = Grabaciones();
            sistema.AddComponent<AmbienteSonoro>();
            sistema.AddComponent<Vigilancia>();
            sistema.AddComponent<Comentarios>();
            sistema.AddComponent<Ajenas>();
            sistema.AddComponent<Trampas>();
            sistema.AddComponent<Nauseas>();
            CrearMaquinas(sistema);
            EsconderCredencial();
            Hojas();
            sistema.AddComponent<SistemaCamaras>();
            sistema.AddComponent<VidaMaestra>();
            maestra.AddComponent<Nbp.Cuerpo>().materiales = MaterialesDePapel();
            CrearIntendenta();
            CrearDirectora();
            CrearCompaneras();
            CrearNadadora();
            CrearNinos(sistema);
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
                PuertaHacia(t, "la puerta", conClave: t.name == "puerta_sentencias", grados: t.name == "puerta_cafeteria" ? 90f : 100f);
            T("puerta_sentencias").GetComponent<PuertaConClave>().teclado = T("teclado_sentencias");
            Ambientar();
            T("timbre").gameObject.AddComponent<Timbre>();   // solo suena: el botón está en dirección

            foreach (var t in Todos("basura_patio_"))
            {
                var bote = Marcar<Basurero>(t, new Vector3(0, -0.12f, 0), new Vector3(0.36f, 0.55f, 0.16f));
                bote.cerrado = true;
            }

            foreach (var t in Todos("columpio_").Where(t => Regex.IsMatch(t.name, @"^columpio_\d+$")))
            {
                var rb = Cuerpo(t.gameObject, 4f);
                rb.angularDamping = 0.06f;
                var caja = t.gameObject.AddComponent<BoxCollider>();
                caja.center = new Vector3(0, -1.75f, 0); caja.size = new Vector3(0.44f, 0.08f, 0.24f);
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
                NbpRebanada.Objeto($"Pelota_patio_{i}", PrimitiveType.Sphere, p + new Vector3(i * 0.45f, 0.1f, (i % 2) * 0.4f), Vector3.one * 0.22f, Colores[i], "la pelota", 0.25f, rebote);

            // ---------------------------------------------------------- pasto con volumen
            var pasto = new GameObject("Pasto").AddComponent<Pasto>();
            pasto.materialClaro = Hojas("Pasto hojas", "#7FC862");
            var campo = Rect("campus");
            pasto.campoMin = campo.min; pasto.campoMax = campo.max;

            // ---------------------------------------------------------- precalentar todos los materiales del juego
            var mats = Directory.GetFiles("Assets/Modelos", "*.fbx").SelectMany(f => AssetDatabase.LoadAllAssetsAtPath(f).OfType<Material>())
                .Concat(Directory.GetFiles(Mats, "*.mat", SearchOption.AllDirectories).Select(AssetDatabase.LoadAssetAtPath<Material>))
                .Where(m => m != null).Distinct().ToArray();
            sistema.AddComponent<Precalentador>().materiales = mats;

            Guardar(Principal);
        }

        // ================================================================ zonas

        static string CrearBanos()
        {
            Nueva("kinder_banos");
            var agua = NbpRebanada.Lit("Agua", "#7CC8F8", 0.72f, 0.95f);
            foreach (var t in Todos("puerta_cubiculo_").Where(t => !t.name.EndsWith("_dentro"))) PuertaHacia(t, "la puerta del cubículo", grados: 90f);
            foreach (var t in Todos("lavabo_"))
            {
                var l = Marcar<Lavabo>(t, new Vector3(0, 0.05f, 0), new Vector3(0.46f, 0.36f, 0.54f));
                l.descompuesto = t.name.EndsWith("_roto");
                l.salida = T("agua_" + t.name.Substring("lavabo_".Length));
                l.materialAgua = AguaCorriente();
                l.largoChorro = 0.2f;
                l.grosorChorro = 0.032f;
            }
            foreach (var b in new[] { "ninos", "ninas", "maestras" }) Reflejar(T("espejo_" + b), Vector3.left);
            PapelDeZona("banos", pasaLaIntendenta: true);
            foreach (var t in Todos("inodoro_")) Wc(t, agua, "banos");
            foreach (var t in Todos("papel_")) Papel(t, "banos", Vector3.left, Vector3.back, 3.4f);
            foreach (var t in Todos("basura_"))
                if (t.name.StartsWith("basura_wc_")) Bote(t, 0.09f, 0.26f); else Bote(t, 0.18f, 0.5f);
            Ambientar();
            return GuardarZona($"{Zonas}/Banos.unity");
        }

        /// Un espejo de verdad (ver Espejo). frente = hacia dónde da su cara.
        public static void Reflejar(Transform t, Vector3 frente)
        {
            var c = t.GetComponent<Collider>();
            if (c) Object.DestroyImmediate(c);
            var e = t.gameObject.AddComponent<Espejo>();
            e.material = NbpRebanada.Unlit("Pantalla TV");
            e.frente = frente;
        }

        static string CrearSalones()
        {
            Nueva("kinder_salones");
            foreach (var t in Todos("mochilas_salon_")) { Object.DestroyImmediate(t.GetComponent<Collider>()); t.gameObject.AddComponent<Mochilas>().grupo = t.name[^1] - '0'; }
            foreach (var t in Todos("tv_salon_")) Tele(t);
            foreach (var t in Todos("aviso_salon_")) Marcar<AvisarGrupo>(t, new Vector3(0.05f, 0, 0), new Vector3(0.10f, 1.10f, 2.80f)).grupo = int.Parse(t.name.Substring("aviso_salon_".Length));
            Dvds();
            Ropa("forma_sueter");
            foreach (var t in Todos("cajon_maestra_"))
            {
                // se toca por el frente: lo demás queda bajo la cubierta del escritorio
                var b = t.GetComponent<Renderer>().bounds;
                foreach (var viejo in t.GetComponents<Collider>()) Object.DestroyImmediate(viejo);
                Vector3 centro = t.InverseTransformPoint(new Vector3(b.center.x, b.center.y + 0.02f, b.min.z)), tam = t.InverseTransformVector(new Vector3(0.36f, 0.24f, 0.10f));
                Marcar<Cajon>(t, centro, new Vector3(Mathf.Abs(tam.x), Mathf.Abs(tam.y), Mathf.Abs(tam.z))).sale = new Vector3(0f, 0f, -0.24f);
            }
            CrearTravesuras();
            var rebote = NbpRebanada.Rebote();
            foreach (var t in Todos("juguetes_salon_"))
            {
                for (int i = 0; i < 4; i++)
                    NbpRebanada.Objeto($"Bloque_{t.name}_{i}", PrimitiveType.Cube, t.position + new Vector3(0, i * 0.1f, (i % 2 - 0.5f) * 0.2f), Vector3.one * 0.08f, Colores[i], "el bloque", 0.15f, null);
                NbpRebanada.Objeto($"Pelota_{t.name}", PrimitiveType.Sphere, t.position + new Vector3(0, 0.1f, -0.6f), Vector3.one * 0.18f, Colores[4], "la pelota", 0.2f, rebote);
            }
            foreach (var t in Todos("crayones_salon_"))
                for (int i = 0; i < 6; i++)
                {
                    var c = NbpRebanada.Objeto($"Crayon_{t.name}_{i}", PrimitiveType.Cylinder, t.position + new Vector3((i - 2.5f) * 0.05f, 0.01f, 0), new Vector3(0.011f, 0.045f, 0.011f), Colores[i], "el crayón", 0.02f, null);
                    c.transform.rotation = Quaternion.Euler(90f, 0, 0);
                    PuntaDeCrayon(c);
                }
            Ambientar();
            return GuardarZona($"{Zonas}/Salones.unity");
        }

        /// El otro lado de la barda: el cilindro, su escalera, la puerta con acceso y el espejo bajo el agua.
        static void ArmarPozo()
        {
            var agua = T("agua_pozo").gameObject;
            Object.DestroyImmediate(agua.GetComponent<Collider>());
            agua.GetComponent<Renderer>().sharedMaterial = NbpRebanada.Lit("Agua pozo", "#1E5E70", 0.72f, 0.96f);
            var pozo = agua.AddComponent<Pozo>();
            pozo.gotas = NbpRebanada.Lit("Agua", "#7CC8F8", 0.72f, 0.95f);
            pozo.lleno = agua.transform.position.y;
            Marcar<GolpearBarandal>(T("golpe_barandal"), Vector3.zero, new Vector3(0.7f, 0.5f, 0.7f));
            Marcar<PlacaPozo>(T("placa_pozo"), Vector3.zero, new Vector3(0.5f, 0.3f, 0.4f));
            var esc = Marcar<EscaleraMarina>(T("escalera_pozo"), new Vector3(0f, -7.2f, 0f), new Vector3(0.22f, 17f, 0.62f));
            esc.salida = T("escalera_pozo_salida");
            esc.fondo = -pozo.hondo;
            PuertaHacia(T("puerta_pozo"), "la puerta del pozo", grados: 95f);
            T("puerta_pozo").GetComponent<PuertaPozo>().foco = T("lector_foco").GetComponent<Renderer>();
            var tel = Marcar<TelefonoPozo>(T("telefono_pozo"), Vector3.zero, new Vector3(0.26f, 0.36f, 0.20f));
            Leer("bitacora_pozo", "Leer la bitácora", new Vector3(0.5f, 0.12f, 0.4f),
                new[] { "«12 de marzo. Bajaron 6. Subieron 6. Todo bien.»", "«13 de marzo. Bajaron 6. Subieron 7. Contamos otra vez.»", "«14 de marzo. Bajaron 7. Subieron 5. Ya no se cuenta en voz alta.»", "La última hoja está arrancada. Debajo quedó marcada una palabra: «vuelve»." },
                new[] { "La tinta está fresca: «Hoy vino una maestra a leer esto.»" });
            Leer("compresor_pozo", "Revisar el compresor", new Vector3(0.7f, 0.9f, 1.0f), new[] { "Aire para bucear. La última recarga dice 1987. El manómetro todavía marca presión.", "Está tibio. Alguien lo usó hace poco… o es el sol." });
            var mal = Marcar<Malacate>(T("malacate_pozo"), new Vector3(0f, -0.05f, 0f), new Vector3(0.55f, 0.5f, 0.45f));
            mal.manivela = T("gira_malacate"); mal.cuerda = T("cuerda_sonda"); mal.plomo = T("plomo_sonda");
            foreach (var t in new[] { mal.manivela, mal.cuerda, mal.plomo }) Object.DestroyImmediate(t.GetComponent<Collider>());
            foreach (var t in Todos("foco_pozo_"))                          // las lámparas del cilindro, horneadas
            {
                var l = t.gameObject.AddComponent<Light>();
                l.type = LightType.Point;
                l.lightmapBakeType = LightmapBakeType.Baked;
                l.shadows = LightShadows.Soft;
                l.intensity = 3.2f;
                l.range = 7.5f;
                l.color = new Color(0.86f, 1f, 0.94f);
            }
        }

        /// Algo que se lee o se revisa, en un punto de Blender.
        static void Leer(string punto, string accion, Vector3 tam, string[] textos, string[] deNoche = null)
        {
            var l = Marcar<Leible>(T(punto), Vector3.zero, tam);
            l.accion = accion;
            l.textos = textos;
            l.deNoche = deNoche ?? new string[0];
        }

        static string CrearAlberca()
        {
            Nueva("kinder_alberca");
            var agua = T("agua_alberca").gameObject;
            var bordes = agua.GetComponent<Renderer>().bounds;
            Object.DestroyImmediate(agua.GetComponent<Collider>());   // se puede meter uno a la alberca; esto es solo para apuntarle
            var espejo = agua.AddComponent<BoxCollider>();
            espejo.isTrigger = true;
            espejo.size = new Vector3(espejo.size.x, 0.06f, espejo.size.z);
            var alberca = agua.AddComponent<Alberca>();
            alberca.rect = RectZona.Desde(bordes.min, bordes.max);
            alberca.lleno = bordes.center.y;
            alberca.desague = T("desague_alberca");
            alberca.bocas = Todos("boca_alberca_").ToArray();
            var vaciado = agua.AddComponent<Vaciado>();
            vaciado.alberca = alberca;
            vaciado.espuma = NbpRebanada.Lit("Espuma", "#D6F1F7", 0.62f, 0.85f);
            Object.DestroyImmediate(T("corcheras").GetComponent<Collider>());         // se nada por debajo
            T("corcheras").gameObject.AddComponent<Corcheras>();
            var clase = agua.AddComponent<ClaseNatacion>();
            clase.tabla = T("forma_tabla");
            clase.puertaPozo = T("puerta_pozo");
            string rutaEspuma = $"{Mats}/Espuma nado.mat";
            clase.espuma = AssetDatabase.LoadAssetAtPath<Material>(rutaEspuma);
            if (clase.espuma == null) { clase.espuma = new Material(Shader.Find("Nbp/Resplandor")); AssetDatabase.CreateAsset(clase.espuma, rutaEspuma); }
            clase.espuma.SetColor("_Color", new Color(0.86f, 0.95f, 1f));
            clase.espuma.SetFloat("_Fuerza", 0.55f);
            Marcar<PizarronClase>(T("pizarron_clase"), Vector3.zero, new Vector3(0.14f, 1.10f, 1.72f));
            Leer("perdido_alberca", "Revisar lo perdido", new Vector3(0.62f, 0.42f, 0.42f), new[] { "Unos goggles rayados, una toalla que ya camina y un pato.", "El pato tiene escrito «Propiedad de la directora».", "Hay una chancla sola. En la zapatera falta su par.", "Al fondo, un diente en una bolsita: «Beto, 3 de junio»." });
            Leer("botiquin_alberca", "Abrir el botiquín", new Vector3(0.24f, 0.44f, 0.38f), new[] { "Curitas de dinosaurio, alcohol y una paleta «por si lloran».", "Queda media paleta. Alguien lloró a medias." });
            foreach (var (nombre, masa, etiqueta) in new[] { ("tabla_0", 0.25f, "la tabla"), ("tabla_1", 0.25f, "la tabla"), ("aro_salvavidas", 1.6f, "el salvavidas") })
            {
                var suelto = T(nombre).gameObject;
                var rs = Cuerpo(suelto, masa);
                rs.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;
                suelto.AddComponent<MeshCollider>().convex = true;
                suelto.AddComponent<Agarrable>().nombre = etiqueta;
                if (nombre != "aro_salvavidas") continue;
                rs.isKinematic = true;                                       // colgado en su gancho hasta que alguien lo tome
                suelto.AddComponent<Salvavidas>();
            }
            Marcar<GanchoSalvavidas>(T("gancho_salvavidas"), Vector3.zero, new Vector3(0.20f, 0.72f, 0.72f));
            Marcar<Escalerilla>(T("escalerillan"), Vector3.zero, new Vector3(0.7f, 1.5f, 0.7f)).salida = T("salida_albercan");
            ArmarPozo();
            alberca.gotas = NbpRebanada.Lit("Agua", "#7CC8F8", 0.72f, 0.95f);
            var trampolin = Marcar<Trampolin>(T("trampolin"), new Vector3(0, -0.25f, 0), new Vector3(2.4f, 1.3f, 0.6f));
            trampolin.atras = T("trampolin_atras");
            trampolin.punta = T("trampolin_punta");
            Marcar<Escalerilla>(T("escalerilla"), Vector3.zero, new Vector3(0.7f, 1.5f, 0.7f)).salida = T("salida_alberca");
            agua.GetComponent<Renderer>().sharedMaterial = NbpRebanada.Lit("Agua alberca", "#4FA9BE", 0.55f, 0.95f);
            foreach (var t in Todos("regadera_"))
            {
                var r = Marcar<Lavabo>(t, new Vector3(-0.1f, -0.1f, 0), new Vector3(0.45f, 1.9f, 0.4f));
                r.salida = T("agua_" + t.name);
                r.materialAgua = AguaCorriente();
                r.materialMojado = NbpRebanada.Lit("Huella", "#2A2F33", 0.42f, 0.85f);
                r.nombre = "la regadera";
                r.regadera = true;
                r.descompuesto = t.name.EndsWith("_roto");
                r.largoChorro = 1.95f;
                r.grosorChorro = 0.10f;
            }
            foreach (var t in Todos("puerta_vestidor_").Where(t => !t.name.EndsWith("_dentro"))) PuertaHacia(t, "la puerta del vestidor", grados: 90f);
            PuertaHacia(T("puerta_emergencia"), "la caja", grados: 115f);
            PuertaHacia(T("puerta_gabinete_filtro"), "el registro", grados: 125f);
            T("gira_emergencia").gameObject.AddComponent<BotonEmergencia>().caja = T("puerta_emergencia").GetComponent<CajaEmergencia>();
            var p = T("flotadores").position;
            foreach (var t in Todos("flotador_"))
            {
                Cuerpo(t.gameObject, 0.3f).collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;
                t.gameObject.AddComponent<MeshCollider>().convex = true;
                t.gameObject.AddComponent<Agarrable>().nombre = "el flotador";
            }
            Ropa("forma_toalla");
            var cambiador = Marcar<Cambiador>(T("cambiador"), Vector3.zero, new Vector3(0.3f, 0.9f, 0.9f));
            cambiador.puerta = T("marca_puerta_vestidor");
            cambiador.espejo = T("espejo_vestidor");
            Object.DestroyImmediate(cambiador.espejo.GetComponent<Collider>());
            var espejoReal = cambiador.espejo.gameObject.AddComponent<Espejo>();
            espejoReal.material = NbpRebanada.Unlit("Pantalla TV");
            espejoReal.frente = Vector3.forward;
            NbpRebanada.Objeto("Pelota_playa", PrimitiveType.Sphere, p + new Vector3(0, 0.3f, 1f), Vector3.one * 0.45f, Colores[1], "la pelota", 0.15f, NbpRebanada.Rebote());
            Ambientar();
            return GuardarZona($"{Zonas}/Alberca.unity");
        }

        /// Lo que se puede tomar, ensuciar y dejar donde sea: trajes de maestras, toallas y el suéter olvidado de un maestro.
        /// Los trajes de los niños no: esos son fijos («traje_nino_…» se une al mueble en Blender).
        static void Ropa(string forma)
        {
            var trapo = T(forma);
            var arrugada = trapo.GetComponent<MeshFilter>().sharedMesh;
            var materiales = MaterialesDePapel();
            foreach (var t in Todos("traje_").Concat(Todos("toalla_")).Concat(Todos("sueter_")))
            {
                Object.DestroyImmediate(t.GetComponent<Collider>());
                var b = t.gameObject.AddComponent<BoxCollider>();
                b.isTrigger = true;
                b.size += Vector3.one * 0.05f;
                var p = t.gameObject.AddComponent<PrendaColgada>();
                p.tipo = t.name.StartsWith("traje_") ? TipoPrenda.Traje : t.name.StartsWith("sueter_") ? TipoPrenda.Sueter : TipoPrenda.Toalla;
                p.materiales = materiales;
                if (p.tipo != TipoPrenda.Traje) p.mallaSuelta = arrugada;
            }
            Object.DestroyImmediate(trapo.gameObject);
        }

        static string CrearAdministracion()
        {
            Nueva("kinder_administracion");
            PuertaHacia(T("puerta_comedor"), "la puerta");
            Tele(T("tv_audiovisual"));
            Dvds();
            CrearOficina();
            PuertaDeMueble("refri_maestras", "el refrigerador", 105f);
            CrearTravesuras();
            CrearCafeteria();
            Marcar<BotonTimbre>(T("boton_timbre"), Vector3.zero, new Vector3(0.12f, 0.2f, 0.16f));
            var cubeta = T("objeto_cubeta").gameObject;
            var fisica = Cuerpo(cubeta, 0.8f);
            fisica.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;
            cubeta.AddComponent<MeshCollider>().convex = true;
            cubeta.AddComponent<Agarrable>().nombre = "la cubeta";
            Ambientar();
            return GuardarZona($"{Zonas}/Administracion.unity");
        }

        /// La tienda de enfrente: el mostrador, la caja, los estantes y ella misma abren la misma lista.
        static string CrearTienda()
        {
            Nueva("kinder_tienda");
            var muestras = Todos("comida_").Select(t => t.GetComponent<MeshFilter>()).ToArray();
            foreach (var m in muestras) Object.DestroyImmediate(m.GetComponent<Collider>());
            foreach (var p in Menu.Dulces) T("comida_" + p.id);
            void Vende(Transform t, Vector3 tam, string texto) { var v = Marcar<Tiendita>(t, Vector3.zero, tam); v.muestras = muestras; v.texto = texto; }
            Vende(T("mostrador_tienda"), new Vector3(1.60f, 0.30f, 0.40f), "Ver los dulces");
            Vende(T("caja_tienda"), new Vector3(0.44f, 0.36f, 0.44f), "Comprar");
            Vende(T("venta_papel"), new Vector3(1.10f, 0.30f, 0.30f), "Comprar papel");
            Vende(T("venta_jabon"), new Vector3(1.10f, 0.26f, 0.30f), "Comprar jabón");
            Vende(T("venta_toallas"), new Vector3(1.10f, 0.28f, 0.30f), "Comprar toallas");
            var go = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Modelos/Personajes/teofila.fbx"));
            go.name = "Teofila";
            var d = T("npc_teofila").position;
            go.transform.SetPositionAndRotation(new Vector3(d.x, 0.03f, d.z), Quaternion.Euler(0, 180f, 0));      // detrás del mostrador, viendo a la puerta
            var cap = go.AddComponent<CapsuleCollider>();
            cap.center = new Vector3(0, 0.75f, 0); cap.height = 1.5f; cap.radius = 0.26f;
            go.AddComponent<Testigo>();
            go.AddComponent<Teofila>().voces = Voces("teofila");
            var pedido = go.AddComponent<Tiendita>();
            pedido.muestras = muestras;
            pedido.texto = "Pedirle a doña Teófila";
            Ambientar();
            return GuardarZona($"{Zonas}/Tienda.unity");
        }

        /// El menú se abre desde la vitrina o desde la caja; los platillos de la vitrina son las muestras de lo que se compra.
        static void CrearCafeteria()
        {
            var muestras = Todos("comida_").Select(t => t.GetComponent<MeshFilter>()).ToArray();
            foreach (var m in muestras) Object.DestroyImmediate(m.GetComponent<Collider>());
            foreach (var p in Menu.EnVenta) T("comida_" + p.id);                    // avisa si falta alguna
            Marcar<Cafeteria>(T("menu_cafeteria"), Vector3.zero, new Vector3(0.48f, 0.48f, 2.24f)).muestras = muestras;
            var caja = Marcar<Cafeteria>(T("caja_cafeteria"), Vector3.zero, new Vector3(0.44f, 0.42f, 0.42f));
            caja.muestras = muestras;
            caja.texto = "Comprar en la caja";
            CrearJuana(muestras);
            Marcar<Toallitas>(T("toallitas"), new Vector3(0, 0.09f, 0), new Vector3(0.24f, 0.24f, 0.24f));
            // casilleros: el 1 es el de la maestra, el 4 se quedó abierto y el 5 tiene candado
            for (int k = 1; k <= 5; k++)
            {
                var p = PuertaDeMueble($"casillero_{k}", k == 1 ? "tu casillero" : $"el casillero {k}", 105f);
                p.conCandado = k == 5;
                p.empiezaAbierta = k == 4;
            }
            for (int k = 1; k <= 3; k++) Rincon($"esconde_casillero_{k}", k == 1 ? "tu casillero" : $"el casillero {k}", new Vector3(0.34f, 0.86f, 0.36f));
            Marcar<CosaGuardada>(T("guarda_toallas"), Vector3.zero, new Vector3(0.24f, 0.28f, 0.24f)).tipo = TipoGuardado.MisToallas;
            Marcar<CosaGuardada>(T("guarda_perfume"), Vector3.zero, new Vector3(0.16f, 0.22f, 0.20f)).tipo = TipoGuardado.Perfume;
        }

        /// Los puntos «travesura_<id>» o «travesura_<id>_<grupo>», y las hojas arrancadas del manual (docs/juego-secretos.md).
        static void CrearTravesuras()
        {
            foreach (var t in Todos("travesura_"))
            {
                var p = t.name.Split('_');
                int grupo = p.Length > 2 ? int.Parse(p[2]) : 0;
                if (p[1] == "foto") { Marcar<FotoPersonal>(t, new Vector3(-0.01f, 0.1f, 0f), new Vector3(0.06f, 0.62f, 0.86f)); continue; }
                if (p[1] == "llamar") { Marcar<TelefonoSala>(t, Vector3.zero, new Vector3(0.28f, 0.16f, 0.30f)); continue; }
                if (Jugadas.Por(p[1]) == null) throw new System.Exception($"No conozco la travesura «{p[1]}»");
                if (p[1] == Jugadas.Ventilador) t.position += Vector3.down * 0.02f;
                var m = Marcar<Travesura>(t, Vector3.zero, p[1] switch
                {
                    Jugadas.Bolsa => new Vector3(0.24f, 0.40f, 0.40f), Jugadas.Zapatos => new Vector3(0.32f, 0.16f, 0.30f), Jugadas.Silla => new Vector3(0.40f, 0.26f, 0.44f), Jugadas.Sueter => new Vector3(0.20f, 0.40f, 0.52f),
                    Jugadas.Cajon => new Vector3(0.30f, 0.14f, 0.16f), Jugadas.Lonche => new Vector3(0.44f, 0.60f, 0.56f), Jugadas.Garrafon => new Vector3(0.44f, 0.80f, 0.40f), Jugadas.Pastel => new Vector3(0.36f, 0.22f, 0.36f),
                    Jugadas.Olla => new Vector3(0.34f, 0.30f, 0.34f), Jugadas.Ventilador => new Vector3(1.20f, 0.30f, 1.20f), Jugadas.Llaves => new Vector3(0.46f, 0.26f, 0.12f), Jugadas.Aire => new Vector3(0.20f, 0.34f, 0.84f),
                    Jugadas.Checador => new Vector3(0.24f, 0.34f, 0.14f), Jugadas.Trapeador => new Vector3(0.30f, 0.50f, 0.24f), Jugadas.Termo => new Vector3(0.16f, 0.30f, 0.16f), _ => new Vector3(0.20f, 0.20f, 0.20f),
                });
                m.id = p[1];
                m.grupo = grupo;
                if (p[1] == Jugadas.Cajon) { m.cajon = T($"cajon_maestra_{grupo}").GetComponent<Cajon>(); t.SetParent(m.cajon.transform, true); }      // sale con él
            }
            Hojas();
        }

        static void Hojas()
        {
            foreach (var t in Todos("pagina_manual_"))
            {
                foreach (var c in t.GetComponents<Collider>()) Object.DestroyImmediate(c);
                Marcar<PaginaManual>(t, new Vector3(0, 0.05f, 0), new Vector3(0.28f, 0.14f, 0.32f)).numero = t.name[^1] - '0';
            }
        }

        static void Rincon(string punto, string donde, Vector3 tam)
        {
            var e = Marcar<Escondite>(T(punto), Vector3.zero, tam);
            e.id = punto;
            e.donde = donde;
        }

        static PuertaMueble PuertaDeMueble(string pieza, string nombre, float grados)
        {
            var t = T(pieza);
            var p = t.gameObject.AddComponent<PuertaMueble>();
            p.nombre = nombre;
            p.anguloAbierta = Giro(t, grados);
            return p;
        }

        /// Juana, detrás de la barra y viendo a los clientes. Se puede apuntar a la caja a través de ella.
        static void CrearJuana(MeshFilter[] muestras)
        {
            var go = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Modelos/Personajes/juana.fbx"));
            go.name = "Juana";
            var p = T("npc_juana").position;
            go.transform.SetPositionAndRotation(new Vector3(p.x, 0.03f, p.z), Quaternion.Euler(0, 90f, 0));     // los modelos miran hacia su -z: así ve al poniente
            var cap = go.AddComponent<CapsuleCollider>();
            cap.center = new Vector3(0, 0.79f, 0); cap.height = 1.58f; cap.radius = 0.26f;
            go.AddComponent<Testigo>();
            go.AddComponent<Juana>().voces = Voces("juana");
            // pedirle a ella es lo mismo que ir a la caja
            var pedido = go.AddComponent<Cafeteria>();
            pedido.muestras = muestras;
            pedido.texto = "Pedirle a Juana";
        }

        /// Monitoreo y lo demás que se usa en la oficina de la directora.
        static void CrearOficina()
        {
            var m = Marcar<Monitoreo>(T("monitoreo"), Vector3.zero, new Vector3(0.14f, 0.80f, 1.12f));
            m.pantallas = Enumerable.Range(0, 4).Select(i => T($"monitor_{i}").GetComponent<Renderer>()).ToArray();
            m.material = NbpRebanada.Unlit("Pantalla TV");
            foreach (var r in m.pantallas) Object.DestroyImmediate(r.GetComponent<Collider>());
            void Cosa(string punto, Cosa cual, Vector3 tam) => Marcar<CosaDireccion>(T(punto), Vector3.zero, tam).cosa = cual;
            Cosa("grabadora", Nbp.Cosa.Grabadora, new Vector3(0.34f, 0.16f, 0.46f));
            Cosa("telefono_direccion", Nbp.Cosa.Telefono, new Vector3(0.24f, 0.16f, 0.26f));
            Cosa("expedientes", Nbp.Cosa.Expedientes, new Vector3(0.14f, 0.90f, 0.46f));
            Cosa("impresora", Nbp.Cosa.Impresora, new Vector3(0.50f, 0.30f, 0.42f));
            Cosa("caja_fuerte", Nbp.Cosa.CajaFuerte, new Vector3(0.50f, 0.56f, 0.14f));
            Cosa("microfono", Nbp.Cosa.Microfono, new Vector3(0.18f, 0.30f, 0.20f));
            Cosa("llavero", Nbp.Cosa.Llavero, new Vector3(0.36f, 0.46f, 0.12f));
            // los tres gabinetes bajo la ventana: toallas y remedio, un hueco para esconder y la libreta
            for (int k = 1; k <= 3; k++) PuertaDeMueble($"gabinete_{k}", "el gabinete", 100f).deDireccion = true;
            Marcar<CosaGuardada>(T("guarda_toallas_dir"), new Vector3(0, -0.05f, -0.06f), new Vector3(0.26f, 0.26f, 0.30f)).tipo = TipoGuardado.ToallasDireccion;
            Marcar<CosaGuardada>(T("guarda_remedio"), Vector3.zero, new Vector3(0.12f, 0.20f, 0.18f)).tipo = TipoGuardado.Remedio;
            Marcar<CosaGuardada>(T("guarda_libreta"), Vector3.zero, new Vector3(0.24f, 0.10f, 0.26f)).tipo = TipoGuardado.Libreta;
            Rincon("esconde_gabinete_2", "el gabinete de la directora", new Vector3(0.48f, 0.34f, 0.34f));
        }

        /// Una tarjeta vieja que alguien dejó.
        static void EsconderCredencial()
        {
            var go = T("credencial_buceo").gameObject;
            foreach (var malla in go.GetComponents<Collider>()) Object.DestroyImmediate(malla);
            var c = go.AddComponent<BoxCollider>();
            c.isTrigger = true;
            c.center = new Vector3(0.04f, 0.08f, 0f);
            c.size = new Vector3(0.34f, 0.18f, 0.28f);                       // que se pueda apuntar a algo tan chico
            go.AddComponent<Credencial>();
        }

        /// Lo que siempre está: el sistema, de dónde suena la bomba y las bocinas del pasillo.
        static void CrearMaquinas(GameObject sistema)
        {
            sistema.AddComponent<CuartoDeMaquinas>().bomba = T("bomba");
            foreach (var t in Todos("bocina_").Where(t => t.GetComponent<Renderer>() == null)) t.gameObject.AddComponent<Altavoz>();
        }

        /// El cuarto de máquinas: un interruptor por circuito, los medidores y todo lo que se usa con la mano.
        static string CrearZonaMaquinas()
        {
            Nueva("kinder_maquinas");
            var apagado = NbpRebanada.Lit("Foco apagado", "#27402E", 1f, 0.5f);
            foreach (var t in Todos("interruptor_"))
            {
                string id = t.name.Substring("interruptor_".Length);
                var i = Marcar<Interruptor>(t, new Vector3(-0.04f, 0f, 0), new Vector3(0.16f, 0.36f, 0.26f));
                i.circuito = id;
                i.nombre = id switch { "administracion" => "Oficinas", "banos" => "Baños", "camaras" => "Cámaras", "bomba" => "Bomba de agua", "filtro" => "Filtro de la alberca", "caldera" => "Caldera de la alberca", "general" => "Interruptor general", _ => char.ToUpper(id[0]) + id.Substring(1) };
                i.palanca = T("palanca_" + id);
                i.foco = T("foco_" + id).GetComponent<Renderer>();
                i.apagado = apagado;
                foreach (var x in new[] { i.palanca, i.foco.transform }) Object.DestroyImmediate(x.GetComponent<Collider>());
            }
            foreach (var c in Energia.Circuitos) T("interruptor_" + c);            // avisa si falta alguno
            void Poner(string punto, TipoAparato tipo, Vector3 tam, string gira = null)
            {
                var a = Marcar<Aparato>(T("aparato_" + punto), Vector3.zero, tam);
                a.tipo = tipo;
                if (gira == null) return;
                a.gira = T("gira_" + gira);
                Object.DestroyImmediate(a.gira.GetComponent<Collider>());
            }
            Poner("bomba", TipoAparato.Bomba, new Vector3(0.50f, 0.62f, 1.05f));
            Poner("valvula_banos", TipoAparato.ValvulaBanos, new Vector3(0.20f, 0.30f, 0.30f), "valvula_banos");
            Poner("valvula_alberca", TipoAparato.ValvulaAlberca, new Vector3(0.20f, 0.30f, 0.30f), "valvula_alberca");
            Poner("llenar", TipoAparato.LlenarAlberca, new Vector3(0.10f, 0.20f, 0.22f), "llenar");
            Poner("valvula_p2", TipoAparato.ValvulaPozo, new Vector3(0.24f, 0.34f, 0.34f), "valvula_p2");
            Poner("filtro", TipoAparato.Filtro, new Vector3(0.74f, 0.56f, 0.74f), "filtro");
            Poner("caldera", TipoAparato.Caldera, new Vector3(0.96f, 0.44f, 0.14f), "caldera");
            Poner("purga", TipoAparato.Purga, new Vector3(0.22f, 0.24f, 0.32f), "purga");
            Poner("radio", TipoAparato.Radio, new Vector3(0.22f, 0.26f, 0.40f));
            Poner("extintor", TipoAparato.Extintor, new Vector3(0.24f, 0.70f, 0.24f));
            Poner("extractor", TipoAparato.Extractor, new Vector3(0.12f, 0.20f, 0.18f));
            Poner("trafo", TipoAparato.Transformador, new Vector3(0.14f, 0.90f, 0.60f));
            var m = new GameObject("Medidores").AddComponent<Medidores>();
            m.nivelBanos = T("nivel_banos"); m.nivelAlberca = T("nivel_alberca");
            m.bomba = T("gira_bomba"); m.extractor = T("gira_extractor");
            m.presionBomba = T("gira_presion_bomba"); m.termometro = T("gira_termometro"); m.presionCaldera = T("gira_presion_caldera"); m.presionFiltro = T("gira_presion_filtro");
            m.nivelSemi = T("nivel_semiolimpica"); m.nivelP2 = T("gira_nivel_p2");
            m.focoLlenado = T("foco_llenado").GetComponent<Renderer>();
            m.focoApagado = apagado;
            m.mirilla = T("cal_mirilla").GetComponent<Renderer>();
            m.caldera = T("aparato_caldera"); m.transformador = T("aparato_trafo");
            foreach (var x in new[] { m.nivelBanos, m.nivelAlberca, m.bomba, m.extractor, m.presionBomba, m.termometro, m.presionCaldera, m.presionFiltro, m.nivelSemi, m.nivelP2, m.focoLlenado.transform, m.mirilla.transform }) Object.DestroyImmediate(x.GetComponent<Collider>());
            var llave = T("objeto_llave_inglesa").gameObject;
            Cuerpo(llave, 0.6f).collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;
            llave.AddComponent<MeshCollider>().convex = true;
            llave.AddComponent<Agarrable>().nombre = "la llave inglesa";
            Ambientar();
            return GuardarZona($"{Zonas}/Maquinas.unity");
        }

        static readonly Dictionary<string, string> LugarDeCamara = new() { ["entrada"] = "Entrada", ["pasillo"] = "Pasillo", ["juegos"] = "Patio de juegos", ["explanada"] = "Explanada", ["alberca"] = "Alberca", ["cafeteria"] = "Cafetería" };

        /// Cámaras solo en áreas comunes: si alguna quedara en un baño o vestidor, no se arma la escena.
        static void Camaras()
        {
            foreach (var t in Todos("camara_").Where(t => !t.name.EndsWith("_mira")))
            {
                string id = t.name.Substring("camara_".Length);
                if (!LugarDeCamara.TryGetValue(id, out var lugar)) throw new System.Exception($"La cámara «{id}» no está en la lista de áreas comunes");
                Object.DestroyImmediate(t.GetComponent<Collider>());
                var c = t.gameObject.AddComponent<CamaraSeguridad>();
                c.id = id;
                c.lugar = lugar;
                c.mira = T(t.name + "_mira");
                c.focoApagado = NbpRebanada.Lit("Foco apagado", "#27402E", 1f, 0.5f);
            }
        }

        static string CrearSentencias()
        {
            Nueva("kinder_sentencias");
            Ambientar();
            return GuardarZona($"{Zonas}/Sentencias.unity");
        }

        // ================================================================ ayudantes

        public static GameObject Nueva(string fbx)
        {
            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var asset = AssetDatabase.LoadAssetAtPath<GameObject>($"Assets/Modelos/{fbx}.fbx");
            if (asset == null) throw new System.Exception($"Falta {fbx}.fbx: corre primero python3 game/blender/build_all.py");
            modelo = (GameObject)PrefabUtility.InstantiatePrefab(asset);
            PrefabUtility.UnpackPrefabInstance(modelo, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
            modelo.name = fbx;
            foreach (var r in modelo.GetComponentsInChildren<Renderer>())
                if (SinSombra.IsMatch(r.name)) r.shadowCastingMode = ShadowCastingMode.Off;
            // las manchas son calcas y las hojas son tarjetas: no deben estorbar al caminar, a las puertas ni a la mira
            foreach (var r in modelo.GetComponentsInChildren<Renderer>().Where(r => Regex.IsMatch(r.name, "^static_(calca|follaje)") && r.GetComponent<Collider>()))
                Object.DestroyImmediate(r.GetComponent<Collider>());
            foreach (var r in modelo.GetComponentsInChildren<Renderer>().Where(r => r.name == "static_solo_sombra"))
            {
                r.shadowCastingMode = ShadowCastingMode.ShadowsOnly;
                Object.DestroyImmediate(r.GetComponent<Collider>());
            }
            return modelo;
        }

        static string Guardar(string ruta)
        {
            EditorSceneManager.SaveScene(UnityEngine.SceneManagement.SceneManager.GetActiveScene(), ruta);
            Debug.Log("[NBP] escena lista: " + ruta);
            return ruta;
        }

        /// Agua que corre: casi transparente y con brillo, no el azul de plástico del charco.
        public static Material AguaCorriente()
        {
            var m = NbpRebanada.Lit("Agua corriente", "#E4F1F6", 0.46f, 0.96f);
            m.SetColor("_BaseColor", new Color(0.92f, 0.97f, 1f, 0.55f));
            m.SetColor("_EmissionColor", new Color(0.24f, 0.29f, 0.32f));          // el agua recoge luz de todos lados: sin esto se pierde contra el azulejo
            m.EnableKeyword("_EMISSION");
            m.globalIlluminationFlags = MaterialGlobalIlluminationFlags.None;
            m.SetFloat("_Cull", (float)CullMode.Off);
            EditorUtility.SetDirty(m);
            return m;
        }

        /// Materiales del papel (texturas de texturas_kinder.py) y la regla de quién recoge en esta zona.
        public static void PapelDeZona(string zona, bool pasaLaIntendenta)
        {
            var p = new GameObject("PapelEnZona").AddComponent<PapelEnZona>();
            p.zona = zona;
            p.pasaLaIntendenta = pasaLaIntendenta;
            p.materiales = MaterialesDePapel();
        }

        public static MaterialesPapel MaterialesDePapel() => new()
        {
            limpio = MaterialPapel("limpio", 0.08f), mojado = MaterialPapel("mojado", 0.72f), pipi = MaterialPapel("pipi", 0.35f), popo = MaterialPapel("popo", 0.3f),
            manchaPipi = MaterialMancha("pipi", 0.75f), manchaPopo = MaterialMancha("popo", 0.45f), rojo = MaterialPapel("rojo", 0.2f), manchaRojo = MaterialMancha("rojo", 0.5f), telaPipi = MaterialTela("pipi"), telaPopo = MaterialTela("popo"), trozo = NbpRebanada.Lit("Trozo", "#5A3617", 1f, 0.42f), charquito = MaterialMancha("charquito", 0.85f), salpicaPipi = MaterialMancha("salpica_pipi", 0.8f), salpicaPopo = MaterialMancha("salpica_popo", 0.5f),
        };

        static Material MaterialMancha(string como, float brillo)
        {
            var m = NbpRebanada.Lit("Mancha " + como, "#FFFFFF", 0.99f, brillo);      // menos de 1: transparente
            m.SetTexture("_BaseMap", AssetDatabase.LoadAssetAtPath<Texture2D>($"Assets/Texturas/Papel/{(como == "charquito" || como.StartsWith("salpica_") ? como : "rastro_" + como)}.png"));
            EditorUtility.SetDirty(m);
            return m;
        }

        /// Manchas sobre la piel de la mano: recorte por alfa, y cuánto cubre lo decide el corte.
        static Material MaterialMugre(string como)
        {
            string ruta = $"{Mats}/Mugre {como}.mat";
            var sombreado = Shader.Find("Nbp/Mugre") ?? throw new System.Exception("Falta Assets/Shaders/Mugre.shader");
            var m = AssetDatabase.LoadAssetAtPath<Material>(ruta);
            if (m == null) { m = new Material(sombreado); AssetDatabase.CreateAsset(m, ruta); }
            m.shader = sombreado;
            m.shaderKeywords = new string[0];
            m.renderQueue = -1;
            m.SetTexture("_BaseMap", AssetDatabase.LoadAssetAtPath<Texture2D>($"Assets/Texturas/Papel/mugre_{como}.png"));
            // cada color cae en otro lado, para que se vean los dos si se juntan
            m.SetTextureOffset("_BaseMap", como == "pipi" ? new Vector2(0.37f, 0.61f) : como == "rojo" ? new Vector2(0.71f, 0.23f) : Vector2.zero);
            m.SetTextureScale("_BaseMap", Vector2.one * 11f);          // la piel trae 1.7 m por unidad de textura: así una mancha mide varios centímetros
            m.SetFloat("_Mojado", como == "popo" ? 0.10f : 0.35f);
            EditorUtility.SetDirty(m);
            return m;
        }

        /// La mancha de la ropa va centrada en el pivote de la prenda (Blender da las coordenadas en metros).
        static Material MaterialTela(string como)
        {
            var m = NbpRebanada.Lit("Tela " + como, "#FFFFFF", 0.99f, 0.25f);
            m.SetTexture("_BaseMap", AssetDatabase.LoadAssetAtPath<Texture2D>($"Assets/Texturas/Papel/tela_{como}.png"));
            m.SetTextureScale("_BaseMap", Vector2.one / 0.34f);
            m.SetTextureOffset("_BaseMap", new Vector2(0.5f, como == "popo" ? 0.62f : 0.42f));
            EditorUtility.SetDirty(m);
            return m;
        }

        static Material MaterialPapel(string como, float brillo)
        {
            var m = NbpRebanada.Lit("Papel " + como, "#FFFFFF", 1f, brillo);
            m.SetTexture("_BaseMap", AssetDatabase.LoadAssetAtPath<Texture2D>($"Assets/Texturas/Papel/papel_{como}.png"));
            EditorUtility.SetDirty(m);
            return m;
        }

        /// Rollo de papel. afuera = hacia dónde sale de la pared; direccion = hacia dónde se riega por el piso.
        public static void Papel(Transform t, string zona, Vector3 afuera, Vector3 direccion, float alcance)
        {
            var r = Marcar<RolloPapel>(t, Vector3.zero, new Vector3(0.18f, 0.22f, 0.24f));
            r.zona = zona;
            r.rollo = T("rollo_" + t.name.Substring("papel_".Length));
            r.afuera = afuera;
            r.direccion = direccion.normalized;
            r.alcance = alcance;
            var c = r.rollo.GetComponent<Collider>();
            if (c) Object.DestroyImmediate(c);
        }

        public static void Bote(Transform t, float radio, float alto) =>
            Marcar<Basurero>(t, new Vector3(0, -alto / 2f + 0.02f, 0), new Vector3(radio * 2f, alto, radio * 2f)).radio = radio;

        public static void Wc(Transform t, Material agua, string zona)
        {
            var w = Marcar<Inodoro>(t, new Vector3(0, 0.08f, 0.05f), new Vector3(0.46f, 0.75f, 0.7f));
            w.superficie = NbpRebanada.Lit("Agua taza", "#C4DAD8", 0.60f, 0.97f);
            w.superficie.SetFloat("_Cull", (float)CullMode.Off);
            EditorUtility.SetDirty(w.superficie);
            // lo que escurre por la cerámica: una película tenue, no hilos blancos
            w.corriente = NbpRebanada.Lit("Agua escurriendo", "#DCECEE", 0.20f, 0.98f);
            w.corriente.SetFloat("_Cull", (float)CullMode.Off);
            EditorUtility.SetDirty(w.corriente);
            w.zona = zona;
            w.descompuesto = t.name.EndsWith("_roto");
            w.palanca = T("jala_" + t.name.Substring("inodoro_".Length));
            w.descarga = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Audio/Muebles/descarga_inodoro.wav")
                ?? throw new System.Exception("Falta Assets/Audio/Muebles/descarga_inodoro.wav");
        }

        static void CrearDirectora()
        {
            var go = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Modelos/Personajes/directora.fbx"));
            go.name = "Directora";
            var donde = T("directora_silla").position;
            go.transform.SetPositionAndRotation(new Vector3(donde.x, 0.03f, donde.z), Quaternion.Euler(0, 180f, 0));     // detrás del escritorio, viendo a la puerta
            var cap = go.AddComponent<CapsuleCollider>();
            cap.center = new Vector3(0, 0.65f, 0); cap.height = 1.3f; cap.radius = 0.32f;
            go.AddComponent<Testigo>();
            var d = go.AddComponent<Directora>();
            d.voces = Voces("directora");
            d.boton = T("directora_boton");
            d.salida = Enumerable.Range(0, 4).Select(i => T($"directora_ruta_{i}")).ToArray();
            d.salones = new[] { 1, 2, 3, 4 }.Select(n => T($"salon_{n}_afuera")).ToArray();
            d.puertas = new[] { 1, 2, 3, 4 }.Select(n => T($"puerta_salon_{n}")).ToArray();
            d.junta = Ruta(Agenda.Junta, "juntadir").puntos;
            go.AddComponent<PedirPermiso>();
        }

        /// Las cuatro maestras. La que se escoge para jugar no aparece: es quien ve por los ojos.
        static void CrearCompaneras()
        {
            for (int g = 1; g <= Agenda.Grupos; g++)
            {
                string id = Cuenta.Ids[g - 1];
                var go = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>($"Assets/Modelos/Personajes/{id}.fbx"));
                go.name = Cuenta.Nombre(id);
                float alto = Alto(go);
                var cap = go.AddComponent<CapsuleCollider>();
                cap.center = new Vector3(0, alto / 2f, 0); cap.height = alto; cap.radius = 0.26f;
                go.AddComponent<Testigo>();
                var c = go.AddComponent<Companera>();
                c.grupo = g;
                c.voces = Voces("companera", id);
                go.AddComponent<Espalda>();
                c.caminos = Enumerable.Range(1, Agenda.Grupos).Select(n => "salon_" + n).Where(s => s == "salon_" + g).Concat(new[] { "alberca", "biblioteca", "audiovisual", "comedor" })
                    .Select(s => Ruta(s, s)).Append(Ruta(Agenda.Patio, "patio_" + g)).Append(Ruta(Agenda.Reja, "jardin_" + g)).Append(Ruta(Agenda.Junta, "junta" + g)).ToArray();
                go.transform.position = c.caminos[0].puntos[^1].position;
                Debug.Log($"[NBP] maestra {go.name}: {alto:F2} m");
            }
        }

        /// La del grupo 1 con su traje deportivo: sale del vestidor a dar la clase de natación.
        static void CrearNadadora()
        {
            string id = Cuenta.Ids[0];
            var go = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>($"Assets/Modelos/Personajes/{id}_traje.fbx"));
            go.name = Cuenta.Nombre(id) + " natación";
            float alto = Alto(go);
            var cap = go.AddComponent<CapsuleCollider>();
            cap.center = new Vector3(0, alto / 2f, 0); cap.height = alto; cap.radius = 0.24f; cap.isTrigger = true;
            go.AddComponent<Testigo>();
            go.AddComponent<MaestraNadadora>().voces = Voces("companera", id);
            go.transform.position = new Vector3(10.9f, 0.03f, 15.17f);
        }

        static readonly Dictionary<string, Transform[]> rutas = new();

        /// Los puntos «va_<lugar>_N» en orden; el último queda viendo hacia «va_<lugar>_mira».
        static Companera.Camino Ruta(string sala, string lugar)
        {
            if (!rutas.TryGetValue(lugar, out var p) || p[0] == null)
            {
                p = Todos($"va_{lugar}_").Where(t => Regex.IsMatch(t.name, @"_\d$")).OrderBy(t => t.name).ToArray();
                if (p.Length == 0) throw new System.Exception($"No hay camino a «{lugar}»");
                p[^1].LookAt(T($"va_{lugar}_mira"));
                rutas[lugar] = p;
            }
            return new Companera.Camino { sala = sala, puntos = p };
        }

        /// Veinte niños de seis modelos distintos. El traje de natación es la misma malla con otra textura.
        static void CrearNinos(GameObject sistema)
        {
            string[] modelos = { "nina_1", "nino_1", "nina_2", "nino_2", "nina_3", "nino_3" };
            for (int k = 0; k < Grupos.Primeros + Grupos.Segundos; k++)
            {
                string m = modelos[k % modelos.Length];
                var go = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>($"Assets/Modelos/Personajes/{m}.fbx"));
                go.name = "Nino_" + k;
                go.transform.localScale = Vector3.one * (1.03f + 0.09f * Mathf.Repeat(k * 0.37f, 1f));
                var cap = go.AddComponent<CapsuleCollider>();
                cap.center = new Vector3(0, 0.5f, 0); cap.height = 1f; cap.radius = 0.16f; cap.isTrigger = true;      // que no la atoren
                var t = go.AddComponent<Testigo>();
                t.alcanceVista = 8f;
                var n = go.AddComponent<Nino>();
                n.numero = k;
                n.voces = Voces("ninos");
                n.uniforme = go.GetComponentInChildren<SkinnedMeshRenderer>().sharedMaterials;
                n.natacion = n.uniforme.Select(u => DeNatacion(m, u)).ToArray();
                foreach (var r in go.GetComponentsInChildren<SkinnedMeshRenderer>()) r.quality = SkinQuality.Bone2;
                foreach (var r in go.GetComponentsInChildren<Renderer>()) r.shadowCastingMode = ShadowCastingMode.Off;      // su sombra costaría otro tanto
            }
            var gr = sistema.AddComponent<Grupos>();
            gr.reja = T("reja");
            gr.afuera = Enumerable.Range(1, Agenda.Grupos).Select(n => T($"va_salon_{n}_0")).ToArray();
            gr.dentro = Enumerable.Range(1, Agenda.Grupos).Select(n => T($"va_salon_{n}_1")).ToArray();
        }

        static Material DeNatacion(string modeloNino, Material uniforme)
        {
            string ruta = $"{Mats}/{uniforme.name.Replace('.', ' ')} natacion.mat";
            var m = AssetDatabase.LoadAssetAtPath<Material>(ruta);
            if (m == null) AssetDatabase.CreateAsset(m = new Material(uniforme), ruta);
            m.CopyPropertiesFromMaterial(uniforme);
            m.SetTexture("_BaseMap", AssetDatabase.LoadAssetAtPath<Texture2D>($"Assets/Modelos/Personajes/{modeloNino}_texturas/atlas_natacion.png") ?? throw new System.Exception("Falta el traje de " + modeloNino));
            EditorUtility.SetDirty(m);
            return m;
        }

        static void CrearIntendenta()
        {
            var go = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Modelos/Personajes/intendenta.fbx"));
            go.name = "Intendenta";
            var casa = T("intendenta_casa");
            go.transform.position = new Vector3(casa.position.x, 0, casa.position.z);
            var cap = go.AddComponent<CapsuleCollider>();
            cap.center = new Vector3(0, 0.82f, 0); cap.height = 1.64f; cap.radius = 0.3f;
            go.AddComponent<Testigo>();
            var p = go.AddComponent<Intendenta>();
            p.velocidadCaminar = 1.25f;
            p.campus = Rect("campus");
            p.casa = casa;
            p.salida = T("intendenta_salida");
            p.maquinasAfuera = T("maquinas_afuera");
            p.maquinasDentro = T("maquinas_dentro");
            p.tablero = T("maquinas_tablero");
            p.vozAsco = Voz("iuggg-intendenta");
            p.voces = Voces("intendenta");
            p.banos = new[] { "maestras", "ninas", "ninos" }.Select(b => new Intendenta.Bano
            {
                nombre = b, afuera = T($"limpieza_{b}_afuera"), dentro = T($"limpieza_{b}_dentro"), centro = T($"limpieza_{b}_centro"),
                accesible = T($"limpieza_{b}_accesible"), sala = Rect($"sala_banos_{b}"),
            }).ToArray();
        }

        /// Voz grabada por el personal, ya convertida con «nbp.sh voces». Si todavía no está, el juego usa solo el globo de texto.
        static AudioClip Voz(string nombre)
        {
            var c = AssetDatabase.LoadAssetAtPath<AudioClip>($"Assets/Audio/Voces/{nombre}.wav");
            if (c == null) Debug.Log($"[NBP] voz pendiente: {nombre} (por ahora solo texto)");
            return c;
        }

        /// Las grabaciones de un personaje que ya existan (ver docs/juego-guion-voces.md).
        public static AudioClip[] Voces(string quien, string voz = null)
        {
            var ids = Frases.Por.Where(f => f.Key.StartsWith(quien + "-")).SelectMany(f => f.Value.Select((_, i) => Frases.Id(f.Key, i))).ToArray();
            var clips = ids.Select(id => AssetDatabase.LoadAssetAtPath<AudioClip>($"Assets/Audio/Voces/{(voz == null ? id : id.Replace(quien, voz))}.wav")).Where(c => c != null).ToArray();
            Debug.Log($"[NBP] voces de {voz ?? quien}: {clips.Length} grabadas de {ids.Length}");
            return clips;
        }

        /// Todas las grabaciones ya cortadas con «nbp.sh sonidos»: Assets/Audio/Cuerpo/pedo_01.wav, tacon_01.wav, timbre_01.wav…
        static BancoSonidos.Grupo[] Grabaciones()
        {
            const string carpeta = "Assets/Audio/Cuerpo";
            var g = !Directory.Exists(carpeta) ? new BancoSonidos.Grupo[0] : Directory.GetFiles(carpeta, "*_*.wav").OrderBy(f => f)
                .GroupBy(f => Regex.Replace(Path.GetFileNameWithoutExtension(f), @"_\d+$", ""))
                .Select(x => new BancoSonidos.Grupo { nombre = x.Key, clips = x.Select(f => AssetDatabase.LoadAssetAtPath<AudioClip>(f)).Where(a => a != null).ToArray() }).ToArray();
            Debug.Log($"[NBP] sonidos grabados: {(g.Length > 0 ? string.Join(", ", g.Select(x => $"{x.nombre} ({x.clips.Length})")) : "ninguno; todos se generan por código")}");
            return g;
        }

        /// Un DVD por TV: «dvd_X» controla a «tv_X». Los discos son los MP4 que haya en StreamingAssets/videos.
        public static void Dvds()
        {
            var discos = Directory.GetFiles("Assets/StreamingAssets/videos", "*.mp4").OrderBy(f => f).Select(f => "videos/" + Path.GetFileName(f)).ToArray();
            foreach (var t in Todos("dvd_"))
            {
                string id = t.name.Substring("dvd_".Length);
                var d = Marcar<ReproductorDvd>(t, new Vector3(-0.08f, 0.02f, 0), new Vector3(0.28f, 0.14f, 0.46f));
                d.tv = T("tv_" + id).GetComponent<Television>();
                d.charola = T("charola_" + id);
                d.discos = discos;
                Object.DestroyImmediate(d.charola.GetComponent<Collider>());
            }
        }

        /// La punta cónica del crayón, para que no sea un cilindro liso.
        static void PuntaDeCrayon(GameObject crayon)
        {
            const string ruta = Mats + "/Punta crayon.asset";
            var malla = AssetDatabase.LoadAssetAtPath<Mesh>(ruta);
            if (malla == null)
            {
                const int n = 12;
                var v = new List<Vector3>(); var t = new List<int>();
                for (int i = 0; i < n; i++)
                {
                    Vector3 P(int k) => new(Mathf.Cos(k * Mathf.PI * 2 / n) * 0.42f, 0, Mathf.Sin(k * Mathf.PI * 2 / n) * 0.42f);
                    t.AddRange(new[] { v.Count, v.Count + 1, v.Count + 2 });
                    v.Add(P(i)); v.Add(new Vector3(0, 0.24f, 0)); v.Add(P(i + 1));
                }
                malla = new Mesh { name = "punta" };
                malla.SetVertices(v); malla.SetTriangles(t, 0); malla.RecalculateNormals(); malla.RecalculateBounds();
                AssetDatabase.CreateAsset(malla, ruta);
            }
            var punta = new GameObject("punta", typeof(MeshFilter), typeof(MeshRenderer));
            punta.transform.SetParent(crayon.transform, false);
            punta.transform.localPosition = Vector3.up;
            punta.GetComponent<MeshFilter>().sharedMesh = malla;
            punta.GetComponent<Renderer>().sharedMaterial = crayon.GetComponent<Renderer>().sharedMaterial;
        }

        /// El cuerpo que se ve en el espejo: uno con su ropa y otro con el traje de baño. Los modelos miran hacia su -z.
        static CuerpoMaestra CuerpoEntero(Transform maestra, string modeloPersona, bool traje)
        {
            var go = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>($"Assets/Modelos/Personajes/{modeloPersona}.fbx"));
            go.name = "Cuerpo_" + modeloPersona;
            go.transform.SetParent(maestra, false);
            go.transform.localRotation = Quaternion.Euler(0, 180f, 0);
            go.transform.localScale = Vector3.one * (1.74f / Alto(go));      // sus ojos en primera persona van a 1.62
            foreach (var t in go.GetComponentsInChildren<Transform>(true)) t.gameObject.layer = Capas.SoloEspejo;
            foreach (var r in go.GetComponentsInChildren<Renderer>(true)) r.shadowCastingMode = ShadowCastingMode.Off;
            go.AddComponent<Testigo>();
            var c = go.AddComponent<CuerpoMaestra>();
            c.traje = traje;
            return c;
        }

        /// Estatura de un modelo recién puesto, en metros.
        static float Alto(GameObject go)
        {
            float alto = 0f;
            foreach (var r in go.GetComponentsInChildren<SkinnedMeshRenderer>(true)) alto = Mathf.Max(alto, r.bounds.max.y - go.transform.position.y);
            return alto;
        }

        /// La mano de la maestra va pegada a la cámara.
        static void CrearMano(Transform camara)
        {
            var go = new GameObject("Mano");
            go.transform.SetParent(camara, false);
            var modeloMano = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Modelos/Personajes/mano_maestra.fbx"));
            modeloMano.name = "modelo";
            modeloMano.transform.SetParent(go.transform, false);
            var m = go.AddComponent<ManoMaestra>();
            m.modelo = modeloMano.transform;
            foreach (var t in go.GetComponentsInChildren<Transform>(true)) t.gameObject.layer = Capas.SoloOjos;
        }

        // ================================================================ ambientación: relojes, ventiladores, tubos que parpadean

        public static void Ambientar()
        {
            foreach (var t in Todos("meneo_"))
            {
                var c = t.GetComponent<Collider>();
                if (c) Object.DestroyImmediate(c);
                t.gameObject.AddComponent<Meneo>();
            }
            Asientos();
            Camaras();
            foreach (var frente in Todos("reloj_").Where(t => t.name.EndsWith("_frente")))
            {
                var n = frente.name.Substring(0, frente.name.Length - "_frente".Length);
                var r = frente.gameObject.AddComponent<RelojPared>();
                r.hora = T(n + "_hora");
                r.minuto = T(n + "_minuto");
                r.frente = (frente.position - r.hora.position).normalized;
            }
            foreach (var t in Todos("ventilador_"))
            {
                var c = t.GetComponent<Collider>();
                if (c) Object.DestroyImmediate(c);
                t.gameObject.AddComponent<Ventilador>().vueltasPorSegundo = Random.Range(1.1f, 1.8f);
            }
            foreach (var t in Todos("tubo_parpadea_"))
            {
                var p = t.gameObject.AddComponent<LuzParpadeante>();
                p.prendido = ColorPlano("Tubo prendido", "#FFF6E0");
                p.apagado = NbpRebanada.Lit("Tubo apagado", "#A9A89F", 1f, 0.4f);
                var go = new GameObject("luz_" + t.name);
                go.transform.position = t.GetComponent<Renderer>().bounds.center + Vector3.down * 0.25f;
                var l = go.AddComponent<Light>();
                l.type = LightType.Point;
                l.range = 4.5f;
                l.intensity = 1.6f;
                l.color = new Color(1f, 0.95f, 0.85f);
                l.shadows = LightShadows.None;
                p.luz = l;
            }
            Apagadores();
        }

        /// Un lugar para sentarse por cada punto «asiento_<nombre>_g<giro>» de Blender.
        static void Asientos()
        {
            int n = 0;
            foreach (var t in Todos("asiento_"))
            {
                var m = Regex.Match(t.name, @"_g(\d+)$");
                if (!m.Success) throw new System.Exception($"El asiento «{t.name}» no dice hacia dónde ve");
                Marcar<Asiento>(t, new Vector3(0, 0.08f, 0), new Vector3(0.42f, 0.26f, 0.42f)).giro = float.Parse(m.Groups[1].Value);
                n++;
            }
            if (n > 0) Debug.Log($"[NBP] asientos en {modelo.name}: {n}");
        }

        /// Un apagador por cuarto: junta sus piezas fijas («static_material__cuarto»), sus lámparas, tubos y ventiladores.
        static void Apagadores()
        {
            var todos = new List<Apagador>();
            foreach (var t in Todos("apagador_"))
            {
                var a = Marcar<Apagador>(t, Vector3.zero, new Vector3(0.2f, 0.24f, 0.2f));
                a.sala = t.name.Substring("apagador_".Length);
                var suyas = modelo.GetComponentsInChildren<Renderer>(true).Where(r => r.name.EndsWith("__" + a.sala)).ToArray();
                if (suyas.Length == 0) throw new System.Exception($"El cuarto «{a.sala}» no tiene piezas propias (CUARTOS en kinder.py)");
                a.lamparas = suyas.Where(r => r.name.StartsWith("static_lampara")).ToArray();
                a.piezas = suyas.Except(a.lamparas).ToArray();
                var b = suyas[0].bounds;
                foreach (var r in suyas) b.Encapsulate(r.bounds);
                a.rect = RectZona.Desde(b.min, b.max);
                a.tuboApagado = NbpRebanada.Lit("Tubo apagado", "#A9A89F", 1f, 0.4f);
                a.tuboApagado.shader = AssetDatabase.LoadAssetAtPath<Shader>(ImportadorModelos.RutaShader);      // apagado también lleva la luz a oscuras: si no, se ve blanco
                EditorUtility.SetDirty(a.tuboApagado);
                a.teclaLuz = T("tecla_luz_" + a.sala);
                a.teclaVentilador = Todos("tecla_vent_" + a.sala).FirstOrDefault(x => x.name == "tecla_vent_" + a.sala);
                foreach (var k in new[] { a.teclaLuz, a.teclaVentilador }) if (k) Object.DestroyImmediate(k.GetComponent<Collider>());
                todos.Add(a);
            }
            // cada tubo y cada ventilador le toca al cuarto más chico que lo contiene
            Apagador De(Vector3 p) => todos.Where(a => a.rect.Contiene(new Vector2(p.x, p.z))).OrderBy(a => a.rect.Area).FirstOrDefault();
            foreach (var a in todos)
            {
                a.tubos = modelo.GetComponentsInChildren<LuzParpadeante>().Where(x => De(x.GetComponent<Renderer>().bounds.center) == a).ToArray();
                a.ventiladores = modelo.GetComponentsInChildren<Ventilador>().Where(x => De(x.transform.position) == a).ToArray();
                Debug.Log($"[NBP] apagador {a.sala}: {a.piezas.Length} piezas · {a.lamparas.Length + a.tubos.Length} lámparas · {a.ventiladores.Length} ventiladores");
            }
        }

        // ================================================================ luz horneada

        /// Prepara los cuartos para hornear: lo que no se mueve recibe mapa de luz y cada lámpara es una luz de área.
        /// Se guarda la escena, se hornea y se vuelve a guardar con sus mapas.
        public static string GuardarZona(string ruta)
        {
            foreach (var r in modelo.GetComponentsInChildren<Renderer>())
            {
                if (r.name.StartsWith("static_")) r.gameObject.layer = Capas.Cuartos;
                if (!r.name.StartsWith("static_") || Regex.IsMatch(r.name, "calca|vidrio|follaje|garrafon|letra|etiquetas|carteles|rotulos|palomita|gato|tela_guinda")) continue;
                GameObjectUtility.SetStaticEditorFlags(r.gameObject, StaticEditorFlags.ContributeGI);
                ((MeshRenderer)r).receiveGI = ReceiveGI.Lightmaps;
            }
            // con más lámparas por cuarto, cada una alumbra menos
            float fuerza = modelo.name switch { "kinder_alberca" => 32f, "kinder_biblioteca" => 8f, "kinder_banos" => 10f, _ => 12.5f };
            bool alberca = modelo.name == "kinder_alberca";
            var lamparas = Todos("foco_pozo_").Select(t => (area: (Light)null, halo: t.GetComponent<Light>(), t.position)).ToList();
            foreach (var t in Todos("luz_").Where(t => t.parent == modelo.transform))
            {
                var l = t.gameObject.AddComponent<Light>();
                l.type = LightType.Rectangle;
                l.lightmapBakeType = LightmapBakeType.Baked;
                l.areaSize = t.name.EndsWith("_x") ? new Vector2(1.1f, 0.14f) : new Vector2(0.14f, 1.1f);
                l.transform.rotation = Quaternion.LookRotation(Vector3.down, Vector3.forward);
                bool chica = t.name.Contains("_ves_");               // los vestidores son de 3 × 2 m: con la de la nave se ven quemados
                l.intensity = chica ? fuerza * 0.2f : fuerza;
                l.color = new Color(1f, 0.95f, 0.86f);
                l.range = alberca ? 14f : 9f;
                // el tubo también alumbra hacia los lados y al plafón
                var halo = new GameObject("halo_" + t.name).AddComponent<Light>();
                halo.transform.position = t.position + Vector3.down * 0.35f;
                halo.type = LightType.Point;
                halo.lightmapBakeType = LightmapBakeType.Baked;
                halo.shadows = LightShadows.Soft;
                halo.intensity = l.intensity * 0.11f;
                halo.range = l.range;
                halo.color = l.color;
                lamparas.Add((l, halo, t.position));
            }
            // casi sin luz de cielo: si no, se filtra por fuera del forro y pinta una línea blanca en las esquinas;
            // el día entra por las ventanas con el sol en tiempo real
            RenderSettings.ambientMode = AmbientMode.Flat;
            RenderSettings.ambientLight = new UnityEngine.Color(0.02f, 0.024f, 0.03f);
            Lightmapping.lightingSettings = new LightingSettings
            {
                name = "Interior", bakedGI = true, realtimeGI = false, autoGenerate = false,
                lightmapper = LightingSettings.Lightmapper.ProgressiveGPU, directionalityMode = LightmapsMode.NonDirectional,
                lightmapResolution = 16f, lightmapPadding = 3, lightmapMaxSize = 1024, lightmapCompression = LightmapCompression.None,
                directSampleCount = 32, indirectSampleCount = 256, environmentSampleCount = 128, maxBounces = 3,
                ao = true, aoMaxDistance = 0.6f, aoExponentIndirect = 1.4f, aoExponentDirect = 0.3f,
            };
            Guardar(ruta);
            float t0 = (float)EditorApplication.timeSinceStartup;
            HornearAOscuras(ruta, lamparas);
            bool ok = Lightmapping.Bake();
            Guardar(ruta);
            Debug.Log($"[NBP] luz horneada: {modelo.name} {(ok ? "bien" : "FALLÓ")} · {LightmapSettings.lightmaps.Length} mapas · {EditorApplication.timeSinceStartup - t0:F0} s");
            return ruta;
        }

        /// De qué cuarto se le cuela luz a cada uno: por el cristal de la barda, o por arriba de los muros bajos de los vestidores.
        static string VecinoDe(string sala) => sala == "pozo" || sala.StartsWith("vestidor_") ? "alberca" : sala == "alberca" ? "pozo" : "";

        /// Los mapas de cada cuarto con su lámpara apagada: uno con lo que entra por sus ventanas («vano_…» de Blender) y otro con lo que llega
        /// del cuarto de junto. Se guardan aparte del mapa principal y Apagador hace el cambio.
        static void HornearAOscuras(string ruta, List<(Light area, Light halo, Vector3 donde)> lamparas)
        {
            var cuartos = modelo.GetComponentsInChildren<Apagador>();
            if (cuartos.Length == 0) return;
            string carpeta = Path.Combine(Path.GetDirectoryName(ruta), Path.GetFileNameWithoutExtension(ruta), "Oscuras").Replace('\\', '/');
            AssetDatabase.DeleteAsset(carpeta);
            Directory.CreateDirectory(carpeta);
            AssetDatabase.Refresh();
            var piezas = modelo.GetComponentsInChildren<MeshRenderer>().Where(r => r.receiveGI == ReceiveGI.Lightmaps && GameObjectUtility.GetStaticEditorFlags(r.gameObject).HasFlag(StaticEditorFlags.ContributeGI)).ToArray();
            foreach (var a in cuartos)
            {
                a.vecino = VecinoDe(a.sala);
                a.horneadas = a.piezas.Concat(a.lamparas).Where(piezas.Contains).Select(r => new Apagador.Pieza { dibujo = r }).ToArray();
            }
            string SalaDe(Vector3 p) => cuartos.Where(a => a.rect.Contiene(new Vector2(p.x, p.z))).OrderBy(a => a.rect.Area).FirstOrDefault()?.sala ?? "";
            var plenas = lamparas.Select(l => (l.area, l.halo, l.halo.intensity, sala: SalaDe(l.donde))).ToList();
            void Prender(System.Func<string, bool> cuales, float resto)
            {
                foreach (var (area, halo, intensidad, sala) in plenas)
                {
                    bool si = cuales(sala);
                    if (area != null) area.enabled = si;
                    halo.enabled = si || resto > 0f;
                    halo.intensity = intensidad * (si ? 1f : resto);
                }
            }

            // las ventanas: un rectángulo de cielo en cada hueco. Un resto de luz pareja evita rincones sin nada en los cuartos cerrados
            var cielos = new List<Light>();
            foreach (var t in Todos("vano_"))
            {
                var m = Regex.Match(t.name, @"_([nsoe])_(\d+)_(\d+)_\d+$");
                if (!m.Success) throw new System.Exception($"La ventana «{t.name}» no dice su tamaño");
                var l = new GameObject("cielo_" + t.name).AddComponent<Light>();
                var hacia = m.Groups[1].Value switch { "n" => Vector3.back, "s" => Vector3.forward, "o" => Vector3.right, _ => Vector3.left };
                l.transform.SetPositionAndRotation(t.position + hacia * 0.10f, Quaternion.LookRotation(hacia + Vector3.down * 0.45f));      // el cielo está arriba: alumbra hacia el piso
                l.type = LightType.Rectangle;
                l.lightmapBakeType = LightmapBakeType.Baked;
                l.areaSize = new Vector2(int.Parse(m.Groups[2].Value) / 100f, int.Parse(m.Groups[3].Value) / 100f);
                l.intensity = 5.5f;
                l.range = 16f;
                l.color = UnityEngine.Color.white;
                cielos.Add(l);
            }
            // a oscuras hay poca luz y muy suave: con la cuarta parte de las muestras se ve igual y tarda mucho menos
            var fino = Lightmapping.lightingSettings;
            var (directas, indirectas, delCielo) = (fino.directSampleCount, fino.indirectSampleCount, fino.environmentSampleCount);
            (fino.directSampleCount, fino.indirectSampleCount, fino.environmentSampleCount) = (16, 72, 32);
            Prender(_ => false, 0.05f);
            Tomar("ventana", _ => true, (p, tex, st) => { p.ventana = tex; p.ventanaST = st; }, (a, c) => a.claroVentana = c);
            foreach (var l in cielos) Object.DestroyImmediate(l.gameObject);
            foreach (var fuente in cuartos.Select(a => a.vecino).Where(v => v != "").Distinct().ToArray())
            {
                Prender(s => s == fuente, 0f);
                Tomar("de_" + fuente, a => a.vecino == fuente, (p, tex, st) => { p.vecino = tex; p.vecinoST = st; }, (a, c) => a.claroVecino = c);
            }
            (fino.directSampleCount, fino.indirectSampleCount, fino.environmentSampleCount) = (directas, indirectas, delCielo);
            Prender(_ => true, 1f);
            foreach (var a in cuartos)
            {
                EditorUtility.SetDirty(a);
                Debug.Log($"[NBP] a oscuras {a.sala}: ventana {a.claroVentana:F2} · de junto {a.claroVecino:F2} ({a.vecino}) · {a.horneadas.Length} piezas");
            }

            void Tomar(string nombre, System.Func<Apagador, bool> para, System.Action<Apagador.Pieza, Texture2D, Vector4> poner, System.Action<Apagador, float> claro)
            {
                if (!Lightmapping.Bake()) throw new System.Exception("No se pudo hornear a oscuras: " + nombre);
                var mapas = LightmapSettings.lightmaps.Select((m, i) => Guardada(AssetDatabase.GetAssetPath(m.lightmapColor), $"{carpeta}/{nombre}_{i}.png")).ToArray();
                foreach (var a in cuartos.Where(para))
                {
                    float suma = 0f; int n = 0;
                    foreach (var p in a.horneadas)
                    {
                        int i = p.dibujo.lightmapIndex;
                        if (i < 0 || i >= mapas.Length) continue;
                        var st = p.dibujo.lightmapScaleOffset;
                        poner(p, mapas[i].tex, st);
                        var (_, luz, w, h) = mapas[i];
                        for (int y = Mathf.Max(0, (int)(st.w * h)); y < Mathf.Min(h, (int)((st.w + st.y) * h)); y += 2)
                            for (int x = Mathf.Max(0, (int)(st.z * w)); x < Mathf.Min(w, (int)((st.z + st.x) * w)); x += 2)
                                if (luz[y * w + x] > 0.0005f) { suma += Mathf.Min(luz[y * w + x], 2f); n++; }
                    }
                    claro(a, n > 0 ? suma / n : 0f);
                }
            }
        }

        /// Pasa un mapa de luz a una imagen de un solo canal: la raíz de su brillo entre 2 (así la lee LuzDelKinder.hlsl).
        static (Texture2D tex, float[] luz, int w, int h) Guardada(string exr, string destino)
        {
            string copia = destino.Replace(".png", "_lineal.exr");
            AssetDatabase.CopyAsset(exr, copia);
            var im = (TextureImporter)AssetImporter.GetAtPath(copia);
            im.textureType = TextureImporterType.Default;
            im.sRGBTexture = false;
            im.isReadable = true;
            im.mipmapEnabled = false;
            im.npotScale = TextureImporterNPOTScale.None;
            im.textureCompression = TextureImporterCompression.Uncompressed;
            foreach (var plataforma in new[] { "Android", "Standalone" }) im.SetPlatformTextureSettings(new TextureImporterPlatformSettings { name = plataforma, overridden = true, maxTextureSize = 4096, format = TextureImporterFormat.RGBAFloat });
            im.SaveAndReimport();
            var t = AssetDatabase.LoadAssetAtPath<Texture2D>(copia);
            int w = t.width, h = t.height;
            var luz = t.GetPixels().Select(c => c.r * 0.299f + c.g * 0.587f + c.b * 0.114f).ToArray();
            var salida = new Texture2D(w, h, TextureFormat.RGB24, false, true);
            salida.SetPixels(luz.Select(v => { float q = Mathf.Sqrt(Mathf.Clamp01(v / 2f)); return new UnityEngine.Color(q, q, q); }).ToArray());
            File.WriteAllBytes(destino, salida.EncodeToPNG());
            Object.DestroyImmediate(salida);
            AssetDatabase.DeleteAsset(copia);
            AssetDatabase.ImportAsset(destino);
            var ip = (TextureImporter)AssetImporter.GetAtPath(destino);
            ip.textureType = TextureImporterType.Default;
            ip.sRGBTexture = false;
            ip.mipmapEnabled = false;
            ip.wrapMode = TextureWrapMode.Clamp;
            ip.npotScale = TextureImporterNPOTScale.None;
            ip.textureCompression = TextureImporterCompression.Uncompressed;
            foreach (var plataforma in new[] { "Android", "Standalone" }) ip.SetPlatformTextureSettings(new TextureImporterPlatformSettings { name = plataforma, overridden = true, maxTextureSize = 1024, format = TextureImporterFormat.R8 });
            ip.SaveAndReimport();
            return (AssetDatabase.LoadAssetAtPath<Texture2D>(destino), luz, w, h);
        }

        /// Las puertas y lo que se mueve del patio también se ven desde adentro: toman la luz del lugar donde está la maestra, no siempre la de afuera.
        static void MovilesDelPatio()
        {
            const string carpeta = Mats + "/Patio";
            Directory.CreateDirectory(carpeta);
            foreach (var r in modelo.GetComponentsInChildren<MeshRenderer>(true).Where(r => !r.name.StartsWith("static_")))
                r.sharedMaterials = r.sharedMaterials.Select(m =>
                {
                    if (m == null || !m.IsKeywordEnabled("_AFUERA")) return m;
                    string ruta = $"{carpeta}/{m.name}.mat";
                    var otro = AssetDatabase.LoadAssetAtPath<Material>(ruta);
                    if (otro == null) AssetDatabase.CreateAsset(otro = new Material(m), ruta);
                    otro.shader = m.shader;
                    otro.CopyPropertiesFromMaterial(m);
                    otro.DisableKeyword("_AFUERA");
                    EditorUtility.SetDirty(otro);
                    return otro;
                }).ToArray();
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
        public static void PuertaHacia(Transform t, string nombre, bool conClave = false, float grados = 100f)
        {
            float giro = Giro(t, grados);
            var p = conClave ? t.gameObject.AddComponent<PuertaConClave>() : t.name == "puerta_maquinas" ? t.gameObject.AddComponent<PuertaCaseta>() : t.name == "puerta_tienda" ? t.gameObject.AddComponent<PuertaTienda>() : t.name == "puerta_pozo" ? t.gameObject.AddComponent<PuertaPozo>() : t.name == "puerta_emergencia" ? t.gameObject.AddComponent<CajaEmergencia>() : t.name == "puerta_gabinete_filtro" ? t.gameObject.AddComponent<PuertaRegistro>() : t.name.StartsWith("puerta_reja_") ? t.gameObject.AddComponent<Reja>() : t.gameObject.AddComponent<Puerta>();
            p.anguloAbierta = giro;
            p.nombre = nombre;
            if (p is Reja) { p.nombre = "la reja"; p.empiezaAbierta = true; p.anguloAbierta = Mathf.Sign(giro) * 95f; var bb = t.GetComponent<MeshFilter>().sharedMesh.bounds; foreach (var c in t.GetComponents<Collider>()) Object.DestroyImmediate(c); var caja = t.gameObject.AddComponent<BoxCollider>(); caja.center = bb.center; caja.size = Vector3.Max(bb.size, Vector3.one * 0.05f); }
        }

        /// Con qué signo gira para abrir hacia su punto «_dentro».
        static float Giro(Transform t, float grados)
        {
            var dentro = T(t.name + "_dentro").position - t.position;
            var hoja = t.GetComponent<Renderer>().bounds.center - t.position;
            dentro.y = hoja.y = 0;
            float positivo = Vector3.Dot(Quaternion.Euler(0, 90f, 0) * hoja, dentro);
            float negativo = Vector3.Dot(Quaternion.Euler(0, -90f, 0) * hoja, dentro);
            return positivo >= negativo ? grados : -grados;
        }

        static void Tele(Transform t)
        {
            var tv = t.gameObject.AddComponent<Television>();
            tv.materialPantalla = NbpRebanada.Unlit("Pantalla TV");
        }

        public static Rigidbody Cuerpo(GameObject go, float masa)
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
            m.shader = AssetDatabase.LoadAssetAtPath<Shader>(ImportadorModelos.RutaShader);
            m.EnableKeyword("_AFUERA");
            m.SetFloat("_Cull", (float)CullMode.Off);
            m.doubleSidedGI = true;
            m.enableInstancing = true;
            m.SetColor("_BaseColor", UnityEngine.Color.white);
            m.SetTexture("_BaseMap", AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Texturas/PastoHoja/PastoHoja_color.png"));
            EditorUtility.SetDirty(m);
            return m;
        }

        const string CieloHdr = "Assets/Texturas/Cielo/cielo_dia.hdr";

        static Material Cielo()
        {
            var ruta = $"{Mats}/Cielo.mat";
            var m = AssetDatabase.LoadAssetAtPath<Material>(ruta);
            if (m == null)
            {
                m = new Material(Shader.Find("Skybox/Cubemap"));
                AssetDatabase.CreateAsset(m, ruta);
            }
            m.SetTexture("_Tex", AssetDatabase.LoadAssetAtPath<Cubemap>(CieloHdr));
            m.SetFloat("_Exposure", 1f);
            EditorUtility.SetDirty(m);
            return m;
        }

        /// Ajuste de color «de cine», barato para el teléfono: contraste, un poco menos de saturación,
        /// brillo suave en lámparas y ventanas, y viñeta ligera.
        static VolumeProfile PerfilPost()
        {
            var ruta = $"{Mats}/Postproceso.asset";
            AssetDatabase.DeleteAsset(ruta);
            var p = ScriptableObject.CreateInstance<VolumeProfile>();
            AssetDatabase.CreateAsset(p, ruta);
            p.Add<Tonemapping>(true).mode.Override(TonemappingMode.Neutral);
            var color = p.Add<ColorAdjustments>(true);
            color.contrast.Override(14f);
            color.saturation.Override(-6f);
            color.postExposure.Override(0.1f);
            var brillo = p.Add<Bloom>(true);
            brillo.threshold.Override(0.92f);
            brillo.intensity.Override(0.3f);
            brillo.scatter.Override(0.55f);
            var vineta = p.Add<Vignette>(true);
            vineta.intensity.Override(0.22f);
            vineta.smoothness.Override(0.45f);
            foreach (var c in p.components) AssetDatabase.AddObjectToAsset(c, p);
            EditorUtility.SetDirty(p);
            AssetDatabase.SaveAssets();
            return p;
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
