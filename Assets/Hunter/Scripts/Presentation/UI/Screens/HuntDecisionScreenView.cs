using UnityEngine;
using UnityEngine.UI;

namespace Hunter.Presentation.UI
{
    /// <summary>Экран решения между волнами: остаться в охоте или выйти.</summary>
    public sealed class HuntDecisionScreenView : MonoBehaviour
    {
        [SerializeField] private Text _hint;
        [SerializeField] private HuntButtonView _stayButton;
        [SerializeField] private HuntButtonView _exitButton;

        /// <summary>Подпись с номером пройденной волны.</summary>
        public Text Hint => _hint;

        /// <summary>Кнопка «Остаться».</summary>
        public HuntButtonView StayButton => _stayButton;

        /// <summary>Кнопка «Выйти из охоты».</summary>
        public HuntButtonView ExitButton => _exitButton;
    }
}
