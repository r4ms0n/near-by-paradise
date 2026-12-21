// Compila el APK de Android desde la terminal:
//   Unity -batchmode -projectPath game/unity -buildTarget Android -executeMethod Nbp.EditorTools.NbpBuild.Android -quit
// Argumento opcional: -nbpDev  → build de desarrollo (permite conectar el Profiler).
using System;
using System.Linq;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace Nbp.EditorTools
{
    public static class NbpBuild
    {
        public const string Output = "Builds/nbp-biblioteca.apk";

        public static void Android()
        {
            var dev = Environment.GetCommandLineArgs().Contains("-nbpDev");
            var options = new BuildPlayerOptions
            {
                scenes = EditorBuildSettings.scenes.Where(s => s.enabled).Select(s => s.path).ToArray(),
                locationPathName = Output,
                target = BuildTarget.Android,
                options = dev ? BuildOptions.Development | BuildOptions.ConnectWithProfiler : BuildOptions.None,
            };
            var report = BuildPipeline.BuildPlayer(options);
            var s = report.summary;
            Debug.Log($"[NBP] Build {s.result}: {s.outputPath} · {s.totalSize / 1024f / 1024f:F1} MB · {s.totalTime.TotalSeconds:F0}s · errores {s.totalErrors}");
            if (Application.isBatchMode) EditorApplication.Exit(s.result == BuildResult.Succeeded ? 0 : 1);
        }
    }
}
