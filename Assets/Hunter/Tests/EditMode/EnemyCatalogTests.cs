using Hunter.Core;
using NUnit.Framework;
using UnityEngine;

namespace Hunter.Tests.EditMode
{
    /// <summary>
    /// Проверки встроенного каталога врагов: состав, роли, опасность и дроп.
    /// </summary>
    public sealed class EnemyCatalogTests
    {
        private const int ExpectedEnemyCount = 4;
        private const int MinBossDrop = 10;

        [Test]
        public void CreateDefault_ContainsFourEnemies()
        {
            var catalog = EnemyCatalog.CreateDefault();
            try
            {
                Assert.That(catalog.Definitions.Length, Is.EqualTo(ExpectedEnemyCount));
            }
            finally
            {
                Object.DestroyImmediate(catalog);
            }
        }

        [Test]
        public void CreateDefault_AllIdentifiersResolvable()
        {
            var catalog = EnemyCatalog.CreateDefault();
            try
            {
                Assert.That(catalog.TryGet(EnemyId.SnowBeast, out _), Is.True);
                Assert.That(catalog.TryGet(EnemyId.NorthernShooter, out _), Is.True);
                Assert.That(catalog.TryGet(EnemyId.Sprinter, out _), Is.True);
                Assert.That(catalog.TryGet(EnemyId.Boss, out _), Is.True);
            }
            finally
            {
                Object.DestroyImmediate(catalog);
            }
        }

        [Test]
        public void CreateDefault_RolesMatchEnemyKinds()
        {
            var catalog = EnemyCatalog.CreateDefault();
            try
            {
                Assert.That(GetRole(catalog, EnemyId.SnowBeast), Is.EqualTo(EnemyRole.Melee));
                Assert.That(GetRole(catalog, EnemyId.NorthernShooter), Is.EqualTo(EnemyRole.Ranged));
                Assert.That(GetRole(catalog, EnemyId.Sprinter), Is.EqualTo(EnemyRole.Sprinter));
                Assert.That(GetRole(catalog, EnemyId.Boss), Is.EqualTo(EnemyRole.Boss));
            }
            finally
            {
                Object.DestroyImmediate(catalog);
            }
        }

        [Test]
        public void CreateDefault_DangerValuesMatchWaveMath()
        {
            var catalog = EnemyCatalog.CreateDefault();
            try
            {
                for (var index = 0; index < catalog.Definitions.Length; index++)
                {
                    var definition = catalog.Definitions[index];
                    Assert.That(
                        definition.DangerValue,
                        Is.EqualTo(WaveGenerator.DangerOf(definition.Id)),
                        definition.Id.ToString());
                }
            }
            finally
            {
                Object.DestroyImmediate(catalog);
            }
        }

        [Test]
        public void CreateDefault_BossIsToughestAndDropsMost()
        {
            var catalog = EnemyCatalog.CreateDefault();
            try
            {
                catalog.TryGet(EnemyId.Boss, out var boss);

                for (var index = 0; index < catalog.Definitions.Length; index++)
                {
                    var definition = catalog.Definitions[index];
                    if (definition.Id == EnemyId.Boss)
                    {
                        continue;
                    }

                    Assert.That(boss.MaxHealth, Is.GreaterThan(definition.MaxHealth), definition.Id.ToString());
                    Assert.That(boss.DropAmount, Is.GreaterThan(definition.DropAmount), definition.Id.ToString());
                }

                Assert.That(boss.DropAmount, Is.GreaterThanOrEqualTo(MinBossDrop));
            }
            finally
            {
                Object.DestroyImmediate(catalog);
            }
        }

        [Test]
        public void TryGet_ReturnsDefinitionForKnownEnemy()
        {
            var catalog = EnemyCatalog.CreateDefault();
            try
            {
                Assert.That(catalog.TryGet(EnemyId.NorthernShooter, out var definition), Is.True);
                Assert.That(definition, Is.Not.Null);
            }
            finally
            {
                Object.DestroyImmediate(catalog);
            }
        }

        private static EnemyRole GetRole(EnemyCatalog catalog, EnemyId id)
        {
            Assert.That(catalog.TryGet(id, out var definition), Is.True, id.ToString());
            return definition.Role;
        }
    }
}
