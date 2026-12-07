using Hunter.Core;
using NUnit.Framework;

namespace Hunter.Tests.EditMode
{
    /// <summary>
    /// Проверки формул урона и пассивки Берсерка.
    /// </summary>
    public sealed class CombatMathTests
    {
        private const float Tolerance = 0.0001f;

        [TestCase(10f, 0f, 10f)]
        [TestCase(10f, 0.1f, 9f)]
        [TestCase(10f, -0.1f, 11f)]
        public void ComputeDamage_AppliesArmor(float baseDamage, float armor, float expected)
        {
            Assert.That(CombatMath.ComputeDamage(baseDamage, armor), Is.EqualTo(expected).Within(Tolerance));
        }

        [Test]
        public void ComputeDamage_ClampsPositiveArmor()
        {
            var damage = CombatMath.ComputeDamage(10f, 0.99f);
            Assert.That(damage, Is.EqualTo(10f * CombatConstants.MinDamageMultiplier).Within(Tolerance));
        }

        [Test]
        public void ComputeDamage_ClampsNegativeArmor()
        {
            var damage = CombatMath.ComputeDamage(10f, -5f);
            Assert.That(damage, Is.EqualTo(10f * CombatConstants.MaxDamageMultiplier).Within(Tolerance));
        }

        [Test]
        public void ComputeDamage_NeverNegative()
        {
            Assert.That(CombatMath.ComputeDamage(-10f, 0.5f), Is.EqualTo(0f).Within(Tolerance));
        }

        [Test]
        public void BerserkDamageMultiplier_NoBonusAtFullHealth()
        {
            Assert.That(CombatMath.BerserkDamageMultiplier(1f), Is.EqualTo(1f).Within(Tolerance));
            Assert.That(
                CombatMath.BerserkDamageMultiplier(CombatConstants.BerserkPassiveThreshold),
                Is.EqualTo(1f).Within(Tolerance));
        }

        [Test]
        public void BerserkDamageMultiplier_MaxBonusAtZeroHealth()
        {
            var expected = 1f + CombatConstants.BerserkPassiveMaxBonus;
            Assert.That(CombatMath.BerserkDamageMultiplier(0f), Is.EqualTo(expected).Within(Tolerance));
        }

        [Test]
        public void BerserkDamageMultiplier_ScalesLinearly()
        {
            var halfThreshold = CombatConstants.BerserkPassiveThreshold * 0.5f;
            var expected = 1f + CombatConstants.BerserkPassiveMaxBonus * 0.5f;
            Assert.That(CombatMath.BerserkDamageMultiplier(halfThreshold), Is.EqualTo(expected).Within(Tolerance));
        }

        [Test]
        public void BerserkDamageMultiplier_ClampsRatio()
        {
            Assert.That(CombatMath.BerserkDamageMultiplier(2f), Is.EqualTo(1f).Within(Tolerance));
            Assert.That(
                CombatMath.BerserkDamageMultiplier(-1f),
                Is.EqualTo(1f + CombatConstants.BerserkPassiveMaxBonus).Within(Tolerance));
        }

        [Test]
        public void BerserkAttackSpeedMultiplier_NoBonusAtFullHealth()
        {
            Assert.That(CombatMath.BerserkAttackSpeedMultiplier(1f), Is.EqualTo(1f).Within(Tolerance));
            Assert.That(
                CombatMath.BerserkAttackSpeedMultiplier(CombatConstants.BerserkPassiveThreshold),
                Is.EqualTo(1f).Within(Tolerance));
        }

        [Test]
        public void BerserkAttackSpeedMultiplier_MaxBonusAtZeroHealth()
        {
            var expected = 1f + CombatConstants.BerserkAttackSpeedMaxBonus;
            Assert.That(CombatMath.BerserkAttackSpeedMultiplier(0f), Is.EqualTo(expected).Within(Tolerance));
        }

        [Test]
        public void BerserkAttackSpeedMultiplier_ScalesLinearly()
        {
            var halfThreshold = CombatConstants.BerserkPassiveThreshold * 0.5f;
            var expected = 1f + CombatConstants.BerserkAttackSpeedMaxBonus * 0.5f;
            Assert.That(
                CombatMath.BerserkAttackSpeedMultiplier(halfThreshold),
                Is.EqualTo(expected).Within(Tolerance));
        }

        [Test]
        public void BerserkAttackSpeedMultiplier_ClampsRatio()
        {
            Assert.That(CombatMath.BerserkAttackSpeedMultiplier(2f), Is.EqualTo(1f).Within(Tolerance));
            Assert.That(
                CombatMath.BerserkAttackSpeedMultiplier(-1f),
                Is.EqualTo(1f + CombatConstants.BerserkAttackSpeedMaxBonus).Within(Tolerance));
        }
    }
}
