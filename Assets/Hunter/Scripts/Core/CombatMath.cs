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
            return 1f + BerserkBonus(healthRatio, CombatConstants.BerserkPassiveMaxBonus);
        }

        /// <summary>
        /// Множитель скорости атаки пассивки Берсерка. Кулдаун удара делится на него,
        /// поэтому при нулевом здоровье удар наносится в 1.5 раза чаще.
        /// </summary>
        public static float BerserkAttackSpeedMultiplier(float healthRatio)
        {
            return 1f + BerserkBonus(healthRatio, CombatConstants.BerserkAttackSpeedMaxBonus);
        }

        /// <summary>Доля бонуса пассивки: 0 на пороге здоровья и максимум при нуле.</summary>
        private static float BerserkBonus(float healthRatio, float maxBonus)
        {
            var ratio = (float)Math.Clamp(healthRatio, 0f, 1f);
            if (ratio >= CombatConstants.BerserkPassiveThreshold)
            {
                return 0f;
            }

            var normalized = 1f - ratio / CombatConstants.BerserkPassiveThreshold;
            return maxBonus * normalized;
        }
    }
}
