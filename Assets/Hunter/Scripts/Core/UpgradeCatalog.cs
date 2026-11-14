using System.Collections.Generic;

namespace Hunter.Core
{
    /// <summary>
    /// Встроенный каталог временных улучшений MVP.
    /// Тексты карточек живут здесь, числовые эффекты — в UpgradeEffects.
    /// </summary>
    public static class UpgradeCatalog
    {
        private const string DamageTitle = "Ярость";
        private const string DamageDescription = "Урон обычной атаки +15%";

        private const string AttackSpeedTitle = "Быстрые удары";
        private const string AttackSpeedDescription = "Скорость атаки +15%";

        private const string MoveSpeedTitle = "Лёгкий шаг";
        private const string MoveSpeedDescription = "Скорость передвижения +10%";

        private const string MaxHealthTitle = "Крепкая шкура";
        private const string MaxHealthDescription = "+20 к максимальному здоровью и лечение на 20";

        private const string AbilityCooldownTitle = "Второе дыхание";
        private const string AbilityCooldownDescription = "Кулдаун способности −10%";

        private const string SplashRadiusTitle = "Широкий замах";
        private const string SplashRadiusDescription = "Радиус Splash +15%";

        private static readonly UpgradeDefinition[] Definitions =
        {
            new UpgradeDefinition(UpgradeId.Damage, DamageTitle, DamageDescription),
            new UpgradeDefinition(UpgradeId.AttackSpeed, AttackSpeedTitle, AttackSpeedDescription),
            new UpgradeDefinition(UpgradeId.MoveSpeed, MoveSpeedTitle, MoveSpeedDescription),
            new UpgradeDefinition(UpgradeId.MaxHealth, MaxHealthTitle, MaxHealthDescription),
            new UpgradeDefinition(UpgradeId.AbilityCooldown, AbilityCooldownTitle, AbilityCooldownDescription),
            new UpgradeDefinition(UpgradeId.SplashRadius, SplashRadiusTitle, SplashRadiusDescription)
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
