using Hunter.Presentation.Diagnostics;
using Hunter.Presentation.Views;
using Unity.Entities;
using UnityEngine;

namespace Hunter.Presentation.Bootstrap
{
    /// <summary>
    /// Подключает presentation-слой к ECS-миру: передаёт системе синхронизации реестр prefab-ов и корень представлений.
    /// В редакторе и development-сборках дополнительно включает отладочные индикаторы радиусов.
    /// </summary>
    [DefaultExecutionOrder(-50)]
    public sealed class PresentationBootstrap : MonoBehaviour
    {
        [SerializeField] private ViewPrefabRegistry _viewPrefabRegistry;
        [SerializeField] private Transform _viewsRoot;

        private void Start()
        {
            var world = World.DefaultGameObjectInjectionWorld;
            if (world == null)
            {
                Debug.LogError("ECS-мир не создан: проверьте, что пакет Entities активен.");
                return;
            }

            var viewSyncSystem = world.GetOrCreateSystemManaged<ViewSyncSystem>();
            viewSyncSystem.Initialize(_viewPrefabRegistry, _viewsRoot);

            // Отладочные круги нужны только на этапе разработки: в релизной сборке их нет.
            if (Application.isEditor || Debug.isDebugBuild)
            {
                if (!TryGetComponent<RangeIndicatorOverlay>(out _))
                {
                    gameObject.AddComponent<RangeIndicatorOverlay>();
                }
            }
        }
    }
}
