using Hunter.Gameplay.Components;
using Unity.Collections;
using Unity.Entities;

namespace Hunter.Gameplay.Bootstrap
{
    /// <summary>
    /// Убирает из мира всё, что создала прошедшая охота. Мир ECS переживает смену сцен,
    /// поэтому перед новой охотой и перед меню нужен явный сброс. Прогресс забега
    /// помечен RunStateTag и под очистку не попадает.
    /// </summary>
    public static class HuntWorldCleaner
    {
        /// <summary>Уничтожает сущности охоты; пустой мир остаётся нетронутым.</summary>
        public static void Clear(EntityManager entityManager)
        {
            using var query = entityManager.CreateEntityQuery(new EntityQueryDesc
            {
                Any = new[]
                {
                    ComponentType.ReadOnly<HuntState>(),
                    ComponentType.ReadOnly<ArenaBounds>(),
                    ComponentType.ReadOnly<ResourceWallet>(),
                    ComponentType.ReadOnly<DamageRequests>(),
                    ComponentType.ReadOnly<MeleeAttackEffects>(),
                    ComponentType.ReadOnly<PlayerTag>(),
                    ComponentType.ReadOnly<EnemyTag>(),
                    ComponentType.ReadOnly<ProjectileTag>(),
                    ComponentType.ReadOnly<PickupTag>()
                }
            });

            if (query.IsEmptyIgnoreFilter)
            {
                return;
            }

            var entities = query.ToEntityArray(Allocator.Temp);
            entityManager.DestroyEntity(entities);
            entities.Dispose();
        }
    }
}
