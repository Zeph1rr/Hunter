using Unity.Entities;

namespace Hunter.Gameplay.Components
{
    /// <summary>Маркер предмета, выпавшего из врага.</summary>
    public struct PickupTag : IComponentData
    {
    }

    /// <summary>Сколько Припасов и Реликвий даёт предмет при подборе.</summary>
    public struct ResourceDrop : IComponentData
    {
        /// <summary>Припасы — обычный ресурс.</summary>
        public int Value;

        /// <summary>Реликвии — редкий ресурс.</summary>
        public int RelicValue;
    }

    /// <summary>Сколько здоровья восстанавливает предмет при подборе.</summary>
    public struct HealDrop : IComponentData
    {
        public float Amount;
    }

    /// <summary>Собранные за охоту ресурсы. Живёт на синглтон-сущности.</summary>
    public struct ResourceWallet : IComponentData
    {
        /// <summary>Припасы — обычный ресурс.</summary>
        public int Value;

        /// <summary>Реликвии — редкий ресурс.</summary>
        public int RelicValue;
    }
}
