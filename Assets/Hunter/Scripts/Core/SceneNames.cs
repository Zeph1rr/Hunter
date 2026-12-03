namespace Hunter.Core
{
    /// <summary>
    /// Имена сцен, между которыми переключается игра.
    /// Совпадают с именами файлов в Assets/Hunter/Scenes и порядком в Build Settings.
    /// </summary>
    public static class SceneNames
    {
        /// <summary>Главное меню: открывается при запуске игры и при выходе из охоты.</summary>
        public const string MainMenu = "MainMenu";

        /// <summary>Сцена охоты: арена, игрок, волны и экраны охоты.</summary>
        public const string Gameplay = "Gameplay";

        /// <summary>Поселение между охотами: здания, ресурсы и переходы.</summary>
        public const string Tribe = "Tribe";
    }
}
