using Hunter.Core;
using Hunter.Gameplay.Components;
using Unity.Burst;
using Unity.Entities;
using Unity.Mathematics;
using Unity.Transforms;

namespace Hunter.Gameplay.Systems
{
    /// <summary>
    /// AI спринтера: подготовка, рывок и восстановление.
    /// Урон наносится только при столкновении с игроком во время рывка,
    /// после рывка спринтер уязвим и не атакует.
    /// </summary>
    [BurstCompile]
    [UpdateInGroup(typeof(SimulationSystemGroup))]
    [UpdateAfter(typeof(EnemyAiSystem))]
    public partial struct SprinterAiSystem : ISystem
    {
        private EntityQuery _playerQuery;

        [BurstCompile]
        public void OnCreate(ref SystemState state)
        {
            _playerQuery = SystemAPI.QueryBuilder()
                .WithAll<PlayerTag, LocalTransform, CollisionRadius>()
                .WithNone<DeadTag>()
                .Build();

            state.RequireForUpdate<ChargeAttack>();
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

            foreach (var (charge, ai, speed, desired, transform, radius, entity) in SystemAPI
                         .Query<RefRW<ChargeAttack>, RefRW<EnemyAi>, RefRO<MoveSpeed>,
                             RefRW<DesiredVelocity>, RefRO<LocalTransform>, RefRO<CollisionRadius>>()
                         .WithAll<EnemyTag>()
                         .WithNone<DeadTag>()
                         .WithEntityAccess())
            {
                desired.ValueRW.Value = float2.zero;

                if (charge.ValueRO.CooldownRemaining > 0f)
                {
                    charge.ValueRW.CooldownRemaining =
                        math.max(0f, charge.ValueRO.CooldownRemaining - deltaTime);
                }

                if (!hasPlayer)
                {
                    ai.ValueRW.State = EnemyState.Idle;
                    charge.ValueRW.Timer = 0f;
                    continue;
                }

                var position = transform.ValueRO.Position.xy;
                var offset = playerPosition - position;
                var distance = math.length(offset);
                var direction = distance > CombatConstants.DirectionEpsilon
                    ? offset / distance
                    : new float2(1f, 0f);
                var ownRadius = radius.ValueRO.Value;

                switch (ai.ValueRO.State)
                {
                    case EnemyState.Telegraph:
                        charge.ValueRW.Timer -= deltaTime;
                        if (charge.ValueRO.Timer <= 0f)
                        {
                            ai.ValueRW.State = EnemyState.Dash;
                            charge.ValueRW.Timer = charge.ValueRO.DashDuration;
                            charge.ValueRW.HitRegistered = false;
                        }

                        continue;

                    case EnemyState.Dash:
                        desired.ValueRW.Value = direction * ResolveDashMultiplier(charge.ValueRO.DashSpeed, speed.ValueRO.Value);
                        charge.ValueRW.Timer -= deltaTime;

                        if (!charge.ValueRO.HitRegistered &&
                            distance <= ownRadius + playerRadius + charge.ValueRO.ContactPadding)
                        {
                            requests.Add(new DamageRequests
                            {
                                Target = playerEntity,
                                Amount = charge.ValueRO.Damage
                            });
                            charge.ValueRW.HitRegistered = true;
                            BeginRecover(ai, charge);
                            continue;
                        }

                        if (charge.ValueRO.Timer <= 0f)
                        {
                            BeginRecover(ai, charge);
                        }

                        continue;

                    case EnemyState.Recover:
                        charge.ValueRW.Timer -= deltaTime;
                        if (charge.ValueRO.Timer <= 0f)
                        {
                            ai.ValueRW.State = EnemyState.Idle;
                            charge.ValueRW.CooldownRemaining = charge.ValueRO.Cooldown;
                        }

                        continue;
                }

                // Обычное сближение или отход, пока рывок недоступен.
                if (charge.ValueRO.CooldownRemaining > 0f)
                {
                    SetMovement(ai, desired, direction, distance, charge.ValueRO.MinRange);
                    continue;
                }

                if (distance > charge.ValueRO.MaxRange)
                {
                    ai.ValueRW.State = EnemyState.Chase;
                    desired.ValueRW.Value = direction;
                    continue;
                }

                if (distance < charge.ValueRO.MinRange)
                {
                    ai.ValueRW.State = EnemyState.Reposition;
                    desired.ValueRW.Value = -direction;
                    continue;
                }

                ai.ValueRW.State = EnemyState.Telegraph;
                charge.ValueRW.Timer = charge.ValueRO.TelegraphTime;
            }
        }

        /// <summary>Готовит рывок: короткая пауза и переход в восстановление после него.</summary>
        private static void BeginRecover(RefRW<EnemyAi> ai, RefRW<ChargeAttack> charge)
        {
            ai.ValueRW.State = EnemyState.Recover;
            charge.ValueRW.Timer = charge.ValueRO.RecoverTime;
            charge.ValueRW.CooldownRemaining = charge.ValueRO.Cooldown;
        }

        /// <summary>Сближение или отход, пока рывок на перезарядке.</summary>
        private static void SetMovement(
            RefRW<EnemyAi> ai,
            RefRW<DesiredVelocity> desired,
            float2 direction,
            float distance,
            float minRange)
        {
            if (distance < minRange)
            {
                ai.ValueRW.State = EnemyState.Reposition;
                desired.ValueRW.Value = -direction;
                return;
            }

            ai.ValueRW.State = EnemyState.Chase;
            desired.ValueRW.Value = direction;
        }

        /// <summary>Множитель скорости, который превращает обычную скорость в скорость рывка.</summary>
        private static float ResolveDashMultiplier(float dashSpeed, float moveSpeed)
        {
            return dashSpeed / math.max(moveSpeed, CombatConstants.DirectionEpsilon);
        }
    }
}
