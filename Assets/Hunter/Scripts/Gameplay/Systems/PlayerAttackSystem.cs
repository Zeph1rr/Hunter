using Hunter.Core;
using Hunter.Gameplay.Components;
using Hunter.Gameplay.Effects;
using Unity.Burst;
using Unity.Collections;
using Unity.Entities;
using Unity.Mathematics;
using Unity.Transforms;

namespace Hunter.Gameplay.Systems
{
    /// <summary>
    /// Обычная Splash-атака Берсерка и кулдаун-способность «раскрутка».
    /// Система только создаёт запросы урона, применяет их DamageSystem.
    /// </summary>
    [BurstCompile]
    [UpdateInGroup(typeof(SimulationSystemGroup))]
    [UpdateAfter(typeof(PlayerMovementSystem))]
    public partial struct PlayerAttackSystem : ISystem
    {
        private EntityQuery _enemyQuery;

        [BurstCompile]
        public void OnCreate(ref SystemState state)
        {
            _enemyQuery = SystemAPI.QueryBuilder()
                .WithAll<EnemyTag, Health, CollisionRadius, LocalTransform>()
                .WithNone<DeadTag>()
                .Build();

            state.RequireForUpdate<PlayerTag>();
            state.RequireForUpdate<HuntCombatTag>();
        }

        [BurstCompile]
        public void OnUpdate(ref SystemState state)
        {
            if (!SystemAPI.TryGetSingletonBuffer<DamageRequests>(out var requests))
            {
                return;
            }

            // Буфер эффектов необязателен: без него бой работает, но без показа коллайдеров.
            var hasEffects = SystemAPI.TryGetSingletonBuffer<MeleeAttackEffects>(out var effects);

            var enemies = _enemyQuery.ToEntityArray(Allocator.Temp);
            var deltaTime = SystemAPI.Time.DeltaTime;

            foreach (var (input, attack, ability, health, transform) in SystemAPI
                         .Query<RefRO<PlayerInput>, RefRW<AttackStats>, RefRW<Ability>, RefRO<Health>, RefRO<LocalTransform>>()
                         .WithAll<PlayerTag>()
                         .WithNone<DeadTag>())
            {
                attack.ValueRW.Remaining = math.max(0f, attack.ValueRO.Remaining - deltaTime);
                ability.ValueRW.Remaining = math.max(0f, ability.ValueRO.Remaining - deltaTime);

                var playerPosition = transform.ValueRO.Position.xy;

                var maxHealth = health.ValueRO.Max;
                var healthRatio = maxHealth > 0f ? health.ValueRO.Current / maxHealth : 1f;
                var damageMultiplier = CombatMath.BerserkDamageMultiplier(healthRatio);

                // Пассивка ускоряет обычную атаку: кулдаун следующего удара короче.
                var attackSpeedMultiplier = CombatMath.BerserkAttackSpeedMultiplier(healthRatio);

                if (input.ValueRO.AbilityPressed && ability.ValueRO.Remaining <= 0f)
                {
                    ApplyAbility(ref state, ref requests, enemies, playerPosition, ability.ValueRO, damageMultiplier);
                    ability.ValueRW.Remaining = ability.ValueRO.Cooldown;
                }

                // Автоатака бьёт сама, даже если игрок ничего не нажимает.
                var autoAttack = input.ValueRO.AutoAttack;
                if ((!input.ValueRO.AttackHeld && !autoAttack) || attack.ValueRO.Remaining > 0f)
                {
                    continue;
                }

                var aimOffset = input.ValueRO.Aim - playerPosition;
                var aimLengthSq = math.lengthsq(aimOffset);
                var aimDirection = aimLengthSq > CombatConstants.DirectionEpsilon
                    ? aimOffset * math.rsqrt(aimLengthSq)
                    : new float2(1f, 0f);

                var primary = FindPrimaryTarget(
                    ref state,
                    enemies,
                    playerPosition,
                    aimDirection,
                    attack.ValueRO.Range,
                    autoAttack);

                if (primary == Entity.Null)
                {
                    continue;
                }

                var primaryPosition = SystemAPI.GetComponentRO<LocalTransform>(primary).ValueRO.Position.xy;
                requests.Add(new DamageRequests
                {
                    Target = primary,
                    Amount = attack.ValueRO.Damage * damageMultiplier
                });

                ApplySplash(
                    ref state,
                    ref requests,
                    enemies,
                    primary,
                    primaryPosition,
                    attack.ValueRO.Damage * damageMultiplier * attack.ValueRO.SecondaryDamageRatio,
                    attack.ValueRO.Radius);

                // Круг вторичного урона и есть настоящий коллайдер атаки: по нему видно, кто попал.
                if (hasEffects)
                {
                    MeleeEffectBuffer.TryAdd(
                        effects,
                        primaryPosition,
                        attack.ValueRO.Radius,
                        MeleeEffectOwner.Player);
                }

                attack.ValueRW.Remaining = math.max(
                    attack.ValueRO.Cooldown / attackSpeedMultiplier,
                    UpgradeRuleDefaults.MinAttackCooldown);
            }

            enemies.Dispose();
        }

        private Entity FindPrimaryTarget(
            ref SystemState state,
            NativeArray<Entity> enemies,
            float2 playerPosition,
            float2 aimDirection,
            float attackRange,
            bool ignoreAim)
        {
            var primary = Entity.Null;
            var primaryDistanceSq = float.MaxValue;

            for (var index = 0; index < enemies.Length; index++)
            {
                var enemy = enemies[index];
                var enemyPosition = SystemAPI.GetComponentRO<LocalTransform>(enemy).ValueRO.Position.xy;
                var enemyRadius = SystemAPI.GetComponentRO<CollisionRadius>(enemy).ValueRO.Value;

                var offset = enemyPosition - playerPosition;
                var distanceSq = math.lengthsq(offset);
                var range = attackRange + enemyRadius;
                if (distanceSq > range * range)
                {
                    continue;
                }

                var direction = distanceSq > CombatConstants.DirectionEpsilon
                    ? offset * math.rsqrt(distanceSq)
                    : aimDirection;

                // Автоатака не учитывает прицел: цель — просто ближайший враг в радиусе.
                if (!ignoreAim && math.dot(direction, aimDirection) < CombatConstants.AttackAimMinDot)
                {
                    continue;
                }

                if (distanceSq < primaryDistanceSq)
                {
                    primaryDistanceSq = distanceSq;
                    primary = enemy;
                }
            }

            return primary;
        }

        private void ApplySplash(
            ref SystemState state,
            ref DynamicBuffer<DamageRequests> requests,
            NativeArray<Entity> enemies,
            Entity primary,
            float2 primaryPosition,
            float damage,
            float splashRadius)
        {
            var splashRadiusSq = splashRadius * splashRadius;

            for (var index = 0; index < enemies.Length; index++)
            {
                var enemy = enemies[index];
                if (enemy == primary)
                {
                    continue;
                }

                var enemyPosition = SystemAPI.GetComponentRO<LocalTransform>(enemy).ValueRO.Position.xy;
                if (math.distancesq(enemyPosition, primaryPosition) > splashRadiusSq)
                {
                    continue;
                }

                requests.Add(new DamageRequests { Target = enemy, Amount = damage });
            }
        }

        private void ApplyAbility(
            ref SystemState state,
            ref DynamicBuffer<DamageRequests> requests,
            NativeArray<Entity> enemies,
            float2 playerPosition,
            in Ability ability,
            float damageMultiplier)
        {
            var radiusSq = ability.Radius * ability.Radius;

            for (var index = 0; index < enemies.Length; index++)
            {
                var enemy = enemies[index];
                var enemyPosition = SystemAPI.GetComponentRO<LocalTransform>(enemy).ValueRO.Position.xy;
                if (math.distancesq(enemyPosition, playerPosition) > radiusSq)
                {
                    continue;
                }

                requests.Add(new DamageRequests
                {
                    Target = enemy,
                    Amount = ability.Damage * damageMultiplier
                });
            }
        }
    }
}
