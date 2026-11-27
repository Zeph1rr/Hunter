using Hunter.Core.Progress;
using UnityEngine;
using UnityEngine.UI;

namespace Hunter.Presentation.Tribe
{
    /// <summary>
    /// Кнопка здания на сцене Племени: хранит идентификатор здания и элементы,
    /// которые заполняет <see cref="TribeController"/>. Рисунок здания лежит
    /// в отдельном Image, поэтому спрайт можно заменить без правки префаба.
    /// </summary>
    public sealed class TribeBuildingButton : MonoBehaviour
    {
        [SerializeField] private BuildingId _buildingId;
        [SerializeField] private Button _button;
        [SerializeField] private Image _icon;
        [SerializeField] private Text _label;

        /// <summary>Какое здание открывает кнопка.</summary>
        public BuildingId Id => _buildingId;

        /// <summary>Кнопка uGUI для подписки на клик.</summary>
        public Button Button => _button;

        /// <summary>Слой под рисунок здания; спрайт назначается в префабе.</summary>
        public Image Icon => _icon;

        /// <summary>Подпись под рисунком.</summary>
        public Text Label => _label;
    }
}
