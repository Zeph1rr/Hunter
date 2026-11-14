using Hunter.Core;
using Hunter.Gameplay.Components;
using Unity.Entities;
using Unity.Mathematics;
using Unity.Transforms;

namespace Hunter.Gameplay.Spawning
{
    /// <summary>
    /// Создаёт снаряд врага через EntityCommandBuffer.
    /// Общий код для северного стрелка и босса.
    /// </summary>
    public static class ProjectileFactory
    {
        /// <summary>Создаёт снаряд в точке перед стрелком по направлению к цели.</summary>
        public static void Spawn(
            ref EntityCommandBuffer ecb,
            in ProjectileSpawner spawner,
            Entity owner,
            float2 origin,
            float2 direction,
            float ownerRadius,
            float damage)
        {
            var projectile = ecb.CreateEntity();

            ecb.AddComponent(projectile, new ProjectileTag());
            ecb.AddComponent(projectile, new Projectile
            {
                Damage = damage,
                Speed = spawner.Speed,
                Lifetime = spawner.Lifetime,
                Remaining = spawner.Lifetime,
                HitRadius = spawner.Radius,
                Direction = direction,
                Owner = owner
            });
            ecb.AddComponent(projectile, new CollisionRadius { Value = spawner.Radius });
            ecb.AddComponent(projectile, new ViewId { Value = ViewIds.Projectile });
            ecb.AddComponent(projectile, new ViewTint { Value = spawner.Tint });
            ecb.AddComponent(projectile, new ViewScale { Value = spawner.Scale });

            var spawnPosition = origin + direction * (ownerRadius + spawner.Radius + ProjectileDefaults.SpawnOffset);
            ecb.AddComponent(projectile, LocalTransform.FromPosition(new float3(spawnPosition, 0f)));
        }
    }
}
