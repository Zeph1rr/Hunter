using Hunter.Gameplay.Components;
using Unity.Burst;
using Unity.Entities;
using Unity.Mathematics;

namespace Hunter.Gameplay.Systems
{
    /// <summary>Гасит подсветку попадания по времени.</summary>
    [BurstCompile]
    [UpdateInGroup(typeof(SimulationSystemGroup))]
    [UpdateAfter(typeof(DamageSystem))]
    public partial struct HitFlashSystem : ISystem
    {
        [BurstCompile]
        public void OnUpdate(ref SystemState state)
        {
            var deltaTime = SystemAPI.Time.DeltaTime;

            foreach (var flash in SystemAPI.Query<RefRW<HitFlash>>())
            {
                flash.ValueRW.Timer = math.max(0f, flash.ValueRO.Timer - deltaTime);
            }
        }
    }
}
