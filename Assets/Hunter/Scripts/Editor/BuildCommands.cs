using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace Hunter.EditorTools
{
    /// <summary>
    /// Редакторские команды сборки. Собирает Windows-версию в Builds/Windows,
    /// а development-версию — в Builds/WindowsDev.
    /// </summary>
    public static class BuildCommands
    {
        private const string MenuPath = "Hunter/Build/Windows";
        private const string DevelopmentMenuPath = "Hunter/Build/Windows (Development)";
        private const string OutputDirectory = "Builds/Windows";
        private const string DevelopmentOutputDirectory = "Builds/WindowsDev";
        private const string ExecutableName = "Hunter.exe";
        private const string LogPrefix = "[Build]";
        private const string ReleaseLabel = "релизная";
        private const string DevelopmentLabel = "development";

        /// <summary>Собирает игру под Windows x64 из включённых сцен Build Settings.</summary>
        [MenuItem(MenuPath)]
        public static void BuildWindows()
        {
            Build(BuildOptions.None, OutputDirectory, ReleaseLabel);
        }

        /// <summary>
        /// Собирает development-версию: в ней доступны отладочные слои и старт с выбранной волны.
        /// </summary>
        [MenuItem(DevelopmentMenuPath)]
        public static void BuildWindowsDevelopment()
        {
            Build(BuildOptions.Development, DevelopmentOutputDirectory, DevelopmentLabel);
        }

        private static void Build(BuildOptions options, string outputDirectory, string label)
        {
            var scenes = CollectEnabledScenes();
            if (scenes.Length == 0)
            {
                Debug.LogError($"{LogPrefix} нет включённых сцен в Build Settings.");
                return;
            }

            Directory.CreateDirectory(outputDirectory);

            var buildOptions = new BuildPlayerOptions
            {
                scenes = scenes,
                locationPathName = Path.Combine(outputDirectory, ExecutableName),
                target = BuildTarget.StandaloneWindows64,
                options = options
            };

            var report = BuildPipeline.BuildPlayer(buildOptions);
            var summary = report.summary;
            Debug.Log(
                $"{LogPrefix} {label} сборка: результат: {summary.result}, сцен: {scenes.Length}, " +
                $"размер: {summary.totalSize} байт, ошибок: {summary.totalErrors}");

            if (summary.result != BuildResult.Succeeded)
            {
                Debug.LogError($"{LogPrefix} {label} сборка не удалась: {summary.result}");
            }
        }

        /// <summary>Возвращает пути сцен, отмеченных в Build Settings.</summary>
        private static string[] CollectEnabledScenes()
        {
            var enabled = new List<string>();

            foreach (var scene in EditorBuildSettings.scenes)
            {
                if (scene.enabled)
                {
                    enabled.Add(scene.path);
                }
            }

            return enabled.ToArray();
        }
    }
}
