namespace Hunter.Core
{
    /// <summary>Тип обычной атаки персонажа.</summary>
    public enum AttackShape
    {
        Splash = 0,
        Line = 1,
        Projectile = 2
    }

    /// <summary>Идентификатор кулдаун-способности персонажа.</summary>
    public enum AbilityId
    {
        Spin = 0
    }

    /// <summary>Идентификатор типа врага. Совпадает с записью в каталоге врагов.</summary>
    public enum EnemyId
    {
        SnowBeast = 0,
        NorthernShooter = 1,
        Sprinter = 2,
        Boss = 3
    }

    /// <summary>Боевая роль врага.</summary>
    public enum EnemyRole
    {
        Melee = 0,
        Ranged = 1,

        /// <summary>Спринтер: телеграфированный рывок с уроном при столкновении.</summary>
        Sprinter = 2,

        /// <summary>Босс: чередует ближний удар и снаряд, во второй фазе усиливается.</summary>
        Boss = 3
    }

    /// <summary>Текущее намерение AI врага.</summary>
    public enum EnemyState
    {
        Idle = 0,
        Chase = 1,
        Attack = 2,
        Reposition = 3,

        /// <summary>Спринтер готовится к рывку.</summary>
        Telegraph = 4,

        /// <summary>Спринтер выполняет рывок.</summary>
        Dash = 5,

        /// <summary>Спринтер уязвим после рывка.</summary>
        Recover = 6
    }

    /// <summary>Кто нанёс ближний удар: от этого зависит цвет коллайдера атаки.</summary>
    public enum MeleeEffectOwner
    {
        Player = 0,
        Enemy = 1
    }
}
