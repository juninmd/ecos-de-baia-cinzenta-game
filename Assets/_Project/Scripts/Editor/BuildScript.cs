using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace Ecos.Editor
{
    /// <summary>
    /// Ponto de entrada do build automático (GitHub Actions / GameCI):
    /// gera a cena protótipo, ajusta as opções do jogador e compila.
    /// Uso: -executeMethod Ecos.Editor.BuildScript.BuildFromCommandLine -buildTarget Win64 -customBuildPath Builds/...
    /// Menu: Ecos ▸ Build ▸ Windows / WebGL (para testar localmente).
    /// </summary>
    public static class BuildScript
    {
        public const string ProductName = "Ecos de Baía Cinzenta";

        [MenuItem("Ecos/Build/Windows")]
        public static void BuildWindows() => Build(BuildTarget.StandaloneWindows64, "Builds/Windows/EcosDeBaiaCinzenta.exe");

        [MenuItem("Ecos/Build/WebGL")]
        public static void BuildWebGL() => Build(BuildTarget.WebGL, "Builds/WebGL");

        public static void BuildFromCommandLine()
        {
            string[] args = Environment.GetCommandLineArgs();
            string targetArg = Arg(args, "-buildTarget") ?? "StandaloneWindows64";
            string path = Arg(args, "-customBuildPath") ?? "Builds/Windows/EcosDeBaiaCinzenta.exe";

            BuildTarget target = targetArg switch
            {
                "Win64" or "StandaloneWindows64" => BuildTarget.StandaloneWindows64,
                "WebGL" => BuildTarget.WebGL,
                "Linux64" or "StandaloneLinux64" => BuildTarget.StandaloneLinux64,
                _ => (BuildTarget)Enum.Parse(typeof(BuildTarget), targetArg, true)
            };

            string version = Arg(args, "-buildVersion");
            if (!string.IsNullOrEmpty(version) && version != "none") PlayerSettings.bundleVersion = version;

            bool ok = Build(target, path);
            EditorApplication.Exit(ok ? 0 : 1);
        }

        public static bool Build(BuildTarget target, string path)
        {
            PrototypeSceneBuilder.Build();

            PlayerSettings.companyName = "juninmd";
            PlayerSettings.productName = ProductName;

            if (target == BuildTarget.WebGL)
            {
                // GitHub Pages não envia cabeçalhos de compressão: usa fallback de descompressão no navegador.
                PlayerSettings.WebGL.compressionFormat = WebGLCompressionFormat.Gzip;
                PlayerSettings.WebGL.decompressionFallback = true;
            }

            string[] scenes = EditorBuildSettings.scenes.Where(s => s.enabled).Select(s => s.path).ToArray();
            Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(path)) ?? ".");

            var report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
            {
                scenes = scenes,
                locationPathName = path,
                target = target,
                options = BuildOptions.None
            });

            var summary = report.summary;
            Debug.Log($"[Ecos] Build {target}: {summary.result} · {summary.totalSize / (1024 * 1024)} MB · {summary.totalErrors} erros");
            return summary.result == BuildResult.Succeeded;
        }

        private static string Arg(string[] args, string name)
        {
            int i = Array.IndexOf(args, name);
            return i >= 0 && i + 1 < args.Length ? args[i + 1] : null;
        }
    }
}
