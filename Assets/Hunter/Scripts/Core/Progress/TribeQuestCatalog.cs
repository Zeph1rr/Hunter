namespace Hunter.Core.Progress
{
    /// <summary>Как игрок закрывает задание вождя.</summary>
    public enum TribeQuestGoalKind
    {
        /// <summary>Построить указанное число проектных зданий.</summary>
        BuildProject = 0,

        /// <summary>Победить в указанном числе охот после получения задания.</summary>
        WinHunt = 1
    }

    /// <summary>
    /// Одно задание сюжетной цепочки Шатра вождя. Тексты хранятся в translations.json,
    /// поэтому определение содержит ключи, а не готовые строки.
    /// </summary>
    public sealed class TribeQuestDefinition
    {
        public TribeQuestDefinition(
            TribeQuestGoalKind goalKind,
            int target,
            int rewardSupplies,
            int rewardRelics,
            string titleKey,
            string descriptionKey)
        {
            GoalKind = goalKind;
            Target = target;
            RewardSupplies = rewardSupplies;
            RewardRelics = rewardRelics;
            TitleKey = titleKey;
            DescriptionKey = descriptionKey;
        }

        /// <summary>Тип цели задания.</summary>
        public TribeQuestGoalKind GoalKind { get; }

        /// <summary>Сколько шагов нужно выполнить.</summary>
        public int Target { get; }

        /// <summary>Награда в Припасах.</summary>
        public int RewardSupplies { get; }

        /// <summary>Награда в Реликвиях.</summary>
        public int RewardRelics { get; }

        /// <summary>Ключ названия задания.</summary>
        public string TitleKey { get; }

        /// <summary>Ключ описания задания.</summary>
        public string DescriptionKey { get; }
    }

    /// <summary>
    /// Сюжетная цепочка вождя: задания идут по порядку, награду игрок забирает
    /// в карточке Шатра вождя. Цели по числу зданий и побед не зависят от порядка построек.
    /// </summary>
    public static class TribeQuestCatalog
    {
        private const int FirstTentSupplies = 30;
        private const int HunterTrialRelics = 4;
        private const int SecondTentSupplies = 40;
        private const int WinterTrialRelics = 6;
        private const int FullTribeSupplies = 80;

        private const int FirstProjectGoal = 1;
        private const int SecondProjectGoal = 2;
        private const int AllProjectsGoal = 3;
        private const int SingleVictoryGoal = 1;

        /// <summary>
        /// Число заданий. Дублирует длину <see cref="All"/>, потому что Burst-системы
        /// не могут читать статический массив с managed-классами; совпадение проверяет тест.
        /// </summary>
        public const int Count = 5;

        /// <summary>Все задания цепочки в порядке выдачи.</summary>
        public static readonly TribeQuestDefinition[] All = new[]
        {
            new TribeQuestDefinition(
                TribeQuestGoalKind.BuildProject,
                FirstProjectGoal,
                FirstTentSupplies,
                0,
                "tribe.quest.first_tent.title",
                "tribe.quest.first_tent.description"),
            new TribeQuestDefinition(
                TribeQuestGoalKind.WinHunt,
                SingleVictoryGoal,
                0,
                HunterTrialRelics,
                "tribe.quest.hunter_trial.title",
                "tribe.quest.hunter_trial.description"),
            new TribeQuestDefinition(
                TribeQuestGoalKind.BuildProject,
                SecondProjectGoal,
                SecondTentSupplies,
                0,
                "tribe.quest.second_tent.title",
                "tribe.quest.second_tent.description"),
            new TribeQuestDefinition(
                TribeQuestGoalKind.WinHunt,
                SingleVictoryGoal,
                0,
                WinterTrialRelics,
                "tribe.quest.winter_trial.title",
                "tribe.quest.winter_trial.description"),
            new TribeQuestDefinition(
                TribeQuestGoalKind.BuildProject,
                AllProjectsGoal,
                FullTribeSupplies,
                0,
                "tribe.quest.full_tribe.title",
                "tribe.quest.full_tribe.description")
        };
    }
}
