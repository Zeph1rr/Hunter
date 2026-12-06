using System.Collections.Generic;
using System.IO;
using System.Text.RegularExpressions;
using Hunter.Core;
using Hunter.Core.Localization;
using Hunter.Core.Progress;
using Hunter.Presentation.Tribe;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace Hunter.Tests.EditMode
{
    /// <summary>
    /// Проверки файла переводов: состав языков, одинаковый набор значений,
    /// откат на английский и наличие всех ключей, на которые ссылаются код и префабы.
    /// </summary>
    public sealed class LocalizationTests
    {
        private const string TranslationsPath = "Assets/Hunter/Resources/translations.json";
        private const string PrefabsRoot = "Assets/Hunter/Prefabs";
        private const string PrefabSearchPattern = "*.prefab";
        private const string KeyPattern = @"_key:\s*(\S*)";
        private const string RussianCode = "ru";
        private const string EnglishCode = "en";
        private const string SampleFallbackValue = "Fallback text";
        private const string SampleMissingKey = "test.missing";

        /// <summary>Ключи карточки здания и подписи охотника, которые берёт только код Племени.</summary>
        private static readonly string[] TribeCodeKeys =
        {
            "tribe.name",
            "tribe.hunt",
            "tribe.card.next_hunt",
            "tribe.card.ready_resources",
            "tribe.card.hunter_tent_status",
            "tribe.card.campfire_idle",
            "tribe.card.campfire_buff",
            "tribe.card.save_failed",
            "tribe.card.save_exit",
            "tribe.card.quest_status",
            "tribe.card.quest_claim",
            "tribe.card.quests_done",
            "tribe.card.reward_supplies",
            "tribe.card.reward_relics",
            "tribe.hunter_tent.hunts",
            "tribe.hunter_tent.results",
            "tribe.hunter_tent.kills",
            "tribe.hunter_tent.relics"
        };

        /// <summary>Простой файл из двух языков: русское значение пустое, английское заполнено.</summary>
        private const string FallbackSampleJson =
            "{\"languages\":[{\"code\":\"ru\",\"nativeName\":\"Русский\"}," +
            "{\"code\":\"en\",\"nativeName\":\"English\"}]," +
            "\"entries\":[{\"key\":\"test.fallback\",\"values\":[\"\",\"" + SampleFallbackValue + "\"]}]}";

        [Test]
        public void TranslationsFile_HasBothLanguages()
        {
            var file = ReadTranslationFile();

            Assert.That(file.languages, Is.Not.Null);
            Assert.That(file.languages.Length, Is.EqualTo(2));

            var codes = new List<string>();
            foreach (var language in file.languages)
            {
                codes.Add(language.code);
            }

            Assert.That(codes, Does.Contain(RussianCode));
            Assert.That(codes, Does.Contain(EnglishCode));
        }

        [Test]
        public void TranslationsFile_EveryEntryHasValueForEveryLanguage()
        {
            var file = ReadTranslationFile();

            foreach (var entry in file.entries)
            {
                Assert.That(entry.values, Is.Not.Null, entry.key);
                Assert.That(entry.values.Length, Is.EqualTo(file.languages.Length), entry.key);

                foreach (var value in entry.values)
                {
                    Assert.That(value, Is.Not.Empty, entry.key);
                }
            }
        }

        [Test]
        public void TranslationsFile_KeysAreUnique()
        {
            var file = ReadTranslationFile();
            var keys = new HashSet<string>();

            foreach (var entry in file.entries)
            {
                Assert.That(keys.Add(entry.key), Is.True, $"повтор ключа {entry.key}");
            }
        }

        [Test]
        public void Table_Get_FallsBackToFallbackLanguage()
        {
            var table = LocalizationTable.FromJson(FallbackSampleJson);

            Assert.That(table, Is.Not.Null);
            var value = table.Get("test.fallback", table.IndexOf(RussianCode), table.IndexOf(EnglishCode));

            Assert.That(value, Is.EqualTo(SampleFallbackValue));
        }

        [Test]
        public void Table_Get_ReturnsKeyForUnknownEntry()
        {
            var table = LocalizationTable.FromJson(FallbackSampleJson);

            // Пропуск перевода виден на экране и пишется в консоль — этого и ждём.
            LogAssert.Expect(LogType.Error, new Regex(SampleMissingKey));
            Assert.That(table.Get(SampleMissingKey, 0, 1), Is.EqualTo(SampleMissingKey));
        }

        [Test]
        public void ResolveLanguageCode_UsesSystemLanguageWhenSupported()
        {
            var supported = new[] { RussianCode, EnglishCode };

            Assert.That(
                LocalizationService.ResolveLanguageCode(
                    SystemLanguage.Russian,
                    supported,
                    EnglishCode),
                Is.EqualTo(RussianCode));
        }

        [Test]
        public void ResolveLanguageCode_FallsBackWhenSystemLanguageIsMissing()
        {
            var supported = new[] { RussianCode, EnglishCode };

            Assert.That(
                LocalizationService.ResolveLanguageCode(
                    SystemLanguage.German,
                    supported,
                    EnglishCode),
                Is.EqualTo(EnglishCode));
        }

        [Test]
        public void UpgradeCatalog_KeysExistInTranslations()
        {
            var table = ReadTranslationTable();

            foreach (var definition in UpgradeCatalog.All)
            {
                Assert.That(table.Contains(definition.TitleKey), Is.True, definition.TitleKey);
                Assert.That(table.Contains(definition.DescriptionKey), Is.True, definition.DescriptionKey);
            }
        }

        [Test]
        public void TribeBuildingCatalog_KeysExistInTranslations()
        {
            var table = ReadTranslationTable();

            foreach (var buildingId in TribeBuildingCatalog.StartingBuildings)
            {
                AssertBuildingKeys(table, buildingId);
            }

            foreach (var buildingId in TribeBuildingCatalog.ProjectBuildings)
            {
                AssertBuildingKeys(table, buildingId);
            }
        }

        [Test]
        public void PriestessUpgradeCatalog_KeysExistInTranslations()
        {
            var table = ReadTranslationTable();

            foreach (var definition in PriestessUpgradeCatalog.All)
            {
                Assert.That(table.Contains(definition.TitleKey), Is.True, definition.TitleKey);
                Assert.That(table.Contains(definition.DescriptionKey), Is.True, definition.DescriptionKey);
            }
        }

        [Test]
        public void TribeQuestCatalog_KeysExistInTranslations()
        {
            var table = ReadTranslationTable();

            foreach (var definition in TribeQuestCatalog.All)
            {
                Assert.That(table.Contains(definition.TitleKey), Is.True, definition.TitleKey);
                Assert.That(table.Contains(definition.DescriptionKey), Is.True, definition.DescriptionKey);
            }
        }

        [Test]
        public void CampfireEventCatalog_KeysExistInTranslations()
        {
            var table = ReadTranslationTable();

            foreach (var definition in CampfireEventCatalog.All)
            {
                Assert.That(table.Contains(definition.TitleKey), Is.True, definition.TitleKey);
                Assert.That(table.Contains(definition.DescriptionKey), Is.True, definition.DescriptionKey);

                foreach (var option in definition.Options)
                {
                    Assert.That(table.Contains(option.TextKey), Is.True, option.TextKey);
                }
            }

            Assert.That(table.Contains(CampfireEventCatalog.DeclineKey), Is.True);
            Assert.That(table.Contains(CampfireBuffRules.GetTitleKey(CampfireBuffId.Feast)), Is.True);
            Assert.That(table.Contains(CampfireBuffRules.GetTitleKey(CampfireBuffId.HerbalBrew)), Is.True);
        }

        private static void AssertBuildingKeys(LocalizationTable table, BuildingId buildingId)
        {
            var titleKey = TribeBuildingCatalog.GetTitleKey(buildingId);
            var descriptionKey = TribeBuildingCatalog.GetDescriptionKey(buildingId);

            Assert.That(titleKey, Is.Not.Empty, buildingId.ToString());
            Assert.That(descriptionKey, Is.Not.Empty, buildingId.ToString());
            Assert.That(table.Contains(titleKey), Is.True, titleKey);
            Assert.That(table.Contains(descriptionKey), Is.True, descriptionKey);
        }

        [Test]
        public void CharacterCatalog_KeysExistInTranslations()
        {
            var table = ReadTranslationTable();

            for (var index = 0; index < CharacterCatalog.Count; index++)
            {
                var definition = CharacterCatalog.GetAt(index);
                Assert.That(table.Contains(definition.NameKey), Is.True, definition.NameKey);
                Assert.That(table.Contains(definition.RoleKey), Is.True, definition.RoleKey);
            }
        }

        [Test]
        public void TribeCard_KeysExistInTranslations()
        {
            var table = ReadTranslationTable();

            foreach (var key in TribeCodeKeys)
            {
                Assert.That(table.Contains(key), Is.True, key);
            }
        }

        [Test]
        public void Prefabs_ReferenceExistingTranslationKeys()
        {
            var table = ReadTranslationTable();
            var prefabs = Directory.GetFiles(PrefabsRoot, PrefabSearchPattern, SearchOption.AllDirectories);

            Assert.That(prefabs.Length, Is.GreaterThan(0));

            var checkedKeys = 0;
            foreach (var prefab in prefabs)
            {
                var matches = Regex.Matches(File.ReadAllText(prefab), KeyPattern);

                foreach (Match match in matches)
                {
                    var key = match.Groups[1].Value;
                    if (string.IsNullOrEmpty(key))
                    {
                        continue;
                    }

                    checkedKeys++;
                    Assert.That(table.Contains(key), Is.True, $"{prefab}: нет перевода для ключа {key}");
                }
            }

            Assert.That(checkedKeys, Is.GreaterThan(0), "в префабах нет ни одного LocalizedText с ключом");
        }

        private static TranslationFile ReadTranslationFile()
        {
            var json = File.ReadAllText(TranslationsPath);
            var file = JsonUtility.FromJson<TranslationFile>(json);
            Assert.That(file, Is.Not.Null);
            return file;
        }

        private static LocalizationTable ReadTranslationTable()
        {
            var table = LocalizationTable.FromJson(File.ReadAllText(TranslationsPath));
            Assert.That(table, Is.Not.Null);
            return table;
        }
    }
}
