namespace Hunter.Core.Progress
{
    /// <summary>Множители характеристик игрока от временного баффа костра.</summary>
    public struct CampfireBuffEffects
    {
        /// <summary>Множитель урона обычной атаки.</summary>
        public float DamageMultiplier;

        /// <summary>Множитель кулдауна атаки: меньше единицы — атака быстрее.</summary>
        public float AttackCooldownMultiplier;

        /// <summary>Множитель скорости передвижения.</summary>
        public float MoveSpeedMultiplier;
    }

    /// <summary>
    /// Временные баффы Большого костра. Действуют одну охоту и заменяют друг друга,
    /// поэтому в сохранении хранится только один активный бафф.
    /// </summary>
    public static class CampfireBuffRules
    {
        /// <summary>Сколько охот действует бафф.</summary>
        public const int DurationHunts = 1;

        /// <summary>Прибавка к урону от Большого пира.</summary>
        public const float FeastDamageBonus = 0.25f;

        /// <summary>Прибавка к скорости атаки от Большого пира.</summary>
        public const float FeastAttackSpeedBonus = 0.25f;

        /// <summary>Прибавка к скорости передвижения от Настоя трав.</summary>
        public const float HerbalBrewMoveSpeedBonus = 0.2f;

        /// <summary>Идентификатор известен текущей версии игры.</summary>
        public static bool IsKnown(CampfireBuffId id)
        {
            switch (id)
            {
                case CampfireBuffId.None:
                case CampfireBuffId.Feast:
                case CampfireBuffId.HerbalBrew:
                    return true;

                default:
                    return false;
            }
        }

        /// <summary>Множители характеристик; для «баффа нет» все равны единице.</summary>
        public static CampfireBuffEffects GetEffects(CampfireBuffId id)
        {
            switch (id)
            {
                case CampfireBuffId.Feast:
                    return new CampfireBuffEffects
                    {
                        DamageMultiplier = 1f + FeastDamageBonus,
                        AttackCooldownMultiplier = 1f / (1f + FeastAttackSpeedBonus),
                        MoveSpeedMultiplier = 1f
                    };

                case CampfireBuffId.HerbalBrew:
                    return new CampfireBuffEffects
                    {
                        DamageMultiplier = 1f,
                        AttackCooldownMultiplier = 1f,
                        MoveSpeedMultiplier = 1f + HerbalBrewMoveSpeedBonus
                    };

                default:
                    return new CampfireBuffEffects
                    {
                        DamageMultiplier = 1f,
                        AttackCooldownMultiplier = 1f,
                        MoveSpeedMultiplier = 1f
                    };
            }
        }

        /// <summary>Ключ названия баффа для карточки костра; пустая строка для «нет».</summary>
        public static string GetTitleKey(CampfireBuffId id)
        {
            switch (id)
            {
                case CampfireBuffId.Feast:
                    return "tribe.campfire.buff.feast";

                case CampfireBuffId.HerbalBrew:
                    return "tribe.campfire.buff.herbal_brew";

                default:
                    return string.Empty;
            }
        }
    }
}
