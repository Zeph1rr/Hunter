using Hunter.Core;
using Unity.Entities;
using Unity.Mathematics;

namespace Hunter.Gameplay.Components
{
    /// <summary>Параметры обычной атаки.</summary>
    public struct AttackStats : IComponentData
    {
        public float Damage;
        public float Range;
        public float Cooldown;
        public float Remaining;
        public AttackShape Shape;
        public float Radius;
        public float SecondaryDamageRatio;
    }

    /// <summary>Параметры кулдаун-способности.</summary>
    public struct Ability : IComponentData
    {
        public AbilityId Id;
        public float Cooldown;
        public float Remaining;
        public float Radius;
        public float Damage;
    }

    /// <summary>
    /// Отложенный запрос урона. Системы атаки только наполняют буфер,
    /// а применяет урон DamageSystem.
    /// </summary>
    public struct DamageRequests : IBufferElementData
    {
        public Entity Target;
        public float Amount;
    }

    /// <summary>
    /// Событие ближнего удара: точка и радиус коллайдера, по которому система
    /// решила, кто попал под удар. Боевые системы только складывают события,
    /// а показывает их presentation-слой.
    /// </summary>
    public struct MeleeAttackEffects : IBufferElementData
    {
        public float2 Position;
        public float Radius;
        public MeleeEffectOwner Owner;
    }
}
