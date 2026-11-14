namespace Hunter.Core
{
    /// <summary>
    /// Характеристики игрока, которые меняют временные улучшения.
    /// Отдельная структура, чтобы формулы можно было проверить без ECS.
    /// </summary>
    public struct PlayerStats
    {
        public float MaxHealth;
        public float Damage;
        public float AttackCooldown;
        public float MoveSpeed;
        public float AbilityCooldown;
        public float SplashRadius;
    }

    /// <summary>
    /// Применение временных улучшений к характеристикам игрока.
    /// </summary>
    public static class UpgradeEffects
    {
        /// <summary>
        /// Применяет улучшение к характеристикам.
        /// Возвращает величину лечения: ненулевое значение только у прибавки к здоровью.
        /// </summary>
        public static float Apply(UpgradeId id, ref PlayerStats stats)
        {
            switch (id)
            {
                case UpgradeId.Damage:
                    stats.Damage *= 1f + UpgradeRuleDefaults.DamageBonus;
                    return 0f;

                case UpgradeId.AttackSpeed:
                    stats.AttackCooldown /= 1f + UpgradeRuleDefaults.AttackSpeedBonus;
                    stats.AttackCooldown = ClampMin(stats.AttackCooldown, UpgradeRuleDefaults.MinAttackCooldown);
                    return 0f;

                case UpgradeId.MoveSpeed:
                    stats.MoveSpeed *= 1f + UpgradeRuleDefaults.MoveSpeedBonus;
                    return 0f;

                case UpgradeId.MaxHealth:
                    stats.MaxHealth += UpgradeRuleDefaults.MaxHealthBonus;
                    return UpgradeRuleDefaults.MaxHealthBonus;

                case UpgradeId.AbilityCooldown:
                    stats.AbilityCooldown *= 1f - UpgradeRuleDefaults.AbilityCooldownReduction;
                    stats.AbilityCooldown = ClampMin(stats.AbilityCooldown, UpgradeRuleDefaults.MinAbilityCooldown);
                    return 0f;

                case UpgradeId.SplashRadius:
                    stats.SplashRadius *= 1f + UpgradeRuleDefaults.SplashRadiusBonus;
                    return 0f;

                default:
                    return 0f;
            }
        }

        private static float ClampMin(float value, float min)
        {
            return value < min ? min : value;
        }
    }
}
