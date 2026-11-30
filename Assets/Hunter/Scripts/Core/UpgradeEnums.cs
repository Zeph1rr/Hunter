namespace Hunter.Core
{
    /// <summary>
    /// Временное улучшение, которое игрок выбирает перед каждой волной.
    /// Значения идут подряд с нуля: генератор перебирает их по индексу.
    /// </summary>
    public enum UpgradeId
    {
        /// <summary>Увеличение урона обычной атаки.</summary>
        Damage = 0,

        /// <summary>Уменьшение кулдауна обычной атаки.</summary>
        AttackSpeed = 1,

        /// <summary>Увеличение скорости передвижения.</summary>
        MoveSpeed = 2,

        /// <summary>Прибавка к максимальному здоровью и лечение.</summary>
        MaxHealth = 3,

        /// <summary>Уменьшение кулдауна способности.</summary>
        AbilityCooldown = 4,

        /// <summary>Увеличение радиуса Splash-атаки.</summary>
        SplashRadius = 5,

        /// <summary>
        /// Постоянное улучшение брони из Шатра жрицы. В пул временных улучшений
        /// не входит: UpgradeRuleDefaults.UpgradeCount останавливается на SplashRadius.
        /// </summary>
        Armor = 6
    }
}
