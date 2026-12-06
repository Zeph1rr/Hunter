using System;
using System.IO;
using Hunter.Core;
using Hunter.Core.Progress;
using NUnit.Framework;
using UnityEngine.TestTools;

namespace Hunter.Tests.EditMode
{
    /// <summary>
    /// Проверки прогресса забега: правила имени, бинарный формат сохранения и четыре слота.
    /// </summary>
    public sealed class RunSaveTests
    {
        private const string FirstName = "Грим";
        private const string SecondName = "Аска";
        private const int FirstSlot = 0;
        private const int SecondSlot = 1;
        private const int Supplies = 42;
        private const int Relics = 3;
        private const int HuntNumber = 4;
        private const string CorruptedFileName = "BadName";
        private const string SettingsFileName = "settings.json";
        private const int MagicLength = 4;
        private const int VersionLength = sizeof(int);
        private const int ChecksumLength = sizeof(uint);
        private const int HeaderLength = MagicLength + VersionLength + ChecksumLength;
        private const int LegacyVersion = 1;
        private const int SecondLegacyVersion = 2;
        private const int ThirdLegacyVersion = 3;
        private const int FourthLegacyVersion = 4;
        private const int FifthLegacyVersion = 5;
        private const int CampfireEventIndex = 1;

        // Смещение сразу после полей SlotIndex, SavedAtUtcTicks, HuntNumber, Supplies и Relics.
        private const int RelicsEndOffset = sizeof(int) + sizeof(long) + sizeof(int) * 3;

        // Хвост четвёртой версии: бафф, срок баффа и событие костра.
        private const int CampfireFieldsLength = sizeof(int) * 3;

        // Пятая версия добавила один байт «Позора племени».
        private const int ShameFieldLength = sizeof(bool);

        // Шестая версия добавила идентификатор персонажа.
        private const int CharacterFieldLength = sizeof(int);
        private const int QuestFieldsLength = sizeof(int) * 4;
        private const uint FnvOffsetBasis = 2166136261u;
        private const uint FnvPrime = 16777619u;

        private static readonly byte[] Magic = { (byte)'H', (byte)'N', (byte)'T', (byte)'R' };

        private string _directory;

        [SetUp]
        public void SetUp()
        {
            _directory = Path.Combine(Path.GetTempPath(), "HunterRunSaveTests", Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(_directory);
        }

        [TearDown]
        public void TearDown()
        {
            if (Directory.Exists(_directory))
            {
                Directory.Delete(_directory, true);
            }
        }

        [Test]
        public void CharacterNameRules_TrimsAndChecksLength()
        {
            Assert.That(CharacterNameRules.Normalize("  Грим  "), Is.EqualTo(FirstName));
            Assert.That(CharacterNameRules.Normalize(null), Is.EqualTo(string.Empty));
            Assert.That(CharacterNameRules.IsValid(string.Empty), Is.False);
            Assert.That(CharacterNameRules.IsValid(new string('а', RunRules.MaxNameLength)), Is.True);
            Assert.That(CharacterNameRules.IsValid(new string('а', RunRules.MaxNameLength + 1)), Is.False);
        }

        [Test]
        public void RunSaveFormat_EncodeName_IsBase64UrlWithoutPadding()
        {
            var encoded = RunSaveFormat.EncodeName(FirstName);

            Assert.That(encoded, Does.Not.Contain("="));
            Assert.That(encoded, Does.Not.Contain("/"));
            Assert.That(encoded, Does.Not.Contain("+"));

            Assert.That(RunSaveFormat.TryDecodeName(encoded, out var decoded), Is.True);
            Assert.That(decoded, Is.EqualTo(FirstName));
        }

        [Test]
        public void RunSaveFormat_RoundTripsAllFields()
        {
            var source = CreateSnapshot(FirstName, FirstSlot);
            var bytes = RunSaveFormat.Serialize(source);

            Assert.That(RunSaveFormat.TryDeserialize(bytes, out var restored, out var error), Is.True, error);
            Assert.That(restored.CharacterName, Is.EqualTo(FirstName));
            Assert.That(restored.CharacterId, Is.EqualTo(CharacterId.BowHunter));
            Assert.That(restored.SlotIndex, Is.EqualTo(FirstSlot));
            Assert.That(restored.HuntNumber, Is.EqualTo(HuntNumber));
            Assert.That(restored.Supplies, Is.EqualTo(Supplies));
            Assert.That(restored.Relics, Is.EqualTo(Relics));
            Assert.That(restored.CampfireEventIndex, Is.EqualTo(CampfireEventIndex));
            Assert.That(restored.CampfireBuffId, Is.EqualTo(CampfireBuffId.Feast));
            Assert.That(restored.CampfireBuffHuntsLeft, Is.EqualTo(1));
            Assert.That(restored.ShameActive, Is.True);
            Assert.That(restored.LastBuildHuntNumber, Is.EqualTo(2));
            Assert.That(restored.CompletedHunts, Is.EqualTo(3));
            Assert.That(restored.Victories, Is.EqualTo(2));
            Assert.That(restored.Defeats, Is.EqualTo(1));
            Assert.That(restored.BossesKilled, Is.EqualTo(2));
            Assert.That(restored.EnemiesKilled, Is.EqualTo(57));
            Assert.That(restored.RelicsCollected, Is.EqualTo(12));
            Assert.That(restored.ActiveQuestIndex, Is.EqualTo(2));
            Assert.That(restored.QuestProgress, Is.EqualTo(1));
            Assert.That(restored.Buildings, Does.Contain(BuildingId.HunterTent));
            Assert.That(restored.Upgrades.Count, Is.EqualTo(2));
            Assert.That(restored.Upgrades[1].UpgradeId, Is.EqualTo((int)Hunter.Core.UpgradeId.MaxHealth));
            Assert.That(restored.Upgrades[1].Level, Is.EqualTo(2));
        }

        [Test]
        public void RunSaveFormat_ReadsVersionOneWithoutBuildHuntNumber()
        {
            var legacy = BuildLegacySave(RunSaveFormat.Serialize(CreateSnapshot(FirstName, FirstSlot)), LegacyVersion);

            Assert.That(RunSaveFormat.TryDeserialize(legacy, out var restored, out var error), Is.True, error);
            Assert.That(restored.CharacterName, Is.EqualTo(FirstName));
            Assert.That(restored.LastBuildHuntNumber, Is.Zero);
            Assert.That(restored.EnemiesKilled, Is.Zero);
            Assert.That(restored.RelicsCollected, Is.Zero);
            Assert.That(restored.ActiveQuestIndex, Is.EqualTo(TribeQuestRules.FirstQuestIndex));
            Assert.That(restored.CampfireEventIndex, Is.EqualTo(CampfireEventRules.NoEventIndex));
            Assert.That(restored.CampfireBuffId, Is.EqualTo(CampfireBuffId.None));
            Assert.That(restored.CampfireBuffHuntsLeft, Is.Zero);
            Assert.That(restored.ShameActive, Is.False);
            Assert.That(restored.CharacterId, Is.EqualTo(CharacterCatalog.DefaultId));
            Assert.That(restored.Upgrades.Count, Is.EqualTo(2));
        }

        [Test]
        public void RunSaveFormat_ReadsVersionTwoWithoutQuestAndTrophyFields()
        {
            var legacy = BuildLegacySave(RunSaveFormat.Serialize(CreateSnapshot(FirstName, FirstSlot)), SecondLegacyVersion);

            Assert.That(RunSaveFormat.TryDeserialize(legacy, out var restored, out var error), Is.True, error);
            Assert.That(restored.LastBuildHuntNumber, Is.EqualTo(2));
            Assert.That(restored.EnemiesKilled, Is.Zero);
            Assert.That(restored.RelicsCollected, Is.Zero);
            Assert.That(restored.ActiveQuestIndex, Is.EqualTo(TribeQuestRules.FirstQuestIndex));
            Assert.That(restored.QuestProgress, Is.Zero);
            Assert.That(restored.CampfireEventIndex, Is.EqualTo(CampfireEventRules.NoEventIndex));
        }

        [Test]
        public void RunSaveFormat_ReadsVersionThreeWithoutCampfireFields()
        {
            var legacy = BuildLegacySave(RunSaveFormat.Serialize(CreateSnapshot(FirstName, FirstSlot)), ThirdLegacyVersion);

            Assert.That(RunSaveFormat.TryDeserialize(legacy, out var restored, out var error), Is.True, error);
            Assert.That(restored.EnemiesKilled, Is.EqualTo(57));
            Assert.That(restored.ActiveQuestIndex, Is.EqualTo(2));
            Assert.That(restored.CampfireEventIndex, Is.EqualTo(CampfireEventRules.NoEventIndex));
            Assert.That(restored.CampfireBuffId, Is.EqualTo(CampfireBuffId.None));
            Assert.That(restored.CampfireBuffHuntsLeft, Is.Zero);
            Assert.That(restored.ShameActive, Is.False);
        }

        [Test]
        public void RunSaveFormat_ReadsVersionFourWithoutShameField()
        {
            var legacy = BuildLegacySave(RunSaveFormat.Serialize(CreateSnapshot(FirstName, FirstSlot)), FourthLegacyVersion);

            Assert.That(RunSaveFormat.TryDeserialize(legacy, out var restored, out var error), Is.True, error);
            Assert.That(restored.CampfireEventIndex, Is.EqualTo(CampfireEventIndex));
            Assert.That(restored.CampfireBuffId, Is.EqualTo(CampfireBuffId.Feast));
            Assert.That(restored.CampfireBuffHuntsLeft, Is.EqualTo(1));
            Assert.That(restored.EnemiesKilled, Is.EqualTo(57));
            Assert.That(restored.ShameActive, Is.False);
            Assert.That(restored.CharacterId, Is.EqualTo(CharacterCatalog.DefaultId));
        }

        [Test]
        public void RunSaveFormat_ReadsVersionFiveWithoutCharacterField()
        {
            var legacy = BuildLegacySave(
                RunSaveFormat.Serialize(CreateSnapshot(FirstName, FirstSlot)),
                FifthLegacyVersion);

            Assert.That(RunSaveFormat.TryDeserialize(legacy, out var restored, out var error), Is.True, error);
            Assert.That(restored.ShameActive, Is.True);
            Assert.That(restored.CharacterId, Is.EqualTo(CharacterCatalog.DefaultId));
        }

        [Test]
        public void RunSaveFormat_RejectsCorruptedChecksum()
        {
            var bytes = RunSaveFormat.Serialize(CreateSnapshot(FirstName, FirstSlot));
            bytes[bytes.Length - 1] ^= 0xFF;

            Assert.That(RunSaveFormat.TryDeserialize(bytes, out var restored, out _), Is.False);
            Assert.That(restored, Is.Null);
        }

        [Test]
        public void RunSaveFormat_RejectsUnknownVersion()
        {
            var bytes = RunSaveFormat.Serialize(CreateSnapshot(FirstName, FirstSlot));

            // Версия лежит сразу после четырёх байт сигнатуры.
            BitConverter.GetBytes(RunSaveFormat.CurrentVersion + 1).CopyTo(bytes, 4);

            Assert.That(RunSaveFormat.TryDeserialize(bytes, out _, out var error), Is.False);
            Assert.That(error, Does.Contain("Версия"));
        }

        [Test]
        public void RunSaveStorage_ReadSlots_OrdersBySlotAndSkipsTemporaryFiles()
        {
            var storage = new RunSaveStorage(_directory);
            Assert.That(storage.Save(CreateSnapshot(FirstName, FirstSlot)), Is.True);
            Assert.That(storage.Save(CreateSnapshot(SecondName, SecondSlot)), Is.True);

            var temporaryPath = Path.Combine(_directory, RunSaveFormat.EncodeName("Временный") + ".tmp");
            File.WriteAllText(temporaryPath, "temporary");

            var slots = storage.ReadSlots();

            Assert.That(slots.Length, Is.EqualTo(RunRules.SlotCount));
            Assert.That(slots[FirstSlot].IsLoadable, Is.True);
            Assert.That(slots[FirstSlot].CharacterName, Is.EqualTo(FirstName));
            Assert.That(slots[FirstSlot].HuntNumber, Is.EqualTo(HuntNumber));
            Assert.That(slots[SecondSlot].CharacterName, Is.EqualTo(SecondName));
            Assert.That(slots[2].IsOccupied, Is.False);
            Assert.That(slots[3].IsOccupied, Is.False);
        }

        [Test]
        public void RunSaveStorage_ReadSlots_IgnoresSettingsFile()
        {
            var storage = new RunSaveStorage(_directory);
            File.WriteAllText(Path.Combine(_directory, SettingsFileName), "{\"language\":\"ru\"}");

            var slots = storage.ReadSlots();

            Assert.That(slots[FirstSlot].IsOccupied, Is.False);
            Assert.That(slots[SecondSlot].IsOccupied, Is.False);
            Assert.That(slots[2].IsOccupied, Is.False);
            Assert.That(slots[3].IsOccupied, Is.False);
            LogAssert.NoUnexpectedReceived();
        }

        [Test]
        public void RunSaveStorage_IsNameTaken_IgnoresCase()
        {
            var storage = new RunSaveStorage(_directory);
            Assert.That(storage.Save(CreateSnapshot(FirstName, FirstSlot)), Is.True);

            Assert.That(storage.IsNameTaken(FirstName), Is.True);
            Assert.That(storage.IsNameTaken(FirstName.ToUpperInvariant()), Is.True);
            Assert.That(storage.IsNameTaken(SecondName), Is.False);
        }

        [Test]
        public void RunSaveStorage_ReplaceSlot_RemovesPreviousFileOfSlot()
        {
            var storage = new RunSaveStorage(_directory);
            Assert.That(storage.Save(CreateSnapshot(FirstName, FirstSlot)), Is.True);
            var previousPath = storage.GetFilePath(FirstName);

            var replacement = CreateSnapshot(SecondName, FirstSlot);
            Assert.That(storage.ReplaceSlot(FirstSlot, replacement), Is.True);

            Assert.That(File.Exists(previousPath), Is.False);
            Assert.That(storage.TryLoad(FirstSlot, out var loaded), Is.True);
            Assert.That(loaded.CharacterName, Is.EqualTo(SecondName));
            Assert.That(storage.FindFreeSlot(), Is.EqualTo(SecondSlot));
        }

        [Test]
        public void RunSaveStorage_CorruptedFile_IsMarkedAndSkipped()
        {
            var storage = new RunSaveStorage(_directory);
            var corruptedPath = Path.Combine(_directory, RunSaveFormat.EncodeName(CorruptedFileName));
            File.WriteAllBytes(corruptedPath, new byte[] { 1, 2, 3, 4, 5 });

            var slots = storage.ReadSlots();

            Assert.That(slots[FirstSlot].IsOccupied, Is.True);
            Assert.That(slots[FirstSlot].IsCorrupted, Is.True);
            Assert.That(slots[FirstSlot].IsLoadable, Is.False);
            Assert.That(slots[FirstSlot].CharacterName, Is.EqualTo(CorruptedFileName));
            Assert.That(storage.TryLoad(FirstSlot, out _), Is.False);
        }

        private static RunSnapshot CreateSnapshot(string name, int slot)
        {
            var snapshot = RunSnapshot.CreateNew(name, slot);
            snapshot.CharacterId = CharacterId.BowHunter;
            snapshot.HuntNumber = HuntNumber;
            snapshot.Supplies = Supplies;
            snapshot.Relics = Relics;
            snapshot.CampfireEventIndex = CampfireEventIndex;
            snapshot.CampfireBuffId = CampfireBuffId.Feast;
            snapshot.CampfireBuffHuntsLeft = 1;
            snapshot.ShameActive = true;
            snapshot.LastBuildHuntNumber = 2;
            snapshot.CompletedHunts = 3;
            snapshot.Victories = 2;
            snapshot.Defeats = 1;
            snapshot.BossesKilled = 2;
            snapshot.EnemiesKilled = 57;
            snapshot.RelicsCollected = 12;
            snapshot.ActiveQuestIndex = 2;
            snapshot.QuestProgress = 1;
            snapshot.Buildings.Add(BuildingId.VillageGate);
            snapshot.Buildings.Add(BuildingId.HunterTent);
            snapshot.Upgrades.Add(new RunUpgradeLevel { UpgradeId = (int)Hunter.Core.UpgradeId.Damage, Level = 1 });
            snapshot.Upgrades.Add(new RunUpgradeLevel { UpgradeId = (int)Hunter.Core.UpgradeId.MaxHealth, Level = 2 });
            return snapshot;
        }

        /// <summary>
        /// Собирает сейв старой версии из текущего: убирает поле персонажа шестой версии,
        /// поле «Позора племени», поля костра, возвращает устаревший счётчик охот
        /// и отрезает поля, которых в старой версии не было.
        /// </summary>
        private static byte[] BuildLegacySave(byte[] current, int version)
        {
            // Тело шестой версии без последнего поля: «Позор племени» и всё, что было до него.
            var withoutCharacterLength = current.Length - HeaderLength - CharacterFieldLength;
            var withShame = new byte[withoutCharacterLength];
            Array.Copy(current, HeaderLength, withShame, 0, withoutCharacterLength);

            // Версия 5 знает «Позор племени», но не знает выбранного персонажа.
            if (version == FifthLegacyVersion)
            {
                return BuildFile(version, withShame);
            }

            var withCampfireLength = withoutCharacterLength - ShameFieldLength;
            var withCampfire = new byte[withCampfireLength];
            Array.Copy(withShame, 0, withCampfire, 0, withCampfireLength);

            // Версия 4 знает поля костра, но не знает «Позор племени».
            if (version == FourthLegacyVersion)
            {
                return BuildFile(version, withCampfire);
            }

            // Версии 1–3 не знают и полей костра: тело заканчивается заданием вождя.
            var payloadLength = withCampfireLength - CampfireFieldsLength;
            var body = new byte[payloadLength];
            Array.Copy(withCampfire, 0, body, 0, payloadLength);

            // Поля версий 1–3 начинаются после Реликвий устаревшим счётчиком охот.
            var withLegacyField = new byte[payloadLength + sizeof(int)];
            Array.Copy(body, 0, withLegacyField, 0, RelicsEndOffset);
            Array.Copy(
                body,
                RelicsEndOffset,
                withLegacyField,
                RelicsEndOffset + sizeof(int),
                payloadLength - RelicsEndOffset);

            // В версии 2 не было трофеев и задания, в версии 1 — ещё и номера последней постройки.
            var trimmedLength = withLegacyField.Length - (version switch
            {
                ThirdLegacyVersion => 0,
                SecondLegacyVersion => QuestFieldsLength,
                LegacyVersion => QuestFieldsLength + sizeof(int),
                _ => throw new ArgumentOutOfRangeException(nameof(version))
            });

            var payload = new byte[trimmedLength];
            Array.Copy(withLegacyField, payload, trimmedLength);
            return BuildFile(version, payload);
        }

        /// <summary>Дописывает к полезным данным заголовок с версией и контрольной суммой.</summary>
        private static byte[] BuildFile(int version, byte[] payload)
        {
            var legacy = new byte[HeaderLength + payload.Length];
            Array.Copy(Magic, 0, legacy, 0, MagicLength);
            BitConverter.GetBytes(version).CopyTo(legacy, MagicLength);
            BitConverter.GetBytes(ComputeChecksum(payload)).CopyTo(legacy, MagicLength + VersionLength);
            Array.Copy(payload, 0, legacy, HeaderLength, payload.Length);
            return legacy;
        }

        /// <summary>FNV-1a по полезным данным: тем же алгоритмом пользуется формат сейва.</summary>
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
