// Reglas de importación para los FBX que exporta Blender (game/blender → Assets/Modelos).
using UnityEditor;

namespace Nbp.EditorTools
{
    public class ImportadorModelos : AssetPostprocessor
    {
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
            m.materialImportMode = ModelImporterMaterialImportMode.ImportViaMaterialDescription;
            m.importNormals = ModelImporterNormals.Import;
            // La biblioteca y el kinder llevan colisiones exactas (paredes, muebles, juegos); los personajes no.
            m.addCollider = assetPath.EndsWith("biblioteca_pb.fbx") || System.IO.Path.GetFileName(assetPath).StartsWith("kinder_");
            m.meshCompression = ModelImporterMeshCompression.Medium;
            m.isReadable = false;
        }
    }
}
