using Hunter.Core;
using Hunter.Core.Progress;
using NUnit.Framework;

namespace Hunter.Tests.EditMode
{
    /// <summary>
    /// Проверки прогрессии хаба: открытие Шатра вождя, доступность проектов,
    /// лимит «один проект за охоту» и постоянные улучшения жрицы.
    /// </summary>
    public sealed class TribeProgressionTests
    {
        private const float Tolerance = 0.0001f;
        private const float BaseMaxHealth = 120f;
        private const float BaseMoveSpeed = 5f;
        private const float BaseAttackCooldown = 0.55f;
        private const float BaseArmor = -0.1f;
        private const int SecondHunt = 2;
        private const int ThirdHunt = 3;

        [Test]
        public void ChiefTent_UnlocksAfterTwoCompletedHunts()
        {
            var snapshot = RunSnapshot.CreateNew("Грим", 0);
            snapshot.CompletedHunts = TribeBuildingRules.ChiefTentCompletedHunts - 1;
            Assert.That(TribeBuildingRules.IsChiefTentUnlocked(snapshot), Is.False);

            snapshot.CompletedHunts = TribeBuildingRules.ChiefTentCompletedHunts;
            Assert.That(TribeBuildingRules.IsChiefTentUnlocked(snapshot), Is.True);
        }

        [Test]
        public void Projects_UnlockByVictoriesInOrder()
        {
            var snapshot = RunSnapshot.CreateNew("Грим", 0);

            Assert.That(TribeBuildingRules.IsProjectAvailable(snapshot, BuildingId.PriestessTent), Is.False);

            snapshot.Victories = TribeBuildingRules.PriestessRequiredVictories;
            Assert.That(TribeBuildingRules.IsProjectAvailable(snapshot, BuildingId.PriestessTent), Is.True);
            Assert.That(TribeBuildingRules.IsProjectAvailable(snapshot, BuildingId.ShamanTent), Is.False);

            snapshot.Victories = TribeBuildingRules.ShamanRequiredVictories;
            Assert.That(TribeBuildingRules.IsProjectAvailable(snapshot, BuildingId.ShamanTent), Is.True);
            Assert.That(TribeBuildingRules.IsProjectAvailable(snapshot, BuildingId.Kennels), Is.False);

            snapshot.Victories = TribeBuildingRules.KennelsRequiredVictories;
            Assert.That(TribeBuildingRules.IsProjectAvailable(snapshot, BuildingId.Kennels), Is.True);
        }

        [Test]
        public void BuiltProject_IsNotOfferedAgain()
        {
            var snapshot = RunSnapshot.CreateNew("Грим", 0);
            snapshot.Victories = TribeBuildingRules.PriestessRequiredVictories;
            snapshot.Buildings.Add(BuildingId.PriestessTent);

            Assert.That(TribeBuildingRules.IsProjectAvailable(snapshot, BuildingId.PriestessTent), Is.False);
            Assert.That(TribeBuildingRules.IsBuilt(snapshot, BuildingId.PriestessTent), Is.True);
        }

        [Test]
        public void BuildLimit_AllowsOneProjectPerHunt()
        {
            var snapshot = RunSnapshot.CreateNew("Грим", 0);
            snapshot.HuntNumber = ThirdHunt;
            Assert.That(TribeBuildingRules.CanBuildThisHunt(snapshot), Is.True);

            snapshot.LastBuildHuntNumber = ThirdHunt;
            Assert.That(TribeBuildingRules.CanBuildThisHunt(snapshot), Is.False);

            snapshot.HuntNumber = ThirdHunt + 1;
            Assert.That(TribeBuildingRules.CanBuildThisHunt(snapshot), Is.True);
        }

        [Test]
        public void ProjectCosts_MatchBuildingDocument()
        {
            Assert.That(TribeBuildingRules.TryGetCost(BuildingId.PriestessTent, out var supplies, out var relics), Is.True);
            Assert.That(supplies, Is.EqualTo(90));
            Assert.That(relics, Is.EqualTo(4));

            Assert.That(TribeBuildingRules.TryGetCost(BuildingId.ShamanTent, out supplies, out relics), Is.True);
            Assert.That(supplies, Is.EqualTo(120));
            Assert.That(relics, Is.EqualTo(5));

            Assert.That(TribeBuildingRules.TryGetCost(BuildingId.Kennels, out supplies, out relics), Is.True);
            Assert.That(supplies, Is.EqualTo(150));
            Assert.That(relics, Is.EqualTo(6));

            Assert.That(TribeBuildingRules.TryGetCost(BuildingId.VillageGate, out _, out _), Is.False);
        }

        [Test]
        public void PriestessCost_GrowsByTenPerLevel()
        {
            Assert.That(PriestessUpgradeRules.GetCost(0), Is.EqualTo(20));
            Assert.That(PriestessUpgradeRules.GetCost(1), Is.EqualTo(30));
            Assert.That(PriestessUpgradeRules.GetCost(2), Is.EqualTo(40));
            Assert.That(PriestessUpgradeRules.GetCost(-1), Is.EqualTo(20));
        }

        [Test]
        public void PriestessUpgrades_ApplyDocumentedBonuses()
        {
            var stats = CreateStats();

            PriestessUpgradeRules.Apply(UpgradeId.MaxHealth, ref stats);
            Assert.That(stats.MaxHealth, Is.EqualTo(BaseMaxHealth + PriestessUpgradeRules.MaxHealthBonus).Within(Tolerance));

            PriestessUpgradeRules.Apply(UpgradeId.MoveSpeed, ref stats);
            Assert.That(stats.MoveSpeed, Is.EqualTo(BaseMoveSpeed + PriestessUpgradeRules.MoveSpeedBonus).Within(Tolerance));

            PriestessUpgradeRules.Apply(UpgradeId.AttackSpeed, ref stats);
            Assert.That(
                stats.AttackCooldown,
                Is.EqualTo(BaseAttackCooldown / (1f + PriestessUpgradeRules.AttackSpeedBonus)).Within(Tolerance));

            PriestessUpgradeRules.Apply(UpgradeId.Armor, ref stats);
            Assert.That(stats.Armor, Is.EqualTo(BaseArmor + PriestessUpgradeRules.ArmorBonus).Within(Tolerance));
        }

        [Test]
        public void PriestessAttackSpeed_DoesNotDropBelowMinimum()
        {
            var stats = CreateStats();
            stats.AttackCooldown = UpgradeRuleDefaults.MinAttackCooldown;

            PriestessUpgradeRules.Apply(UpgradeId.AttackSpeed, ref stats);

            Assert.That(stats.AttackCooldown, Is.EqualTo(UpgradeRuleDefaults.MinAttackCooldown).Within(Tolerance));
        }

        [Test]
        public void PriestessCatalog_ListsFourUniqueParameters()
        {
            Assert.That(PriestessUpgradeCatalog.All.Count, Is.EqualTo(4));

            for (var first = 0; first < PriestessUpgradeCatalog.All.Count; first++)
            {
                for (var second = first + 1; second < PriestessUpgradeCatalog.All.Count; second++)
                {
                    Assert.That(
                        PriestessUpgradeCatalog.All[first].Id,
                        Is.Not.EqualTo(PriestessUpgradeCatalog.All[second].Id));
                }
            }

            Assert.That(PriestessUpgradeCatalog.Find(UpgradeId.Armor), Is.Not.Null);
            Assert.That(PriestessUpgradeCatalog.Find(UpgradeId.Damage), Is.Null);
        }

        [Test]
        public void SnapshotClone_KeepsLastBuildHuntNumber()
        {
            var snapshot = RunSnapshot.CreateNew("Грим", 0);
            snapshot.HuntNumber = ThirdHunt;
            snapshot.LastBuildHuntNumber = SecondHunt;

            var clone = snapshot.CloneForSave();

            Assert.That(clone.LastBuildHuntNumber, Is.EqualTo(SecondHunt));
            Assert.That(clone.HuntNumber, Is.EqualTo(ThirdHunt));
        }

        private static PermanentPlayerStats CreateStats()
        {
            return new PermanentPlayerStats
            {
                MaxHealth = BaseMaxHealth,
                MoveSpeed = BaseMoveSpeed,
                AttackCooldown = BaseAttackCooldown,
                Armor = BaseArmor
            };
        }
    }
}
