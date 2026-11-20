using UnityEngine;
using UnityEngine.UI;

namespace Hunter.Presentation.UI
{
    /// <summary>Итоговый экран охоты: результат, пройденные волны, ресурсы и две кнопки.</summary>
    public sealed class HuntResultScreenView : MonoBehaviour
    {
        [SerializeField] private Text _title;
        [SerializeField] private Text _subtitle;
        [SerializeField] private Text _resources;
        [SerializeField] private HuntButtonView _restartButton;
        [SerializeField] private HuntButtonView _menuButton;

        /// <summary>Заголовок с результатом охоты.</summary>
        public Text Title => _title;

        /// <summary>Строка с числом пройденных волн.</summary>
        public Text Subtitle => _subtitle;

        /// <summary>Строка с собранными ресурсами.</summary>
        public Text Resources => _resources;

        /// <summary>Кнопка «Заново».</summary>
        public HuntButtonView RestartButton => _restartButton;

        /// <summary>Кнопка «Выйти в меню».</summary>
        public HuntButtonView MenuButton => _menuButton;
    }
}
