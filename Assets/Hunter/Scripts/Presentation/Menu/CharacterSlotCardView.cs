using Hunter.Core;
using Hunter.Core.Localization;
using UnityEngine;
using UnityEngine.UI;

namespace Hunter.Presentation.Menu
{
    /// <summary>
    /// Карточка персонажа на экране выбора: название и роль.
    /// Закрытый персонаж некликабелен, притушен и подписан «Скоро».
    /// </summary>
    public sealed class CharacterSlotCardView : MonoBehaviour
    {
        private const float LockedAlpha = 0.45f;
        private const float AvailableAlpha = 1f;

        [SerializeField] private Button _button;
        [SerializeField] private Text _nameText;
        [SerializeField] private Text _roleText;
        [SerializeField] private GameObject _lockedBadge;
        [SerializeField] private CanvasGroup _canvasGroup;

        /// <summary>Кнопка карточки для подписки экрана выбора.</summary>
        public Button Button => _button;

        /// <summary>Заполняет карточку по описанию персонажа.</summary>
        public void SetContent(CharacterDefinition definition)
        {
            if (_button == null || _nameText == null || _roleText == null)
            {
                return;
            }

            _button.interactable = definition.IsAvailable;
            _nameText.text = LocalizationService.Get(definition.NameKey);
            _roleText.text = LocalizationService.Get(definition.RoleKey);

            if (_lockedBadge != null)
            {
                _lockedBadge.SetActive(!definition.IsAvailable);
            }

            if (_canvasGroup != null)
            {
                _canvasGroup.alpha = definition.IsAvailable ? AvailableAlpha : LockedAlpha;
            }
        }
    }
}
