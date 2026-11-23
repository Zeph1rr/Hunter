using System.Collections.Generic;

namespace Hunter.Core
{
    /// <summary>
    /// Встроенный каталог временных улучшений MVP.
    /// Ключи текстов карточек живут здесь, сами переводы — в Resources/translations.json,
    /// числовые эффекты — в UpgradeEffects.
    /// </summary>
    public static class UpgradeCatalog
    {
        private const string DamageTitleKey = "upgrade.damage.title";
        private const string DamageDescriptionKey = "upgrade.damage.description";

        private const string AttackSpeedTitleKey = "upgrade.attack_speed.title";
        private const string AttackSpeedDescriptionKey = "upgrade.attack_speed.description";

        private const string MoveSpeedTitleKey = "upgrade.move_speed.title";
        private const string MoveSpeedDescriptionKey = "upgrade.move_speed.description";

        private const string MaxHealthTitleKey = "upgrade.max_health.title";
        private const string MaxHealthDescriptionKey = "upgrade.max_health.description";

        private const string AbilityCooldownTitleKey = "upgrade.ability_cooldown.title";
        private const string AbilityCooldownDescriptionKey = "upgrade.ability_cooldown.description";

        private const string SplashRadiusTitleKey = "upgrade.splash_radius.title";
        private const string SplashRadiusDescriptionKey = "upgrade.splash_radius.description";

        private static readonly UpgradeDefinition[] Definitions =
        {
            new UpgradeDefinition(UpgradeId.Damage, DamageTitleKey, DamageDescriptionKey),
            new UpgradeDefinition(UpgradeId.AttackSpeed, AttackSpeedTitleKey, AttackSpeedDescriptionKey),
            new UpgradeDefinition(UpgradeId.MoveSpeed, MoveSpeedTitleKey, MoveSpeedDescriptionKey),
            new UpgradeDefinition(UpgradeId.MaxHealth, MaxHealthTitleKey, MaxHealthDescriptionKey),
            new UpgradeDefinition(UpgradeId.AbilityCooldown, AbilityCooldownTitleKey, AbilityCooldownDescriptionKey),
            new UpgradeDefinition(UpgradeId.SplashRadius, SplashRadiusTitleKey, SplashRadiusDescriptionKey)
        };

        /// <summary>Все описания улучшений в порядке UpgradeId.</summary>
        public static IReadOnlyList<UpgradeDefinition> All => Definitions;

        /// <summary>Возвращает описание улучшения. Для неизвестного id — первое описание.</summary>
        public static UpgradeDefinition Get(UpgradeId id)
        {
            for (var index = 0; index < Definitions.Length; index++)
            {
                if (Definitions[index].Id == id)
                {
                    return Definitions[index];
                }
            }

            return Definitions[0];
        }
    }
}
