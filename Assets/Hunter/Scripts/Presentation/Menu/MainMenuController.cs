using Hunter.Core;
using Hunter.Gameplay.Components;
using Unity.Collections;
using Unity.Entities;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace Hunter.Presentation.Menu
{
    /// <summary>
    /// Главное меню. Вёрстка живёт в префабе MainMenu, контроллер только подписывается на кнопки.
    /// «Новая игра» загружает сцену охоты, «Выход» закрывает игру (в редакторе останавливает Play Mode).
    /// </summary>
    public sealed class MainMenuController : MonoBehaviour
    {
        private const string LoadGameStubMessage = "[MainMenu] «Загрузить игру» — заглушка";
        private const string SettingsStubMessage = "[MainMenu] «Настройки» — заглушка";
        private const string MissingButtonMessage = "MainMenuController: не назначены кнопки меню в префабе.";

        [SerializeField] private Button _newGameButton;
        [SerializeField] private Button _loadGameButton;
        [SerializeField] private Button _settingsButton;
        [SerializeField] private Button _exitButton;

        private void Awake()
        {
            // Мир ECS переживает смену сцены: перед меню убираем всё, что создала прошлая охота.
            ClearHuntWorld();
        }

        private void OnEnable()
        {
            if (_newGameButton == null || _exitButton == null)
            {
                Debug.LogError(MissingButtonMessage, this);
                return;
            }

            _newGameButton.onClick.AddListener(OnNewGameClicked);
            _exitButton.onClick.AddListener(OnExitClicked);

            // «Загрузить игру» и «Настройки» пока заглушки: в префабе у них interactable = false.
            if (_loadGameButton != null)
            {
                _loadGameButton.onClick.AddListener(OnLoadGameClicked);
            }

            if (_settingsButton != null)
            {
                _settingsButton.onClick.AddListener(OnSettingsClicked);
            }
        }

        private void OnDisable()
        {
            if (_newGameButton != null)
            {
                _newGameButton.onClick.RemoveListener(OnNewGameClicked);
            }

            if (_loadGameButton != null)
            {
                _loadGameButton.onClick.RemoveListener(OnLoadGameClicked);
            }

            if (_settingsButton != null)
            {
                _settingsButton.onClick.RemoveListener(OnSettingsClicked);
            }

            if (_exitButton != null)
            {
                _exitButton.onClick.RemoveListener(OnExitClicked);
            }
        }

        private static void OnNewGameClicked()
        {
            SceneManager.LoadScene(SceneNames.Gameplay);
        }

        private static void OnLoadGameClicked()
        {
            Debug.Log(LoadGameStubMessage);
        }

        private static void OnSettingsClicked()
        {
            Debug.Log(SettingsStubMessage);
        }

        /// <summary>Выход из игры. В редакторе Application.Quit не работает, поэтому останавливаем Play Mode.</summary>
        private static void OnExitClicked()
        {
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }

        /// <summary>
        /// Удаляет сущности охоты, чтобы GameplayBootstrap создал мир заново.
        /// Запрос охватывает все маркеры и синглтоны, которые появляются в сцене Gameplay.
        /// </summary>
        private static void ClearHuntWorld()
        {
            var world = World.DefaultGameObjectInjectionWorld;
            if (world is not { IsCreated: true })
            {
                return;
            }

            using var query = world.EntityManager.CreateEntityQuery(new EntityQueryDesc
            {
                Any = new[]
                {
                    ComponentType.ReadOnly<HuntState>(),
                    ComponentType.ReadOnly<ArenaBounds>(),
                    ComponentType.ReadOnly<ResourceWallet>(),
                    ComponentType.ReadOnly<DamageRequests>(),
                    ComponentType.ReadOnly<MeleeAttackEffects>(),
                    ComponentType.ReadOnly<PlayerTag>(),
                    ComponentType.ReadOnly<EnemyTag>(),
                    ComponentType.ReadOnly<ProjectileTag>(),
                    ComponentType.ReadOnly<PickupTag>()
                }
            });

            if (query.IsEmptyIgnoreFilter)
            {
                return;
            }

            var entities = query.ToEntityArray(Allocator.Temp);
            world.EntityManager.DestroyEntity(entities);
            entities.Dispose();
        }
    }
}
