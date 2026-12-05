using Hunter.Core;
using Hunter.Gameplay.Components;
using Hunter.Presentation.Audio;
using Hunter.Presentation.UI;
using Unity.Entities;
using UnityEngine;

namespace Hunter.Presentation.Menu
{
    /// <summary>
    /// Загружает сцену Племени или главного меню, когда UI охоты ставит
    /// HuntState.TribeRequested или HuntState.MenuRequested.
    /// Смена сцены живёт в MonoBehaviour: ECS-система не должна загружать сцены.
    /// Компонент находится на объекте Gameplay в сцене охоты.
    /// </summary>
    [DefaultExecutionOrder(300)]
    public sealed class HuntSceneFlow : MonoBehaviour
    {
        private EntityQuery _huntQuery;
        private bool _queryCreated;
        private bool _loadRequested;

        private void Awake()
        {
            // Музыка охоты живёт, пока открыта сцена Gameplay.
            AudioService.RequestMusic(this, AudioClipId.MusicGameplay);
        }

        private void Update()
        {
            if (_loadRequested)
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

            if (!_huntQuery.GetSingleton<HuntState>().TribeRequested &&
                !_huntQuery.GetSingleton<HuntState>().MenuRequested)
            {
                return;
            }

            _loadRequested = true;
            SceneLoader.Load(_huntQuery.GetSingleton<HuntState>().MenuRequested
                ? SceneNames.MainMenu
                : SceneNames.Tribe);
        }

        private void OnDestroy()
        {
            AudioService.ReleaseMusic(this);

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
