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
    /// Подбирает предметы, оказавшиеся рядом с игроком, и пополняет кошелёк ресурсов.
    /// </summary>
    [BurstCompile]
    [UpdateInGroup(typeof(SimulationSystemGroup))]
    [UpdateAfter(typeof(DeathSystem))]
    public partial struct PickupSystem : ISystem
    {
        private EntityQuery _playerQuery;
        private EntityQuery _walletQuery;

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

            state.RequireForUpdate<PickupTag>();
        }

        [BurstCompile]
        public void OnUpdate(ref SystemState state)
        {
            if (_playerQuery.IsEmptyIgnoreFilter || _walletQuery.IsEmptyIgnoreFilter)
            {
                return;
            }

            var playerEntity = _playerQuery.GetSingletonEntity();
            var playerPosition = SystemAPI.GetComponentRO<LocalTransform>(playerEntity).ValueRO.Position.xy;
            var playerRadius = SystemAPI.GetComponentRO<CollisionRadius>(playerEntity).ValueRO.Value;
            var collectDistance = playerRadius + PickupDefaults.CollectRadius;

            var wallet = SystemAPI.GetComponentRW<ResourceWallet>(_walletQuery.GetSingletonEntity());
            var collected = 0;

            var ecb = new EntityCommandBuffer(Allocator.Temp);

            foreach (var (transform, drop, entity) in SystemAPI
                         .Query<RefRO<LocalTransform>, RefRO<ResourceDrop>>()
                         .WithAll<PickupTag>()
                         .WithEntityAccess())
            {
                var distanceSq = math.distancesq(transform.ValueRO.Position.xy, playerPosition);
                if (distanceSq > collectDistance * collectDistance)
                {
                    continue;
                }

                collected += drop.ValueRO.Value * PickupDefaults.Value;
                ecb.DestroyEntity(entity);
            }

            wallet.ValueRW.Value += collected;

            ecb.Playback(state.EntityManager);
            ecb.Dispose();
        }
    }
}
