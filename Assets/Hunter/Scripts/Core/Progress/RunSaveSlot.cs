using System;

namespace Hunter.Core.Progress
{
    /// <summary>
    /// Описание одного слота окна загрузки: занят ли он, чей это забег и цел ли файл.
    /// </summary>
    public sealed class RunSaveSlot
    {
        /// <summary>Номер слота, 0…<see cref="RunRules.SlotCount"/> − 1.</summary>
        public int SlotIndex;

        /// <summary>В слоте есть файл сохранения.</summary>
        public bool IsOccupied;

        /// <summary>Файл есть, но прочитать его не удалось.</summary>
        public bool IsCorrupted;

        /// <summary>Имя персонажа: из заголовка файла или из его имени.</summary>
        public string CharacterName = string.Empty;

        /// <summary>Полный путь к файлу; пустая строка для свободного слота.</summary>
        public string FilePath = string.Empty;

        /// <summary>Разобранное сохранение; null для свободного и повреждённого слота.</summary>
        public RunSnapshot Snapshot;

        /// <summary>Слот можно загрузить.</summary>
        public bool IsLoadable => IsOccupied && !IsCorrupted && Snapshot != null;

        /// <summary>Номер охоты для подписи карточки.</summary>
        public int HuntNumber => Snapshot != null ? Snapshot.HuntNumber : 0;

        /// <summary>Время сохранения в UTC; для повреждённого файла — минимальное.</summary>
        public DateTime SavedAtUtc => Snapshot != null ? Snapshot.SavedAtUtc : DateTime.MinValue;
    }
}
