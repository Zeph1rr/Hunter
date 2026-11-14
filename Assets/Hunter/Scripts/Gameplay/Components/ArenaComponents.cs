using Unity.Entities;
using Unity.Mathematics;

namespace Hunter.Gameplay.Components
{
    /// <summary>
    /// Половина размеров арены в мировых единицах относительно её центра.
    /// </summary>
    public struct ArenaBounds : IComponentData
    {
        public float2 Extents;
    }
}
