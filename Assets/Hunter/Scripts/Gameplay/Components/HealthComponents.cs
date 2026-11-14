using Unity.Entities;
using Unity.Mathematics;

namespace Hunter.Gameplay.Components
{
    /// <summary>Текущее и максимальное здоровье сущности.</summary>
    public struct Health : IComponentData
    {
        public float Current;
        public float Max;
    }

    /// <summary>
    /// Броня как доля изменения входящего урона:
    /// положительная снижает урон, отрицательная увеличивает.
    /// </summary>
    public struct Armor : IComponentData
    {
        public float Value;
    }

    /// <summary>Радиус круглого коллайдера сущности.</summary>
    public struct CollisionRadius : IComponentData
    {
        public float Value;
    }

    /// <summary>Маркер мёртвой сущности. Живёт до воскрешения или уничтожения.</summary>
    public struct DeadTag : IComponentData
    {
    }

    /// <summary>Короткая подсветка попадания для presentation-слоя.</summary>
    public struct HitFlash : IComponentData
    {
        public float Timer;
    }

    /// <summary>Позиция возрождения и таймер ожидания для сущности с DeadTag.</summary>
    public struct RespawnOnDeath : IComponentData
    {
        public float2 SpawnPosition;
        public float Delay;
        public float Timer;
    }
}
