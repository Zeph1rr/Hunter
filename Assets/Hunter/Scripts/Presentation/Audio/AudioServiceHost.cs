using System.Collections;
using UnityEngine;

namespace Hunter.Presentation.Audio
{
    /// <summary>Зацикленный канал: музыка или эмбиент. У каждого канала два источника для кроссфейда.</summary>
    internal enum LoopChannel
    {
        Music = 0,
        Ambient = 1
    }

    /// <summary>
    /// Постоянный объект звука: два источника на зацикленный канал для кроссфейда
    /// и один источник для эффектов. Создаётся <see cref="AudioService"/>-ом
    /// и переживает смену сцен.
    /// </summary>
    internal sealed class AudioServiceHost : MonoBehaviour
    {
        private const int CrossfadeSourceCount = 2;
        private const int LoopChannelCount = 2;
        private const float SilentWeight = 0f;
        private const float AudibleWeight = 1f;

        /// <summary>Состояние одного зацикленного канала: источники, их веса и текущий кроссфейд.</summary>
        private sealed class LoopState
        {
            public readonly AudioSource[] Sources = new AudioSource[CrossfadeSourceCount];
            public readonly float[] Weights = new float[CrossfadeSourceCount];
            public readonly float[] Gains = new float[CrossfadeSourceCount];
            public int FrontSlot = -1;
            public Coroutine Fade;
        }

        private readonly LoopState[] _channels = new LoopState[LoopChannelCount];
        private AudioSource _sfxSource;

        private void Awake()
        {
            for (var channel = 0; channel < LoopChannelCount; channel++)
            {
                var state = new LoopState();
                for (var slot = 0; slot < CrossfadeSourceCount; slot++)
                {
                    var source = CreateSource();
                    source.loop = true;
                    state.Sources[slot] = source;
                    state.Gains[slot] = 1f;
                }

                _channels[channel] = state;
            }

            _sfxSource = CreateSource();
        }

        private void Update()
        {
            var musicVolume = AudioService.MusicVolume;
            ApplyChannelVolume(_channels[(int)LoopChannel.Music], musicVolume);
            ApplyChannelVolume(_channels[(int)LoopChannel.Ambient], musicVolume);

            if (_sfxSource != null)
            {
                _sfxSource.volume = AudioService.SfxVolume;
            }
        }

        private void OnApplicationQuit()
        {
            AudioService.NotifyQuitting();
        }

        private void OnDestroy()
        {
            // Объект живёт до выхода из игры: после него новые источники не создаём.
            AudioService.NotifyQuitting();
            AudioService.ReleaseHost(this);
        }

        /// <summary>Включает зацикленный трек с кроссфейдом; тот же трек не перезапускается.</summary>
        internal void PlayLoop(LoopChannel channel, AudioClipId clipId, float fadeSeconds)
        {
            var state = _channels[(int)channel];
            var clip = AudioCatalog.LoadClip(clipId);
            if (clip == null)
            {
                StopLoop(channel, fadeSeconds);
                return;
            }

            var front = state.FrontSlot;
            if (front >= 0 && state.Sources[front].clip == clip &&
                (state.Fade != null || state.Sources[front].isPlaying))
            {
                // Тот же трек уже звучит: не перезапускаем, иначе звук «дёрнется» на переходе.
                return;
            }

            CancelFade(state);

            var targetSlot = ChooseTargetSlot(state);
            var source = state.Sources[targetSlot];
            source.clip = clip;
            source.loop = true;
            source.Play();

            state.Gains[targetSlot] = AudioCatalog.GainOf(clipId);
            state.FrontSlot = targetSlot;
            state.Fade = StartCoroutine(CrossfadeRoutine(state, targetSlot, fadeSeconds));
        }

        /// <summary>Плавно выключает зацикленный канал.</summary>
        internal void StopLoop(LoopChannel channel, float fadeSeconds)
        {
            var state = _channels[(int)channel];
            CancelFade(state);
            state.FrontSlot = -1;

            if (!HasSound(state))
            {
                return;
            }

            state.Fade = StartCoroutine(CrossfadeRoutine(state, -1, fadeSeconds));
        }

        /// <summary>Проигрывает эффект один раз поверх зацикленных каналов.</summary>
        internal void PlaySfx(AudioClipId clipId, float volumeScale)
        {
            var clip = AudioCatalog.LoadClip(clipId);
            if (clip == null || _sfxSource == null)
            {
                return;
            }

            _sfxSource.PlayOneShot(clip, volumeScale);
        }

        /// <summary>Останавливает все каналы; используется при выходе из игры.</summary>
        internal void StopAll(float fadeSeconds)
        {
            StopLoop(LoopChannel.Music, fadeSeconds);
            StopLoop(LoopChannel.Ambient, fadeSeconds);

            if (_sfxSource != null)
            {
                _sfxSource.Stop();
            }
        }

        /// <summary>Громкость источника = вес кроссфейда × громкость клипа × громкость канала.</summary>
        private static void ApplyChannelVolume(LoopState state, float channelVolume)
        {
            for (var slot = 0; slot < CrossfadeSourceCount; slot++)
            {
                var source = state.Sources[slot];
                if (source == null)
                {
                    continue;
                }

                source.volume = Mathf.Clamp01(state.Weights[slot] * state.Gains[slot] * channelVolume);
            }
        }

        private AudioSource CreateSource()
        {
            var source = gameObject.AddComponent<AudioSource>();
            source.playOnAwake = false;
            source.loop = false;
            source.spatialBlend = 0f;
            source.volume = SilentWeight;
            return source;
        }

        /// <summary>Новый трек идёт в источник с меньшим весом, чтобы не оборвать звучащий.</summary>
        private static int ChooseTargetSlot(LoopState state)
        {
            return state.Weights[0] <= state.Weights[1] ? 0 : 1;
        }

        private static bool HasSound(LoopState state)
        {
            return state.FrontSlot >= 0 ||
                   state.Weights[0] > SilentWeight ||
                   state.Weights[1] > SilentWeight ||
                   state.Sources[0].clip != null ||
                   state.Sources[1].clip != null;
        }

        private void CancelFade(LoopState state)
        {
            if (state.Fade == null)
            {
                return;
            }

            StopCoroutine(state.Fade);
            state.Fade = null;
        }

        /// <summary>
        /// Ведёт веса источников к целевому: targetSlot — новый трек, -1 — тишина.
        /// По завершении останавливает и очищает источники, которые больше не нужны.
        /// </summary>
        private static IEnumerator CrossfadeRoutine(LoopState state, int targetSlot, float duration)
        {
            var startWeights = new float[CrossfadeSourceCount];
            for (var slot = 0; slot < CrossfadeSourceCount; slot++)
            {
                startWeights[slot] = state.Weights[slot];
            }

            if (duration > 0f)
            {
                var elapsed = 0f;
                while (elapsed < duration)
                {
                    elapsed += Time.unscaledDeltaTime;
                    var progress = Mathf.Clamp01(elapsed / duration);
                    for (var slot = 0; slot < CrossfadeSourceCount; slot++)
                    {
                        var targetWeight = slot == targetSlot ? AudibleWeight : SilentWeight;
                        state.Weights[slot] = Mathf.Lerp(startWeights[slot], targetWeight, progress);
                    }

                    yield return null;
                }
            }

            for (var slot = 0; slot < CrossfadeSourceCount; slot++)
            {
                var isTarget = slot == targetSlot;
                state.Weights[slot] = isTarget ? AudibleWeight : SilentWeight;
                if (isTarget)
                {
                    continue;
                }

                var source = state.Sources[slot];
                if (source == null)
                {
                    continue;
                }

                if (source.isPlaying)
                {
                    source.Stop();
                }

                source.clip = null;
                state.Gains[slot] = 1f;
            }

            state.Fade = null;
        }
    }
}
