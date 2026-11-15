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
    /// AI врагов ближнего и дальнего боя: сближение, удержание дистанции и атака.
    /// Спринтером управляет SprinterAiSystem, боссом — BossAiSystem.
    /// Движение выполняет EnemyMovementSystem, урон — DamageSystem.
    /// </summary>
    [BurstCompile]
    [UpdateInGroup(typeof(SimulationSystemGroup))]
    [UpdateAfter(typeof(PlayerMovementSystem))]
    public partial struct EnemyAiSystem : ISystem
    {
        private EntityQuery _playerQuery;

        [BurstCompile]
        public void OnCreate(ref SystemState state)
        {
            _playerQuery = SystemAPI.QueryBuilder()
                .WithAll<PlayerTag, LocalTransform, CollisionRadius>()
                .WithNone<DeadTag>()
                .Build();

            state.RequireForUpdate<EnemyTag>();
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

            foreach (var (ai, attack, desired, transform, radius, entity) in SystemAPI
                         .Query<RefRW<EnemyAi>, RefRW<AttackStats>, RefRW<DesiredVelocity>,
                             RefRO<LocalTransform>, RefRO<CollisionRadius>>()
                         .WithAll<EnemyTag>()
                         .WithNone<DeadTag, BossTag, ChargeAttack>()
                         .WithEntityAccess())
            {
                attack.ValueRW.Remaining = math.max(0f, attack.ValueRO.Remaining - deltaTime);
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

                if (ai.ValueRO.Role == EnemyRole.Melee)
                {
                    var stopDistance = attack.ValueRO.Range + ownRadius + playerRadius;
                    if (distance > stopDistance)
                    {
                        ai.ValueRW.State = EnemyState.Chase;
                        desired.ValueRW.Value = direction;
                        continue;
                    }

                    ai.ValueRW.State = EnemyState.Attack;
                    if (attack.ValueRO.Remaining > 0f)
                    {
                        continue;
                    }

                    requests.Add(new DamageRequests { Target = playerEntity, Amount = attack.ValueRO.Damage });
                    attack.ValueRW.Remaining = attack.ValueRO.Cooldown;

                    // Коллайдер удара — круг вокруг врага, внутри которого он достаёт игрока.
                    if (hasEffects)
                    {
                        MeleeEffectBuffer.TryAdd(
                            effects,
                            position,
                            stopDistance,
                            MeleeEffectOwner.Enemy);
                    }

                    continue;
                }

                // Дальний бой: подойти, отступить или выстрелить.
                if (distance > attack.ValueRO.Range)
                {
                    ai.ValueRW.State = EnemyState.Chase;
                    desired.ValueRW.Value = direction;
                    continue;
                }

                if (distance < ai.ValueRO.PreferredDistance)
                {
                    ai.ValueRW.State = EnemyState.Reposition;
                    desired.ValueRW.Value = -direction;
                    continue;
                }

                ai.ValueRW.State = EnemyState.Attack;

                if (attack.ValueRO.Remaining > 0f || !SystemAPI.HasComponent<ProjectileSpawner>(entity))
                {
                    continue;
                }

                var spawner = SystemAPI.GetComponentRO<ProjectileSpawner>(entity).ValueRO;
                ProjectileFactory.Spawn(
                    ref ecb,
                    spawner,
                    entity,
                    position,
                    direction,
                    ownRadius,
                    attack.ValueRO.Damage);
                attack.ValueRW.Remaining = attack.ValueRO.Cooldown;
            }

            ecb.Playback(state.EntityManager);
            ecb.Dispose();
        }
    }
}
