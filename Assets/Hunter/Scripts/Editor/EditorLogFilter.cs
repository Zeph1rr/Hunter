using System;
using UnityEditor;
using UnityEngine;

namespace Hunter.EditorTools
{
    /// <summary>
    /// Скрывает в консоли шум пакета Unity AI Assistant: при каждом старте редактора
    /// ассистент запрашивает список моделей у generators.ai.unity.com и, если у аккаунта
    /// нет подписки Unity AI, пишет «Error reason is 'NoSubscription' ...».
    /// Сообщения отбрасываются в обёртке над обработчиком логов Unity; остальные логи
    /// проходят без изменений.
    /// </summary>
    [InitializeOnLoad]
    public static class EditorLogFilter
    {
        private const string MenuPath = "Hunter/Diagnostics/Suppress Unity AI Subscription Errors";
        private const string PreferenceKey = "Hunter.EditorTools.SuppressUnityAiSubscriptionErrors";
        private const string ErrorReasonMarker = "Error reason is";
        private const string GeneratorServiceMarker = "generators.ai.unity.com";

        static EditorLogFilter()
        {
            // Ставим обёртку сразу: сообщения Unity AI приходят во время загрузки редактора.
            Install();

            // Некоторые пакеты выставляют свой обработчик позже — переустанавливаем
            // обёртку кадром позже, чтобы оказаться последними в цепочке.
            EditorApplication.delayCall += Install;
        }

        /// <summary>Признак того, что сообщения Unity AI о подписке скрываются.</summary>
        private static bool SuppressionEnabled
        {
            get => EditorPrefs.GetBool(PreferenceKey, true);
            set => EditorPrefs.SetBool(PreferenceKey, value);
        }

        [MenuItem(MenuPath)]
        private static void ToggleSuppression()
        {
            SuppressionEnabled = !SuppressionEnabled;
        }

        [MenuItem(MenuPath, true)]
        private static bool ToggleSuppressionValidate()
        {
            Menu.SetChecked(MenuPath, SuppressionEnabled);
            return true;
        }

        private static void Install()
        {
            var current = Debug.unityLogger.logHandler;
            if (current is FilteringLogHandler)
                return;

            Debug.unityLogger.logHandler = new FilteringLogHandler(current);
        }

        /// <summary>Обработчик логов, который отбрасывает только сообщения Unity AI о подписке.</summary>
        private sealed class FilteringLogHandler : ILogHandler
        {
            private readonly ILogHandler _inner;

            public FilteringLogHandler(ILogHandler inner)
            {
                _inner = inner;
            }

            public void LogFormat(LogType logType, UnityEngine.Object context, string format, params object[] args)
            {
                if (IsSubscriptionNoise(format) || HasSubscriptionNoiseArgument(args))
                    return;

                _inner.LogFormat(logType, context, format, args);
            }

            public void LogException(Exception exception, UnityEngine.Object context)
            {
                _inner.LogException(exception, context);
            }

            private static bool IsSubscriptionNoise(string message)
            {
                return !string.IsNullOrEmpty(message)
                       && message.Contains(ErrorReasonMarker, StringComparison.Ordinal)
                       && message.Contains(GeneratorServiceMarker, StringComparison.Ordinal);
            }

            /// <summary>Debug.Log(object) передаёт текст не в format, а в аргументе "{0}".</summary>
            private static bool HasSubscriptionNoiseArgument(object[] args)
            {
                if (args == null)
                    return false;

                foreach (var arg in args)
                {
                    if (arg is string text && IsSubscriptionNoise(text))
                        return true;
                }

                return false;
            }
        }
    }
}
