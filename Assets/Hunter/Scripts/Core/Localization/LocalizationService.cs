using System;
using System.Collections.Generic;
using UnityEngine;

namespace Hunter.Core.Localization
{
    /// <summary>
    /// Перевод интерфейса: читает файл Resources/translations.json, хранит текущий язык
    /// и сообщает подписчикам о его смене, чтобы уже нарисованный текст перевёлся сразу.
    /// Статическое состояние сбрасывается перед загрузкой сцены: доменная перезагрузка в проекте выключена.
    /// </summary>
    public static class LocalizationService
    {
        /// <summary>Имя файла переводов в Resources без расширения.</summary>
        public const string TranslationsResourcePath = "translations";

        /// <summary>Язык, на который откатываются строки и выбор языка.</summary>
        public const string FallbackLanguageCode = "en";

        /// <summary>Код русского языка.</summary>
        public const string RussianLanguageCode = "ru";

        /// <summary>Код английского языка.</summary>
        public const string EnglishLanguageCode = "en";

        private static LocalizationTable _table;
        private static string _language = string.Empty;

        /// <summary>Смена языка интерфейса: подписчики перерисовывают свои подписи.</summary>
        public static event Action LanguageChanged;

        /// <summary>Поддерживаемые языки в порядке файла переводов.</summary>
        public static IReadOnlyList<LanguageDefinition> Languages
        {
            get
            {
                Initialize();
                return _table != null ? _table.Languages : Array.Empty<LanguageDefinition>();
            }
        }

        /// <summary>Текущий код языка интерфейса.</summary>
        public static string Language
        {
            get
            {
                Initialize();
                return _language;
            }
        }

        /// <summary>Сбрасывает статику и читает файл переводов; повторный вызов ничего не делает.</summary>
        public static void Initialize()
        {
            if (_table != null)
            {
                return;
            }

            var asset = Resources.Load<TextAsset>(TranslationsResourcePath);
            if (asset == null)
            {
                Debug.LogError($"[Localization] не найден Resources/{TranslationsResourcePath}.json.");
                return;
            }

            _table = LocalizationTable.FromJson(asset.text);
            if (_table == null)
            {
                return;
            }

            _language = ResolveLanguageCode(
                Application.systemLanguage,
                CollectCodes(_table),
                FallbackLanguageCode);
        }

        /// <summary>Перевод по ключу. Если таблицы нет, возвращается ключ: пропуск видно на экране.</summary>
        public static string Get(string key)
        {
            Initialize();

            if (_table == null)
            {
                return key;
            }

            var fallbackIndex = _table.IndexOf(FallbackLanguageCode);
            return _table.Get(key, _table.IndexOf(_language), fallbackIndex);
        }

        /// <summary>Перевод с подстановкой значений: строки формата живут в файле переводов.</summary>
        public static string Format(string key, params object[] args)
        {
            return string.Format(Get(key), args);
        }

        /// <summary>
        /// Переключает язык и оповещает подписчиков. Неизвестный код заменяется запасным языком.
        /// </summary>
        public static void SetLanguage(string languageCode)
        {
            Initialize();

            var next = NormalizeLanguageCode(languageCode);
            if (string.Equals(_language, next, StringComparison.Ordinal))
            {
                return;
            }

            _language = next;
            LanguageChanged?.Invoke();
        }

        /// <summary>Язык по умолчанию: системный, если он есть в файле переводов, иначе английский.</summary>
        public static string ResolveDefaultLanguage()
        {
            Initialize();

            var supportedCodes = _table != null ? CollectCodes(_table) : Array.Empty<string>();
            return ResolveLanguageCode(Application.systemLanguage, supportedCodes, FallbackLanguageCode);
        }

        /// <summary>
        /// Код языка для системного языка. Если системного языка нет в списке, берётся запасной.
        /// </summary>
        public static string ResolveLanguageCode(
            SystemLanguage systemLanguage,
            IReadOnlyList<string> supportedCodes,
            string fallbackCode)
        {
            var code = MapSystemLanguage(systemLanguage);

            if (supportedCodes != null)
            {
                for (var index = 0; index < supportedCodes.Count; index++)
                {
                    if (string.Equals(supportedCodes[index], code, StringComparison.Ordinal))
                    {
                        return code;
                    }
                }
            }

            return fallbackCode;
        }

        /// <summary>Код поддерживаемого языка или запасной, если код неизвестен.</summary>
        private static string NormalizeLanguageCode(string languageCode)
        {
            if (_table != null && _table.IndexOf(languageCode) >= 0)
            {
                return languageCode;
            }

            return FallbackLanguageCode;
        }

        /// <summary>Коды языков файла переводов в его порядке.</summary>
        private static string[] CollectCodes(LocalizationTable table)
        {
            var languages = table.Languages;
            var codes = new string[languages.Count];
            for (var index = 0; index < languages.Count; index++)
            {
                codes[index] = languages[index].code;
            }

            return codes;
        }

        private static string MapSystemLanguage(SystemLanguage systemLanguage)
        {
            switch (systemLanguage)
            {
                case SystemLanguage.Russian:
                    return RussianLanguageCode;
                case SystemLanguage.English:
                    return EnglishLanguageCode;
                default:
                    return FallbackLanguageCode;
            }
        }

        /// <summary>
        /// Перед каждой загрузкой сцены статика обнуляется: в проекте выключена доменная перезагрузка,
        /// и подписки прошлой Play Mode иначе остались бы в событии.
        /// </summary>
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void ResetStatics()
        {
            _table = null;
            _language = string.Empty;
            LanguageChanged = null;
        }
    }
}
