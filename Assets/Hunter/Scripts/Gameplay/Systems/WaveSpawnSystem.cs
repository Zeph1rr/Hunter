using Hunter.Core;
using Hunter.Gameplay.Components;
using Unity.Burst;
using Unity.Collections;
using Unity.Entities;

namespace Hunter.Gameplay.Systems
{
    /// <summary>
    /// Генерирует состав волны по DangerValue и кладёт его в очередь спавна.
    /// Сами сущности врагов создаёт EnemySpawnSystem.
    /// </summary>
    [BurstCompile]
    [UpdateInGroup(typeof(SimulationSystemGroup))]
    [UpdateAfter(typeof(HuntStateSystem))]
    [UpdateBefore(typeof(EnemySpawnSystem))]
    public partial struct WaveSpawnSystem : ISystem
    {
        [BurstCompile]
        public void OnCreate(ref SystemState state)
        {
            state.RequireForUpdate<HuntState>();
        }

        [BurstCompile]
        public void OnUpdate(ref SystemState state)
        {
            var huntEntity = SystemAPI.GetSingletonEntity<HuntState>();
            var hunt = SystemAPI.GetComponentRW<HuntState>(huntEntity);

            if (!hunt.ValueRO.WaveGenerationPending)
            {
                return;
            }

            var composition = new NativeList<EnemyId>(Allocator.Temp);
            WaveGenerator.Generate(
                hunt.ValueRO.WaveNumber,
                hunt.ValueRO.RandomSeed,
                hunt.ValueRO.BossWaveInterval,
                composition);

            var queue = SystemAPI.GetBuffer<SpawnQueue>(huntEntity);
            queue.Clear();
            for (var index = 0; index < composition.Length; index++)
            {
                queue.Add(new SpawnQueue { Id = composition[index] });
            }

            var wave = SystemAPI.GetComponentRW<HuntWaveState>(huntEntity);
            wave.ValueRW.TotalEnemies = queue.Length;
            wave.ValueRW.QueuedEnemies = queue.Length;
            wave.ValueRW.AliveEnemies = 0;

            hunt.ValueRW.WaveGenerationPending = false;

            composition.Dispose();
        }
    }
}
