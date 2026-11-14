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
    /// Двигает снаряды, проверяет время жизни, попадание в игрока и выход за арену.
    /// Урон передаётся в DamageRequests, применяет его DamageSystem.
    /// </summary>
    [BurstCompile]
    [UpdateInGroup(typeof(SimulationSystemGroup))]
    [UpdateAfter(typeof(EnemyAiSystem))]
    public partial struct ProjectileSystem : ISystem
    {
        private EntityQuery _playerQuery;
        private EntityQuery _arenaQuery;

        [BurstCompile]
        public void OnCreate(ref SystemState state)
        {
            _playerQuery = SystemAPI.QueryBuilder()
                .WithAll<PlayerTag, LocalTransform, CollisionRadius>()
                .WithNone<DeadTag>()
                .Build();

            _arenaQuery = SystemAPI.QueryBuilder()
                .WithAll<ArenaBounds>()
                .Build();

            state.RequireForUpdate<ProjectileTag>();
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

            var hasArena = !_arenaQuery.IsEmptyIgnoreFilter;
            var extents = hasArena
                ? SystemAPI.GetComponentRO<ArenaBounds>(_arenaQuery.GetSingletonEntity()).ValueRO.Extents
                : float2.zero;

            var deltaTime = SystemAPI.Time.DeltaTime;
            var ecb = new EntityCommandBuffer(Allocator.Temp);

            foreach (var (projectile, transform, entity) in SystemAPI
                         .Query<RefRW<Projectile>, RefRW<LocalTransform>>()
                         .WithAll<ProjectileTag>()
                         .WithEntityAccess())
            {
                var data = projectile.ValueRO;
                projectile.ValueRW.Remaining = data.Remaining - deltaTime;

                var position = transform.ValueRO.Position.xy + data.Direction * data.Speed * deltaTime;
                transform.ValueRW.Position = new float3(position, 0f);

                var hitDistance = data.HitRadius + playerRadius;
                var hit = hasPlayer && math.distancesq(position, playerPosition) <= hitDistance * hitDistance;

                if (hit)
                {
                    requests.Add(new DamageRequests { Target = playerEntity, Amount = data.Damage });
                }

                var expired = projectile.ValueRO.Remaining <= 0f;
                var outside = hasArena &&
                              (math.abs(position.x) > extents.x + ProjectileDefaults.OutsideMargin ||
                               math.abs(position.y) > extents.y + ProjectileDefaults.OutsideMargin);

                if (hit || expired || outside)
                {
                    ecb.DestroyEntity(entity);
                }
            }

            ecb.Playback(state.EntityManager);
            ecb.Dispose();
        }
    }
}
