using UnityEngine;

namespace Hunter.Presentation.Audio
{
    /// <summary>
    /// Единая точка воспроизведения звука. Создаёт один постоянный объект
    /// (<see cref="AudioServiceHost"/>) с источниками музыки, эмбиента и эффектов,
    /// который переживает смену сцен, поэтому фоновый звук не обрывается на переходах.
    /// </summary>
    public static class AudioService
    {
        /// <summary>Кроссфейд музыки по умолчанию.</summary>
        public const float DefaultMusicFadeSeconds = 1f;

        /// <summary>Плавное появление и затухание эмбиента.</summary>
        public const float DefaultAmbientFadeSeconds = 0.6f;

        private const string HostObjectName = "AudioService";

        private static readonly AudioOwnerStack AmbientOwners = new AudioOwnerStack();
        private static readonly AudioOwnerStack MusicOwners = new AudioOwnerStack();

        private static AudioServiceHost _host;
        private static bool _isQuitting;

        /// <summary>Громкость музыки и эмбиента, 0…1; задаётся из GameSettings.</summary>
        public static float MusicVolume { get; private set; } = 1f;

        /// <summary>Громкость звуковых эффектов, 0…1; задаётся из GameSettings.</summary>
        public static float SfxVolume { get; private set; } = 1f;

        public static void SetMusicVolume(float value)
        {
            MusicVolume = Mathf.Clamp01(value);
        }

        public static void SetSfxVolume(float value)
        {
            SfxVolume = Mathf.Clamp01(value);
        }

        /// <summary>Включает музыку с кроссфейдом; None останавливает текущую.</summary>
        public static void PlayMusic(AudioClipId clipId, float fadeSeconds = DefaultMusicFadeSeconds)
        {
            if (clipId == AudioClipId.None)
            {
                StopMusic(fadeSeconds);
                return;
            }

            Host?.PlayLoop(LoopChannel.Music, clipId, fadeSeconds);
        }

        /// <summary>Плавно выключает музыку.</summary>
        public static void StopMusic(float fadeSeconds = DefaultMusicFadeSeconds)
        {
            Host?.StopLoop(LoopChannel.Music, fadeSeconds);
        }

        /// <summary>
        /// Просит музыку для владельца (сцены). Пока запрос жив, трек играет;
        /// повторный запрос того же трека не перезапускает воспроизведение.
        /// </summary>
        public static void RequestMusic(object owner, AudioClipId clipId)
        {
            if (_isQuitting)
            {
                return;
            }

            var previous = MusicOwners.Desired;
            MusicOwners.Request(owner, clipId);
            ApplyMusic(previous, MusicOwners.Desired);
        }

        /// <summary>Снимает запрос музыки; когда владельцев не остаётся, трек плавно гаснет.</summary>
        public static void ReleaseMusic(object owner)
        {
            if (_isQuitting)
            {
                return;
            }

            var previous = MusicOwners.Desired;
            if (!MusicOwners.Release(owner))
            {
                return;
            }

            ApplyMusic(previous, MusicOwners.Desired);
        }

        /// <summary>
        /// Просит эмбиент для владельца (сцены или оверлея). Пока запрос жив, трек играет;
        /// повторный запрос того же трека не перезапускает воспроизведение.
        /// </summary>
        public static void RequestAmbient(object owner, AudioClipId clipId)
        {
            if (_isQuitting)
            {
                return;
            }

            var previous = AmbientOwners.Desired;
            AmbientOwners.Request(owner, clipId);
            ApplyAmbient(previous, AmbientOwners.Desired);
        }

        /// <summary>Снимает запрос эмбиента; когда владельцев не остаётся, трек плавно гаснет.</summary>
        public static void ReleaseAmbient(object owner)
        {
            if (_isQuitting)
            {
                return;
            }

            var previous = AmbientOwners.Desired;
            if (!AmbientOwners.Release(owner))
            {
                return;
            }

            ApplyAmbient(previous, AmbientOwners.Desired);
        }

        /// <summary>Проигрывает звуковой эффект поверх музыки и эмбиента.</summary>
        public static void PlaySfx(AudioClipId clipId, float volumeScale = 1f)
        {
            if (clipId == AudioClipId.None)
            {
                return;
            }

            Host?.PlaySfx(clipId, Mathf.Clamp01(volumeScale));
        }

        /// <summary>Останавливает музыку, эмбиент и эффекты и забывает владельцев.</summary>
        public static void StopAll(float fadeSeconds = DefaultAmbientFadeSeconds)
        {
            MusicOwners.Clear();
            AmbientOwners.Clear();
            Host?.StopAll(fadeSeconds);
        }

        private static void ApplyMusic(AudioClipId previous, AudioClipId desired)
        {
            if (previous == desired)
            {
                // Трек не изменился: соседние сцены передают друг другу ту же музыку.
                return;
            }

            if (desired == AudioClipId.None)
            {
                Host?.StopLoop(LoopChannel.Music, DefaultMusicFadeSeconds);
                return;
            }

            Host?.PlayLoop(LoopChannel.Music, desired, DefaultMusicFadeSeconds);
        }

        private static void ApplyAmbient(AudioClipId previous, AudioClipId desired)
        {
            if (previous == desired)
            {
                // Трек не изменился: меню и загрузочный экран передают друг другу тот же звук.
                return;
            }

            if (desired == AudioClipId.None)
            {
                Host?.StopLoop(LoopChannel.Ambient, DefaultAmbientFadeSeconds);
                return;
            }

            Host?.PlayLoop(LoopChannel.Ambient, desired, DefaultAmbientFadeSeconds);
        }

        /// <summary>Постоянный объект звука: создаётся при первом обращении.</summary>
        private static AudioServiceHost Host
        {
            get
            {
                if (_isQuitting)
                {
                    return null;
                }

                if (_host != null)
                {
                    return _host;
                }

                _host = Object.FindAnyObjectByType<AudioServiceHost>();
                if (_host != null)
                {
                    return _host;
                }

                var hostObject = new GameObject(HostObjectName);
                Object.DontDestroyOnLoad(hostObject);
                _host = hostObject.AddComponent<AudioServiceHost>();
                return _host;
            }
        }

        /// <summary>Выход из игры: новые объекты звука уже не нужны.</summary>
        internal static void NotifyQuitting()
        {
            _isQuitting = true;
        }

        /// <summary>Объект звука уничтожен (выход из Play Mode): забываем ссылку.</summary>
        internal static void ReleaseHost(AudioServiceHost host)
        {
            if (ReferenceEquals(_host, host))
            {
                _host = null;
            }
        }

        /// <summary>
        /// Сбрасывает статическое состояние перед первым кадром: доменная перезагрузка
        /// в проекте выключена, и ссылки прошлой Play Mode иначе пережили бы перезапуск.
        /// </summary>
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void ResetStatics()
        {
            _host = null;
            _isQuitting = false;
            MusicOwners.Clear();
            AmbientOwners.Clear();
        }
    }
}
