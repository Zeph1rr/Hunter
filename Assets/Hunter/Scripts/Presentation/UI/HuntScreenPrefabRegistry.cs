using UnityEngine;

namespace Hunter.Presentation.UI
{
    /// <summary>
    /// Реестр prefab-ов экранов охоты. Позволяет менять вёрстку окон в редакторе,
    /// не собирая uGUI в рантайме.
    /// </summary>
    [CreateAssetMenu(menuName = "Hunter/Hunt Screen Prefab Registry", fileName = "HuntScreenPrefabRegistry")]
    public sealed class HuntScreenPrefabRegistry : ScriptableObject
    {
        [SerializeField] private GameObject _startScreen;
        [SerializeField] private GameObject _resultScreen;
        [SerializeField] private GameObject _upgradeScreen;
        [SerializeField] private GameObject _decisionScreen;
        [SerializeField] private GameObject _status;

        /// <summary>Prefab стартового экрана.</summary>
        public GameObject StartScreen => _startScreen;

        /// <summary>Prefab итогового экрана.</summary>
        public GameObject ResultScreen => _resultScreen;

        /// <summary>Prefab экрана выбора улучшения.</summary>
        public GameObject UpgradeScreen => _upgradeScreen;

        /// <summary>Prefab экрана решения между волнами.</summary>
        public GameObject DecisionScreen => _decisionScreen;

        /// <summary>Prefab статусной строки.</summary>
        public GameObject Status => _status;
    }
}
