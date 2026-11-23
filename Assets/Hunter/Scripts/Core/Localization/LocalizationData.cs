using System;

namespace Hunter.Core.Localization
{
    /// <summary>
    /// Язык интерфейса из файла переводов: код для сохранения настроек и подпись в списке выбора.
    /// Имена полей совпадают с ключами JSON, поэтому они публичные и без подчёркивания.
    /// </summary>
    [Serializable]
    public sealed class LanguageDefinition
    {
        /// <summary>Код языка: «ru», «en».</summary>
        public string code;

        /// <summary>Название языка на нём самом: «Русский», «English».</summary>
        public string nativeName;
    }

    /// <summary>
    /// Одна строка перевода: ключ и значения в порядке массива languages файла переводов.
    /// Имена полей совпадают с ключами JSON.
    /// </summary>
    [Serializable]
    public sealed class TranslationEntry
    {
        /// <summary>Ключ строки, например «menu.new_game».</summary>
        public string key;

        /// <summary>Значения по одному на язык в порядке languages.</summary>
        public string[] values;
    }

    /// <summary>
    /// Содержимое Assets/Hunter/Resources/translations.json.
    /// Имена полей совпадают с ключами JSON.
    /// </summary>
    [Serializable]
    public sealed class TranslationFile
    {
        /// <summary>Поддерживаемые языки в порядке значений в каждой строке.</summary>
        public LanguageDefinition[] languages;

        /// <summary>Строки перевода.</summary>
        public TranslationEntry[] entries;
    }
}
