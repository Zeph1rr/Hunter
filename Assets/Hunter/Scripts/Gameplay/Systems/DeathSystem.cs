using Hunter.Core;
using Hunter.Core.Progress;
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
    /// С шансом <see cref="PickupDefaults.HealChance"/> рядом дополнительно падает лечебный предмет.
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
            var killed = 0;

            foreach (var (transform, drop, entity) in SystemAPI
                         .Query<RefRO<LocalTransform>, RefRO<DropOnDeath>>()
                         .WithAll<DeadTag, EnemyTag>()
                         .WithNone<RespawnOnDeath>()
                         .WithEntityAccess())
            {
                var origin = transform.ValueRO.Position.xy;

                for (var index = 0; index < drop.ValueRO.Count; index++)
                {
                    SpawnResource(ref ecb, Scatter(origin), drop.ValueRO.Tint, drop.ValueRO.Scale);
                }

                if (_random.NextFloat() < PickupDefaults.HealChance)
                {
                    SpawnHeal(ref ecb, Scatter(origin), drop.ValueRO.HealTint, drop.ValueRO.HealScale);
                }

                // Босс дополнительно рассыпает Реликвии — редкий ресурс для строительства и магии.
                if (SystemAPI.HasComponent<BossTag>(entity))
                {
                    for (var relicIndex = 0; relicIndex < RunRules.BossRelicDrop; relicIndex++)
                    {
                        SpawnRelic(ref ecb, Scatter(origin), drop.ValueRO.Scale);
                    }
                }

                ecb.DestroyEntity(entity);
                killed++;
            }

            foreach (var (_, entity) in SystemAPI
                         .Query<RefRO<DeadTag>>()
                         .WithAll<EnemyTag>()
                         .WithNone<RespawnOnDeath, DropOnDeath>()
                         .WithEntityAccess())
            {
                ecb.DestroyEntity(entity);
                killed++;
            }

            if (killed > 0)
            {
                // Счётчик трофеев живёт в сущности забега; в отдельной сцене охоты её может не быть.
                foreach (var statistics in SystemAPI.Query<RefRW<RunStatistics>>())
                {
                    statistics.ValueRW.EnemiesKilled += killed;
                }
            }

            ecb.Playback(state.EntityManager);
            ecb.Dispose();
        }

        /// <summary>Случайная точка рядом с местом смерти.</summary>
        private float2 Scatter(float2 origin)
        {
            var direction = _random.NextFloat2Direction();
            var distance = _random.NextFloat(MinScatter, MaxScatter);
            return origin + direction * distance;
        }

        private static void SpawnResource(ref EntityCommandBuffer ecb, float2 position, float4 tint, float scale)
        {
            var pickup = CreatePickup(ref ecb, ViewIds.Resource, position, tint, scale);

            ecb.AddComponent(pickup, new ResourceDrop { Value = PickupDefaults.Value });
        }

        private static void SpawnHeal(ref EntityCommandBuffer ecb, float2 position, float4 tint, float scale)
        {
            var pickup = CreatePickup(ref ecb, ViewIds.Heal, position, tint, scale);

            ecb.AddComponent(pickup, new HealDrop { Amount = PickupDefaults.HealAmount });
        }

        /// <summary>Реликвия: тот же prefab ресурса, но холодного цвета.</summary>
        private static void SpawnRelic(ref EntityCommandBuffer ecb, float2 position, float scale)
        {
            var pickup = CreatePickup(
                ref ecb,
                ViewIds.Resource,
                position,
                new float4(
                    PickupDefaults.RelicTint.r,
                    PickupDefaults.RelicTint.g,
                    PickupDefaults.RelicTint.b,
                    PickupDefaults.RelicTint.a),
                scale);

            ecb.AddComponent(pickup, new ResourceDrop { Value = 0, RelicValue = PickupDefaults.Value });
        }

        private static Entity CreatePickup(
            ref EntityCommandBuffer ecb,
            int viewId,
            float2 position,
            float4 tint,
            float scale)
        {
            var pickup = ecb.CreateEntity();

            ecb.AddComponent(pickup, new PickupTag());
            ecb.AddComponent(pickup, new CollisionRadius { Value = PickupDefaults.CollisionRadius });
            ecb.AddComponent(pickup, new ViewId { Value = viewId });
            ecb.AddComponent(pickup, new ViewTint { Value = tint });
            ecb.AddComponent(pickup, new ViewScale { Value = scale });
            ecb.AddComponent(pickup, LocalTransform.FromPosition(new float3(position, 0f)));

            return pickup;
        }
    }
}
