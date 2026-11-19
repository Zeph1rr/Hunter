using System.Collections.Generic;
using UnityEngine;

namespace Hunter.Presentation.Menu
{
    /// <summary>Режим отображения окна игры: оконный, без рамки или полноэкранный.</summary>
    public enum ScreenModeOption
    {
        Windowed = 0,
        Borderless = 1,
        Fullscreen = 2
    }

    /// <summary>Язык интерфейса. Пока только сохраняется: локализации в MVP нет.</summary>
    public enum LanguageOption
    {
        Russian = 0,
        English = 1
    }

    /// <summary>
    /// Пользовательские настройки игры: громкость и параметры окна.
    /// Значения хранятся в PlayerPrefs, поэтому переживают перезапуск,
    /// а статическое состояние доступно из любой сцены.
    /// </summary>
    public static class GameSettings
    {
        private const string MasterVolumeKey = "hunter.settings.masterVolume";
        private const string MusicVolumeKey = "hunter.settings.musicVolume";
        private const string SfxVolumeKey = "hunter.settings.sfxVolume";
        private const string ScreenModeKey = "hunter.settings.screenMode";
        private const string ResolutionWidthKey = "hunter.settings.resolutionWidth";
        private const string ResolutionHeightKey = "hunter.settings.resolutionHeight";
        private const string LanguageKey = "hunter.settings.language";

        /// <summary>Допустимый диапазон громкости: слайдеры тоже работают в нём.</summary>
        public const float MinVolume = 0f;
        public const float MaxVolume = 1f;

        public const float DefaultMasterVolume = 1f;
        public const float DefaultMusicVolume = 0.8f;
        public const float DefaultSfxVolume = 1f;
        public const ScreenModeOption DefaultScreenMode = ScreenModeOption.Borderless;
        public const LanguageOption DefaultLanguage = LanguageOption.Russian;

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

        public static float MasterVolume { get; private set; } = DefaultMasterVolume;

        public static float MusicVolume { get; private set; } = DefaultMusicVolume;

        public static float SfxVolume { get; private set; } = DefaultSfxVolume;

        public static ScreenModeOption ScreenMode { get; private set; } = DefaultScreenMode;

        public static LanguageOption Language { get; private set; } = DefaultLanguage;

        /// <summary>В PlayerPrefs уже лежит разрешение: при запуске его нужно применить.</summary>
        public static bool HasSavedDisplay { get; private set; }

        public static int ResolutionWidth { get; private set; }

        public static int ResolutionHeight { get; private set; }

        /// <summary>Читает сохранённые значения и сразу применяет общую громкость.</summary>
        public static void Load()
        {
            MasterVolume = ClampVolume(PlayerPrefs.GetFloat(MasterVolumeKey, DefaultMasterVolume));
            MusicVolume = ClampVolume(PlayerPrefs.GetFloat(MusicVolumeKey, DefaultMusicVolume));
            SfxVolume = ClampVolume(PlayerPrefs.GetFloat(SfxVolumeKey, DefaultSfxVolume));
            ScreenMode = (ScreenModeOption)PlayerPrefs.GetInt(ScreenModeKey, (int)DefaultScreenMode);
            Language = (LanguageOption)PlayerPrefs.GetInt(LanguageKey, (int)DefaultLanguage);
            HasSavedDisplay = PlayerPrefs.HasKey(ResolutionWidthKey) && PlayerPrefs.HasKey(ResolutionHeightKey);
            ResolutionWidth = PlayerPrefs.GetInt(ResolutionWidthKey, 0);
            ResolutionHeight = PlayerPrefs.GetInt(ResolutionHeightKey, 0);

            ApplyMasterVolume();
        }

        public static void SetMasterVolume(float value)
        {
            MasterVolume = ClampVolume(value);
            PlayerPrefs.SetFloat(MasterVolumeKey, MasterVolume);
            ApplyMasterVolume();
        }

        public static void SetMusicVolume(float value)
        {
            // Музыки в MVP нет: значение только сохраняется для будущих источников звука.
            MusicVolume = ClampVolume(value);
            PlayerPrefs.SetFloat(MusicVolumeKey, MusicVolume);
        }

        public static void SetSfxVolume(float value)
        {
            // Звуковых эффектов в MVP нет: значение только сохраняется.
            SfxVolume = ClampVolume(value);
            PlayerPrefs.SetFloat(SfxVolumeKey, SfxVolume);
        }

        public static void SetLanguage(LanguageOption language)
        {
            // Локализации в MVP нет: выбор запоминается, тексты не меняются.
            Language = language;
            PlayerPrefs.SetInt(LanguageKey, (int)language);
        }

        /// <summary>Сохраняет режим и разрешение и сразу применяет их к окну.</summary>
        public static void SetDisplay(ScreenModeOption mode, int width, int height)
        {
            ScreenMode = mode;
            ResolutionWidth = Mathf.Max(width, 0);
            ResolutionHeight = Mathf.Max(height, 0);
            HasSavedDisplay = ResolutionWidth > 0 && ResolutionHeight > 0;

            PlayerPrefs.SetInt(ScreenModeKey, (int)ScreenMode);

            if (HasSavedDisplay)
            {
                PlayerPrefs.SetInt(ResolutionWidthKey, ResolutionWidth);
                PlayerPrefs.SetInt(ResolutionHeightKey, ResolutionHeight);
                Screen.SetResolution(ResolutionWidth, ResolutionHeight, ToFullScreenMode(ScreenMode));
            }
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
    }
}
