using Hunter.Core;
using Hunter.Gameplay.Components;
using NUnit.Framework;
using Unity.Entities;
using Unity.Mathematics;
using Unity.Transforms;
using UnityEngine;

namespace Hunter.Tests.PlayMode
{
    /// <summary>
    /// PlayMode-проверки полного игрового цикла на изолированном ECS-мире:
    /// бой, дроп, подбор, волны, босс и рестарт охоты.
    /// </summary>
    public sealed class GameplaySystemsTests
    {
        private const float Tolerance = 0.001f;
        private const float HalfBossHealthRatio = 0.5f;
        private const float MeleePositionX = 1f;
        private const float BossPositionX = 3f;
        private const float FarPlayerPositionX = 10f;
        private const float DropEnemyPositionX = -4f;
        private const float PickupPositionX = 0.2f;
        private const int PickupValue = 5;
        private const float HealPickupDamage = 40f;
        private const float LethalHealth = 1f;
        private const float LowHealthRatio = 0.25f;
        private const int DebugWave = 5;
        private const int FramesForCombat = 3;
        private const int WalletSupplies = 10;
        private const int WalletRelics = 4;

        private HunterTestWorld _scenario;
        private bool _previousRunInBackground;

        [SetUp]
        public void SetUp()
        {
            _previousRunInBackground = Application.runInBackground;
            Application.runInBackground = true;
            _scenario = new HunterTestWorld();
        }

        [TearDown]
        public void TearDown()
        {
            _scenario.Dispose();
            _scenario = null;
            Application.runInBackground = _previousRunInBackground;
        }

        [Test]
        public void DamageSystem_AppliesArmorReduction()
        {
            var target = _scenario.CreateDamageTarget(100f, 0.5f);
            _scenario.AddDamageRequest(target, 20f);

            _scenario.Step();

            var health = _scenario.EntityManager.GetComponentData<Health>(target);
            var expected = 100f - CombatMath.ComputeDamage(20f, 0.5f);
            Assert.That(health.Current, Is.EqualTo(expected).Within(Tolerance));
        }

        [Test]
        public void DamageSystem_MarksEntityDead()
        {
            var target = _scenario.CreateDamageTarget(10f, 0f);
            _scenario.AddDamageRequest(target, 50f);

            _scenario.Step();

            var health = _scenario.EntityManager.GetComponentData<Health>(target);
            Assert.That(health.Current, Is.Zero.Within(Tolerance));
            Assert.That(_scenario.EntityManager.HasComponent<DeadTag>(target), Is.True);
        }

        [Test]
        public void EnemyMelee_AttacksPlayer()
        {
            _scenario.SetHuntPhase(HuntPhase.WaveActive);
            _scenario.CreateEnemy(EnemyId.SnowBeast, new float2(MeleePositionX, 0f), false);

            _scenario.Step(FramesForCombat);

            var health = _scenario.GetPlayerHealth();
            var damage = CombatMath.ComputeDamage(SnowBeastDefaults.Damage, BerserkDefaults.Armor);
            Assert.That(health.Current, Is.EqualTo(BerserkDefaults.MaxHealth - damage).Within(Tolerance));
        }

        [Test]
        public void Projectile_HitsPlayerAndDisappears()
        {
            _scenario.SetHuntPhase(HuntPhase.WaveActive);

            var entityManager = _scenario.EntityManager;
            var projectile = entityManager.CreateEntity();
            entityManager.AddComponentData(projectile, new ProjectileTag());
            entityManager.AddComponentData(projectile, new Projectile
            {
                Damage = NorthernShooterDefaults.Damage,
                Speed = NorthernShooterDefaults.ProjectileSpeed,
                Lifetime = NorthernShooterDefaults.ProjectileLifetime,
                Remaining = NorthernShooterDefaults.ProjectileLifetime,
                HitRadius = NorthernShooterDefaults.ProjectileRadius,
                Direction = new float2(-1f, 0f),
                Owner = Entity.Null
            });
            entityManager.AddComponentData(projectile, new CollisionRadius
            {
                Value = NorthernShooterDefaults.ProjectileRadius
            });
            entityManager.AddComponentData(
                projectile,
                LocalTransform.FromPosition(new float3(0.5f, 0f, 0f)));

            _scenario.Step(FramesForCombat);

            var health = _scenario.GetPlayerHealth();
            var damage = CombatMath.ComputeDamage(NorthernShooterDefaults.Damage, BerserkDefaults.Armor);
            Assert.That(health.Current, Is.EqualTo(BerserkDefaults.MaxHealth - damage).Within(Tolerance));
            Assert.That(_scenario.CountEntities<ProjectileTag>(), Is.Zero);
        }

        [Test]
        public void DeadEnemy_DropsResource()
        {
            _scenario.SetPlayerPosition(new float2(FarPlayerPositionX, 0f));
            var enemy = _scenario.CreateEnemy(EnemyId.SnowBeast, new float2(DropEnemyPositionX, 0f), false);

            _scenario.EntityManager.AddComponent<DeadTag>(enemy);
            _scenario.Step();

            Assert.That(_scenario.EntityManager.Exists(enemy), Is.False);
            Assert.That(_scenario.CountEntities<ResourceDrop>(), Is.EqualTo(SnowBeastDefaults.DropAmount));
            Assert.That(_scenario.CountEntities<HealDrop>(), Is.LessThanOrEqualTo(1));
            Assert.That(_scenario.GetWallet(), Is.Zero);
        }

        [Test]
        public void Pickup_AddsToWallet()
        {
            var entityManager = _scenario.EntityManager;
            var pickup = entityManager.CreateEntity();
            entityManager.AddComponentData(pickup, new PickupTag());
            entityManager.AddComponentData(pickup, new ResourceDrop { Value = PickupValue });
            entityManager.AddComponentData(pickup, new CollisionRadius { Value = PickupDefaults.CollisionRadius });
            entityManager.AddComponentData(
                pickup,
                LocalTransform.FromPosition(new float3(PickupPositionX, 0f, 0f)));

            _scenario.Step();

            Assert.That(_scenario.GetWallet(), Is.EqualTo(PickupValue * PickupDefaults.Value));
            Assert.That(entityManager.Exists(pickup), Is.False);
        }

        [Test]
        public void HealPickup_RestoresPlayerHealth()
        {
            var entityManager = _scenario.EntityManager;
            _scenario.SetPlayerHealth(BerserkDefaults.MaxHealth - HealPickupDamage);
            var pickup = CreateHealPickup(PickupPositionX);

            _scenario.Step();

            var expected = BerserkDefaults.MaxHealth - HealPickupDamage + PickupDefaults.HealAmount;
            Assert.That(_scenario.GetPlayerHealth().Current, Is.EqualTo(expected).Within(Tolerance));
            Assert.That(entityManager.Exists(pickup), Is.False);
            Assert.That(_scenario.GetWallet(), Is.Zero);
        }

        [Test]
        public void HealPickup_DoesNotExceedMaxHealth()
        {
            _scenario.SetPlayerHealth(BerserkDefaults.MaxHealth);
            CreateHealPickup(PickupPositionX);

            _scenario.Step();

            Assert.That(_scenario.GetPlayerHealth().Current, Is.EqualTo(BerserkDefaults.MaxHealth).Within(Tolerance));
            Assert.That(_scenario.CountEntities<HealDrop>(), Is.Zero);
        }

        [Test]
        public void WaveEnd_CollectsRemainingPickups()
        {
            _scenario.SetHuntPhase(HuntPhase.WaveActive, HuntDefaults.FirstWaveNumber, totalEnemies: 1);
            _scenario.SetPlayerPosition(new float2(FarPlayerPositionX, 0f));
            _scenario.SetPlayerHealth(BerserkDefaults.MaxHealth - HealPickupDamage);
            var resource = CreateResourcePickup(DropEnemyPositionX);
            var heal = CreateHealPickup(DropEnemyPositionX);

            _scenario.Step();

            var expectedHealth = BerserkDefaults.MaxHealth - HealPickupDamage + PickupDefaults.HealAmount;
            Assert.That(_scenario.GetWallet(), Is.EqualTo(PickupValue * PickupDefaults.Value));
            Assert.That(_scenario.GetPlayerHealth().Current, Is.EqualTo(expectedHealth).Within(Tolerance));
            Assert.That(_scenario.EntityManager.Exists(resource), Is.False);
            Assert.That(_scenario.EntityManager.Exists(heal), Is.False);
        }

        [Test]
        public void ActiveWave_KeepsDistantPickupsOnArena()
        {
            _scenario.SetHuntPhase(HuntPhase.WaveActive, HuntDefaults.FirstWaveNumber, totalEnemies: 1);
            _scenario.SetPlayerPosition(new float2(FarPlayerPositionX, 0f));
            _scenario.CreateEnemy(EnemyId.SnowBeast, new float2(MeleePositionX, 0f), true);
            var pickup = CreateResourcePickup(DropEnemyPositionX);

            _scenario.Step();

            Assert.That(_scenario.GetWallet(), Is.Zero);
            Assert.That(_scenario.EntityManager.Exists(pickup), Is.True);
        }

        [Test]
        public void WaveClear_SwitchesToCleared()
        {
            _scenario.SetHuntPhase(HuntPhase.WaveActive, HuntDefaults.FirstWaveNumber, totalEnemies: 2);

            _scenario.Step();

            var hunt = _scenario.GetHunt();
            Assert.That(hunt.Phase, Is.EqualTo(HuntPhase.WaveCleared));
            Assert.That(hunt.PhaseTimer, Is.GreaterThan(0f));
        }

        [Test]
        public void PlayerDeath_SwitchesToDefeat()
        {
            _scenario.SetHuntPhase(HuntPhase.WaveActive, HuntDefaults.FirstWaveNumber);
            _scenario.EntityManager.AddComponent<DeadTag>(_scenario.PlayerEntity);

            _scenario.Step();

            Assert.That(_scenario.GetHunt().Phase, Is.EqualTo(HuntPhase.Defeat));
        }

        [Test]
        public void LastWaveCompletion_SwitchesToVictory()
        {
            _scenario.SetHuntPhase(HuntPhase.WaveCleared, HuntDefaults.TotalWaves);

            _scenario.Step();

            Assert.That(_scenario.GetHunt().Phase, Is.EqualTo(HuntPhase.Victory));
        }

        [Test]
        public void BossSecondPhase_SummonsMinions()
        {
            _scenario.SetHuntPhase(HuntPhase.WaveActive, HuntDefaults.TotalWaves, totalEnemies: 1);
            var boss = _scenario.CreateEnemy(EnemyId.Boss, new float2(BossPositionX, 0f), true);

            var health = _scenario.EntityManager.GetComponentData<Health>(boss);
            health.Current = health.Max * HalfBossHealthRatio;
            _scenario.EntityManager.SetComponentData(boss, health);

            _scenario.Step();

            var bossState = _scenario.EntityManager.GetComponentData<BossState>(boss);
            Assert.That(bossState.Phase, Is.EqualTo(BossDefaults.SecondPhase));
            Assert.That(bossState.SummonDone, Is.True);

            var wave = _scenario.GetWave();
            Assert.That(wave.TotalEnemies, Is.EqualTo(1 + BossDefaults.SummonCount));
            Assert.That(_scenario.CountEntities<WaveEnemyTag>(), Is.EqualTo(1 + BossDefaults.SummonCount));

            var speed = _scenario.EntityManager.GetComponentData<MoveSpeed>(boss).Value;
            var expectedSpeed = BossDefaults.MoveSpeed * BossDefaults.Phase2MoveSpeedMultiplier;
            Assert.That(speed, Is.EqualTo(expectedSpeed).Within(Tolerance));
        }

        [Test]
        public void PlayerAttack_KillsEnemy()
        {
            _scenario.SetHuntPhase(HuntPhase.WaveActive);
            var enemy = _scenario.CreateEnemy(EnemyId.SnowBeast, new float2(MeleePositionX, 0f), false);

            var health = _scenario.EntityManager.GetComponentData<Health>(enemy);
            health.Current = LethalHealth;
            _scenario.EntityManager.SetComponentData(enemy, health);
            _scenario.SetPlayerInput(new PlayerInput
            {
                Aim = new float2(MeleePositionX, 0f),
                AttackHeld = true
            });

            _scenario.Step(FramesForCombat);

            Assert.That(_scenario.EntityManager.Exists(enemy), Is.False);
        }

        [Test]
        public void PlayerAutoAttack_KillsEnemyWithoutInput()
        {
            _scenario.SetHuntPhase(HuntPhase.WaveActive);
            var enemy = _scenario.CreateEnemy(EnemyId.SnowBeast, new float2(MeleePositionX, 0f), false);

            var health = _scenario.EntityManager.GetComponentData<Health>(enemy);
            health.Current = LethalHealth;
            _scenario.EntityManager.SetComponentData(enemy, health);
            _scenario.SetPlayerInput(new PlayerInput { AutoAttack = true });

            _scenario.Step(FramesForCombat);

            Assert.That(_scenario.EntityManager.Exists(enemy), Is.False);
        }

        [Test]
        public void PlayerIdle_DoesNotAttackEnemy()
        {
            _scenario.SetHuntPhase(HuntPhase.WaveActive);
            var enemy = _scenario.CreateEnemy(EnemyId.SnowBeast, new float2(MeleePositionX, 0f), false);

            var health = _scenario.EntityManager.GetComponentData<Health>(enemy);
            health.Current = LethalHealth;
            _scenario.EntityManager.SetComponentData(enemy, health);
            _scenario.SetPlayerInput(new PlayerInput
            {
                Aim = new float2(MeleePositionX, 0f)
            });

            _scenario.Step(FramesForCombat);

            Assert.That(_scenario.EntityManager.Exists(enemy), Is.True);
        }

        [Test]
        public void StartRequested_OpensUpgradeSelection()
        {
            _scenario.SetStartRequested(true);

            _scenario.Step();

            var hunt = _scenario.GetHunt();
            Assert.That(hunt.Phase, Is.EqualTo(HuntPhase.UpgradeSelection));
            Assert.That(hunt.PendingWaveNumber, Is.EqualTo(HuntDefaults.FirstWaveNumber));

            var choices = _scenario.EntityManager.GetBuffer<UpgradeChoices>(_scenario.HuntEntity);
            Assert.That(choices.Length, Is.EqualTo(UpgradeRuleDefaults.ChoiceCount));
        }

        [Test]
        public void DebugStart_OpensUpgradeScreenForEachSkippedWave()
        {
            _scenario.EntityManager.AddComponentData(
                _scenario.HuntEntity,
                new DebugStartWave { Wave = DebugWave });
            _scenario.SetStartRequested(true);

            _scenario.Step();

            var hunt = _scenario.GetHunt();
            Assert.That(hunt.Phase, Is.EqualTo(HuntPhase.UpgradeSelection));
            Assert.That(hunt.PendingWaveNumber, Is.EqualTo(DebugWave));
            Assert.That(hunt.UpgradeScreensLeft, Is.EqualTo(DebugWave - HuntDefaults.FirstWaveNumber));
            Assert.That(hunt.UpgradeScreenWave, Is.EqualTo(HuntDefaults.FirstWaveNumber));

            var choices = _scenario.EntityManager.GetBuffer<UpgradeChoices>(_scenario.HuntEntity);
            Assert.That(choices.Length, Is.EqualTo(UpgradeRuleDefaults.ChoiceCount));
        }

        [Test]
        public void DebugStart_ChainedChoices_StartChosenWave()
        {
            _scenario.EntityManager.AddComponentData(
                _scenario.HuntEntity,
                new DebugStartWave { Wave = DebugWave });
            var before = GetPlayerStats();
            _scenario.SetStartRequested(true);
            _scenario.Step();

            var screens = DebugWave - HuntDefaults.FirstWaveNumber;
            for (var screen = HuntDefaults.FirstWaveNumber; screen < screens; screen++)
            {
                _scenario.SetUpgradeChoice(0);
                _scenario.Step();

                var chainedHunt = _scenario.GetHunt();
                Assert.That(chainedHunt.Phase, Is.EqualTo(HuntPhase.UpgradeSelection));
                Assert.That(chainedHunt.PendingWaveNumber, Is.EqualTo(DebugWave));
                Assert.That(chainedHunt.UpgradeScreenWave, Is.EqualTo(screen + 1));
                Assert.That(chainedHunt.UpgradeScreensLeft, Is.EqualTo(screens - screen));
            }

            _scenario.SetUpgradeChoice(0);
            _scenario.Step();

            var hunt = _scenario.GetHunt();
            Assert.That(hunt.Phase, Is.EqualTo(HuntPhase.WaveActive));
            Assert.That(hunt.WaveNumber, Is.EqualTo(DebugWave));
            Assert.That(hunt.UpgradeScreensLeft, Is.Zero);

            var after = GetPlayerStats();
            Assert.That(
                HasUpgradeImpact(before, after),
                Is.True,
                "Улучшения, выбранные на экранах отладочного старта, должны примениться к игроку");
        }

        [Test]
        public void Restart_ResetsHunt()
        {
            _scenario.SetHuntPhase(HuntPhase.Defeat, 3);
            _scenario.SetWallet(PickupValue);
            _scenario.SetPlayerHealth(20f);
            _scenario.SetPlayerPosition(new float2(2f, 2f));
            var enemy = _scenario.CreateEnemy(EnemyId.SnowBeast, new float2(6f, 0f), true);
            _scenario.SetRestartRequested(true);

            _scenario.Step();

            var hunt = _scenario.GetHunt();
            Assert.That(hunt.Phase, Is.EqualTo(HuntPhase.UpgradeSelection));
            Assert.That(hunt.PendingWaveNumber, Is.EqualTo(HuntDefaults.FirstWaveNumber));

            Assert.That(_scenario.GetWallet(), Is.Zero);
            Assert.That(_scenario.EntityManager.Exists(enemy), Is.False);

            var health = _scenario.GetPlayerHealth();
            Assert.That(health.Max, Is.EqualTo(BerserkDefaults.MaxHealth).Within(Tolerance));
            Assert.That(health.Current, Is.EqualTo(BerserkDefaults.MaxHealth).Within(Tolerance));

            var position = _scenario.GetPlayerPosition();
            Assert.That(position.x, Is.Zero.Within(Tolerance));
            Assert.That(position.y, Is.Zero.Within(Tolerance));

            var choices = _scenario.EntityManager.GetBuffer<UpgradeChoices>(_scenario.HuntEntity);
            Assert.That(choices.Length, Is.EqualTo(UpgradeRuleDefaults.ChoiceCount));
        }

        [Test]
        public void WaveCleared_OpensDecisionBeforeSecondWave()
        {
            _scenario.SetHuntPhase(HuntPhase.WaveCleared, HuntDefaults.FirstWaveNumber);

            _scenario.Step();

            var hunt = _scenario.GetHunt();
            Assert.That(hunt.Phase, Is.EqualTo(HuntPhase.BetweenWaves));
            Assert.That(hunt.PendingWaveNumber, Is.EqualTo(HuntDefaults.DecisionMinWave));
        }

        [Test]
        public void DecisionContinue_OpensUpgradeSelection()
        {
            _scenario.SetHuntPhase(HuntPhase.BetweenWaves, HuntDefaults.FirstWaveNumber);
            _scenario.SetContinueRequested(true);

            _scenario.Step();

            var hunt = _scenario.GetHunt();
            Assert.That(hunt.Phase, Is.EqualTo(HuntPhase.UpgradeSelection));
            Assert.That(hunt.PendingWaveNumber, Is.EqualTo(HuntDefaults.DecisionMinWave));

            var choices = _scenario.EntityManager.GetBuffer<UpgradeChoices>(_scenario.HuntEntity);
            Assert.That(choices.Length, Is.EqualTo(UpgradeRuleDefaults.ChoiceCount));
        }

        [Test]
        public void DecisionExit_EndsHunt()
        {
            _scenario.SetHuntPhase(HuntPhase.BetweenWaves, HuntDefaults.DecisionMinWave);
            _scenario.SetExitRequested(true);

            _scenario.Step();

            Assert.That(_scenario.GetHunt().Phase, Is.EqualTo(HuntPhase.Exited));
        }

        [Test]
        public void EscapeDuringWave_OpensEscapeConfirmAndPausesCombat()
        {
            _scenario.SetHuntPhase(HuntPhase.WaveActive, HuntDefaults.FirstWaveNumber, totalEnemies: 1);
            _scenario.SetExitRequested(true);

            _scenario.Step();

            var hunt = _scenario.GetHunt();
            Assert.That(hunt.Phase, Is.EqualTo(HuntPhase.EscapeConfirm));
            Assert.That(_scenario.EntityManager.HasComponent<HuntCombatTag>(_scenario.HuntEntity), Is.False);
        }

        [Test]
        public void EscapeConfirmStay_ResumesWave()
        {
            _scenario.SetHuntPhase(HuntPhase.EscapeConfirm, HuntDefaults.FirstWaveNumber, totalEnemies: 1);
            _scenario.CreateEnemy(EnemyId.SnowBeast, new float2(FarPlayerPositionX, 0f), true);
            _scenario.SetContinueRequested(true);

            _scenario.Step();

            var hunt = _scenario.GetHunt();
            Assert.That(hunt.Phase, Is.EqualTo(HuntPhase.WaveActive));
            Assert.That(_scenario.EntityManager.HasComponent<HuntCombatTag>(_scenario.HuntEntity), Is.True);
        }

        [Test]
        public void EscapeConfirmExit_ExitsWithShame()
        {
            var run = _scenario.CreateRunProgress();
            _scenario.SetWallet(WalletSupplies, WalletRelics);
            _scenario.SetHuntPhase(HuntPhase.EscapeConfirm, HuntDefaults.FirstWaveNumber, totalEnemies: 1);
            _scenario.SetExitRequested(true);

            _scenario.Step();

            var hunt = _scenario.GetHunt();
            Assert.That(hunt.Phase, Is.EqualTo(HuntPhase.Exited));
            Assert.That(hunt.FledDuringWave, Is.True);

            var progress = _scenario.GetRunProgress(run);
            Assert.That(progress.ShameActive, Is.True);
            Assert.That(progress.ExpulsionRequested, Is.False);
            Assert.That(progress.SaveRequested, Is.True);
            Assert.That(progress.Supplies, Is.EqualTo(WalletSupplies));
            Assert.That(progress.Relics, Is.EqualTo(WalletRelics));
        }

        [Test]
        public void ShameActive_HalvesNextHuntLoot()
        {
            var run = _scenario.CreateRunProgress(shameActive: true);
            _scenario.SetWallet(WalletSupplies, WalletRelics);
            _scenario.SetHuntPhase(HuntPhase.WaveCleared, HuntDefaults.TotalWaves);

            _scenario.Step();

            var hunt = _scenario.GetHunt();
            Assert.That(hunt.Phase, Is.EqualTo(HuntPhase.Victory));
            Assert.That(hunt.ShameApplied, Is.True);

            var progress = _scenario.GetRunProgress(run);
            Assert.That(progress.ShameActive, Is.False);
            Assert.That(progress.Supplies, Is.EqualTo(WalletSupplies / 2));
            Assert.That(progress.Relics, Is.EqualTo(WalletRelics / 2));
        }

        [Test]
        public void ShameEscape_ExpelsHunter()
        {
            var run = _scenario.CreateRunProgress(shameActive: true);
            _scenario.SetHuntPhase(HuntPhase.EscapeConfirm, HuntDefaults.FirstWaveNumber, totalEnemies: 1);
            _scenario.SetExitRequested(true);

            _scenario.Step();

            Assert.That(_scenario.GetHunt().Phase, Is.EqualTo(HuntPhase.Expelled));

            var progress = _scenario.GetRunProgress(run);
            Assert.That(progress.ExpulsionRequested, Is.True);
            Assert.That(progress.SaveRequested, Is.False);
        }

        [Test]
        public void PlayerAttack_QueuesMeleeEffect()
        {
            _scenario.SetHuntPhase(HuntPhase.WaveActive);
            _scenario.CreateEnemy(EnemyId.SnowBeast, new float2(MeleePositionX, 0f), false);
            _scenario.SetPlayerInput(new PlayerInput
            {
                Aim = new float2(MeleePositionX, 0f),
                AttackHeld = true
            });

            _scenario.Step(FramesForCombat);

            var effects = _scenario.EntityManager.GetBuffer<MeleeAttackEffects>(_scenario.MeleeEffectsEntity);
            Assert.That(effects.Length, Is.GreaterThan(0));

            var effect = effects[0];
            Assert.That(effect.Owner, Is.EqualTo(MeleeEffectOwner.Player));
            Assert.That(effect.Radius, Is.EqualTo(BerserkDefaults.SplashRadius).Within(Tolerance));
            Assert.That(effect.Position.x, Is.EqualTo(MeleePositionX).Within(Tolerance));
        }

        [Test]
        public void PlayerAttack_LowHealthShortensCooldown()
        {
            _scenario.SetHuntPhase(HuntPhase.WaveActive);
            _scenario.CreateEnemy(EnemyId.SnowBeast, new float2(MeleePositionX, 0f), false);
            _scenario.SetPlayerHealth(BerserkDefaults.MaxHealth * LowHealthRatio);
            _scenario.SetPlayerInput(new PlayerInput
            {
                Aim = new float2(MeleePositionX, 0f),
                AttackHeld = true
            });

            _scenario.Step();

            var attack = _scenario.EntityManager.GetComponentData<AttackStats>(_scenario.PlayerEntity);
            // Врагом нанесён урон в этом же кадре, поэтому множитель считаем от здоровья до шага.
            var expectedCooldown = attack.Cooldown /
                                   CombatMath.BerserkAttackSpeedMultiplier(LowHealthRatio);

            Assert.That(attack.Remaining, Is.EqualTo(expectedCooldown).Within(Tolerance));
            Assert.That(attack.Remaining, Is.LessThan(attack.Cooldown));
        }

        [Test]
        public void PlayerAttack_LowHealthKeepsMinimumCooldown()
        {
            _scenario.SetHuntPhase(HuntPhase.WaveActive);
            _scenario.CreateEnemy(EnemyId.SnowBeast, new float2(MeleePositionX, 0f), false);

            var entityManager = _scenario.EntityManager;
            var player = _scenario.PlayerEntity;
            var attack = entityManager.GetComponentData<AttackStats>(player);
            attack.Cooldown = UpgradeRuleDefaults.MinAttackCooldown;
            entityManager.SetComponentData(player, attack);

            _scenario.SetPlayerHealth(BerserkDefaults.MaxHealth * LowHealthRatio);
            _scenario.SetPlayerInput(new PlayerInput
            {
                Aim = new float2(MeleePositionX, 0f),
                AttackHeld = true
            });

            _scenario.Step();

            attack = entityManager.GetComponentData<AttackStats>(player);
            Assert.That(attack.Remaining, Is.EqualTo(UpgradeRuleDefaults.MinAttackCooldown).Within(Tolerance));
        }

        /// <summary>Снимок характеристик игрока для проверки отладочных улучшений.</summary>
        private PlayerStats GetPlayerStats()
        {
            var entityManager = _scenario.EntityManager;
            var player = _scenario.PlayerEntity;
            var health = entityManager.GetComponentData<Health>(player);
            var attack = entityManager.GetComponentData<AttackStats>(player);
            var ability = entityManager.GetComponentData<Ability>(player);
            var moveSpeed = entityManager.GetComponentData<MoveSpeed>(player);

            return new PlayerStats
            {
                MaxHealth = health.Max,
                Damage = attack.Damage,
                AttackCooldown = attack.Cooldown,
                MoveSpeed = moveSpeed.Value,
                AbilityCooldown = ability.Cooldown,
                SplashRadius = attack.Radius
            };
        }

        /// <summary>Хотя бы одна характеристика изменилась в сторону улучшения.</summary>
        private static bool HasUpgradeImpact(in PlayerStats before, in PlayerStats after)
        {
            return after.MaxHealth > before.MaxHealth ||
                   after.Damage > before.Damage ||
                   after.AttackCooldown < before.AttackCooldown ||
                   after.MoveSpeed > before.MoveSpeed ||
                   after.AbilityCooldown < before.AbilityCooldown ||
                   after.SplashRadius > before.SplashRadius;
        }

        /// <summary>Создаёт предмет с Припасами в указанной точке и возвращает его сущность.</summary>
        private Entity CreateResourcePickup(float positionX)
        {
            var entityManager = _scenario.EntityManager;
            var pickup = entityManager.CreateEntity();
            entityManager.AddComponentData(pickup, new PickupTag());
            entityManager.AddComponentData(pickup, new ResourceDrop { Value = PickupValue });
            entityManager.AddComponentData(pickup, new CollisionRadius { Value = PickupDefaults.CollisionRadius });
            entityManager.AddComponentData(
                pickup,
                LocalTransform.FromPosition(new float3(positionX, 0f, 0f)));
            return pickup;
        }

        /// <summary>Создаёт лечебный предмет рядом с игроком и возвращает его сущность.</summary>
        private Entity CreateHealPickup(float positionX)
        {
            var entityManager = _scenario.EntityManager;
            var pickup = entityManager.CreateEntity();
            entityManager.AddComponentData(pickup, new PickupTag());
            entityManager.AddComponentData(pickup, new HealDrop { Amount = PickupDefaults.HealAmount });
            entityManager.AddComponentData(pickup, new CollisionRadius { Value = PickupDefaults.CollisionRadius });
            entityManager.AddComponentData(
                pickup,
                LocalTransform.FromPosition(new float3(positionX, 0f, 0f)));
            return pickup;
        }
    }
}
