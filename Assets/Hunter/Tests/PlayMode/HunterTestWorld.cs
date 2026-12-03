using System;
using Hunter.Core;
using Hunter.Core.Progress;
using Hunter.Gameplay.Components;
using Hunter.Gameplay.Systems;
using Unity.Collections;
using Unity.Core;
using Unity.Entities;
using Unity.Mathematics;
using Unity.Transforms;
using UnityEngine;

namespace Hunter.Tests.PlayMode
{
    /// <summary>
    /// Изолированный ECS-мир для PlayMode-проверок.
    /// Создаёт арену, состояние охоты, кошелёк и игрока, а также все gameplay-системы.
    /// Presentation-слой не подключается: тесты работают только с ECS.
    /// </summary>
    public sealed class HunterTestWorld : IDisposable
    {
        private const string WorldName = "HunterTests";
        private const string RunProgressName = "Тест";
        private const float FrameTime = 1f / 60f;

        /// <summary>
        /// Полный набор gameplay-систем. Порядок задают атрибуты UpdateBefore/UpdateAfter,
        /// поэтому системы обязаны добавляться вместе.
        /// </summary>
        private static readonly Type[] GameplaySystemTypes =
        {
            typeof(HuntStateSystem),
            typeof(WaveSpawnSystem),
            typeof(UpgradeGenerationSystem),
            typeof(EnemySpawnSystem),
            typeof(PlayerMovementSystem),
            typeof(PlayerAttackSystem),
            typeof(EnemyAiSystem),
            typeof(SprinterAiSystem),
            typeof(BossAiSystem),
            typeof(EnemyMovementSystem),
            typeof(EnemySeparationSystem),
            typeof(ProjectileSystem),
            typeof(DamageSystem),
            typeof(RespawnSystem),
            typeof(HitFlashSystem),
            typeof(BossPhaseSystem),
            typeof(DeathSystem),
            typeof(PickupSystem),
            typeof(WaveClearSystem)
        };

        private static readonly float2 ArenaExtents =
            new float2(GameplayConstants.ArenaWidth, GameplayConstants.ArenaHeight) * 0.5f;

        private double _elapsedTime;

        public HunterTestWorld()
        {
            World = new World(WorldName);
            DefaultWorldInitialization.AddSystemsToRootLevelSystemGroups(World, GameplaySystemTypes);

            Catalog = EnemyCatalog.CreateDefault();
            World.GetOrCreateSystemManaged<EnemySpawnSystem>().Initialize(Catalog);
            World.GetOrCreateSystemManaged<BossPhaseSystem>().Initialize(Catalog);

            var entityManager = EntityManager;

            ArenaEntity = entityManager.CreateEntity(typeof(ArenaBounds));
            entityManager.SetComponentData(ArenaEntity, new ArenaBounds { Extents = ArenaExtents });

            DamageRequestsEntity = entityManager.CreateEntity(typeof(DamageRequests));

            // Парный буфер к GameplayBootstrap: боевые системы складывают сюда события ударов.
            MeleeEffectsEntity = entityManager.CreateEntity(typeof(MeleeAttackEffects));

            WalletEntity = entityManager.CreateEntity(typeof(ResourceWallet));
            entityManager.SetComponentData(WalletEntity, new ResourceWallet { Value = 0 });

            HuntEntity = entityManager.CreateEntity(
                typeof(HuntState),
                typeof(HuntWaveState),
                typeof(SpawnQueue),
                typeof(UpgradeChoices));
            entityManager.SetComponentData(HuntEntity, CreateInitialHuntState());
            entityManager.SetComponentData(HuntEntity, new HuntWaveState());

            PlayerEntity = CreatePlayer(float2.zero);
        }

        public World World { get; }

        public EntityManager EntityManager => World.EntityManager;

        public Entity HuntEntity { get; }

        public Entity PlayerEntity { get; }

        public Entity ArenaEntity { get; }

        public Entity WalletEntity { get; }

        public Entity DamageRequestsEntity { get; }

        public Entity MeleeEffectsEntity { get; }

        public EnemyCatalog Catalog { get; }

        /// <summary>Сдвигает время мира и обновляет системы заданное число кадров.</summary>
        public void Step(int frameCount = 1)
        {
            for (var index = 0; index < frameCount; index++)
            {
                _elapsedTime += FrameTime;
                World.SetTime(new TimeData(_elapsedTime, FrameTime));
                World.Update();
            }
        }

        /// <summary>Переводит охоту в нужную фазу и сбрасывает счётчики волны.</summary>
        public void SetHuntPhase(HuntPhase phase, int waveNumber = 0, int totalEnemies = 0, float phaseTimer = 0f)
        {
            var hunt = EntityManager.GetComponentData<HuntState>(HuntEntity);
            hunt.Phase = phase;
            hunt.WaveNumber = waveNumber;
            hunt.PhaseTimer = phaseTimer;
            hunt.WaveGenerationPending = false;
            hunt.UpgradeGenerationPending = false;
            hunt.UpgradeScreenWave = waveNumber;
            hunt.UpgradeScreensLeft = 0;
            hunt.UpgradeChoiceRequested = false;
            hunt.SelectedUpgradeIndex = UpgradeRuleDefaults.InvalidChoiceIndex;
            hunt.StartRequested = false;
            hunt.RestartRequested = false;
            hunt.ExitRequested = false;
            hunt.ContinueRequested = false;
            hunt.FledDuringWave = false;
            hunt.ShameApplied = false;
            EntityManager.SetComponentData(HuntEntity, hunt);

            var wave = EntityManager.GetComponentData<HuntWaveState>(HuntEntity);
            wave.AliveEnemies = 0;
            wave.QueuedEnemies = 0;
            wave.TotalEnemies = totalEnemies;
            wave.SpawnTimer = 0f;
            EntityManager.SetComponentData(HuntEntity, wave);
        }

        public HuntState GetHunt()
        {
            return EntityManager.GetComponentData<HuntState>(HuntEntity);
        }

        public HuntWaveState GetWave()
        {
            return EntityManager.GetComponentData<HuntWaveState>(HuntEntity);
        }

        public void SetStartRequested(bool requested)
        {
            var hunt = GetHunt();
            hunt.StartRequested = requested;
            EntityManager.SetComponentData(HuntEntity, hunt);
        }

        public void SetRestartRequested(bool requested)
        {
            var hunt = GetHunt();
            hunt.RestartRequested = requested;
            EntityManager.SetComponentData(HuntEntity, hunt);
        }

        public void SetContinueRequested(bool requested)
        {
            var hunt = GetHunt();
            hunt.ContinueRequested = requested;
            EntityManager.SetComponentData(HuntEntity, hunt);
        }

        /// <summary>Выбирает карточку улучшения и просит систему применить выбор.</summary>
        public void SetUpgradeChoice(int index)
        {
            var hunt = GetHunt();
            hunt.SelectedUpgradeIndex = index;
            hunt.UpgradeChoiceRequested = true;
            EntityManager.SetComponentData(HuntEntity, hunt);
        }

        public void SetExitRequested(bool requested)
        {
            var hunt = GetHunt();
            hunt.ExitRequested = requested;
            EntityManager.SetComponentData(HuntEntity, hunt);
        }

        public int GetWallet()
        {
            return EntityManager.GetComponentData<ResourceWallet>(WalletEntity).Value;
        }

        public void SetWallet(int value)
        {
            EntityManager.SetComponentData(WalletEntity, new ResourceWallet { Value = value });
        }

        /// <summary>Заполняет кошелёк охоты обоими ресурсами: Припасами и Реликвиями.</summary>
        public void SetWallet(int value, int relicValue)
        {
            EntityManager.SetComponentData(WalletEntity, new ResourceWallet
            {
                Value = value,
                RelicValue = relicValue
            });
        }

        public void SetPlayerPosition(float2 position)
        {
            var transform = EntityManager.GetComponentData<LocalTransform>(PlayerEntity);
            transform.Position = new float3(position, 0f);
            EntityManager.SetComponentData(PlayerEntity, transform);
        }

        public float2 GetPlayerPosition()
        {
            return EntityManager.GetComponentData<LocalTransform>(PlayerEntity).Position.xy;
        }

        public Health GetPlayerHealth()
        {
            return EntityManager.GetComponentData<Health>(PlayerEntity);
        }

        public void SetPlayerHealth(float current)
        {
            var health = GetPlayerHealth();
            health.Current = current;
            EntityManager.SetComponentData(PlayerEntity, health);
        }

        public void SetPlayerInput(PlayerInput input)
        {
            EntityManager.SetComponentData(PlayerEntity, input);
        }

        public void AddDamageRequest(Entity target, float amount)
        {
            var requests = EntityManager.GetBuffer<DamageRequests>(DamageRequestsEntity);
            requests.Add(new DamageRequests { Target = target, Amount = amount });
        }

        /// <summary>Создаёт врага из каталога. Возвращает сущность врага.</summary>
        public Entity CreateEnemy(EnemyId id, float2 position, bool waveEnemy)
        {
            if (!Catalog.TryGet(id, out var definition))
            {
                throw new ArgumentException($"В каталоге нет врага {id}.", nameof(id));
            }

            return Hunter.Gameplay.Spawning.EnemyFactory.Create(EntityManager, definition, position, waveEnemy);
        }

        /// <summary>Создаёт сущность без представления, чтобы проверить чистые формулы боя.</summary>
        public Entity CreateDamageTarget(float health, float armor)
        {
            var target = EntityManager.CreateEntity(typeof(Health), typeof(Armor));
            EntityManager.SetComponentData(target, new Health { Current = health, Max = health });
            EntityManager.SetComponentData(target, new Armor { Value = armor });
            return target;
        }

        /// <summary>Количество сущностей с указанным компонентом.</summary>
        public int CountEntities<T>() where T : unmanaged, IComponentData
        {
            var query = EntityManager.CreateEntityQuery(ComponentType.ReadOnly<T>());
            var count = query.CalculateEntityCount();
            query.Dispose();
            return count;
        }

        /// <summary>
        /// Создаёт сущность прогресса забега: без неё охота не переносит добычу
        /// и не может выдать «Позор племени» или изгнание.
        /// </summary>
        public Entity CreateRunProgress(int huntNumber = RunRules.FirstHuntNumber, bool shameActive = false)
        {
            var entity = EntityManager.CreateEntity(
                typeof(RunProgress),
                typeof(RunStatistics),
                typeof(RunQuest),
                typeof(RunCampfire));

            EntityManager.SetComponentData(entity, new RunProgress
            {
                CharacterName = new FixedString32Bytes(RunProgressName),
                SlotIndex = 0,
                HuntNumber = huntNumber,
                ShameActive = shameActive
            });
            EntityManager.SetComponentData(entity, new RunStatistics());
            EntityManager.SetComponentData(entity, new RunQuest
            {
                ActiveQuestIndex = TribeQuestRules.FirstQuestIndex
            });
            EntityManager.SetComponentData(entity, new RunCampfire
            {
                EventIndex = CampfireEventRules.NoEventIndex,
                BuffId = CampfireBuffId.None
            });

            return entity;
        }

        /// <summary>Текущее состояние прогресса забега.</summary>
        public RunProgress GetRunProgress(Entity runEntity)
        {
            return EntityManager.GetComponentData<RunProgress>(runEntity);
        }

        public void Dispose()
        {
            if (World.IsCreated)
            {
                World.Dispose();
            }

            if (Catalog != null)
            {
                UnityEngine.Object.DestroyImmediate(Catalog);
            }
        }

        private static HuntState CreateInitialHuntState()
        {
            return new HuntState
            {
                Phase = HuntPhase.Preparing,
                WaveNumber = 0,
                TotalWaves = HuntDefaults.TotalWaves,
                PhaseTimer = 0f,
                RandomSeed = HuntDefaults.DefaultRandomSeed,
                BossWaveInterval = HuntDefaults.BossWaveInterval,
                WaveGenerationPending = false,
                UpgradeSeed = HuntDefaults.DefaultRandomSeed,
                PendingWaveNumber = 0,
                UpgradeScreenWave = 0,
                UpgradeScreensLeft = 0,
                UpgradeGenerationPending = false,
                SelectedUpgradeIndex = UpgradeRuleDefaults.InvalidChoiceIndex,
                UpgradeChoiceRequested = false,
                StartRequested = false,
                RestartRequested = false,
                ExitRequested = false,
                ContinueRequested = false
            };
        }

        /// <summary>Повторяет стартовый набор игрока из GameplayBootstrap.</summary>
        private Entity CreatePlayer(float2 position)
        {
            var entityManager = EntityManager;
            var entity = entityManager.CreateEntity();

            entityManager.AddComponentData(entity, new PlayerTag());
            entityManager.AddComponentData(entity, new MoveSpeed { Value = GameplayConstants.PlayerMoveSpeed });
            entityManager.AddComponentData(entity, new PlayerInput());
            entityManager.AddComponentData(entity, new PlayerBaseStats
            {
                MaxHealth = BerserkDefaults.MaxHealth,
                Damage = BerserkDefaults.Damage,
                AttackCooldown = BerserkDefaults.AttackCooldown,
                MoveSpeed = GameplayConstants.PlayerMoveSpeed,
                AbilityCooldown = BerserkDefaults.AbilityCooldown,
                SplashRadius = BerserkDefaults.SplashRadius
            });
            entityManager.AddComponentData(entity, new ViewId { Value = ViewIds.Player });
            entityManager.AddComponentData(entity, new Health
            {
                Current = BerserkDefaults.MaxHealth,
                Max = BerserkDefaults.MaxHealth
            });
            entityManager.AddComponentData(entity, new Armor { Value = BerserkDefaults.Armor });
            entityManager.AddComponentData(entity, new AttackStats
            {
                Damage = BerserkDefaults.Damage,
                Range = BerserkDefaults.AttackRange,
                Cooldown = BerserkDefaults.AttackCooldown,
                Remaining = 0f,
                Shape = AttackShape.Splash,
                Radius = BerserkDefaults.SplashRadius,
                SecondaryDamageRatio = BerserkDefaults.SplashSecondaryDamageRatio
            });
            entityManager.AddComponentData(entity, new Ability
            {
                Id = AbilityId.Spin,
                Cooldown = BerserkDefaults.AbilityCooldown,
                Remaining = 0f,
                Radius = BerserkDefaults.AbilityRadius,
                Damage = BerserkDefaults.AbilityDamage
            });
            entityManager.AddComponentData(entity, new CollisionRadius { Value = BerserkDefaults.CollisionRadius });
            entityManager.AddComponentData(entity, new HitFlash { Timer = 0f });
            entityManager.AddComponentData(entity, LocalTransform.FromPosition(new float3(position, 0f)));

            return entity;
        }
    }
}
