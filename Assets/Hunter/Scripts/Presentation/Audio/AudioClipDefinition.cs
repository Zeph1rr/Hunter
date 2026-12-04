namespace Hunter.Presentation.Audio
{
    /// <summary>
    /// Описание клипа: путь внутри Resources, базовая громкость,
    /// на которую умножается громкость канала из настроек, и усиление тихой записи.
    /// </summary>
    public readonly struct AudioClipDefinition
    {
        public AudioClipDefinition(string resourcePath, float gain, float boostDecibels = 0f)
        {
            ResourcePath = resourcePath;
            Gain = gain;
            BoostDecibels = boostDecibels;
        }

        /// <summary>Путь внутри Resources без расширения, например «Audio/Sounds/Ambient/Campfire».</summary>
        public string ResourcePath { get; }

        /// <summary>Базовая громкость клипа, 0…1.</summary>
        public float Gain { get; }

        /// <summary>
        /// Усиление тихой записи перед воспроизведением, дБ; 0 — клип играет как есть.
        /// Громкость <see cref="UnityEngine.AudioSource"/> не поднимается выше 1, поэтому
        /// тихие записи усиливаются копией клипа с мягким лимитером.
        /// </summary>
        public float BoostDecibels { get; }
    }
}
