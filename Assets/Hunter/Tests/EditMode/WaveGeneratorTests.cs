using Hunter.Core;
using NUnit.Framework;
using Unity.Collections;

namespace Hunter.Tests.EditMode
{
    /// <summary>
    /// Проверки генератора волн: сумма опасности, пул врагов и боссовая волна.
    /// </summary>
    public sealed class WaveGeneratorTests
    {
        private const uint FirstSeed = 1u;
        private const uint SeedCount = 32u;
        private const int NoBossWavesCount = 4;

        [Test]
        public void DangerForWave_UsesCoefficient()
        {
            for (var wave = HuntDefaults.FirstWaveNumber; wave <= HuntDefaults.TotalWaves; wave++)
            {
                Assert.That(
                    WaveGenerator.DangerForWave(wave),
                    Is.EqualTo(HuntDefaults.WaveDangerCoefficient * wave),
                    $"волна {wave}");
            }
        }

        [Test]
        public void Generate_SumMatchesWaveDanger()
        {
            var composition = new NativeList<EnemyId>(Allocator.Temp);

            for (var wave = HuntDefaults.FirstWaveNumber; wave <= HuntDefaults.TotalWaves; wave++)
            {
                WaveGenerator.Generate(wave, HuntDefaults.DefaultRandomSeed, HuntDefaults.BossWaveInterval, composition);

                var danger = 0;
                for (var index = 0; index < composition.Length; index++)
                {
                    danger += WaveGenerator.DangerOf(composition[index]);
                }

                Assert.That(danger, Is.EqualTo(WaveGenerator.DangerForWave(wave)), $"волна {wave}");
                Assert.That(composition.Length, Is.GreaterThan(0), $"волна {wave}");
            }

            composition.Dispose();
        }

        [Test]
        public void Generate_BossOnlyInBossWaveAndFirst()
        {
            var composition = new NativeList<EnemyId>(Allocator.Temp);

            for (var wave = HuntDefaults.FirstWaveNumber; wave <= HuntDefaults.TotalWaves; wave++)
            {
                WaveGenerator.Generate(wave, HuntDefaults.DefaultRandomSeed, HuntDefaults.BossWaveInterval, composition);

                var bossCount = 0;
                for (var index = 0; index < composition.Length; index++)
                {
                    if (composition[index] == EnemyId.Boss)
                    {
                        bossCount++;
                    }
                }

                if (WaveGenerator.IsBossWave(wave, HuntDefaults.BossWaveInterval))
                {
                    Assert.That(bossCount, Is.EqualTo(1), $"волна {wave}");
                    Assert.That(composition[0], Is.EqualTo(EnemyId.Boss), $"волна {wave}");
                }
                else
                {
                    Assert.That(bossCount, Is.Zero, $"волна {wave}");
                }
            }

            composition.Dispose();
        }

        [Test]
        public void Generate_SprinterAppearsOnlyFromThirdWave()
        {
            var composition = new NativeList<EnemyId>(Allocator.Temp);
            var sprinterSeen = false;

            for (uint seed = FirstSeed; seed <= SeedCount; seed++)
            {
                WaveGenerator.Generate(HuntDefaults.FirstWaveNumber, seed, HuntDefaults.BossWaveInterval, composition);
                Assert.That(Contains(composition, EnemyId.Sprinter), Is.False, $"волна 1, seed {seed}");

                WaveGenerator.Generate(WaveRuleDefaults.SprinterMinWave - 1, seed, HuntDefaults.BossWaveInterval, composition);
                Assert.That(Contains(composition, EnemyId.Sprinter), Is.False, $"волна 2, seed {seed}");

                WaveGenerator.Generate(WaveRuleDefaults.SprinterMinWave, seed, HuntDefaults.BossWaveInterval, composition);
                sprinterSeen |= Contains(composition, EnemyId.Sprinter);
            }

            Assert.That(sprinterSeen, Is.True, "ни один seed не дал спринтера с третьей волны");
            composition.Dispose();
        }

        [Test]
        public void Generate_IsDeterministic()
        {
            var first = new NativeList<EnemyId>(Allocator.Temp);
            var second = new NativeList<EnemyId>(Allocator.Temp);

            WaveGenerator.Generate(
                HuntDefaults.TotalWaves,
                HuntDefaults.DefaultRandomSeed,
                HuntDefaults.BossWaveInterval,
                first);
            WaveGenerator.Generate(
                HuntDefaults.TotalWaves,
                HuntDefaults.DefaultRandomSeed,
                HuntDefaults.BossWaveInterval,
                second);

            Assert.That(second.Length, Is.EqualTo(first.Length));

            for (var index = 0; index < first.Length; index++)
            {
                Assert.That(second[index], Is.EqualTo(first[index]), $"элемент {index}");
            }

            first.Dispose();
            second.Dispose();
        }

        [Test]
        public void IsBossWave_FollowsInterval()
        {
            Assert.That(WaveGenerator.IsBossWave(0, HuntDefaults.BossWaveInterval), Is.False);
            Assert.That(WaveGenerator.IsBossWave(1, HuntDefaults.BossWaveInterval), Is.False);
            Assert.That(WaveGenerator.IsBossWave(4, HuntDefaults.BossWaveInterval), Is.False);
            Assert.That(WaveGenerator.IsBossWave(5, HuntDefaults.BossWaveInterval), Is.True);
            Assert.That(WaveGenerator.IsBossWave(10, HuntDefaults.BossWaveInterval), Is.True);
            Assert.That(WaveGenerator.IsBossWave(5, 0), Is.False);
        }

        [Test]
        public void DangerOf_MatchesEnemyDescriptions()
        {
            Assert.That(WaveGenerator.DangerOf(EnemyId.SnowBeast), Is.EqualTo(SnowBeastDefaults.DangerValue));
            Assert.That(WaveGenerator.DangerOf(EnemyId.NorthernShooter), Is.EqualTo(NorthernShooterDefaults.DangerValue));
            Assert.That(WaveGenerator.DangerOf(EnemyId.Sprinter), Is.EqualTo(SprinterDefaults.DangerValue));
            Assert.That(WaveGenerator.DangerOf(EnemyId.Boss), Is.EqualTo(BossDefaults.DangerValue));
        }

        [Test]
        public void Generate_NonBossWavesFillExpectedCount()
        {
            var composition = new NativeList<EnemyId>(Allocator.Temp);

            for (var wave = HuntDefaults.FirstWaveNumber; wave <= NoBossWavesCount; wave++)
            {
                WaveGenerator.Generate(wave, HuntDefaults.DefaultRandomSeed, HuntDefaults.BossWaveInterval, composition);
                Assert.That(composition.Length, Is.GreaterThanOrEqualTo(wave), $"волна {wave}");
            }

            composition.Dispose();
        }

        private static bool Contains(NativeList<EnemyId> composition, EnemyId enemyId)
        {
            for (var index = 0; index < composition.Length; index++)
            {
                if (composition[index] == enemyId)
                {
                    return true;
                }
            }

            return false;
        }
    }
}
