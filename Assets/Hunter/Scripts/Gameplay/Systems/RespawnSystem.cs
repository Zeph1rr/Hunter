using Hunter.Gameplay.Components;
using Unity.Burst;
using Unity.Collections;
using Unity.Entities;
using Unity.Mathematics;
using Unity.Transforms;

namespace Hunter.Gameplay.Systems
{
    /// <summary>
    /// Воскрешает мёртвые сущности с RespawnOnDeath после задержки.
    /// Механизм общий: в MVP им не пользуется ни один враг.
    /// </summary>
    [BurstCompile]
    [UpdateInGroup(typeof(SimulationSystemGroup))]
    [UpdateAfter(typeof(DamageSystem))]
    public partial struct RespawnSystem : ISystem
    {
        [BurstCompile]
        public void OnUpdate(ref SystemState state)
        {
            var deltaTime = SystemAPI.Time.DeltaTime;
            var ecb = new EntityCommandBuffer(Allocator.Temp);

            foreach (var (respawn, health, transform, entity) in SystemAPI
                         .Query<RefRW<RespawnOnDeath>, RefRW<Health>, RefRW<LocalTransform>>()
                         .WithAll<DeadTag>()
                         .WithEntityAccess())
            {
                respawn.ValueRW.Timer -= deltaTime;
                if (respawn.ValueRO.Timer > 0f)
                {
                    continue;
                }

                respawn.ValueRW.Timer = 0f;
                health.ValueRW.Current = health.ValueRO.Max;
                transform.ValueRW.Position = new float3(respawn.ValueRO.SpawnPosition, 0f);

                if (SystemAPI.HasComponent<HitFlash>(entity))
                {
                    SystemAPI.GetComponentRW<HitFlash>(entity).ValueRW.Timer = 0f;
                }

                ecb.RemoveComponent<DeadTag>(entity);
            }

            ecb.Playback(state.EntityManager);
            ecb.Dispose();
        }
    }
}
