using Hunter.Gameplay.Components;
using Unity.Burst;
using Unity.Entities;
using Unity.Mathematics;
using Unity.Transforms;

namespace Hunter.Gameplay.Systems
{
    /// <summary>
    /// Двигает игрока по вводу и удерживает его внутри границ арены.
    /// </summary>
    [BurstCompile]
    [UpdateInGroup(typeof(SimulationSystemGroup))]
    public partial struct PlayerMovementSystem : ISystem
    {
        [BurstCompile]
        public void OnCreate(ref SystemState state)
        {
            state.RequireForUpdate<ArenaBounds>();
            state.RequireForUpdate<HuntCombatTag>();
        }

        [BurstCompile]
        public void OnUpdate(ref SystemState state)
        {
            var extents = SystemAPI.GetSingleton<ArenaBounds>().Extents;
            var deltaTime = SystemAPI.Time.DeltaTime;

            foreach (var (input, speed, transform) in SystemAPI
                         .Query<RefRO<PlayerInput>, RefRO<MoveSpeed>, RefRW<LocalTransform>>()
                         .WithAll<PlayerTag>()
                         .WithNone<DeadTag>())
            {
                var offset = new float3(input.ValueRO.Move * speed.ValueRO.Value * deltaTime, 0f);
                var position = transform.ValueRO.Position + offset;

                position.x = math.clamp(position.x, -extents.x, extents.x);
                position.y = math.clamp(position.y, -extents.y, extents.y);

                transform.ValueRW.Position = position;
            }
        }
    }
}
