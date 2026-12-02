using System;

namespace Hunter.Presentation.Menu
{
    /// <summary>
    /// Сохраняемые настройки игры: файл Saves/settings.json.
    /// Имена полей совпадают с ключами JSON, поэтому они публичные и без подчёркивания.
    /// </summary>
    [Serializable]
    public sealed class GameSettingsData
    {
        /// <summary>Общая громкость, 0…1.</summary>
        public float masterVolume;

        /// <summary>Громкость музыки, 0…1.</summary>
        public float musicVolume;

        /// <summary>Громкость звуковых эффектов, 0…1.</summary>
        public float sfxVolume;

        /// <summary>Режим окна в значениях ScreenModeOption.</summary>
        public int screenMode;

        /// <summary>Ширина окна; 0 — разрешение не сохранялось.</summary>
        public int resolutionWidth;

        /// <summary>Высота окна; 0 — разрешение не сохранялось.</summary>
        public int resolutionHeight;

        /// <summary>Код языка интерфейса: «ru», «en».</summary>
        public string languageCode;

        /// <summary>Автоматическая атака ближайшей цели без нажатия ЛКМ.</summary>
        public bool autoAttack;
    }
}
