namespace Hunter.Core
{
    /// <summary>
    /// Правила охоты MVP: число волн, коэффициент опасности и темп спавна.
    /// </summary>
    public static class HuntDefaults
    {
        /// <summary>Сколько волн нужно пройти за одну охоту.</summary>
        public const int TotalWaves = 5;

        /// <summary>Коэффициент опасности волны из дизайна боя.</summary>
        public const int WaveDangerCoefficient = 5;

        /// <summary>Каждая волна, кратная этому числу, считается боссовой.</summary>
        public const int BossWaveInterval = 5;

        /// <summary>Номер первой волны.</summary>
        public const int FirstWaveNumber = 1;

        /// <summary>Пауза между зачисткой волны и стартом следующей.</summary>
        public const float WaveClearDelay = 2f;

        /// <summary>
        /// С какой волны перед выбором улучшения предлагается выбор «остаться или выйти».
        /// На первой волне выбора нет: охота ещё не началась.
        /// </summary>
        public const int DecisionMinWave = 2;

        /// <summary>Сколько врагов появляется за одну группу спавна.</summary>
        public const int SpawnGroupSize = 2;

        /// <summary>Интервал между группами спавна.</summary>
        public const float SpawnGroupInterval = 1.2f;

        /// <summary>Отступ точки спавна от края арены.</summary>
        public const float SpawnEdgeMargin = 1f;

        /// <summary>Число сторон арены, на которых выбирается точка спавна.</summary>
        public const int SpawnSideCount = 4;

        /// <summary>Seed по умолчанию: состав волн предсказуем между запусками.</summary>
        public const uint DefaultRandomSeed = 20260113u;
    }

    /// <summary>
    /// Правила состава волн: когда в пуле появляется дальний бой и как часто он выбирается.
    /// </summary>
    public static class WaveRuleDefaults
    {
        /// <summary>С какой волны в пул добавляется северный стрелок.</summary>
        public const int ShooterMinWave = 2;

        /// <summary>Шанс выбрать стрелка вместо снежного зверя, в процентах.</summary>
        public const int ShooterChancePercent = 35;

        /// <summary>С какой волны в пул добавляется спринтер.</summary>
        public const int SprinterMinWave = 3;

        /// <summary>Шанс выбрать спринтера вместо снежного зверя, в процентах.</summary>
        public const int SprinterChancePercent = 25;
    }
}
