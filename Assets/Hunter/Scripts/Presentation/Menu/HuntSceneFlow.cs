using Hunter.Core;
using Hunter.Gameplay.Components;
using Unity.Entities;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Hunter.Presentation.Menu
{
    /// <summary>
    /// Загружает сцену Племени, когда UI охоты ставит HuntState.TribeRequested.
    /// Смена сцены живёт в MonoBehaviour: ECS-система не должна загружать сцены.
    /// Компонент находится на объекте Gameplay в сцене охоты.
    /// </summary>
    [DefaultExecutionOrder(300)]
    public sealed class HuntSceneFlow : MonoBehaviour
    {
        private EntityQuery _huntQuery;
        private bool _queryCreated;
        private bool _tribeLoadRequested;

        private void Update()
        {
            if (_tribeLoadRequested)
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

            if (!_huntQuery.GetSingleton<HuntState>().TribeRequested)
            {
                return;
            }

            _tribeLoadRequested = true;
            SceneManager.LoadScene(SceneNames.Tribe);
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
