using Hunter.Core.Progress;
using NUnit.Framework;

namespace Hunter.Tests.EditMode
{
    /// <summary>
    /// Проверки сюжетной цепочки вождя: порядок заданий, прогресс по зданиям
    /// и победам, завершение и продвижение по цепочке.
    /// </summary>
    public sealed class TribeQuestTests
    {
        private const string CharacterName = "Грим";
        private const int SlotIndex = 0;

        [Test]
        public void Catalog_ContainsFiveQuestsInExpectedOrder()
        {
            var quests = TribeQuestCatalog.All;

            Assert.That(TribeQuestCatalog.Count, Is.EqualTo(quests.Length));
            Assert.That(quests.Length, Is.EqualTo(5));
            Assert.That(quests[0].GoalKind, Is.EqualTo(TribeQuestGoalKind.BuildProject));
            Assert.That(quests[0].Target, Is.EqualTo(1));
            Assert.That(quests[0].RewardSupplies, Is.EqualTo(30));

            Assert.That(quests[1].GoalKind, Is.EqualTo(TribeQuestGoalKind.WinHunt));
            Assert.That(quests[1].Target, Is.EqualTo(1));
            Assert.That(quests[1].RewardRelics, Is.EqualTo(4));

            Assert.That(quests[2].GoalKind, Is.EqualTo(TribeQuestGoalKind.BuildProject));
            Assert.That(quests[2].Target, Is.EqualTo(2));
            Assert.That(quests[2].RewardSupplies, Is.EqualTo(40));

            Assert.That(quests[3].GoalKind, Is.EqualTo(TribeQuestGoalKind.WinHunt));
            Assert.That(quests[3].RewardRelics, Is.EqualTo(6));

            Assert.That(quests[4].GoalKind, Is.EqualTo(TribeQuestGoalKind.BuildProject));
            Assert.That(quests[4].Target, Is.EqualTo(3));
            Assert.That(quests[4].RewardSupplies, Is.EqualTo(80));
        }

        [Test]
        public void GetProgress_BuildQuestCountsOnlyProjectBuildings()
        {
            var snapshot = CreateSnapshot();
            snapshot.ActiveQuestIndex = 2;
            snapshot.Buildings.Add(BuildingId.VillageGate);
            snapshot.Buildings.Add(BuildingId.HunterTent);
            snapshot.Buildings.Add(BuildingId.PriestessTent);

            Assert.That(TribeQuestRules.CountBuiltProjects(snapshot), Is.EqualTo(1));
            Assert.That(TribeQuestRules.GetProgress(snapshot), Is.EqualTo(1));
            Assert.That(TribeQuestRules.IsComplete(snapshot), Is.False);

            snapshot.Buildings.Add(BuildingId.ShamanTent);

            Assert.That(TribeQuestRules.CountBuiltProjects(snapshot), Is.EqualTo(2));
            Assert.That(TribeQuestRules.IsComplete(snapshot), Is.True);

            snapshot.Buildings.Add(BuildingId.Kennels);
            Assert.That(TribeQuestRules.CountBuiltProjects(snapshot), Is.EqualTo(3));
            Assert.That(TribeQuestRules.GetProgress(snapshot), Is.EqualTo(2));
        }

        [Test]
        public void GetProgress_VictoryQuestUsesStoredProgressAndClamps()
        {
            var snapshot = CreateSnapshot();
            snapshot.ActiveQuestIndex = 1;

            Assert.That(TribeQuestRules.GetProgress(snapshot), Is.Zero);
            Assert.That(TribeQuestRules.IsComplete(snapshot), Is.False);

            snapshot.QuestProgress = 1;
            Assert.That(TribeQuestRules.IsComplete(snapshot), Is.True);

            snapshot.QuestProgress = 5;
            Assert.That(TribeQuestRules.GetProgress(snapshot), Is.EqualTo(1));
        }

        [Test]
        public void GetVictoryTarget_ReturnsZeroForBuildQuestAndTargetForVictoryQuest()
        {
            var snapshot = CreateSnapshot();

            Assert.That(TribeQuestRules.GetVictoryTarget(snapshot), Is.Zero);

            snapshot.ActiveQuestIndex = 1;
            Assert.That(TribeQuestRules.GetVictoryTarget(snapshot), Is.EqualTo(1));
        }

        [Test]
        public void RecordVictory_AdvancesVictoryQuestAndStopsAtTarget()
        {
            var progress = 0;
            TribeQuestRules.RecordVictory(1, ref progress);
            Assert.That(progress, Is.EqualTo(1));

            TribeQuestRules.RecordVictory(1, ref progress);
            Assert.That(progress, Is.EqualTo(1));
        }

        [Test]
        public void RecordVictory_IgnoresBuildQuest()
        {
            var progress = 0;
            TribeQuestRules.RecordVictory(0, ref progress);
            Assert.That(progress, Is.Zero);
        }

        [Test]
        public void IsFinished_WhenActiveIndexReachesCatalogCount()
        {
            var snapshot = CreateSnapshot();
            snapshot.ActiveQuestIndex = TribeQuestCatalog.All.Length;

            Assert.That(TribeQuestRules.IsFinished(snapshot), Is.True);
            Assert.That(TribeQuestRules.GetActive(snapshot), Is.Null);
            Assert.That(TribeQuestRules.IsComplete(snapshot), Is.False);
        }

        [Test]
        public void GetActive_ReturnsFirstQuestForNewRun()
        {
            var snapshot = CreateSnapshot();

            Assert.That(snapshot.ActiveQuestIndex, Is.EqualTo(TribeQuestRules.FirstQuestIndex));
            Assert.That(TribeQuestRules.GetActive(snapshot), Is.SameAs(TribeQuestCatalog.All[0]));
        }

        private static RunSnapshot CreateSnapshot()
        {
            return RunSnapshot.CreateNew(CharacterName, SlotIndex);
        }
    }
}
