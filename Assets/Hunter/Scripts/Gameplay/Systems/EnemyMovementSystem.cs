using Hunter.Core;
using Hunter.Gameplay.Components;
using Unity.Burst;
using Unity.Entities;
using Unity.Mathematics;
using Unity.Transforms;

namespace Hunter.Gameplay.Systems
{
    /// <summary>
    /// Двигает врагов по направлению, которое задал AI, и удерживает их внутри арены.
    /// </summary>
    [BurstCompile]
    [UpdateInGroup(typeof(SimulationSystemGroup))]
    [UpdateAfter(typeof(BossAiSystem))]
    public partial struct EnemyMovementSystem : ISystem
    {
        [BurstCompile]
        public void OnCreate(ref SystemState state)
        {
            state.RequireForUpdate<ArenaBounds>();
            state.RequireForUpdate<EnemyTag>();
            state.RequireForUpdate<HuntCombatTag>();
        }

        [BurstCompile]
        public void OnUpdate(ref SystemState state)
        {
            var extents = SystemAPI.GetSingleton<ArenaBounds>().Extents;
            var deltaTime = SystemAPI.Time.DeltaTime;

            foreach (var (desired, speed, transform, radius) in SystemAPI
                         .Query<RefRO<DesiredVelocity>, RefRO<MoveSpeed>, RefRW<LocalTransform>,
                             RefRO<CollisionRadius>>()
                         .WithAll<EnemyTag>()
                         .WithNone<DeadTag>())
            {
                var velocity = desired.ValueRO.Value;
                if (math.lengthsq(velocity) <= CombatConstants.DirectionEpsilon)
                {
                    continue;
                }

                var position = transform.ValueRO.Position +
                               new float3(velocity * speed.ValueRO.Value * deltaTime, 0f);

                transform.ValueRW.Position = ClampToArena(position, extents, radius.ValueRO.Value);
            }
        }

        /// <summary>Удерживает позицию внутри арены с учётом радиуса сущности.</summary>
        public static float3 ClampToArena(float3 position, float2 extents, float radius)
        {
            var limitX = math.max(0f, extents.x - radius);
            var limitY = math.max(0f, extents.y - radius);

            position.x = math.clamp(position.x, -limitX, limitX);
            position.y = math.clamp(position.y, -limitY, limitY);
            return position;
        }
    }
}
