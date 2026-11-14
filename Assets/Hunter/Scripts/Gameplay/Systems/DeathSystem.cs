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
    /// Уничтожает мёртвых врагов без возрождения и создаёт дроп ресурсов.
    /// </summary>
    [BurstCompile]
    [UpdateInGroup(typeof(SimulationSystemGroup))]
    [UpdateAfter(typeof(RespawnSystem))]
    public partial struct DeathSystem : ISystem
    {
        private const uint RandomSeed = 0x5EEDu;
        private const float MinScatter = 0.15f;
        private const float MaxScatter = 0.45f;

        private Random _random;

        [BurstCompile]
        public void OnCreate(ref SystemState state)
        {
            _random = new Random(RandomSeed);
        }

        [BurstCompile]
        public void OnUpdate(ref SystemState state)
        {
            var ecb = new EntityCommandBuffer(Allocator.Temp);

            foreach (var (transform, drop, entity) in SystemAPI
                         .Query<RefRO<LocalTransform>, RefRO<DropOnDeath>>()
                         .WithAll<DeadTag, EnemyTag>()
                         .WithNone<RespawnOnDeath>()
                         .WithEntityAccess())
            {
                var origin = transform.ValueRO.Position.xy;

                for (var index = 0; index < drop.ValueRO.Count; index++)
                {
                    var direction = _random.NextFloat2Direction();
                    var distance = _random.NextFloat(MinScatter, MaxScatter);
                    SpawnPickup(ref ecb, origin + direction * distance, drop.ValueRO.Tint, drop.ValueRO.Scale);
                }

                ecb.DestroyEntity(entity);
            }

            foreach (var (_, entity) in SystemAPI
                         .Query<RefRO<DeadTag>>()
                         .WithAll<EnemyTag>()
                         .WithNone<RespawnOnDeath, DropOnDeath>()
                         .WithEntityAccess())
            {
                ecb.DestroyEntity(entity);
            }

            ecb.Playback(state.EntityManager);
            ecb.Dispose();
        }

        private static void SpawnPickup(ref EntityCommandBuffer ecb, float2 position, float4 tint, float scale)
        {
            var pickup = ecb.CreateEntity();

            ecb.AddComponent(pickup, new PickupTag());
            ecb.AddComponent(pickup, new ResourceDrop { Value = PickupDefaults.Value });
            ecb.AddComponent(pickup, new CollisionRadius { Value = PickupDefaults.CollisionRadius });
            ecb.AddComponent(pickup, new ViewId { Value = ViewIds.Resource });
            ecb.AddComponent(pickup, new ViewTint { Value = tint });
            ecb.AddComponent(pickup, new ViewScale { Value = scale });
            ecb.AddComponent(pickup, LocalTransform.FromPosition(new float3(position, 0f)));
        }
    }
}
