using Hunter.Core.Progress;
using NUnit.Framework;

namespace Hunter.Tests.EditMode
{
    /// <summary>
    /// Проверки событий Большого костра: шанс выпадения, ожидание ответа,
    /// доступность вариантов по ресурсам и временные баффы.
    /// </summary>
    public sealed class CampfireEventTests
    {
        private const string CharacterName = "Грим";
        private const int SlotIndex = 0;
        private const int CaravanIndex = 0;
        private const int WolvesIndex = 1;
        private const int PendingEventIndex = 3;
        private const int CompletedHuntNumber = 2;

        [Test]
        public void Catalog_ContainsSixEventsIncludingBuffEvents()
        {
            Assert.That(CampfireEventCatalog.Count, Is.EqualTo(CampfireEventCatalog.All.Length));
            Assert.That(CampfireEventCatalog.All.Length, Is.EqualTo(6));
            Assert.That(FindBuffEvent(CampfireBuffId.Feast), Is.Not.Null);
            Assert.That(FindBuffEvent(CampfireBuffId.HerbalBrew), Is.Not.Null);
        }

        [Test]
        public void TryStartEvent_DoesNotFireAfterFirstHunt()
        {
            Assert.That(CampfireEventRules.TryStartEvent(1, 0f, 0f, out var eventIndex), Is.False);
            Assert.That(eventIndex, Is.EqualTo(CampfireEventRules.NoEventIndex));
        }

        [Test]
        public void TryStartEvent_UsesThirtyPercentChance()
        {
            Assert.That(CampfireEventRules.TryStartEvent(CompletedHuntNumber, 0.29f, 0f, out _), Is.True);
            Assert.That(CampfireEventRules.TryStartEvent(CompletedHuntNumber, 0.3f, 0f, out _), Is.False);
            Assert.That(CampfireEventRules.TryStartEvent(CompletedHuntNumber, 0.99f, 0f, out _), Is.False);
        }

        [Test]
        public void SelectEvent_ClampsRollsToCatalogBounds()
        {
            Assert.That(CampfireEventRules.SelectEvent(-1f), Is.Zero);
            Assert.That(
                CampfireEventRules.SelectEvent(1f),
                Is.EqualTo(CampfireEventCatalog.All.Length - 1));
        }

        [Test]
        public void AdvanceAfterHunt_ExpiresBuffAndKeepsPendingEvent()
        {
            var eventIndex = PendingEventIndex;
            var buffId = CampfireBuffId.Feast;
            var huntsLeft = CampfireBuffRules.DurationHunts;

            CampfireEventRules.AdvanceAfterHunt(
                CompletedHuntNumber,
                0f,
                0f,
                ref eventIndex,
                ref buffId,
                ref huntsLeft);

            Assert.That(buffId, Is.EqualTo(CampfireBuffId.None));
            Assert.That(huntsLeft, Is.Zero);
            Assert.That(eventIndex, Is.EqualTo(PendingEventIndex));
        }

        [Test]
        public void AdvanceAfterHunt_RollsEventWhenIdle()
        {
            var eventIndex = CampfireEventRules.NoEventIndex;
            var buffId = CampfireBuffId.None;
            var huntsLeft = 0;

            CampfireEventRules.AdvanceAfterHunt(
                CompletedHuntNumber,
                0.1f,
                0.5f,
                ref eventIndex,
                ref buffId,
                ref huntsLeft);

            Assert.That(CampfireEventRules.IsActive(eventIndex), Is.True);
        }

        [Test]
        public void IsOptionAvailable_ChecksResourcesOfBothKinds()
        {
            var snapshot = CreateSnapshot();
            snapshot.Supplies = 5;
            snapshot.Relics = 1;

            var caravan = CampfireEventCatalog.All[CaravanIndex];
            Assert.That(CampfireEventRules.IsOptionAvailable(snapshot, caravan.Options[0]), Is.False);
            Assert.That(CampfireEventRules.IsOptionAvailable(snapshot, caravan.Options[1]), Is.True);

            var wolves = CampfireEventCatalog.All[WolvesIndex];
            Assert.That(CampfireEventRules.IsOptionAvailable(snapshot, wolves.Options[0]), Is.False);
            Assert.That(CampfireEventRules.IsOptionAvailable(snapshot, wolves.Options[1]), Is.True);
        }

        [Test]
        public void ApplyDelta_DoesNotDropResourcesBelowZero()
        {
            Assert.That(CampfireEventRules.ApplyDelta(5, -10), Is.Zero);
            Assert.That(CampfireEventRules.ApplyDelta(5, 10), Is.EqualTo(15));
        }

        [Test]
        public void BuffEffects_ReturnExpectedMultipliers()
        {
            var feast = CampfireBuffRules.GetEffects(CampfireBuffId.Feast);
            Assert.That(feast.DamageMultiplier, Is.EqualTo(1.25f).Within(0.0001f));
            Assert.That(feast.AttackCooldownMultiplier, Is.EqualTo(0.8f).Within(0.0001f));
            Assert.That(feast.MoveSpeedMultiplier, Is.EqualTo(1f).Within(0.0001f));

            var brew = CampfireBuffRules.GetEffects(CampfireBuffId.HerbalBrew);
            Assert.That(brew.MoveSpeedMultiplier, Is.EqualTo(1.2f).Within(0.0001f));

            var none = CampfireBuffRules.GetEffects(CampfireBuffId.None);
            Assert.That(none.DamageMultiplier, Is.EqualTo(1f).Within(0.0001f));
            Assert.That(none.AttackCooldownMultiplier, Is.EqualTo(1f).Within(0.0001f));
            Assert.That(none.MoveSpeedMultiplier, Is.EqualTo(1f).Within(0.0001f));
        }

        [Test]
        public void BuffDuration_IsOneHunt()
        {
            Assert.That(CampfireBuffRules.DurationHunts, Is.EqualTo(1));
        }

        private static CampfireEventDefinition FindBuffEvent(CampfireBuffId buffId)
        {
            foreach (var definition in CampfireEventCatalog.All)
            {
                foreach (var option in definition.Options)
                {
                    if (option.BuffId == buffId)
                    {
                        return definition;
                    }
                }
            }

            return null;
        }

        private static RunSnapshot CreateSnapshot()
        {
            return RunSnapshot.CreateNew(CharacterName, SlotIndex);
        }
    }
}
