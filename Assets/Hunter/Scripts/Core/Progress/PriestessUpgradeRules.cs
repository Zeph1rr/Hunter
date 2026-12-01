using Hunter.Core;

namespace Hunter.Core.Progress
{
    /// <summary>
    /// Характеристики игрока, которые растут от постоянных улучшений Шатра жрицы.
    /// Отдельная структура, чтобы формулы проверялись без ECS и без сцены.
    /// </summary>
    public struct PermanentPlayerStats
    {
        public float MaxHealth;
        public float MoveSpeed;
        public float AttackCooldown;
        public float Armor;
    }

    /// <summary>
    /// Постоянные улучшения Шатра жрицы: цена уровня и прибавки к характеристикам.
    /// Улучшения покупаются Припасами, растут без предела и сохраняются между охотами.
    /// </summary>
    public static class PriestessUpgradeRules
    {
        /// <summary>Цена первого уровня параметра.</summary>
        public const int FirstUpgradeCost = 20;

        /// <summary>Насколько дороже каждый следующий уровень того же параметра.</summary>
        public const int UpgradeCostStep = 10;

        /// <summary>Прибавка к максимальному здоровью за уровень.</summary>
        public const float MaxHealthBonus = 10f;

        /// <summary>Прибавка к скорости передвижения за уровень.</summary>
        public const float MoveSpeedBonus = 0.25f;

        /// <summary>Прибавка к скорости атаки за уровень: кулдаун делится на 1.05.</summary>
        public const float AttackSpeedBonus = 0.05f;

        /// <summary>Прибавка к броне за уровень.</summary>
        public const float ArmorBonus = 0.03f;

        /// <summary>Цена следующего уровня: 20, 30, 40 и так далее.</summary>
        public static int GetCost(int currentLevel)
        {
            var level = currentLevel < 0 ? 0 : currentLevel;
            return FirstUpgradeCost + UpgradeCostStep * level;
        }

        /// <summary>Применяет один уровень улучшения к постоянным характеристикам.</summary>
        public static void Apply(UpgradeId id, ref PermanentPlayerStats stats)
        {
            switch (id)
            {
                case UpgradeId.MaxHealth:
                    stats.MaxHealth += MaxHealthBonus;
                    break;

                case UpgradeId.MoveSpeed:
                    stats.MoveSpeed += MoveSpeedBonus;
                    break;

                case UpgradeId.AttackSpeed:
                    stats.AttackCooldown /= 1f + AttackSpeedBonus;
                    if (stats.AttackCooldown < UpgradeRuleDefaults.MinAttackCooldown)
                    {
                        stats.AttackCooldown = UpgradeRuleDefaults.MinAttackCooldown;
                    }

                    break;

                case UpgradeId.Armor:
                    stats.Armor += ArmorBonus;
                    break;
            }
        }
    }
}
