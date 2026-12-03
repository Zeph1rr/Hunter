using Hunter.Core;
using Hunter.Gameplay.Bootstrap;
using NUnit.Framework;

namespace Hunter.Tests.EditMode
{
    /// <summary>
    /// Разбор аргумента <c>-hunter-start-wave</c> и границы отладочного номера волны.
    /// </summary>
    public sealed class DebugStartWaveArgumentTests
    {
        private const int TotalWaves = HuntDefaults.TotalWaves;

        [Test]
        public void Parse_ReadsWaveAfterArgument()
        {
            var wave = DebugStartWaveArgument.Parse(
                new[] { DebugStartWaveArgument.ArgumentName, "4" },
                TotalWaves);

            Assert.That(wave, Is.EqualTo(4));
        }

        [Test]
        public void Parse_WithoutArgument_DisablesDebugStart()
        {
            var wave = DebugStartWaveArgument.Parse(new[] { "-batchmode" }, TotalWaves);

            Assert.That(wave, Is.EqualTo(DebugStartWaveArgument.DisabledWave));
        }

        [Test]
        public void Parse_ClampsAboveTotalWaves()
        {
            var wave = DebugStartWaveArgument.Parse(
                new[] { DebugStartWaveArgument.ArgumentName, "99" },
                TotalWaves);

            Assert.That(wave, Is.EqualTo(TotalWaves));
        }

        [Test]
        public void Parse_ZeroAndNegative_DisableDebugStart()
        {
            var zero = DebugStartWaveArgument.Parse(
                new[] { DebugStartWaveArgument.ArgumentName, "0" },
                TotalWaves);
            var negative = DebugStartWaveArgument.Parse(
                new[] { DebugStartWaveArgument.ArgumentName, "-2" },
                TotalWaves);

            Assert.That(zero, Is.EqualTo(DebugStartWaveArgument.DisabledWave));
            Assert.That(negative, Is.EqualTo(DebugStartWaveArgument.DisabledWave));
        }

        [Test]
        public void Parse_NonNumeric_DisablesDebugStart()
        {
            var wave = DebugStartWaveArgument.Parse(
                new[] { DebugStartWaveArgument.ArgumentName, "пять" },
                TotalWaves);

            Assert.That(wave, Is.EqualTo(DebugStartWaveArgument.DisabledWave));
        }

        [Test]
        public void Parse_ArgumentWithoutValue_DisablesDebugStart()
        {
            var wave = DebugStartWaveArgument.Parse(
                new[] { DebugStartWaveArgument.ArgumentName },
                TotalWaves);

            Assert.That(wave, Is.EqualTo(DebugStartWaveArgument.DisabledWave));
        }

        [Test]
        public void Clamp_KeepsWaveInsideHuntRange()
        {
            var first = DebugStartWaveArgument.Clamp(HuntDefaults.FirstWaveNumber, TotalWaves);
            var last = DebugStartWaveArgument.Clamp(TotalWaves, TotalWaves);
            var above = DebugStartWaveArgument.Clamp(TotalWaves + 1, TotalWaves);

            Assert.That(first, Is.EqualTo(HuntDefaults.FirstWaveNumber));
            Assert.That(last, Is.EqualTo(TotalWaves));
            Assert.That(above, Is.EqualTo(TotalWaves));
        }
    }
}
