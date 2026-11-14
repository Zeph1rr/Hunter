using Unity.Entities;
using Unity.Mathematics;

namespace Hunter.Gameplay.Components
{
    /// <summary>
    /// Необязательный цвет представления. Presentation-слой умножает его на спрайт.
    /// Позволяет переиспользовать один prefab для разных типов сущностей.
    /// </summary>
    public struct ViewTint : IComponentData
    {
        public float4 Value;
    }

    /// <summary>Необязательный масштаб представления. По умолчанию равен 1.</summary>
    public struct ViewScale : IComponentData
    {
        public float Value;
    }
}
