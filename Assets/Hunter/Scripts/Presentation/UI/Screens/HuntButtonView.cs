using UnityEngine;
using UnityEngine.UI;

namespace Hunter.Presentation.UI
{
    /// <summary>
    /// Кнопка на экране охоты: ссылка на Button и цвета обычного состояния и наведения.
    /// Клики обрабатывает HuntScreenSystem по геометрии, а цвета нужны для подсветки.
    /// </summary>
    public sealed class HuntButtonView : MonoBehaviour
    {
        [SerializeField] private Button _button;
        [SerializeField] private Color _normalColor = Color.white;
        [SerializeField] private Color _hoverColor = Color.white;

        /// <summary>Компонент кнопки, на который подписывается экран.</summary>
        public Button Button => _button;

        /// <summary>Картинка кнопки, цвет которой меняется при наведении.</summary>
        public Image Image => _button != null ? _button.targetGraphic as Image : null;

        /// <summary>Прямоугольник кнопки для проверки попадания курсора.</summary>
        public RectTransform Rect => _button != null ? _button.transform as RectTransform : null;

        /// <summary>Цвет кнопки без наведения.</summary>
        public Color NormalColor => _normalColor;

        /// <summary>Цвет кнопки при наведении курсора.</summary>
        public Color HoverColor => _hoverColor;
    }
}
