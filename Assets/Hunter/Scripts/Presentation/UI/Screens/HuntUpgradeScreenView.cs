using UnityEngine;
using UnityEngine.UI;

namespace Hunter.Presentation.UI
{
    /// <summary>Экран выбора улучшения: подпись с волной и карточки вариантов.</summary>
    public sealed class HuntUpgradeScreenView : MonoBehaviour
    {
        [SerializeField] private Text _hint;
        [SerializeField] private HuntUpgradeCardView[] _cards;

        /// <summary>Подпись с номером волны или прогрессом отладочного старта.</summary>
        public Text Hint => _hint;

        /// <summary>Карточки улучшений в порядке горячих клавиш 1–3.</summary>
        public HuntUpgradeCardView[] Cards => _cards;
    }
}
