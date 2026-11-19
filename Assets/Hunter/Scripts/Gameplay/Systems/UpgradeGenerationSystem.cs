using Hunter.Core;
using Hunter.Gameplay.Components;
using Unity.Burst;
using Unity.Collections;
using Unity.Entities;

namespace Hunter.Gameplay.Systems
{
    /// <summary>
    /// Заполняет буфер UpgradeChoices вариантами для экрана выбора.
    /// Запускается после HuntStateSystem, когда тот вошёл в фазу UpgradeSelection.
    /// </summary>
    [BurstCompile]
    [UpdateInGroup(typeof(SimulationSystemGroup))]
    [UpdateAfter(typeof(HuntStateSystem))]
    [UpdateBefore(typeof(WaveSpawnSystem))]
    public partial struct UpgradeGenerationSystem : ISystem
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

            if (!hunt.ValueRO.UpgradeGenerationPending)
            {
                return;
            }

            var generated = new NativeList<UpgradeId>(Allocator.Temp);

            // Отладочный старт перебирает пропущенные волны: у каждого экрана свой номер волны,
            // поэтому наборы карточек не повторяются. В обычной охоте номера совпадают.
            var screenWave = hunt.ValueRO.UpgradeScreenWave >= HuntDefaults.FirstWaveNumber
                ? hunt.ValueRO.UpgradeScreenWave
                : hunt.ValueRO.PendingWaveNumber;

            UpgradeGenerator.Generate(screenWave, hunt.ValueRO.UpgradeSeed, generated);

            var choices = SystemAPI.GetBuffer<UpgradeChoices>(huntEntity);
            choices.Clear();
            for (var index = 0; index < generated.Length; index++)
            {
                choices.Add(new UpgradeChoices { Id = generated[index] });
            }

            generated.Dispose();

            hunt.ValueRW.UpgradeGenerationPending = false;
            hunt.ValueRW.UpgradeChoiceRequested = false;
            hunt.ValueRW.SelectedUpgradeIndex = UpgradeRuleDefaults.InvalidChoiceIndex;
        }
    }
}
