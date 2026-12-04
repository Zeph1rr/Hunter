namespace Hunter.Presentation.Audio
{
    /// <summary>
    /// Идентификаторы звуков. Значение <see cref="None"/> означает «звук не выбран».
    /// Новый звук добавляется сюда и описывается в <see cref="AudioCatalog"/>.
    /// </summary>
    public enum AudioClipId
    {
        None = 0,

        /// <summary>Фоновый костёр главного меню и загрузочного экрана.</summary>
        AmbientCampfire = 1,

        /// <summary>Музыка главного меню и загрузочного экрана при выходе из меню.</summary>
        MusicMainMenu = 2,

        /// <summary>Музыка охоты.</summary>
        MusicGameplay = 3
    }
}
