using System;
using System.Collections.Generic;
using UnityEngine;

namespace Hunter.Core.Localization
{
    /// <summary>
    /// Разобранный файл переводов: языки, строки по ключам и поиск с откатом на запасной язык.
    /// Не зависит от сцены и от Resources, поэтому проверяется тестами.
    /// </summary>
    public sealed class LocalizationTable
    {
        private readonly LanguageDefinition[] _languages;
        private readonly Dictionary<string, string[]> _entries;
        private readonly List<string> _keys;

        private LocalizationTable(
            LanguageDefinition[] languages,
            Dictionary<string, string[]> entries,
            List<string> keys)
        {
            _languages = languages;
            _entries = entries;
            _keys = keys;
        }

        /// <summary>Поддерживаемые языки в порядке значений в строках перевода.</summary>
        public IReadOnlyList<LanguageDefinition> Languages => _languages;

        /// <summary>Все ключи файла переводов в порядке появления.</summary>
        public IReadOnlyList<string> Keys => _keys;

        /// <summary>Количество языков; столько же значений должно быть в каждой строке.</summary>
        public int LanguageCount => _languages.Length;

        /// <summary>
        /// Разбирает JSON файла переводов. Возвращает null, если файл пуст или не разобрался, —
        /// вызывающая сторона решает, что показать вместо переводов.
        /// </summary>
        public static LocalizationTable FromJson(string json)
        {
            if (string.IsNullOrWhiteSpace(json))
            {
                Debug.LogError("[Localization] файл переводов пуст.");
                return null;
            }

            TranslationFile file;
            try
            {
                file = JsonUtility.FromJson<TranslationFile>(json);
            }
            catch (Exception exception)
            {
                Debug.LogError($"[Localization] файл переводов не разобрался: {exception.Message}");
                return null;
            }

            if (file == null || file.languages == null || file.languages.Length == 0)
            {
                Debug.LogError("[Localization] в файле переводов нет списка языков.");
                return null;
            }

            var entries = new Dictionary<string, string[]>(file.entries != null ? file.entries.Length : 0);
            var keys = new List<string>(entries.Count);

            if (file.entries != null)
            {
                foreach (var entry in file.entries)
                {
                    if (entry == null || string.IsNullOrEmpty(entry.key))
                    {
                        Debug.LogError("[Localization] в файле переводов есть строка без ключа.");
                        continue;
                    }

                    if (entries.ContainsKey(entry.key))
                    {
                        Debug.LogError($"[Localization] ключ «{entry.key}» повторяется, используется первое значение.");
                        continue;
                    }

                    if (entry.values == null || entry.values.Length != file.languages.Length)
                    {
                        Debug.LogError(
                            $"[Localization] у ключа «{entry.key}» {entry.values?.Length ?? 0} значений " +
                            $"при {file.languages.Length} языках.");
                        continue;
                    }

                    entries.Add(entry.key, entry.values);
                    keys.Add(entry.key);
                }
            }

            return new LocalizationTable(file.languages, entries, keys);
        }

        /// <summary>Индекс языка по коду; −1, если такого языка нет.</summary>
        public int IndexOf(string languageCode)
        {
            if (string.IsNullOrEmpty(languageCode))
            {
                return -1;
            }

            for (var index = 0; index < _languages.Length; index++)
            {
                if (string.Equals(_languages[index].code, languageCode))
                {
                    return index;
                }
            }

            return -1;
        }

        /// <summary>Есть ли строка с таким ключом.</summary>
        public bool Contains(string key)
        {
            return !string.IsNullOrEmpty(key) && _entries.ContainsKey(key);
        }

        /// <summary>
        /// Перевод ключа. Если для языка нет значения, берётся запасной язык;
        /// если значения нет нигде, возвращается сам ключ, чтобы пропуск был виден.
        /// </summary>
        public string Get(string key, int languageIndex, int fallbackIndex)
        {
            if (string.IsNullOrEmpty(key))
            {
                return string.Empty;
            }

            if (!_entries.TryGetValue(key, out var values))
            {
                Debug.LogError($"[Localization] нет строки для ключа «{key}».");
                return key;
            }

            var value = ReadValue(values, languageIndex);
            if (!string.IsNullOrEmpty(value))
            {
                return value;
            }

            value = ReadValue(values, fallbackIndex);
            return string.IsNullOrEmpty(value) ? key : value;
        }

        private static string ReadValue(string[] values, int index)
        {
            return index >= 0 && index < values.Length ? values[index] : string.Empty;
        }
    }
}
