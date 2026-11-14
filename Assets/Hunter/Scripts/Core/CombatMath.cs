using System;

namespace Hunter.Core
{
    /// <summary>
    /// Чистые формулы боя. Не зависят от Unity и ECS, поэтому пригодны для EditMode-тестов.
    /// </summary>
    public static class CombatMath
    {
        /// <summary>
        /// Применяет броню к базовому урону: положительная броня снижает урон,
        /// отрицательная — увеличивает.
        /// </summary>
        public static float ComputeDamage(float baseDamage, float armor)
        {
            var multiplier = (float)Math.Clamp(
                1f - armor,
                CombatConstants.MinDamageMultiplier,
                CombatConstants.MaxDamageMultiplier);

            return (float)Math.Max(0d, baseDamage * multiplier);
        }

        /// <summary>
        /// Множитель урона пассивки Берсерка: чем ниже здоровье, тем выше урон.
        /// </summary>
        public static float BerserkDamageMultiplier(float healthRatio)
        {
            var ratio = (float)Math.Clamp(healthRatio, 0f, 1f);
            if (ratio >= CombatConstants.BerserkPassiveThreshold)
            {
                return 1f;
            }

            var normalized = 1f - ratio / CombatConstants.BerserkPassiveThreshold;
            return 1f + CombatConstants.BerserkPassiveMaxBonus * normalized;
        }
    }
}
