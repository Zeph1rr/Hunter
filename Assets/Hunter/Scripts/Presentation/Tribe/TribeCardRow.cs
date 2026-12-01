using UnityEngine;
using UnityEngine.UI;

namespace Hunter.Presentation.Tribe
{
    /// <summary>
    /// Строка списка в карточке здания: кнопка, подпись и состояние доступности.
    /// Шаблон строки лежит в префабе Племени, а контроллер создаёт по нему копии.
    /// </summary>
    public sealed class TribeCardRow : MonoBehaviour
    {
        [SerializeField] private Button _button;
        [SerializeField] private Text _label;

        /// <summary>Кнопка строки: покупка улучшения или постройка проекта.</summary>
        public Button Button => _button;

        /// <summary>Текст строки: название, уровень и цена.</summary>
        public Text Label => _label;
    }
}
