using Hunter.Core;
using NUnit.Framework;

namespace Hunter.Tests.EditMode
{
    /// <summary>
    /// Проверки формул временных улучшений и нижних пределов кулдаунов.
    /// </summary>
    public sealed class UpgradeEffectsTests
    {
        private const float Tolerance = 0.0001f;
        private const float BaseDamage = 100f;
        private const float BaseAttackCooldown = 0.5f;
        private const float BaseMoveSpeed = 5f;
        private const float BaseMaxHealth = 100f;
        private const float BaseAbilityCooldown = 8f;
        private const float BaseSplashRadius = 2f;

        [Test]
        public void Apply_DamageIncreasesByFifteenPercent()
        {
            var stats = CreateStats();
            var healed = UpgradeEffects.Apply(UpgradeId.Damage, ref stats);

            Assert.That(stats.Damage, Is.EqualTo(BaseDamage * 1.15f).Within(Tolerance));
            Assert.That(healed, Is.Zero);
        }

        [Test]
        public void Apply_AttackSpeedReducesCooldown()
        {
            var stats = CreateStats();
            UpgradeEffects.Apply(UpgradeId.AttackSpeed, ref stats);

            Assert.That(stats.AttackCooldown, Is.EqualTo(BaseAttackCooldown / 1.15f).Within(Tolerance));
        }

        [Test]
        public void Apply_AttackSpeedRespectsMinimumCooldown()
        {
            var stats = CreateStats();
            stats.AttackCooldown = UpgradeRuleDefaults.MinAttackCooldown * 0.5f;

            UpgradeEffects.Apply(UpgradeId.AttackSpeed, ref stats);

            Assert.That(stats.AttackCooldown, Is.EqualTo(UpgradeRuleDefaults.MinAttackCooldown).Within(Tolerance));
        }

        [Test]
        public void Apply_MoveSpeedIncreasesByTenPercent()
        {
            var stats = CreateStats();
            UpgradeEffects.Apply(UpgradeId.MoveSpeed, ref stats);

            Assert.That(stats.MoveSpeed, Is.EqualTo(BaseMoveSpeed * 1.1f).Within(Tolerance));
        }

        [Test]
        public void Apply_MaxHealthAddsAndHealsTwenty()
        {
            var stats = CreateStats();
            var healed = UpgradeEffects.Apply(UpgradeId.MaxHealth, ref stats);

            Assert.That(stats.MaxHealth, Is.EqualTo(BaseMaxHealth + UpgradeRuleDefaults.MaxHealthBonus).Within(Tolerance));
            Assert.That(healed, Is.EqualTo(UpgradeRuleDefaults.MaxHealthBonus).Within(Tolerance));
        }

        [Test]
        public void Apply_AbilityCooldownReducesByTenPercent()
        {
            var stats = CreateStats();
            UpgradeEffects.Apply(UpgradeId.AbilityCooldown, ref stats);

            Assert.That(stats.AbilityCooldown, Is.EqualTo(BaseAbilityCooldown * 0.9f).Within(Tolerance));
        }

        [Test]
        public void Apply_AbilityCooldownRespectsMinimum()
        {
            var stats = CreateStats();
            stats.AbilityCooldown = 1f;

            UpgradeEffects.Apply(UpgradeId.AbilityCooldown, ref stats);

            Assert.That(stats.AbilityCooldown, Is.EqualTo(UpgradeRuleDefaults.MinAbilityCooldown).Within(Tolerance));
        }

        [Test]
        public void Apply_SplashRadiusIncreasesByFifteenPercent()
        {
            var stats = CreateStats();
            UpgradeEffects.Apply(UpgradeId.SplashRadius, ref stats);

            Assert.That(stats.SplashRadius, Is.EqualTo(BaseSplashRadius * 1.15f).Within(Tolerance));
        }

        private static PlayerStats CreateStats()
        {
            return new PlayerStats
            {
                MaxHealth = BaseMaxHealth,
                Damage = BaseDamage,
                AttackCooldown = BaseAttackCooldown,
                MoveSpeed = BaseMoveSpeed,
                AbilityCooldown = BaseAbilityCooldown,
                SplashRadius = BaseSplashRadius
            };
        }
    }
}
