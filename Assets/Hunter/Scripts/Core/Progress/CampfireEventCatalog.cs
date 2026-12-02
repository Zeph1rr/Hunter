using System.Collections.Generic;
using Hunter.Core;

namespace Hunter.Core.Progress
{
    /// <summary>Временный бафф, который охотник получает за событие у костра.</summary>
    public enum CampfireBuffId
    {
        /// <summary>Баффа нет.</summary>
        None = 0,

        /// <summary>Большой пир: урон и скорость атаки на одну охоту.</summary>
        Feast = 1,

        /// <summary>Настой трав: скорость передвижения на одну охоту.</summary>
        HerbalBrew = 2
    }

    /// <summary>
    /// Один вариант ответа на событие костра. Эффекты описаны приращениями,
    /// поэтому правила могут проверить доступность до применения.
    /// </summary>
    public sealed class CampfireEventOption
    {
        public CampfireEventOption(
            string textKey,
            int suppliesDelta = 0,
            int relicsDelta = 0,
            UpgradeId? permanentUpgrade = null,
            CampfireBuffId buffId = CampfireBuffId.None)
        {
            TextKey = textKey;
            SuppliesDelta = suppliesDelta;
            RelicsDelta = relicsDelta;
            PermanentUpgrade = permanentUpgrade;
            BuffId = buffId;
        }

        /// <summary>Ключ текста варианта в translations.json.</summary>
        public string TextKey { get; }

        /// <summary>Изменение Припасов; отрицательное значение — трата.</summary>
        public int SuppliesDelta { get; }

        /// <summary>Изменение Реликвий; отрицательное значение — трата.</summary>
        public int RelicsDelta { get; }

        /// <summary>Постоянное улучшение, которое даёт вариант; null — не даёт.</summary>
        public UpgradeId? PermanentUpgrade { get; }

        /// <summary>Временный бафф, который даёт вариант.</summary>
        public CampfireBuffId BuffId { get; }
    }

    /// <summary>
    /// Событие Большого костра: название, описание и варианты ответа.
    /// Тексты хранятся в translations.json, поэтому определение содержит ключи.
    /// </summary>
    public sealed class CampfireEventDefinition
    {
        public CampfireEventDefinition(
            string titleKey,
            string descriptionKey,
            IReadOnlyList<CampfireEventOption> options)
        {
            TitleKey = titleKey;
            DescriptionKey = descriptionKey;
            Options = options;
        }

        /// <summary>Ключ названия события.</summary>
        public string TitleKey { get; }

        /// <summary>Ключ описания события.</summary>
        public string DescriptionKey { get; }

        /// <summary>Варианты ответа по порядку.</summary>
        public IReadOnlyList<CampfireEventOption> Options { get; }
    }

    /// <summary>
    /// События Большого костра: обмен ресурсами, постоянные улучшения и временные баффы.
    /// Индекс события в этом списке хранится в сохранении забега.
    /// </summary>
    public static class CampfireEventCatalog
    {
        /// <summary>Ключ варианта «отказаться», общий для нескольких событий.</summary>
        public const string DeclineKey = "tribe.campfire.decline";

        private const int CaravanSupplies = 30;
        private const int CaravanRelics = 2;
        private const int WolvesSupplies = 10;
        private const int WolvesRelics = 1;
        private const int OldHunterSupplies = 20;
        private const int HearthRelics = 2;
        private const int HearthThankRelics = 1;
        private const int FeastSupplies = 10;
        private const int BrewSupplies = 5;

        /// <summary>
        /// Число событий. Дублирует длину <see cref="All"/>, потому что Burst-системы
        /// не могут читать статический массив с managed-классами; совпадение проверяет тест.
        /// </summary>
        public const int Count = 6;

        /// <summary>Все события в порядке индексов сохранения.</summary>
        public static readonly CampfireEventDefinition[] All = new[]
        {
            new CampfireEventDefinition(
                "tribe.campfire.lost_caravan.title",
                "tribe.campfire.lost_caravan.description",
                new[]
                {
                    new CampfireEventOption(
                        "tribe.campfire.lost_caravan.trade",
                        suppliesDelta: CaravanSupplies,
                        relicsDelta: -CaravanRelics),
                    new CampfireEventOption(DeclineKey)
                }),
            new CampfireEventDefinition(
                "tribe.campfire.wolves.title",
                "tribe.campfire.wolves.description",
                new[]
                {
                    new CampfireEventOption(
                        "tribe.campfire.wolves.torches",
                        suppliesDelta: -WolvesSupplies),
                    new CampfireEventOption(
                        "tribe.campfire.wolves.amulets",
                        relicsDelta: -WolvesRelics)
                }),
            new CampfireEventDefinition(
                "tribe.campfire.old_hunter.title",
                "tribe.campfire.old_hunter.description",
                new[]
                {
                    new CampfireEventOption(
                        "tribe.campfire.old_hunter.train",
                        permanentUpgrade: UpgradeId.Armor),
                    new CampfireEventOption(
                        "tribe.campfire.old_hunter.supplies",
                        suppliesDelta: OldHunterSupplies)
                }),
            new CampfireEventDefinition(
                "tribe.campfire.hearth_spirit.title",
                "tribe.campfire.hearth_spirit.description",
                new[]
                {
                    new CampfireEventOption(
                        "tribe.campfire.hearth_spirit.gifts",
                        relicsDelta: -HearthRelics,
                        permanentUpgrade: UpgradeId.MaxHealth),
                    new CampfireEventOption(
                        "tribe.campfire.hearth_spirit.thanks",
                        relicsDelta: HearthThankRelics)
                }),
            new CampfireEventDefinition(
                "tribe.campfire.feast.title",
                "tribe.campfire.feast.description",
                new[]
                {
                    new CampfireEventOption(
                        "tribe.campfire.feast.hold",
                        suppliesDelta: -FeastSupplies,
                        buffId: CampfireBuffId.Feast),
                    new CampfireEventOption(DeclineKey)
                }),
            new CampfireEventDefinition(
                "tribe.campfire.herbal_brew.title",
                "tribe.campfire.herbal_brew.description",
                new[]
                {
                    new CampfireEventOption(
                        "tribe.campfire.herbal_brew.drink",
                        suppliesDelta: -BrewSupplies,
                        buffId: CampfireBuffId.HerbalBrew),
                    new CampfireEventOption(DeclineKey)
                })
        };
    }
}
