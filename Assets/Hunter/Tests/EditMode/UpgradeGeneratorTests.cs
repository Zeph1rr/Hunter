using Hunter.Core;
using NUnit.Framework;
using Unity.Collections;

namespace Hunter.Tests.EditMode
{
    /// <summary>
    /// Проверки выбора трёх карточек улучшения.
    /// </summary>
    public sealed class UpgradeGeneratorTests
    {
        private const uint Seed = 12345u;
        private const uint SecondSeed = 54321u;

        [Test]
        public void Generate_ReturnsConfiguredNumberOfChoices()
        {
            var choices = new NativeList<UpgradeId>(Allocator.Temp);
            UpgradeGenerator.Generate(HuntDefaults.FirstWaveNumber, Seed, choices);

            Assert.That(choices.Length, Is.EqualTo(UpgradeRuleDefaults.ChoiceCount));
            choices.Dispose();
        }

        [Test]
        public void Generate_ReturnsUniqueChoices()
        {
            var choices = new NativeList<UpgradeId>(Allocator.Temp);
            UpgradeGenerator.Generate(HuntDefaults.FirstWaveNumber, Seed, choices);

            for (var first = 0; first < choices.Length; first++)
            {
                for (var second = first + 1; second < choices.Length; second++)
                {
                    Assert.That(choices[second], Is.Not.EqualTo(choices[first]), $"пара {first}-{second}");
                }
            }

            choices.Dispose();
        }

        [Test]
        public void Generate_StaysInsidePool()
        {
            var choices = new NativeList<UpgradeId>(Allocator.Temp);
            UpgradeGenerator.Generate(HuntDefaults.TotalWaves, Seed, choices);

            for (var index = 0; index < choices.Length; index++)
            {
                var value = (int)choices[index];
                Assert.That(value, Is.GreaterThanOrEqualTo(0));
                Assert.That(value, Is.LessThan(UpgradeRuleDefaults.UpgradeCount));
            }

            choices.Dispose();
        }

        [Test]
        public void Generate_IsDeterministic()
        {
            var first = new NativeList<UpgradeId>(Allocator.Temp);
            var second = new NativeList<UpgradeId>(Allocator.Temp);

            UpgradeGenerator.Generate(HuntDefaults.TotalWaves, Seed, first);
            UpgradeGenerator.Generate(HuntDefaults.TotalWaves, Seed, second);

            Assert.That(second.Length, Is.EqualTo(first.Length));

            for (var index = 0; index < first.Length; index++)
            {
                Assert.That(second[index], Is.EqualTo(first[index]), $"элемент {index}");
            }

            first.Dispose();
            second.Dispose();
        }

        [Test]
        public void Generate_SeedChangesOrder()
        {
            var first = new NativeList<UpgradeId>(Allocator.Temp);
            var second = new NativeList<UpgradeId>(Allocator.Temp);

            UpgradeGenerator.Generate(HuntDefaults.TotalWaves, Seed, first);
            UpgradeGenerator.Generate(HuntDefaults.TotalWaves, SecondSeed, second);

            var different = first.Length != second.Length;
            for (var index = 0; index < first.Length && !different; index++)
            {
                different = first[index] != second[index];
            }

            Assert.That(different, Is.True, "разные seed дали одинаковый набор");
            first.Dispose();
            second.Dispose();
        }
    }
}
