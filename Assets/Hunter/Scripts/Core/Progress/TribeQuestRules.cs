using System;

namespace Hunter.Core.Progress
{
    /// <summary>
    /// Правила сюжетной цепочки вождя: вычисление прогресса, завершение задания
    /// и продвижение после награды. Не зависят от ECS и Unity.
    /// </summary>
    public static class TribeQuestRules
    {
        /// <summary>Задания цепочки ещё не начаты.</summary>
        public const int FirstQuestIndex = 0;

        /// <summary>Текущее задание; null, если цепочка завершена или снимка нет.</summary>
        public static TribeQuestDefinition GetActive(RunSnapshot snapshot)
        {
            if (snapshot == null)
            {
                return null;
            }

            var index = snapshot.ActiveQuestIndex;
            return index >= 0 && index < TribeQuestCatalog.Count
                ? TribeQuestCatalog.All[index]
                : null;
        }

        /// <summary>Цепочка пройдена: все задания забраны.</summary>
        public static bool IsFinished(RunSnapshot snapshot)
        {
            return snapshot != null && snapshot.ActiveQuestIndex >= TribeQuestCatalog.Count;
        }

        /// <summary>Прогресс текущего задания: построенные здания или победы после выдачи.</summary>
        public static int GetProgress(RunSnapshot snapshot)
        {
            var definition = GetActive(snapshot);
            if (definition == null)
            {
                return 0;
            }

            switch (definition.GoalKind)
            {
                case TribeQuestGoalKind.BuildProject:
                    return Math.Clamp(CountBuiltProjects(snapshot), 0, definition.Target);

                case TribeQuestGoalKind.WinHunt:
                    return Math.Clamp(snapshot.QuestProgress, 0, definition.Target);

                default:
                    return 0;
            }
        }

        /// <summary>Текущее задание выполнено и ждёт награды.</summary>
        public static bool IsComplete(RunSnapshot snapshot)
        {
            var definition = GetActive(snapshot);
            return definition != null && GetProgress(snapshot) >= definition.Target;
        }

        /// <summary>Сколько проектных зданий уже построено.</summary>
        public static int CountBuiltProjects(RunSnapshot snapshot)
        {
            if (snapshot == null)
            {
                return 0;
            }

            var count = 0;
            var projects = TribeBuildingRules.ProjectOrder;
            for (var index = 0; index < projects.Length; index++)
            {
                if (TribeBuildingRules.IsBuilt(snapshot, projects[index]))
                {
                    count++;
                }
            }

            return count;
        }

        /// <summary>
        /// Сколько побед нужно заданию с этим индексом; 0 — задание не требует побед.
        /// </summary>
        public static int GetVictoryTarget(int activeQuestIndex)
        {
            if (activeQuestIndex < 0 || activeQuestIndex >= TribeQuestCatalog.Count)
            {
                return 0;
            }

            var definition = TribeQuestCatalog.All[activeQuestIndex];
            return definition.GoalKind == TribeQuestGoalKind.WinHunt ? definition.Target : 0;
        }

        /// <summary>
        /// Сколько побед нужно текущему заданию; 0 — задание не требует побед.
        /// </summary>
        public static int GetVictoryTarget(RunSnapshot snapshot)
        {
            return snapshot == null ? 0 : GetVictoryTarget(snapshot.ActiveQuestIndex);
        }

        /// <summary>
        /// Засчитывает победу в задании с целью по победам. Прогресс не превышает цель
        /// и не меняется, если задание не ждёт побед. Цель передаётся числом, чтобы
        /// правило оставалось Burst-совместимым и не читало каталог.
        /// </summary>
        public static void RecordVictory(int victoryTarget, ref int progress)
        {
            if (victoryTarget <= 0)
            {
                return;
            }

            var next = progress + 1;
            if (next > victoryTarget)
            {
                next = victoryTarget;
            }

            progress = next < 0 ? 0 : next;
        }
    }
}
