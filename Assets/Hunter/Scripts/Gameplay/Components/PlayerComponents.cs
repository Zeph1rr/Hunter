using Unity.Entities;
using Unity.Mathematics;

namespace Hunter.Gameplay.Components
{
    /// <summary>Маркер сущности игрока.</summary>
    public struct PlayerTag : IComponentData
    {
    }

    /// <summary>Скорость передвижения в мировых единицах в секунду.</summary>
    public struct MoveSpeed : IComponentData
    {
        public float Value;
    }

    /// <summary>Снимок ввода игрока на текущий кадр.</summary>
    public struct PlayerInput : IComponentData
    {
        public float2 Move;
        public float2 Aim;
        public bool AttackHeld;
        public bool AbilityPressed;
        public bool ExitPressed;
    }

    /// <summary>
    /// Базовые характеристики игрока до временных улучшений.
    /// По ним рестарт возвращает компоненты к исходным значениям.
    /// </summary>
    public struct PlayerBaseStats : IComponentData
    {
        public float MaxHealth;
        public float Damage;
        public float AttackCooldown;
        public float MoveSpeed;
        public float AbilityCooldown;
        public float SplashRadius;
    }

    /// <summary>Идентификатор prefab-а представления для синхронизации с GameObject.</summary>
    public struct ViewId : IComponentData
    {
        public int Value;
    }
}
