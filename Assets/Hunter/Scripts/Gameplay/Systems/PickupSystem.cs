using Hunter.Core;
using Hunter.Gameplay.Components;
using Unity.Burst;
using Unity.Collections;
using Unity.Entities;
using Unity.Mathematics;
using Unity.Transforms;

namespace Hunter.Gameplay.Systems
{
    /// <summary>
    /// Подбирает предметы, оказавшиеся рядом с игроком: ресурсы уходят в кошелёк,
    /// лечебные предметы восстанавливают здоровье. Когда волна заканчивается,
    /// оставшийся на арене дроп собирается автоматически.
    /// </summary>
    [BurstCompile]
    [UpdateInGroup(typeof(SimulationSystemGroup))]
    [UpdateAfter(typeof(DeathSystem))]
    public partial struct PickupSystem : ISystem
    {
        private EntityQuery _playerQuery;
        private EntityQuery _walletQuery;
        private EntityQuery _aliveWaveEnemyQuery;

        [BurstCompile]
        public void OnCreate(ref SystemState state)
        {
            _playerQuery = SystemAPI.QueryBuilder()
                .WithAll<PlayerTag, LocalTransform, CollisionRadius>()
                .WithNone<DeadTag>()
                .Build();

            _walletQuery = SystemAPI.QueryBuilder()
                .WithAll<ResourceWallet>()
                .Build();

            _aliveWaveEnemyQuery = SystemAPI.QueryBuilder()
                .WithAll<WaveEnemyTag>()
                .WithNone<DeadTag>()
                .Build();

            state.RequireForUpdate<PickupTag>();
        }

        [BurstCompile]
        public void OnUpdate(ref SystemState state)
        {
            if (_playerQuery.IsEmptyIgnoreFilter || _walletQuery.IsEmptyIgnoreFilter)
            {
                return;
            }

            var collectAll = IsWaveFinished();
            var playerEntity = _playerQuery.GetSingletonEntity();
            var playerPosition = SystemAPI.GetComponentRO<LocalTransform>(playerEntity).ValueRO.Position.xy;
            var playerRadius = SystemAPI.GetComponentRO<CollisionRadius>(playerEntity).ValueRO.Value;
            var collectDistance = playerRadius + PickupDefaults.CollectRadius;
            var collectDistanceSq = collectDistance * collectDistance;

            var wallet = SystemAPI.GetComponentRW<ResourceWallet>(_walletQuery.GetSingletonEntity());
            var health = SystemAPI.GetComponentRW<Health>(playerEntity);
            var collected = 0;
            var collectedRelics = 0;
            var healed = 0f;

            var ecb = new EntityCommandBuffer(Allocator.Temp);

            foreach (var (transform, drop, entity) in SystemAPI
                         .Query<RefRO<LocalTransform>, RefRO<ResourceDrop>>()
                         .WithAll<PickupTag>()
                         .WithEntityAccess())
            {
                if (!collectAll && !IsInRange(transform.ValueRO.Position.xy, playerPosition, collectDistanceSq))
                {
                    continue;
                }

                collected += drop.ValueRO.Value * PickupDefaults.Value;
                collectedRelics += drop.ValueRO.RelicValue;
                ecb.DestroyEntity(entity);
            }

            foreach (var (transform, drop, entity) in SystemAPI
                         .Query<RefRO<LocalTransform>, RefRO<HealDrop>>()
                         .WithAll<PickupTag>()
                         .WithEntityAccess())
            {
                if (!collectAll && !IsInRange(transform.ValueRO.Position.xy, playerPosition, collectDistanceSq))
                {
                    continue;
                }

                healed += drop.ValueRO.Amount;
                ecb.DestroyEntity(entity);
            }

            wallet.ValueRW.Value += collected;
            wallet.ValueRW.RelicValue += collectedRelics;

            if (healed > 0f)
            {
                health.ValueRW.Current = math.min(health.ValueRO.Current + healed, health.ValueRO.Max);
            }

            ecb.Playback(state.EntityManager);
            ecb.Dispose();
        }

        /// <summary>
        /// Волна закончилась: состав уже сгенерирован, живых врагов и очереди спавна нет.
        /// В этот момент оставшийся на арене дроп засчитывается независимо от расстояния.
        /// </summary>
        private bool IsWaveFinished()
        {
            if (!SystemAPI.TryGetSingleton(out HuntState hunt) ||
                !SystemAPI.TryGetSingleton(out HuntWaveState wave))
            {
                return false;
            }

            return hunt.Phase == HuntPhase.WaveActive &&
                   wave.TotalEnemies > 0 &&
                   wave.QueuedEnemies <= 0 &&
                   _aliveWaveEnemyQuery.IsEmptyIgnoreFilter;
        }

        private static bool IsInRange(float2 itemPosition, float2 playerPosition, float collectDistanceSq)
        {
            return math.distancesq(itemPosition, playerPosition) <= collectDistanceSq;
        }
    }
}
