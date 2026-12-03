using System.Collections.Generic;
using Hunter.Core.Localization;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace Hunter.Presentation.Menu
{
    /// <summary>
    /// Окно настроек главного меню: разрешение, режим окна, язык, громкости и автоатака.
    /// Вёрстка живёт в префабе MainMenu, контроллер только заполняет списки,
    /// применяет значения через GameSettings и закрывает окно.
    /// Окно выключено в префабе, поэтому Awake срабатывает при первом Show.
    /// </summary>
    public sealed class SettingsPanelController : MonoBehaviour
    {
        private const string MissingControlsMessage =
            "SettingsPanelController: не назначены элементы окна настроек в префабе.";

        private const string ResolutionLabelFormat = "{0} × {1}";
        private const string VolumeLabelFormat = "{0}%";
        private const string CurrentResolutionSuffixKey = "settings.resolution.current";
        private const string WindowedModeKey = "settings.screen_mode.windowed";
        private const string BorderlessModeKey = "settings.screen_mode.borderless";
        private const string FullscreenModeKey = "settings.screen_mode.fullscreen";
        private const float PercentScale = 100f;

        /// <summary>Ключи подписей режимов окна в том же порядке, что и значения ScreenModeOption.</summary>
        private static readonly string[] ScreenModeLabelKeys =
        {
            WindowedModeKey,
            BorderlessModeKey,
            FullscreenModeKey
        };

        [SerializeField] private Dropdown _resolutionDropdown;
        [SerializeField] private Dropdown _screenModeDropdown;
        [SerializeField] private Dropdown _languageDropdown;
        [SerializeField] private Slider _masterVolumeSlider;
        [SerializeField] private Slider _musicVolumeSlider;
        [SerializeField] private Slider _sfxVolumeSlider;
        [SerializeField] private Text _masterVolumeValue;
        [SerializeField] private Text _musicVolumeValue;
        [SerializeField] private Text _sfxVolumeValue;
        [SerializeField] private Toggle _autoAttackToggle;
        [SerializeField] private Button _closeButton;

        private readonly List<Vector2Int> _resolutions = new List<Vector2Int>();
        private bool _initialized;
        private bool _labelsRefreshRequested;

        /// <summary>Окно открыто и принимает ввод.</summary>
        public bool IsOpen => isActiveAndEnabled && gameObject.activeSelf;

        private void Awake()
        {
            EnsureInitialized();
        }

        private void OnEnable()
        {
            if (!EnsureInitialized())
            {
                return;
            }

            _resolutionDropdown.onValueChanged.AddListener(OnResolutionChanged);
            _screenModeDropdown.onValueChanged.AddListener(OnScreenModeChanged);
            _languageDropdown.onValueChanged.AddListener(OnLanguageChanged);
            _masterVolumeSlider.onValueChanged.AddListener(OnMasterVolumeChanged);
            _musicVolumeSlider.onValueChanged.AddListener(OnMusicVolumeChanged);
            _sfxVolumeSlider.onValueChanged.AddListener(OnSfxVolumeChanged);
            _autoAttackToggle.onValueChanged.AddListener(OnAutoAttackChanged);
            _closeButton.onClick.AddListener(OnCloseClicked);

            LocalizationService.LanguageChanged += OnLocalizationChanged;

            RefreshControls();
        }

        private void OnDisable()
        {
            LocalizationService.LanguageChanged -= OnLocalizationChanged;

            if (!_initialized)
            {
                return;
            }

            _resolutionDropdown.onValueChanged.RemoveListener(OnResolutionChanged);
            _screenModeDropdown.onValueChanged.RemoveListener(OnScreenModeChanged);
            _languageDropdown.onValueChanged.RemoveListener(OnLanguageChanged);
            _masterVolumeSlider.onValueChanged.RemoveListener(OnMasterVolumeChanged);
            _musicVolumeSlider.onValueChanged.RemoveListener(OnMusicVolumeChanged);
            _sfxVolumeSlider.onValueChanged.RemoveListener(OnSfxVolumeChanged);
            _autoAttackToggle.onValueChanged.RemoveListener(OnAutoAttackChanged);
            _closeButton.onClick.RemoveListener(OnCloseClicked);

            // Громкость сохраняется отложенно: при закрытии окна записываем выбранные значения.
            GameSettings.Flush();
        }

        private void Update()
        {
            // Пересборка подписей откладывается на кадр: язык меняется из обработчика
            // самого списка, и трогать его содержимое внутри этого обработчика нельзя.
            if (_labelsRefreshRequested)
            {
                _labelsRefreshRequested = false;
                FillLocalizedOptions();
                RefreshControls();
            }

            // Esc закрывает окно так же, как кнопка «Закрыть».
            if (Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame)
            {
                Hide();
            }
        }

        /// <summary>Открывает окно и показывает актуальные значения настроек.</summary>
        public void Show()
        {
            if (!EnsureInitialized())
            {
                return;
            }

            gameObject.SetActive(true);

            // Список разрешений пересобирается при каждом открытии:
            // пометка «текущее» должна соответствовать окну после прошлых изменений.
            FillResolutionOptions();
            RefreshControls();

            // Ставим фокус на первый список, чтобы работала навигация с геймпада и клавиатуры.
            if (EventSystem.current != null)
            {
                EventSystem.current.SetSelectedGameObject(_resolutionDropdown.gameObject);
            }
        }

        /// <summary>Закрывает окно; настройки сохраняются отложенно.</summary>
        public void Hide()
        {
            GameSettings.Flush();
            gameObject.SetActive(false);
        }

        /// <summary>Наполняет списки один раз: языка и режимов окна они обновляются при смене языка.</summary>
        private bool EnsureInitialized()
        {
            if (_initialized)
            {
                return true;
            }

            if (_resolutionDropdown == null ||
                _screenModeDropdown == null ||
                _languageDropdown == null ||
                _masterVolumeSlider == null ||
                _musicVolumeSlider == null ||
                _sfxVolumeSlider == null ||
                _masterVolumeValue == null ||
                _musicVolumeValue == null ||
                _sfxVolumeValue == null ||
                _autoAttackToggle == null ||
                _closeButton == null)
            {
                Debug.LogError(MissingControlsMessage, this);
                return false;
            }

            FillLanguageOptions();
            FillLocalizedOptions();

            _masterVolumeSlider.minValue = GameSettings.MinVolume;
            _masterVolumeSlider.maxValue = GameSettings.MaxVolume;
            _musicVolumeSlider.minValue = GameSettings.MinVolume;
            _musicVolumeSlider.maxValue = GameSettings.MaxVolume;
            _sfxVolumeSlider.minValue = GameSettings.MinVolume;
            _sfxVolumeSlider.maxValue = GameSettings.MaxVolume;

            _initialized = true;
            return true;
        }

        /// <summary>Список языков: названия на самих языках, поэтому от текущего языка не зависят.</summary>
        private void FillLanguageOptions()
        {
            var languages = LocalizationService.Languages;
            var labels = new List<string>(languages.Count);
            for (var index = 0; index < languages.Count; index++)
            {
                labels.Add(languages[index].nativeName);
            }

            _languageDropdown.ClearOptions();
            _languageDropdown.AddOptions(labels);
        }

        /// <summary>Подписи, зависящие от языка: режимы окна и пометка текущего разрешения.</summary>
        private void FillLocalizedOptions()
        {
            _screenModeDropdown.ClearOptions();
            _screenModeDropdown.AddOptions(CreateScreenModeLabels());
            FillResolutionOptions();
        }

        private List<string> CreateScreenModeLabels()
        {
            var labels = new List<string>(ScreenModeLabelKeys.Length);
            for (var index = 0; index < ScreenModeLabelKeys.Length; index++)
            {
                labels.Add(LocalizationService.Get(ScreenModeLabelKeys[index]));
            }

            return labels;
        }

        /// <summary>Список разрешений с пометкой текущего; индекс хранится вместе с подписями.</summary>
        private void FillResolutionOptions()
        {
            _resolutions.Clear();
            _resolutions.AddRange(GameSettings.CreateResolutionOptions());

            var currentSuffix = LocalizationService.Get(CurrentResolutionSuffixKey);
            var labels = new List<string>(_resolutions.Count);
            for (var index = 0; index < _resolutions.Count; index++)
            {
                var resolution = _resolutions[index];
                var isCurrent = resolution.x == Screen.width && resolution.y == Screen.height;
                labels.Add(string.Format(
                    ResolutionLabelFormat,
                    resolution.x,
                    resolution.y) + (isCurrent ? currentSuffix : string.Empty));
            }

            _resolutionDropdown.ClearOptions();
            _resolutionDropdown.AddOptions(labels);
        }

        /// <summary>Показывает сохранённые значения без вызова обработчиков.</summary>
        private void RefreshControls()
        {
            _resolutionDropdown.SetValueWithoutNotify(FindResolutionIndex());
            _screenModeDropdown.SetValueWithoutNotify((int)GameSettings.ScreenMode);
            _languageDropdown.SetValueWithoutNotify(FindLanguageIndex());

            _masterVolumeSlider.SetValueWithoutNotify(GameSettings.MasterVolume);
            _musicVolumeSlider.SetValueWithoutNotify(GameSettings.MusicVolume);
            _sfxVolumeSlider.SetValueWithoutNotify(GameSettings.SfxVolume);
            _autoAttackToggle.SetIsOnWithoutNotify(GameSettings.AutoAttack);

            UpdateVolumeText(_masterVolumeValue, GameSettings.MasterVolume);
            UpdateVolumeText(_musicVolumeValue, GameSettings.MusicVolume);
            UpdateVolumeText(_sfxVolumeValue, GameSettings.SfxVolume);
        }

        /// <summary>Индекс сохранённого разрешения или текущего, если сохранения нет.</summary>
        private int FindResolutionIndex()
        {
            var width = GameSettings.HasSavedDisplay ? GameSettings.ResolutionWidth : Screen.width;
            var height = GameSettings.HasSavedDisplay ? GameSettings.ResolutionHeight : Screen.height;
            var index = _resolutions.IndexOf(new Vector2Int(width, height));
            return index >= 0 ? index : 0;
        }

        /// <summary>Индекс выбранного языка в списке; 0, если код неизвестен.</summary>
        private static int FindLanguageIndex()
        {
            var languages = LocalizationService.Languages;
            for (var index = 0; index < languages.Count; index++)
            {
                if (string.Equals(languages[index].code, GameSettings.Language))
                {
                    return index;
                }
            }

            return 0;
        }

        private static void UpdateVolumeText(Text label, float value)
        {
            label.text = string.Format(VolumeLabelFormat, Mathf.RoundToInt(value * PercentScale));
        }

        private void OnLocalizationChanged()
        {
            _labelsRefreshRequested = true;
        }

        private void OnResolutionChanged(int index)
        {
            if (index < 0 || index >= _resolutions.Count)
            {
                return;
            }

            var resolution = _resolutions[index];
            GameSettings.SetDisplay(GameSettings.ScreenMode, resolution.x, resolution.y);
        }

        private void OnScreenModeChanged(int index)
        {
            var screenMode = (ScreenModeOption)index;
            var resolution = _resolutions[FindResolutionIndex()];
            GameSettings.SetDisplay(screenMode, resolution.x, resolution.y);
        }

        private void OnLanguageChanged(int index)
        {
            var languages = LocalizationService.Languages;
            if (index < 0 || index >= languages.Count)
            {
                return;
            }

            GameSettings.SetLanguage(languages[index].code);
        }

        private void OnMasterVolumeChanged(float value)
        {
            GameSettings.SetMasterVolume(value);
            UpdateVolumeText(_masterVolumeValue, value);
        }

        private void OnMusicVolumeChanged(float value)
        {
            GameSettings.SetMusicVolume(value);
            UpdateVolumeText(_musicVolumeValue, value);
        }

        private void OnSfxVolumeChanged(float value)
        {
            GameSettings.SetSfxVolume(value);
            UpdateVolumeText(_sfxVolumeValue, value);
        }

        private void OnAutoAttackChanged(bool value)
        {
            GameSettings.SetAutoAttack(value);
        }

        private void OnCloseClicked()
        {
            Hide();
        }
    }
}
