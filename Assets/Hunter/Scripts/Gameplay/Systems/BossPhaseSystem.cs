using Hunter.Core;
using Hunter.Gameplay.Components;
using Hunter.Gameplay.Spawning;
using Unity.Collections;
using Unity.Entities;
using Unity.Mathematics;
using Unity.Transforms;
using UnityEngine;

namespace Hunter.Gameplay.Systems
{
    /// <summary>
    /// Управляемая система босса: переход во вторую фазу.
    /// Усиливает характеристики, меняет оттенок представления и один раз призывает
    /// снежных зверей. Призванные звери входят в подсчёт текущей волны.
    /// </summary>
    [UpdateInGroup(typeof(SimulationSystemGroup))]
    [UpdateAfter(typeof(DamageSystem))]
    [UpdateBefore(typeof(WaveClearSystem))]
    public partial class BossPhaseSystem : SystemBase
    {
        private const string LogPrefix = "[Hunt]";
        private const float Phase2TintR = 1f;
        private const float Phase2TintG = 0.52f;
        private const float Phase2TintB = 0.36f;
        private const float Phase2TintA = 1f;
        private const float FullTurnRadians = 6.2831853f;

        private EnemyCatalog _catalog;

        /// <summary>Передаёт каталог врагов из bootstrap-а для призыва.</summary>
        public void Initialize(EnemyCatalog catalog)
        {
            _catalog = catalog;
        }

        protected override void OnCreate()
        {
            RequireForUpdate<BossTag>();
        }

        protected override void OnUpdate()
        {
            var bosses = GetEntityQuery(
                    ComponentType.ReadOnly<BossTag>(),
                    ComponentType.ReadOnly<BossState>(),
                    ComponentType.ReadOnly<Health>(),
                    ComponentType.ReadOnly<MoveSpeed>(),
                    ComponentType.ReadOnly<AttackStats>(),
                    ComponentType.ReadOnly<LocalTransform>())
                .ToEntityArray(Allocator.Temp);

            for (var index = 0; index < bosses.Length; index++)
            {
                var bossEntity = bosses[index];

                if (EntityManager.HasComponent<DeadTag>(bossEntity))
                {
                    continue;
                }

                var boss = EntityManager.GetComponentData<BossState>(bossEntity);
                if (boss.Phase >= BossDefaults.SecondPhase)
                {
                    continue;
                }

                var health = EntityManager.GetComponentData<Health>(bossEntity);
                if (health.Max <= 0f || health.Current > health.Max * BossDefaults.PhaseThreshold)
                {
                    continue;
                }

                EnterSecondPhase(bossEntity, ref boss);
            }

            bosses.Dispose();
        }

        /// <summary>Переводит босса во вторую фазу: усиление, оттенок и призыв.</summary>
        private void EnterSecondPhase(Entity bossEntity, ref BossState boss)
        {
            boss.Phase = BossDefaults.SecondPhase;

            var moveSpeed = EntityManager.GetComponentData<MoveSpeed>(bossEntity);
            moveSpeed.Value *= BossDefaults.Phase2MoveSpeedMultiplier;
            EntityManager.SetComponentData(bossEntity, moveSpeed);

            var attack = EntityManager.GetComponentData<AttackStats>(bossEntity);
            attack.Damage *= BossDefaults.Phase2DamageMultiplier;
            attack.Cooldown *= BossDefaults.Phase2CooldownMultiplier;
            EntityManager.SetComponentData(bossEntity, attack);

            if (EntityManager.HasComponent<ViewTint>(bossEntity))
            {
                EntityManager.SetComponentData(bossEntity, new ViewTint
                {
                    Value = new float4(Phase2TintR, Phase2TintG, Phase2TintB, Phase2TintA)
                });
            }

            if (!boss.SummonDone)
            {
                boss.SummonDone = true;
                SummonMinions(bossEntity);
            }

            EntityManager.SetComponentData(bossEntity, boss);
            Debug.Log($"{LogPrefix} босс: вторая фаза");
        }

        /// <summary>Призывает снежных зверей вокруг босса и учитывает их в волне.</summary>
        private void SummonMinions(Entity bossEntity)
        {
            EnsureCatalog();

            if (!_catalog.TryGet(EnemyId.SnowBeast, out var definition))
            {
                Debug.LogError("BossPhaseSystem: в каталоге нет снежного зверя для призыва.");
                return;
            }

            var bossPosition = EntityManager.GetComponentData<LocalTransform>(bossEntity).Position.xy;
            var extents = SystemAPI.TryGetSingleton<ArenaBounds>(out var arena)
                ? arena.Extents
                : new float2(GameplayConstants.ArenaWidth, GameplayConstants.ArenaHeight) * 0.5f;

            for (var index = 0; index < BossDefaults.SummonCount; index++)
            {
                var angle = FullTurnRadians * index / BossDefaults.SummonCount;
                var offset = new float2(math.cos(angle), math.sin(angle)) * BossDefaults.SummonRadius;
                var position = bossPosition + offset;
                var clamped = EnemyMovementSystem.ClampToArena(
                    new float3(position, 0f),
                    extents,
                    definition.CollisionRadius).xy;

                EnemyFactory.Create(EntityManager, definition, clamped, true);
            }

            var waveQuery = GetEntityQuery(ComponentType.ReadWrite<HuntWaveState>());
            if (!waveQuery.IsEmptyIgnoreFilter)
            {
                var waveEntity = waveQuery.GetSingletonEntity();
                var wave = EntityManager.GetComponentData<HuntWaveState>(waveEntity);
                wave.TotalEnemies += BossDefaults.SummonCount;
                EntityManager.SetComponentData(waveEntity, wave);
            }
        }

        private void EnsureCatalog()
        {
            if (_catalog != null)
            {
                return;
            }

            _catalog = EnemyCatalog.CreateDefault();
            Debug.LogWarning("BossPhaseSystem: каталог врагов не назначен, используется встроенный каталог.");
        }
    }
}
