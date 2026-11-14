using Hunter.Core;
using Unity.Entities;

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
}
