using System;
using Hunter.Core;

namespace Hunter.Gameplay.Bootstrap
{
    /// <summary>
    /// Разбирает аргумент командной строки <c>-hunter-start-wave N</c>.
    /// Учитывается только в редакторе и development-сборках: в релизе bootstrap
    /// компонент отладочного старта не добавляет.
    /// </summary>
    public static class DebugStartWaveArgument
    {
        /// <summary>Имя аргумента командной строки.</summary>
        public const string ArgumentName = "-hunter-start-wave";

        /// <summary>Значение, означающее обычный старт с первой волны.</summary>
        public const int DisabledWave = 0;

        /// <summary>Читает номер волны из аргументов текущего процесса.</summary>
        public static int Read(int totalWaves)
        {
            return Parse(Environment.GetCommandLineArgs(), totalWaves);
        }

        /// <summary>Ищет аргумент в переданном списке: нужен для проверок без запуска процесса.</summary>
        public static int Parse(string[] arguments, int totalWaves)
        {
            if (arguments == null)
            {
                return DisabledWave;
            }

            // Последний элемент не может быть именем аргумента: после него нет значения.
            for (var index = 0; index < arguments.Length - 1; index++)
            {
                if (!string.Equals(arguments[index], ArgumentName, StringComparison.OrdinalIgnoreCase))
                {
                    continue;
                }

                return int.TryParse(arguments[index + 1], out var wave)
                    ? Clamp(wave, totalWaves)
                    : DisabledWave;
            }

            return DisabledWave;
        }

        /// <summary>Приводит номер волны к диапазону охоты; нечисловой старт отключает отладку.</summary>
        public static int Clamp(int wave, int totalWaves)
        {
            if (wave < HuntDefaults.FirstWaveNumber)
            {
                return DisabledWave;
            }

            var lastWave = totalWaves < HuntDefaults.FirstWaveNumber ? HuntDefaults.FirstWaveNumber : totalWaves;
            return wave > lastWave ? lastWave : wave;
        }
    }
}
