using UnityEngine;
using UnityEngine.UI;

namespace Hunter.Presentation.UI
{
    /// <summary>
    /// Карточка улучшения: фон, название, описание и номер горячей клавиши.
    /// Один prefab используется для всех вариантов выбора.
    /// </summary>
    public sealed class HuntUpgradeCardView : MonoBehaviour
    {
        [SerializeField] private Image _background;
        [SerializeField] private Text _title;
        [SerializeField] private Text _description;
        [SerializeField] private Text _hotkey;
        [SerializeField] private Color _normalColor = Color.white;
        [SerializeField] private Color _hoverColor = Color.white;

        /// <summary>Прямоугольник карточки для проверки попадания курсора.</summary>
        public RectTransform Rect => transform as RectTransform;

        /// <summary>Фон карточки, цвет которого меняется при наведении.</summary>
        public Image Background => _background;

        /// <summary>Цвет карточки без наведения.</summary>
        public Color NormalColor => _normalColor;

        /// <summary>Цвет карточки при наведении курсора.</summary>
        public Color HoverColor => _hoverColor;

        /// <summary>Заполняет карточку выбранным улучшением и номером клавиши.</summary>
        public void SetContent(string title, string description, int hotkey)
        {
            if (_title != null)
            {
                _title.text = title;
            }

            if (_description != null)
            {
                _description.text = description;
            }

            if (_hotkey != null)
            {
                _hotkey.text = hotkey.ToString();
            }
        }

        /// <summary>Очищает карточку, если вариантов улучшения меньше числа слотов.</summary>
        public void Clear()
        {
            if (_title != null)
            {
                _title.text = string.Empty;
            }

            if (_description != null)
            {
                _description.text = string.Empty;
            }

            if (_hotkey != null)
            {
                _hotkey.text = string.Empty;
            }
        }
    }
}
