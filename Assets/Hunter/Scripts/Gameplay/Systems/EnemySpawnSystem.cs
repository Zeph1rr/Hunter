using Hunter.Core;
using Hunter.Gameplay.Components;
using Hunter.Gameplay.Spawning;
using Unity.Collections;
using Unity.Entities;
using Unity.Mathematics;
using UnityEngine;
using Random = Unity.Mathematics.Random;

namespace Hunter.Gameplay.Systems
{
    /// <summary>
    /// Создаёт врагов из очереди волны группами с интервалом.
    /// Управляемая система: читает каталог врагов, но не участвует в горячем цикле боя.
    /// </summary>
    [UpdateInGroup(typeof(SimulationSystemGroup))]
    [UpdateAfter(typeof(WaveSpawnSystem))]
    public partial class EnemySpawnSystem : SystemBase
    {
        private const float FallbackHalfWidth = GameplayConstants.ArenaWidth * 0.5f;
        private const float FallbackHalfHeight = GameplayConstants.ArenaHeight * 0.5f;

        /// <summary>Сдвиг seed, чтобы позиции спавна не совпадали с выбором состава.</summary>
        private const uint PositionSeedOffset = 0x85EBCA6Bu;

        private EnemyCatalog _catalog;
        private Random _random;
        private int _randomWave = -1;

        /// <summary>Передаёт каталог врагов из bootstrap-а.</summary>
        public void Initialize(EnemyCatalog catalog)
        {
            _catalog = catalog;
        }

        protected override void OnCreate()
        {
            RequireForUpdate<HuntState>();
        }

        protected override void OnUpdate()
        {
            var huntEntity = SystemAPI.GetSingletonEntity<HuntState>();
            var hunt = SystemAPI.GetComponent<HuntState>(huntEntity);

            if (hunt.Phase != HuntPhase.WaveActive)
            {
                return;
            }

            var queue = SystemAPI.GetBuffer<SpawnQueue>(huntEntity);
            var wave = SystemAPI.GetComponentRW<HuntWaveState>(huntEntity);

            if (queue.Length == 0)
            {
                wave.ValueRW.QueuedEnemies = 0;
                return;
            }

            EnsureCatalog();
            EnsureRandom(hunt.RandomSeed, hunt.WaveNumber);

            wave.ValueRW.QueuedEnemies = queue.Length;
            wave.ValueRW.SpawnTimer -= SystemAPI.Time.DeltaTime;

            if (wave.ValueRO.SpawnTimer > 0f)
            {
                return;
            }

            var extents = ResolveArenaExtents();
            var spawnCount = math.min(HuntDefaults.SpawnGroupSize, queue.Length);
            var spawnIds = new NativeArray<EnemyId>(spawnCount, Allocator.Temp);
            var spawnPositions = new NativeArray<float2>(spawnCount, Allocator.Temp);

            // Очередь читается до создания сущностей: структурные изменения инвалидируют буфер.
            for (var index = 0; index < spawnCount; index++)
            {
                spawnIds[index] = queue[0].Id;
                spawnPositions[index] = NextSpawnPosition(extents);
                queue.RemoveAt(0);
            }

            wave.ValueRW.QueuedEnemies = queue.Length;
            wave.ValueRW.SpawnTimer = HuntDefaults.SpawnGroupInterval;

            for (var index = 0; index < spawnCount; index++)
            {
                SpawnEnemy(spawnIds[index], spawnPositions[index]);
            }

            spawnIds.Dispose();
            spawnPositions.Dispose();
        }

        private void EnsureCatalog()
        {
            if (_catalog != null)
            {
                return;
            }

            _catalog = EnemyCatalog.CreateDefault();
            Debug.LogWarning("EnemySpawnSystem: каталог врагов не назначен, используется встроенный каталог MVP.");
        }

        private void EnsureRandom(uint seed, int waveNumber)
        {
            if (_randomWave == waveNumber)
            {
                return;
            }

            _random = new Random(seed ^ (PositionSeedOffset * (uint)waveNumber));
            _randomWave = waveNumber;
        }

        private float2 ResolveArenaExtents()
        {
            if (SystemAPI.TryGetSingleton<ArenaBounds>(out var arena))
            {
                return arena.Extents;
            }

            return new float2(FallbackHalfWidth, FallbackHalfHeight);
        }

        private void SpawnEnemy(EnemyId enemyId, float2 position)
        {
            if (!_catalog.TryGet(enemyId, out var definition))
            {
                Debug.LogError($"EnemySpawnSystem: в каталоге нет врага {enemyId}.");
                return;
            }

            EnemyFactory.Create(EntityManager, definition, position, true);
        }

        /// <summary>Выбирает точку на краю арены: сторона и координата вдоль неё.</summary>
        private float2 NextSpawnPosition(float2 extents)
        {
            var limitX = math.max(0f, extents.x - HuntDefaults.SpawnEdgeMargin);
            var limitY = math.max(0f, extents.y - HuntDefaults.SpawnEdgeMargin);

            switch (_random.NextInt(HuntDefaults.SpawnSideCount))
            {
                case 0:
                    return new float2(_random.NextFloat(-limitX, limitX), limitY);
                case 1:
                    return new float2(_random.NextFloat(-limitX, limitX), -limitY);
                case 2:
                    return new float2(-limitX, _random.NextFloat(-limitY, limitY));
                default:
                    return new float2(limitX, _random.NextFloat(-limitY, limitY));
            }
        }
    }
}
