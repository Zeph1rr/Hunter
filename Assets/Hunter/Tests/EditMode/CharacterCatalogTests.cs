using System.Collections.Generic;
using Hunter.Core;
using NUnit.Framework;

namespace Hunter.Tests.EditMode
{
    /// <summary>
    /// Проверки каталога персонажей: порядок слотов, доступность и запасные значения.
    /// </summary>
    public sealed class CharacterCatalogTests
    {
        [Test]
        public void Catalog_ShowsFourCharactersInDesignOrder()
        {
            Assert.That(CharacterCatalog.Count, Is.EqualTo(4));

            Assert.That(
                new[]
                {
                    CharacterCatalog.GetAt(0).Id,
                    CharacterCatalog.GetAt(1).Id,
                    CharacterCatalog.GetAt(2).Id,
                    CharacterCatalog.GetAt(3).Id
                },
                Is.EqualTo(new[]
                {
                    CharacterId.Berserker,
                    CharacterId.SpearHunter,
                    CharacterId.BowHunter,
                    CharacterId.ShamanHunter
                }));
        }

        [Test]
        public void Catalog_OnlyBerserkerIsAvailable()
        {
            var available = new List<CharacterId>();
            for (var index = 0; index < CharacterCatalog.Count; index++)
            {
                var definition = CharacterCatalog.GetAt(index);
                if (definition.IsAvailable)
                {
                    available.Add(definition.Id);
                }
            }

            Assert.That(available, Is.EqualTo(new[] { CharacterId.Berserker }));
        }

        [Test]
        public void Catalog_EveryCharacterHasBothLocalizationKeys()
        {
            for (var index = 0; index < CharacterCatalog.Count; index++)
            {
                var definition = CharacterCatalog.GetAt(index);

                Assert.That(definition.NameKey, Is.Not.Empty, definition.Id.ToString());
                Assert.That(definition.RoleKey, Is.Not.Empty, definition.Id.ToString());
            }
        }

        [Test]
        public void Normalize_KeepsKnownCharacterAndReplacesUnknown()
        {
            Assert.That(
                CharacterCatalog.Normalize(CharacterId.ShamanHunter),
                Is.EqualTo(CharacterId.ShamanHunter));
            Assert.That(
                CharacterCatalog.Normalize((CharacterId)999),
                Is.EqualTo(CharacterCatalog.DefaultId));
        }

        [Test]
        public void IsKnown_RecognizesOnlyCatalogCharacters()
        {
            Assert.That(CharacterCatalog.IsKnown(CharacterCatalog.DefaultId), Is.True);

            for (var index = 0; index < CharacterCatalog.Count; index++)
            {
                Assert.That(CharacterCatalog.IsKnown(CharacterCatalog.GetAt(index).Id), Is.True);
            }

            Assert.That(CharacterCatalog.IsKnown((CharacterId)(-1)), Is.False);
            Assert.That(CharacterCatalog.IsKnown((CharacterId)999), Is.False);
        }
    }
}
