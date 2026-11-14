using System;
using UnityEngine;

namespace Hunter.Core
{
    /// <summary>
    /// Статические параметры одного типа врага.
    /// Хранится в каталоге и копируется в ECS-компоненты при спавне.
    /// </summary>
    [Serializable]
    public sealed class EnemyDefinition
    {
        [SerializeField] private EnemyId _id;
        [SerializeField] private EnemyRole _role;
        [SerializeField] private int _dangerValue;
        [SerializeField] private int _viewId;
        [SerializeField] private float _maxHealth;
        [SerializeField] private float _armor;
        [SerializeField] private float _moveSpeed;
        [SerializeField] private float _collisionRadius;
        [SerializeField] private float _attackDamage;
        [SerializeField] private float _attackRange;
        [SerializeField] private float _attackCooldown;
        [SerializeField] private float _preferredDistance;
        [SerializeField] private float _projectileSpeed;
        [SerializeField] private float _projectileLifetime;
        [SerializeField] private float _projectileRadius;
        [SerializeField] private Color _projectileTint = Color.white;
        [SerializeField] private float _projectileScale = 1f;
        [SerializeField] private int _dropAmount;
        [SerializeField] private Color _viewTint = Color.white;
        [SerializeField] private float _viewScale = 1f;

        /// <summary>Создаёт описание врага. Используется встроенным каталогом по умолчанию.</summary>
        public EnemyDefinition(
            EnemyId id,
            EnemyRole role,
            int dangerValue,
            int viewId,
            float maxHealth,
            float armor,
            float moveSpeed,
            float collisionRadius,
            float attackDamage,
            float attackRange,
            float attackCooldown,
            float preferredDistance,
            float projectileSpeed,
            float projectileLifetime,
            float projectileRadius,
            Color projectileTint,
            float projectileScale,
            int dropAmount,
            Color viewTint,
            float viewScale)
        {
            _id = id;
            _role = role;
            _dangerValue = dangerValue;
            _viewId = viewId;
            _maxHealth = maxHealth;
            _armor = armor;
            _moveSpeed = moveSpeed;
            _collisionRadius = collisionRadius;
            _attackDamage = attackDamage;
            _attackRange = attackRange;
            _attackCooldown = attackCooldown;
            _preferredDistance = preferredDistance;
            _projectileSpeed = projectileSpeed;
            _projectileLifetime = projectileLifetime;
            _projectileRadius = projectileRadius;
            _projectileTint = projectileTint;
            _projectileScale = projectileScale;
            _dropAmount = dropAmount;
            _viewTint = viewTint;
            _viewScale = viewScale;
        }

        public EnemyId Id => _id;

        public EnemyRole Role => _role;

        public int DangerValue => _dangerValue;

        public int ViewId => _viewId;

        public float MaxHealth => _maxHealth;

        public float Armor => _armor;

        public float MoveSpeed => _moveSpeed;

        public float CollisionRadius => _collisionRadius;

        public float AttackDamage => _attackDamage;

        public float AttackRange => _attackRange;

        public float AttackCooldown => _attackCooldown;

        public float PreferredDistance => _preferredDistance;

        public float ProjectileSpeed => _projectileSpeed;

        public float ProjectileLifetime => _projectileLifetime;

        public float ProjectileRadius => _projectileRadius;

        public Color ProjectileTint => _projectileTint;

        public float ProjectileScale => _projectileScale;

        public int DropAmount => _dropAmount;

        public Color ViewTint => _viewTint;

        public float ViewScale => _viewScale;
    }
}
