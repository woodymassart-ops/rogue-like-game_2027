using System;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using UnityEditor;
using UnityEditor.Build.Reporting;
using Debug = UnityEngine.Debug;

namespace RogueLikeGame.EditorTools.Build
{
    public static class WindowsBuild
    {
        public static void BuildWindows()
        {
            var elapsed = Stopwatch.StartNew();
            try
            {
                string version = ReadBuildVersion();
                string[] scenes = EditorBuildSettings.scenes
                    .Where(scene => scene.enabled)
                    .Select(scene => scene.path)
                    .ToArray();

                if (scenes.Length == 0)
                {
                    scenes = new[] { "Assets/Scenes/SampleScene.unity" };
                    Debug.Log($"Windows build: no enabled scenes. Using {scenes[0]}.");
                }

                bool demo = Environment.GetCommandLineArgs().Contains("-manorDemo");
                string outputDirectory = Path.GetFullPath(Path.Combine(UnityEngine.Application.dataPath,
                    demo ? "../Builds/WindowsDemo" : "../Builds/Windows"));
                Directory.CreateDirectory(outputDirectory);
                string executablePath = Path.Combine(outputDirectory, PlayerSettings.productName + ".exe");
                var options = new BuildPlayerOptions
                {
                    scenes = scenes,
                    extraScriptingDefines = demo ? new[] { "MANOR_DEMO" } : Array.Empty<string>(),
                    locationPathName = executablePath,
                    target = BuildTarget.StandaloneWindows64
                };

                BuildSummary summary;
                string originalVersion = PlayerSettings.bundleVersion;
                try
                {
                    if (version != null)
                        PlayerSettings.bundleVersion = version;

                    summary = UnityEditor.BuildPipeline.BuildPlayer(options).summary;
                }
                finally
                {
                    if (version != null)
                        PlayerSettings.bundleVersion = originalVersion;
                }

                string message = $"Windows build: {summary.result}, {summary.totalSize} bytes, " +
                    $"{summary.totalTime.TotalSeconds:F1} s, {summary.totalErrors} error(s).";
                if (summary.result != BuildResult.Succeeded)
                {
                    Debug.LogError(message);
                    EditorApplication.Exit(1);
                    return;
                }

                Debug.Log($"{message}\nWindows executable: {executablePath}");
            }
            catch (Exception exception)
            {
                Debug.LogError($"Windows build failed: size unavailable, {elapsed.Elapsed.TotalSeconds:F1} s. {exception}");
                EditorApplication.Exit(1);
            }
        }

        private static string ReadBuildVersion()
        {
            string[] arguments = Environment.GetCommandLineArgs();
            int index = Array.IndexOf(arguments, "-buildVersion");
            if (index < 0)
                return null;

            if (index + 1 >= arguments.Length || !Regex.IsMatch(arguments[index + 1], @"\A[0-9]+\.[0-9]+\.[0-9]+\z"))
                throw new ArgumentException("Expected -buildVersion x.y.z.");

            return arguments[index + 1];
        }
    }
}
