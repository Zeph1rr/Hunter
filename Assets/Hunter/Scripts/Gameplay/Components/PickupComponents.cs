using Unity.Entities;

namespace Hunter.Gameplay.Components
{
    /// <summary>Маркер предмета, выпавшего из врага.</summary>
    public struct PickupTag : IComponentData
    {
    }

    /// <summary>Сколько ресурсов даёт предмет при подборе.</summary>
    public struct ResourceDrop : IComponentData
    {
        public int Value;
    }

    /// <summary>Сколько здоровья восстанавливает предмет при подборе.</summary>
    public struct HealDrop : IComponentData
    {
        public float Amount;
    }

    /// <summary>Собранные за охоту ресурсы. Живёт на синглтон-сущности.</summary>
    public struct ResourceWallet : IComponentData
    {
        public int Value;
    }
}
