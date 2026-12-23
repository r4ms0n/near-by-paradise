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
            ("d_inodoro_ninas", new(13.95f, 1.35f, 20.65f), new(13.95f, 0.3f, 19.75f)),
            ("d_inodoro_maestras", new(20.30f, 1.45f, 20.80f), new(20.02f, 0.35f, 19.75f)),
            ("d_accesible_ninos", new(11.95f, 1.62f, 21.05f), new(12.95f, 0.55f, 19.75f)),
            ("d_accesible_ninas", new(17.95f, 1.62f, 21.05f), new(18.95f, 0.55f, 19.75f)),
            ("d_accesible_maestras", new(25.15f, 1.62f, 21.15f), new(26.15f, 0.60f, 19.75f)),
            ("d_accesible_frente", new(23.6f, 1.62f, 22.9f), new(25.4f, 0.85f, 21.0f)),
            ("d_orilla_1", new(17.35f, 1.35f, 21.75f), new(17.80f, 0.95f, 21.0f)),
            ("d_orilla_2", new(18.30f, 1.35f, 21.70f), new(18.70f, 0.95f, 21.0f)),
            ("d_orilla_3", new(18.95f, 1.35f, 21.75f), new(18.60f, 0.95f, 21.0f)),
            ("d_orilla_4", new(24.15f, 1.35f, 21.75f), new(24.95f, 0.95f, 21.1f)),
            ("d_fila_ninos", new(12.8f, 1.62f, 24.3f), new(9.6f, 0.75f, 21.0f)),
            ("d_fila_ninas", new(18.8f, 1.62f, 24.3f), new(15.6f, 0.75f, 21.0f)),
            ("d_fila_maestras", new(26.0f, 1.62f, 24.3f), new(22.2f, 0.75f, 21.0f)),
            ("d_banos_norte_afuera", new(4.6f, 2.2f, 17.4f), new(14.0f, 1.4f, 20.5f)),
            ("d_papel", new(13.75f, 0.95f, 20.35f), new(14.32f, 0.55f, 20.08f)),
            ("d_lavabo_ninas", new(18.35f, 1.2f, 22.45f), new(19.15f, 0.6f, 22.05f)),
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
            ("d_pedazos", new(15.4f, 0.75f, 22.95f), new(15.5f, 0.03f, 22.2f)),
            ("d_mochilas", new(-22.9f, 1.45f, 12.0f), new(-21.1f, 1.0f, 12.2f)),
            ("d_mural", new(-22.7f, 1.6f, 9.6f), new(-21.1f, 1.55f, 9.6f)),
            ("d_juguetero", new(-22.6f, 1.2f, 9.3f), new(-21.2f, .45f, 9.6f)),
            ("d_dispensador", new(-25.0f, 1.45f, 12.7f), new(-26.7f, .8f, 13.3f)),
            ("d_sueter", new(-25.3f, 1.35f, 13.1f), new(-26.6f, .65f, 12.4f)),
            ("d_dvd", new(-25.4f, 1.6f, 12.5f), new(-26.9f, 1.5f, 12.45f)),
            ("d_apagador", new(-25.0f, 1.5f, 7.0f), new(-25.16f, 1.25f, 6.1f)),
            ("d_direccion_2", new(13.3f, 1.62f, 11.3f), new(9.6f, .8f, 7.2f)),
            ("d_direccion_3", new(9.8f, 1.62f, 9.6f), new(13.6f, 1.1f, 8.2f)),
            ("d_tinaco_afuera", new(8.0f, 2.6f, 17.5f), new(16.8f, 3.6f, 21.2f)),
            ("d_seto_afuera", new(-3.4f, 1.3f, 11.0f), new(-1.75f, .3f, 9.5f)),
            ("d_arbol_afuera", new(-3.2f, 1.62f, 15.5f), new(-6f, 2.6f, 20f)),
            ("d_castillo_afuera", new(-12.2f, 1.62f, 16.2f), new(-13.4f, 1.3f, 14.1f)),
            ("d_reciclaje_afuera", new(-7.0f, 1.5f, 4.3f), new(-7.4f, .5f, 2.05f)),
            ("d_calle_afuera", new(8f, 1.62f, 33.5f), new(-6f, 1.2f, 28.5f)),
            ("d_closet", new(21.0f, 1.62f, -12.4f), new(21.35f, 1.0f, -10.3f)),
            ("d_toallero", new(14.2f, 1.5f, -11.6f), new(14.2f, 1.1f, -10.1f)),
            ("d_vestidor", new(12.0f, 1.62f, -14.6f), new(9.2f, .9f, -15.4f)),
            ("d_escalerilla", new(17.6f, 1.62f, -14.6f), new(14.2f, -.4f, -17.2f)),
            ("d_cafe_vitrina", new(24.0f, 1.55f, 10.2f), new(25.1f, 1.05f, 10.2f)),
            ("d_cafe_comida", new(24.55f, 1.35f, 9.9f), new(25.05f, 1.0f, 9.9f)),
            ("d_cafe_bebida", new(24.55f, 1.35f, 10.75f), new(25.05f, 1.0f, 10.75f)),
            ("d_cafe_caja", new(24.0f, 1.55f, 12.3f), new(25.05f, 1.05f, 11.95f)),
            ("d_cafe_menu", new(23.2f, 1.62f, 10.5f), new(26.8f, 1.95f, 10.5f)),
            ("d_cafe_casilleros", new(23.0f, 1.6f, 13.4f), new(21.3f, 1.1f, 12.7f)),
            ("d_cafe_olvidada", new(22.05f, 1.45f, 13.0f), new(21.3f, 1.2f, 13.04f)),
            ("d_cafe_mesas", new(21.5f, 1.62f, 13.7f), new(25.5f, .7f, 15.4f)),
            ("d_cafe_cocina", new(26.0f, 1.62f, 8.7f), new(26.3f, 1.0f, 11.6f)),
            ("d_cafe_entrada", new(26.2f, 1.62f, 16.4f), new(21.4f, 1.1f, 11.2f)),
            ("d_cafe_techo_afuera", new(17.0f, 6.5f, 21.5f), new(24f, 2.6f, 13f)),
            ("d_gas_afuera", new(24.2f, 1.6f, 18.9f), new(26.0f, .9f, 17.2f)),
            ("d_juana", new(24.45f, 1.50f, 12.15f), new(25.75f, 1.12f, 12.04f)),
            ("d_juana_cara", new(25.12f, 1.48f, 12.16f), new(25.75f, 1.43f, 12.04f)),
            ("d_monitoreo", new(12.1f, 1.62f, 9.55f), new(13.9f, 1.7f, 9.58f)),
            ("d_oficina_sur", new(11.4f, 1.62f, 9.3f), new(11.1f, .6f, 11.8f)),
            ("d_maq_tablero", new(28.10f, 1.60f, -21.75f), new(29.70f, 1.42f, -21.75f)),
            ("d_maq_agua", new(29.30f, 1.60f, -22.4f), new(27.40f, 1.35f, -23.6f)),
            ("d_maq_bomba", new(28.75f, 1.55f, -23.9f), new(27.70f, .45f, -25.0f)),
            ("d_maq_caldera", new(28.30f, 1.60f, -24.9f), new(28.95f, 1.0f, -26.6f)),
            ("d_maq_banco", new(28.25f, 1.60f, -24.7f), new(29.55f, .95f, -25.4f)),
            ("d_maq_filtro", new(28.95f, 1.60f, -20.6f), new(27.75f, .75f, -21.5f)),
            ("d_maq_salida", new(28.40f, 1.62f, -25.6f), new(28.6f, 1.3f, -20.0f)),
            ("d_maq_techo_afuera", new(22.5f, 7.5f, -4.0f), new(28.5f, 2f, -23f)),
            ("d_camara_afuera", new(18.9f, 1.9f, 4.6f), new(20.6f, 2.6f, 5.7f)),
            ("d_casillero_1", new(22.15f, 1.5f, 11.95f), new(21.3f, 1.05f, 11.72f)),
            ("d_gabinetes", new(12.4f, 1.45f, 8.0f), new(12.4f, .42f, 6.3f)),
            ("d_maq_instrumentos", new(28.93f, 1.42f, -25.25f), new(28.93f, 1.27f, -26.3f)),
            ("d_maq_switch", new(28.95f, 1.55f, -21.2f), new(29.70f, 1.40f, -21.05f)),
            ("d_maq_valvula", new(28.6f, 1.55f, -21.2f), new(27.75f, 1.05f, -21.45f)),
            ("d_salon_4", new(-3.6f, 1.6f, 7.0f), new(-8.6f, .8f, 11.0f)),
            ("d_salon_4_afuera", new(-1.0f, 1.62f, 19.5f), new(-5.5f, 1.4f, 10f)),
            ("d_salon_4_puerta_afuera", new(-4.6f, 1.62f, 3.0f), new(-8.0f, 1.4f, 6f)),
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
                bool dentro = !new[] { "entrada", "patio", "juegos", "pasillo", "noche", "explanada", "jardin", "afuera", "sentencias", "clave", "Teclear", "cafeteria_afuera", "maquinas_afuera" }.Any(n.Contains);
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
            var ropa = Object.FindObjectsByType<CuerpoMaestra>().First(c => !c.traje).transform;
            var conTraje = Object.FindObjectsByType<CuerpoMaestra>().First(c => c.traje).transform;
            ropa.SetPositionAndRotation(Unity(new(17.5f, 0.03f, -12.6f)), Quaternion.Euler(0, 180f, 0));
            conTraje.SetPositionAndRotation(Unity(new(16.6f, 0.03f, -12.6f)), Quaternion.Euler(0, 180f, 0));
            return new[]
            {
                ("a_maestra", Unity(new(17.05f, 1.2f, -14.9f)), Unity(new(17.05f, 0.88f, -12.6f))),
                ("a_asco_ivette", iv + new Vector3(0.35f, 1.5f, -1.15f), iv + Vector3.up * 1.42f),
                ("a_asco_intendenta", inte + new Vector3(0.3f, 1.42f, -1.1f), inte + Vector3.up * 1.32f),
                ("a_limpiar_intendenta", inte + new Vector3(1.6f, 1.3f, -0.9f), inte + Vector3.up * 0.75f),
                ("m_JalarPalanca", Unity(new(13.90f, 1.45f, 20.45f)), Unity(new(13.79f, 0.6f, 19.60f))),
                ("m_Desenrollar", Unity(new(13.83f, 1.25f, 20.50f)), Unity(new(14.30f, 0.6f, 20.15f))),
                ("m_Cortar", Unity(new(13.83f, 1.25f, 20.50f)), Unity(new(14.30f, 0.6f, 20.15f))),
                ("m_Teclear", Unity(new(-28.4f, 1.5f, 21.9f)), Unity(new(-27.74f, 1.3f, 21.98f))),
                ("m_AbrirPuerta", Unity(new(-22.8f, 1.5f, -3.1f)), Unity(new(-23.6f, 1.05f, -3.05f))),
                ("m_Presionar", Unity(new(13.25f, 1.5f, 11.0f)), Unity(new(13.88f, 1.13f, 11.1f))),
                ("m_Lanzar", Unity(new(15.00f, 1.62f, 23.40f)), Unity(new(15.40f, 1.2f, 20.80f))),
            };
        }

        static GameObject utileria;

        static void Actuar(string n, ManoMaestra mano)
        {
            if (utileria != null) Object.DestroyImmediate(utileria);
            mano.gameObject.SetActive(n.StartsWith("m_"));
            Camera.main.cullingMask = n == "a_maestra" ? ~0 : ~(1 << Capas.SoloEspejo);
            if (n == "a_maestra") foreach (var c in Object.FindObjectsByType<CuerpoMaestra>()) c.Posar(0f);
            if (n.StartsWith("d_juana")) Object.FindAnyObjectByType<Juana>().Posar(0f);
            if (n is "d_casillero_1" or "d_gabinetes" or "d_cafe_casilleros") foreach (var p in Object.FindObjectsByType<PuertaMueble>()) if (n != "d_cafe_casilleros" ? !p.conCandado : p.empiezaAbierta) p.transform.localRotation = Quaternion.Euler(0, p.anguloAbierta, 0);
            if (n == "a_asco_ivette") Object.FindAnyObjectByType<Ivette>().Posar(1f);
            if (n == "a_asco_intendenta") Object.FindAnyObjectByType<Intendenta>().Posar(1f);
            if (n == "a_limpiar_intendenta") Object.FindAnyObjectByType<Intendenta>().Posar(0.4f, 1f);
            if (n.StartsWith("m_") && System.Enum.TryParse<Gesto>(n.Substring(2), out var g))
                mano.Posar(g, g == Gesto.Lanzar ? 0.6f : 0.5f, mano.transform.position + mano.transform.forward * 0.6f);
            // el papel solo existe jugando: aquí se dibuja una tira regada y unos pedazos en cada estado
            if (n is not ("m_Desenrollar" or "04_banos_ninas" or "d_bano_biblioteca" or "d_papel" or "d_pedazos")) return;
            utileria = new GameObject("utileria");
            var mats = NbpKinder.MaterialesDePapel();
            foreach (var r in Object.FindObjectsByType<RolloPapel>())
            {
                float largo = r.name == "papel_ninas_0" ? 6f : r.name == "papel_biblioteca_0" ? 3.2f : 0.14f;
                Papel(CintaPapel.Tira(largo, r.afuera * 0.055f, 0.032f - r.transform.position.y, Vector3.forward, r.afuera, r.direccion, r.alcance), r.transform.position, mats.limpio);
            }
            foreach (var (e, px) in new[] { (EstadoPapel.Popo, 15.1f), (EstadoPapel.Popo, 15.7f), (EstadoPapel.Pipi, 16.3f) })
                Necesidad.Crear(e, mats, Unity(new(px, 0.031f, 22.2f))).transform.SetParent(utileria.transform);
            float x = 14.8f;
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
