using Hunter.Core;
using Unity.Entities;

namespace Hunter.Gameplay.Components
{
    /// <summary>
    /// Состояние охоты. Живёт на синглтон-сущности вместе с очередью спавна.
    /// UI только выставляет request-флаги, а меняет состояние HuntStateSystem.
    /// </summary>
    public struct HuntState : IComponentData
    {
        public HuntPhase Phase;
        public int WaveNumber;
        public int TotalWaves;
        public float PhaseTimer;
        /// <summary>Seed состава волн; перевыбирается при старте новой охоты.</summary>
        public uint RandomSeed;
        public int BossWaveInterval;

        /// <summary>Волна только началась, состав ещё нужно сгенерировать.</summary>
        public bool WaveGenerationPending;

        /// <summary>
        /// Отдельный seed выбора улучшений. Перевыбирается при старте и рестарте охоты.
        /// </summary>
        public uint UpgradeSeed;

        /// <summary>Номер волны, которая начнётся после выбора улучшения.</summary>
        public int PendingWaveNumber;

        /// <summary>
        /// Номер волны, по которому сгенерированы карточки текущего экрана.
        /// В обычной охоте совпадает с PendingWaveNumber, а при отладочном старте
        /// перебирает пропущенные волны, чтобы наборы карточек не повторялись.
        /// </summary>
        public int UpgradeScreenWave;

        /// <summary>
        /// Сколько экранов выбора улучшения осталось, включая текущий.
        /// Больше нуля только при отладочном старте: по экрану за каждую пропущенную волну.
        /// </summary>
        public int UpgradeScreensLeft;

        /// <summary>Набор вариантов улучшения ещё нужно сгенерировать.</summary>
        public bool UpgradeGenerationPending;

        /// <summary>Индекс выбранной карточки улучшения; -1 — выбор не сделан.</summary>
        public int SelectedUpgradeIndex;

        /// <summary>Запрос применения улучшения с экрана выбора.</summary>
        public bool UpgradeChoiceRequested;

        /// <summary>Запрос старта охоты со стартового экрана.</summary>
        public bool StartRequested;

        /// <summary>Запрос перезапуска охоты с итогового экрана.</summary>
        public bool RestartRequested;

        /// <summary>Запрос выхода между волнами по Esc.</summary>
        public bool ExitRequested;

        /// <summary>
        /// Запрос «остаться в охоте» с экрана решения между волнами
        /// или с подтверждения побега во время волны.
        /// </summary>
        public bool ContinueRequested;

        /// <summary>Игрок покинул бой во время волны: результат даёт «Позор племени».</summary>
        public bool FledDuringWave;

        /// <summary>Добыча текущей охоты урезана дебаффом «Позор племени».</summary>
        public bool ShameApplied;

        /// <summary>
        /// Запрос перехода в Племя с итогового экрана.
        /// Сцену загружает HuntSceneFlow: ECS-система не меняет сцены.
        /// </summary>
        public bool TribeRequested;

        /// <summary>
        /// Запрос перехода в главное меню после изгнания из племени.
        /// Сцену загружает HuntSceneFlow.
        /// </summary>
        public bool MenuRequested;
    }

    /// <summary>Счётчики текущей волны.</summary>
    public struct HuntWaveState : IComponentData
    {
        /// <summary>Сколько волновых врагов сейчас живо.</summary>
        public int AliveEnemies;

        /// <summary>Сколько врагов ещё ждёт в очереди спавна.</summary>
        public int QueuedEnemies;

        /// <summary>Сколько врагов было в составе волны.</summary>
        public int TotalEnemies;

        /// <summary>Оставшееся время до следующей группы спавна.</summary>
        public float SpawnTimer;
    }

    /// <summary>Очередь спавна текущей волны. Хранится на сущности HuntState.</summary>
    public struct SpawnQueue : IBufferElementData
    {
        public EnemyId Id;
    }

    /// <summary>Три варианта улучшения, сгенерированные для текущего выбора.</summary>
    public struct UpgradeChoices : IBufferElementData
    {
        public UpgradeId Id;
    }

    /// <summary>Маркер врага, созданного волной. Участвует в подсчёте зачистки волны.</summary>
    public struct WaveEnemyTag : IComponentData
    {
    }

    /// <summary>
    /// Разрешает работу боевым системам. Компонент есть только в фазе WaveActive.
    /// </summary>
    public struct HuntCombatTag : IComponentData
    {
    }
}
