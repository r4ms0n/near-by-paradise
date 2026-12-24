// Reglas de importación para los FBX que exporta Blender (game/blender → Assets/Modelos) y para las
// texturas realistas (game/blender/texturas.py → Assets/Texturas).
using UnityEditor;
using UnityEngine;

namespace Nbp.EditorTools
{
    public class ImportadorModelos : AssetPostprocessor
    {
        const string Texturas = "Assets/Texturas";

        /// Material de Blender (por prefijo del nombre) → textura de foto. Blender da coordenadas de textura en metros
        /// del mundo, así que «escala» es cuántas veces se repite la textura por metro.
        /// tinte null = se conserva el color de Blender (texturas neutras: alfombras, telas, aplanado).
        static readonly (string prefijo, string textura, Color? tinte, float escala, float lisura, float relieve)[] Reglas =
        {
            // de foto (ambientCG)
            ("madera_osc", "Wood049", new Color(0.62f, 0.52f, 0.44f), 1f, 0.5f, 0.7f),
            ("madera_clara", "Wood049", new Color(1f, 0.98f, 0.92f), 1f, 0.6f, 0.5f),
            ("madera", "Wood049", new Color(0.9f, 0.8f, 0.7f), 1f, 0.6f, 0.6f),
            ("alfombra", "Carpet016", null, 1f, 0.3f, 1f),
            ("tela_", "Fabric030", null, 2f, 0.4f, 1f),
            // de un kinder con años de uso (texturas_kinder.py)
            ("tabique", "Tabique", Color.white, 1f / 0.96f, 1f, 1f),
            ("pintura_", "PinturaVieja", null, 0.5f, 1f, 0.8f),
            ("vinil", "PisoVinil", Color.white, 1f / 1.2f, 1f, 0.4f),
            ("granito", "Granito", Color.white, 1f / 0.6f, 1f, 0.5f),
            ("azmuro", "AzulejoMuro", Color.white, 1f / 1.2f, 1f, 0.8f),
            ("azpiso", "AzulejoPiso", Color.white, 1f / 1.2f, 0.9f, 0.8f),
            ("azalberca", "AzulejoAlberca", Color.white, 1f / 1.2f, 1f, 0.8f),
            ("azpozo_", "AzulejoAlberca", null, 1f / 1.2f, 1f, 0.6f),
            ("concreto", "Concreto", Color.white, 0.5f, 1f, 1f),
            ("asfalto", "Concreto", new Color(0.36f, 0.36f, 0.38f), 0.35f, 0.8f, 0.8f),
            ("metal_", "MetalViejo", null, 0.8f, 1f, 0.7f),
            ("pasto_tierra", "PastoTierra", Color.white, 1f / 3f, 1f, 1f),
            ("terreno", "PastoTierra", Color.white, 1f / 3f, 1f, 1f),
            ("lomos", "Lomos", Color.white, 1f, 0.35f, 0f),
            ("follaje_lila", "FollajeLila", Color.white, 1f, 0.2f, 0f),
            ("follaje", "Follaje", Color.white, 1f, 0.2f, 0f),
            ("seto", "Seto", Color.white, 1f, 1f, 1f),
            ("dibujo", "Dibujos", Color.white, 1f, 0.15f, 0f),
            ("calca", "Calcas", Color.white, 1f, 0.1f, 0f),
            // empaques, carteles y pantallas (etiquetas.py): mate = cartón, brillo = lata y bolsa metalizada, luz = pantalla prendida
            ("etiquetas_brillo", "Etiquetas", Color.white, 1f, 1.45f, 0f),
            ("etiquetas_", "Etiquetas", Color.white, 1f, 0.45f, 0f),
            ("carteles_brillo", "Carteles", Color.white, 1f, 1.3f, 0f),
            ("carteles_", "Carteles", Color.white, 1f, 0.35f, 0f),
            ("rotulos_brillo", "Rotulos", Color.white, 1f, 1.1f, 0f),
            ("rotulos_", "Rotulos", Color.white, 1f, 0.3f, 0f),
        };

        void OnPreprocessModel()
        {
            if (!assetPath.StartsWith("Assets/Modelos/")) return;
            var m = (ModelImporter)assetImporter;
            m.globalScale = 1f;
            m.useFileScale = true;
            m.bakeAxisConversion = true;
            m.importCameras = false;
            m.importLights = false;
            m.importAnimation = false;
            m.animationType = ModelImporterAnimationType.None;
            if (assetPath.StartsWith("Assets/Modelos/Personajes/"))
            {
                // esqueleto humanoide: listo para las animaciones de Mixamo
                m.animationType = ModelImporterAnimationType.Human;
                m.avatarSetup = ModelImporterAvatarSetup.CreateFromThisModel;
                if (assetPath.Contains("/mano_"))     // solo antebrazo y mano: no es una persona completa
                {
                    m.animationType = ModelImporterAnimationType.Generic;
                    m.avatarSetup = ModelImporterAvatarSetup.NoAvatar;
                }
            }
            m.materialImportMode = ModelImporterMaterialImportMode.ImportViaMaterialDescription;
            m.importNormals = ModelImporterNormals.Import;
            // La biblioteca y el kinder llevan colisiones exactas (paredes, muebles, juegos); los personajes no.
            var archivo = System.IO.Path.GetFileName(assetPath);
            bool escenario = archivo.StartsWith("kinder_");
            m.addCollider = escenario;
            // los interiores llevan la luz horneada: necesitan sus propias coordenadas para el mapa de luz
            m.generateSecondaryUV = escenario && archivo != "kinder_patio.fbx";
            m.secondaryUVPackMargin = 6;
            // sin compresión en los escenarios: comprimir redondea las coordenadas de textura en metros y la madera «tiembla»
            m.meshCompression = escenario ? ModelImporterMeshCompression.Off : ModelImporterMeshCompression.Medium;
            m.isReadable = archivo == "kinder_alberca.fbx";                  // las corcheras se deforman al bajar el agua
        }

        /// Las hojas son tarjetas sueltas: con su normal de cara, unas salen negras y otras blancas. Se inclinan hacia arriba
        /// para que la copa se ilumine pareja, como una masa de hojas.
        void OnPostprocessModel(GameObject modelo)
        {
            if (!System.IO.Path.GetFileName(assetPath).StartsWith("kinder_")) return;
            foreach (var f in modelo.GetComponentsInChildren<MeshFilter>())
            {
                if (!f.name.StartsWith("static_follaje")) continue;
                var n = f.sharedMesh.normals;
                for (int i = 0; i < n.Length; i++) n[i] = (n[i] * 0.55f + Vector3.up * 0.75f).normalized;
                f.sharedMesh.normals = n;
            }
        }

        // Corre después del de URP (que pone el color de Blender), para que la textura gane.
        public override int GetPostprocessOrder() => 100;

        void OnPreprocessMaterialDescription(UnityEditor.AssetImporters.MaterialDescription descripcion, Material material, AnimationClip[] clips)
        {
            if (!assetPath.StartsWith("Assets/Modelos/")) return;
            if (assetPath.StartsWith("Assets/Modelos/Personajes/")) { Persona(descripcion.materialName, material); TexturasPersona(descripcion.materialName, material); return; }
            Kinder(material);
            var nombre = descripcion.materialName;
            if (nombre == "vidrio") { Transparente(material, assetPath.EndsWith("kinder_alberca.fbx") ? 0.12f : 0.32f);      // el cristal del pozo va muy limpio: con más, de lejos parece una placa gris
                material.SetFloat("_Smoothness", 0.92f); return; }
            if (nombre == "garrafon") { Transparente(material, 0.62f); material.SetFloat("_Smoothness", 0.85f); return; }
            if (nombre == "ceramica") { material.SetFloat("_Smoothness", 0.72f); return; }
            if (nombre == "cromo") { material.SetFloat("_Smoothness", 0.6f); material.SetFloat("_Metallic", 0.75f); return; }
            if (nombre == "bolsa") { material.SetFloat("_Smoothness", 0.58f); return; }      // plástico negro: las arrugas se leen por su brillo
            if (nombre == "espejo") { material.SetFloat("_Smoothness", 0.9f); material.SetFloat("_Metallic", 0.25f); return; }
            foreach (var r in Reglas)
            {
                if (!descripcion.materialName.StartsWith(r.prefijo)) continue;
                Aplicar(material, r.textura, r.tinte, r.escala, r.lisura, r.relieve);
                Especial(descripcion.materialName, material);
                return;
            }
        }

        public const string RutaShader = "Assets/Shaders/Kinder.shader";

        /// El shader de los edificios: dos mapas de luz por cuarto, y luz de afuera para lo de afuera.
        void Kinder(Material m)
        {
            context.DependsOnSourceAsset(RutaShader);
            var s = AssetDatabase.LoadAssetAtPath<Shader>(RutaShader);
            if (s == null) { Debug.LogError("[NBP] falta " + RutaShader); return; }
            m.shader = s;
            if (System.IO.Path.GetFileName(assetPath) == "kinder_patio.fbx") m.EnableKeyword("_AFUERA");
        }

        /// Personas de MPFB2: cabello, cejas y pestañas recortan su silueta con la transparencia de la textura
        /// (más barato en el teléfono que la transparencia real) y se ven por los dos lados.
        static void Persona(string nombre, Material m)
        {
            nombre = nombre.ToLowerInvariant();
            bool recorte = nombre.Contains("pony") || nombre.Contains("braid") || nombre.Contains("bob0") || nombre.Contains("hair") || nombre.Contains("long0") || nombre.Contains("afro") || nombre.Contains("short0") || nombre.EndsWith(".atlas") || nombre.Contains("eyebrow") || nombre.Contains("eyelash");
            if (recorte)
            {
                m.SetFloat("_Surface", 0);
                m.SetFloat("_AlphaClip", 1);
                m.SetFloat("_Cutoff", 0.45f);
                m.EnableKeyword("_ALPHATEST_ON");
                m.SetFloat("_Cull", 0);
                m.renderQueue = (int)UnityEngine.Rendering.RenderQueue.AlphaTest;
                m.SetOverrideTag("RenderType", "TransparentCutout");
            }
            m.SetFloat("_Smoothness", nombre.EndsWith(".body") ? 0.38f : recorte ? 0.3f : 0.15f);
            m.SetFloat("_Metallic", 0);
            if (nombre.EndsWith(".cristal")) { Transparente(m, 0.13f); m.SetFloat("_Smoothness", 0.93f); }
            if (nombre.EndsWith(".lentes")) m.SetFloat("_Smoothness", 0.75f);
            if (nombre.EndsWith(".dorado")) { m.SetFloat("_Metallic", 0.7f); m.SetFloat("_Smoothness", 0.7f); }
            if (nombre.EndsWith(".vestido") || nombre.EndsWith(".sueter") || nombre.EndsWith(".mandil")) m.SetFloat("_Cull", 0);      // la tela se ve por los dos lados
            if (nombre.EndsWith(".liston")) m.SetFloat("_Smoothness", 0.55f);
        }

        /// Conecta las texturas que exportó personas.py (lista «<persona>.texturas.json» junto al FBX).
        void TexturasPersona(string nombre, Material m)
        {
            var baseRuta = assetPath.Substring(0, assetPath.Length - 4);
            var lista = baseRuta + ".texturas.json";
            if (!System.IO.File.Exists(lista)) return;
            context.DependsOnSourceAsset(lista);
            var json = System.IO.File.ReadAllText(lista);
            // formato: {"material": {"color": "archivo.png", "normal": "archivo.png"}, ...}
            int i = json.IndexOf("\"" + nombre + "\"", System.StringComparison.Ordinal);
            if (i < 0) return;
            int fin = json.IndexOf('}', i);
            var bloque = json.Substring(i, fin - i);
            string Archivo(string rol)
            {
                int k = bloque.IndexOf("\"" + rol + "\"", System.StringComparison.Ordinal);
                if (k < 0) return null;
                int a = bloque.IndexOf('"', bloque.IndexOf(':', k) + 1) + 1;
                return bloque.Substring(a, bloque.IndexOf('"', a) - a);
            }
            Texture2D Cargar(string archivo)
            {
                if (archivo == null) return null;
                var ruta = $"{baseRuta}_texturas/{archivo}";
                context.DependsOnArtifact(ruta);
                return AssetDatabase.LoadAssetAtPath<Texture2D>(ruta);
            }
            var color = Cargar(Archivo("color"));
            if (color != null) { m.SetTexture("_BaseMap", color); m.SetColor("_BaseColor", Color.white); }
            var normal = Cargar(Archivo("normal"));
            if (normal != null) { m.SetTexture("_BumpMap", normal); m.EnableKeyword("_NORMALMAP"); }
        }

        /// Lo que recorta su silueta (follaje) o deja ver lo de atrás (vidrio, calcas).
        static void Especial(string nombre, Material m)
        {
            if (nombre.StartsWith("follaje"))
            {
                m.SetFloat("_AlphaClip", 1);
                m.SetFloat("_Cutoff", 0.5f);
                m.EnableKeyword("_ALPHATEST_ON");
                m.SetFloat("_Cull", 0);
                m.renderQueue = (int)UnityEngine.Rendering.RenderQueue.AlphaTest;
            }
            else if (nombre.StartsWith("calca")) Transparente(m, 1f);
            else if (nombre.EndsWith("_luz"))
            {
                m.SetTexture("_EmissionMap", m.GetTexture("_BaseMap"));
                m.SetColor("_EmissionColor", Color.white * 0.85f);
                m.EnableKeyword("_EMISSION");
                m.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive;
            }
        }

        static void Transparente(Material m, float alfa)
        {
            var c = m.GetColor("_BaseColor");
            c.a = alfa;
            m.SetColor("_BaseColor", c);
            m.SetFloat("_Surface", 1);
            m.SetFloat("_Blend", 0);
            m.SetOverrideTag("RenderType", "Transparent");
            m.SetFloat("_SrcBlend", (float)UnityEngine.Rendering.BlendMode.SrcAlpha);
            m.SetFloat("_DstBlend", (float)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
            m.SetFloat("_ZWrite", 0);
            m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            m.renderQueue = (int)UnityEngine.Rendering.RenderQueue.Transparent;
        }

        void Aplicar(Material m, string tex, Color? tinte, float escala, float lisura, float relieve)
        {
            Texture2D T(string archivo)
            {
                var ruta = $"{Texturas}/{tex}/{archivo}";
                if (!System.IO.File.Exists(ruta)) return null;
                context.DependsOnArtifact(ruta);
                return AssetDatabase.LoadAssetAtPath<Texture2D>(ruta);
            }

            var color = tex == "Lomos" ? T("lomos_color.png") : T($"{tex}_color.jpg") ?? T($"{tex}_color.png");
            if (color == null) { Debug.LogWarning($"[NBP] falta la textura de {tex} para {m.name}"); return; }
            if (tinte.HasValue) m.SetColor("_BaseColor", tinte.Value);
            m.SetTexture("_BaseMap", color);
            m.SetTextureScale("_BaseMap", Vector2.one * escala);

            var normal = T($"{tex}_normal.jpg") ?? T($"{tex}_normal.png");
            if (normal != null && relieve > 0)
            {
                m.SetTexture("_BumpMap", normal);
                m.SetFloat("_BumpScale", relieve);
                m.EnableKeyword("_NORMALMAP");
            }
            var mascara = T($"{tex}_mascara.png");
            if (mascara != null)
            {
                m.SetTexture("_MetallicGlossMap", mascara);
                m.SetFloat("_Smoothness", lisura);
                m.SetFloat("_Metallic", 0f);
                m.EnableKeyword("_METALLICSPECGLOSSMAP");
            }
            else m.SetFloat("_Smoothness", lisura * 0.5f);
            var ao = T($"{tex}_ao.jpg");
            if (ao != null)
            {
                m.SetTexture("_OcclusionMap", ao);
                m.SetFloat("_OcclusionStrength", 1f);
                m.EnableKeyword("_OCCLUSIONMAP");
            }
        }

        void OnPreprocessTexture()
        {
            if (assetPath.StartsWith("Assets/Modelos/Personajes/"))
            {
                var tp = (TextureImporter)assetImporter;
                tp.maxTextureSize = 1024;
                if (assetPath.ToLowerInvariant().Contains("normal")) tp.textureType = TextureImporterType.NormalMap;
                else tp.alphaIsTransparency = true;
                return;
            }
            if (assetPath.StartsWith("Assets/Resources/Interfaz/"))
            {
                var ui = (TextureImporter)assetImporter;
                ui.textureType = TextureImporterType.Sprite;
                ui.spriteImportMode = SpriteImportMode.Single;
                ui.mipmapEnabled = true;                                 // los iconos se ven a la cuarta parte de su tamaño
                ui.alphaIsTransparency = true;
                ui.textureCompression = TextureImporterCompression.Uncompressed;
                return;
            }
            if (!assetPath.StartsWith(Texturas + "/")) return;
            var t = (TextureImporter)assetImporter;
            t.maxTextureSize = assetPath.Contains("/Etiquetas/") || assetPath.Contains("/Carteles/") || assetPath.Contains("/Rotulos/") ? 2048 : 1024;      // las letras de los empaques se leen de cerca
            t.mipmapEnabled = true;
            t.anisoLevel = 4;
            t.wrapMode = assetPath.Contains("/Lomos/") || assetPath.Contains("/Calcas/") || assetPath.Contains("/Dibujos/") || assetPath.Contains("/Etiquetas/") || assetPath.Contains("/Carteles/") || assetPath.Contains("/Rotulos/") || assetPath.Contains("/tela_") || assetPath.Contains("/salpica_") || assetPath.Contains("/Follaje") || assetPath.Contains("/PastoHoja/") ? TextureWrapMode.Clamp : TextureWrapMode.Repeat;
            t.alphaIsTransparency = assetPath.Contains("/rastro_") || assetPath.Contains("/salpica_") || assetPath.Contains("/tela_") || assetPath.Contains("/charquito") || assetPath.Contains("/Calcas/") || assetPath.Contains("/Follaje");
            if (assetPath.Contains("/Follaje")) { t.mipMapsPreserveCoverage = true; t.alphaTestReferenceValue = 0.5f; }
            if (assetPath.Contains("_normal.")) t.textureType = TextureImporterType.NormalMap;
            else if (assetPath.EndsWith("_mascara.png") || assetPath.EndsWith("_ao.jpg")) t.sRGBTexture = false;
            if (assetPath.EndsWith(".hdr"))
            {
                t.textureShape = TextureImporterShape.TextureCube;
                t.generateCubemap = TextureImporterGenerateCubemap.AutoCubemap;
                t.maxTextureSize = 512;
                t.wrapMode = TextureWrapMode.Clamp;
            }
        }
    }
}
