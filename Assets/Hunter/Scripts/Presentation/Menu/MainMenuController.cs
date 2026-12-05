using Hunter.Core;
using Hunter.Gameplay.Bootstrap;
using Hunter.Presentation.Audio;
using Hunter.Presentation.Progress;
using Hunter.Presentation.UI;
using Unity.Entities;
using UnityEngine;
using UnityEngine.UI;

namespace Hunter.Presentation.Menu
{
    /// <summary>
    /// Главное меню. Вёрстка живёт в префабе MainMenu, контроллер только подписывается на кнопки.
    /// «Новая игра» спрашивает имя персонажа и начинает первую охоту, «Загрузить игру»
    /// открывает окно из четырёх слотов, «Настройки» открывает окно настроек,
    /// «Выход» закрывает игру (в редакторе останавливает Play Mode).
    /// </summary>
    public sealed class MainMenuController : MonoBehaviour
    {
        private const string MissingButtonMessage = "MainMenuController: не назначены кнопки меню в префабе.";
        private const string MissingSettingsMessage = "MainMenuController: не назначено окно настроек в префабе.";
        private const string MissingNameScreenMessage =
            "MainMenuController: не назначено окно имени персонажа в префабе.";
        private const string MissingLoadScreenMessage =
            "MainMenuController: не назначено окно загрузки в префабе.";
        private const string NewRunFailedMessage =
            "MainMenuController: не удалось создать забег, проверьте папку сохранений.";

        [SerializeField] private Button _newGameButton;
        [SerializeField] private Button _loadGameButton;
        [SerializeField] private Button _settingsButton;
        [SerializeField] private Button _exitButton;
        [SerializeField] private SettingsPanelController _settingsPanel;
        [SerializeField] private CharacterNameScreenController _characterNameScreenPrefab;
        [SerializeField] private LoadGameScreenController _loadGameScreenPrefab;

        private CharacterNameScreenController _characterNameScreen;
        private LoadGameScreenController _loadGameScreen;
        private string _pendingCharacterName = string.Empty;

        private void Awake()
        {
            // Музыка и костёр звучат в меню и на загрузочном экране; запросы живут, пока жив объект меню.
            AudioService.RequestMusic(this, AudioClipId.MusicMainMenu);
            AudioService.RequestAmbient(this, AudioClipId.AmbientCampfire);

            // Мир ECS переживает смену сцены: перед меню убираем всё, что создала прошлая охота.
            // Прогресс забега помечен RunStateTag и под очистку не попадает.
            ClearHuntWorld();

            CreateScreens();

            // «Загрузить игру» активна только при наличии хотя бы одного целого слота.
            if (_loadGameButton != null)
            {
                _loadGameButton.interactable = RunSession.HasLoadableSave();
            }

            // Настройки и язык читаются до загрузки сцены (GameSettings.LoadOnStartup),
            // поэтому меню сразу показывает тексты на выбранном языке.
        }

        /// <summary>
        /// Создаёт окна имени и загрузки из префабов. Они лежат поверх меню
        /// и включаются только по нажатию соответствующих кнопок.
        /// </summary>
        private void CreateScreens()
        {
            if (_characterNameScreenPrefab != null)
            {
                _characterNameScreen = Instantiate(_characterNameScreenPrefab, transform, false);
                _characterNameScreen.gameObject.SetActive(false);
            }
            else
            {
                Debug.LogError(MissingNameScreenMessage, this);
            }

            if (_loadGameScreenPrefab != null)
            {
                _loadGameScreen = Instantiate(_loadGameScreenPrefab, transform, false);
                _loadGameScreen.gameObject.SetActive(false);
            }
            else
            {
                Debug.LogError(MissingLoadScreenMessage, this);
            }
        }

        private void OnApplicationQuit()
        {
            // Громкость сохраняется отложенно: записываем её при выходе из игры.
            GameSettings.Flush();
        }

        private void OnDestroy()
        {
            AudioService.ReleaseMusic(this);
            AudioService.ReleaseAmbient(this);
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

        private void OnNewGameClicked()
        {
            if (_characterNameScreen == null)
            {
                Debug.LogError(MissingNameScreenMessage, this);
                return;
            }

            _characterNameScreen.Show(
                OnCharacterNameConfirmed,
                OnAllSlotsFull,
                OnCharacterNameCancelled);
        }

        private void OnCharacterNameConfirmed(string characterName)
        {
            _characterNameScreen.Hide();

            var slotIndex = RunSession.FindFreeSlot();
            if (slotIndex < 0)
            {
                OnAllSlotsFull(characterName);
                return;
            }

            StartNewRun(characterName, slotIndex);
        }

        private void OnAllSlotsFull(string characterName)
        {
            if (_loadGameScreen == null)
            {
                Debug.LogError(MissingLoadScreenMessage, this);
                return;
            }

            _pendingCharacterName = characterName;
            _characterNameScreen.Hide();
            _loadGameScreen.Show(replaceMode: true, OnReplaceSlotChosen, OnLoadScreenCancelled);
        }

        private void OnCharacterNameCancelled()
        {
            _characterNameScreen.Hide();
            _pendingCharacterName = string.Empty;
        }

        private void OnLoadGameClicked()
        {
            if (_loadGameScreen == null)
            {
                Debug.LogError(MissingLoadScreenMessage, this);
                return;
            }

            if (!RunSession.HasLoadableSave())
            {
                return;
            }

            _pendingCharacterName = string.Empty;
            _loadGameScreen.Show(replaceMode: false, OnLoadSlotChosen, OnLoadScreenCancelled);
        }

        private void OnLoadSlotChosen(int slotIndex)
        {
            _loadGameScreen.Hide();

            if (!RunSession.TryLoadRun(slotIndex, out _))
            {
                return;
            }

            SceneLoader.Load(SceneNames.Tribe);
        }

        private void OnReplaceSlotChosen(int slotIndex)
        {
            _loadGameScreen.Hide();

            var characterName = _pendingCharacterName;
            _pendingCharacterName = string.Empty;

            if (string.IsNullOrEmpty(characterName))
            {
                return;
            }

            StartNewRun(characterName, slotIndex);
        }

        private void OnLoadScreenCancelled()
        {
            _loadGameScreen.Hide();
            _pendingCharacterName = string.Empty;
            _loadGameButton.interactable = RunSession.HasLoadableSave();
        }

        private static void StartNewRun(string characterName, int slotIndex)
        {
            if (!RunSession.StartNewRun(characterName, slotIndex))
            {
                Debug.LogError(NewRunFailedMessage);
                return;
            }

            SceneLoader.Load(SceneNames.Gameplay);
        }

        private void OnSettingsClicked()
        {
            if (_settingsPanel == null)
            {
                Debug.LogError(MissingSettingsMessage, this);
                return;
            }

            _settingsPanel.Show();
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
        /// Прогресс забега помечен RunStateTag и под очистку не попадает.
        /// </summary>
        private static void ClearHuntWorld()
        {
            var world = World.DefaultGameObjectInjectionWorld;
            if (world is not { IsCreated: true })
            {
                return;
            }

            HuntWorldCleaner.Clear(world.EntityManager);
        }
    }
}
