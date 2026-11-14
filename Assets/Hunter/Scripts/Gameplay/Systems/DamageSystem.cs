using Hunter.Core;
using Hunter.Gameplay.Components;
using Unity.Burst;
using Unity.Collections;
using Unity.Entities;
using Unity.Mathematics;

namespace Hunter.Gameplay.Systems
{
    /// <summary>
    /// Применяет накопленные запросы урона с учётом брони и помечает сущности мёртвыми.
    /// </summary>
    [BurstCompile]
    [UpdateInGroup(typeof(SimulationSystemGroup))]
    [UpdateAfter(typeof(PlayerAttackSystem))]
    [UpdateAfter(typeof(EnemyAiSystem))]
    [UpdateAfter(typeof(ProjectileSystem))]
    public partial struct DamageSystem : ISystem
    {
        [BurstCompile]
        public void OnUpdate(ref SystemState state)
        {
            if (!SystemAPI.TryGetSingletonBuffer<DamageRequests>(out var requests))
            {
                return;
            }

            if (requests.Length == 0)
            {
                return;
            }

            var totals = new NativeHashMap<Entity, float>(requests.Length, Allocator.Temp);

            for (var index = 0; index < requests.Length; index++)
            {
                var request = requests[index];
                if (!SystemAPI.HasComponent<Health>(request.Target))
                {
                    continue;
                }

                if (SystemAPI.HasComponent<DeadTag>(request.Target))
                {
                    continue;
                }

                if (totals.TryGetValue(request.Target, out var accumulated))
                {
                    totals[request.Target] = accumulated + request.Amount;
                }
                else
                {
                    totals.Add(request.Target, request.Amount);
                }
            }

            requests.Clear();

            var ecb = new EntityCommandBuffer(Allocator.Temp);

            foreach (var pair in totals)
            {
                ApplyDamage(ref state, ref ecb, pair.Key, pair.Value);
            }

            totals.Dispose();
            ecb.Playback(state.EntityManager);
            ecb.Dispose();
        }

        private void ApplyDamage(ref SystemState state, ref EntityCommandBuffer ecb, Entity target, float amount)
        {
            var armor = SystemAPI.HasComponent<Armor>(target)
                ? SystemAPI.GetComponentRO<Armor>(target).ValueRO.Value
                : 0f;

            var damage = CombatMath.ComputeDamage(amount, armor);
            var health = SystemAPI.GetComponentRW<Health>(target);
            var newHealth = math.max(0f, health.ValueRO.Current - damage);
            health.ValueRW.Current = newHealth;

            var flash = new HitFlash { Timer = CombatConstants.HitFlashDuration };
            if (SystemAPI.HasComponent<HitFlash>(target))
            {
                SystemAPI.GetComponentRW<HitFlash>(target).ValueRW = flash;
            }
            else
            {
                ecb.AddComponent(target, flash);
            }

            if (newHealth > 0f)
            {
                return;
            }

            ecb.AddComponent<DeadTag>(target);

            if (SystemAPI.HasComponent<RespawnOnDeath>(target))
            {
                var respawn = SystemAPI.GetComponentRW<RespawnOnDeath>(target);
                respawn.ValueRW.Timer = respawn.ValueRO.Delay;
            }
        }
    }
}
