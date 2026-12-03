using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

namespace Hunter.Core.Progress
{
    /// <summary>
    /// Файлы сохранений забега: каталог Saves, имена из Base64url и разбор четырёх слотов.
    /// Каталог передаётся в конструктор, поэтому логику можно проверить во временной папке.
    /// </summary>
    public sealed class RunSaveStorage
    {
        /// <summary>Имя каталога сохранений внутри persistentDataPath.</summary>
        public const string DirectoryName = "Saves";

        private const string ConflictMessageFormat =
            "RunSaveStorage: номер слота {0} встречается дважды, взят более новый файл «{1}».";
        private const string CorruptedMessageFormat =
            "RunSaveStorage: файл «{0}» повреждён: {1}";
        private const string DirectoryErrorMessageFormat =
            "RunSaveStorage: не удалось прочитать каталог «{0}»: {1}";
        private const string WriteErrorMessageFormat =
            "RunSaveStorage: не удалось записать сохранение «{0}»: {1}";

        private static RunSaveStorage _default;

        private readonly string _directory;

        public RunSaveStorage(string directory)
        {
            _directory = directory ?? string.Empty;
        }

        /// <summary>Хранилище в persistentDataPath/Saves, которым пользуется игра.</summary>
        public static RunSaveStorage Default =>
            _default ??= new RunSaveStorage(Path.Combine(Application.persistentDataPath, DirectoryName));

        public string Directory => _directory;

        /// <summary>Занято ли имя в любом из слотов или файле сохранения.</summary>
        public bool IsNameTaken(string characterName)
        {
            var normalized = CharacterNameRules.Normalize(characterName);
            if (!CharacterNameRules.IsValid(normalized))
            {
                return false;
            }

            var slots = ReadSlots();
            for (var index = 0; index < slots.Length; index++)
            {
                if (!slots[index].IsOccupied)
                {
                    continue;
                }

                if (string.Equals(slots[index].CharacterName, normalized, StringComparison.OrdinalIgnoreCase))
                {
                    return true;
                }
            }

            return File.Exists(GetFilePath(normalized));
        }

        /// <summary>Первый свободный слот или −1, если заняты все четыре.</summary>
        public int FindFreeSlot()
        {
            var slots = ReadSlots();
            for (var index = 0; index < slots.Length; index++)
            {
                if (!slots[index].IsOccupied)
                {
                    return slots[index].SlotIndex;
                }
            }

            return -1;
        }

        /// <summary>Четыре карточки загрузки в порядке слотов.</summary>
        public RunSaveSlot[] ReadSlots()
        {
            var slots = new RunSaveSlot[RunRules.SlotCount];
            for (var index = 0; index < slots.Length; index++)
            {
                slots[index] = new RunSaveSlot { SlotIndex = index };
            }

            if (!System.IO.Directory.Exists(_directory))
            {
                return slots;
            }

            string[] files;
            try
            {
                files = System.IO.Directory.GetFiles(_directory);
            }
            catch (Exception exception)
            {
                Debug.LogWarning(string.Format(DirectoryErrorMessageFormat, _directory, exception.Message));
                return slots;
            }

            for (var fileIndex = 0; fileIndex < files.Length; fileIndex++)
            {
                var filePath = files[fileIndex];

                // Файлы сохранений забега не имеют расширения: settings.json и временные .tmp пропускаем.
                if (!string.IsNullOrEmpty(Path.GetExtension(filePath)))
                {
                    continue;
                }

                var fileName = Path.GetFileName(filePath);
                if (!RunSaveFormat.TryReadFile(filePath, out var snapshot, out var error))
                {
                    AddCorruptedSlot(slots, filePath, fileName, error);
                    continue;
                }

                if (snapshot.SlotIndex < 0 || snapshot.SlotIndex >= RunRules.SlotCount)
                {
                    AddCorruptedSlot(
                        slots,
                        filePath,
                        fileName,
                        $"номер слота {snapshot.SlotIndex} вне диапазона.");
                    continue;
                }

                var existing = slots[snapshot.SlotIndex];
                if (existing.IsOccupied)
                {
                    // Один номер слота на двух файлах: остаётся более свежий.
                    if (IsNewer(filePath, snapshot, existing))
                    {
                        Debug.LogWarning(string.Format(ConflictMessageFormat, snapshot.SlotIndex, filePath));
                        FillSlot(slots[snapshot.SlotIndex], filePath, snapshot);
                    }
                    else
                    {
                        Debug.LogWarning(string.Format(ConflictMessageFormat, snapshot.SlotIndex, existing.FilePath));
                    }

                    continue;
                }

                FillSlot(existing, filePath, snapshot);
            }

            return slots;
        }

        /// <summary>Читает слот по номеру. Повреждённый и пустой слот возвращают false.</summary>
        public bool TryLoad(int slotIndex, out RunSnapshot snapshot)
        {
            snapshot = null;

            var slots = ReadSlots();
            if (slotIndex < 0 || slotIndex >= slots.Length)
            {
                return false;
            }

            var slot = slots[slotIndex];
            if (!slot.IsLoadable)
            {
                return false;
            }

            snapshot = slot.Snapshot;
            return true;
        }

        /// <summary>Пишет сохранение в файл с именем персонажа из снимка.</summary>
        public bool Save(RunSnapshot snapshot)
        {
            if (snapshot == null || !CharacterNameRules.IsValid(snapshot.CharacterName))
            {
                return false;
            }

            try
            {
                EnsureDirectory();
                RunSaveFormat.WriteFile(GetFilePath(snapshot.CharacterName), snapshot.CloneForSave());
                return true;
            }
            catch (Exception exception)
            {
                Debug.LogError(string.Format(WriteErrorMessageFormat, snapshot.CharacterName, exception.Message));
                return false;
            }
        }

        /// <summary>
        /// Записывает забег в выбранный слот, заменяя прежний файл этого слота.
        /// Используется и при новой игре, когда все четыре слота заняты.
        /// </summary>
        public bool ReplaceSlot(int slotIndex, RunSnapshot snapshot)
        {
            if (snapshot == null ||
                slotIndex < 0 ||
                slotIndex >= RunRules.SlotCount ||
                !CharacterNameRules.IsValid(snapshot.CharacterName))
            {
                return false;
            }

            var slots = ReadSlots();
            var previous = slots[slotIndex];
            if (previous.IsOccupied)
            {
                DeleteFile(previous.FilePath);
            }

            var sameNamePath = GetFilePath(snapshot.CharacterName);
            if (File.Exists(sameNamePath) && !string.Equals(sameNamePath, previous.FilePath, StringComparison.OrdinalIgnoreCase))
            {
                DeleteFile(sameNamePath);
            }

            snapshot.SlotIndex = slotIndex;
            return Save(snapshot);
        }

        /// <summary>Удаляет файл слота; пустой и повреждённый слот тоже очищаются.</summary>
        public bool DeleteSlot(int slotIndex)
        {
            var slots = ReadSlots();
            if (slotIndex < 0 || slotIndex >= slots.Length || !slots[slotIndex].IsOccupied)
            {
                return false;
            }

            DeleteFile(slots[slotIndex].FilePath);
            return true;
        }

        /// <summary>Полный путь к файлу сохранения по имени персонажа.</summary>
        public string GetFilePath(string characterName)
        {
            return Path.Combine(_directory, RunSaveFormat.EncodeName(CharacterNameRules.Normalize(characterName)));
        }

        private void EnsureDirectory()
        {
            if (!System.IO.Directory.Exists(_directory))
            {
                System.IO.Directory.CreateDirectory(_directory);
            }
        }

        private static void FillSlot(RunSaveSlot slot, string filePath, RunSnapshot snapshot)
        {
            slot.IsOccupied = true;
            slot.IsCorrupted = false;
            slot.FilePath = filePath;
            slot.Snapshot = snapshot;
            slot.CharacterName = snapshot.CharacterName;
        }

        private void AddCorruptedSlot(
            RunSaveSlot[] slots,
            string filePath,
            string fileName,
            string error)
        {
            Debug.LogWarning(string.Format(CorruptedMessageFormat, fileName, error));

            var slot = FindFirstFree(slots);
            if (slot == null)
            {
                return;
            }

            slot.IsOccupied = true;
            slot.IsCorrupted = true;
            slot.FilePath = filePath;
            slot.Snapshot = null;
            slot.CharacterName = RunSaveFormat.TryDecodeName(fileName, out var decodedName)
                ? decodedName
                : fileName;
        }

        private static RunSaveSlot FindFirstFree(IReadOnlyList<RunSaveSlot> slots)
        {
            for (var index = 0; index < slots.Count; index++)
            {
                if (!slots[index].IsOccupied)
                {
                    return slots[index];
                }
            }

            return null;
        }

        private static bool IsNewer(string candidatePath, RunSnapshot candidate, RunSaveSlot existing)
        {
            DateTime candidateTime;
            try
            {
                candidateTime = File.GetLastWriteTimeUtc(candidatePath);
            }
            catch (Exception)
            {
                candidateTime = DateTime.MinValue;
            }

            DateTime existingTime;
            try
            {
                existingTime = File.GetLastWriteTimeUtc(existing.FilePath);
            }
            catch (Exception)
            {
                existingTime = DateTime.MinValue;
            }

            if (candidateTime != existingTime)
            {
                return candidateTime > existingTime;
            }

            return candidate.SavedAtUtcTicks > existing.Snapshot.SavedAtUtcTicks;
        }

        private static void DeleteFile(string filePath)
        {
            if (string.IsNullOrEmpty(filePath) || !File.Exists(filePath))
            {
                return;
            }

            try
            {
                File.Delete(filePath);
            }
            catch (Exception exception)
            {
                Debug.LogWarning($"RunSaveStorage: не удалось удалить файл «{filePath}»: {exception.Message}");
            }
        }
    }
}
