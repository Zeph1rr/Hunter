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
    /// Расталкивает пересекающихся врагов, чтобы они не слипались в одну точку.
    /// Для MVP достаточно O(n²): врагов на арене немного.
    /// </summary>
    [BurstCompile]
    [UpdateInGroup(typeof(SimulationSystemGroup))]
    [UpdateAfter(typeof(EnemyMovementSystem))]
    public partial struct EnemySeparationSystem : ISystem
    {
        /// <summary>Доля перекрытия, которую сдвигается каждый участник пары.</summary>
        private const float SeparationShare = 0.5f;

        private EntityQuery _enemyQuery;

        [BurstCompile]
        public void OnCreate(ref SystemState state)
        {
            _enemyQuery = SystemAPI.QueryBuilder()
                .WithAll<EnemyTag, LocalTransform, CollisionRadius>()
                .WithNone<DeadTag>()
                .Build();

            state.RequireForUpdate<ArenaBounds>();
            state.RequireForUpdate<EnemyTag>();
            state.RequireForUpdate<HuntCombatTag>();
        }

        [BurstCompile]
        public void OnUpdate(ref SystemState state)
        {
            var entities = _enemyQuery.ToEntityArray(Allocator.Temp);
            if (entities.Length < 2)
            {
                entities.Dispose();
                return;
            }

            var extents = SystemAPI.GetSingleton<ArenaBounds>().Extents;
            var positions = new NativeArray<float3>(entities.Length, Allocator.Temp);
            var radii = new NativeArray<float>(entities.Length, Allocator.Temp);

            for (var index = 0; index < entities.Length; index++)
            {
                positions[index] = SystemAPI.GetComponentRO<LocalTransform>(entities[index]).ValueRO.Position;
                radii[index] = SystemAPI.GetComponentRO<CollisionRadius>(entities[index]).ValueRO.Value;
            }

            for (var first = 0; first < entities.Length; first++)
            {
                for (var second = first + 1; second < entities.Length; second++)
                {
                    var offset = positions[second] - positions[first];
                    var distanceSq = math.lengthsq(offset.xy);
                    var minDistance = radii[first] + radii[second];

                    if (minDistance <= 0f || distanceSq >= minDistance * minDistance)
                    {
                        continue;
                    }

                    var distance = math.sqrt(distanceSq);
                    var direction = distance > CombatConstants.DirectionEpsilon
                        ? offset.xy / distance
                        : new float2(1f, 0f);

                    var push = direction * ((minDistance - distance) * SeparationShare);
                    positions[first] -= new float3(push, 0f);
                    positions[second] += new float3(push, 0f);
                }
            }

            for (var index = 0; index < entities.Length; index++)
            {
                var transform = SystemAPI.GetComponentRW<LocalTransform>(entities[index]);
                transform.ValueRW.Position = EnemyMovementSystem.ClampToArena(
                    positions[index],
                    extents,
                    radii[index]);
            }

            positions.Dispose();
            radii.Dispose();
            entities.Dispose();
        }
    }
}
