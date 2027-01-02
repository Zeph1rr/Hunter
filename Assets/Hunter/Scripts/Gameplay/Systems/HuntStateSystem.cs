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
    /// Ведёт состояние охоты: старт, выбор улучшения, смену волн, победу и поражение, рестарт.
    /// Состав волны генерирует WaveSpawnSystem, варианты улучшений — UpgradeGenerationSystem,
    /// зачистку отслеживает WaveClearSystem.
    /// </summary>
    [BurstCompile]
    [UpdateInGroup(typeof(SimulationSystemGroup))]
    [UpdateBefore(typeof(WaveSpawnSystem))]
    public partial struct HuntStateSystem : ISystem
    {
        private EntityQuery _alivePlayerQuery;
        private EntityQuery _anyPlayerQuery;
        private EntityQuery _waveEnemyQuery;
        private EntityQuery _projectileQuery;
        private EntityQuery _pickupQuery;
        private EntityQuery _walletQuery;

        [BurstCompile]
        public void OnCreate(ref SystemState state)
        {
            _alivePlayerQuery = SystemAPI.QueryBuilder()
                .WithAll<PlayerTag>()
                .WithNone<DeadTag>()
                .Build();

            _anyPlayerQuery = SystemAPI.QueryBuilder()
                .WithAll<PlayerTag>()
                .Build();

            _waveEnemyQuery = SystemAPI.QueryBuilder()
                .WithAll<WaveEnemyTag>()
                .Build();

            _projectileQuery = SystemAPI.QueryBuilder()
                .WithAll<ProjectileTag>()
                .Build();

            _pickupQuery = SystemAPI.QueryBuilder()
                .WithAll<PickupTag>()
                .Build();

            _walletQuery = SystemAPI.QueryBuilder()
                .WithAll<ResourceWallet>()
                .Build();

            state.RequireForUpdate<HuntState>();
        }

        [BurstCompile]
        public void OnUpdate(ref SystemState state)
        {
            var huntEntity = SystemAPI.GetSingletonEntity<HuntState>();
            var hunt = SystemAPI.GetComponent<HuntState>(huntEntity);
            var wave = SystemAPI.GetComponent<HuntWaveState>(huntEntity);

            var ecb = new EntityCommandBuffer(Allocator.Temp);

            if (SystemAPI.TryGetSingleton<PlayerInput>(out var playerInput) && playerInput.ExitPressed)
            {
                hunt.ExitRequested = true;
            }

            if (hunt.RestartRequested)
            {
                Restart(ref state, ref ecb, huntEntity, ref hunt, ref wave);
            }
            else
            {
                UpdatePhase(ref state, huntEntity, ref hunt, ref wave);
            }

            hunt.StartRequested = false;
            hunt.RestartRequested = false;
            hunt.ExitRequested = false;
            hunt.ContinueRequested = false;

            ApplyCombatGate(ref state, ref ecb, huntEntity, hunt.Phase);

            SystemAPI.SetComponent(huntEntity, hunt);
            SystemAPI.SetComponent(huntEntity, wave);

            ecb.Playback(state.EntityManager);
            ecb.Dispose();
        }

        /// <summary>Переходы фаз, которые не требуют структурных изменений.</summary>
        private void UpdatePhase(
            ref SystemState state,
            Entity huntEntity,
            ref HuntState hunt,
            ref HuntWaveState wave)
        {
            switch (hunt.Phase)
            {
                case HuntPhase.Preparing:
                    if (hunt.StartRequested)
                    {
                        // Новый seed меняет состав волн, seed улучшений использует отдельную последовательность.
                        var elapsedSeconds = SystemAPI.Time.ElapsedTime;
                        hunt.RandomSeed = RollSeed(hunt.RandomSeed, elapsedSeconds);
                        hunt.UpgradeSeed = RollSeed(hunt.UpgradeSeed, elapsedSeconds);

                        if (!TryBeginDebugWave(ref state, huntEntity, ref hunt, ref wave))
                        {
                            BeginUpgradeSelection(ref hunt, HuntDefaults.FirstWaveNumber);
                        }
                    }

                    break;

                case HuntPhase.UpgradeSelection:
                    if (hunt.ExitRequested)
                    {
                        SetPhase(ref hunt, HuntPhase.Exited);
                        SettleHunt(ref state, ref hunt, HuntPhase.Exited);
                        break;
                    }

                    if (!hunt.UpgradeChoiceRequested)
                    {
                        break;
                    }

                    if (ApplyUpgrade(ref state, huntEntity, hunt.SelectedUpgradeIndex))
                    {
                        if (hunt.UpgradeScreensLeft > 1)
                        {
                            // Отладочный старт: следующая пропущенная волна получает свой экран выбора.
                            BeginNextUpgradeScreen(ref hunt);
                        }
                        else
                        {
                            BeginWave(ref hunt, ref wave, hunt.PendingWaveNumber);
                        }
                    }
                    else
                    {
                        hunt.UpgradeChoiceRequested = false;
                        hunt.SelectedUpgradeIndex = UpgradeRuleDefaults.InvalidChoiceIndex;
                    }

                    break;

                case HuntPhase.WaveActive:
                    if (_alivePlayerQuery.IsEmptyIgnoreFilter)
                    {
                        SetPhase(ref hunt, HuntPhase.Defeat);
                        SettleHunt(ref state, ref hunt, HuntPhase.Defeat);
                        break;
                    }

                    // Побег из боя подтверждается отдельным экраном: бой на паузе.
                    if (hunt.ExitRequested)
                    {
                        SetPhase(ref hunt, HuntPhase.EscapeConfirm);
                    }

                    break;

                case HuntPhase.EscapeConfirm:
                    if (_alivePlayerQuery.IsEmptyIgnoreFilter)
                    {
                        SetPhase(ref hunt, HuntPhase.Defeat);
                        SettleHunt(ref state, ref hunt, HuntPhase.Defeat);
                        break;
                    }

                    if (hunt.ExitRequested)
                    {
                        // Повторный побег под дебаффом завершает забег изгнанием.
                        var shameActive = SystemAPI.TryGetSingletonEntity<RunProgress>(out var runEntity) &&
                                          SystemAPI.GetComponentRO<RunProgress>(runEntity).ValueRO.ShameActive;
                        if (shameActive)
                        {
                            SetPhase(ref hunt, HuntPhase.Expelled);
                            SettleHunt(ref state, ref hunt, HuntPhase.Expelled);
                        }
                        else
                        {
                            SetPhase(ref hunt, HuntPhase.Exited);
                            hunt.FledDuringWave = true;
                            SettleHunt(ref state, ref hunt, HuntPhase.Exited, fledDuringWave: true);
                        }

                        break;
                    }

                    if (hunt.ContinueRequested)
                    {
                        SetPhase(ref hunt, HuntPhase.WaveActive);
                    }

                    break;

                case HuntPhase.WaveCleared:
                    if (hunt.ExitRequested)
                    {
                        SetPhase(ref hunt, HuntPhase.Exited);
                        SettleHunt(ref state, ref hunt, HuntPhase.Exited);
                        break;
                    }

                    hunt.PhaseTimer -= SystemAPI.Time.DeltaTime;
                    if (hunt.PhaseTimer > 0f)
                    {
                        break;
                    }

                    if (hunt.WaveNumber >= hunt.TotalWaves)
                    {
                        SetPhase(ref hunt, HuntPhase.Victory);
                        SettleHunt(ref state, ref hunt, HuntPhase.Victory);
                    }
                    else if (hunt.WaveNumber + 1 >= HuntDefaults.DecisionMinWave)
                    {
                        // Перед второй и последующими волнами игрок сам решает, продолжать или выйти.
                        BeginDecision(ref hunt, hunt.WaveNumber + 1);
                    }
                    else
                    {
                        BeginUpgradeSelection(ref hunt, hunt.WaveNumber + 1);
                    }

                    break;

                case HuntPhase.BetweenWaves:
                    if (hunt.ExitRequested)
                    {
                        SetPhase(ref hunt, HuntPhase.Exited);
                        SettleHunt(ref state, ref hunt, HuntPhase.Exited);
                        break;
                    }

                    if (!hunt.ContinueRequested)
                    {
                        break;
                    }

                    var nextWave = hunt.PendingWaveNumber > 0
                        ? hunt.PendingWaveNumber
                        : hunt.WaveNumber + 1;
                    BeginUpgradeSelection(ref hunt, nextWave);
                    break;
            }
        }

        /// <summary>Начинает новую волну и заказывает генерацию её состава.</summary>
        private static void BeginWave(ref HuntState hunt, ref HuntWaveState wave, int waveNumber)
        {
            hunt.WaveNumber = waveNumber;
            hunt.Phase = HuntPhase.WaveActive;
            hunt.PhaseTimer = 0f;
            hunt.WaveGenerationPending = true;
            hunt.PendingWaveNumber = 0;
            hunt.UpgradeScreenWave = waveNumber;
            hunt.UpgradeScreensLeft = 0;
            hunt.UpgradeGenerationPending = false;
            hunt.UpgradeChoiceRequested = false;
            hunt.SelectedUpgradeIndex = UpgradeRuleDefaults.InvalidChoiceIndex;
            hunt.ContinueRequested = false;

            wave.AliveEnemies = 0;
            wave.QueuedEnemies = 0;
            wave.TotalEnemies = 0;
            wave.SpawnTimer = 0f;
        }

        /// <summary>
        /// Открывает экран выбора улучшения перед указанной волной.
        /// Пауза симуляции обеспечивается тем, что боевые системы требуют HuntCombatTag.
        /// </summary>
        private static void BeginUpgradeSelection(ref HuntState hunt, int nextWaveNumber)
        {
            hunt.Phase = HuntPhase.UpgradeSelection;
            hunt.PhaseTimer = 0f;
            hunt.WaveGenerationPending = false;
            hunt.PendingWaveNumber = nextWaveNumber;
            hunt.UpgradeScreenWave = nextWaveNumber;
            hunt.UpgradeScreensLeft = 0;
            hunt.UpgradeGenerationPending = true;
            hunt.UpgradeChoiceRequested = false;
            hunt.SelectedUpgradeIndex = UpgradeRuleDefaults.InvalidChoiceIndex;
            hunt.ContinueRequested = false;
        }

        /// <summary>
        /// Открывает следующий экран выбора за пропущенную волну отладочного старта.
        /// Целевая волна не меняется: PendingWaveNumber остаётся волной старта.
        /// </summary>
        private static void BeginNextUpgradeScreen(ref HuntState hunt)
        {
            var targetWave = hunt.PendingWaveNumber;
            var nextScreenWave = hunt.UpgradeScreenWave + 1;
            var screensLeft = hunt.UpgradeScreensLeft - 1;

            BeginUpgradeSelection(ref hunt, targetWave);
            hunt.UpgradeScreenWave = nextScreenWave;
            hunt.UpgradeScreensLeft = screensLeft;
        }

        /// <summary>
        /// Открывает экран решения между волнами: остаться в охоте или выйти.
        /// Улучшение не генерируется, пока игрок не выбрал «остаться».
        /// </summary>
        private static void BeginDecision(ref HuntState hunt, int nextWaveNumber)
        {
            hunt.Phase = HuntPhase.BetweenWaves;
            hunt.PhaseTimer = 0f;
            hunt.WaveGenerationPending = false;
            hunt.PendingWaveNumber = nextWaveNumber;
            hunt.UpgradeScreenWave = nextWaveNumber;
            hunt.UpgradeScreensLeft = 0;
            hunt.UpgradeGenerationPending = false;
            hunt.UpgradeChoiceRequested = false;
            hunt.SelectedUpgradeIndex = UpgradeRuleDefaults.InvalidChoiceIndex;
            hunt.ContinueRequested = false;
        }

        /// <summary>
        /// Запускает охоту с волны отладочного старта. Вместо мгновенных улучшений
        /// открывает по экрану выбора за каждую пропущенную волну: старт с пятой волны
        /// даёт четыре экрана, и игрок сам выбирает карточки.
        /// Возвращает false, если отладочный старт выключен и нужен обычный выбор улучшения.
        /// </summary>
        private bool TryBeginDebugWave(
            ref SystemState state,
            Entity huntEntity,
            ref HuntState hunt,
            ref HuntWaveState wave)
        {
            if (!SystemAPI.HasComponent<DebugStartWave>(huntEntity))
            {
                return false;
            }

            var startWave = SystemAPI.GetComponent<DebugStartWave>(huntEntity).Wave;
            if (startWave <= HuntDefaults.FirstWaveNumber)
            {
                return false;
            }

            startWave = math.min(startWave, hunt.TotalWaves);

            BeginUpgradeSelection(ref hunt, startWave);
            hunt.UpgradeScreenWave = HuntDefaults.FirstWaveNumber;
            hunt.UpgradeScreensLeft = startWave - HuntDefaults.FirstWaveNumber;
            return true;
        }

        /// <summary>
        /// Переносит добычу охоты в прогресс забега. Вызывается один раз при переходе
        /// в итоговую фазу; при поражении остаётся только 75% ресурсов, а «Позор племени»
        /// урезает добычу следующей охоты вдвое. Побег во время волны ставит дебафф,
        /// повторный побег с ним завершает забег изгнанием.
        /// </summary>
        private void SettleHunt(
            ref SystemState state,
            ref HuntState hunt,
            HuntPhase phase,
            bool fledDuringWave = false)
        {
            if (!SystemAPI.TryGetSingletonEntity<RunProgress>(out var runEntity))
            {
                return;
            }

            var run = SystemAPI.GetComponentRW<RunProgress>(runEntity);
            var completedHuntNumber = run.ValueRO.HuntNumber;

            if (phase == HuntPhase.Expelled)
            {
                // Изгнание: добыча и статистика не переносятся, файл слота удалит RunSaveSystem.
                run.ValueRW.ExpulsionRequested = true;
                run.ValueRW.SaveRequested = false;
                return;
            }

            var wallet = SystemAPI.TryGetSingleton<ResourceWallet>(out var collected)
                ? collected
                : default;

            var percent = phase == HuntPhase.Defeat
                ? RunRules.DefeatResourcePercent
                : RunRules.PercentScale;

            if (run.ValueRO.ShameActive)
            {
                percent = percent * RunRules.ShameResourcePercent / RunRules.PercentScale;
                hunt.ShameApplied = true;
                run.ValueRW.ShameActive = false;
            }

            if (fledDuringWave)
            {
                run.ValueRW.ShameActive = true;
            }

            run.ValueRW.Supplies += wallet.Value * percent / RunRules.PercentScale;
            run.ValueRW.Relics += wallet.RelicValue * percent / RunRules.PercentScale;
            run.ValueRW.HuntNumber = completedHuntNumber + 1;
            run.ValueRW.SaveRequested = true;

            SettleCampfire(ref state, runEntity, completedHuntNumber);

            var statistics = SystemAPI.GetComponentRW<RunStatistics>(runEntity);
            statistics.ValueRW.CompletedHunts += 1;
            statistics.ValueRW.RelicsCollected += wallet.RelicValue;

            if (phase == HuntPhase.Victory)
            {
                statistics.ValueRW.Victories += 1;
                statistics.ValueRW.BossesKilled += 1;

                var quest = SystemAPI.GetComponentRW<RunQuest>(runEntity);
                var questValue = quest.ValueRO;
                TribeQuestRules.RecordVictory(questValue.VictoryTarget, ref questValue.Progress);
                quest.ValueRW = questValue;
            }
            else if (phase == HuntPhase.Defeat)
            {
                statistics.ValueRW.Defeats += 1;
            }
        }

        /// <summary>
        /// Завершает охоту для Большого костра: уменьшает срок баффа и разыгрывает
        /// новое событие. Бросок выводится из seed улучшений текущей охоты,
        /// поэтому каждая охота даёт свой результат, а сохранение фиксирует его.
        /// </summary>
        private void SettleCampfire(ref SystemState state, Entity runEntity, int completedHuntNumber)
        {
            var hunt = SystemAPI.GetSingleton<HuntState>();
            var seed = hunt.UpgradeSeed ^ (uint)completedHuntNumber;
            var random = new Unity.Mathematics.Random(
                seed == 0u ? UpgradeRuleDefaults.FallbackSeed : seed);

            var campfire = SystemAPI.GetComponentRW<RunCampfire>(runEntity);
            var value = campfire.ValueRO;

            CampfireEventRules.AdvanceAfterHunt(
                completedHuntNumber,
                random.NextFloat(),
                random.NextFloat(),
                ref value.EventIndex,
                ref value.BuffId,
                ref value.BuffHuntsLeft);

            campfire.ValueRW = value;
        }

        private static void SetPhase(ref HuntState hunt, HuntPhase phase)
        {
            hunt.Phase = phase;
            hunt.PhaseTimer = 0f;
            hunt.WaveGenerationPending = false;
            hunt.PendingWaveNumber = 0;
            hunt.UpgradeScreenWave = 0;
            hunt.UpgradeScreensLeft = 0;
            hunt.UpgradeGenerationPending = false;
            hunt.UpgradeChoiceRequested = false;
            hunt.SelectedUpgradeIndex = UpgradeRuleDefaults.InvalidChoiceIndex;
            hunt.ContinueRequested = false;
        }

        /// <summary>
        /// Перемешивает seed со временем старта охоты. Для одного значения seed
        /// генерация остаётся воспроизводимой до следующего старта охоты.
        /// </summary>
        private static uint RollSeed(uint previousSeed, double elapsedSeconds)
        {
            var timeBits = (uint)(elapsedSeconds * UpgradeRuleDefaults.SeedTimeScale);
            var seed = previousSeed ^ timeBits;
            var random = new Unity.Mathematics.Random(seed == 0u ? UpgradeRuleDefaults.FallbackSeed : seed);
            var rolled = random.NextUInt();

            if (rolled == 0u)
            {
                return UpgradeRuleDefaults.FallbackSeed;
            }

            if (rolled == previousSeed)
            {
                rolled = previousSeed + UpgradeRuleDefaults.FallbackSeed;
                if (rolled == 0u)
                {
                    return UpgradeRuleDefaults.FallbackSeed;
                }
            }

            return rolled;
        }

        /// <summary>
        /// Включает боевые системы только на время активной волны.
        /// Тег живёт на сущности состояния охоты, поэтому системы видят его через RequireForUpdate.
        /// </summary>
        private void ApplyCombatGate(
            ref SystemState state,
            ref EntityCommandBuffer ecb,
            Entity huntEntity,
            HuntPhase phase)
        {
            var hasTag = SystemAPI.HasComponent<HuntCombatTag>(huntEntity);

            if (phase == HuntPhase.WaveActive)
            {
                if (!hasTag)
                {
                    ecb.AddComponent<HuntCombatTag>(huntEntity);
                }

                return;
            }

            if (hasTag)
            {
                ecb.RemoveComponent<HuntCombatTag>(huntEntity);
            }
        }

        /// <summary>
        /// Применяет выбранное улучшение к компонентам игрока.
        /// Возвращает false, если выбор или игрок недоступны: тогда фаза остаётся прежней.
        /// </summary>
        private bool ApplyUpgrade(ref SystemState state, Entity huntEntity, int selectedIndex)
        {
            if (_anyPlayerQuery.IsEmptyIgnoreFilter || !SystemAPI.HasBuffer<UpgradeChoices>(huntEntity))
            {
                return false;
            }

            var choices = SystemAPI.GetBuffer<UpgradeChoices>(huntEntity);
            if (selectedIndex < 0 || selectedIndex >= choices.Length)
            {
                return false;
            }

            var player = _anyPlayerQuery.GetSingletonEntity();
            ApplyUpgradeId(ref state, player, choices[selectedIndex].Id);

            return true;
        }

        /// <summary>Применяет одно улучшение к характеристикам игрока.</summary>
        private void ApplyUpgradeId(ref SystemState state, Entity player, UpgradeId id)
        {
            var health = SystemAPI.GetComponentRW<Health>(player);
            var attack = SystemAPI.GetComponentRW<AttackStats>(player);
            var moveSpeed = SystemAPI.GetComponentRW<MoveSpeed>(player);
            var ability = SystemAPI.GetComponentRW<Ability>(player);

            var stats = new PlayerStats
            {
                MaxHealth = health.ValueRO.Max,
                Damage = attack.ValueRO.Damage,
                AttackCooldown = attack.ValueRO.Cooldown,
                MoveSpeed = moveSpeed.ValueRO.Value,
                AbilityCooldown = ability.ValueRO.Cooldown,
                SplashRadius = attack.ValueRO.Radius
            };

            var healed = UpgradeEffects.Apply(id, ref stats);
            var currentHealth = health.ValueRO.Current;

            health.ValueRW.Max = stats.MaxHealth;
            health.ValueRW.Current = math.min(currentHealth + healed, stats.MaxHealth);

            attack.ValueRW.Damage = stats.Damage;
            attack.ValueRW.Cooldown = stats.AttackCooldown;
            attack.ValueRW.Radius = stats.SplashRadius;

            moveSpeed.ValueRW.Value = stats.MoveSpeed;
            ability.ValueRW.Cooldown = stats.AbilityCooldown;
        }

        /// <summary>
        /// Возвращает охоту в исходное состояние: убирает всё, что создали волны,
        /// сбрасывает улучшения, лечит и переносит игрока в центр, обнуляет кошелёк.
        /// </summary>
        private void Restart(
            ref SystemState state,
            ref EntityCommandBuffer ecb,
            Entity huntEntity,
            ref HuntState hunt,
            ref HuntWaveState wave)
        {
            DestroyAll(ref ecb, _waveEnemyQuery);
            DestroyAll(ref ecb, _projectileQuery);
            DestroyAll(ref ecb, _pickupQuery);

            ResetPlayer(ref state, ref ecb);

            if (!_walletQuery.IsEmptyIgnoreFilter)
            {
                var wallet = SystemAPI.GetComponentRW<ResourceWallet>(_walletQuery.GetSingletonEntity());
                wallet.ValueRW.Value = 0;
                wallet.ValueRW.RelicValue = 0;
            }

            if (SystemAPI.TryGetSingletonBuffer<DamageRequests>(out var requests))
            {
                requests.Clear();
            }

            // События ударов прошлой охоты не должны доживать до новой.
            if (SystemAPI.TryGetSingletonBuffer<MeleeAttackEffects>(out var meleeEffects))
            {
                meleeEffects.Clear();
            }

            if (SystemAPI.HasBuffer<UpgradeChoices>(huntEntity))
            {
                SystemAPI.GetBuffer<UpgradeChoices>(huntEntity).Clear();
            }

            hunt.StartRequested = false;
            hunt.ExitRequested = false;
            hunt.FledDuringWave = false;
            hunt.ShameApplied = false;

            // Рестарт возвращает к первой волне, но сначала снова предлагает улучшение.
            // Отладочный старт сохраняется и после рестарта: тестировать нужную волну можно повторно.
            hunt.WaveNumber = 0;
            hunt.PhaseTimer = 0f;
            hunt.UpgradeSeed = RollSeed(hunt.UpgradeSeed, SystemAPI.Time.ElapsedTime);
            wave.AliveEnemies = 0;
            wave.QueuedEnemies = 0;
            wave.TotalEnemies = 0;
            wave.SpawnTimer = 0f;

            if (!TryBeginDebugWave(ref state, huntEntity, ref hunt, ref wave))
            {
                BeginUpgradeSelection(ref hunt, HuntDefaults.FirstWaveNumber);
            }
        }

        /// <summary>Ставит в ECB удаление всех сущностей запроса.</summary>
        private static void DestroyAll(ref EntityCommandBuffer ecb, EntityQuery query)
        {
            var entities = query.ToEntityArray(Allocator.Temp);
            ecb.DestroyEntity(entities);
            entities.Dispose();
        }

        /// <summary>Возвращает игрока к базовым характеристикам в центре арены.</summary>
        private void ResetPlayer(ref SystemState state, ref EntityCommandBuffer ecb)
        {
            if (_anyPlayerQuery.IsEmptyIgnoreFilter)
            {
                return;
            }

            var player = _anyPlayerQuery.GetSingletonEntity();

            var health = SystemAPI.GetComponentRW<Health>(player);
            var attack = SystemAPI.GetComponentRW<AttackStats>(player);
            var ability = SystemAPI.GetComponentRW<Ability>(player);

            if (SystemAPI.HasComponent<PlayerBaseStats>(player))
            {
                var baseStats = SystemAPI.GetComponent<PlayerBaseStats>(player);

                health.ValueRW.Max = baseStats.MaxHealth;
                health.ValueRW.Current = baseStats.MaxHealth;

                attack.ValueRW.Damage = baseStats.Damage;
                attack.ValueRW.Cooldown = baseStats.AttackCooldown;
                attack.ValueRW.Radius = baseStats.SplashRadius;

                ability.ValueRW.Cooldown = baseStats.AbilityCooldown;

                SystemAPI.GetComponentRW<MoveSpeed>(player).ValueRW.Value = baseStats.MoveSpeed;
            }
            else
            {
                health.ValueRW.Current = health.ValueRO.Max;
            }

            attack.ValueRW.Remaining = 0f;
            ability.ValueRW.Remaining = 0f;

            var transform = SystemAPI.GetComponentRW<LocalTransform>(player);
            transform.ValueRW.Position = float3.zero;

            var input = SystemAPI.GetComponentRW<PlayerInput>(player);
            input.ValueRW = default;

            if (SystemAPI.HasComponent<HitFlash>(player))
            {
                SystemAPI.GetComponentRW<HitFlash>(player).ValueRW.Timer = 0f;
            }

            if (SystemAPI.HasComponent<DeadTag>(player))
            {
                ecb.RemoveComponent<DeadTag>(player);
            }
        }
    }
}
