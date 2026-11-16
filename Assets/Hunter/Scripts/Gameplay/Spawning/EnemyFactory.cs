using Hunter.Core;
using Hunter.Gameplay.Components;
using Unity.Entities;
using Unity.Mathematics;
using Unity.Transforms;
using UnityEngine;

namespace Hunter.Gameplay.Spawning
{
    /// <summary>
    /// Создаёт ECS-сущность врага по описанию из каталога.
    /// Используется и стартовым bootstrap-ом, и системой спавна волн.
    /// </summary>
    public static class EnemyFactory
    {
        /// <summary>
        /// Создаёт врага в указанной точке.
        /// waveEnemy помечает врагов, которых считает WaveClearSystem.
        /// </summary>
        public static Entity Create(
            EntityManager entityManager,
            EnemyDefinition definition,
            float2 position,
            bool waveEnemy)
        {
            var enemy = entityManager.CreateEntity();

            entityManager.AddComponentData(enemy, new EnemyTag());
            entityManager.AddComponentData(enemy, new ViewId { Value = definition.ViewId });
            entityManager.AddComponentData(enemy, new ViewTint { Value = ToFloat4(definition.ViewTint) });
            entityManager.AddComponentData(enemy, new ViewScale { Value = definition.ViewScale });
            entityManager.AddComponentData(enemy, new Health
            {
                Current = definition.MaxHealth,
                Max = definition.MaxHealth
            });
            entityManager.AddComponentData(enemy, new Armor { Value = definition.Armor });
            entityManager.AddComponentData(enemy, new MoveSpeed { Value = definition.MoveSpeed });
            entityManager.AddComponentData(enemy, new CollisionRadius { Value = definition.CollisionRadius });
            entityManager.AddComponentData(enemy, new HitFlash { Timer = 0f });
            entityManager.AddComponentData(enemy, new DesiredVelocity());
            entityManager.AddComponentData(enemy, new AttackStats
            {
                Damage = definition.AttackDamage,
                Range = definition.AttackRange,
                Cooldown = definition.AttackCooldown,
                Remaining = 0f,
                Shape = definition.Role == EnemyRole.Ranged || definition.Role == EnemyRole.Boss
                    ? AttackShape.Projectile
                    : AttackShape.Splash,
                Radius = 0f,
                SecondaryDamageRatio = 0f
            });
            entityManager.AddComponentData(enemy, new EnemyAi
            {
                Role = definition.Role,
                State = EnemyState.Idle,
                PreferredDistance = definition.PreferredDistance
            });
            entityManager.AddComponentData(enemy, new DropOnDeath
            {
                Count = definition.DropAmount,
                Tint = ToFloat4(PickupDefaults.Tint),
                Scale = PickupDefaults.ViewScale,
                HealTint = ToFloat4(PickupDefaults.HealTint),
                HealScale = PickupDefaults.HealViewScale
            });

            if (definition.Role == EnemyRole.Ranged || definition.Role == EnemyRole.Boss)
            {
                entityManager.AddComponentData(enemy, new ProjectileSpawner
                {
                    Speed = definition.ProjectileSpeed,
                    Lifetime = definition.ProjectileLifetime,
                    Radius = definition.ProjectileRadius,
                    Tint = ToFloat4(definition.ProjectileTint),
                    Scale = definition.ProjectileScale
                });
            }

            if (definition.Role == EnemyRole.Sprinter)
            {
                entityManager.AddComponentData(enemy, new ChargeAttack
                {
                    MinRange = SprinterDefaults.MinRange,
                    MaxRange = SprinterDefaults.MaxRange,
                    TelegraphTime = SprinterDefaults.TelegraphTime,
                    DashSpeed = SprinterDefaults.DashSpeed,
                    DashDuration = SprinterDefaults.DashDuration,
                    Damage = definition.AttackDamage,
                    RecoverTime = SprinterDefaults.RecoverTime,
                    Cooldown = definition.AttackCooldown,
                    ContactPadding = SprinterDefaults.ContactPadding,
                    Timer = 0f,
                    CooldownRemaining = 0f,
                    HitRegistered = false
                });
            }

            if (definition.Role == EnemyRole.Boss)
            {
                entityManager.AddComponentData(enemy, new BossTag());
                entityManager.AddComponentData(enemy, new BossState
                {
                    Phase = BossDefaults.FirstPhase,
                    ProjectileTimer = BossDefaults.ProjectileCooldown,
                    SummonDone = false
                });
            }

            if (waveEnemy)
            {
                entityManager.AddComponentData(enemy, new WaveEnemyTag());
            }

            entityManager.AddComponentData(enemy, LocalTransform.FromPosition(new float3(position, 0f)));
            return enemy;
        }

        /// <summary>Переводит цвет Unity в float4 для ECS-компонентов представления.</summary>
        public static float4 ToFloat4(Color color)
        {
            return new float4(color.r, color.g, color.b, color.a);
        }
    }
}
