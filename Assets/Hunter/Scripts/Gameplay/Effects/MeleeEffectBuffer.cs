using Hunter.Core;
using Hunter.Gameplay.Components;
using Unity.Entities;
using Unity.Mathematics;

namespace Hunter.Gameplay.Effects
{
    /// <summary>
    /// Складывает события ближних ударов в общий буфер.
    /// Буфер общий для игрока и врагов, поэтому запись идёт через одну точку.
    /// </summary>
    public static class MeleeEffectBuffer
    {
        /// <summary>
        /// Добавляет событие удара. Слишком мелкие и лишние события отбрасываются,
        /// чтобы буфер не рос бесконечно, если presentation-слой выключен.
        /// </summary>
        public static void TryAdd(
            DynamicBuffer<MeleeAttackEffects> effects,
            float2 position,
            float radius,
            MeleeEffectOwner owner)
        {
            if (radius < MeleeEffectDefaults.MinRadius || effects.Length >= MeleeEffectDefaults.MaxQueued)
            {
                return;
            }

            effects.Add(new MeleeAttackEffects
            {
                Position = position,
                Radius = radius,
                Owner = owner
            });
        }
    }
}
