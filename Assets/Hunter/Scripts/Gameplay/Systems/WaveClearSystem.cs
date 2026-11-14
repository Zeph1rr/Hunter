using Hunter.Core;
using Hunter.Gameplay.Components;
using Unity.Burst;
using Unity.Collections;
using Unity.Entities;

namespace Hunter.Gameplay.Systems
{
    /// <summary>
    /// Считает живых врагов волны и завершает волну, когда очередь спавна и арена пусты.
    /// </summary>
    [BurstCompile]
    [UpdateInGroup(typeof(SimulationSystemGroup))]
    [UpdateAfter(typeof(PickupSystem))]
    public partial struct WaveClearSystem : ISystem
    {
        private EntityQuery _aliveWaveEnemyQuery;

        [BurstCompile]
        public void OnCreate(ref SystemState state)
        {
            _aliveWaveEnemyQuery = SystemAPI.QueryBuilder()
                .WithAll<WaveEnemyTag>()
                .WithNone<DeadTag>()
                .Build();

            state.RequireForUpdate<HuntState>();
        }

        [BurstCompile]
        public void OnUpdate(ref SystemState state)
        {
            var huntEntity = SystemAPI.GetSingletonEntity<HuntState>();
            var hunt = SystemAPI.GetComponentRW<HuntState>(huntEntity);

            if (hunt.ValueRO.Phase != HuntPhase.WaveActive)
            {
                return;
            }

            var wave = SystemAPI.GetComponentRW<HuntWaveState>(huntEntity);
            wave.ValueRW.AliveEnemies = _aliveWaveEnemyQuery.CalculateEntityCount();

            // Состав ещё не сгенерирован: волну завершать нельзя.
            if (wave.ValueRO.TotalEnemies <= 0)
            {
                return;
            }

            if (wave.ValueRO.AliveEnemies > 0 || wave.ValueRO.QueuedEnemies > 0)
            {
                return;
            }

            hunt.ValueRW.Phase = HuntPhase.WaveCleared;
            hunt.ValueRW.PhaseTimer = HuntDefaults.WaveClearDelay;

            if (SystemAPI.HasComponent<HuntCombatTag>(huntEntity))
            {
                var ecb = new EntityCommandBuffer(Allocator.Temp);
                ecb.RemoveComponent<HuntCombatTag>(huntEntity);
                ecb.Playback(state.EntityManager);
                ecb.Dispose();
            }
        }
    }
}
