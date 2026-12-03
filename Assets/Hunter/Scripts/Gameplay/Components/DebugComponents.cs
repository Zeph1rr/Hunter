using Unity.Entities;

namespace Hunter.Gameplay.Components
{
    /// <summary>
    /// Отладочный старт охоты с выбранной волны.
    /// Ноль или первая волна означают обычный старт и выбор улучшения.
    /// Компонент добавляют только редактор и development-сборка.
    /// </summary>
    public struct DebugStartWave : IComponentData
    {
        public int Wave;
    }
}
