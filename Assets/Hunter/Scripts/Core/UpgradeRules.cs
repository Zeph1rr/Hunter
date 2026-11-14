namespace Hunter.Core
{
    /// <summary>
    /// Правила временных улучшений MVP: размер пула, величины бонусов и нижние пределы.
    /// </summary>
    public static class UpgradeRuleDefaults
    {
        /// <summary>Сколько карточек улучшений видит игрок за один выбор.</summary>
        public const int ChoiceCount = 3;

        /// <summary>Размер пула улучшений MVP. Значения UpgradeId идут подряд с нуля.</summary>
        public const int UpgradeCount = 6;

        /// <summary>Индекс «улучшение не выбрано».</summary>
        public const int InvalidChoiceIndex = -1;

        /// <summary>Прибавка к урону обычной атаки, доля от текущего значения.</summary>
        public const float DamageBonus = 0.15f;

        /// <summary>Прибавка к скорости атаки, доля от текущей скорости.</summary>
        public const float AttackSpeedBonus = 0.15f;

        /// <summary>Прибавка к скорости передвижения, доля от текущего значения.</summary>
        public const float MoveSpeedBonus = 0.10f;

        /// <summary>Прибавка к максимальному здоровью и величина лечения.</summary>
        public const float MaxHealthBonus = 20f;

        /// <summary>Снижение кулдауна способности, доля от текущего значения.</summary>
        public const float AbilityCooldownReduction = 0.10f;

        /// <summary>Прибавка к радиусу Splash-атаки, доля от текущего значения.</summary>
        public const float SplashRadiusBonus = 0.15f;

        /// <summary>Нижний предел кулдауна обычной атаки после всех улучшений.</summary>
        public const float MinAttackCooldown = 0.15f;

        /// <summary>Нижний предел кулдауна способности после всех улучшений.</summary>
        public const float MinAbilityCooldown = 2f;

        /// <summary>Сдвиг seed-а выбора улучшений, чтобы он не совпадал с seed-ом состава волны.</summary>
        public const uint SeedOffset = 7919u;

        /// <summary>Множитель времени для seed-а выбора: миллисекунды от запуска мира.</summary>
        public const double SeedTimeScale = 1000.0;

        /// <summary>Запасное ненулевое значение seed-а выбора.</summary>
        public const uint FallbackSeed = 1u;
    }
}
