using System;
using System.IO;
using System.Text;

namespace Hunter.Core.Progress
{
    /// <summary>
    /// Бинарный формат сохранения забега: сигнатура, версия, контрольная сумма и явный
    /// список полей. При чтении несовпадение версии или контрольной суммы считается ошибкой,
    /// поэтому повреждённый слот не ломает остальные сохранения.
    /// </summary>
    public static class RunSaveFormat
    {
        /// <summary>Текущая версия формата. При изменении состава полей увеличивается.</summary>
        public const int CurrentVersion = 6;

        /// <summary>
        /// Самая старая версия, которую ещё можно прочитать. Версия 1 не знает
        /// о номере охоты последней постройки, версия 2 — о статистике трофеев
        /// и состоянии задания вождя, версия 3 — о событии костра и временном баффе,
        /// версия 4 — о дебаффе «Позор племени», версия 5 — о выбранном персонаже;
        /// отсутствующие поля читаются значениями по умолчанию.
        /// </summary>
        public const int MinimumSupportedVersion = 1;

        private const byte Magic0 = (byte)'H';
        private const byte Magic1 = (byte)'N';
        private const byte Magic2 = (byte)'T';
        private const byte Magic3 = (byte)'R';

        private const int MagicLength = 4;
        private const int VersionLength = sizeof(int);
        private const int ChecksumLength = sizeof(uint);
        private const int HeaderLength = MagicLength + VersionLength + ChecksumLength;

        private const uint FnvOffsetBasis = 2166136261u;
        private const uint FnvPrime = 16777619u;

        private const string CorruptedMessage = "Файл сохранения повреждён или имеет неизвестный формат.";
        private const string FileReadErrorMessage = "Не удалось прочитать файл сохранения.";

        /// <summary>
        /// Base64url от имени в UTF-8 без выравнивающих «=».
        /// Так в имени файла нет «/», «+» и других символов, недопустимых в Windows.
        /// </summary>
        public static string EncodeName(string characterName)
        {
            var bytes = Encoding.UTF8.GetBytes(characterName ?? string.Empty);
            return Convert.ToBase64String(bytes)
                .Replace('+', '-')
                .Replace('/', '_')
                .TrimEnd('=');
        }

        /// <summary>Обратное преобразование имени файла в имя персонажа.</summary>
        public static bool TryDecodeName(string encodedName, out string characterName)
        {
            characterName = string.Empty;

            if (string.IsNullOrEmpty(encodedName))
            {
                return false;
            }

            try
            {
                var base64 = encodedName.Replace('-', '+').Replace('_', '/');
                var padding = (4 - base64.Length % 4) % 4;
                if (padding > 0)
                {
                    base64 += new string('=', padding);
                }

                characterName = Encoding.UTF8.GetString(Convert.FromBase64String(base64));
                return true;
            }
            catch (Exception)
            {
                return false;
            }
        }

        /// <summary>Собирает байты файла: заголовок с контрольной суммой и полезные данные.</summary>
        public static byte[] Serialize(RunSnapshot snapshot)
        {
            if (snapshot == null)
            {
                throw new ArgumentNullException(nameof(snapshot));
            }

            byte[] payload;
            using (var payloadStream = new MemoryStream())
            {
                using (var writer = new BinaryWriter(payloadStream, Encoding.UTF8, true))
                {
                    WritePayload(writer, snapshot);
                }

                payload = payloadStream.ToArray();
            }

            using var fileStream = new MemoryStream();
            using (var writer = new BinaryWriter(fileStream, Encoding.UTF8, true))
            {
                writer.Write(Magic0);
                writer.Write(Magic1);
                writer.Write(Magic2);
                writer.Write(Magic3);
                writer.Write(CurrentVersion);
                writer.Write(ComputeChecksum(payload));
                writer.Write(payload);
            }

            return fileStream.ToArray();
        }

        /// <summary>Разбирает байты файла и проверяет заголовок, версию и контрольную сумму.</summary>
        public static bool TryDeserialize(byte[] data, out RunSnapshot snapshot, out string error)
        {
            snapshot = null;
            error = string.Empty;

            if (data == null || data.Length <= HeaderLength)
            {
                error = CorruptedMessage;
                return false;
            }

            try
            {
                using var stream = new MemoryStream(data, false);
                using var reader = new BinaryReader(stream, Encoding.UTF8, true);

                if (reader.ReadByte() != Magic0 ||
                    reader.ReadByte() != Magic1 ||
                    reader.ReadByte() != Magic2 ||
                    reader.ReadByte() != Magic3)
                {
                    error = CorruptedMessage;
                    return false;
                }

                var version = reader.ReadInt32();
                if (version < MinimumSupportedVersion || version > CurrentVersion)
                {
                    error = $"Версия сохранения {version} не поддерживается (нужна {CurrentVersion}).";
                    return false;
                }

                var checksum = reader.ReadUInt32();
                var payload = reader.ReadBytes(data.Length - HeaderLength);

                if (ComputeChecksum(payload) != checksum)
                {
                    error = CorruptedMessage;
                    return false;
                }

                using var payloadStream = new MemoryStream(payload, false);
                using var payloadReader = new BinaryReader(payloadStream, Encoding.UTF8, true);
                snapshot = ReadPayload(payloadReader, version);

                if (!CharacterNameRules.IsValid(snapshot.CharacterName))
                {
                    error = "В сохранении отсутствует корректное имя персонажа.";
                    snapshot = null;
                    return false;
                }

                return true;
            }
            catch (Exception)
            {
                snapshot = null;
                error = CorruptedMessage;
                return false;
            }
        }

        /// <summary>Читает файл сохранения; отсутствие файла и повреждение различаются по error.</summary>
        public static bool TryReadFile(string filePath, out RunSnapshot snapshot, out string error)
        {
            snapshot = null;
            error = string.Empty;

            if (!File.Exists(filePath))
            {
                error = FileReadErrorMessage;
                return false;
            }

            try
            {
                return TryDeserialize(File.ReadAllBytes(filePath), out snapshot, out error);
            }
            catch (Exception)
            {
                snapshot = null;
                error = FileReadErrorMessage;
                return false;
            }
        }

        /// <summary>
        /// Пишет сохранение атомарно: сначала временный файл, затем замена основного.
        /// Временный файл лежит рядом и удаляется при ошибке.
        /// </summary>
        public static void WriteFile(string filePath, RunSnapshot snapshot)
        {
            var temporaryPath = filePath + ".tmp";
            var bytes = Serialize(snapshot);
            File.WriteAllBytes(temporaryPath, bytes);

            try
            {
                if (File.Exists(filePath))
                {
                    File.Replace(temporaryPath, filePath, null);
                }
                else
                {
                    File.Move(temporaryPath, filePath);
                }
            }
            catch (Exception)
            {
                if (File.Exists(filePath))
                {
                    File.Delete(filePath);
                }

                File.Move(temporaryPath, filePath);
            }
        }

        private static void WritePayload(BinaryWriter writer, RunSnapshot snapshot)
        {
            writer.Write(snapshot.SlotIndex);
            writer.Write(snapshot.SavedAtUtcTicks);
            writer.Write(snapshot.HuntNumber);
            writer.Write(snapshot.Supplies);
            writer.Write(snapshot.Relics);
            writer.Write(snapshot.CompletedHunts);
            writer.Write(snapshot.Victories);
            writer.Write(snapshot.Defeats);
            writer.Write(snapshot.BossesKilled);

            writer.Write(snapshot.CharacterName ?? string.Empty);

            var buildings = snapshot.Buildings ?? new System.Collections.Generic.List<BuildingId>();
            writer.Write(buildings.Count);
            for (var index = 0; index < buildings.Count; index++)
            {
                writer.Write((int)buildings[index]);
            }

            var upgrades = snapshot.Upgrades ?? new System.Collections.Generic.List<RunUpgradeLevel>();
            writer.Write(upgrades.Count);
            for (var index = 0; index < upgrades.Count; index++)
            {
                writer.Write(upgrades[index].UpgradeId);
                writer.Write(upgrades[index].Level);
            }

            writer.Write(snapshot.LastBuildHuntNumber);

            // Поля третьей версии: трофеи Шатра охотника и сюжетная цепочка вождя.
            writer.Write(snapshot.EnemiesKilled);
            writer.Write(snapshot.RelicsCollected);
            writer.Write(snapshot.ActiveQuestIndex);
            writer.Write(snapshot.QuestProgress);

            // Поля четвёртой версии: событие Большого костра и временный бафф.
            writer.Write((int)snapshot.CampfireBuffId);
            writer.Write(snapshot.CampfireBuffHuntsLeft);
            writer.Write(snapshot.CampfireEventIndex);

            // Пятая версия: дебафф «Позор племени».
            writer.Write(snapshot.ShameActive);

            // Шестая версия: выбранный персонаж.
            writer.Write((int)snapshot.CharacterId);
        }

        private static RunSnapshot ReadPayload(BinaryReader reader, int version)
        {
            var snapshot = new RunSnapshot
            {
                SlotIndex = reader.ReadInt32(),
                SavedAtUtcTicks = reader.ReadInt64(),
                HuntNumber = reader.ReadInt32(),
                Supplies = reader.ReadInt32(),
                Relics = reader.ReadInt32()
            };

            // Версии 1–3 хранили счётчик охот до события; версия 4 заменила его шансом.
            if (version < 4)
            {
                reader.ReadInt32();
            }

            snapshot.CompletedHunts = reader.ReadInt32();
            snapshot.Victories = reader.ReadInt32();
            snapshot.Defeats = reader.ReadInt32();
            snapshot.BossesKilled = reader.ReadInt32();
            snapshot.CharacterName = reader.ReadString();

            var buildingCount = reader.ReadInt32();
            if (buildingCount < 0)
            {
                throw new InvalidDataException();
            }

            snapshot.Buildings = new System.Collections.Generic.List<BuildingId>(buildingCount);
            for (var index = 0; index < buildingCount; index++)
            {
                snapshot.Buildings.Add((BuildingId)reader.ReadInt32());
            }

            var upgradeCount = reader.ReadInt32();
            if (upgradeCount < 0)
            {
                throw new InvalidDataException();
            }

            snapshot.Upgrades = new System.Collections.Generic.List<RunUpgradeLevel>(upgradeCount);
            for (var index = 0; index < upgradeCount; index++)
            {
                snapshot.Upgrades.Add(new RunUpgradeLevel
                {
                    UpgradeId = reader.ReadInt32(),
                    Level = reader.ReadInt32()
                });
            }

            // Поле появилось во второй версии: старые сейвы читаются как «не строили».
            if (version >= 2)
            {
                snapshot.LastBuildHuntNumber = reader.ReadInt32();
            }

            // Поля третьей версии: сейвы версий 1–2 читаются с нулевыми трофеями
            // и первым заданием вождя.
            if (version >= 3)
            {
                snapshot.EnemiesKilled = reader.ReadInt32();
                snapshot.RelicsCollected = reader.ReadInt32();
                snapshot.ActiveQuestIndex = reader.ReadInt32();
                snapshot.QuestProgress = reader.ReadInt32();
            }

            // Поля четвёртой версии: сейвы версий 1–3 читаются без события и баффа.
            if (version >= 4)
            {
                var buffId = (CampfireBuffId)reader.ReadInt32();
                snapshot.CampfireBuffId = CampfireBuffRules.IsKnown(buffId)
                    ? buffId
                    : CampfireBuffId.None;
                snapshot.CampfireBuffHuntsLeft = reader.ReadInt32();

                var eventIndex = reader.ReadInt32();
                snapshot.CampfireEventIndex = CampfireEventRules.IsActive(eventIndex)
                    ? eventIndex
                    : CampfireEventRules.NoEventIndex;
            }

            // Пятая версия: сейвы версий 1–4 читаются без «Позора племени».
            if (version >= 5)
            {
                snapshot.ShameActive = reader.ReadBoolean();
            }

            // Шестая версия: сейвы версий 1–5 читаются берсерком.
            if (version >= 6)
            {
                var characterId = (CharacterId)reader.ReadInt32();
                snapshot.CharacterId = CharacterCatalog.Normalize(characterId);
            }

            return snapshot;
        }

        /// <summary>FNV-1a по полезным данным: дешёвая проверка целостности.</summary>
        private static uint ComputeChecksum(byte[] payload)
        {
            var hash = FnvOffsetBasis;
            for (var index = 0; index < payload.Length; index++)
            {
                hash ^= payload[index];
                hash *= FnvPrime;
            }

            return hash;
        }
    }
}
