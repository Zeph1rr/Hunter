using Hunter.Gameplay.Systems;
using NUnit.Framework;
using Unity.Mathematics;

namespace Hunter.Tests.EditMode
{
    /// <summary>
    /// Проверки ограничения позиции ареной: учёт радиуса и крайних значений.
    /// </summary>
    public sealed class ArenaClampTests
    {
        private const float Tolerance = 0.0001f;
        private const float ExtentX = 12f;
        private const float ExtentY = 7f;
        private const float Radius = 0.5f;

        [Test]
        public void ClampToArena_KeepsInsidePosition()
        {
            var position = new float3(3f, -2f, 0f);
            var clamped = EnemyMovementSystem.ClampToArena(position, new float2(ExtentX, ExtentY), Radius);

            Assert.That(clamped.x, Is.EqualTo(3f).Within(Tolerance));
            Assert.That(clamped.y, Is.EqualTo(-2f).Within(Tolerance));
        }

        [Test]
        public void ClampToArena_LimitsByRadius()
        {
            var position = new float3(ExtentX + 5f, ExtentY + 5f, 0f);
            var clamped = EnemyMovementSystem.ClampToArena(position, new float2(ExtentX, ExtentY), Radius);

            Assert.That(clamped.x, Is.EqualTo(ExtentX - Radius).Within(Tolerance));
            Assert.That(clamped.y, Is.EqualTo(ExtentY - Radius).Within(Tolerance));
        }

        [Test]
        public void ClampToArena_LimitsNegativeSide()
        {
            var position = new float3(-ExtentX - 5f, -ExtentY - 5f, 0f);
            var clamped = EnemyMovementSystem.ClampToArena(position, new float2(ExtentX, ExtentY), Radius);

            Assert.That(clamped.x, Is.EqualTo(-(ExtentX - Radius)).Within(Tolerance));
            Assert.That(clamped.y, Is.EqualTo(-(ExtentY - Radius)).Within(Tolerance));
        }

        [Test]
        public void ClampToArena_KeepsHeight()
        {
            var position = new float3(0f, 0f, 2.5f);
            var clamped = EnemyMovementSystem.ClampToArena(position, new float2(ExtentX, ExtentY), Radius);

            Assert.That(clamped.z, Is.EqualTo(2.5f).Within(Tolerance));
        }

        [Test]
        public void ClampToArena_RadiusLargerThanArenaCollapsesToCenter()
        {
            var position = new float3(4f, 4f, 0f);
            var clamped = EnemyMovementSystem.ClampToArena(position, new float2(Radius * 0.5f, Radius * 0.5f), Radius);

            Assert.That(clamped.x, Is.EqualTo(0f).Within(Tolerance));
            Assert.That(clamped.y, Is.EqualTo(0f).Within(Tolerance));
        }
    }
}
