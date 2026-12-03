namespace Hunter.Core.Progress
{
    /// <summary>
    /// Правила прогресса забега между охотами: имена, слоты, ресурсы.
    /// </summary>
    public static class RunRules
    {
        /// <summary>Сколько слотов сохранения показывает окно загрузки.</summary>
        public const int SlotCount = 4;

        /// <summary>Минимальная длина имени персонажа после обрезки пробелов.</summary>
        public const int MinNameLength = 1;

        /// <summary>Максимальная длина имени персонажа.</summary>
        public const int MaxNameLength = 16;

        /// <summary>Номер первой охоты забега.</summary>
        public const int FirstHuntNumber = 1;

        /// <summary>Сколько процентов добытых ресурсов остаётся после поражения.</summary>
        public const int DefeatResourcePercent = 75;

        /// <summary>Сколько процентов ресурсов приносит охота под дебаффом «Позор племени».</summary>
        public const int ShameResourcePercent = 50;

        /// <summary>Множитель процентов: 100% — полная награда.</summary>
        public const int PercentScale = 100;

        /// <summary>Сколько Припасов даёт босс.</summary>
        public const int BossSupplyDrop = 10;

        /// <summary>Сколько Реликвий даёт босс.</summary>
        public const int BossRelicDrop = 2;
    }

    /// <summary>
    /// Правила имени персонажа: обрезка, проверка длины и уникальность в файлах сохранения.
    /// </summary>
    public static class CharacterNameRules
    {
        /// <summary>Убирает пробелы по краям; null превращается в пустую строку.</summary>
        public static string Normalize(string rawName)
        {
            return rawName == null ? string.Empty : rawName.Trim();
        }

        /// <summary>Имя непустое и не длиннее предела из <see cref="RunRules.MaxNameLength"/>.</summary>
        public static bool IsValid(string normalizedName)
        {
            return normalizedName != null &&
                   normalizedName.Length >= RunRules.MinNameLength &&
                   normalizedName.Length <= RunRules.MaxNameLength;
        }
    }
}
