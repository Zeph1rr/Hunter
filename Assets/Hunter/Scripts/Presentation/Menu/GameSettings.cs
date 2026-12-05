using System.Collections.Generic;
using System.IO;
using Hunter.Core.Localization;
using Hunter.Presentation.Audio;
using UnityEngine;
using Zeph1rrGameBase.Scripts.Core.SaveLoadSystem;

namespace Hunter.Presentation.Menu
{
    /// <summary>Режим отображения окна игры: оконный, без рамки или полноэкранный.</summary>
    public enum ScreenModeOption
    {
        Windowed = 0,
        Borderless = 1,
        Fullscreen = 2
    }

    /// <summary>
    /// Пользовательские настройки игры: громкость, параметры окна, язык интерфейса и автоатака.
    /// Значения хранятся в файле Saves/settings.json через Zeph1rrGameBase, поэтому переживают
    /// перезапуск, а статическое состояние доступно из любой сцены.
    /// </summary>
    public static class GameSettings
    {
        private const string SaveDirectoryName = "Settings";
        private const string SaveKey = "settings";
        private const string ReadErrorMessage =
            "GameSettings: не удалось прочитать файл настроек, используются значения по умолчанию.";

        /// <summary>Допустимый диапазон громкости: слайдеры тоже работают в нём.</summary>
        public const float MinVolume = 0f;
        public const float MaxVolume = 1f;

        public const float DefaultMasterVolume = 1f;
        public const float DefaultMusicVolume = 0.8f;
        public const float DefaultSfxVolume = 1f;
        public const ScreenModeOption DefaultScreenMode = ScreenModeOption.Borderless;
        public const bool DefaultAutoAttack = false;

        /// <summary>
        /// Запасной список разрешений, если система не вернула ни одного:
        /// от 720p до 4K.
        /// </summary>
        private static readonly Vector2Int[] FallbackResolutions =
        {
            new Vector2Int(1280, 720),
            new Vector2Int(1600, 900),
            new Vector2Int(1920, 1080),
            new Vector2Int(2560, 1440),
            new Vector2Int(3840, 2160)
        };

        private static FileSaveLoadSystem _saveLoadSystem;
        private static bool _saveRequested;

        public static float MasterVolume { get; private set; } = DefaultMasterVolume;

        public static float MusicVolume { get; private set; } = DefaultMusicVolume;

        public static float SfxVolume { get; private set; } = DefaultSfxVolume;

        public static ScreenModeOption ScreenMode { get; private set; } = DefaultScreenMode;

        /// <summary>Код языка интерфейса: «ru», «en» и другие из файла переводов.</summary>
        public static string Language { get; private set; } = LocalizationService.FallbackLanguageCode;

        /// <summary>Автоматическая атака: игрок бьёт ближайшую цель в радиусе без нажатия ЛКМ.</summary>
        public static bool AutoAttack { get; private set; } = DefaultAutoAttack;

        /// <summary>В сохранении уже лежит разрешение: при запуске его нужно применить.</summary>
        public static bool HasSavedDisplay { get; private set; }

        public static int ResolutionWidth { get; private set; }

        public static int ResolutionHeight { get; private set; }

        /// <summary>Полный путь к файлу настроек — для диагностики и проверок.</summary>
        public static string SaveFilePath => Path.Combine(SaveLoad.SaveDirectory, $"{SaveKey}.{SaveLoad.FileExtension}");

        /// <summary>
        /// Читает сохранённые значения, выбирает язык и сразу применяет общую громкость.
        /// Язык по умолчанию — системный, если он есть в файле переводов, иначе английский.
        /// </summary>
        public static void Load()
        {
            var data = ReadData();

            MasterVolume = ClampVolume(data.masterVolume);
            MusicVolume = ClampVolume(data.musicVolume);
            SfxVolume = ClampVolume(data.sfxVolume);
            ScreenMode = IsKnownScreenMode(data.screenMode)
                ? (ScreenModeOption)data.screenMode
                : DefaultScreenMode;
            ResolutionWidth = Mathf.Max(data.resolutionWidth, 0);
            ResolutionHeight = Mathf.Max(data.resolutionHeight, 0);
            HasSavedDisplay = ResolutionWidth > 0 && ResolutionHeight > 0;

            Language = ResolveLanguage(data.languageCode);
            LocalizationService.SetLanguage(Language);

            AutoAttack = data.autoAttack;

            _saveRequested = false;
            ApplyMasterVolume();
            AudioService.SetMusicVolume(MusicVolume);
            AudioService.SetSfxVolume(SfxVolume);
        }

        public static void SetMasterVolume(float value)
        {
            MasterVolume = ClampVolume(value);
            ApplyMasterVolume();
            _saveRequested = true;
        }

        public static void SetMusicVolume(float value)
        {
            // Канал музыки общий с эмбиентом: костёр в меню и на загрузке гаснет вместе с ним.
            MusicVolume = ClampVolume(value);
            AudioService.SetMusicVolume(MusicVolume);
            _saveRequested = true;
        }

        public static void SetSfxVolume(float value)
        {
            SfxVolume = ClampVolume(value);
            AudioService.SetSfxVolume(SfxVolume);
            _saveRequested = true;
        }

        /// <summary>Включает или выключает автоматическую атаку и сохраняет выбор.</summary>
        public static void SetAutoAttack(bool value)
        {
            AutoAttack = value;
            _saveRequested = true;
        }

        /// <summary>Переключает язык интерфейса и сохраняет выбор.</summary>
        public static void SetLanguage(string languageCode)
        {
            LocalizationService.SetLanguage(languageCode);
            Language = LocalizationService.Language;
            _saveRequested = true;
            Flush();
        }

        /// <summary>Сохраняет режим и разрешение и сразу применяет их к окну.</summary>
        public static void SetDisplay(ScreenModeOption mode, int width, int height)
        {
            ScreenMode = mode;
            ResolutionWidth = Mathf.Max(width, 0);
            ResolutionHeight = Mathf.Max(height, 0);
            HasSavedDisplay = ResolutionWidth > 0 && ResolutionHeight > 0;

            if (HasSavedDisplay)
            {
                Screen.SetResolution(ResolutionWidth, ResolutionHeight, ToFullScreenMode(ScreenMode));
            }

            _saveRequested = true;
            Flush();
        }

        /// <summary>Записывает накопленные изменения в файл, если они есть.</summary>
        public static void Flush()
        {
            if (!_saveRequested)
            {
                return;
            }

            _saveRequested = false;
            SaveLoad.Save(SaveKey, new GameSettingsData
            {
                masterVolume = MasterVolume,
                musicVolume = MusicVolume,
                sfxVolume = SfxVolume,
                screenMode = (int)ScreenMode,
                resolutionWidth = HasSavedDisplay ? ResolutionWidth : 0,
                resolutionHeight = HasSavedDisplay ? ResolutionHeight : 0,
                languageCode = Language,
                autoAttack = AutoAttack
            });
        }

        /// <summary>Применяет сохранённое разрешение при запуске, если оно есть.</summary>
        public static void ApplySavedDisplay()
        {
            if (!HasSavedDisplay)
            {
                return;
            }

            Screen.SetResolution(ResolutionWidth, ResolutionHeight, ToFullScreenMode(ScreenMode));
        }

        /// <summary>Список разрешений из системы плюс текущее; отсортирован по возрастанию.</summary>
        public static List<Vector2Int> CreateResolutionOptions()
        {
            var result = new List<Vector2Int>();
            var resolutions = Screen.resolutions;

            for (var index = 0; index < resolutions.Length; index++)
            {
                var resolution = resolutions[index];
                AddUnique(result, new Vector2Int(resolution.width, resolution.height));
            }

            if (result.Count == 0)
            {
                for (var index = 0; index < FallbackResolutions.Length; index++)
                {
                    AddUnique(result, FallbackResolutions[index]);
                }
            }

            // Текущее разрешение может отсутствовать в списке монитора — добавляем, чтобы был выбор.
            AddUnique(result, new Vector2Int(Screen.width, Screen.height));
            result.Sort((left, right) =>
                left.x != right.x ? left.x.CompareTo(right.x) : left.y.CompareTo(right.y));
            return result;
        }

        public static FullScreenMode ToFullScreenMode(ScreenModeOption mode)
        {
            switch (mode)
            {
                case ScreenModeOption.Windowed:
                    return FullScreenMode.Windowed;
                case ScreenModeOption.Fullscreen:
                    return FullScreenMode.ExclusiveFullScreen;
                default:
                    return FullScreenMode.FullScreenWindow;
            }
        }

        /// <summary>Сохраняемые значения: файл, если он есть и разобрался, иначе значения по умолчанию.</summary>
        private static GameSettingsData ReadData()
        {
            if (!File.Exists(SaveFilePath))
            {
                return CreateDefaultData();
            }

            try
            {
                return SaveLoad.Load(SaveKey, CreateDefaultData()) ?? CreateDefaultData();
            }
            catch (System.Exception exception)
            {
                Debug.LogError($"{ReadErrorMessage} {exception.Message}");
                return CreateDefaultData();
            }
        }

        private static GameSettingsData CreateDefaultData()
        {
            return new GameSettingsData
            {
                masterVolume = DefaultMasterVolume,
                musicVolume = DefaultMusicVolume,
                sfxVolume = DefaultSfxVolume,
                screenMode = (int)DefaultScreenMode,
                resolutionWidth = 0,
                resolutionHeight = 0,
                languageCode = string.Empty,
                autoAttack = DefaultAutoAttack
            };
        }

        /// <summary>Сохранённый язык, если он есть в файле переводов, иначе язык по умолчанию.</summary>
        private static string ResolveLanguage(string savedCode)
        {
            var languages = LocalizationService.Languages;
            for (var index = 0; index < languages.Count; index++)
            {
                if (string.Equals(languages[index].code, savedCode))
                {
                    return savedCode;
                }
            }

            return LocalizationService.ResolveDefaultLanguage();
        }

        private static bool IsKnownScreenMode(int value)
        {
            return value >= (int)ScreenModeOption.Windowed && value <= (int)ScreenModeOption.Fullscreen;
        }

        private static void ApplyMasterVolume()
        {
            AudioListener.volume = MasterVolume;
        }

        private static float ClampVolume(float value)
        {
            return Mathf.Clamp(value, MinVolume, MaxVolume);
        }

        private static void AddUnique(List<Vector2Int> resolutions, Vector2Int resolution)
        {
            if (resolution.x <= 0 || resolution.y <= 0 || resolutions.Contains(resolution))
            {
                return;
            }

            resolutions.Add(resolution);
        }

        /// <summary>Система сохранения настроек: JSON-файл в persistentDataPath/Saves.</summary>
        private static FileSaveLoadSystem SaveLoad
        {
            get
            {
                if (_saveLoadSystem == null)
                {
                    _saveLoadSystem = new JsonSaveLoadSystem(
                        Path.Combine(Application.persistentDataPath, SaveDirectoryName));
                    _saveLoadSystem.CreateSaveDirectory();
                }

                return _saveLoadSystem;
            }
        }

        /// <summary>
        /// Настройки читаются до загрузки первой сцены, чтобы язык и громкость
        /// были верными уже на первом кадре. В проекте выключена доменная перезагрузка,
        /// поэтому значения перечитываются в каждом Play Mode.
        /// </summary>
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void LoadOnStartup()
        {
            Load();
            ApplySavedDisplay();
        }
    }
}
