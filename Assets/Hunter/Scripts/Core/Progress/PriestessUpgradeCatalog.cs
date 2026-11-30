using System.Collections.Generic;
using Hunter.Core;

namespace Hunter.Core.Progress
{
    /// <summary>
    /// Описание постоянного улучшения жрицы: параметр и ключи текстов.
    /// Тексты живут в Resources/translations.json, числа — в PriestessUpgradeRules.
    /// </summary>
    public sealed class PriestessUpgradeDefinition
    {
        public PriestessUpgradeDefinition(UpgradeId id, string titleKey, string descriptionKey)
        {
            Id = id;
            TitleKey = titleKey;
            DescriptionKey = descriptionKey;
        }

        public UpgradeId Id { get; }

        /// <summary>Ключ названия параметра.</summary>
        public string TitleKey { get; }

        /// <summary>Ключ описания прибавки за уровень.</summary>
        public string DescriptionKey { get; }
    }

    /// <summary>
    /// Встроенный каталог улучшений Шатра жрицы: здоровье, скорость, скорость атаки и броня.
    /// Порядок задаёт порядок строк в карточке здания.
    /// </summary>
    public static class PriestessUpgradeCatalog
    {
        private const string MaxHealthTitleKey = "tribe.priestess.max_health.title";
        private const string MaxHealthDescriptionKey = "tribe.priestess.max_health.description";

        private const string MoveSpeedTitleKey = "tribe.priestess.move_speed.title";
        private const string MoveSpeedDescriptionKey = "tribe.priestess.move_speed.description";

        private const string AttackSpeedTitleKey = "tribe.priestess.attack_speed.title";
        private const string AttackSpeedDescriptionKey = "tribe.priestess.attack_speed.description";

        private const string ArmorTitleKey = "tribe.priestess.armor.title";
        private const string ArmorDescriptionKey = "tribe.priestess.armor.description";

        private static readonly PriestessUpgradeDefinition[] Definitions =
        {
            new PriestessUpgradeDefinition(UpgradeId.MaxHealth, MaxHealthTitleKey, MaxHealthDescriptionKey),
            new PriestessUpgradeDefinition(UpgradeId.MoveSpeed, MoveSpeedTitleKey, MoveSpeedDescriptionKey),
            new PriestessUpgradeDefinition(UpgradeId.AttackSpeed, AttackSpeedTitleKey, AttackSpeedDescriptionKey),
            new PriestessUpgradeDefinition(UpgradeId.Armor, ArmorTitleKey, ArmorDescriptionKey)
        };

        /// <summary>Все улучшения жрицы в порядке строк карточки.</summary>
        public static IReadOnlyList<PriestessUpgradeDefinition> All => Definitions;

        /// <summary>Описание улучшения; null, если параметр не относится к жрице.</summary>
        public static PriestessUpgradeDefinition Find(UpgradeId id)
        {
            for (var index = 0; index < Definitions.Length; index++)
            {
                if (Definitions[index].Id == id)
                {
                    return Definitions[index];
                }
            }

            return null;
        }
    }
}
