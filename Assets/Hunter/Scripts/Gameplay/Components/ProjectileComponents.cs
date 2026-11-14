using Unity.Entities;
using Unity.Mathematics;

namespace Hunter.Gameplay.Components
{
    /// <summary>Маркер снаряда.</summary>
    public struct ProjectileTag : IComponentData
    {
    }

    /// <summary>Данные полёта снаряда и его урона.</summary>
    public struct Projectile : IComponentData
    {
        public float Damage;
        public float Speed;
        public float Lifetime;
        public float Remaining;
        public float HitRadius;
        public float2 Direction;
        /// <summary>Владелец снаряда: нужен, чтобы не попасть в собственные врагов.</summary>
        public Entity Owner;
    }
}
