using Hunter.Core;
using Hunter.Gameplay.Components;
using Unity.Entities;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Hunter.Presentation.Menu
{
    /// <summary>
    /// Загружает главное меню, когда UI охоты ставит HuntState.MenuRequested.
    /// Смена сцены живёт в MonoBehaviour: ECS-система не должна загружать сцены.
    /// Компонент находится на объекте Gameplay в сцене охоты.
    /// </summary>
    [DefaultExecutionOrder(300)]
    public sealed class HuntSceneFlow : MonoBehaviour
    {
        private EntityQuery _huntQuery;
        private bool _queryCreated;
        private bool _menuLoadRequested;

        private void Update()
        {
            if (_menuLoadRequested)
            {
                return;
            }

            var world = World.DefaultGameObjectInjectionWorld;
            if (world is not { IsCreated: true })
            {
                return;
            }

            if (!_queryCreated)
            {
                _huntQuery = world.EntityManager.CreateEntityQuery(ComponentType.ReadOnly<HuntState>());
                _queryCreated = true;
            }

            if (_huntQuery.IsEmptyIgnoreFilter)
            {
                return;
            }

            if (!_huntQuery.GetSingleton<HuntState>().MenuRequested)
            {
                return;
            }

            _menuLoadRequested = true;
            SceneManager.LoadScene(SceneNames.MainMenu);
        }

        private void OnDestroy()
        {
            if (!_queryCreated)
            {
                return;
            }

            // При выходе из Play Mode мир может быть уничтожен раньше компонента.
            var world = World.DefaultGameObjectInjectionWorld;
            if (world is { IsCreated: true })
            {
                _huntQuery.Dispose();
            }

            _queryCreated = false;
        }
    }
}
