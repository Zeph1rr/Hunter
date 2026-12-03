using UnityEngine;
using UnityEngine.SceneManagement;

namespace Hunter.Presentation.UI
{
    /// <summary>
    /// Переход между сценами через загрузочный экран.
    /// Все кнопки и триггеры смены сцены вызывают <see cref="Load"/>, а не SceneManager.LoadScene напрямую:
    /// экран создаётся из Resources, переживает загрузку следующей сцены и уничтожает себя сам.
    /// </summary>
    public static class SceneLoader
    {
        /// <summary>Путь prefab-а загрузочного экрана внутри Resources без расширения.</summary>
        public const string LoadingScreenResourcePath = "UI/LoadingScreen";

        private const string MissingSceneNameMessage = "SceneLoader: не указано имя сцены.";
        private const string MissingPrefabMessage =
            "SceneLoader: в Resources нет prefab-а загрузочного экрана, сцена грузится сразу.";
        private const string MissingSceneMessage = "SceneLoader: сцена не добавлена в Build Settings: ";

        private static bool _isLoading;

        /// <summary>
        /// Показывает загрузочный экран и асинхронно грузит сцену.
        /// Повторный вызов во время загрузки игнорируется: экран уже открыт.
        /// </summary>
        public static void Load(string sceneName)
        {
            if (string.IsNullOrEmpty(sceneName))
            {
                Debug.LogError(MissingSceneNameMessage);
                return;
            }

            if (_isLoading)
            {
                return;
            }

            var prefab = Resources.Load<LoadingScreenView>(LoadingScreenResourcePath);
            if (prefab == null)
            {
                // Без prefab-а переход всё равно должен состояться, иначе игра застрянет на экране.
                Debug.LogWarning(MissingPrefabMessage);
                SceneManager.LoadScene(sceneName);
                return;
            }

            _isLoading = true;

            var screen = Object.Instantiate(prefab);
            Object.DontDestroyOnLoad(screen.gameObject);
            screen.Begin(sceneName, OnLoadingFinished);
        }

        private static void OnLoadingFinished()
        {
            _isLoading = false;
        }

        /// <summary>
        /// Сбрасывает флаг перед первым кадром: в проекте выключена доменная перезагрузка,
        /// и значение прошлой Play Mode иначе заблокировало бы все переходы.
        /// </summary>
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void ResetStatics()
        {
            _isLoading = false;
        }

        /// <summary>Сообщает об отсутствии сцены в Build Settings: грузить нечего.</summary>
        internal static void ReportMissingScene(string sceneName)
        {
            Debug.LogError(MissingSceneMessage + sceneName);
        }
    }
}
