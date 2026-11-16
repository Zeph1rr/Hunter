using Hunter.Core;
using Unity.Entities;
using Unity.Mathematics;

namespace Hunter.Gameplay.Components
{
    /// <summary>Маркер врага.</summary>
    public struct EnemyTag : IComponentData
    {
    }

    /// <summary>Поведение врага: роль и текущее намерение.</summary>
    public struct EnemyAi : IComponentData
    {
        public EnemyRole Role;
        public EnemyState State;
        /// <summary>Дистанция, ближе которой враг дальнего боя отступает.</summary>
        public float PreferredDistance;
    }

    /// <summary>
    /// Желаемое направление движения, которое задаёт AI.
    /// Длину вектора трактует система движения вместе с MoveSpeed.
    /// </summary>
    public struct DesiredVelocity : IComponentData
    {
        public float2 Value;
    }

    /// <summary>Параметры снаряда, который выпускает враг дальнего боя.</summary>
    public struct ProjectileSpawner : IComponentData
    {
        public float Speed;
        public float Lifetime;
        public float Radius;
        public float4 Tint;
        public float Scale;
    }

    /// <summary>Награда за убийство врага: сколько предметов выпадет и как они выглядят.</summary>
    public struct DropOnDeath : IComponentData
    {
        public int Count;
        public float4 Tint;
        public float Scale;

        /// <summary>Цвет и масштаб редкого лечебного предмета; ресурсы их не используют.</summary>
        public float4 HealTint;
        public float HealScale;
    }

    /// <summary>
    /// Параметры рывка спринтера. Этапы: подготовка, рывок, восстановление.
    /// Урон наносится только при столкновении во время рывка.
    /// </summary>
    public struct ChargeAttack : IComponentData
    {
        public float MinRange;
        public float MaxRange;
        public float TelegraphTime;
        public float DashSpeed;
        public float DashDuration;
        public float Damage;
        public float RecoverTime;
        public float Cooldown;
        public float ContactPadding;

        /// <summary>Оставшееся время текущего этапа.</summary>
        public float Timer;

        /// <summary>Время до готовности следующего рывка.</summary>
        public float CooldownRemaining;

        /// <summary>Урон в этом рывке уже нанесён.</summary>
        public bool HitRegistered;
    }

    /// <summary>Маркер босса.</summary>
    public struct BossTag : IComponentData
    {
    }

    /// <summary>Состояние босса: номер фазы и таймер снаряда.</summary>
    public struct BossState : IComponentData
    {
        /// <summary>Текущая фаза: 1 или 2.</summary>
        public int Phase;

        /// <summary>Время до следующего снаряда.</summary>
        public float ProjectileTimer;

        /// <summary>Призыв существ второй фазы уже выполнен.</summary>
        public bool SummonDone;
    }
}
