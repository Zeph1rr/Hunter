using UnityEngine;
using UnityEngine.UI;

namespace Hunter.Presentation.UI
{
    /// <summary>
    /// Итоговый экран охоты: результат, пройденные волны, ресурсы и кнопка
    /// «В племя» (после изгнания — «В главное меню»).
    /// </summary>
    public sealed class HuntResultScreenView : MonoBehaviour
    {
        [SerializeField] private Text _title;
        [SerializeField] private Text _subtitle;
        [SerializeField] private Text _resources;
        [SerializeField] private HuntButtonView _tribeButton;

        /// <summary>Заголовок с результатом охоты.</summary>
        public Text Title => _title;

        /// <summary>Строка с числом пройденных волн.</summary>
        public Text Subtitle => _subtitle;

        /// <summary>Строка с собранными ресурсами.</summary>
        public Text Resources => _resources;

        /// <summary>Кнопка «В племя».</summary>
        public HuntButtonView TribeButton => _tribeButton;
    }
}
