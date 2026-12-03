using Hunter.Core;
using Hunter.Gameplay.Components;
using Hunter.Gameplay.Effects;
using Hunter.Gameplay.Spawning;
using Unity.Burst;
using Unity.Collections;
using Unity.Entities;
using Unity.Mathematics;
using Unity.Transforms;

namespace Hunter.Gameplay.Systems
{
    /// <summary>
    /// AI босса: сближение, ближний удар и снаряд.
    /// Во второй фазе стреляет веером; усиление характеристик и призыв
    /// выполняет BossPhaseSystem.
    /// </summary>
    [BurstCompile]
    [UpdateInGroup(typeof(SimulationSystemGroup))]
    [UpdateAfter(typeof(SprinterAiSystem))]
    public partial struct BossAiSystem : ISystem
    {
        private EntityQuery _playerQuery;

        [BurstCompile]
        public void OnCreate(ref SystemState state)
        {
            _playerQuery = SystemAPI.QueryBuilder()
                .WithAll<PlayerTag, LocalTransform, CollisionRadius>()
                .WithNone<DeadTag>()
                .Build();

            state.RequireForUpdate<BossTag>();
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

            var hasPlayer = !_playerQuery.IsEmptyIgnoreFilter;
            var playerEntity = hasPlayer ? _playerQuery.GetSingletonEntity() : Entity.Null;
            var playerPosition = float2.zero;
            var playerRadius = 0f;

            if (hasPlayer)
            {
                playerPosition = SystemAPI.GetComponentRO<LocalTransform>(playerEntity).ValueRO.Position.xy;
                playerRadius = SystemAPI.GetComponentRO<CollisionRadius>(playerEntity).ValueRO.Value;
            }

            var deltaTime = SystemAPI.Time.DeltaTime;
            var ecb = new EntityCommandBuffer(Allocator.Temp);

            foreach (var (boss, ai, attack, desired, transform, radius, spawner) in SystemAPI
                         .Query<RefRW<BossState>, RefRW<EnemyAi>, RefRW<AttackStats>,
                             RefRW<DesiredVelocity>, RefRO<LocalTransform>, RefRO<CollisionRadius>,
                             RefRO<ProjectileSpawner>>()
                         .WithAll<BossTag, EnemyTag>()
                         .WithNone<DeadTag>())
            {
                attack.ValueRW.Remaining = math.max(0f, attack.ValueRO.Remaining - deltaTime);
                boss.ValueRW.ProjectileTimer = math.max(0f, boss.ValueRO.ProjectileTimer - deltaTime);
                desired.ValueRW.Value = float2.zero;

                if (!hasPlayer)
                {
                    ai.ValueRW.State = EnemyState.Idle;
                    continue;
                }

                var position = transform.ValueRO.Position.xy;
                var offset = playerPosition - position;
                var distance = math.length(offset);
                var direction = distance > CombatConstants.DirectionEpsilon
                    ? offset / distance
                    : new float2(1f, 0f);
                var ownRadius = radius.ValueRO.Value;
                var stopDistance = attack.ValueRO.Range + ownRadius + playerRadius;

                if (distance > stopDistance)
                {
                    ai.ValueRW.State = EnemyState.Chase;
                    desired.ValueRW.Value = direction;
                }
                else
                {
                    ai.ValueRW.State = EnemyState.Attack;
                }

                if (boss.ValueRO.ProjectileTimer <= 0f)
                {
                    SpawnVolley(ref ecb, spawner.ValueRO, playerEntity, position, direction, ownRadius, boss.ValueRO.Phase, attack.ValueRO.Damage);
                    boss.ValueRW.ProjectileTimer = BossDefaults.ProjectileCooldown;
                }

                if (distance <= stopDistance && attack.ValueRO.Remaining <= 0f)
                {
                    requests.Add(new DamageRequests
                    {
                        Target = playerEntity,
                        Amount = attack.ValueRO.Damage
                    });
                    attack.ValueRW.Remaining = attack.ValueRO.Cooldown;

                    if (hasEffects)
                    {
                        MeleeEffectBuffer.TryAdd(
                            effects,
                            position,
                            stopDistance,
                            MeleeEffectOwner.Enemy);
                    }
                }
            }

            ecb.Playback(state.EntityManager);
            ecb.Dispose();
        }

        /// <summary>Стреляет одним снарядом или веером из нескольких во второй фазе.</summary>
        private static void SpawnVolley(
            ref EntityCommandBuffer ecb,
            in ProjectileSpawner spawner,
            Entity owner,
            float2 origin,
            float2 direction,
            float ownerRadius,
            int phase,
            float damage)
        {
            if (phase < BossDefaults.SecondPhase)
            {
                ProjectileFactory.Spawn(ref ecb, spawner, owner, origin, direction, ownerRadius, damage);
                return;
            }

            var count = BossDefaults.Phase2FanCount;
            var stepDegrees = count > 1
                ? BossDefaults.Phase2FanSpreadDegrees / (count - 1)
                : 0f;
            var startDegrees = -BossDefaults.Phase2FanSpreadDegrees * 0.5f;

            for (var index = 0; index < count; index++)
            {
                var angle = math.radians(startDegrees + stepDegrees * index);
                var rotation = quaternion.RotateZ(angle);
                var fanDirection = math.mul(rotation, new float3(direction, 0f)).xy;

                ProjectileFactory.Spawn(ref ecb, spawner, owner, origin, fanDirection, ownerRadius, damage);
            }
        }
    }
}
