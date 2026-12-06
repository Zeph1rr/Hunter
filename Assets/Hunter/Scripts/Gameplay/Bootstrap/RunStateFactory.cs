using System;
using Hunter.Core;
using Hunter.Core.Progress;
using Hunter.Gameplay.Components;
using Unity.Entities;

namespace Hunter.Gameplay.Bootstrap
{
    /// <summary>
    /// Переносит состояние забега между снимком (файл сохранения) и ECS-сущностью.
    /// Используется меню при новой игре и загрузке, а также системой сохранения.
    /// </summary>
    public static class RunStateFactory
    {
        /// <summary>Ищет сущность прогресса забега; Entity.Null, если её ещё нет.</summary>
        public static Entity Find(EntityManager entityManager)
        {
            using var query = entityManager.CreateEntityQuery(ComponentType.ReadOnly<RunStateTag>());
            return query.IsEmptyIgnoreFilter ? Entity.Null : query.GetSingletonEntity();
        }

        /// <summary>
        /// Заменяет прогресс забега снимком. Старая сущность удаляется, чтобы буферы
        /// зданий и улучшений не смешивались с новыми данными.
        /// </summary>
        public static Entity Replace(EntityManager entityManager, RunSnapshot snapshot)
        {
            if (snapshot == null)
            {
                throw new ArgumentNullException(nameof(snapshot));
            }

            if (!CharacterNameRules.IsValid(snapshot.CharacterName))
            {
                throw new ArgumentException("Некорректное имя персонажа в снимке забега.", nameof(snapshot));
            }

            var previous = Find(entityManager);
            if (previous != Entity.Null && entityManager.Exists(previous))
            {
                entityManager.DestroyEntity(previous);
            }

            var entity = entityManager.CreateEntity(
                typeof(RunStateTag),
                typeof(RunProgress),
                typeof(RunStatistics),
                typeof(RunQuest),
                typeof(RunCampfire),
                typeof(RunBuilding),
                typeof(RunUpgradeLevelElement));

            entityManager.SetComponentData(entity, new RunProgress
            {
                CharacterName = new Unity.Collections.FixedString32Bytes(snapshot.CharacterName),
                CharacterId = CharacterCatalog.Normalize(snapshot.CharacterId),
                SlotIndex = snapshot.SlotIndex,
                HuntNumber = snapshot.HuntNumber,
                Supplies = snapshot.Supplies,
                Relics = snapshot.Relics,
                LastBuildHuntNumber = snapshot.LastBuildHuntNumber,
                ShameActive = snapshot.ShameActive,
                SaveRequested = false
            });

            entityManager.SetComponentData(entity, new RunStatistics
            {
                CompletedHunts = snapshot.CompletedHunts,
                Victories = snapshot.Victories,
                Defeats = snapshot.Defeats,
                BossesKilled = snapshot.BossesKilled,
                EnemiesKilled = snapshot.EnemiesKilled,
                RelicsCollected = snapshot.RelicsCollected
            });

            entityManager.SetComponentData(entity, new RunQuest
            {
                ActiveQuestIndex = snapshot.ActiveQuestIndex,
                Progress = snapshot.QuestProgress,
                VictoryTarget = TribeQuestRules.GetVictoryTarget(snapshot)
            });

            entityManager.SetComponentData(entity, new RunCampfire
            {
                EventIndex = snapshot.CampfireEventIndex,
                BuffId = snapshot.CampfireBuffId,
                BuffHuntsLeft = snapshot.CampfireBuffHuntsLeft
            });

            var buildings = entityManager.GetBuffer<RunBuilding>(entity);
            for (var index = 0; index < snapshot.Buildings.Count; index++)
            {
                buildings.Add(new RunBuilding { Id = snapshot.Buildings[index] });
            }

            var upgrades = entityManager.GetBuffer<RunUpgradeLevelElement>(entity);
            for (var index = 0; index < snapshot.Upgrades.Count; index++)
            {
                upgrades.Add(new RunUpgradeLevelElement
                {
                    Id = (Hunter.Core.UpgradeId)snapshot.Upgrades[index].UpgradeId,
                    Level = snapshot.Upgrades[index].Level
                });
            }

            return entity;
        }

        /// <summary>Снимок текущего прогресса; null, если сущности забега нет.</summary>
        public static RunSnapshot CreateSnapshot(EntityManager entityManager)
        {
            var entity = Find(entityManager);
            if (entity == Entity.Null || !entityManager.Exists(entity))
            {
                return null;
            }

            var run = entityManager.GetComponentData<RunProgress>(entity);
            var statistics = entityManager.GetComponentData<RunStatistics>(entity);
            var quest = entityManager.GetComponentData<RunQuest>(entity);
            var campfire = entityManager.GetComponentData<RunCampfire>(entity);

            var snapshot = new RunSnapshot
            {
                CharacterName = run.CharacterName.ToString(),
                CharacterId = CharacterCatalog.Normalize(run.CharacterId),
                SlotIndex = run.SlotIndex,
                HuntNumber = run.HuntNumber,
                Supplies = run.Supplies,
                Relics = run.Relics,
                LastBuildHuntNumber = run.LastBuildHuntNumber,
                ShameActive = run.ShameActive,
                CompletedHunts = statistics.CompletedHunts,
                Victories = statistics.Victories,
                Defeats = statistics.Defeats,
                BossesKilled = statistics.BossesKilled,
                EnemiesKilled = statistics.EnemiesKilled,
                RelicsCollected = statistics.RelicsCollected,
                ActiveQuestIndex = quest.ActiveQuestIndex,
                QuestProgress = quest.Progress,
                CampfireEventIndex = campfire.EventIndex,
                CampfireBuffId = campfire.BuffId,
                CampfireBuffHuntsLeft = campfire.BuffHuntsLeft
            };

            var buildings = entityManager.GetBuffer<RunBuilding>(entity, true);
            for (var index = 0; index < buildings.Length; index++)
            {
                snapshot.Buildings.Add(buildings[index].Id);
            }

            var upgrades = entityManager.GetBuffer<RunUpgradeLevelElement>(entity, true);
            for (var index = 0; index < upgrades.Length; index++)
            {
                snapshot.Upgrades.Add(new RunUpgradeLevel
                {
                    UpgradeId = (int)upgrades[index].Id,
                    Level = upgrades[index].Level
                });
            }

            return snapshot;
        }
    }
}
