using System;
using System.IO;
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

        // Хвост текущей версии: LastBuildHuntNumber, EnemiesKilled, RelicsCollected,
        // ActiveQuestIndex и QuestProgress.
        private const int CurrentTailLength = sizeof(int) * 5;
        private const int SecondVersionTailLength = sizeof(int);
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
            Assert.That(restored.SlotIndex, Is.EqualTo(FirstSlot));
            Assert.That(restored.HuntNumber, Is.EqualTo(HuntNumber));
            Assert.That(restored.Supplies, Is.EqualTo(Supplies));
            Assert.That(restored.Relics, Is.EqualTo(Relics));
            Assert.That(restored.HuntsUntilCampfireEvent, Is.EqualTo(1));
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
            var current = RunSaveFormat.Serialize(CreateSnapshot(FirstName, FirstSlot));
            var payloadLength = current.Length - HeaderLength - CurrentTailLength;
            var payload = new byte[payloadLength];
            Array.Copy(current, HeaderLength, payload, 0, payloadLength);

            var legacy = new byte[HeaderLength + payloadLength];
            Array.Copy(Magic, 0, legacy, 0, MagicLength);
            BitConverter.GetBytes(LegacyVersion).CopyTo(legacy, MagicLength);
            BitConverter.GetBytes(ComputeChecksum(payload)).CopyTo(legacy, MagicLength + VersionLength);
            Array.Copy(payload, 0, legacy, HeaderLength, payloadLength);

            Assert.That(RunSaveFormat.TryDeserialize(legacy, out var restored, out var error), Is.True, error);
            Assert.That(restored.CharacterName, Is.EqualTo(FirstName));
            Assert.That(restored.LastBuildHuntNumber, Is.Zero);
            Assert.That(restored.EnemiesKilled, Is.Zero);
            Assert.That(restored.RelicsCollected, Is.Zero);
            Assert.That(restored.ActiveQuestIndex, Is.EqualTo(TribeQuestRules.FirstQuestIndex));
            Assert.That(restored.Upgrades.Count, Is.EqualTo(2));
        }

        [Test]
        public void RunSaveFormat_ReadsVersionTwoWithoutQuestAndTrophyFields()
        {
            var current = RunSaveFormat.Serialize(CreateSnapshot(FirstName, FirstSlot));
            var payloadLength = current.Length - HeaderLength - CurrentTailLength + SecondVersionTailLength;
            var payload = new byte[payloadLength];
            Array.Copy(current, HeaderLength, payload, 0, payloadLength);

            var legacy = new byte[HeaderLength + payloadLength];
            Array.Copy(Magic, 0, legacy, 0, MagicLength);
            BitConverter.GetBytes(SecondLegacyVersion).CopyTo(legacy, MagicLength);
            BitConverter.GetBytes(ComputeChecksum(payload)).CopyTo(legacy, MagicLength + VersionLength);
            Array.Copy(payload, 0, legacy, HeaderLength, payloadLength);

            Assert.That(RunSaveFormat.TryDeserialize(legacy, out var restored, out var error), Is.True, error);
            Assert.That(restored.LastBuildHuntNumber, Is.EqualTo(2));
            Assert.That(restored.EnemiesKilled, Is.Zero);
            Assert.That(restored.RelicsCollected, Is.Zero);
            Assert.That(restored.ActiveQuestIndex, Is.EqualTo(TribeQuestRules.FirstQuestIndex));
            Assert.That(restored.QuestProgress, Is.Zero);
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
            snapshot.HuntNumber = HuntNumber;
            snapshot.Supplies = Supplies;
            snapshot.Relics = Relics;
            snapshot.HuntsUntilCampfireEvent = 1;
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
