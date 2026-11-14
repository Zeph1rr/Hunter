using Unity.Collections;

namespace Hunter.Core
{
    /// <summary>
    /// Генератор состава волны по DangerValue.
    /// Работает детерминированно: одинаковые seed и номер волны дают одинаковый состав.
    /// </summary>
    public static class WaveGenerator
    {
        /// <summary>Опасность волны по формуле дизайна: коэффициент × номер волны.</summary>
        public static int DangerForWave(int waveNumber)
        {
            return HuntDefaults.WaveDangerCoefficient * waveNumber;
        }

        /// <summary>Вклад конкретного врага в опасность волны.</summary>
        public static int DangerOf(EnemyId enemyId)
        {
            return enemyId switch
            {
                EnemyId.NorthernShooter => NorthernShooterDefaults.DangerValue,
                EnemyId.Sprinter => SprinterDefaults.DangerValue,
                EnemyId.Boss => BossDefaults.DangerValue,
                _ => SnowBeastDefaults.DangerValue
            };
        }

        /// <summary>Проверяет, является ли волна боссовой.</summary>
        public static bool IsBossWave(int waveNumber, int bossWaveInterval)
        {
            return bossWaveInterval > 0 && waveNumber > 0 && waveNumber % bossWaveInterval == 0;
        }

        /// <summary>
        /// Заполняет состав волны так, чтобы сумма DangerValue совпадала с опасностью волны.
        /// Пул врагов расширяется с номером волны: стрелок появляется со второй волны,
        /// спринтер — с третьей. В боссовую волну первым идёт босс, остаток добирается обычными врагами.
        /// </summary>
        public static void Generate(int waveNumber, uint seed, int bossWaveInterval, NativeList<EnemyId> result)
        {
            result.Clear();

            var remainingDanger = DangerForWave(waveNumber);
            var random = new WaveRandom(seed, (uint)waveNumber);

            if (IsBossWave(waveNumber, bossWaveInterval) &&
                DangerOf(EnemyId.Boss) <= remainingDanger)
            {
                result.Add(EnemyId.Boss);
                remainingDanger -= DangerOf(EnemyId.Boss);
            }

            while (remainingDanger > 0)
            {
                var enemyId = PickEnemy(waveNumber, ref random, remainingDanger);
                result.Add(enemyId);
                remainingDanger -= DangerOf(enemyId);
            }
        }

        private static EnemyId PickEnemy(int waveNumber, ref WaveRandom random, int remainingDanger)
        {
            var sprinterAvailable = waveNumber >= WaveRuleDefaults.SprinterMinWave;
            var wantsSprinter = random.NextPercent() < WaveRuleDefaults.SprinterChancePercent;

            if (sprinterAvailable && wantsSprinter &&
                DangerOf(EnemyId.Sprinter) <= remainingDanger)
            {
                return EnemyId.Sprinter;
            }

            var shooterAvailable = waveNumber >= WaveRuleDefaults.ShooterMinWave;
            var wantsShooter = random.NextPercent() < WaveRuleDefaults.ShooterChancePercent;

            if (shooterAvailable && wantsShooter &&
                DangerOf(EnemyId.NorthernShooter) <= remainingDanger)
            {
                return EnemyId.NorthernShooter;
            }

            return EnemyId.SnowBeast;
        }
    }

    /// <summary>
    /// Маленький детерминированный генератор на xorshift32.
    /// Свой, чтобы Core не зависел от Unity.Mathematics и остался пригодным для EditMode-тестов.
    /// </summary>
    public struct WaveRandom
    {
        private const uint FallbackState = 1u;
        private const uint GoldenRatio = 0x9E3779B9u;
        private const int PercentMax = 100;

        private uint _state;

        public WaveRandom(uint seed, uint waveNumber)
        {
            _state = seed ^ (waveNumber * GoldenRatio);
            if (_state == 0u)
            {
                _state = FallbackState;
            }
        }

        /// <summary>Следующее псевдослучайное число.</summary>
        public uint NextUInt()
        {
            _state ^= _state << 13;
            _state ^= _state >> 17;
            _state ^= _state << 5;
            return _state;
        }

        /// <summary>Число в диапазоне [0, вышний предел).</summary>
        public int NextInt(int maxExclusive)
        {
            return maxExclusive > 0 ? (int)(NextUInt() % (uint)maxExclusive) : 0;
        }

        /// <summary>Процент от 0 до 99 включительно.</summary>
        public int NextPercent()
        {
            return NextInt(PercentMax);
        }
    }
}
