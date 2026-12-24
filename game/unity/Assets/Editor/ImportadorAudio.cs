using System.IO;
using UnityEditor;
using UnityEngine;

namespace Nbp.EditorTools
{
    /// <summary>
    /// Cómo entra cada grabación: lo corto se descomprime al cargar, para que suene al instante; los ambientes largos se quedan comprimidos en
    /// memoria. Los originales («fuente») no van en el juego: se importan de la manera más rápida.
    /// </summary>
    public class ImportadorAudio : AssetPostprocessor
    {
        const long Largo = 500_000;                          // bytes: unos 5 segundos en WAV mono

        void OnPreprocessAudio()
        {
            if (!assetPath.StartsWith("Assets/Audio/")) return;
            var a = (AudioImporter)assetImporter;
            var s = a.defaultSampleSettings;
            if (assetPath.Contains("/fuente/"))
            {
                s.loadType = AudioClipLoadType.Streaming;
                s.compressionFormat = AudioCompressionFormat.ADPCM;
                a.defaultSampleSettings = s;
                return;
            }
            bool largo = new FileInfo(assetPath).Length > Largo;
            a.forceToMono = true;
            a.loadInBackground = largo;
            s.loadType = largo ? AudioClipLoadType.CompressedInMemory : AudioClipLoadType.DecompressOnLoad;
            s.compressionFormat = AudioCompressionFormat.Vorbis;
            s.quality = 0.6f;
            a.defaultSampleSettings = s;
        }
    }
}
