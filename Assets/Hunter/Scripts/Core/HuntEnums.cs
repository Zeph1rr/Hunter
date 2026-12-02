namespace Hunter.Core
{
    /// <summary>
    /// Фаза охоты. Определяет, что делает симуляция и какой экран видит игрок.
    /// </summary>
    public enum HuntPhase
    {
        /// <summary>Охота ещё не начата, показан стартовый экран.</summary>
        Preparing = 0,

        /// <summary>Выбор временного улучшения перед волной; бой на паузе.</summary>
        UpgradeSelection = 1,

        /// <summary>Идёт волна: бой и спавн активны.</summary>
        WaveActive = 2,

        /// <summary>Волна зачищена, короткая пауза перед следующей.</summary>
        WaveCleared = 3,

        /// <summary>Все волны пройдены.</summary>
        Victory = 4,

        /// <summary>Игрок погиб.</summary>
        Defeat = 5,

        /// <summary>Игрок добровольно покинул охоту между волнами.</summary>
        Exited = 6,

        /// <summary>
        /// Волна зачищена: перед выбором улучшения игрок решает, остаться в охоте или выйти.
        /// Бой на паузе, боевые системы не работают.
        /// </summary>
        BetweenWaves = 7,

        /// <summary>
        /// Игрок нажал Esc во время волны: подтверждает побег из боя.
        /// Бой на паузе, боевые системы не работают.
        /// </summary>
        EscapeConfirm = 8,

        /// <summary>Племя изгнало охотника за повторный побег: забег завершён.</summary>
        Expelled = 9
    }
}
