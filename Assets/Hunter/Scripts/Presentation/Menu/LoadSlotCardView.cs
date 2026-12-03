using Hunter.Core.Localization;
using Hunter.Core.Progress;
using UnityEngine;
using UnityEngine.UI;

namespace Hunter.Presentation.Menu
{
    /// <summary>
    /// Карточка одного слота в окне загрузки: имя персонажа, номер охоты и время сохранения.
    /// Пустой и повреждённый слот подписаны явно.
    /// </summary>
    public sealed class LoadSlotCardView : MonoBehaviour
    {
        private const string EmptySlotKey = "load.slot.empty";
        private const string CorruptedTitleKey = "load.slot.corrupted_title";
        private const string CorruptedDetailsKey = "load.slot.corrupted_details";
        private const string HuntNumberKey = "load.slot.hunt";
        private const string SavedAtKey = "load.slot.saved";
        private const string TimeFormat = "g";

        [SerializeField] private Button _button;
        [SerializeField] private Text _nameText;
        [SerializeField] private Text _detailsText;

        /// <summary>Кнопка карточки для подписки окна загрузки.</summary>
        public Button Button => _button;

        /// <summary>Заполняет карточку по состоянию слота; пустые слоты неактивны.</summary>
        public void SetContent(RunSaveSlot slot, bool replaceMode)
        {
            if (_button == null || _nameText == null || _detailsText == null)
            {
                return;
            }

            if (slot == null || !slot.IsOccupied)
            {
                _button.interactable = false;
                _nameText.text = LocalizationService.Get(EmptySlotKey);
                _detailsText.text = string.Empty;
                return;
            }

            // Загрузить можно только целый слот; заменить — любой занятый.
            _button.interactable = replaceMode || slot.IsLoadable;

            if (slot.IsCorrupted)
            {
                _nameText.text = LocalizationService.Get(CorruptedTitleKey);
                _detailsText.text = LocalizationService.Get(CorruptedDetailsKey);
                return;
            }

            _nameText.text = slot.CharacterName;
            _detailsText.text = LocalizationService.Format(HuntNumberKey, slot.HuntNumber) +
                                "\n" +
                                LocalizationService.Format(
                                    SavedAtKey,
                                    slot.SavedAtUtc.ToLocalTime().ToString(TimeFormat));
        }
    }
}
