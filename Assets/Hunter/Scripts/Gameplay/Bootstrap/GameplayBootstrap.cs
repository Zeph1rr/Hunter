using Hunter.Core;
using Hunter.Core.Progress;
using Hunter.Gameplay.Components;
using Hunter.Gameplay.Systems;
using Unity.Entities;
using Unity.Mathematics;
using Unity.Transforms;
using UnityEngine;

namespace Hunter.Gameplay.Bootstrap
{
    /// <summary>
    /// Создаёт стартовые ECS-сущности охоты: границы арены, состояние охоты,
    /// кошелёк ресурсов и игрока.
    /// Врагов волн создаёт EnemySpawnSystem.
    /// </summary>
    [DefaultExecutionOrder(-100)]
    public sealed class GameplayBootstrap : MonoBehaviour
    {
        [SerializeField] private float _arenaWidth = GameplayConstants.ArenaWidth;
        [SerializeField] private float _arenaHeight = GameplayConstants.ArenaHeight;
        [SerializeField] private float _playerMoveSpeed = GameplayConstants.PlayerMoveSpeed;
        [SerializeField] private int _playerViewId = ViewIds.Player;

        [Header("Берсерк")]
        [SerializeField] private float _playerMaxHealth = BerserkDefaults.MaxHealth;
        [SerializeField] private float _playerArmor = BerserkDefaults.Armor;
        [SerializeField] private float _playerDamage = BerserkDefaults.Damage;
        [SerializeField] private float _playerAttackRange = BerserkDefaults.AttackRange;
        [SerializeField] private float _playerAttackCooldown = BerserkDefaults.AttackCooldown;
        [SerializeField] private float _playerSplashRadius = BerserkDefaults.SplashRadius;
        [SerializeField] private float _playerSplashSecondaryDamageRatio = BerserkDefaults.SplashSecondaryDamageRatio;
        [SerializeField] private float _playerAbilityDamage = BerserkDefaults.AbilityDamage;
        [SerializeField] private float _playerAbilityCooldown = BerserkDefaults.AbilityCooldown;
        [SerializeField] private float _playerAbilityRadius = BerserkDefaults.AbilityRadius;
        [SerializeField] private float _playerCollisionRadius = BerserkDefaults.CollisionRadius;

        [Header("Охота")]
        [Tooltip("Каталог врагов. Если не назначен, используется встроенный каталог MVP.")]
        [SerializeField] private EnemyCatalog _enemyCatalog;
        [SerializeField] private int _totalWaves = HuntDefaults.TotalWaves;
        [SerializeField] private int _bossWaveInterval = HuntDefaults.BossWaveInterval;
        [SerializeField] private uint _randomSeed = HuntDefaults.DefaultRandomSeed;

        private void Start()
        {
            var world = World.DefaultGameObjectInjectionWorld;
            if (world == null)
            {
                Debug.LogError("ECS-мир не создан: проверьте, что пакет Entities активен.");
                return;
            }

            var entityManager = world.EntityManager;

            // Сцена охоты могла загрузиться из Племени: остатки прошлой охоты нужно убрать.
            HuntWorldCleaner.Clear(entityManager);

            CreateArena(entityManager);
            CreateDamageRequests(entityManager);
            CreateMeleeEffects(entityManager);
            CreateResourceWallet(entityManager);
            CreateHuntState(entityManager);
            CreatePlayer(entityManager);
            InitializeEnemySystems(world);
        }

        private void CreateArena(EntityManager entityManager)
        {
            var arenaEntity = entityManager.CreateEntity(typeof(ArenaBounds));
            entityManager.SetComponentData(arenaEntity, new ArenaBounds
            {
                Extents = new float2(_arenaWidth, _arenaHeight) * 0.5f
            });
        }

        private static void CreateDamageRequests(EntityManager entityManager)
        {
            // Синглтон-сущность с буфером отложенного урона.
            entityManager.CreateEntity(typeof(DamageRequests));
        }

        private static void CreateMeleeEffects(EntityManager entityManager)
        {
            // Синглтон-сущность с буфером событий ближних ударов для presentation-слоя.
            entityManager.CreateEntity(typeof(MeleeAttackEffects));
        }

        private static void CreateResourceWallet(EntityManager entityManager)
        {
            var wallet = entityManager.CreateEntity(typeof(ResourceWallet));
            entityManager.SetComponentData(wallet, new ResourceWallet { Value = 0 });
        }

        private void CreateHuntState(EntityManager entityManager)
        {
            var hunt = entityManager.CreateEntity(
                typeof(HuntState),
                typeof(HuntWaveState),
                typeof(SpawnQueue),
                typeof(UpgradeChoices));

            entityManager.SetComponentData(hunt, new HuntState
            {
                Phase = HuntPhase.Preparing,
                WaveNumber = 0,
                TotalWaves = _totalWaves,
                PhaseTimer = 0f,
                RandomSeed = _randomSeed,
                BossWaveInterval = _bossWaveInterval,
                UpgradeSeed = _randomSeed,
                PendingWaveNumber = 0,
                UpgradeGenerationPending = false,
                SelectedUpgradeIndex = UpgradeRuleDefaults.InvalidChoiceIndex,
                UpgradeChoiceRequested = false
            });
            entityManager.SetComponentData(hunt, new HuntWaveState());

            // Отладочный старт: в редакторе и development-сборке волну можно задать
            // аргументом -hunter-start-wave N или переключателем на стартовом экране.
            if (Application.isEditor || Debug.isDebugBuild)
            {
                entityManager.AddComponentData(hunt, new DebugStartWave
                {
                    Wave = DebugStartWaveArgument.Read(_totalWaves)
                });
            }
        }

        private void CreatePlayer(EntityManager entityManager)
        {
            // Постоянные улучшения жрицы и временный бафф костра прибавляются к стартовым характеристикам.
            var stats = CreatePermanentStats(entityManager);
            var buff = CampfireBuffRules.GetEffects(ReadActiveBuff(entityManager));
            var damage = _playerDamage * buff.DamageMultiplier;
            var attackCooldown = stats.AttackCooldown * buff.AttackCooldownMultiplier;
            var moveSpeed = stats.MoveSpeed * buff.MoveSpeedMultiplier;
            var playerEntity = entityManager.CreateEntity();

            entityManager.AddComponentData(playerEntity, new PlayerTag());
            entityManager.AddComponentData(playerEntity, new MoveSpeed { Value = moveSpeed });
            entityManager.AddComponentData(playerEntity, new PlayerInput());
            entityManager.AddComponentData(playerEntity, new PlayerBaseStats
            {
                MaxHealth = stats.MaxHealth,
                Damage = damage,
                AttackCooldown = attackCooldown,
                MoveSpeed = moveSpeed,
                AbilityCooldown = _playerAbilityCooldown,
                SplashRadius = _playerSplashRadius
            });
            entityManager.AddComponentData(playerEntity, new ViewId { Value = _playerViewId });
            entityManager.AddComponentData(playerEntity, new Health
            {
                Current = stats.MaxHealth,
                Max = stats.MaxHealth
            });
            entityManager.AddComponentData(playerEntity, new Armor { Value = stats.Armor });
            entityManager.AddComponentData(playerEntity, new AttackStats
            {
                Damage = damage,
                Range = _playerAttackRange,
                Cooldown = attackCooldown,
                Remaining = 0f,
                Shape = AttackShape.Splash,
                Radius = _playerSplashRadius,
                SecondaryDamageRatio = _playerSplashSecondaryDamageRatio
            });
            entityManager.AddComponentData(playerEntity, new Ability
            {
                Id = AbilityId.Spin,
                Cooldown = _playerAbilityCooldown,
                Remaining = 0f,
                Radius = _playerAbilityRadius,
                Damage = _playerAbilityDamage
            });
            entityManager.AddComponentData(playerEntity, new CollisionRadius { Value = _playerCollisionRadius });
            entityManager.AddComponentData(playerEntity, new HitFlash { Timer = 0f });
            entityManager.AddComponentData(playerEntity, LocalTransform.FromPosition(float3.zero));
        }

        /// <summary>
        /// Стартовые характеристики с постоянными улучшениями Шатра жрицы.
        /// Без сущности забега (прямой запуск сцены охоты) бонусов нет.
        /// </summary>
        private PermanentPlayerStats CreatePermanentStats(EntityManager entityManager)
        {
            var stats = new PermanentPlayerStats
            {
                MaxHealth = _playerMaxHealth,
                MoveSpeed = _playerMoveSpeed,
                AttackCooldown = _playerAttackCooldown,
                Armor = _playerArmor
            };

            var runEntity = RunStateFactory.Find(entityManager);
            if (runEntity == Entity.Null)
            {
                return stats;
            }

            var upgrades = entityManager.GetBuffer<RunUpgradeLevelElement>(runEntity, true);
            for (var index = 0; index < upgrades.Length; index++)
            {
                var upgrade = upgrades[index];
                for (var level = 0; level < upgrade.Level; level++)
                {
                    PriestessUpgradeRules.Apply(upgrade.Id, ref stats);
                }
            }

            return stats;
        }

        /// <summary>
        /// Временный бафф костра из сущности забега. Без сущности забега или с истёкшим
        /// сроком возвращается «баффа нет».
        /// </summary>
        private static CampfireBuffId ReadActiveBuff(EntityManager entityManager)
        {
            var runEntity = RunStateFactory.Find(entityManager);
            if (runEntity == Entity.Null ||
                !entityManager.HasComponent<RunCampfire>(runEntity))
            {
                return CampfireBuffId.None;
            }

            var campfire = entityManager.GetComponentData<RunCampfire>(runEntity);
            return campfire.BuffHuntsLeft > 0 ? campfire.BuffId : CampfireBuffId.None;
        }

        /// <summary>Передаёт каталог врагов системам спавна и фаз босса.</summary>
        private void InitializeEnemySystems(World world)
        {
            var catalog = _enemyCatalog != null ? _enemyCatalog : EnemyCatalog.CreateDefault();

            world.GetOrCreateSystemManaged<EnemySpawnSystem>().Initialize(catalog);
            world.GetOrCreateSystemManaged<BossPhaseSystem>().Initialize(catalog);
        }
    }
}
