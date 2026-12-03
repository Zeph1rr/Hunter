using Hunter.Core.Progress;
using Hunter.Gameplay.Bootstrap;
using Hunter.Gameplay.Components;
using Unity.Entities;

namespace Hunter.Presentation.Progress
{
    /// <summary>
    /// Записывает прогресс забега в бинарный сейв, когда ECS выставляет
    /// <see cref="RunProgress.SaveRequested"/>. Снять флаг может только эта система:
    /// за одну установку флага файл пишется ровно один раз.
    /// </summary>
    [UpdateInGroup(typeof(PresentationSystemGroup))]
    public partial class RunSaveSystem : SystemBase
    {
        private EntityQuery _runQuery;

        protected override void OnCreate()
        {
            _runQuery = GetEntityQuery(ComponentType.ReadWrite<RunProgress>());
        }

        protected override void OnUpdate()
        {
            if (_runQuery.IsEmptyIgnoreFilter)
            {
                return;
            }

            var runEntity = _runQuery.GetSingletonEntity();
            var run = EntityManager.GetComponentData<RunProgress>(runEntity);

            // Изгнание завершает забег: файл слота удаляется, сохранять больше нечего.
            if (run.ExpulsionRequested)
            {
                run.ExpulsionRequested = false;
                run.SaveRequested = false;
                EntityManager.SetComponentData(runEntity, run);
                RunSaveStorage.Default.DeleteSlot(run.SlotIndex);
                return;
            }

            if (!run.SaveRequested)
            {
                return;
            }

            run.SaveRequested = false;
            EntityManager.SetComponentData(runEntity, run);

            var snapshot = RunStateFactory.CreateSnapshot(EntityManager);
            if (snapshot == null)
            {
                return;
            }

            RunSaveStorage.Default.Save(snapshot);
        }
    }
}
