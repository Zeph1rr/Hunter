using Unity.Collections;

namespace Hunter.Core
{
    /// <summary>
    /// Выбирает варианты улучшений для экрана между волнами.
    /// Работает детерминированно: одинаковые seed и номер волны дают одинаковый набор.
    /// </summary>
    public static class UpgradeGenerator
    {
        /// <summary>
        /// Заполняет результат уникальными улучшениями из пула.
        /// Число вариантов ограничено UpgradeRuleDefaults.ChoiceCount.
        /// </summary>
        public static void Generate(int waveNumber, uint seed, NativeList<UpgradeId> result)
        {
            result.Clear();

            var pool = new NativeList<UpgradeId>(Allocator.Temp);
            for (var index = 0; index < UpgradeRuleDefaults.UpgradeCount; index++)
            {
                // UpgradeId — непрерывный enum с нуля, поэтому индекс совпадает со значением.
                pool.Add((UpgradeId)index);
            }

            var random = new WaveRandom(seed, (uint)waveNumber + UpgradeRuleDefaults.SeedOffset);

            while (result.Length < UpgradeRuleDefaults.ChoiceCount && pool.Length > 0)
            {
                var pick = random.NextInt(pool.Length);
                result.Add(pool[pick]);
                pool.RemoveAtSwapBack(pick);
            }

            pool.Dispose();
        }
    }
}
