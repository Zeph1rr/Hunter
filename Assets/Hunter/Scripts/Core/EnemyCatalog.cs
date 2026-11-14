using UnityEngine;

namespace Hunter.Core
{
    /// <summary>
    /// Каталог типов врагов. В MVP читается только во время спавна,
    /// в горячих системах используются уже скопированные ECS-данные.
    /// </summary>
    [CreateAssetMenu(menuName = "Hunter/Enemy Catalog", fileName = "EnemyCatalog")]
    public sealed class EnemyCatalog : ScriptableObject
    {
        [SerializeField] private EnemyDefinition[] _definitions;

        /// <summary>Все описания врагов, доступные проекту.</summary>
        public EnemyDefinition[] Definitions => _definitions;

        /// <summary>Пытается найти описание врага по идентификатору.</summary>
        public bool TryGet(EnemyId id, out EnemyDefinition definition)
        {
            if (_definitions != null)
            {
                for (var index = 0; index < _definitions.Length; index++)
                {
                    var candidate = _definitions[index];
                    if (candidate != null && candidate.Id == id)
                    {
                        definition = candidate;
                        return true;
                    }
                }
            }

            definition = null;
            return false;
        }

        /// <summary>
        /// Встроенный каталог с параметрами MVP.
        /// Используется, пока ассет каталога не создан в редакторе.
        /// </summary>
        public static EnemyCatalog CreateDefault()
        {
            var catalog = CreateInstance<EnemyCatalog>();
            catalog._definitions = new[]
            {
                new EnemyDefinition(
                    EnemyId.SnowBeast,
                    EnemyRole.Melee,
                    SnowBeastDefaults.DangerValue,
                    ViewIds.SnowBeast,
                    SnowBeastDefaults.MaxHealth,
                    SnowBeastDefaults.Armor,
                    SnowBeastDefaults.MoveSpeed,
                    SnowBeastDefaults.CollisionRadius,
                    SnowBeastDefaults.Damage,
                    SnowBeastDefaults.AttackRange,
                    SnowBeastDefaults.AttackCooldown,
                    0f,
                    0f,
                    0f,
                    0f,
                    Color.white,
                    1f,
                    SnowBeastDefaults.DropAmount,
                    new Color(0.92f, 0.45f, 0.38f, 1f),
                    1f),
                new EnemyDefinition(
                    EnemyId.NorthernShooter,
                    EnemyRole.Ranged,
                    NorthernShooterDefaults.DangerValue,
                    ViewIds.NorthernShooter,
                    NorthernShooterDefaults.MaxHealth,
                    NorthernShooterDefaults.Armor,
                    NorthernShooterDefaults.MoveSpeed,
                    NorthernShooterDefaults.CollisionRadius,
                    NorthernShooterDefaults.Damage,
                    NorthernShooterDefaults.AttackRange,
                    NorthernShooterDefaults.AttackCooldown,
                    NorthernShooterDefaults.PreferredDistance,
                    NorthernShooterDefaults.ProjectileSpeed,
                    NorthernShooterDefaults.ProjectileLifetime,
                    NorthernShooterDefaults.ProjectileRadius,
                    new Color(1f, 0.82f, 0.35f, 1f),
                    0.3f,
                    NorthernShooterDefaults.DropAmount,
                    new Color(0.55f, 0.7f, 1f, 1f),
                    1f),
                new EnemyDefinition(
                    EnemyId.Sprinter,
                    EnemyRole.Sprinter,
                    SprinterDefaults.DangerValue,
                    ViewIds.Sprinter,
                    SprinterDefaults.MaxHealth,
                    SprinterDefaults.Armor,
                    SprinterDefaults.MoveSpeed,
                    SprinterDefaults.CollisionRadius,
                    SprinterDefaults.ChargeDamage,
                    0f,
                    SprinterDefaults.Cooldown,
                    0f,
                    0f,
                    0f,
                    0f,
                    Color.white,
                    1f,
                    SprinterDefaults.DropAmount,
                    new Color(0.65f, 0.9f, 1f, 1f),
                    1f),
                new EnemyDefinition(
                    EnemyId.Boss,
                    EnemyRole.Boss,
                    BossDefaults.DangerValue,
                    ViewIds.Boss,
                    BossDefaults.MaxHealth,
                    BossDefaults.Armor,
                    BossDefaults.MoveSpeed,
                    BossDefaults.CollisionRadius,
                    BossDefaults.Damage,
                    BossDefaults.AttackRange,
                    BossDefaults.AttackCooldown,
                    0f,
                    BossDefaults.ProjectileSpeed,
                    BossDefaults.ProjectileLifetime,
                    BossDefaults.ProjectileRadius,
                    new Color(1f, 0.7f, 0.3f, 1f),
                    0.6f,
                    BossDefaults.DropAmount,
                    new Color(0.9f, 0.42f, 0.35f, 1f),
                    1f)
            };
            return catalog;
        }
    }
}
