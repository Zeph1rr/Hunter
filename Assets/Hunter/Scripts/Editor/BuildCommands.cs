using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace Hunter.EditorTools
{
    /// <summary>
    /// Редакторские команды сборки. Собирает Windows-версию в Builds/Windows.
    /// </summary>
    public static class BuildCommands
    {
        private const string MenuPath = "Hunter/Build/Windows";
        private const string OutputDirectory = "Builds/Windows";
        private const string ExecutableName = "Hunter.exe";
        private const string LogPrefix = "[Build]";

        /// <summary>Собирает игру под Windows x64 из включённых сцен Build Settings.</summary>
        [MenuItem(MenuPath)]
        public static void BuildWindows()
        {
            var scenes = CollectEnabledScenes();
            if (scenes.Length == 0)
            {
                Debug.LogError($"{LogPrefix} нет включённых сцен в Build Settings.");
                return;
            }

            Directory.CreateDirectory(OutputDirectory);

            var options = new BuildPlayerOptions
            {
                scenes = scenes,
                locationPathName = Path.Combine(OutputDirectory, ExecutableName),
                target = BuildTarget.StandaloneWindows64,
                options = BuildOptions.None
            };

            var report = BuildPipeline.BuildPlayer(options);
            var summary = report.summary;
            Debug.Log(
                $"{LogPrefix} результат: {summary.result}, сцен: {scenes.Length}, " +
                $"размер: {summary.totalSize} байт, ошибок: {summary.totalErrors}");

            if (summary.result != BuildResult.Succeeded)
            {
                Debug.LogError($"{LogPrefix} сборка не удалась: {summary.result}");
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
