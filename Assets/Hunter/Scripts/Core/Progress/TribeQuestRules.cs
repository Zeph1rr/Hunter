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
            return index >= 0 && index < TribeQuestCatalog.All.Count
                ? TribeQuestCatalog.All[index]
                : null;
        }

        /// <summary>Цепочка пройдена: все задания забраны.</summary>
        public static bool IsFinished(RunSnapshot snapshot)
        {
            return snapshot != null && snapshot.ActiveQuestIndex >= TribeQuestCatalog.All.Count;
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

        /// <summary>Задание ждёт победы, поэтому победу нужно засчитать в прогресс.</summary>
        public static bool IsVictoryGoal(int activeQuestIndex)
        {
            if (activeQuestIndex < 0 || activeQuestIndex >= TribeQuestCatalog.All.Count)
            {
                return false;
            }

            return TribeQuestCatalog.All[activeQuestIndex].GoalKind == TribeQuestGoalKind.WinHunt;
        }

        /// <summary>
        /// Засчитывает победу в текущем задании. Прогресс не превышает цель
        /// и не меняется, если задание уже выполнено или ждёт награды.
        /// </summary>
        public static void RecordVictory(int activeQuestIndex, ref int progress)
        {
            if (!IsVictoryGoal(activeQuestIndex))
            {
                return;
            }

            var target = TribeQuestCatalog.All[activeQuestIndex].Target;
            progress = Math.Clamp(progress + 1, 0, target);
        }
    }
}
