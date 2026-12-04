using System.Collections.Generic;
using UnityEngine;

namespace Hunter.Presentation.Audio
{
    /// <summary>
    /// Реестр звуков: сопоставляет идентификатор с путём в Resources и базовой громкостью,
    /// кэширует загруженные клипы. Тихие записи (например, костёр) усиливаются копией клипа
    /// с мягким лимитером: громкость <see cref="AudioSource"/> не поднимается выше 1.
    /// Клипы лежат в Assets/Hunter/Resources/Audio/... .
    /// </summary>
    public static class AudioCatalog
    {
        /// <summary>Порог лимитера: сигнал тише играет без изменений, громче — плавно сжимается.</summary>
        private const float LimiterThreshold = 0.7f;

        /// <summary>Потолок лимитера: пик усиленного клипа не доходит до 1 и не щёлкает.</summary>
        private const float LimiterCeiling = 0.98f;

        private const string BoostedNameSuffix = " (boosted)";
        private const string MissingDefinitionMessage = "AudioCatalog: нет описания для звука ";
        private const string MissingClipMessage = "AudioCatalog: в Resources нет клипа ";
        private const string UnreadableClipMessage = "AudioCatalog: не удалось прочитать клип для усиления ";

        private static readonly Dictionary<AudioClipId, AudioClipDefinition> Definitions =
            new Dictionary<AudioClipId, AudioClipDefinition>
            {
                // Запись костра очень тихая (RMS около -51 дБ), поэтому усиливаем её на 28 дБ.
                [AudioClipId.AmbientCampfire] =
                    new AudioClipDefinition("Audio/Sounds/Ambient/Campfire", 1f, 28f),
                [AudioClipId.MusicMainMenu] =
                    new AudioClipDefinition("Audio/Music/MainMenu", 1f),
                [AudioClipId.MusicGameplay] =
                    new AudioClipDefinition("Audio/Music/Gameplay", 1f)
            };

        private static readonly Dictionary<AudioClipId, AudioClip> Clips =
            new Dictionary<AudioClipId, AudioClip>();

        /// <summary>Клипы, созданные усилением: их нужно уничтожать вручную.</summary>
        private static readonly HashSet<AudioClip> GeneratedClips = new HashSet<AudioClip>();

        private static readonly HashSet<AudioClipId> ReportedMissing = new HashSet<AudioClipId>();

        private static readonly HashSet<AudioClipId> ReportedUnreadable = new HashSet<AudioClipId>();

        /// <summary>Все описанные идентификаторы, кроме None: используется в проверках полноты реестра.</summary>
        public static IEnumerable<AudioClipId> DescribedIds => Definitions.Keys;

        /// <summary>Возвращает описание клипа, если идентификатор зарегистрирован.</summary>
        public static bool TryGetDefinition(AudioClipId clipId, out AudioClipDefinition definition)
        {
            return Definitions.TryGetValue(clipId, out definition);
        }

        /// <summary>Базовая громкость клипа; для незарегистрированных — 1.</summary>
        public static float GainOf(AudioClipId clipId)
        {
            return Definitions.TryGetValue(clipId, out var definition) ? definition.Gain : 1f;
        }

        /// <summary>
        /// Грузит готовый к воспроизведению клип и кэширует его; тихие записи усилены,
        /// если в описании задано <see cref="AudioClipDefinition.BoostDecibels"/>.
        /// </summary>
        public static AudioClip LoadClip(AudioClipId clipId)
        {
            if (clipId == AudioClipId.None)
            {
                return null;
            }

            if (Clips.TryGetValue(clipId, out var cached))
            {
                return cached;
            }

            if (!Definitions.TryGetValue(clipId, out var definition))
            {
                Debug.LogError(MissingDefinitionMessage + clipId);
                return null;
            }

            var clip = Resources.Load<AudioClip>(definition.ResourcePath);
            if (clip == null)
            {
                // Об одном и том же отсутствующем клипе сообщаем один раз, чтобы не засорять консоль.
                if (ReportedMissing.Add(clipId))
                {
                    Debug.LogError(MissingClipMessage + definition.ResourcePath);
                }

                return null;
            }

            if (definition.BoostDecibels > 0f)
            {
                clip = EncodeBoosting(clipId, clip, definition.BoostDecibels);
            }

            Clips[clipId] = clip;
            return clip;
        }

        /// <summary>
        /// Усиливает клип копией с мягким лимитером. Если данные недоступны
        /// (например, клип потоковый), возвращает исходный клип и пишет предупреждение один раз.
        /// </summary>
        private static AudioClip EncodeBoosting(AudioClipId clipId, AudioClip source, float boostDecibels)
        {
            var data = new float[source.samples * source.channels];
            if (!source.GetData(data, 0))
            {
                if (ReportedUnreadable.Add(clipId))
                {
                    Debug.LogWarning(UnreadableClipMessage + clipId);
                }

                return source;
            }

            var gain = Mathf.Pow(10f, boostDecibels / 20f);
            for (var index = 0; index < data.Length; index++)
            {
                data[index] = Limit(data[index] * gain);
            }

            var boosted = AudioClip.Create(
                source.name + BoostedNameSuffix,
                source.samples,
                source.channels,
                source.frequency,
                false);
            boosted.SetData(data, 0);
            GeneratedClips.Add(boosted);
            return boosted;
        }

        /// <summary>Ниже порога сигнал не меняется, выше — плавно приближается к потолку.</summary>
        private static float Limit(float value)
        {
            var magnitude = Mathf.Abs(value);
            if (magnitude <= LimiterThreshold)
            {
                return value;
            }

            var headroom = LimiterCeiling - LimiterThreshold;
            var excess = magnitude - LimiterThreshold;
            var limited = LimiterThreshold + headroom * (float)System.Math.Tanh(excess / headroom);
            return Mathf.Sign(value) * limited;
        }

        /// <summary>
        /// Сбрасывает кэш перед первым кадром: в проекте выключена доменная перезагрузка,
        /// и ссылки на клипы прошлой Play Mode иначе остались бы в статике.
        /// </summary>
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void ResetCache()
        {
            foreach (var clip in GeneratedClips)
            {
                if (clip != null)
                {
                    Object.Destroy(clip);
                }
            }

            GeneratedClips.Clear();
            Clips.Clear();
            ReportedMissing.Clear();
            ReportedUnreadable.Clear();
        }
    }
}
